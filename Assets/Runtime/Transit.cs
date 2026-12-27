using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

// Below the wards the entire hospital is a transfer station. Loading doors,
// impact strips, a pair of trolley rails and the same route number carry
// through all three bays. The wheeled unit can also appear outside this scene.
[DefaultExecutionOrder(706)]
public sealed class Transit : MonoBehaviour
{
    const int Lit=0x1000000, Steel=0x486475, Chrome=0x98AEB3, Iron=0x243B4D, Rubber=0x101C27,
        Night=0x08141C, Ivory=0xDFDBBD, Chalk=0xAAC7C2, Copper=0xA95A32, Glass=0x14353E,
        Caution=0xF6AC31, Orange=0xEA6127, Turquoise=0x136962, Paint=0x226680,
        White=0xD2F2E8|Lit, Cold=0x78CBE4|Lit, Warm=0xFFD48A|Lit, Red=0xFF311B|Lit,
        Mint=0x3CDBAA|Lit, Ochre=0xEB842F|Lit, Soft=0x449DA0|Lit, Dull=0x396875|Lit;

    static readonly V Y=V.up,X=V.right,Z=V.forward;
    static readonly Q Side=Q.Euler(0,90,0);
    static V v(float x,float y,float z)=>new V(x,y,z);
    static Q Yaw(float angle)=>Q.Euler(0,angle,0);
    static Q Rot(float angle)=>Q.Euler(0,0,angle);
    static Q Fix(Q q)=>q.Equals(default(Q))?Q.identity:q;
    static Color Tint(int c)=>new Color(((c>>16)&255)/255f,((c>>8)&255)/255f,(c&255)/255f);
    static Transit Create(string title,Transform parent){
        var t=new GameObject(title).AddComponent<Transit>();
        t.transform.SetParent(parent,false);
        t.solid=Resources.Load<Material>("Lit");
        t.emissive=Resources.Load<Material>("Glow");
        t.font=Resources.Load<Font>("Slate");
        return t;
    }
    public static Transit Make(Transform parent){
        var t=Create("市防疫署 · 地下运送层",parent);
        t.Hall();
        return t;
    }
    public static Transform Robot(Transform parent){
        var t=Create("防疫署 · 医疗收容机",parent);
        t.isUnit=true;
        t.BuildUnit();
        return t.transform;
    }
    public V P(string id)=>transform.TransformPoint(id switch {
        "relay"=>v(-1.6f,1.28f,14.8f),
        "shutter"=>v(1.6f,1.28f,46.1f),
        _=>throw new System.ArgumentException("Unknown transfer point "+id)
    });
    public void Seal(bool close){
        closing=close;
        shutterStop.enabled=close;
        if(!close){drop=0;shutter.localPosition=Y*3.69f;}
        Physics.SyncTransforms();
    }
    readonly List<Object> assets=new();
    readonly Dictionary<int,Material> finishes=new();
    readonly Dictionary<int,Surface> surfaces=new();
    readonly List<Transform> fans=new();
    readonly List<Light> alarms=new();
    Material solid,emissive,contact,polish;
    Font font;
    Mesh spotMesh;
    Transform shutter;
    BoxCollider shutterStop;
    float drop;
    bool closing,isUnit;
    Camera mirror;
    RenderTexture reflected;
    void OnDestroy(){
        if(mirror)mirror.targetTexture=null;
        if(reflected)reflected.Release();
        foreach(var o in assets)if(o)Destroy(o);
    }
    T Own<T>(T obj) where T:Object {assets.Add(obj);return obj;}
    Transform Node(string name,V p,Transform parent=null,Q q=default){
        var tr=new GameObject(name).transform;
        tr.SetParent(parent?parent:transform,false);
        tr.localPosition=p;tr.localRotation=Fix(q);
        return tr;
    }

