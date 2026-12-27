using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using M = UnityEngine.Mathf;

/// <summary>
/// Playback driver only. Plans in the live physics scene without moving the
/// controller. Empty means already in reach. Null means no visible approach.
/// Returned points are feet targets in world space, excluding the origin.
/// </summary>
public static class RouteProbe
{
    public static List<V> Find(V from,V goal,float reach,bool street,bool inVault,bool inWard,CharacterController motor)
    {
        Physics.SyncTransforms();
        from.y=0;
        var search=new Search(from,goal,reach,street,inVault,inWard,motor);
        var route=search.Plan(.048f,.14f);
        if(route==null) route=search.Plan(.012f,.04f);
        if(route==null)
            Debug.LogWarning($"[RouteProbe] no unobstructed approach {from} -> {goal} / {reach:F2} m");
        return route;
    }

    sealed class Search
    {
        readonly V start,target;
        readonly float reach,step;
        readonly bool street;
        readonly CharacterController motor;
        readonly int width,height,first;
        readonly float minX,minZ;
        readonly Collider[] contacts=new Collider[32];
        readonly RaycastHit[] hits=new RaycastHit[32];
        readonly V[] points;
        readonly int[] state,previous;
        readonly float[] cost;
        float radius,stop;
        V bottom,top;
        const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
        const int Mask=Physics.DefaultRaycastLayers;

