using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static UnityEngine.Mathf;

/// Procedural apartment. All coordinates in metres. Positive Z faces the ring.
public class House : MonoBehaviour
{
    public static House Make(Transform parent,int chapter,bool night)
    {
        var h = new GameObject("Residence   /   26–08").AddComponent<House>();
        h.transform.SetParent(parent,false);
        h.ch = chapter;
        h.dark = night;
        h.red = chapter == 3 && night;
        h.sun = chapter == 8;
        h.Build();
        return h;
    }

    public Vector3 P(string id) => Item(id).position;
    public Transform Item(string id) => map[id];
    public void Open(string id,bool open)
    {
        if(id=="closet") { Drive("bag",open); Drive("closetR",open); }
        if(id=="tin")Drive("tinSlide",open);
        Drive(id,open);
    }
    public void Snap(string id,bool open)
    {
        Open(id,open);
        foreach(var m in motions.Values)
            if(m.key==id || (id=="closet" && (m.key=="bag" || m.key=="closetR")) || (id=="tin" && m.key=="tinSlide")) m.Step(10);
    }

    sealed class Move
    {
        public string key;
        public Transform t;
        public V start,delta;
        public Q rot;
        public V angles;
        public float u,speed,delay;
        public bool go;
        public void Step(float dt)
        {
            if(!t || u==(go?1:0))return;
            if(delay>0 && (delay-=dt)>0)return;
            u=MoveTowards(u,go?1:0,dt*speed);
            float s = key=="bag"? u*u : u*u*(3-2*u);
            t.localPosition = start + delta*s;
            t.localRotation = rot * Q.Euler(angles*s);
        }
    }
    void Drive(string id,bool open)
    {
        if(motions.TryGetValue(id,out var m)) {
            m.go=open;
            m.delay = id=="bag" && open ? .29f
                : id=="tin" && open || id=="tinSlide" && !open ? .53f : 0;
        }
    }
    void Motion(string key,Transform t,V delta,V angles=default,float start=0,float speed=1.65f)
    {
        var m = new Move{key=key,t=t,start=t.localPosition,delta=delta,rot=t.localRotation,angles=angles,speed=speed,go=start==1};
        motions.Add(key,m);
        m.Step(10);
    }
    struct ECG { public Transform tip; public V origin; }
    readonly List<ECG> dots = new();
    Transform wheel;
    Transform actor, footShade;
    public void Ground(Transform feet)
    {
        actor=feet;
        if(!footShade)footShade=Shade(transform,O,red?1.37f:.96f,red?1.05f:.72f);
        LateUpdate();
    }
    void LateUpdate()
    {
        if(!footShade)return;
        bool visible=actor && actor.gameObject.activeInHierarchy;
        if(footShade.gameObject.activeSelf!=visible)footShade.gameObject.SetActive(visible);
        if(visible){
            V p=actor.position;
            p.y=transform.position.y+.033f;
            footShade.position=p;footShade.rotation=Q.Euler(0,actor.eulerAngles.y,0);
        }
    }
    Mesh shadeMesh;
    Material shadeMaterial;
    Transform Shade(Transform owner,V p,float w,float d)
    {
        if(!shadeMesh){
            shadeMesh=new Mesh{name="Footprint"};
            shadeMesh.vertices=new[]{v(-.5f,0,-.5f),v(-.5f,0,.5f),v(.5f,0,.5f),v(.5f,0,-.5f)};
            shadeMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            shadeMesh.triangles=new[]{0,1,2,0,2,3};shadeMesh.RecalculateNormals();owned.Add(shadeMesh);
            var m=shadeMaterial=new Material(Resources.Load<Shader>("Contact"));
            m.name="Soft contact";
            owned.Add(m);
        }
        var t=new GameObject("Contact").transform;
        t.SetParent(owner,false);t.localPosition=p;t.localScale=v(w,1,d);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=shadeMesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=shadeMaterial;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        return t;
    }
    void Update()
    {
        foreach(var m in motions.Values)m.Step(Time.deltaTime);
        float a=Repeat(Time.time*(red?1.55f:.88f),1);
        foreach(var d in dots)
        {
            float y=Pulse(a);
            d.tip.localPosition=d.origin+v((a-.5f)*.30f,y,0);
        }
        if(wheel)wheel.Rotate(0,0,Time.deltaTime*(sun?24:5)*(.7f+Sin(Time.time*.84f)));
    }
    static float Pulse(float t)=>.021f*Max(0,1-Abs(t-.23f)*18)
      -.03f*Max(0,1-Abs(t-.41f)*28)+.073f*Max(0,1-Abs(t-.45f)*30)
      -.046f*Max(0,1-Abs(t-.49f)*27)+.021f*Max(0,1-Abs(t-.67f)*13);