    // Merge each rigid group by finish. Splitting the long corridor by bay
    // also keeps dynamic local lighting within URP's per-renderer light budget.
    sealed class Surface{
        public readonly List<V> pts=new();
        public readonly List<int> indices=new();
        public void Face(V a,V b,V c,V d){
            int i=pts.Count;pts.Add(a);pts.Add(b);pts.Add(c);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            if(d==c)return;
            pts.Add(d);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
    }
    Surface Surf(int color){
        if(!surfaces.TryGetValue(color,out var m))surfaces.Add(color,m=new Surface());
        return m;
    }
    Material Finish(int c){
        if(finishes.TryGetValue(c,out var old))return old;
        bool lamp=(c&Lit)!=0;
        var mat=Own(new Material(lamp?emissive:solid){name="运送层 "+c.ToString("X")});
        mat.SetColor("_BaseColor",Tint(c)*(lamp?(c==Red?2.9f:c==Soft||c==Dull?1:1.55f):1));
        if(!lamp){
            mat.SetFloat("_Metallic",c==Chrome?.57f:c==Steel||c==Iron?.28f:.04f);
            mat.SetFloat("_Smoothness",c==Glass?.91f:c==Rubber?.17f:.44f);
        }
        finishes.Add(c,mat);
        return mat;
    }
    Transform Bake(string name,V p=default,Transform parent=null){
        var group=Node(name,p,parent);
        foreach(var f in surfaces){
            var mesh=Own(new Mesh{name=name,indexFormat=f.Value.pts.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16});
            mesh.SetVertices(f.Value.pts);mesh.SetTriangles(f.Value.indices,0);mesh.RecalculateNormals();
            var obj=Node(name,V.zero,group).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=Finish(f.Key);
            if(f.Key>=Lit)mr.shadowCastingMode=ShadowCastingMode.Off;
        }
        surfaces.Clear();return group;
    }
    void Box(int c,V p,V size,Q q=default){
        q=Fix(q);
        V x=q*X*(size.x*.5f),y=q*Y*(size.y*.5f),z=q*Z*(size.z*.5f);
        var f=Surf(c);
        f.Face(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z);
        f.Face(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z);
        f.Face(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z);
        f.Face(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z);
        f.Face(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z);
        f.Face(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z);
    }
    // Rounded rectangular extrusion or a turned cylinder along local Z.
    void Panel(int c,V p,float w,float h,float depth,float radius,Q q=default,int cuts=4){
        q=Fix(q);
        radius=Min(radius,Min(w,h)*.5f);
        V half=q*Z*(depth*.5f),last=default;
        var f=Surf(c);
        int k=cuts+1;
        for(int i=0;i<=4*k;i++){
            int j=i/k%4;
            float angle=(j*90+(i%k)*90f/cuts)*Deg2Rad;
            V rim=p+q*v((w*.5f-radius)*(j==0||j==3?1:-1)+radius*Cos(angle),
                (h*.5f-radius)*(j<2?1:-1)+radius*Sin(angle),0);
            if(i!=0&&(rim-last).sqrMagnitude>1e-10f){
                f.Face(last-half,rim-half,rim+half,last+half);
                f.Face(p-half,rim-half,last-half,last-half);
                f.Face(p+half,last+half,rim+half,rim+half);
            }
            last=rim;
        }
    }
    void Axle(int c,V p,float radius,float thickness,Q q=default,int n=5)
        =>Panel(c,p,radius*2,radius*2,thickness,radius,q,n);
    void Rod(int c,V a,V b,float radius){
        var d=b-a;
        Axle(c,(a+b)*.5f,radius,d.magnitude,Q.LookRotation(d,Abs(d.normalized.y)>.99f?Z:Y),3);
    }
    BoxCollider Stop(V p,V size){
        var col=Node("结构",p).gameObject.AddComponent<BoxCollider>();
        col.size=size;return col;
    }
    Light Pool(V p,int color,float range,float intensity,Transform parent=null){
        var lamp=Node("指示灯",p,parent).gameObject.AddComponent<Light>();
        lamp.type=LightType.Point;lamp.range=range;lamp.shadows=LightShadows.None;
        lamp.intensity=intensity;lamp.color=Tint(color);return lamp;
    }
    void Label(string s,V at,float scale,int c=0xC2DBDB,Q turn=default,Transform parent=null){
        var go=new GameObject("搪瓷标牌",typeof(RectTransform),typeof(Canvas));
        var rt=go.GetComponent<RectTransform>();
        rt.SetParent(parent?parent:transform,false);
        rt.localPosition=at;rt.localRotation=Fix(turn);
        rt.sizeDelta=new Vector2(2100,230);rt.localScale=V.one*(scale/100);
        go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var word=new GameObject("标识",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
        var tr=word.GetComponent<RectTransform>();
        tr.SetParent(rt,false);tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;
        tr.offsetMin=tr.offsetMax=Vector2.zero;
        var t=word.GetComponent<Text>();
        t.font=font;t.text=s;t.color=Tint(c);t.alignment=TextAnchor.MiddleCenter;t.fontSize=100;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;
        t.raycastTarget=false;t.supportRichText=false;
    }
    void Footprint(float x,float z,float w,float d){
        if(!spotMesh){
            contact=Own(new Material(Resources.Load<Shader>("Contact")));
            spotMesh=Own(new Mesh{name="落影"});
            spotMesh.vertices=new[]{v(-.5f,0,-.5f),v(-.5f,0,.5f),v(.5f,0,.5f),v(.5f,0,-.5f)};
            spotMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            spotMesh.triangles=new[]{0,1,2,2,3,0};
        }
        var t=Node("落影",v(x,.022f,z));t.localScale=v(w,1,d);t.gameObject.layer=29;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=spotMesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=contact;r.shadowCastingMode=ShadowCastingMode.Off;
    }
    void Floor(){
        var size=v(10.4f,.22f,52.4f);
        V mid=v(0,-.11f,21);
        Stop(mid,size);Box(Iron,mid,size);
        var floor=Bake("运送层地面").GetChild(0);
        var shader=Resources.Load<Shader>("RingDeck");
        if(!shader||!shader.isSupported)return;
        floor.gameObject.layer=29;
        polish=Own(new Material(shader));polish.SetFloat("_Indoors",1);
        reflected=Own(new RenderTexture(512,288,16,RenderTextureFormat.DefaultHDR){name="环氧地坪倒影"});
        reflected.Create();
        mirror=Node("倒影",V.zero).gameObject.AddComponent<Camera>();
        mirror.enabled=false;mirror.allowMSAA=false;mirror.targetTexture=reflected;
        mirror.clearFlags=CameraClearFlags.SolidColor;mirror.allowHDR=true;
        polish.SetTexture("_View",reflected);
        floor.GetComponent<MeshRenderer>().sharedMaterial=polish;
    }
    void Hall(){
        Floor();
        foreach(int s in new[]{-1,1})Stop(v(s*4.95f,3,21),v(.88f,6,52.4f));
        Stop(v(0,3,-5.1f),v(10.4f,6,.2f));Stop(v(0,3,47.1f),v(10.4f,6,.2f));
        for(int i=0;i<8;i++){
            float z=-1.75f+i*6.5f;
            Bay(z,i);
            Bake("运送线 "+(i+1));
        }
        foreach(float z in new[]{1.5f,8,21,27.5f,34,40.5f})Fan(z);
        FireDoor(16,true);FireDoor(37,false);
        Terminal(false);Terminal(true);
        LoadingEnd(-5,false);LoadingEnd(47,true);
        Trolley(-3.5f,6.8f);Trolley(3.5f,10.9f);
        Cart(-1.8f,21,1);Cart(1.8f,26,2);Cart(-1.8f,31,3);
        foreach(float z in new[]{.6f,4.1f,8.2f,11.2f,39,41.5f,44})Arrow(0,z);
        Bake("出口指向");
        Seal(false);
    }
    void Bay(float z,int n){
        bool loading=n<3,exit=n>=6;
        int band=loading?Copper:exit?Turquoise:Paint;
        int key=loading?Warm:exit?Mint:Cold;
        V center=Z*z;
        Box(Rubber,center+Y*6.5f,v(10.6f,.28f,6.5f));
        Box(Steel,center+Y*5.75f,v(10,.46f,.33f));
        Box(Rubber,center+Y*5.49f,v(10,.12f,.45f));
        Box(Glass,center+Y*5.44f,v(2.65f,.3f,.85f));
        Box(key,center+Y*5.26f,v(2.31f,.04f,.42f));
        Pool(center+Y*4.6f,key,8.2f,loading?8:7.2f);
        for(int s=-1;s<=1;s+=2){
            V side=X*s;
            Q facing=Yaw(90*s);
            V p=center+side*4.9f;
            Box(Iron,p+Y*3.2f,v(.22f,6.4f,6.5f));
            Box(band,p+Y*1.39f-side*.12f,v(.065f,1.59f,6.5f));
            Box(Chrome,p+Y*.12f-side*.2f,v(.19f,.24f,6.5f));
            Box(Rubber,p+Y*.19f-side*.28f,v(.06f,.065f,6.5f));
            Box(Steel,p+Y*3.6f-side*.18f,v(.24f,.35f,6.5f));
            // Two isolation berths on either side of the overhead girder.
            for(int f=-1;f<=1;f+=2){
                V slot=p+Z*(f*1.61f)-side*.18f;
                Panel(Rubber,slot+Y*1.76f,2.76f,3,.1f,.22f,facing);
                Panel(n%3==0?Chalk:Steel,slot+Y*1.76f-side*.057f,2.64f,2.86f,.08f,.19f,facing);
                Panel(Night,slot+Y*2.02f-side*.11f,2.33f,.74f,.05f,.21f,facing);
                Panel(Glass,slot+Y*2.02f-side*.14f,2.19f,.61f,.04f,.17f,facing);
                Box((n+s+f)%3==0?Soft:Dull,slot+Y*2.235f-side*.167f,v(.012f,.026f,1.86f));
                Box(Iron,slot+Y*.91f-side*.12f,v(.06f,.73f,2.45f));
                Box(Rubber,slot+Y*1.11f-side*.168f,v(.037f,.085f,2.65f));
                for(int j=0;j<5;j++)
                    Box(Night,slot+Y*(.64f+.048f*j)-side*.158f,v(.014f,.027f,1.29f));
                Box(Rubber,slot+Y*2.854f-side*.118f,v(.05f,.24f,2.35f));
                Box((n+f*s)%3==0?Ochre:Soft,slot+Y*2.854f-side*.157f+Z*(s*.91f),v(.033f,.062f,.32f));
                Box(Rubber,slot+Y*2.005f-side*.173f,v(.022f,.74f,.063f));
                for(int j=-1;j<=1;j+=2)
                    Box(Chrome,slot+Y*1.415f-side*.151f+Z*(.125f*j),v(.095f,.13f,.04f));
            }
            Box(Chrome,p-side*.235f+Y*2.67f,v(.37f,5.34f,.22f));
            Box(band,p-side*.302f+Y*2.1f,v(.29f,4.2f,.34f));
            Box(Night,p-side*.409f+Y*1.83f,v(.085f,2.31f,.28f));
            Box(key,p-side*.46f+Y*2.11f,v(.034f,1.55f,.065f));
            Box(Steel,p-side*.88f+Y*4.84f,v(2.38f,.22f,.41f),Rot(s*-45));
            // Pipes are suspended above the doors. Clamp rings repeat at
            // the joints and remain visible in the floor's glancing reflection.
            for(int j=0;j<3;j++){
                V tr=p-side*(.54f+.51f*j)+Y*(4.17f+.45f*j);
                Axle(j==1?Copper:Steel,tr,.2f,6.5f,default,3);
                Axle(Rubber,tr+Z*1.4f,.23f,.24f,default,3);
                Axle(Chrome,tr+Z*1.4f,.241f,.1f,default,3);
            }
            Box(Night,center+side*3.87f+Y*.004f,v(.32f,.008f,6.5f));
            for(int j=0;j<37;j++)
                Box(Steel,center+side*3.87f+Y*.009f+Z*(-3.15f+j*.174f),v(.245f,.013f,.077f));
            Box(Caution,center+side*3.5f+Y*.004f,v(.054f,.008f,6.5f));
            Box(Rubber,center+side*1.24f+Y*.004f,v(.18f,.008f,6.5f));
            Box(Chrome,center+side*1.24f+Y*.009f,v(.076f,.01f,6.5f));
            for(int j=0;j<6;j++){
                V at=center+Z*(-2.71f+1.08f*j);
                Box(Steel,at+side*1.24f+Y*.016f,v(.14f,.004f,.035f));
                Box(Caution,at+side*2.69f+Y*.005f,v(.057f,.01f,.47f));
            }
        }
        if(n==0||n==2||n==5||n==7){
            V alarm=center+v(n%2==0?3.65f:-3.65f,3.73f,0);
            Box(Rubber,alarm+Y*.21f,v(.37f,.19f,.37f));
            Axle(Red,alarm,.125f,.245f,Q.Euler(90,0,0));
            alarms.Add(Pool(alarm-Y*.31f,Red,5.75f,3.2f));
        }
    }
    void Fan(float z){
        int s=z>25?1:-1;
        V p=v(s*2.13f,5.89f,z);
        Axle(Steel,p,.97f,.15f,Q.Euler(90,0,0));
        Axle(Night,p-.06f*Y,.9f,.12f,Q.Euler(90,0,0));
        Axle(Soft,p-.09f*Y,.67f,.115f,Q.Euler(90,0,0));
        Bake("引风箱");
        for(int i=0;i<6;i++){
            var q=Yaw(60*i);
            Box(Iron,q*Z*.48f,v(.27f,.095f,.67f),q*Yaw(17)*Rot(12));
        }
        Axle(Chrome,V.zero,.2f,.137f,Q.Euler(90,0,0));
        fans.Add(Bake("叶轮",p-Y*.23f));
    }
    void FireDoor(float z,bool relay){
        V p=Z*z;
        for(int s=-1;s<=1;s+=2){
            V side=s*X;
            V edge=p+side*3.5f;
            Stop(edge+Y*2.5f,v(3,5,.28f));
            Box(Iron,edge+Y*2.5f,v(3,5,.28f));
            Box(Steel,p+side*2.25f+Y*2.16f,v(.5f,4.32f,.59f));
            Box(Rubber,p+side*2.18f+Y*1.79f-Z*.31f,v(.25f,3.58f,.09f));
            Box(relay?Warm:Mint,p+side*2.18f+Y*2.47f-Z*.367f,v(.081f,1.6f,.031f));
            for(int j=0;j<11;j++)
                Box(Caution,p+side*2.47f+Y*(.28f+.28f*j)-Z*.315f,v(.28f,.106f,.045f),Rot(-42*s));
            Label(relay?"01":"02",edge+v(0,2.17f,-.15f),.76f,0xA6C6C9);
            for(int i=-1;i<=1;i++)
                Box(Steel,edge+v(i*.66f,.77f,-.19f),v(.56f,.8f,.11f));
        }
        Box(Iron,p+Y*4.96f,v(10,2.85f,.41f));
        Box(Rubber,p+Y*4.17f-Z*.28f,v(6.19f,1.22f,.3f));
        Box(relay?Warm:Mint,p+Y*4.744f-Z*.446f,v(6,.052f,.04f));
        Label(relay?"应急隔离闸    01":"备用通道    02",p+Y*4.17f-Z*.476f,.43f,relay?Warm:Mint);
        for(int s=-1;s<=1;s+=2){
            Box(relay?Warm:Mint,p+v(s*2.328f,4.2f,-.456f),v(.421f,.077f,.032f));
            Box(relay?Warm:Mint,p+v(s*2.328f,4.044f,-.456f),v(.421f,.044f,.032f));
        }
        Box(Rubber,p+.006f*Y,v(4,.012f,.46f));
        for(int i=0;i<14;i++)
            Box(Caution,p+v(-1.82f+i*.28f,.014f,0),v(.13f,.008f,.39f),Yaw(33));
        Bake("隔离闸门框");
        if(!relay)return;
        shutterStop=Stop(p+Y*1.78f,v(4,3.56f,.24f));
        Box(Rubber,p+Y*1.78f,v(3.99f,3.55f,.21f));
        for(int i=0;i<16;i++){
            V row=p+Y*(.112f+.22f*i);
            Box(i==7||i==8?Copper:Steel,row,v(3.96f,.186f,.246f));
            Box(i==7||i==8?Orange:Iron,row-.07f*Y,v(3.96f,.039f,.268f));
        }
        Box(Night,p+.057f*Y,v(4,.11f,.3f));
        Box(Red,p+v(0,3.18f,-.13f),v(2.91f,.03f,.018f));
        shutter=Bake("下落闸板");
    }
    void Terminal(bool hatch){
        float x=hatch?1.6f:-1.6f,z=hatch?46.1f:14.8f;
        V p=v(x,0,z);
        var margin=hatch?.14f:-.14f;
        Stop(p+v(margin,.835f,.625f),v(.84f,1.67f,1.15f));
        Box(Rubber,p+v(margin,.12f,.47f),v(.82f,.24f,.8f));
        Panel(Steel,p+v(margin,.817f,.45f),.66f,1.4f,.67f,.055f);
        Panel(hatch?Turquoise:Copper,p+v(0,1.284f,.28f),.648f,.746f,.466f,.087f);
        Panel(Rubber,p+v(0,1.277f,.048f),.56f,.634f,.063f,.061f);
        int tint=hatch?Mint:Warm;
        Box(tint,p+v(0,1.278f,.014f),v(.385f,.075f,.019f));
        Box(Steel,p+v(0,1.17f,.014f),v(.44f,.12f,.022f));
        Box(Night,p+v(0,1.18f,.001f),v(.35f,.06f,.012f));
        Box(Cold,p+v(0,.39f,.083f),v(.29f,.04f,.035f));
        for(int j=0;j<4;j++)Box(Rubber,p+v(margin,.56f+j*.065f,.105f),v(.37f,.04f,.042f));
        Label(hatch?"开  闸":"解  锁",p+v(0,1.482f,-.005f),.111f,tint);
        Label(hatch?"检修":"隔离",p+v(0,1.03f,-.006f),.081f,0x88F4DE);
        for(int s=-1;s<=1;s+=2){
            V end=p+v(.185f*s,1.18f,-.131f);
            Rod(Chrome,end,end+.15f*Z,.032f);
            Axle(Chrome,end,.045f,.035f,Side);
        }
        Rod(Caution,p+v(-.178f,1.18f,-.131f),p+v(.178f,1.18f,-.131f),.041f);
        Pool(p+v(0,1.69f,-.41f),tint,3.2f,2.05f);
        for(int i=-1;i<=1;i++)
            Box(tint,p+v(i*.255f,.007f,-.32f),v(.193f,.014f,.046f));
        for(int i=-1;i<=1;i+=2)
            Box(tint,p+v(i*.407f,.007f,-.62f),v(.033f,.014f,.621f));
        Footprint(x+margin,z+.23f,2.2f,2.8f);
        Bake("腕带读取器");
    }
    void LoadingEnd(float z,bool exit){
        V p=Z*z;
        float dir=exit?-1:1;
        Box(Iron,p-Z*(dir*.1f)+Y*3.25f,v(10,6.5f,.2f));
        Panel(Rubber,p+v(0,2,dir*.09f),5.8f,4.1f,.13f,.5f);
        for(int s=-1;s<=1;s+=2){
            V d=p+v(s*1.3f,1.81f,dir*.225f);
            Panel(Steel,d,2.52f,3.57f,.22f,.24f);
            for(int f=0;f<6;f++)
                Box(Iron,d+v(0,-1.343f+f*.123f,dir*.12f),v(2,.059f,.024f));
            Panel(Night,d+v(0,.33f,dir*.12f),1.9f,1.28f,.058f,.24f);
            Panel(Glass,d+v(0,.33f,dir*.15f),1.77f,1.16f,.032f,.21f);
            Box(exit?Mint:Red,p+v(s*2.699f,1.91f,dir*.195f),v(.066f,2.83f,.044f));
            Box(Caution,p+v(s*3.57f,1.704f,dir*.063f),v(.084f,3.4f,.115f));
        }
        Box(Night,p+v(0,4.62f,.17f*dir),v(5.2f,.95f,.29f));
        Label(exit?"应急通道    B2":"隔离层    B1",p+v(0,4.62f,dir*.34f),.43f,exit?Mint:Warm,exit?Q.identity:Yaw(180));
        Pool(p+v(0,3.33f,dir*.79f),exit?Mint:Red,6,6);
        Bake("转运气闸");
    }
    void Arrow(float x,float z){
        foreach(int s in new[]{-1,1})
            Box(Soft,v(x+s*.203f,.005f,z),v(.47f,.01f,.081f),Yaw(29*s));
    }
    void Trolley(float x,float z){
        V p=v(x,0,z);
        Stop(p+Y*.695f,v(1.02f,1.39f,2.51f));
        for(int s=-1;s<=1;s+=2){
            V rail=p+X*(s*.425f);
            for(int f=-1;f<=1;f+=2){
                var col=rail+Z*(f*1.09f);
                Axle(Rubber,col+Y*.129f,.129f,.075f,Side);
                Axle(Chrome,col+Y*.129f,.056f,.083f,Side);
                Rod(Chrome,col+Y*.15f,col+Y*1.355f,.032f);
                Rod(Chrome,col+Y*1.35f,col+Y*1.35f-X*(s*.433f),.036f);
                Rod(Copper,col+Y*1.35f-X*(s*.08f),col+Y*1.35f-X*(s*.36f),.046f);
            }
            Rod(Steel,rail+v(0,.37f,-1.08f),rail+v(0,.37f,1.08f),.03f);
            for(int i=-1;i<=1;i+=2)
                Rod(Chrome,rail+v(0,.382f,-i*.74f),rail+v(0,.859f,i*.74f),.027f);
            Rod(Chrome,rail+v(0,1.158f,-1.08f),rail+v(0,1.158f,1.08f),.019f);
        }
        Box(Iron,p+Y*.893f,v(.926f,.08f,2.33f));
        Panel(Chalk,p+Y*.998f,2.11f,.149f,.811f,.071f,Side);
        Panel(Ivory,p+Y*1.107f-Z*.749f,.436f,.131f,.599f,.065f,Side);
        Panel(Turquoise,p+Y*1.109f+Z*.49f,.815f,.125f,.75f,.05f,Side);
        for(int j=0;j<3;j++)Box(Steel,p+v(0,1.17f,.31f+.025f*j),v(.767f,.016f,.014f));
        Footprint(x,z,2.08f,4.3f);
        Bake("折叠担架床");
    }
    void Cart(float x,float z,int index){
        V p=v(x,0,z);
        // One solid occlusion body, including the wheel apron. A ray cast at
        // any stance from either end of the corridor will meet this surface.
        Stop(p+Y*1.05f,v(3.10f,2.10f,1.35f));
        Box(Rubber,p+Y*.117f,v(2.82f,.172f,1.19f));
        Panel(Rubber,p+Y*1.121f,3.10f,1.954f,1.35f,.139f);
        Panel(Orange,p+Y*1.153f,3.024f,1.757f,1.375f,.091f);
        Box(Chrome,p+Y*.19f,v(3.01f,.11f,1.39f));
        for(int s=-1;s<=1;s+=2){
            V side=p+X*(s*1.323f);
            for(int f=-1;f<=1;f+=2){
                var wheel=side+Z*(f*.51f)+Y*.125f;
                Axle(Rubber,wheel,.124f,.079f,Side);
                Axle(Steel,wheel,.069f,.093f,Side);
            }
            Box(Steel,side+Y*1.136f,v(.117f,1.8f,1.415f));
            Box(Rubber,side+Y*1.076f,v(.154f,.231f,1.426f));
            V face=p+Z*(s*.694f);
            Box(Ivory,face+Y*1.17f,v(2.55f,1.23f,.027f));
            Box(Rubber,face+Y*1.78f,v(2.543f,.029f,.03f));
            Box(Turquoise,face+Y*1.078f,v(2.58f,.156f,.042f));
            Panel(Turquoise,face+v(.765f*s,1.38f,.025f*s),.511f,.511f,.012f,.065f);
            Box(Ivory,face+v(.765f*s,1.38f,.036f*s),v(.127f,.373f,.012f));
            Box(Ivory,face+v(.765f*s,1.38f,.036f*s),v(.367f,.123f,.013f));
            for(int j=-1;j<=1;j+=2){
                var catchPoint=face+v(.853f*j,.758f,.027f*s);
                Panel(Rubber,catchPoint,.433f,.169f,.052f,.046f);
                Box(Chrome,catchPoint+Z*(.037f*s),v(.321f,.037f,.025f));
            }
            for(int j=0;j<10;j++)
                Box(Caution,face+v(-1.074f+.233f*j,.393f,.016f*s),v(.071f,.147f,.025f),Rot(41));
            Label("灭  菌  车      "+index.ToString("00"),face+v(-.289f*s,1.451f,.034f*s),.19f,0x1B3541,s>0?Yaw(180):Q.identity);
            Panel(Steel,p+v(1.558f*s,1.21f,0),1.05f,1.31f,.047f,.126f,Side);
            for(int j=0;j<6;j++)
                Box(Night,p+v(1.583f*s,.78f+.082f*j,0),v(.037f,.04f,.67f));
            Box(Mint,p+v(1.59f*s,1.659f,0),v(.035f,.072f,.644f));
            Box(Mint,p+v(1.272f*s,1.912f,-.699f),v(.282f,.068f,.024f));
            for(int j=-1;j<=1;j+=2){
                Axle(Chrome,side+v(0,1.386f+j*.309f,-.713f),.024f,.018f);
                Axle(Chrome,side+v(0,.627f+j*.178f,-.713f),.024f,.018f);
            }
            // Offset toward the wall so the inside corner stays in shadow
            // even when the scanner travels to its extreme lateral position.
            for(int j=0;j<5;j++){
                float center=Sign(x)*.65f;
                Box(Mint,p+v(center+(j-2)*.237f,.018f,-1.455f+s*.445f),v(.15f,.008f,.04f));
                Box(Mint,p+v(center+.55f*s,.018f,-1.455f+(j-2)*.19f),v(.04f,.008f,.127f));
            }
        }
        Footprint(x,z,6.1f,3.45f);
        Footprint(x-1,z,2.97f,3.2f);Footprint(x+1,z,2.97f,3.2f);
        Bake("灭菌车 "+index);
    }

    Transform eyes,head,waist;
    readonly List<Transform> wheels=new();
    readonly List<Transform> jaws=new();
    V prevPosition;
    float distance;
    Light retina;
    void BuildUnit(){
        // Positive Z is always the direction of travel. Contact patch remains
        // on Y=0 even while the upper chassis rocks on the suspension.
        Footprint(0,0,2.94f,2.58f);
        Footprint(-.4f,0,1.16f,1.98f);Footprint(.4f,0,1.16f,1.98f);
        for(int s=-1;s<=1;s+=2){
            float x=.398f*s;
            Panel(Rubber,v(x,.253f,0),1.036f,.503f,.221f,.249f,Side);
            Panel(Iron,v(x+s*.116f,.253f,0),.943f,.395f,.033f,.194f,Side);
            for(int i=-1;i<=1;i++){
                V pos=v(x+s*.147f,.259f,i*.302f);
                Axle(Rubber,pos,.143f,.043f,Side);
                Axle(Steel,pos+X*(s*.025f),.116f,.032f,Side);
                Axle(Copper,pos+X*(s*.05f),.05f,.023f,Side);
            }
            for(int i=-3;i<=3;i++){
                Box(Iron,v(x,.008f,i*.075f),v(.235f,.016f,.036f));
                for(int d=-1;d<=1;d+=2){
                    var q=Q.Euler(23*i,0,0);
                    Box(Iron,v(x,.254f,.265f*d)+q*Z*(d*.249f),v(.233f,.037f,.014f),q);
                }
            }
            Panel(Copper,v(x,.503f,.049f),.268f,.124f,.918f,.053f);
        }
        Panel(Iron,v(0,.357f,0),.64f,.312f,.88f,.116f);
        Panel(Ivory,v(0,.406f,.425f),.71f,.183f,.162f,.068f);
        Panel(Rubber,v(0,.409f,.508f),.56f,.092f,.027f,.043f);
        for(int s=-1;s<=1;s+=2)Box(Ochre,v(.194f*s,.41f,.529f),v(.109f,.036f,.018f));
        // Rubberised collision bumper and diagonal municipal warning tape.
        Panel(Rubber,v(0,.265f,.486f),.794f,.117f,.115f,.026f);
        for(int i=-4;i<=4;i++){
            Box(Caution,v(i*.082f,.267f,.548f),v(.039f,.096f,.009f),Rot(-28));
        }
        Axle(Steel,Y*.539f,.296f,.132f,Q.Euler(90,0,0));
        Axle(Rubber,Y*.626f,.253f,.099f,Q.Euler(90,0,0));
        Bake("双履带底座");
        for(int s=-1;s<=1;s+=2){
            for(int i=-1;i<=1;i++){
                Box(Chrome,V.zero,v(.011f,.168f,.024f));
                Box(Chrome,V.zero,v(.011f,.024f,.168f));
                wheels.Add(Bake("驱动轮",v(.611f*s,.259f,i*.302f)));
            }
        }
        waist=Node("悬挂",Y*.651f);
        Panel(Chrome,v(0,.176f,0),.409f,.427f,.405f,.107f);
        for(int i=0;i<4;i++)Box(Rubber,v(0,.057f+.064f*i,0),v(.439f,.035f,.456f));
        Panel(Iron,v(0,.444f,-.025f),.723f,.462f,.492f,.112f);
        Panel(Ivory,v(0,.492f,.124f),.739f,.391f,.348f,.123f);
        Panel(Orange,v(0,.517f,.301f),.622f,.239f,.036f,.053f);
        Box(Rubber,v(0,.313f,.269f),v(.435f,.069f,.051f));
        for(int i=0;i<7;i++)
            Box(i==0||i==1?Red:Steel,v(-.162f+i*.054f,.315f,.299f),v(.028f,.027f,.01f));
        Box(Steel,v(0,.64f,-.03f),v(.442f,.238f,.35f));
        for(int s=-1;s<=1;s+=2){
            for(int d=-1;d<=1;d+=2){
                Axle(Rubber,v(s*.265f,.517f+d*.068f,.321f),.016f,.01f,default,2);
                Box(Chrome,v(s*.265f,.517f+d*.068f,.328f),v(.021f,.004f,.003f),Rot(45*s));
            }
            Rod(Iron,v(s*.199f,.096f,.053f),v(s*.328f,.318f,.121f),.043f);
            Axle(Rubber,v(s*.381f,.527f,0),.185f,.157f,Side);
            Axle(Copper,v(s*.474f,.527f,0),.149f,.063f,Side);
            Axle(Steel,v(s*.515f,.527f,0),.075f,.088f,Side);
            Rod(Chrome,v(s*.505f,.526f,0),v(s*.541f,.183f,.169f),.071f);
            Rod(Copper,v(s*.532f,.489f,-.054f),v(s*.57f,.156f,.087f),.035f);
            Rod(Rubber,v(s*.522f,.195f,.136f),v(s*.533f,.425f,.311f),.056f);
            Panel(Rubber,v(s*.233f,.449f,-.29f),.185f,.634f,.17f,.083f);
            for(int j=0;j<5;j++)Box(Steel,v(s*.233f,.24f+j*.056f,-.38f),v(.134f,.025f,.03f));
        }
        Label("防   疫   署",v(0,.514f,.325f),.09f,0x1C252C,Yaw(180),waist);
        Bake("机身",V.zero,waist);
        for(int s=-1;s<=1;s+=2){
            Axle(Iron,V.zero,.115f,.172f,Side);
            Axle(Chrome,X*(s*.096f),.082f,.041f,Side);
            Panel(Ivory,Z*.156f,.205f,.194f,.344f,.061f);
            Panel(Copper,Z*.293f,.227f,.219f,.057f,.07f);
            Axle(Night,Z*.36f,.075f,.093f);
            for(int d=-1;d<=1;d+=2){
                Rod(Rubber,Z*.382f+Y*(d*.04f),Z*.493f+Y*(d*.101f),.03f);
                Rod(Chrome,Z*.493f+Y*(d*.101f),Z*.571f+Y*(d*.064f),.026f);
                Rod(Rubber,Z*.571f+Y*(d*.064f),Z*.594f+Y*(d*.041f),.025f);
                Box(Steel,v(0,d*.089f,.484f),v(.09f,.034f,.11f),Q.Euler(-d*20,0,0));
                Box(Rubber,v(0,d*.082f,.56f),v(.089f,.046f,.125f),Q.Euler(d*29,0,0));
                Box(Caution,v(0,d*.068f,.61f),v(.077f,.015f,.035f),Q.Euler(d*29,0,0));
            }
            jaws.Add(Bake("约束臂",v(s*.541f,.183f,.169f),waist));
        }
        head=Node("识别模块",v(0,.929f,0),waist);
        Panel(Rubber,V.zero,.831f,.478f,.493f,.148f);
        Panel(Ivory,v(0,.068f,-.032f),.91f,.405f,.48f,.138f);
        Panel(Orange,v(0,.119f,-.064f),.926f,.051f,.481f,.024f);
        Panel(Iron,v(0,.004f,.199f),.84f,.391f,.134f,.131f);
        Panel(Night,v(0,0,.27f),.772f,.309f,.065f,.136f);
        // The aperture peers out below a projecting impact visor. Its slit
        // and the optic retain a clear sight line to the gameplay scanner.
        Panel(Rubber,v(0,.182f,.289f),.91f,.079f,.253f,.035f);
        Panel(Iron,v(0,.202f,.293f),.935f,.062f,.27f,.028f);
        Box(Chrome,v(0,.208f,.43f),v(.736f,.009f,.012f));
        for(int i=-3;i<=3;i++)
            Box(Rubber,v(.091f*i,.238f,.279f),v(.044f,.013f,.182f));
        for(int s=-1;s<=1;s+=2){
            Axle(Steel,v(s*.405f,.198f,.429f),.017f,.01f,default,3);
            Box(Rubber,v(s*.377f,.139f,.344f),v(.039f,.082f,.123f),Rot(-24*s));
            Axle(Steel,v(s*.42f,0,0),.124f,.12f,Side);
            Axle(Rubber,v(s*.483f,0,0),.091f,.025f,Side);
            for(int i=-1;i<=1;i++)Box(Red,v(s*.271f,.044f*i,.31f),v(.118f,.015f,.02f));
            for(int i=0;i<4;i++)Box(Night,v(s*.247f,.064f*i-.071f,-.284f),v(.174f,.028f,.036f));
            Axle(Red,v(s*.217f,.026f,-.307f),.027f,.04f);
        }
        Rod(Rubber,v(-.282f,.23f,-.097f),v(-.282f,.439f,-.097f),.021f);
        Rod(Red,v(-.282f,.427f,-.097f),v(-.282f,.466f,-.097f),.024f);
        Axle(Iron,v(.192f,.273f,-.041f),.106f,.059f,Q.Euler(90,0,0));
        Axle(Red,v(.192f,.325f,-.041f),.084f,.071f,Q.Euler(90,0,0));
        Axle(Steel,v(0,0,.31f),.181f,.082f);
        Axle(Copper,v(0,0,.347f),.151f,.044f);
        Axle(Red,v(0,0,.372f),.132f,.022f);
        Axle(Rubber,v(0,0,.383f),.114f,.018f);
        for(int i=0;i<12;i++){
            var q=Rot(i*30);
            Box(Rubber,q*Y*.145f+Z*.374f,v(.019f,.029f,.017f),q);
        }
        Axle(Glass,v(0,0,.39f),.099f,.011f);
        Bake("棱镜",V.zero,head);
        Axle(Red,V.zero,.069f,.015f);
        Axle(Warm,v(.011f,.014f,.009f),.029f,.009f);
        eyes=Bake("瞳孔",v(0,0,.398f),head);
        retina=Pool(v(0,0,.518f),Red,1.42f,.48f,head);
    }
    void UpdateUnit(){
        var t=Time.time;
        float delta=V.Dot(transform.position-prevPosition,transform.forward);
        prevPosition=transform.position;
        if(Abs(delta)<1.6f)distance+=delta;
        var rotation=Q.AngleAxis(distance/.148f*Rad2Deg,X);
        foreach(var wheel in wheels)wheel.localRotation=rotation;
        float motion=Sin(distance*5.4f);
        waist.localPosition=Y*(.651f+.009f*motion+.006f*Sin(t*3.1f));
        head.localRotation=Q.Euler(.7f*Sin(t*3f),1.05f*Sin(t*2f),0);
        eyes.localPosition=v(.023f*Sin(t*3.98f),.007f*Cos(t*1.45f),.398f);
        retina.intensity=.46f+.13f*Sin(t*3.67f);
        int s=-1;
        foreach(var claw in jaws){
            claw.localRotation=Q.Euler(-15+6*Sin(t*2.1f+s*.23f)+s*3*motion,-4*s,0);
            s=1;
        }
    }
    void LateUpdate(){
        if(isUnit){UpdateUnit();return;}
        if(closing&&drop<1){
            drop=Min(1,drop+Time.deltaTime*2.54f);
            shutter.localPosition=Y*(3.69f*(1-drop*drop));
        }
        foreach(var fan in fans)fan.Rotate(0,Time.deltaTime*102,0,Space.Self);
        for(int i=0;i<alarms.Count;i++)alarms[i].intensity=3.4f+2.36f*Sin(Time.time*2.76f+i*2.3f);
        if(!mirror)return;
        var eye=Camera.main;
        float h=transform.position.y;
        if(!eye||eye.transform.position.y<=h+.03f){mirror.enabled=false;return;}
        mirror.enabled=true;
        mirror.cullingMask=eye.cullingMask&~(1<<29);
        mirror.aspect=eye.aspect;mirror.depth=eye.depth-1;
        mirror.fieldOfView=Min(121,eye.fieldOfView+6);mirror.backgroundColor=eye.backgroundColor;
        mirror.nearClipPlane=.05f;mirror.farClipPlane=49;
        var cam=eye.transform;
        mirror.transform.SetPositionAndRotation(V.Reflect(cam.position,Y)+Y*(2*h),Q.LookRotation(V.Reflect(cam.forward,Y),-V.Reflect(cam.up,Y)));
        var view=mirror.worldToCameraMatrix;
        V plane=view.MultiplyPoint(Y*(h+.024f)),up=view.MultiplyVector(Y).normalized;
        mirror.ResetProjectionMatrix();
        mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(up.x,up.y,up.z,-V.Dot(up,plane)));
        polish.SetMatrix("_MirrorVP",mirror.projectionMatrix*view);
        polish.SetFloat("_RainClock",Time.time*.17f);
    }
}
