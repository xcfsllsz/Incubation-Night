using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

/// <summary>Rain terraces, public elevated path and the central commuter tube.
/// World units are metres. Distance is measured along the yellow guide line.</summary>
[DefaultExecutionOrder(700)]
public class Ring : MonoBehaviour
{
    public const float Length = 98, Radius = 84;
    public static V Point(float distance, float side=0f)
    {
        float a=distance/Radius;
        return new V(Radius-(Radius-side)*M.Cos(a),0,(Radius-side)*M.Sin(a));
    }
    public static Q Bearing(float d) => Q.Euler(0,d/Radius*M.Rad2Deg,0);
    public Transform Vehicle => van;
    public Transform Attendant => robot;
    static V Up(float y) => new V(0,y,0);
    static V P(float s,float h,float x) => Point(s,x)+Up(h);
    static Q Yaw(float a) => Q.Euler(0,a,0);

    // The lamps are vertex-emissive, so the whole city is two draw calls.
    const int Steel=0x436275, Hull=0x7793A1, Dark=0x152D40, Rib=0x28475B,
        Ivory=0xFFF0CE, Teal=0x275765, Black=0x102432, Amber=0xFFB24A,
        Orange=0xE77835, Ice=0x39D9F8, Lemon=0xFFC836;

    readonly System.Random dice=new System.Random(817371);
    float F(float a=0,float b=1) => a+(float)dice.NextDouble()*(b-a);
    bool street,sun,night;
    readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
    readonly List<Transform> cabins=new List<Transform>();
    Material city,rain,deck;
    Camera mirror;
    RenderTexture water;
    Transform van,robot;
    float clock;
    static readonly int Clock=Shader.PropertyToID("_RainClock");
    static readonly int VP=Shader.PropertyToID("_MirrorVP");

    public static Ring Make(Transform parent,bool street,bool sun,bool night)
    {
        var ring=new GameObject("云岸 / 42 层").AddComponent<Ring>();
        ring.transform.SetParent(parent,false);
        ring.street=street;
        ring.sun=sun;
        ring.night=night;
        ring.Build();
        return ring;
    }
    Material Surface(string key)
    {
        var mat=new Material(Resources.Load<Shader>(key)){name=key};
        owned.Add(mat);
        if(key!="RingDeck") mat.SetVector("_RingMood",new Vector4(sun?1:0,night?1:0,street?1:0,0));
        return mat;
    }
    void OnDestroy()
    {
        if(mirror) mirror.targetTexture=null;
        if(water) water.Release();
        foreach(var item in owned) if(item) Destroy(item);
    }
    Transform Node(string label,Transform parent=null)
    {
        var child=new GameObject(label).transform;
        child.SetParent(parent?parent:transform,false);
        return child;
    }
    void Build()
    {
        city=Surface("RingCity");
        rain=Surface("RingRain");
        if(street)
        {
            deck=Surface("RingDeck");
            Boardwalk();
            BuildVan();
            SetReflection();
        }
        Skyline();
        Weather();
        positions.TrimExcess(); indices.TrimExcess(); normals.TrimExcess();
        colour.TrimExcess(); randoms.TrimExcess(); uvs.TrimExcess();
    }