    int ch;
    bool dark,red,sun;
    static readonly V R=V.right,U=V.up,F=V.forward,O=V.zero;
    static V v(float x=0,float y=0,float z=0)=>new V(x,y,z);
    static Q ry(float y)=>Q.Euler(0,y,0);
    static Q rz(float z)=>Q.Euler(0,0,z);
    static Q rx(float x)=>Q.Euler(x,0,0);
    const string teal="264956",deep="15323E",navy="102832",ink="0D202C",aqua="527577",bronze="AA6444",clay="CA6734",cream="E4D3B4",linen="F7E9D3",brass="D0A16C",metal="*718589",lemon="!FFAE55",coal="202E34",glass="*344953",paper="F7E3C0";
    readonly Dictionary<string,Transform> map=new();
    readonly Dictionary<string,Move> motions=new();
    readonly List<UnityEngine.Object> owned=new();
    readonly System.Random rnd=new(943);
    float rand(float min,float max)=>(float)rnd.NextDouble()*(max-min)+min;
    Transform at;
    Transform Mark(string name,V center,float yaw=0,Transform parent=null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent ? parent : transform,false);
        t.localPosition=center;
        t.localRotation=ry(yaw);
        map.Add(name,t);
        return t;
    }
    void Begin(string key,V p,float yaw=0)=>at=Mark(key,p,yaw);
    void End()=>at=transform;
    void Hit(V p,V size)
    {
        var col=at.gameObject.AddComponent<BoxCollider>();
        col.center=p; col.size=size;
    }
    void LightAt(V p,float range,float intensity,string hex="FFB568",V dir=default,float angle=108)
    {
        var l=new GameObject("Bulb").AddComponent<Light>();
        l.transform.SetParent(at,false);
        l.transform.localPosition=p;
        if(dir!=O) { l.type=LightType.Spot; l.spotAngle=angle;l.innerSpotAngle=angle*.48f;l.transform.localRotation=Q.LookRotation(dir,Abs(dir.normalized.y)>.98f?F:U); }
        else l.type=LightType.Point;
        l.range=range; l.intensity=intensity;
        ColorUtility.TryParseHtmlString("#"+hex,out Color c);l.color=c;
    }

    // Static batches per articulated part, with a small grain-painted palette atlas.
    sealed class Batch
    {
        public readonly List<V> vertices=new(),normals=new();
        public readonly List<int> faces=new();
        public readonly List<Vector2> uv=new();
        public int Vertex(V p,V n,Vector2 tex)
        {
            int i=vertices.Count;
            vertices.Add(p);normals.Add(n);uv.Add(tex);return i;
        }
        public void Face(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
    }
    readonly Dictionary<(Transform,char),Batch> groups=new();
    readonly Dictionary<string,int> colors=new();
    Batch g;
    Vector2 from;
    float unit;
    void Select(string col)
    {
        char tag=col[0];
        if(tag!='!' && tag!='*' && tag!='@' && tag!='~')tag='.';
        if(!groups.TryGetValue((at,tag),out g)) groups.Add((at,tag),g=new Batch());
        if(tag=='@'){unit=1;from=Vector2.zero;return;}
        string hex=tag=='.'?col:col.Substring(1);
        if(!colors.TryGetValue(hex,out int idx)) colors.Add(hex,idx=colors.Count);
        from=new Vector2((idx%16+.04f)/16f,(idx/16+.04f)/16f);
        unit=.92f/16f;
    }
    int Pt(V p,V n,float u,float w)=>g.Vertex(p,n,from+new Vector2(u,w)*unit);
    void Flush()
    {
        int s=512;
        var atlas=new Texture2D(s,s,TextureFormat.RGBA32,false);
        atlas.name="Paint & linen";
        var pixels=new Color32[s*s];
        foreach(var pair in colors)
        {
            ColorUtility.TryParseHtmlString("#"+pair.Key,out Color c);
            int p=(pair.Value/16)*s*32+pair.Value%16*32;
            for(int j=0;j<32;j++)for(int i=0;i<32;i++)
            {
                Color x=c*rand(.952f,1.048f);x.a=1;pixels[p+j*s+i]=x;
            }
        }
        atlas.SetPixels32(pixels);atlas.Apply(false,true);owned.Add(atlas);
        var shared=new Dictionary<char,Material>();
        foreach(var pair in groups)
        {
            char type=pair.Key.Item2;
            if(!shared.TryGetValue(type,out var mat))
            {
                bool glow=type=='!';
                mat=new Material(Resources.Load<Material>(glow?"Glow":"Lit"));
                mat.name="Apartment • "+type;
                var tex=type=='@'?Resources.Load<Texture2D>("Drawing"):atlas;
                mat.SetTexture("_BaseMap",tex);
                mat.SetColor("_BaseColor",glow?new Color(3.2f,3.2f,3.2f,1):Color.white);
                if(!glow){mat.SetFloat("_Smoothness",type=='*'?.91f:.28f);mat.SetFloat("_Metallic",type=='*'?.17f:0);}
                if(type=='~'){
                    mat.SetFloat("_Smoothness",dark?.79f:.89f);
                    mat.SetFloat("_Metallic",dark?.06f:.16f);
                    if(dark){
                        mat.SetFloat("_EnvironmentReflections",0);
                        mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    }
                }
                shared.Add(type,mat);owned.Add(mat);
            }
            Batch b=pair.Value;
            Mesh mesh=new Mesh{name="Residence   "+type};
            if(b.vertices.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(b.vertices);mesh.SetNormals(b.normals);mesh.SetUVs(0,b.uv);mesh.SetTriangles(b.faces,0);
            var obj=new GameObject("Surface "+type);
            obj.transform.SetParent(pair.Key.Item1,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
            if(type=='!')mr.shadowCastingMode=ShadowCastingMode.Off;
            owned.Add(mesh);
        }
        groups.Clear();g=null;
    }
    void OnDestroy(){foreach(var x in owned)if(x)Destroy(x);}
    // On the bag's miniature photo, even a valid face can have a cross product
    // below Vector3.normalized's cutoff. Zero normals produce NaNs in HDR lighting.
    static bool TryFaceNormal(V a,V b,V c,out V n)
    {
        n=V.Cross(b-a,c-a);
        float length=n.magnitude;
        if(!(length>0f))return false;
        n/=length;
        return true;
    }
    void Triangle(V a,V b,V c,string col,V towards)
    {
        if(!TryFaceNormal(a,b,c,out V n))return;
        Select(col);
        if(V.Dot(n,towards)<0){n=-n;(b,c)=(c,b);}
        g.Face(Pt(a,n,0,0),Pt(b,n,1,0),Pt(c,n,.5f,1));
    }
    // a,b,c,d are left-bottom, right-bottom, right-top, left-top for front-facing cards.
    void Quad(V a,V b,V c,V d,string col,V towards)
    {
        if(!TryFaceNormal(a,b,c,out V n))return;
        Select(col);
        bool flip=V.Dot(n,towards)<0;
        if(flip)n=-n;
        int i=Pt(a,n,0,0),j=Pt(b,n,1,0),k=Pt(c,n,1,1),l=Pt(d,n,0,1);
        if(flip){g.Face(i,k,j);g.Face(i,l,k);}else{g.Face(i,j,k);g.Face(i,k,l);}
    }
    void Picture(V p,float width,float height,Q q)
    {
        V x=q*R*width*.5f,y=q*U*height*.5f;
        Quad(p-x-y,p+x-y,p+x+y,p-x+y,"@",q*(-F));
    }
    static readonly V[] axes={R,U,F,-R,-U,-F};
    void B(V p,V size,string col,float radius=0,Q q=default,bool solid=false)
    {
        if(q==default)q=Q.identity;
        if(solid)Hit(p,size);
        Select(col);
        V h=size*.5f;
        float r=Min(radius,Min(h.x,Min(h.y,h.z))*.96f);
        int div=r>0?3:1;
        var inside=h-V.one*r;
        for(int face=0;face<6;face++)
        {
            V n=axes[face],u=axes[(face+1)%3],w=V.Cross(n,u);
            float hu=Abs(V.Dot(u,h)),hw=Abs(V.Dot(w,h));
            V center=V.Scale(n,h);
            for(int j=0;j<=div;j++)for(int i=0;i<=div;i++)
            {
                float a=(i*2<=div?-1:1)*(i==0||i==div?hu:hu-r);
                float b=(j*2<=div?-1:1)*(j==0||j==div?hw:hw-r);
                V local=center+u*a+w*b;
                V norm=n;
                if(div>1){
                    V inner=V.Max(-inside,V.Min(inside,local));
                    norm=(local-inner).normalized;
                    local=inner+norm*r;
                }
                int k=Pt(p+q*local,q*norm,a/(2*hu)+.5f,b/(2*hw)+.5f);
                if(i>0 && j>0){g.Face(k-div-2,k-div-1,k);g.Face(k-div-2,k,k-1);}
            }
        }
    }
    void Rod(V a,V b,float r,string col,int n=10,float end=-1,bool caps=true)
    {
        if(end<0)end=r;
        V axis=(b-a).normalized;
        V u=V.Cross(axis,Abs(axis.y)>.95f?F:U).normalized,w=V.Cross(axis,u);
        Select(col);
        int bottom=Pt(a,-axis,.5f,.5f),top=Pt(b,axis,.5f,.5f);
        for(int i=0;i<=n;i++)
        {
            float t=2*PI*i/n;
            V radial=u*Cos(t)+w*Sin(t);
            V normal=(radial*(b-a).magnitude+axis*(r-end)).normalized;
            int k=Pt(a+radial*r,normal,(float)i/n,0);
            Pt(b+radial*end,normal,(float)i/n,1);
            Pt(a+radial*r,-axis,.5f+.49f*Cos(t),.5f+.49f*Sin(t));
            Pt(b+radial*end,axis,.5f+.49f*Cos(t),.5f+.49f*Sin(t));
            if(i>0){g.Face(k-4,k,k+1);g.Face(k-4,k+1,k-3);
                if(caps){g.Face(bottom,k+2,k-2);g.Face(top,k-1,k+3);}
            }
        }
    }
    void Disc(V p,float r,float h,string col,int n=24,float end=-1)=>Rod(p,p+U*h,r,col,n,end);
    void Ball(V c,V h,string col,int seg=9,int rings=6,Q q=default)
    {
        if(q==default)q=Q.identity;
        V Sample(int i,int j)
        {
            float phi=PI*(j/(float)rings-.5f),a=2*PI*(i+(j%2)*.5f)/seg;
            return c+q*V.Scale(h,v(Cos(a)*Cos(phi),Sin(phi),Sin(a)*Cos(phi)));
        }
        for(int k=0;k<rings;k++)for(int i=0;i<seg;i++)
        {
            V a=Sample(i,k),b=Sample(i+1,k),d=Sample(i,k+1),e=Sample(i+1,k+1);
            if(k>0)Triangle(a,b,d,col,a-c);
            if(k<rings-1)Triangle(b,d,e,col,e-c);
        }
    }

    void Build()
    {
        End();
        Shell();Child();Bedroom();Living();Kitchen();Entry();NightMarks();
        Flush();
    }
    // The marks line up in world space. The pipe terminates on a different
    // stud, so the player can test each explanation from the corridor.
    void NightMarks()
    {
        End();
        LightAt(v(-2.32f,1.72f,.34f),2.45f,2.14f,"FFD09F",v(.79f,-.71f,0),90);
        LightAt(v(-.04f,1.81f,.56f),3.0f,2.32f,"FFCE98",v(-1,-.73f,-.21f),96);
        for(int side=-1;side<=1;side+=2){
            Begin(side==-1?"wax":"reply",v(-1.5f+side*.083f,.902f,.28f),side*90);
            B(O,v(.63f,1.304f,.023f),"62878A",.011f);
            B(F*.013f,v(.58f,1.24f,.009f),"708F8C",.004f);
            for(int i=0;i<6;i++) B(v(-.219f,-.418f+.086f*i,.02f),v(.083f,.006f,.002f),bronze);
            for(int i=0;i<(side==-1?2:1);i++){
                V c=v(i*.107f-.037f,.038f,.022f);
                for(int k=0;k<17;k++){
                    float a=2*PI*k/17,b=2*PI*(k+1)/17;
                    Rod(c+v(.04f*Cos(a),.044f*Sin(a),0),c+v(.04f*Cos(b),.044f*Sin(b),0),.0042f,side==-1?"!F0A447":"!FBD5AB",5);
                }
            }
            if(side==-1){
                for(int j=0;j<5;j++) {
                    float a=PI*.5f+4*PI*j/5,b=a+PI*.8f;
                    V t=v(-.04f,.265f,.021f);
                    Rod(t+v(.068f*Cos(a),.068f*Sin(a),0),t+v(.068f*Cos(b),.068f*Sin(b),0),.005f,"!ED9D38",6);
                }
            }
            End();
        }
        Begin("pipe",v(-1.308f,.926f,-1.315f));
        for(int i=-1;i<=1;i+=2){
            Rod(v(0,-.927f,i*.129f),v(0,2.4f,i*.129f),.049f,metal,16);
            for(int j=0;j<5;j++)Rod(v(0,-.73f+j*.73f,i*.129f),v(0,-.679f+j*.73f,i*.129f),.066f,bronze,16);
        }
        End();
        Begin("dutySeat",v(-.969f,0,.25f),84);
        B(U*.412f,v(.486f,.079f,.495f),teal,.037f);
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
            Rod(v(a*.19f,.413f,b*.19f),v(a*.239f,.02f,b*.239f),.023f,metal);
        // The mended yellow blanket folded over the back.
        B(v(0,.672f,-.24f),v(.504f,.579f,.067f),deep,.032f);
        for(int i=0;i<10;i++){
            float x=(i-4.5f)*.052f,top=.994f+.012f*Sin(i*1.7f);
            float w=.018f*Sin(i*1.41f)+.012f*Cos(i*3.44f);
            B(v(x,top,-.246f),v(.067f,.064f,.182f),i%3==0?"D5914F":"ECB563",.029f);
            B(v(x,top-.232f,-.316f),v(.064f,.477f,.063f),"D89A59",.027f);
            B(v(x,top-.198f+w,-.168f+w*.55f),v(.063f,.446f,.060f),"EBAD60",.018f);
            B(v(x,top-.312f+w,-.135f+w*.55f),v(.055f,.023f,.011f),linen,.004f);
            for(int j=0;j<3;j++)Rod(v(x-.017f+.016f*j,top-.414f+w,-.16f),v(x-.017f+.016f*j,top-.45f+w-.007f*j,-.15f),.003f,linen,5);
        }
        End();
    }
    void Window(float left,float right,float lower=.24f)
    {
        // Concentric, bevelled pressure seal around a genuine opening.
        float mx=(left+right)*.5f,my=(lower+3.11f)*.5f;
        float hx=(right-left)*.5f-.2f,hy=(3.11f-lower)*.5f;
        V p=v(mx,my,4.48f);
        V Corner(int i,float add,float depth)
        {
            int quadrant=(i/11)%4;
            float a=quadrant*.5f*PI+(i%11)*PI/20;
            return p+v((quadrant==0 || quadrant==3?1:-1)*(hx-.51f)+(.51f+add)*Cos(a),
                (quadrant<2?1:-1)*(hy-.51f)+(.51f+add)*Sin(a),depth);
        }
        V Outer(int i)
        {
            int q=(i/11)%4;
            return v(q==0||q==3?right:left,q<2?3.31f:0,4.36f);
        }
        for(int i=0;i<44;i++){
            int k=(i+1)%44;
            V a=Corner(i,.18f,-.12f),b=Corner(k,.18f,-.12f);
            if(i%11!=10) Triangle(a,b,Outer(i),teal,-F);
            else Quad(a,b,Outer(k),Outer(i),teal,-F);
            void Band(float ext,float dep,float ext2,float dep2,string color)
            {
                V s=Corner(i,ext,dep),t=Corner(k,ext,dep);
                Quad(s,t,Corner(k,ext2,dep2),Corner(i,ext2,dep2),color,p-s-F);
            }
            Band(.18f,-.12f,.146f,-.17f,"62797A");
            Band(.146f,-.17f,.08f,-.17f,"BAC1B3");
            Band(.08f,-.17f,.025f,-.12f,"819596");
            Band(.025f,-.12f,.015f,-.08f,ink);
            Band(.015f,-.08f,0,.045f,deep);
            Band(0,.045f,0,.060f,"8CB0AB");
            Band(.00f,.06f,.02f,.16f,ink);
        }
        Hit(p-F*.065f,v(right-left,3.3f,.17f));
    }
    void Wall(V c,V size,string color)
    {
        B(c,size,color,.018f,default,true);
        V baseSize=v(size.x+.018f,.122f,size.z+.018f);
        B(v(c.x,.061f,c.z),baseSize,deep,.009f);
        B(v(c.x,3.19f,c.z),baseSize+v(.06f,.10f,.06f),teal,.035f);
    }
    void Shell()
    {
        B(v(0,-.095f,-.5f),v(14,.16f,10),ink,0,default,true);
        string[] tiles=dark ? new[]{"~223541","~213744","~233846","~1F3541"}
                            : new[]{"~42585D","~40585E","~435961","~435960"};
        for(int x=-7;x<7;x++)for(int z=-5;z<5;z++)
            B(v(x+.5f,-.025f,z),v(.999f,.05f,.999f),tiles[rnd.Next(4)],.0011f);
        B(v(0,3.42f,-.5f),v(14.3f,.24f,10.25f),"BCC7BA");
        Wall(v(-7.07f,1.65f,-.5f),v(.14f,3.32f,10.15f),teal);
        Wall(v(7.07f,1.65f,-.5f),v(.14f,3.32f,10.15f),teal);
        Wall(v(0,1.65f,-5.57f),v(14.05f,3.32f,.14f),"758C87");
        Wall(v(-4.25f,1.65f,-.65f),v(5.5f,3.32f,.16f),"7A8D8B");
        void Partition(float a,float b)=>Wall(v(-1.5f,1.65f,(a+b)*.5f),v(.16f,3.32f,b-a),teal);
        Partition(-5.5f,-3.41f);Partition(-1.89f,.79f);Partition(2.31f,4.5f);
        Door("childDoor",1.55f);
        Door("roomDoor",-2.65f);
        Wall(v(-6.05f,1.65f,4.44f),v(1.90f,3.301f,.16f),teal);
        Window(-5.10f,-1.5f);Window(-1.5f,3.62f,.34f);Window(3.62f,7,.58f);
        Wall(v(3.38f,1.65f,1.45f),v(.19f,3.32f,2.7f),deep);
        for(int i=0;i<4;i++)
        {
            float z=-4.7f+2.42f*i;
            B(v(0,3.30f,z),v(14.02f,.025f,.022f),aqua);
            B(v(-1.5f,3.2f,z),v(.38f,.19f,.48f),deep,.07f);
        }
        for(int i=0;i<3;i++)B(v(i*2.65f-.14f,3.29f,-.5f),v(.032f,.022f,10.02f),deep);
        foreach(float z in new[]{-4.8f,3.86f})
        {
            B(v(1,3.25f,z),v(2.5f,.13f,.32f),deep,.061f);
            B(v(1,3.18f,z),v(2.28f,.03f,.13f),dark?aqua:lemon,.013f);
        }
        if(!dark)
        {
            LightAt(v(-3.2f,2.3f,4.06f),6.9f,sun?6.8f:4.25f,sun?"FFD483":"9BDDFF",v(-.45f,-.54f,-1),128);
            LightAt(v(1.2f,2.37f,3.9f),6.6f,sun?7:4.55f,sun?"FFE099":"A7DFFF",v(-.2f,-.6f,-1),137);
        }
        else
        {
            LightAt(v(-4.2f,2.2f,4),5.5f,1.65f,"75C8FF");
            LightAt(v(-5.3f,1.87f,1.2f),2.6f,.39f,"A6D0E9");
            LightAt(v(.2f,1.65f,3.8f),5.5f,2.24f,"66BFFF");
        }
    }
    void Door(string id,float z)
    {
        V p=v(-1.5f,0,z);
        foreach(float d in new[]{-.76f,.76f})
        {
            B(p+v(0,1.26f,d),v(.28f,2.56f,.075f),deep,.027f);
            B(p+v(0,1.25f,d*.98f),v(.30f,2.5f,.028f),bronze,.01f);
        }
        B(p+U*2.935f,v(.18f,.74f,1.57f),teal,.026f,default,true);
        B(p+U*2.55f,v(.30f,.15f,1.63f),deep,.046f);
        B(p+U*2.472f,v(.18f,.016f,.6f),dark?"!E77940":lemon);
        B(p+U*.006f,v(.26f,.012f,1.52f),metal);
        for(int i=-1;i<=1;i+=2)B(p+v(i*.066f,.013f,0),v(.01f,.007f,1.49f),ink);
        Begin(id,p+U*1.2f);
        at=Mark(id+"Panel",O,0,at);
        B(O,v(.096f,2.43f,1.53f),aqua,.03f,default,true);
        B(O,v(.10f,2.17f,1.32f),teal,.044f);
        foreach(int i in new[]{-1,1}){
            B(v(i*.052f,-.09f,-.53f),v(.02f,.37f,.095f),ink,.009f);
            B(v(i*.068f,-.09f,-.53f),v(.038f,.29f,.045f),metal,.018f);
            B(v(i*.062f,.17f,-.53f),v(.018f,.016f,.052f),"!74E696");
        }
        Motion(id,at,F*1.49f,default,1,1.8f);
        End();
    }
    void Rug(V p,float r)
    {
        Disc(p,.99f*r,.014f,"924833",64);
        Disc(p+U*.014f,.982f*r,.007f,"C05F33",64);
        Disc(p+U*.021f,.878f*r,.002f,"E29B5F",64);
        Disc(p+U*.023f,.849f*r,.0015f,"CB6740",64);
        Disc(p+U*.0245f,.821f*r,.0015f,"DF8D54",64);
        Disc(p+U*.026f,.809f*r,.0015f,"C76034",64);
    }
    void Plant(V p,float scale=1)
    {
        V m=p+U*.18f*scale;
        Rod(p,m,.087f*scale,"D8C6A2",14,.115f*scale);
        Disc(m,.112f*scale,.01f*scale,"503E36",14);
        for(int i=0;i<17;i++)
        {
            float a=i*2.4f, length=rand(.13f,.27f);
            V side=v(Cos(a),0,Sin(a))*scale,wide=V.Cross(side,U)*rand(.046f,.078f);
            V root=m+U*rand(.052f,.135f)*scale;
            V mid=root+side*length*.48f+U*rand(.014f,.075f)*scale;
            V tip=root+side*length-U*(i%3==0?rand(.12f,.25f):rand(-.06f,.08f))*scale;
            Rod(m,root,.006f*scale,"576733",5);
            string color=i%2==1?"6D8E41":"486F3D";
            foreach(float s in new[]{-1f,1f})
            {
                V edge=mid+wide*s-U*.037f*scale;
                Triangle(root,mid,edge,color,U);Triangle(mid,tip,edge,color,U);
                Triangle(root,mid,edge,"355733",-U);Triangle(mid,tip,edge,"355733",-U);
            }
        }
    }
    void ECGBox(string id,V p,float yaw)
    {
        Begin(id,p,yaw);
        bool warn=red&&id=="heart";
        string signal=warn?"!FF2518":"!81E8A3";
        for(int k=0;k<2;k++){
            V a=v(.12f+.066f*k,-.19f,id=="heart"?-.012f:.073f),b=a-U*(.23f-.061f*k);
            Rod(a,b,.024f,metal);Rod(b,b+R*.34f,.024f,metal);
            Ball(b,V.one*.026f,metal);Rod(b+R*.32f,b+R*.36f,.034f,deep);
        }
        B(v(0,0,.04f),v(.66f,.44f,.16f),ink,.074f);
        B(O,v(.63f,.415f,.168f),"C0C6B8",.073f);
        B(v(-.066f,0,-.087f),v(.431f,.289f,.042f),ink,.02f);
        B(v(-.066f,0,-.11f),v(.393f,.251f,.011f),"102430",.005f);
        V screen=v(-.066f,0,-.118f);
        for(int i=0;i<48;i++){
            float a=i/48f,b=(i+1)/48f;
            Rod(screen+v((a-.5f)*.3f,Pulse(a)),screen+v((b-.5f)*.3f,Pulse(b)),.0032f,signal,4);
        }
        var t=at;
        at=Mark(id+" pulse",screen,0,t);
        Ball(O,V.one*.009f,signal,6,4);
        dots.Add(new ECG{tip=at,origin=screen});at=t;
        Rod(v(.221f,.081f,-.08f),v(.221f,.081f,-.113f),.052f,metal,16);
        Ball(v(.221f,.081f,-.119f),v(.037f,.037f,.025f),signal);
        Rod(v(.221f,-.081f,-.08f),v(.221f,-.081f,-.11f),.032f,aqua,16);
        LightAt(v(.221f,.081f,-.18f),warn?2.4f:.62f,warn?1.25f:.035f,warn?"FF211A":"A2FFD0");
        End();
    }

    void Chair(V p,float yaw,string color)
    {
        Q q=ry(yaw);
        foreach(float a in new[]{-.22f,.22f})foreach(float b in new[]{-.21f,.21f})
            Rod(p+q*v(a,0,b),p+q*v(a*.78f,.46f,b*.8f),.021f,metal,8,.029f);
        B(p+U*.44f,v(.51f,.092f,.5f),color,.043f,q);
        foreach(float a in new[]{-.16f,.16f})
            Rod(p+q*v(a,.4f,-.18f),p+q*v(a,.94f,-.27f),.016f,metal);
        B(p+q*v(0,.819f,-.266f),v(.48f,.355f,.081f),color,.039f,q*rx(-9));
        Hit(p+U*.33f,v(.45f,.66f,.45f));
    }
    void Child()
    {
        Rug(v(-4.52f,0,1.64f),1.39f);
        Begin("bed",v(-5.34f,.6f,.74f));
        B(v(-.736f,-.165f,0),v(1.61f,.165f,2.28f),deep,.054f);
        B(v(-.736f,-.022f,0),v(1.56f,.195f,2.18f),"DED3BE",.082f);
        B(v(-.736f,-.08f,-1.10f),v(1.68f,1.04f,.12f),teal,.05f);
        Hit(v(-.736f,-.25f,0),v(1.6f,.71f,2.27f));
        for(int i=0;i<4;i++)B(v(i%2==0?-1.43f:-.04f,-.38f,i<2?-1:1),v(.101f,.42f,.11f),bronze,.017f);
        Ball(v(-.72f,.135f,-.708f),v(.64f,.218f,.38f),"F6E6CE",10,5,ry(-8));
        // Stitched blanket. Alternate triangle direction on the folds.
        var pts=new V[9,8];
        for(int i=0;i<=8;i++)for(int j=0;j<=7;j++)
        {
            float x=i<7?-1.49f+i*.242f:i==7?.102f:.181f;
            float y=i<=6?.143f+rand(-.041f,.067f):i==7?.071f:-.229f;
            float z=-.53f+j*.214f+rand(-.084f,.079f);
            if(j==7) {z=1.221f;y-=.21f;}
            if(j==0)y+=.051f;
            pts[i,j]=v(x+rand(-.034f,.034f),y,z);
            if(i==0||j==0)continue;
            V a=pts[i-1,j-1],b=pts[i,j-1],c=pts[i,j],d=pts[i-1,j];
            string blue=i%3==0?"28567B":"32648C";
            V toward=U+R*.75f+F*.4f;
            if(i%2==0){
                Triangle(a,b,d,(i+j)%3==0?linen:blue,toward);
                Triangle(b,c,d,"305C7F",toward);
            }else{
                Triangle(a,b,c,blue,toward);
                Triangle(a,c,d,(i+2*j)%4==1?"DADBCF":"234B6D",toward);
            }
        }
        End();
        Begin("tin",v(-5.14f,.18f,1.41f),-90);
        Motion("tinSlide",at,R*.593f,default,0,1.61f);
        B(v(0,-.118f,.14f),v(.67f,.059f,.44f),"946346",.024f);
        B(v(0,-.015f,.14f),v(.663f,.245f,.43f),"396567",.029f);
        B(v(0,.107f,.14f),v(.654f,.014f,.416f),bronze,.005f);
        B(v(0,.116f,.14f),v(.626f,.015f,.392f),ink,.007f);
        for(int i=0;i<6;i++)
        {
            V p=v(rand(-.12f,.12f),.126f+.0015f*i,rand(.064f,.19f));
            Q q=ry(rand(-20,20));
            // One sixth of the same drawing, torn along the wax marks.
            Select("@");
            V normal=U;
            int corners=40;
            int center=Pt(p,U,(i%3+.5f)/3,(1-i/3+.5f)/2);
            for(int k=0;k<corners;k++) {
                float t=k%10*.1f;
                float x=k<10?t:k<20?1:k<30?1-t:0;
                float z=k<10?0:k<20?t:k<30?1:1-t;
                if(k%10!=0) {
                    float fray=Sin(17.12f*k+6*i)*.037f;
                    if((x==0&&i%3>0)||(x==1&&i%3<2))x+=fray;
                    if((z==0&&i<3)||(z==1&&i>=3))z+=fray;
                }
                Pt(p+q*v((x-.5f)*.184f,0,(z-.5f)*.184f),normal,(i%3+x)/3,(1-i/3+z)/2);
            }
            for(int k=0;k<corners;k++)g.Face(center,center+1+(k+1)%corners,center+1+k);
        }
        for(int i=0;i<32;i++)
        {
            V p=v(rand(-.312f,.312f),rand(-.116f,.1f),-.0758f);
            if(Abs(p.x)<.21f&&Abs(p.y)<.085f)continue;
            B(p,v(rand(.008f,.029f),rand(.003f,.009f),.001f),"B08359",0,rz(rand(-30,30)));
        }
        V hub=v(0,.025f,-.078f);
        Rod(hub-U*.119f,hub,.008f,cream,5);
        for(int i=0;i<4;i++){
            Q r=rz(90*i+28);
            Triangle(hub,hub+r*v(.106f,.027f),hub+r*v(.063f,-.022f),cream,-F);
        }
        Ball(hub-F*.004f,V.one*.014f,brass,7,4);
        at=Mark("tinLid",v(0,.13f,.355f),0,at);
        B(v(0,.014f,-.215f),v(.68f,.056f,.45f),"487372",.022f);
        B(v(0,-.009f,-.215f),v(.682f,.009f,.452f),brass,.004f);
        Motion("tin",at,O,v(87),0,1.35f);
        End();
        Desk();
        ECGBox("bedside",v(-6.875f,1.61f,2.53f),-90);
        Cupboard("hideA",v(-2.1f,.73f,.08f),90);
        Begin("mobile",v(-6.47f,3.251f,3.04f));
        Rod(O,-U*.53f,.004f,brass);Rod(v(-.44f,-.42f,.02f),v(.54f,-.65f,-.01f),.016f,brass);
        for(int i=0;i<3;i++){
            V pos=v(-.387f+i*.417f,-.71f-i*.134f-(i==1?.22f:0),0);
            Rod(pos+U*(i==1?.511f:.281f),pos,.004f,brass);
            Ball(pos,V.one*(i==1?.15f:i==0?.115f:.081f),i==1?clay:linen,7,5);
            if(i==1)Rod(pos-v(-.002f,.006f,0),pos+v(-.002f,.006f,0),.225f,brass,18);
        }
        End();
        for(int i=0;i<4;i++){
            V p=v(-5.87f+i*.98f,1.77f,-.546f);
            B(p,v(.70f,.875f,.05f),deep,.024f);
            B(p+F*.027f,v(.652f,.827f,.012f),"D9D1B8");
            if(ch<4 && i%2==0)Picture(p+F*.035f,.594f,.4f,ry(180));
            else B(p+F*.036f,v(.573f,.732f,.012f),aqua);
        }
    }
    void Desk()
    {
        B(v(-5.46f,.792f,3.932f),v(2.95f,.094f,.764f),aqua,.043f);
        Hit(v(-5.46f,.4f,3.932f),v(2.95f,.815f,.76f));
        B(v(-4.52f,.387f,3.954f),v(.713f,.744f,.672f),deep,.053f);
        B(v(-6.71f,.385f,3.924f),v(.23f,.752f,.681f),teal,.055f);
        for(int i=0;i<3;i++)
        {
            V p=v(-4.52f,.156f+i*.239f,3.613f);
            B(p,v(.64f,.214f,.070f),teal,.028f);
            B(p-F*.058f,v(.251f,.043f,.061f),metal,.021f);
        }
        B(v(-5.95f,1.59f,4.304f),v(2.0f,1.55f,.09f),"AC9D85",.04f);
        B(v(-5.94f,2.745f,4.021f),v(2.15f,1.052f,.641f),deep,.19f);
        for(int i=0;i<2;i++)
        {
            V p=v(-6.421f+i*.974f,2.745f,3.731f);
            B(p,v(.941f,.914f,.158f),teal,.073f);
            B(p+v(i==0?.382f:-.382f,0,-.102f),v(.055f,.295f,.075f),metal,.026f);
        }
        B(v(-5.95f,2.225f,3.893f),v(1.427f,.063f,.227f),ink,.028f);
        B(v(-5.95f,2.189f,3.893f),v(1.319f,.015f,.159f),dark?bronze:lemon);
        if(!dark)LightAt(v(-5.95f,2.135f,3.9f),2.181f,2.06f,"FFB455",-U,124);
        if(ch<4){
            for(int i=0;i<2;i++)
            {
                V p=v(-6.47f+i*.58f,1.64f+i*.167f,4.241f);
                Q q=rz(i==0?-5:7);
                B(p,v(.494f,.393f,.005f),paper,0,q);
                Picture(p-F*.005f,.467f,.314f,q);
                foreach(float side in new[]{-1f,1f})B(p+q*v(.211f*side,.171f,-.009f),v(.113f,.032f,.004f),cream,0,rz(side*36));
            }
        }
        Begin("art",v(-4.90f,.844f,4.04f));
        for(int i=0;i<3;i++)B(-U*.001f*i,v(.467f,.002f,.321f),paper,0,ry(8*i-6));
        Picture(U*.0016f,.448f,.302f,ry(-6)*rx(90));
        End();
        Chair(v(-5.73f,0,3.187f),-10,clay);
        Shade(transform,v(-5.73f,.006f,3.19f),1.49f,1.31f);
        Shade(transform,v(-4.52f,.006f,3.87f),1.82f,1.42f);
        Shade(transform,v(-5.31f,.031f,1.44f),1.58f,1.33f);
        V baseLamp=v(-6.11f,.841f,3.858f);
        Disc(baseLamp,.162f,.039f,clay,18,.135f);
        Rod(baseLamp,baseLamp+U*.513f,.016f,brass);
        Rod(baseLamp+U*.513f,baseLamp+v(.209f,.731f,-.028f),.016f,brass);
        V shade=baseLamp+v(.235f,.711f,-.034f);
        Ball(shade,V.one*.052f,bronze);
        Rod(shade,shade+v(.089f,-.147f,-.037f),.087f,clay,18,.199f);
        Rod(shade+v(.09f,-.148f,-.037f),shade+v(.093f,-.153f,-.039f),.176f,dark?brass:lemon,18);
        if(!dark){
            LightAt(shade+v(.133f,-.193f,-.042f),1.638f,.66f,"FF9343");
            LightAt(v(-5.71f,1.34f,3.37f),2.87f,.77f,"FFAA64",v(-.03f,-1,-.48f),111);
        }
        for(int i=0;i<4;i++)
        {
            B(v(-6.51f,.878f+i*.067f,3.95f),v(.425f,.065f,.268f),i%2==0?bronze:linen,.008f,ry(i*6));
        }
        Disc(v(-5.459f,.843f,4.101f),.062f,.148f,cream,12,.072f);
        for(int i=0;i<8;i++)
        {
            V a=v(-5.459f,.88f,4.101f),b=a+v(rand(-.064f,.064f),rand(.217f,.283f),rand(-.058f,.05f));
            Rod(a,b,.011f,i%2==1?clay:teal,6);Rod(b,b+U*.027f,.011f,brass,6,.002f);
        }
        B(v(-3.82f,.796f,4.195f),v(1.126f,.083f,.403f),cream,.039f);
        Plant(v(-3.99f,.841f,4.131f),.925f);
        V stem=v(-3.53f,.841f,4.132f);
        Disc(stem,.099f,.049f,brass);
        Rod(stem,stem+U*.471f,.011f,bronze);
        Begin("pin",stem+v(0,.465f,-.021f));wheel=at;
        for(int i=0;i<4;i++)
        {
            Q q=rz(15+i*90);
            V a=q*v(.195f,.09f,.006f),b=q*v(.168f,-.03f,-.03f),c=q*v(.114f,-.069f,.007f);
            Triangle(O,a,b,"FE923D",-F);Triangle(O,b,c,"B45525",-F);
            Triangle(O,b,a,bronze,F);Triangle(O,c,b,clay,F);
        }
        Ball(O,V.one*.023f,brass);
        End();
    }
    void Cupboard(string id,V p,float yaw)
    {
        Begin(id,p,yaw);
        B(U*.627f,v(1.23f,2.69f,.832f),deep,.102f,default,true);
        for(int i=-1;i<=1;i+=2)
        {
            V c=v(i*.29f,.621f,-.421f);
            B(c,v(.545f,2.483f,.114f),teal,.047f);
            B(c+v(-i*.181f,-.129f,-.076f),v(.043f,.418f,.05f),metal,.021f);
            for(int j=0;j<5;j++)B(c+v(0,.913f+j*.04f,-.06f),v(.316f,.017f,.011f),ink,.005f);
        }
        End();
    }

    void Bedroom()
    {
        Cupboard("hideB",v(-2.2f,.73f,-4.86f),180);
        Begin("closet",v(-4.7f,1.14f,-4.85f),180);
        var root=at;
        B(v(0,.184f,.486f),v(2.19f,2.61f,.114f),deep,.052f);
        Hit(v(0,.17f,.029f),v(2.18f,2.62f,.955f));
        foreach(float side in new[]{-1f,1f}){
            B(v(side*1.062f,.164f,0),v(.095f,2.61f,1.025f),teal,.039f);
            B(v(0,.164f+side*1.269f,0),v(2.17f,.086f,1.016f),teal,.038f);
        }
        B(v(0,-.63f,0),v(2.12f,.05f,.926f),aqua,.015f);
        B(v(0,.168f,0),v(2.12f,.047f,.926f),aqua,.015f);
        // Low-contrast cloth and a satin rail keep the cabinet from reading as a row of light bars.
        Rod(v(-1,1.15f),v(1,1.15f),.023f,"506267");
        string[] wool={"445961","7C7769","526768","496067","6D726C","586B70","7D786D","4E6265"};
        for(int i=0;i<8;i++)
        {
            float side=i<4?-1:1, x=side*(.407f+.161f*(i%4));
            V a=v(x,1.132f,.022f);
            Rod(a,a-U*.117f,.007f,brass);
            B(a-U*.156f,v(.064f,.058f,.421f),bronze,.024f);
            float height=rand(.55f,.736f);
            B(a-U*(.164f+height*.5f),v(.135f,height,.42f),wool[i],.055f,ry(rand(-2,2)));
            B(a+v(.009f,-.364f,-.20f),v(.099f,.348f,.042f),wool[i],.017f,rz(side*4));
        }
        // The small winter coat faces the player. The mended cuff and school patch
        // carry the visual emphasis without a glowing material or local spotlight.
        V neck=v(0,.956f,-.184f);
        Rod(neck+U*.184f,neck,.008f,brass);
        B(neck-U*.349f,v(.394f,.616f,.144f),"D77443",.067f);
        B(neck+v(0,-.322f,-.069f),v(.021f,.576f,.012f),"743D30",.005f);
        B(neck+v(0,-.06f,-.044f),v(.228f,.116f,.143f),"643932",.052f);
        for(int side=-1;side<=1;side+=2){
            Q slope=rz(side*8);
            V shoulder=neck+v(side*.184f,-.128f,-.013f);
            Rod(neck,shoulder,.012f,bronze);
            B(shoulder+slope*v(0,-.175f,0),v(.125f,.458f,.124f),"B95637",.056f,slope);
            B(shoulder+slope*v(0,-.367f,0),v(.127f,.067f,.124f),"633931",.022f,slope);
            if(side==1){
                V hem=shoulder+slope*v(0,-.371f,-.063f);
                for(int j=-2;j<=2;j++)Rod(hem+v(j*.011f,0,0),hem+v(j*.011f+.004f,.013f,0),.0015f,"D5A672",5);
            }
            B(neck+v(side*.067f,-.104f,-.106f),v(.121f,.079f,.044f),"C39261",.021f,rz(side*28));
            B(neck+v(side*.108f,-.476f,-.078f),v(.112f,.102f,.019f),"B96139",.009f);
            B(neck+v(side*.108f,-.429f,-.094f),v(.112f,.018f,.018f),"D17B42",.007f);
        }
        for(int b=0;b<4;b++){
            V a=neck+v(.002f+rand(-.002f,.002f),-.193f-b*.114f,-.081f);
            Rod(a,a-F*.015f,.014f,"C7A06A",12);
        }
        V patch=neck+v(-.108f,-.239f,-.08f);
        Rod(patch,patch-F*.011f,.045f,"364C57",15);
        for(int i=0;i<5;i++){
            float a=PI*.5f+4*PI*i/5,b=a+PI*.8f;
            Rod(patch+v(.033f*Cos(a),.033f*Sin(a),-.013f),patch+v(.033f*Cos(b),.033f*Sin(b),-.013f),.0025f,"D6A769",6);
        }
        for(int i=0;i<6;i++){
            B(v(-.669f,-.562f+i*.086f),v(.602f,.082f,.468f),i%3==0?"878176":aqua,.039f);
            B(v(.075f,-1.016f+i*.061f),v(1.721f,.061f,.6f),i%2==0?teal:deep,.018f);
        }
        for(int i=-1;i<=1;i+=2)
        {
            at=Mark(i<0?"closetL":"closetR",v(i*.521f,.16f,-.551f-(i<0?.107f:0)),0,root);
            B(O,v(1.04f,2.496f,.097f),"41636A",.046f);
            B(v(0,0,-.043f),v(.887f,2.244f,.041f),teal,.018f);
            B(v(-i*.365f,-.09f,-.101f),v(.061f,.467f,.074f),"53686D",.029f);
            Motion(i<0?"closet":"closetR",at,v(i*.701f),default,0,1.44f);
        }
        Begin("bag",v(-4.7f,.512f,-4.458f),180);
        Motion("bag",at,v(.074f,-.474f,.653f),v(-16,-13,0),0,2.34f);
        B(v(0,.155f,0),v(.585f,.304f,.301f),bronze,.045f);
        B(v(0,.286f,.013f),v(.591f,.064f,.319f),"C78556",.028f);
        for(int i=-1;i<=1;i+=2){
            V a=v(-.111f,.306f,i*.107f),b=v(-.082f,.425f,i*.081f);
            Rod(a,b,.012f,cream);Rod(v(-a.x,a.y,a.z),v(-b.x,b.y,b.z),.012f,cream);Rod(b,v(-b.x,b.y,b.z),.012f,cream);
        }
        for(int i=0;i<3;i++)
            B(v(-.103f,.315f+i*.034f,-.029f),v(.302f,.083f,.19f),i%2==1?"9C9686":"607D86",.04f,rz(-11));
        Rod(v(.124f,.312f),v(.151f,.453f),.034f,clay,6);
        Rod(v(.151f,.453f),v(.157f,.489f),.031f,cream,6,.006f);
        Rod(v(.157f,.489f),v(.159f,.502f),.008f,ink,6,.001f);
        // Tiny instant print, a child's red satchel seen from behind.
        at=Mark("photo",v(.074f,.194f,-.174f),0,at);
        at.localRotation=rz(-9)*rx(8);
        B(O,v(.209f,.229f,.008f),linen);
        B(v(0,.014f,-.005f),v(.188f,.171f,.003f),"638799");
        // The bridge is recognizable here from the lamp line and yellow paint.
        for(int i=0;i<6;i++){
            float x=-.079f+.031f*i;
            float h=rand(.044f,.089f);
            B(v(x,h*.5f,-.0075f),v(.028f,h,.001f),i%2==0?"30586A":"427185");
            B(v(x,h-.008f,-.0083f),v(.028f,.002f,.0005f),"8DBDCC");
            for(int j=0;j<4;j++)for(int k=0;k<3;k++){
                int n=i*27+j*5+k;
                if(n%4==1)continue;
                B(v(x+(k-1)*.0074f,h-.014f-j*.0075f,-.0084f),v(.0038f,.003f,.0005f),n%5==0?"FFDAAA":"8CA8B4");
            }
        }
        B(v(0,.001f,-.009f),v(.188f,.012f,.001f),"234957");
        B(v(0,.005f,-.010f),v(.188f,.0019f,.0007f),"F6C58C");
        for(int i=0;i<9;i++)B(v((i-4)*.022f,.011f,-.009f),v(.0018f,.016f,.001f),"264654");
        B(v(0,.019f,-.009f),v(.188f,.0018f,.001f),"A1CED9");
        B(v(0,-.0355f,-.010f),v(.188f,.069f,.001f),"536676");
        B(v(0,-.034f,-.011f),v(.188f,.005f,.0008f),"F0AF48");
        for(int s=-1;s<=1;s+=2){
            B(v(.031f*s,-.046f,-.012f),v(.016f,.046f,.003f),"D9B575",.0014f,rz(s*10));
            B(v(.03f*s,-.039f,-.014f),v(.006f,.041f,.001f),teal,.00045f,rz(s*7));
            Ball(v(.0305f*s,.002f,-.014f),v(.0045f,.008f,.002f),"D6A48C");
        }
        B(v(0,-.044f,-.012f),v(.052f,.052f,.002f),cream,.001f);
        Ball(v(0,-.008f,-.013f),v(.025f,.018f,.003f),"DCAD8A");
        Ball(v(0,.009f,-.017f),v(.033f,.032f,.003f),"3E302B",13,9);
        for(int i=-2;i<=2;i++)Ball(v(i*.011f,.021f-Abs(i)*.004f,-.020f),v(.008f,.018f,.001f),i%2==0?"4B3931":"47352F",7,5,rz(22));
        Ball(v(0,-.026f,-.019f),v(.027f,.009f,.002f),"F9D592");
        B(v(0,-.052f,-.015f),v(.048f,.036f,.004f),"AD492A",.002f);
        B(v(0,-.041f,-.018f),v(.046f,.010f,.001f),"DE7643",.0005f);
        B(v(0,-.057f,-.018f),v(.031f,.017f,.001f),linen);
        for(int s=-1;s<=1;s+=2){
            float x=.006f*s;
            for(int j=-1;j<=1;j++)if(j!=0||s==1)
                B(v(x,-.057f+j*.0053f,-.019f),v(.007f,.00155f,.0006f),teal);
            for(int j=-1;j<=1;j+=2)
                B(v(x+j*.0036f,-.057f,-.019f),v(.0015f,.0117f,.0006f),teal);
        }
        Begin("drawer",v(-6.38f,.64f,-1.83f),-90);
        B(v(0,.194f,.117f),v(1.82f,.081f,.967f),aqua,.038f);
        B(v(0,-.313f,.131f),v(1.69f,.644f,.793f),deep,.041f);
        Hit(v(0,-.211f,.096f),v(1.804f,.874f,.939f));
        for(int i=0;i<2;i++){
            V center=v(0,-.465f+.271f*i,-.268f);
            B(center,v(1.592f,.239f,.09f),teal,.029f);
            B(center-F*.075f,v(.422f,.036f,.068f),metal,.015f);
        }
        at=Mark("slide",v(0,.057f,-.259f),0,at);
        B(O,v(1.6f,.188f,.109f),teal,.026f);
        B(-F*.08f,v(.422f,.036f,.068f),metal,.015f);
        B(v(0,-.071f,.31f),v(1.566f,.035f,.586f),bronze,.012f);
        for(int i=-1;i<=1;i+=2)B(v(i*.77f,0,.328f),v(.041f,.158f,.614f),teal,.011f);
        Motion("drawer",at,-F*.477f);
        at=Mark("note",v(0,-.047f,.247f),0,at);
        B(v(0,.032f,0),v(.307f,.067f,.363f),bronze,.014f,ry(6));
        B(v(0,.037f,-.013f),v(.294f,.049f,.343f),paper,.009f,ry(6));
        B(v(.069f,.068f,0),v(.011f,.007f,.369f),clay,0,ry(6));
        End();
        V bed=v(-4.115f,0,-1.458f);
        B(bed+U*.29f,v(2.294f,.536f,1.32f),deep,.067f,default,true);
        B(bed+U*.562f,v(2.241f,.174f,1.336f),linen,.082f);
        B(bed+v(.272f,.651f,0),v(1.765f,.173f,1.349f),"507A84",.084f);
        B(bed+v(.91f,.692f,0),v(.316f,.107f,1.371f),teal,.049f);
        Ball(bed+v(-.81f,.692f,0),v(.293f,.125f,.54f),paper);
        B(v(-4.076f,1.615f,-.94f),v(2.666f,.116f,.36f),deep,.04f);
        B(v(-4.076f,1.55f,-.957f),v(2.144f,.037f,.065f),dark?deep:lemon,.016f);
        for(int i=0;i<12;i++)B(v(-4.921f+i*.121f,1.884f,-.985f),v(.108f,.421f,.274f),i%3==1?teal:cream,.011f);
        Plant(v(-3.046f,1.684f,-.94f),1.2f);
        LightAt(v(-4.157f,2.519f,-3.046f),4.516f,dark?.51f:4.315f,dark?"94C1D6":"FFD8A9");
        B(v(-4.193f,3.209f,-3.084f),v(1.69f,.132f,.353f),deep,.049f);
        B(v(-4.193f,3.132f,-3.084f),v(1.525f,.036f,.167f),dark?aqua:lemon,.016f);
    }

    void Frame(V p,float yaw,float w,float h,bool fill=false,float tilt=0)
    {
        Q q=ry(yaw)*rx(tilt);
        B(p,v(w,h,.046f),metal,.016f,q);
        B(p-q*F*.025f,v(w-.037f,h-.037f,.009f),ink,.004f,q);
        B(p-q*F*.033f,v(w-.078f,h-.078f,.012f),fill?paper:"4C5C5F",.005f,q);
        if(fill)Picture(p-q*F*.041f,w-.095f,(w-.095f)*.655f,q);
        else{
            B(p-q*F*.041f,v(w-.103f,h-.103f,.003f),"3C4C50",0,q);
            foreach(float j in new[]{-1f,1f}){
                B(p+q*v(j*(w*.5f-.045f),0,-.045f),v(.019f,.023f,.004f),metal,0,q);
            }
        }
        if(tilt!=0){
            Rod(p+q*F*.03f,p+ry(yaw)*v(0,-h*.5f,.154f),.022f,coal,4,.038f);
        }
    }
    void Living()
    {
        Rug(v(.583f,0,1.531f),1.632f);
        Begin("sofa",v(.969f,0,3.651f),-6);
        foreach(float x in new[]{-.841f,.841f})foreach(float z in new[]{-.36f,.36f})
            Rod(v(x,.022f,z),v(.92f*x,.324f,.82f*z),.042f,bronze,7,.056f);
        B(U*.304f,v(2.25f,.244f,.961f),deep,.12f);
        B(v(0,.72f,.408f),v(2.193f,.862f,.27f),teal,.129f,rx(8));
        Hit(v(0,.49f,.021f),v(2.171f,1,.931f));
        foreach(float x in new[]{-1f,1f}){
            B(v(x*.459f,.482f,-.101f),v(.901f,.168f,.739f),"385967",.078f);
            B(v(x*.941f,.591f,0),v(.289f,.551f,1.042f),teal,.127f);
            B(v(x*.621f,.785f,.132f),v(.459f,.423f,.143f),x>0?bronze:aqua,.061f,rx(17)*rz(x*-19));
        }
        End();
        V pole=v(2.37f,0,3.552f);
        Disc(pole,.261f,.056f,deep);Rod(pole,pole+U*1.71f,.029f,metal);
        Rod(pole+U*1.562f,pole+U*1.806f,.36f,teal,20,.189f);
        Disc(pole+U*1.556f,.314f,.01f,dark?aqua:lemon);
        if(!dark)LightAt(pole+U*1.473f,2.52f,.97f,"FFD38B",-U,130);
        // Storage below the warning beacon.
        V sideboard=v(2.932f,0,1.465f);
        B(sideboard+U*.399f,v(.682f,.766f,2.59f),navy,.095f,default,true);
        B(sideboard+U*.78f,v(.701f,.088f,2.592f),teal,.043f);
        for(int i=0;i<4;i++){
            V p=sideboard+v(-.332f,.417f,(i-1.5f)*.598f);
            B(p,v(.107f,.61f,.581f),teal,.047f);
            B(p+v(-.067f,.129f,i%2==0?.193f:-.193f),v(.052f,.174f,.043f),metal,.021f);
        }
        Plant(v(2.875f,.828f,.414f),1.01f);
        Shade(transform,v(2.782f,.007f,1.486f),1.79f,4.57f);
        Shade(transform,v(.89f,.007f,3.456f),3.69f,2.21f);
        Shade(transform,v(2.37f,.006f,3.552f),.93f,.91f);
        // Rebated wall panels. Enough separation to read the silhouette at night.
        foreach(float z in new[]{.994f,2.31f}){
            B(v(3.276f,1.69f,z),v(.032f,2.96f,1.279f),teal,.014f);
            B(v(3.252f,1.69f,z),v(.031f,2.931f,1.256f),deep,.014f);
        }
        if(!red){
            Frame(v(2.902f,1.068f,1.586f),100,.574f,.48f,ch<4,12);
            Frame(v(2.825f,.993f,2.114f),83,.316f,.329f,ch<4,11);
        }else{
            Frame(v(2.368f,.245f,1.116f),93,.347f,.436f,false,12);
            Frame(v(2.319f,.217f,.741f),83,.329f,.357f,false,10);
            Frame(v(1.275f,.061f,.933f),106,.425f,.293f,false,90);
            Frame(v(.403f,.178f,.672f),-94,.351f,.282f,false,14);
            Shade(transform,v(2.319f,.006f,.928f),.68f,1.73f);
            Shade(transform,v(.403f,.032f,.672f),.56f,.71f);
            Shade(transform,v(1.274f,.031f,.935f),.76f,.81f);
        }
        ECGBox("heart",v(3.212f,1.59f,.426f),90);
        if(red){
            LightAt(v(1.421f,1.367f,.442f),3.2f,2.14f,"FF291F");
            LightAt(v(1.12f,1.94f,2.89f),3.1f,1.43f,"8CD3FF");
            LightAt(v(.022f,1.17f,1.625f),1.78f,.169f,"FFD8AA");
        }
        Begin("crumbs",v(.596f,0,1.54f));
        for(int i=0;i<94;i++)
        {
            float a=rand(0,2*PI),r=rand(.586f,2.008f);
            V p=v(Sin(a)*r,(r<1.65f?.031f:.003f)+rand(0,.009f),Cos(a)*r);
            if(p.z>1.49f || p.x>1.972f)continue;
            Q q=ry(rand(0,360));
            float w=rand(.034f,.157f),h=rand(.019f,.091f);
            V l=p-q*R*w,m=p+q*F*h,k=p+q*R*w,n=p-q*F*h;
            V t=p+U*rand(.001f,.021f);
            string col=i%5==0?cream:paper;
            Triangle(l,m,t,col,U); Triangle(m,k,t,col,U);Triangle(k,n,t,col,U);Triangle(n,l,t,col,U);
            if(i%4==0)
            {
                Select("@");
                float u=rand(.1f,.67f),v0=rand(.15f,.68f);
                g.Face(Pt(l+U*.0007f,U,u,v0),Pt(m+U*.0007f,U,u+.17f,v0+.32f),Pt(t+U*.0007f,U,u+.15f,v0));
            }
        }
        at.gameObject.SetActive(red||ch==7);
        End();
        V table=v(1,.75f,-2.83f);
        Mark("table",table);
        B(table-U*.042f,v(1.764f,.092f,1.139f),"9E654C",.043f);
        B(table-U*.013f,v(1.739f,.044f,1.107f),"CE9771",.019f);
        foreach(float i in new[]{-1f,1f})foreach(float j in new[]{-1f,1f}){
            V a=table+v(i*.759f,-.745f,j*.432f),b=table+v(i*.681f,-.069f,j*.36f);
            Rod(a,b,.04f,deep,8,.051f);
            Rod(a,a+U*.06f,.044f,metal);
        }
        Hit(table-U*.36f,v(1.68f,.735f,1.091f));
        Chair(v(1,0,-3.66f),0,teal);Chair(v(1,0,-2),180,clay);
        foreach(int i in new[]{-1,1}){
            V a=table+v(0,.014f,i*.291f);
            B(a,v(.724f,.007f,.413f),i==1?"947663":"68807E",.003f);
            Rod(a+v(.262f,.018f,i*.113f),a+v(.262f,.018f,-i*.063f),.008f,metal,8);
            Ball(a+v(.261f,.017f,-i*.077f),v(.023f,.009f,.043f),metal);
            Cup(a+v(-.399f,.003f,i*.025f),i==1?clay:cream,i==1?180:0);
        }
        Plant(table+v(.637f,.011f,0),.627f);
        Shade(transform,table+v(.637f,.0127f,0),.317f,.302f);
        Shade(transform,v(.976f,.004f,-2.87f),3.53f,3.88f);
        Shade(transform,v(1.012f,.004f,-2.01f),1.28f,1.35f);
        Shade(transform,v(1.012f,.004f,-3.66f),1.28f,1.35f);
        Shelf();
        Begin("plate",table+v(0,.021f,.306f),180);
        Plate(true);
        Begin("hers",table+v(0,.021f,-.306f));
        Plate(false);
        End();
        V lamp=v(1,2.059f,-2.83f);
        Rod(lamp+U*.127f,lamp+U*1.235f,.011f,coal);
        Disc(lamp+U*.182f,.061f,.089f,brass);
        Rod(lamp,lamp+U*.209f,.373f,clay,24,.142f);
        Disc(lamp-U*.014f,.319f,.016f,dark?bronze:lemon,24);
        Disc(lamp-U*.019f,.238f,.012f,dark?cream:"!FFDE9A");
        LightAt(lamp-U*.108f,3.837f,dark?.54f:3.43f,"FFB365",-U,112);
    }
    void Shelf()
    {
        // The two prints are gone on the player's return, their frames remain.
        V p=v(-.683f,1.241f,-5.309f);
        B(p,v(1.263f,2.518f,.331f),deep,.133f);
        B(p+v(0,.054f,.142f),v(1.107f,2.219f,.113f),"66534A",.055f);
        for(int i=0;i<3;i++){
            V c=p+v(0,-.455f+i*.709f,.239f);
            B(c,v(1.251f,.099f,.481f),teal,.045f);
            B(c+v(0,-.049f,.143f),v(.871f,.021f,.083f),dark?bronze:lemon,.009f);
            if(i>0&&!dark)LightAt(c+v(0,-.101f,.128f),1.203f,.59f,"FFA957",v(0,-1,-.21f),119);
        }
        for(int i=0;i<2;i++)B(p+v((i-.5f)*.592f,-.845f,.27f),v(.564f,.671f,.211f),teal,.049f);
        Plant(v(-.344f,.839f,-5.021f),1.211f);
        Frame(v(-.971f,1.064f,-5.006f),167,.437f,.423f,ch<4,9);
        Frame(v(-.411f,1.762f,-5.014f),182,.381f,.432f,ch<4,8);
        for(int i=0;i<4;i++){
            V a=v(-1.111f+i*.122f,1.715f,-4.987f);
            B(a,v(.103f,.341f,.224f),i==2?bronze:i%2==0?cream:aqua,.009f);
            B(a+v(0,-.114f,.113f),v(.104f,.019f,.004f),brass);
        }
        B(v(1.109f,1.419f,-5.484f),v(2.171f,2.721f,.118f),"4B6970",.056f);
        B(v(1.109f,1.435f,-5.431f),v(2.092f,2.603f,.061f),"627879",.03f);
        for(int i=0;i<5;i++){
            float x=1.878f+i*.057f;
            B(v(x,1.409f,-5.391f),v(.025f,2.514f,.027f),"536C6A",.012f);
        }
        if(!dark)LightAt(v(-.142f,1.494f,-4.565f),2.664f,sun?1.86f:1.02f,"FFB466");
    }
    void Cup(V p,string col,float yaw)
    {
        Shade(at,p+U*.002f,.273f,.263f);
        Disc(p,.056f,.132f,col,20,.068f);
        Disc(p+U*.132f,.057f,.002f,"533323");
        Rod(p+ry(yaw)*v(.062f,.03f),p+ry(yaw)*v(.099f,.042f),.011f,col);
        Rod(p+ry(yaw)*v(.099f,.042f),p+ry(yaw)*v(.099f,.105f),.011f,col);
        Rod(p+ry(yaw)*v(.099f,.105f),p+ry(yaw)*v(.062f,.109f),.011f,col);
    }
    void Plate(bool mine)
    {
        var parent=at;
        Shade(at,-U*.001f,.649f,.649f);
        Disc(O,.127f,.019f,linen,32,.186f);
        Disc(U*.019f,.175f,.002f,brass,32);
        Disc(U*.021f,.168f,.004f,cream,32);
        B(v(-.039f,.036f,.06f),v(.181f,.021f,.112f),"BD7141",.009f,ry(-12));
        B(v(-.039f,.041f,.06f),v(.156f,.016f,.095f),"F5C479",.008f,ry(-12));
        at=Mark(mine?"egg":"herEgg",v(-.042f,.029f,-.054f),0,parent);
        Egg();at.gameObject.SetActive(ch==1||ch==3);
        if(mine){
            at=Mark("extra",v(.084f,.041f,.024f),30,parent);
            Egg();at.gameObject.SetActive(ch==1);
        }
        End();
    }
    void Egg()
    {
        for(int i=0;i<5;i++)
        {
            float a=i*PI*.4f;
            Ball(v(.029f*Cos(a),0,.024f*Sin(a)),v(.058f,.009f,.048f),linen,8,4);
        }
        Ball(v(.005f,.011f,-.001f),v(.038f,.023f,.034f),"FEA21D",10,6);
        Ball(v(.017f,.03f,-.005f),v(.006f,.003f,.009f),paper,6,4);
    }

    void Kitchen()
    {
        Begin("stove",v(6.428f,.911f,-2.47f),90);
        B(v(.24f,-.482f,.149f),v(2.862f,.831f,.823f),navy,.064f);
        Hit(v(.24f,-.46f,.147f),v(2.897f,.91f,.871f));
        B(v(.24f,-.078f,.122f),v(2.94f,.107f,.889f),"C8B9A1",.049f);
        B(v(.24f,-.014f,.117f),v(.915f,.031f,.593f),glass,.014f);
        for(int i=0;i<4;i++)
        {
            V a=v((i-1.5f)*.67f+.24f,-.478f,-.274f);
            B(a,v(.628f,.633f,.121f),teal,.052f);
            B(a+v(0,.205f,-.077f),v(.311f,.041f,.049f),metal,.021f);
        }
        for(int i=0;i<5;i++)
        {
            V a=v(.204f+(i-2)*.581f,1.603f,.298f);
            B(a,v(.566f,1.201f,.487f),deep,.061f);
            B(a-F*.24f,v(.518f,1.138f,.104f),teal,.049f);
            B(a+v(0,-.421f,-.317f),v(.224f,.041f,.056f),metal,.017f);
        }
        B(v(.24f,.99f,.243f),v(2.813f,.053f,.149f),dark?bronze:lemon,.019f);
        if(!dark)LightAt(v(.065f,.912f,.197f),2.915f,2.23f,"FFC484",v(0,-1,-.42f),116);
        for(int i=0;i<4;i++)
        {
            V a=v(-.983f+i*.147f,-.021f,.35f);
            Disc(a,.06f,.198f,cream,14);Disc(a+U*.192f,.064f,.037f,i==0?clay:teal,14);
            Disc(a+U*.077f,.061f,.043f,bronze,14);
        }
        Cup(v(-.843f,-.021f,-.068f),aqua,0);
        B(v(1.094f,.134f,.182f),v(.513f,.325f,.396f),cream,.097f);
        for(int i=-1;i<=1;i+=2)B(v(1.094f,.296f,.18f+i*.063f),v(.316f,.012f,.063f),ink,.005f);
        B(v(1.095f,.113f,-.021f),v(.337f,.071f,.024f),deep,.009f);
        B(v(1.21f,.116f,-.039f),v(.035f,.015f,.01f),lemon);
        Disc(O,.211f,.011f,!dark&& (ch==1 || ch==8)?"!F16427":metal,28);
        Disc(v(.52f,0,.13f),.148f,.013f,metal,24);
        Disc(v(.52f,.013f,.13f),.131f,.003f,coal,24);
        Disc(U*.012f,.178f,.056f,coal,32,.221f);
        Disc(U*.069f,.212f,.002f,"182027",32);
        Rod(v(-.116f,.054f,-.16f),v(-.252f,.108f,-.385f),.032f,coal,10,.027f);
        Rod(v(-.116f,.054f,-.16f),v(-.171f,.076f,-.245f),.028f,metal);
        Begin("panEgg",v(6.428f,.988f,-2.47f));Egg();at.gameObject.SetActive(ch==1);
        Begin("bin",v(6.526f,.684f,-.705f),90);
        Disc(-U*.652f,.242f,.603f,"728C8A",16,.299f);
        Disc(-U*.052f,.319f,.067f,deep,16);
        Disc(U*.017f,.268f,.005f,ink,16);
        B(v(0,-.156f,-.284f),v(.237f,.074f,.02f),cream,.009f);
        Hit(v(0,-.31f,0),v(.508f,.67f,.507f));
        Begin("supply",v(6.712f,1.276f,1),90);
        B(v(0,.178f,.107f),v(1.74f,2.874f,.343f),navy,.16f,default,true);
        B(v(0,0,-.021f),v(1.46f,1.567f,.375f),teal,.161f);
        B(-F*.18f,v(1.193f,1.305f,.236f),cream,.106f);
        B(-F*.294f,v(1.01f,.636f,.123f),deep,.057f);
        B(v(0,-.307f,-.549f),v(1.132f,.084f,.656f),metal,.039f);
        Hit(v(0,-.369f,-.33f),v(1.299f,.623f,.943f));
        B(v(0,.452f,-.304f),v(.659f,.076f,.019f),"!9FE3E6",.009f);
        B(v(0,.914f,-.191f),v(.406f,.406f,.135f),ink,.059f);
        B(v(0,.914f,-.264f),v(.251f,.074f,.026f),lemon,.012f);
        B(v(0,.914f,-.264f),v(.074f,.251f,.028f),lemon,.012f);
        LightAt(v(0,.414f,-.602f),1.915f,.456f,"9AE2F4");
        Begin("parcel",v(6.113f,1.166f,1),90);
        B(O,v(.741f,.295f,.391f),"C39165",.032f);
        B(v(0,.12f,0),v(.749f,.075f,.406f),brass,.021f);
        B(O,v(.089f,.319f,.411f),cream,.014f);
        B(v(.19f,.057f,-.205f),v(.179f,.092f,.004f),paper);
        for(int i=0;i<18;i++)B(v(.116f+i*.008f,.062f,-.209f),v(rand(.002f,.007f),.051f,.002f),ink);
        at.gameObject.SetActive(ch==1);End();
        B(v(6.51f,1.316f,-4.623f),v(.932f,2.641f,1.298f),deep,.116f,default,true);
        foreach(float y in new[]{.64f,1.947f}){
            B(v(6.031f,y,-4.624f),v(.203f,1.261f,1.23f),"ABBEB6",.083f);
            B(v(5.906f,y,-4.227f),v(.071f,.702f,.061f),metal,.029f);
        }
        for(int i=0;i<2;i++){
            V p=v(6.645f,.494f,2.853f+i*.82f);
            B(p,v(.693f,.933f,.787f),teal,.06f,default,true);
            B(p-U*.328f-F*.007f,v(.725f,.083f,.79f),metal,.036f);
            Plant(p+U*.466f,1.873f-i*.26f);
        }
    }
    void Entry()
    {
        Begin("entry",v(4.45f,1.3f,-5.39f),180);
        B(O,v(1.654f,2.607f,.179f),ink,.081f,default,true);
        for(int i=-1;i<=1;i+=2)
        {
            B(v(i*.372f,-.043f,-.103f),v(.724f,2.465f,.149f),teal,.072f);
            B(v(i*.389f,-.034f,-.174f),v(.552f,2.237f,.068f),deep,.032f);
            B(v(i*.114f,-.127f,-.206f),v(.047f,.385f,.041f),metal,.019f);
            B(v(i*.775f,.451f,-.124f),v(.033f,1.145f,.029f),red?"!FF442E":"!FFD28B",.013f);
            for(int j=0;j<7;j++)B(v(i*.389f,-.934f+j*.038f,-.209f),v(.339f,.017f,.013f),ink,.006f);
        }
        B(v(0,1.46f,-.064f),v(1.117f,.204f,.137f),navy,.061f);
        B(v(0,1.46f,-.137f),v(.856f,.041f,.03f),red?"!FF492C":lemon,.009f);
        Hit(v(0,-.063f,-.112f),v(1.59f,2.468f,.241f));
        LightAt(v(0,1.307f,-.491f),3.568f,dark?.645f:2.174f,red?"FF5331":"FFCE96",v(0,-1,-.35f),123);
        Begin("shoe",v(2.858f,.84f,-5.075f),180);
        B(v(0,-.44f,.021f),v(1.252f,.787f,.547f),deep,.058f,default,true);
        B(v(0,-.041f,0),v(1.349f,.082f,.614f),aqua,.035f);
        for(int i=0;i<3;i++){
            V p=v(0,-.641f+i*.219f,-.261f);
            B(p,v(1.135f,.194f,.07f),teal,.028f);
            B(p-F*.055f,v(.37f,.036f,.037f),metal,.014f);
        }
        Begin("scrap",v(2.86f,.846f,-5.081f),159);
        B(O,v(.379f,.007f,.244f),paper);
        Picture(U*.005f,.352f,.226f,rx(90));
        at.gameObject.SetActive(false);
        Begin("notice",v(5.656f,1.423f,-5.37f),180);
        B(v(0,.019f,.044f),v(.674f,1.186f,.142f),teal,.064f);
        B(O,v(.539f,.729f,.098f),cream,.044f);
        B(v(0,.226f,-.051f),v(.49f,.178f,.009f),"B7422D");
        B(v(0,.226f,-.061f),v(.071f,.031f,.01f),paper);
        B(v(0,.226f,-.061f),v(.031f,.071f,.011f),paper);
        for(int i=0;i<11;i++){
            float w=rand(.171f,.411f);
            B(v(-.199f+w*.5f,.067f-.033f*i,-.059f),v(w,.009f,.009f),deep);
        }
        B(v(0,.468f,-.05f),v(.319f,.029f,.024f),ch==2?"!FE552B":lemon,.011f);
        End();
        ECGBox("scan",v(2.982f,1.457f,-5.329f),180);
        B(v(4.447f,.011f,-4.669f),v(1.657f,.022f,.864f),navy,.009f);
        for(int i=0;i<13;i++)B(v(4.447f,.025f,-5.046f+.061f*i),v(1.491f,.005f,.024f),aqua);
    }
}