        public Search(V a,V b,float distance,bool outside,bool archive,bool ward,CharacterController controller)
        {
            start=a;target=b;reach=distance;street=outside;motor=controller;
            step=street?.225f:.128f;
            float startX=a.x,startZ=a.z;
            float x0=archive?-9.48f:-6.99f,z0=archive?-3.2f:-5.49f;
            float x1=archive?9.48f:6.99f,z1=archive?15.72f:4.49f;
            if(ward){
                x0=-9;x1=9;z0=-3.2f;z1=Ward.EndZ;
            }
            if(street)
            {
                x0=-3.65f;x1=3.65f;z0=-3;z1=Ring.Length;
                startX=Ring.Radius-new Vector2(Ring.Radius-a.x,a.z).magnitude;
                startZ=Along(a);
            }
            // Align the grid to the current feet, never teleport to a cell centre.
            int x=M.Max(0,M.FloorToInt((startX-x0)/step));
            int z=M.Max(0,M.FloorToInt((startZ-z0)/step));
            minX=startX-x*step;minZ=startZ-z*step;
            width=M.Max(x+1,1+M.FloorToInt((x1-minX)/step));
            height=M.Max(z+1,1+M.FloorToInt((z1-minZ)/step));
            first=z*width+x;
            int count=width*height;
            points=new V[count];cost=new float[count];
            previous=new int[count];state=new int[count];
            for(int j=0;j<height;j++)
            for(int i=0;i<width;i++)
            {
                float side=minX+i*step,along=minZ+j*step;
                points[j*width+i]=street?Ring.Point(along,side):new V(side,0,along);
            }
            points[first]=start;
        }
        static float Along(V p)=>M.Atan2(p.z,Ring.Radius-p.x)*Ring.Radius;
        bool Other(Collider c)=>c && c!=motor && !c.transform.IsChildOf(motor.transform);
        bool Fits(V p)
        {
            int n=Physics.OverlapCapsuleNonAlloc(p+bottom,p+top,radius,contacts,Mask,Ignore);
            for(int i=0;i<n;i++)if(Other(contacts[i]))return false;
            return n<contacts.Length;
        }
        bool Straight(V a,V b)
        {
            V delta=b-a;
            float length=delta.magnitude;
            if(length<.0001f)return true;
            int n=Physics.CapsuleCastNonAlloc(a+bottom,a+top,radius,delta/length,hits,length,Mask,Ignore);
            for(int i=0;i<n;i++)if(Other(hits[i].collider))return false;
            if(n==hits.Length)return false;
            // The cleaner may have advanced before we reach a long shortcut.
            // In its operating zone favour the city-facing side of the guide.
            if(street&&length>1.2f)
            {
                for(float s=.5f;s<length;s+=.5f)
                {
                    V p=a+delta*(s/length);
                    float d=Along(p);
                    if(d>20&&d<48&&Ring.Radius-new Vector2(Ring.Radius-p.x,p.z).magnitude>.08f)return false;
                }
            }
            return true;
        }
        bool See(V p)
        {
            V eye=p+V.up*1.63f;
            V v=target-eye;
            float d=v.magnitude;
            if(d>=stop||d<.04f||M.Abs(v.y)>.974f*d)return false;
            int n=Physics.RaycastNonAlloc(eye,v/d,hits,d,Mask,Ignore);
            if(n==hits.Length)return false;
            for(int i=0;i<n;i++)
            {
                var h=hits[i];var c=h.collider;
                if(!Other(c))continue;
                float depth=d-h.distance;
                // Never aim through a partition, even immediately behind it.
                // A terminal mounted flush on a wall can be a few mm recessed.
                V size=c is BoxCollider box ? V.Scale(box.size,box.transform.lossyScale) : c.bounds.size;
                bool wall=size.y>=2.1f&&M.Min(size.x,size.z)<.49f&&M.Max(size.x,size.z)>.89f;
                if(wall)
                {
                    if(depth>.058f)return false;
                    continue;
                }
                if(depth<=.48f)continue;
                // A marker embedded in a wardrobe or desktop can be behind the
                // furniture's front face. Require that this is the goal prop.
                if(size.y>=3f || M.Max(size.x,size.z)>3.8f ||
                   (c.ClosestPoint(target)-target).sqrMagnitude>.009f)return false;
            }
            return true;
        }
        float Estimate(V p)=>M.Max(0,(target-p-V.up*1.63f).magnitude-stop);
        public List<V> Plan(float clearance,float margin)
        {
            stop=reach-margin;
            if(See(start))return new List<V>();
            radius=motor.radius+clearance;
            bottom=V.up*(radius+.042f);
            top=V.up*M.Max(radius+.042f,motor.center.y+motor.height*.5f-radius+.025f);
            for(int i=0;i<state.Length;i++)
            {
                cost[i]=float.PositiveInfinity;
                state[i]=0;previous[i]=-1;
            }
            var frontier=new SortedSet<(float priority,int id)>();
            frontier.Add((0,first));
            cost[first]=0;
            while(frontier.Count>0)
            {
                var entry=frontier.Min;
                frontier.Remove(entry);
                int here=entry.id;
                if(state[here]==2)continue;
                state[here]=2;
                V p=points[here];
                if(See(p))return Simplify(here);
                int x=here%width,z=here/width;
                for(int dz=-1;dz<=1;dz++)
                for(int dx=-1;dx<=1;dx++)
                {
                    if((dx==0&&dz==0)||x+dx<0||x+dx>=width||z+dz<0||z+dz>=height)continue;
                    int next=here+dx+dz*width;
                    if(state[next]==2||state[next]<0)continue;
                    V q=points[next];
                    float weight=1;
                    if(street)
                    {
                        float side=minX+(x+dx)*step,d=minZ+(z+dz)*step;
                        weight+=.13f*M.Abs(side+.4f);
                        if(d>19&&d<49&&side>.06f)weight+=3;
                    }
                    float g=cost[here]+weight*(p-q).magnitude;
                    if(g>=cost[next])continue;
                    if(state[next]==0&&!Fits(q)){state[next]=-1;continue;}
                    state[next]=1;
                    if(!Straight(p,q))continue;
                    cost[next]=g;previous[next]=here;
                    frontier.Add((g+Estimate(q),next));
                }
            }
            return null;
        }
        List<V> Simplify(int end)
        {
            var raw=new List<V>();
            for(int i=end;i!=-1;i=previous[i])raw.Add(points[i]);
            raw.Reverse();
            var result=new List<V>();
            int cursor=0;
            while(cursor+1<raw.Count)
            {
                int j=street?M.Min(raw.Count-1,cursor+38):raw.Count-1;
                while(j>cursor+1&&!Straight(raw[cursor],raw[j]))j--;
                result.Add(raw[j]);
                cursor=j;
            }
            return result;
        }
    }
}