    // Vertex painter. Rather than spawn a GameObject per window, each static
    // assembly is generated directly in one vertex/index stream.
    readonly List<V> positions=new List<V>(32000), normals=new List<V>(32000);
    readonly List<int> indices=new List<int>(48000);
    readonly List<Color32> colour=new List<Color32>(32000);
    readonly List<Color> randoms=new List<Color>(16000);
    readonly List<Vector2> uvs=new List<Vector2>(16000);
    V origin;
    Q basis=Q.identity;
    V X(V point) => origin+basis*point;
    void Set(V o,Q q) {origin=o; basis=q;}
    void ClearBasis() {Set(V.zero,Q.identity);}
    void Local(float distance,float height=0,float side=0,float yaw=0)
        =>Set(P(distance,height,side),Bearing(distance)*Yaw(yaw));
    void Face(V a,V b,V c,V d,V towards,int hex,float emission=0,bool tri=false)
    {
        var n=V.Cross(b-a,c-a);
        if(n.sqrMagnitude<1e-12f) return;
        bool forward=V.Dot(n,towards)>=0;
        n=(forward?1:-1)*n.normalized;
        Color32 tint=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)(255*M.Clamp01(emission)));
        int i=positions.Count;
        positions.Add(a); positions.Add(b); positions.Add(c);
        if(!tri)positions.Add(d);
        for(int k=0;k<(tri?3:4);k++){normals.Add(n);colour.Add(tint);}
        indices.Add(i);indices.Add(i+(forward?1:2));indices.Add(i+(forward?2:1));
        if(!tri){indices.Add(i);indices.Add(i+(forward?2:3));indices.Add(i+(forward?3:2));}
    }
    void Tri(V a,V b,V c,V n,int paint,float lum=0)=>Face(a,b,c,a,n,paint,lum,true);
    void Cube(V p,V s,int paint,float lum=0,Q q=default)
    {
        Q r=q.Equals(default(Q))?basis:basis*q;
        V o=X(p), x=r*V.right*(s.x*.5f), y=r*V.up*(s.y*.5f), z=r*V.forward*(s.z*.5f);
        Face(o-x-y-z,o+x-y-z,o+x+y-z,o-x+y-z,-z,paint,lum);
        Face(o-x-y+z,o+x-y+z,o+x+y+z,o-x+y+z,z,paint,lum);
        Face(o-x-y-z,o-x+y-z,o-x+y+z,o-x-y+z,-x,paint,lum);
        Face(o+x-y-z,o+x+y-z,o+x+y+z,o+x-y+z,x,paint,lum);
        Face(o-x-y-z,o+x-y-z,o+x-y+z,o-x-y+z,-y,paint,lum);
        Face(o-x+y-z,o+x+y-z,o+x+y+z,o-x+y+z,y,paint,lum);
    }
    // Thin illuminated panel facing local +Z.
    void Panel(float x,float y,float z,float w,float h,int paint,float lum=0)
    {
        V o=X(new V(x,y,z)),a=basis*V.right*(w*.5f),b=basis*V.up*(h*.5f);
        Face(o-a-b,o+a-b,o+a+b,o-a+b,basis*V.forward,paint,lum);
    }
    void Round(V p,V size,float radius,int paint,float lum=0,Q q=default,int corners=4)
    {
        Q r=q.Equals(default(Q))?basis:basis*q;
        V o=X(p), t=r*V.forward, z=t*(size.z*.5f);
        V last=V.zero,first=V.zero;
        float w=size.x*.5f,h=size.y*.5f;
        radius=M.Min(radius,M.Min(w,h));
        int count=(corners+1)*4;
        for(int i=0;i<=count;++i)
        {
            int quadrant=i/(corners+1);
            float a=(quadrant+(i%(corners+1))/(float)corners)*M.PI*.5f;
            float x=quadrant==0||quadrant==3?w-radius:-w+radius;
            float y=quadrant<2?h-radius:-h+radius;
            V current=i==count?first:o+r*new V(x+M.Cos(a)*radius,y+M.Sin(a)*radius);
            if(i==0){last=first=current; continue;}
            Face(last-z,current-z,current+z,last+z,current-o,paint,lum);
            Tri(o+z,current+z,last+z,t,paint,lum);
            Tri(o-z,current-z,last-z,-t,paint,lum);
            last=current;
        }
    }
    void Leaf(V p,V s,int paint)
    {
        V o=X(p),l=o-basis*V.right*s.x,r=o+basis*V.right*s.x,b=o-basis*V.forward*s.z,f=o+basis*V.forward*s.z;
        V u=o+V.up*s.y, d=o-V.up*s.y;
        Tri(l,b,u,u-o,paint);Tri(b,r,u,u-o,paint);Tri(r,f,u,u-o,paint);Tri(f,l,u,u-o,paint);
        Tri(l,b,d,d-o,paint);Tri(b,r,d,d-o,paint);Tri(r,f,d,d-o,paint);Tri(f,l,d,d-o,paint);
    }
    Transform Commit(string label, Material mat,Transform parent=null, bool dynamicBounds=false)
    {
        Mesh mesh=new Mesh{name=label,indexFormat=positions.Count>65530?IndexFormat.UInt32:IndexFormat.UInt16};
        owned.Add(mesh);
        mesh.SetVertices(positions);
        if(normals.Count>0) mesh.SetNormals(normals);
        if(colour.Count>0) mesh.SetColors(colour);
        if(uvs.Count>0)mesh.SetUVs(0,uvs);
        if(randoms.Count>0)mesh.SetColors(randoms);
        mesh.SetTriangles(indices,0);
        if(dynamicBounds) mesh.bounds=new Bounds(V.zero,V.one*480);
        mesh.UploadMeshData(true);
        positions.Clear();indices.Clear();normals.Clear();colour.Clear();randoms.Clear();uvs.Clear();
        Transform node=Node(label,parent);
        node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=node.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        ClearBasis();
        return node;
    }
    void Barrier(V center,V size,Q rotation,string label)
    {
        Transform node=Node(label);
        node.localPosition=center;node.localRotation=rotation;
        node.gameObject.AddComponent<BoxCollider>().size=size;
    }
    void Lamp(float d,float h,float side,Color tint,float reach,float strength)
    {
        var node=Node("间接照明");
        node.localPosition=P(d,h,side);
        var light=node.gameObject.AddComponent<Light>();
        light.type=LightType.Point; light.range=reach; light.color=tint; light.intensity=strength;
        light.shadows=LightShadows.None;
    }

    // A continuous, segmented aerial railway with a recessed service channel,
    // amber underside reflectors and insulated luminous rails along both rims.
    void Guideway(V centre,float radius,float a0,float a1,float width,float height,float slope=0)
    {
        int n=M.CeilToInt((a1-a0)*radius/(width*.54f));
        float da=(a1-a0)/n;
        for(int i=0;i<n;i++)
        {
            float a=a0+da*(i+.5f);
            V offset=new V(M.Sin(a),0,M.Cos(a))*radius;
            offset.y=slope*offset.z;
            V x=new V(M.Cos(a),-slope*M.Sin(a),-M.Sin(a));
            V radial=new V(M.Sin(a),0,M.Cos(a));
            Set(centre+offset,Q.LookRotation(radial,V.Cross(radial,x)));
            float length=radius*da*x.magnitude;
            Cube(V.zero,new V(length+.05f,height*.85f,width*.98f),Rib);
            Cube(Up(height*.27f),new V(length*.96f,height*.55f,width*.98f),Hull);
            Cube(Up(-height*.37f),new V(length*.975f,height*.35f,width*.96f),0x4B7088);
            Cube(Up(-height*.545f),new V(length*.79f,.045f,width*.89f),0x315168);
            Cube(Up(-height*.556f),new V(length*.64f,.064f,width*.42f),Dark);
            if(i%2==0)Cube(Up(-height*.587f),new V(length*.27f,.05f,width*.19f),0xFF9A34,.94f);
            for(int k=-1;k<=1;k+=2)
            {
                float z=k*width*.5f, w=length*(1+z/radius);
                Cube(new V(0,.08f*height,z),new V(w*.957f,height*.69f,.17f),0x91AFC4);
                Cube(new V(0,-.053f*height,z+k*.1f),new V(w*.958f,height*.079f,.05f),Ice,.84f);
                Cube(new V(0,-.552f*height,z*.744f),new V(w*.977f,.075f,.27f),0x7490A3);
                Cube(new V(0,.558f*height,z*.91f),new V(w*.92f,.05f,.18f),Ice,.52f);
                if(i%3==0)Cube(new V(0,-.32f*height,z),new V(w*.43f,.10f,.11f),Amber,.60f);
            }
        }
        ClearBasis();
    }
    void Tower(V centre,float radius,int storeys,bool detail)
    {
        int n=detail?26:14;
        float da=M.PI*2/n,front=radius*M.Cos(da*.5f),width=2*radius*M.Sin(da*.5f);
        float h=detail?10.6f:15;
        float start=F(-h*.75f,h*.65f);
        for(int i=0;i<n;i++)
        {
            Q yaw=Yaw(i*360f/n);
            Set(centre+yaw*V.forward*front,yaw);
            Panel(0,start,-.025f,width+.04f,2*h*storeys,i%3==0?0x2A425A:Dark);
            Panel(width*.47f,start,.012f,width*.043f,2*h*storeys,Steel);
            for(int j=-storeys;j<storeys;j++)
            {
                float y=(j+.5f)*h+start;
                Panel(0,y,-.009f,width*.89f,h*.78f,0x153041);
                Panel(0,y-h*.46f,.028f,width+.02f,h*.091f,j%2==0?Hull:Rib);
                if(j%3==0) Panel(0,y-h*.39f,.035f,width+.005f,.18f,Ice,.64f);
                // Recessed window grids break up the tower faces. A few
                // stairwells remain on right up to the curfew; no giant bars.
                int rows=detail?4:3, rooms=detail?4:3;
                for(int j2=0;j2<rows;j2++)
                {
                    float sy=y+((j2+.5f)/rows-.5f)*h*.82f;
                    if(detail)Panel(0,sy-.84f,.019f,width*.921f,.075f,0x537386);
                    if(F()<.23f)continue;
                    for(int l=0;l<rooms;l++)
                    {
                        float x=((l+.5f)/rooms-.5f)*width*.89f;
                        bool on=F()<.26f;
                        if(!on && F()<.47f)continue;
                        float windowHeight=F(.38f,.97f)*(detail?1:1.32f);
                        int glow=F()<.78f?0xFFCA8B:0xBAEFFF;
                        Panel(x,sy-.26f+.5f*windowHeight,.035f,M.Min(.96f,width/rooms*.56f),
                              windowHeight,on?glow:0x6689A4,on?F(.105f,.47f):.005f);
                    }
                }
                if(detail && (j+9)%4==0)
                {
                    Cube(new V(0,y-3.9f,.4f),new V(width*1.13f,.64f,1.6f),Steel);
                    Panel(0,y-4,1.211f,width*1.11f,.084f,Ice,.50f);
                    if(i%4!=1)
                    {
                        for(int l=0;l<3;l++) Leaf(new V((l-1)*width*.34f,y-3.23f,.72f),new V(width*.27f,F(.6f,1.1f),.58f),l%2==0?0x50734D:0x6B8753);
                    }
                }
            }
        }
        ClearBasis();
    }
    void Skyline()
    {
        if(street)
        {
            Guideway(new V(22,9.1f,49),38,-3.46f,.12f,8.6f,3.25f,-.012f);
            Guideway(new V(-39,-6.5f,57),25,-3.4f,2.8f,4.7f,1.95f);
            Guideway(new V(58,12,105),37,-3.84f,1.2f,6.3f,2.6f,.13f);
            Guideway(new V(58,-9,105),29,-3.84f,1.2f,6.3f,2.6f,-.05f);
            Tower(new V(-36,0,55),9.6f,7,true);
            Tower(new V(-28,0,1),9.4f,7,true);
            Tower(new V(15,0,65),8.6f,7,true);
            Tower(new V(59,0,110),13f,7,true);
            Tower(new V(66,0,17),36,7,true);
            for(int i=0;i<22;i++)
            {
                float a=i*2*M.PI/22;
                Tower(new V(17+M.Sin(a)*126,0,35+M.Cos(a)*126),F(9,21),6,false);
            }
        }
        else
        {
            Guideway(new V(19,-5.05f,10),25.5f,-1.67f,1.55f,4.2f,1.97f,.45f);
            Guideway(new V(19,-10.9f,10),15f,-1.73f,1.58f,3.1f,1.48f,.33f);
            Guideway(new V(-37,10,35),26f,-.6f,2.55f,4.8f,2.1f,.26f);
            Tower(new V(-24,0,27),11.1f,7,true);
            Tower(new V(16,0,18),6.8f,7,true);
            Tower(new V(-6,0,57),10,7,true);
            Tower(new V(41,0,56),13,7,true);
            for(int i=0;i<12;i++)
            {
                float a=(i-5.5f)*.263f;
                Tower(new V(M.Sin(a)*97,0,9+M.Cos(a)*97),F(9,15),6,false);
            }
        }
        Commit("立体居住区 / 环线",city);
        // Capsule lifts. Each pair of rails follows one independent vertical route.
        int count=street?19:10;
        var tracks=new V[count];
        for(int i=0;i<count;i++)
        {
            V p=street?Point(F(4,121),F(-29,-8)):new V(F(-15,15),0,F(8,42));
            if(!street && i==0)p=new V(-4.16f,0,13.55f);
            tracks[i]=p;
            float a=F(0,360);
            Cube(p,new V(.025f,117,.025f),Rib);
            Cube(p+Yaw(a)*V.right*.11f,new V(.019f,117,.019f),Hull);
        }
        Commit("升降轨道",city);
        ClearBasis();
        // Each cable is visible in the distance, while the closer capsule
        // glides through the frame without crossing the apartment.
        for(int i=0;i<count;i++)
        {
            Round(V.zero,new V(.68f,1.64f,.54f),.31f,0xA9C1C7);
            Round(Up(.02f),new V(.70f,1.14f,.56f),.27f,Dark);
            for(int k=-1;k<=1;k+=2)
            {
                Cube(new V(.118f*k,.05f,0),new V(.077f,.53f,.567f),Ivory,.62f);
                Cube(new V(0,.05f,.094f*k),new V(.711f,.56f,.072f),Amber,.52f);
            }
            Cube(Up(-.59f),new V(.64f,.053f,.58f),Ice,.58f);
            var car=Commit("单人升降舱",city);
            car.localPosition=tracks[i]+Up(F(-25,25));
            car.localRotation=Yaw(F(-32,32));
            cabins.Add(car);
        }
    }

    void Boardwalk()
    {
        for(int i=-5;i<101;i++)
            Face(P(i,0,-4.1f),P(i,0,4.1f),P(i+1,0,4.1f),P(i+1,0,-4.1f),V.up,Rib);
        var floor=Commit("雨水 / 黑石地砖",deck);
        floor.gameObject.layer=29; // avoid recursive reflections
        for(int i=-4;i<=98;i+=2)
        {
            Q q=Bearing(i+1);
            Barrier(P(i+1,-.21f,0),new V(8.28f,.42f,2.25f),q,"楼板");
            Barrier(P(i+1,.94f,-3.89f),new V(.32f,2.32f,2.25f),q,"外护栏");
            Barrier(P(i+1,1.56f,3.96f),new V(.41f,3.32f,2.14f),q,"内墙");
            Local(i+1);
            Cube(Up(-.54f),new V(8.04f,.95f,2.13f),Steel);
            Rail(i+1,-1);
            if(i>=34 && i<54) Rail(i+1,1);
        }
        Barrier(P(-3.2f,1.6f,0),new V(8.5f,3.6f,.26f),Bearing(-3.2f),"居住区气闸");
        Barrier(P(98,1.6f,0),new V(8.5f,3.6f,.26f),Bearing(98),"医院隔离入口");
        for(int i=-4;i<100;i+=2)
        {
            if(i>=34 && i<54)continue;
            Local(i+1,0,4,-90);
            Cube(new V(0,1.2f,2.04f*-1),new V(1.997f,87,4),i%8==0?0x295065:0x284459);
            Cube(new V(.94f,1.2f,-.026f),new V(.052f,87,.08f),Dark);
            Cube(new V(0,.095f,.015f),new V(1.97f,.19f,.11f),Rib);
            for(int row=0;row<5;row++)
            {
                float h=4.74f+row*7.3f;
                Cube(new V(0,h,.42f),new V(2.085f,.56f,1.56f),Steel);
                Panel(0,h-.11f,1.22f,2.022f,.061f,Ice,.35f);
                if(i%14!=0)
                {
                    for(int leaf=0;leaf<6;leaf++)
                        Leaf(new V(F(-.95f,.95f),h+F(.47f,.99f),F(.56f,1.08f)),new V(F(.32f,.64f),F(.32f,.78f),.44f),leaf%3==0?0x80A352:0x417955);
                }
                if(i%10==0 || i%6==0)
                    Panel(0,h+3.73f,.024f,.42f,3.66f,i%3==0?0xE5B889:0x6994AA,i%3==0?.24f:.02f);
            }
        }
        // A gap in the facade opens the middle of the route to the abyss.
        for(int i=34;i<=54;i+=5)
        {
            Local(i);
            for(int k=-1;k<=1;k+=2)
            {
                Cube(new V(k*3.85f,2.7f,0),new V(.28f,5.4f,.48f),Rib);
                Cube(new V(k*3.67f,2.86f,0),new V(.08f,2.3f,.1f),Ice,.48f);
                Cube(new V(k*3.35f,4.99f,0),new V(.37f,1.58f,.38f),Steel,0,Q.Euler(0,0,-k*45));
            }
            Cube(Up(5.48f),new V(7.84f,.32f,.5f),Rib);
            Cube(Up(5.297f),new V(3.6f,.055f,.15f),Ivory,.74f);
        }
        foreach(int d in new[]{3,18,26,31,60,78,89}) ClosedDoor(d);
        foreach(int d in new[]{10,71}) Station(d);
        Airlock(-3.32f,false);
        Airlock(98.14f,true);
        Commit("弧形步道 / 居民站",city);
        SpawnRobot(10);
        SpawnRobot(71);
    }
    void Rail(float d,int sign)
    {
        Local(d,0,3.88f*sign);
        float w=sign<0?2.085f:1.90f;
        Cube(Up(.19f),new V(.31f,.38f,w),0x486775);
        Cube(Up(.37f),new V(.33f,.08f,w),0x7C9BAB);
        Cube(new V(0,.59f,-w*.47f),new V(.34f,1.17f,.127f),Rib);
        Cube(Up(.699f),new V(.15f,.065f,w),Hull);
        Cube(Up(1.035f),new V(.33f,.227f,w),Steel);
        Cube(Up(1.166f),new V(.374f,.05f,w),0x95AEAF);
        if(((int)d+3)%4==0)
        {
            Cube(new V(-sign*.15f,.205f,0),new V(.099f,.22f,1.17f),Dark);
            Cube(new V(-sign*.202f,.206f,0),new V(.018f,.107f,1.03f),Amber,.89f);
        }
    }
    void ClosedDoor(int d)
    {
        Local(d,0,3.86f,-90);
        Round(new V(0,1.51f,0),new V(3.2f,3.14f,.31f),.37f,Rib);
        Round(new V(0,1.45f,.172f),new V(2.91f,2.94f,.08f),.29f,Black);
        Round(new V(0,1.385f,.235f),new V(2.71f,2.8f,.048f),.24f,Steel);
        Cube(new V(0,1.35f,.274f),new V(.043f,2.71f,.054f),Dark);
        Cube(new V(0,3.022f,.196f),new V(1.63f,.24f,.31f),Dark);
        Cube(new V(0,3.023f,.361f),new V(1.31f,.085f,.04f),Amber,.73f);
        for(int k=-1;k<=1;k+=2)
        {
            Cube(new V(k*1.5f,1.02f,.21f),new V(.09f,2,.09f),Lemon);
            for(int j=0;j<4;j++)
                Cube(new V(k*.21f,.72f+j*.18f,.299f),new V(.27f,.058f,.018f),Dark);
            Q roll=Q.Euler(0,0,25*k);
            V center=new V(0,1.28f,.36f+.026f*k);
            Cube(center,new V(3.36f,.144f,.02f),Lemon,.10f,roll);
            for(int j=-6;j<=6;j++)
                Cube(center+roll*new V(j*.25f,0,.012f),new V(.098f,.15f,.008f),Black,0,roll*Q.Euler(0,0,-23));
        }
        Barrier(P(d,1.38f,3.68f),new V(.27f,2.8f,3.28f),Bearing(d),"封控隔离带");
    }
    void Station(float d)
    {
        Local(d,0,3.82f,-90);
        Round(new V(0,1.64f,0),new V(4.67f,3.53f,.41f),.47f,Teal);
        Round(new V(0,1.64f,.182f),new V(4.41f,3.21f,.29f),.43f,0xA86438);
        Round(new V(0,1.79f,.33f),new V(4.02f,2.11f,.105f),.35f,0x6B3E29);
        Round(new V(0,1.81f,.396f),new V(3.84f,1.92f,.041f),.23f,0x7C5439);
        Round(new V(0,.46f,.27f),new V(3.41f,.61f,.34f),.21f,Orange);
        Round(new V(0,.894f,.755f),new V(4.18f,.195f,1),.093f,Ivory);
        Round(new V(0,.813f,.757f),new V(3.89f,.108f,.95f),.05f,Teal);
        Round(new V(0,3.12f,.62f),new V(4.56f,.54f,1.16f),.254f,Orange);
        Cube(new V(0,2.79f,.926f),new V(3.84f,.083f,.45f),0xFFE795,.95f);
        Cube(new V(0,2.886f,1.218f),new V(3.91f,.072f,.053f),Amber,.92f);
        Q sign=Yaw(-28);
        V crest=new V(0,3.62f,1.06f);
        Round(crest,new V(1.21f,1.23f,.33f),.311f,Hull,0,sign);
        Round(crest+sign*V.forward*.179f,new V(1.069f,1.091f,.105f),.261f,Black,0,sign);
        Cube(crest+sign*V.forward*.26f,new V(.746f,.21f,.04f),0xFF992F,1,sign);
        Cube(crest+sign*V.forward*.26f,new V(.21f,.749f,.04f),0xFF992F,1,sign);
        for(int k=-1;k<=1;k+=2)
            Cube(new V(k*1.986f,1.88f,.555f),new V(.127f,1.96f,.68f),Ivory);
        for(int shelf=0;shelf<3;shelf++)
        {
            float h=1.08f+shelf*.49f;
            Cube(new V(0,h-.05f,.525f),new V(3.83f,.072f,.278f),0xAA7449);
            for(int j=-5;j<=5;j++)
            {
                if(F()<.25f) continue;
                float x=j*.338f;
                if(j%3==0)
                {
                    Round(new V(x,h+.183f,.55f),new V(.32f,.36f,.168f),.044f,0xF3C58D);
                    Panel(x,h+.18f,.641f,.14f,.035f,Orange);
                    Panel(x,h+.18f,.643f,.035f,.14f,Orange);
                }
                else
                {
                    Round(new V(x,h+.12f,.551f),new V(.204f,.25f,.13f),.038f,0xFFDFB5);
                    Cube(new V(x,h+.251f,.55f),new V(.17f,.038f,.13f),Orange);
                    Panel(x,h+.11f,.624f,.179f,.061f,j%4==0?Teal:Orange);
                }
            }
        }
        Round(new V(.91f,1.106f,1.06f),new V(.657f,.274f,.35f),.071f,Ivory);
        Panel(.91f,1.106f,1.246f,.5f,.143f,Black);
        Panel(.91f,1.133f,1.247f,.42f,.017f,Ice,.7f);
        Lamp(d,2.3f,2.28f,new Color(1,.57f,.29f),5.3f,2.3f);
        Barrier(P(d,.48f,3.24f),new V(1.32f,.97f,4.21f),Bearing(d),"配给台");
    }
    void SpawnRobot(float d)
    {
        ClearBasis();
        Round(Up(.206f),new V(.61f,.73f,.37f),.226f,0xFBE5B4);
        Round(Up(.49f),new V(.3f,.29f,.33f),.091f,Steel);
        for(int k=-1;k<=1;k+=2)
            Round(new V(.367f*k,.232f,0),new V(.186f,.39f,.186f),.091f,Ivory,0,Q.Euler(0,0,18*k));
        Cube(new V(0,.26f,.201f),new V(.157f,.052f,.025f),Orange);
        Cube(new V(0,.26f,.201f),new V(.053f,.157f,.025f),Orange);
        var body=Commit("自动配给员",city);
        body.localPosition=P(d,.972f,2.975f);
        body.localRotation=Bearing(d)*Yaw(-90);
        Round(V.zero,new V(.772f,.562f,.469f),.218f,Ivory);
        Round(V.forward*.226f,new V(.632f,.45f,.147f),.181f,Black);
        for(int k=-1;k<=1;k+=2)
        {
            Round(new V(.134f*k,0,.304f),new V(.056f,.166f,.019f),.025f,Amber,.91f);
            Round(new V(.398f*k,0,0),new V(.12f,.311f,.236f),.06f,Hull);
        }
        var head=Commit("服务视窗",city,body);
        head.localPosition=Up(.722f);
        if(!robot)robot=head;
    }
    void Airlock(float d,bool hospital)
    {
        Local(d,0,0,hospital?180:0);
        Cube(new V(0,3.88f,-3),new V(13.2f,25,5.56f),Rib);
        Round(new V(0,2.07f,-.3f),new V(8.28f,5.16f,.79f),.8f,Steel);
        Round(new V(0,2.1f,.118f),new V(7.13f,4.83f,.25f),.65f,Dark);
        Round(new V(0,1.76f,.24f),new V(3.82f,3.84f,.147f),.42f,hospital?0xFF472C:Amber,.5f);
        Round(new V(0,1.7f,.331f),new V(3.71f,3.83f,.131f),.36f,Teal);
        for(int k=-1;k<=1;k+=2)
        {
            Round(new V(k*.78f,1.501f,.438f),new V(1.5f,3.27f,.162f),.18f,0x668796);
            if(!hospital){
                Round(new V(k*.78f,2.011f,.531f),new V(1.13f,.782f,.15f),.166f,Black);
                Panel(k*.78f,1.363f,.528f,1.507f,.084f,Orange,.36f);
            }
            Cube(new V(k*2.99f,2.391f,.377f),new V(.099f,3.79f,.135f),Amber,.86f);
        }
        Round(new V(0,3.954f,.292f),new V(4.12f,.57f,.5f),.21f,Steel);
        if(hospital)
        {
            IsolationSigns();
            Round(new V(0,1.243f,.698f),new V(.527f,.678f,.203f),.09f,Black);
            for(int j=-1;j<=1;j++)Panel(0,1.244f+j*.135f,.804f,.281f,.041f,Ice,.8f);
            Lamp(d-1.6f,2,0,new Color(.36f,.81f,1),5,2);
        }
        else for(int j=-4;j<=4;j++)
            Panel(j*.407f,3.961f,.55f,.32f,.25f,Amber,.47f);
    }

    // The door faces the walkway along local +Z. Printed signs use the opposite normal.
    void IsolationSigns()
    {
        var font=Resources.Load<Font>("Slate");
        var facing=basis*Yaw(180);
        const int white=0xFAFAF2, ink=0x10191C, gold=0xFFC32C;
        void Print(string s,float x,float y,float z,float w,float h,int c=white)
            =>Ward.PrintSign(transform,font,s,X(new V(x,y,z)),facing,w,h,c);

        // Hospital name above the lintel. The warning is lower, above the two leaves.
        Round(new V(0,3.954f,.552f),new V(4.04f,.49f,.04f),.17f,0x10534C,.13f);
        Panel(1.22f,3.954f,.58f,.27f,.087f,white,.16f);
        Panel(1.22f,3.954f,.581f,.087f,.27f,white,.16f);
        Print("第七环区传染病医院",-.19f,3.954f,.582f,2.36f,.25f);
        Round(new V(0,2.92f,.547f),new V(3.42f,.60f,.14f),.055f,ink);
        Panel(0,2.92f,.62f,3.32f,.50f,0xD82016,.22f);
        Print("高危隔离区",0,2.92f,.626f,2.06f,.36f);
        for(int k=-1;k<=1;k+=2)
        {
            for(int i=0;i<3;i++)
                Cube(new V(k*(1.14f+i*.18f),2.92f,.626f),new V(.084f,.335f,.005f),white,.16f,Q.Euler(0,0,k*22));
            // Separate markings on each leaf leave the centre reader unobstructed.
            Round(new V(k*.78f,2.015f,.544f),new V(1.32f,.87f,.124f),.075f,ink);
            // Tile the tape in one plane so each diagonal finishes flush at both edges.
            const int bands=19;
            V Edge(int i,float side)
            {
                float slant=i==0||i==bands?0:side*.033f;
                return X(new V(k*.78f+1.49f*(i/(float)bands-.5f)+slant,1.363f+side*.0525f,.528f));
            }
            for(int i=0;i<bands;i++)
            {
                bool dark=i%2==1;
                Face(Edge(i,-1),Edge(i+1,-1),Edge(i+1,1),Edge(i,1),
                     basis*V.forward,dark?ink:gold,dark?0:.12f);
            }
        }
        Biohazard(X(new V(.78f,2.015f,.615f)),facing);
        Print("警惕感染",-.78f,2.18f,.615f,1.18f,.232f,gold);
        Panel(-.78f,2.011f,.612f,1.1f,.014f,gold,.10f);
        Print("无关人员禁止入内",-.78f,1.86f,.615f,1.2f,.14f);
    }

    // Slate has no biohazard glyph. Rasterise the three crescents and broken
    // centre ring once, with mipmaps for the long, oblique approach in the rain.
    void Biohazard(V position,Q facing)
    {
        const int n=256;
        var pixels=new Color32[n*n];
        Color32 black=new Color32(12,16,17,255), yellow=new Color32(255,193,29,255);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f)/n*2-1, v=(y+.5f)/n*2-1;
            float edge=M.Max(-v-.83f,(v-.895f)*.5f+M.Abs(u)*.8660254f);
            if(edge>0)continue;
            u*=2f;v=(v+.24f)*2f;
            float r2=u*u+v*v;
            // Fold all three sectors onto the upward-facing lobe.
            float a=M.Max(v,.8660254f*M.Abs(u)-.5f*v);
            float across=M.Sqrt(M.Max(0,r2-a*a));
            float outer=r2-.86f*a+.43f*.43f;
            float inner=r2-1.16f*a+.58f*.58f;
            bool arm=outer<.59f*.59f && inner>.412f*.412f && r2>.013f && across>(a>.6f?.057f:.027f);
            bool ring=r2>.115f && r2<.213f && inner<.365f*.365f;
            pixels[y*n+x]=arm||ring?black:yellow;
        }
        var symbol=new Texture2D(n,n,TextureFormat.RGBA32,true){name="生物危害",wrapMode=TextureWrapMode.Clamp};
        symbol.SetPixels32(pixels);symbol.Apply(true,true);owned.Add(symbol);
        var sign=Ward.Sign(transform,position,facing,.87f,.87f);
        var image=sign.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        image.texture=symbol;image.raycastTarget=false;
    }

    void BuildVan()
    {
        ClearBasis();
        Round(Up(.48f),new V(1.41f,.597f,2.21f),.16f,0xEADBC4);
        Round(Up(.34f),new V(1.44f,.248f,2.31f),.1f,Rib);
        Round(Up(.75f),new V(1.42f,.204f,2.225f),.08f,Orange);
        Round(new V(0,.96f,.44f),new V(1.33f,.73f,1.182f),.212f,Ivory);
        Round(new V(0,1.07f,.5f),new V(1.36f,.374f,1.137f),.13f,Dark);
        Round(new V(0,1.32f,.5f),new V(1.35f,.097f,1.206f),.042f,Steel);
        for(int k=-1;k<=1;k+=2)
        {
            for(int j=-1;j<=1;j+=2)
            {
                Round(new V(.634f*k,.284f,j*.699f),new V(.571f,.571f,.285f),.283f,Dark,0,Yaw(k*90));
                Round(new V(.778f*k,.284f,j*.699f),new V(.308f,.308f,.038f),.15f,Hull,0,Yaw(k*90));
            }
            Cube(new V(.461f*k,.501f,-1.114f),new V(.357f,.08f,.034f),Amber,.96f);
            Cube(new V(.461f*k,.68f,1.121f),new V(.31f,.086f,.037f),Ivory,.97f);
        }
        Round(new V(0,1.042f,-.511f),new V(.723f,.64f,.786f),.264f,0xA1B1B5);
        Round(new V(-.423f,1.178f,-.511f),new V(.38f,.39f,.679f),.18f,Steel,0,Yaw(-90));
        Round(new V(-.77f,1.178f,-.511f),new V(.331f,.331f,.119f),.166f,Black,0,Yaw(-90));
        Round(new V(-.823f,1.178f,-.511f),new V(.185f,.185f,.046f),.089f,Ice,.81f,Yaw(-90));
        Round(new V(0,1.433f,.581f),new V(.152f,.12f,.146f),.06f,Amber,.88f);
        van=Commit("街道清消 / 07",city);
        var c=van.gameObject.AddComponent<BoxCollider>();
        c.size=new V(1.51f,1.422f,2.32f);c.center=Up(.715f);
        for(int i=0;i<428;i++)Billboard(new V(F(),F(),F()),1);
        var jet=Commit("水雾",rain,van,true);
        jet.localPosition=new V(-.851f,1.18f,-.511f);
        Drive();
    }
    void Drive()
    {
        float s=33.8f-10.8f*M.Cos(.17f*clock);
        van.localPosition=Point(s,1.46f);
        van.localRotation=Bearing(s);
        if(robot)robot.localRotation=Q.Euler(2+M.Sin(clock*1.9f)*4,-7+M.Sin(clock*.53f)*18,3);
    }

    void Billboard(V p,float mode,float scale=0)
    {
        int i=positions.Count;
        Color seed=new Color(F(),F(),scale>0?scale:F(),mode);
        for(int k=0;k<4;k++){positions.Add(p);randoms.Add(seed);}
        uvs.Add(new Vector2(-1,-1));uvs.Add(new Vector2(1,-1));
        uvs.Add(new Vector2(1,1));uvs.Add(new Vector2(-1,1));
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        indices.Add(i);indices.Add(i+2);indices.Add(i+3);
    }
    void Weather()
    {
        for(int i=0;i<(street?85:33);i++)
        {
            V p=street?Point(F(-35,151),F(-52,-6)):new V(F(-27,27),0,F(15,64));
            Billboard(p+Up(F(-21,-11)),2);
        }
        if(street)
        {
            for(int d=1;d<98;d+=4)Billboard(P(d,.22f,-3.61f),3,.81f);
            foreach(int d in new[]{10,71})
            {
                Billboard(P(d,3.58f,2.36f),3,1.28f);
                Billboard(P(d,2.79f,2.36f),3,.83f);
            }
        }
        if(!sun)
        {
            int count=street?20000:13200;
            for(int i=0;i<count;i++)Billboard(new V(F(),F(),F()),0);
        }
        Commit(sun?"低云":"降雨",rain,null,true);
    }

    // Render the city once more from just below deck level. No render callbacks
    // or global culling reversal. The reflection camera uses an upright frustum
    // with an oblique near plane and never sees the reflective mesh itself.
    void SetReflection()
    {
        mirror=Node("积水倒影").gameObject.AddComponent<Camera>();
        mirror.enabled=false;
        mirror.depth=-90;
        mirror.allowHDR=true;mirror.allowMSAA=false;
        mirror.clearFlags=CameraClearFlags.SolidColor;
        water=new RenderTexture(672,378,16,RenderTextureFormat.DefaultHDR)
        {
            name="Wet deck",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        water.Create();
        mirror.targetTexture=water;
        deck.SetTexture("_View",water);
    }
    void TrackReflection()
    {
        Camera eye=Camera.main;
        if(!eye || !eye.enabled || eye.transform.position.y<=.03f)
        {
            mirror.enabled=false;
            return;
        }
        mirror.enabled=true;
        mirror.depth=eye.depth-2;
        mirror.cullingMask=eye.cullingMask&~(1<<29);
        mirror.backgroundColor=eye.backgroundColor;
        mirror.aspect=eye.aspect;
        mirror.fieldOfView=M.Min(132f,eye.fieldOfView+4);
        mirror.farClipPlane=M.Min(240,eye.farClipPlane);
        mirror.nearClipPlane=.045f;
        var source=eye.transform;
        mirror.transform.SetPositionAndRotation(V.Reflect(source.position,V.up),
            Q.LookRotation(V.Reflect(source.forward,V.up),-V.Reflect(source.up,V.up)));
        var view=mirror.worldToCameraMatrix;
        V anchor=view.MultiplyPoint(new V(0,.015f,0));
        V normal=view.MultiplyVector(V.up).normalized;
        mirror.ResetProjectionMatrix();
        mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-V.Dot(normal,anchor)));
        // Project in Unity's canonical lower-left UV convention. URP handles
        // the native render-target flip itself when writing the texture.
        deck.SetMatrix(VP,mirror.projectionMatrix*view);
        deck.SetFloat(Clock,clock);
    }
    void LateUpdate()
    {
        if(!rain)return;
        clock+=Time.deltaTime;
        rain.SetFloat(Clock,clock);
        if(street)
        {
            Drive();
            TrackReflection();
        }
        for(int i=0;i<cabins.Count;i++)
        {
            var t=cabins[i];
            float y=M.Repeat((i%2==0?1:-1)*clock*(1.12f+.13f*(i%7))+i*17.2f+30,60)-30;
            V p=t.localPosition;p.y=y;
            t.localPosition=p;
        }
    }
}
