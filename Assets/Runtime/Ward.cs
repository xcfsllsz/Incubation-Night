using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static UnityEngine.Mathf;

/// <summary>Seventh Ring medical dispatch. The central gallery looks out
/// toward the elevated line. x=±2.35 are the two glazed observation walls.
/// All furniture has simplified colliders, separate from the finish mesh.</summary>
[DefaultExecutionOrder(710)]
public sealed class Ward : MonoBehaviour
{
    public static Ward Make(Transform parent,int chapter)
    {
        var w=new GameObject("第七环区   /   住院部").AddComponent<Ward>();
        w.transform.SetParent(parent,false);
        w.ch=chapter;
        w.Build();
        return w;
    }
    public V P(string id)=>Item(id).position;
    public Transform Item(string id)=>anchors[id];
    public void Ground(Transform patient)
    {
        var foot=Shade(V.zero,1.23f,.87f);
        feet.Add((patient,foot));
    }
    readonly List<(Transform actor,Transform foot)> feet=new();
    readonly Dictionary<string,Transform> anchors=new();
    readonly List<Object> owned=new();
    readonly Dictionary<int,Material> paints=new();
    readonly Dictionary<int,Batch> batches=new();
    readonly List<(Transform tip,V start)> sweeps=new();
    readonly List<(Light lamp,float power)> alarms=new();
    readonly List<(Transform ribbon, Q initial)> curtains=new();
    readonly List<(Transform blade,float spin)> fans=new();

    int ch;
    bool Day=>ch==8;
    bool Emergency=>ch==3;
    public int scan=-1;
    const int Base=0x183648, Rail=0x466478, Steel=0x7796A0, Teal=0x35616A, Coal=0x0A1C2A,
        Midnight=0x102A38, Wall=0xA5BEBB, Ivory=0xE4DFC9, Cold=0x9FC1CD, Copper=0xB26139,
        Bed=0x91AFAD, Rust=0xDA713B, Marigold=0xE99B42, Lead=0x344451,
        Glow=0x1000000, Dim=0x2000000, LightBlue=Glow|0x70D4EC, White=Glow|0xD4F1E5,
        Amber=Glow|0xFFA345, Mint=Glow|0x61EBB8, Red=Glow|0xFF3125, Soft=Dim|0x53A6AC;
    int Lamp=>Emergency?Red:Day?Amber:LightBlue;
    int LampWhite=>Emergency?Dim|0xCB4533:Day?Glow|0xFFE7BA:White;
    static V v(float x,float y,float z)=>new V(x,y,z);
    static Q Y(float angle)=>Q.Euler(0,angle,0);
    static readonly V Up=V.up;
    static Color Ink(int k)=>new Color32((byte)(k>>16),(byte)(k>>8),(byte)k,255);
    Font type;
    Material flat,lit,shade,mirror;
    Mesh shadeMesh;
    Texture2D pane;
    Camera cameraBelow;
    RenderTexture buffer;
    static Q Fix(Q q)=>q.Equals(default(Q))?Q.identity:q;

    Transform MakeNode(string name,V p,Q q=default,Transform parent=null)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent?parent:transform,false);
        t.localPosition=p;t.localRotation=Fix(q);
        return t;
    }
    void Anchor(string name,V p)=>anchors.Add(name,MakeNode(name,p));
    void OnDestroy()
    {
        if(cameraBelow)cameraBelow.targetTexture=null;
        if(buffer)buffer.Release();
        foreach(var o in owned)if(o)Destroy(o);
    }
    Material Paint(int key)
    {
        if(paints.TryGetValue(key,out var existing))return existing;
        bool light=key>=Glow;
        var m=new Material(light?flat:lit){name="医用 "+key.ToString("X")};
        var tint=Ink(key);
        if(light)tint*=key>=Dim?.94f:2.25f;
        tint.a=1;
        m.SetColor("_BaseColor",tint);
        if(!light){
            m.SetFloat("_Metallic",key==Rail||key==Steel||key==Lead?.37f:.04f);
            m.SetFloat("_Smoothness",key==Bed?.19f:key==Coal?.63f:.42f);
        }
        paints.Add(key,m);owned.Add(m);
        return m;
    }
    sealed class Batch
    {
        public readonly List<V> pts=new();
        public readonly List<int> faces=new();
        public void Quad(V a,V b,V c,V d)
        {
            int i=pts.Count;
            pts.Add(a);pts.Add(b);pts.Add(c);pts.Add(d);
            faces.Add(i);faces.Add(i+1);faces.Add(i+2);
            if(c!=d){faces.Add(i);faces.Add(i+2);faces.Add(i+3);}
        }
        public Mesh Finish(string label)
        {
            var m=new Mesh{name=label,indexFormat=IndexFormat.UInt32};
            m.SetVertices(pts);m.SetTriangles(faces,0);
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
    }
    Batch Get(int color)
    {
        if(!batches.TryGetValue(color,out var b))batches.Add(color,b=new Batch());
        return b;
    }
    Transform Bake(string label,V at=default,Q q=default)
    {
        var group=MakeNode(label,at,q);
        foreach(var pair in batches){
            var t=MakeNode(label,V.zero,default,group);
            var mesh=pair.Value.Finish(label);owned.Add(mesh);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=Paint(pair.Key);
            if(pair.Key>=Glow)r.shadowCastingMode=ShadowCastingMode.Off;
        }
        batches.Clear();
        return group;
    }
    void Box(int color,V p,V size,Q q=default)
    {
        q=Fix(q);var b=Get(color);
        V x=q*V.right*(size.x*.5f),y=q*V.up*(size.y*.5f),z=q*V.forward*(size.z*.5f);
        b.Quad(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z);
        b.Quad(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z);
        b.Quad(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z);
        b.Quad(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z);
        b.Quad(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z);
        b.Quad(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z);
    }
    void Solid(V p,V size,Q q=default)=>MakeNode("碰撞",p,q).gameObject.AddComponent<BoxCollider>().size=size;
    void Block(int c,V p,V s,Q q=default){Box(c,p,s,q);Solid(p,s,q);}
    void Stroke(int c,V a,V b,float width)
    {
        V d=b-a;
        if(d.sqrMagnitude<1e-7f)return;
        Box(c,(a+b)*.5f,v(width,width,d.magnitude),Q.LookRotation(d,Abs(d.normalized.y)>.998f?V.right:Up));
    }

    // Rounded plate in the local XY plane with an optional open middle.
    void Plate(int c,V p,V s,float r,Q q=default,float border=0,bool arch=false)
    {
        q=Fix(q);var batch=Get(c);V h=q*V.forward*(s.z*.5f);
        V prev=default,inside=default;
        r=Min(r,Min(s.x,s.y)*.49999f);
        for(int i=0;i<=(arch?13:28);i++){
            int j=i/7%4;
            float a=(j*90+(i%7)*15)*Deg2Rad;
            V center=p+q*v((s.x*.5f-r)*(j==0||j==3?1:-1),(s.y*.5f-r)*(j<2?1:-1),0);
            V dir=q*v(Cos(a),Sin(a),0),outer=center+dir*r;
            V inner=border>0?center+dir*Max(.0001f,r-border):p;
            if(i>0){
                batch.Quad(prev-h,outer-h,outer+h,prev+h);
                batch.Quad(outer-h,prev-h,inside-h,inner-h);
                batch.Quad(prev+h,outer+h,inner+h,inside+h);
                if(border>0)batch.Quad(inner-h,inside-h,inside+h,inner+h);
            }
            prev=outer;inside=inner;
        }
    }
    void Flat(int c,V p,V size,float r,Q q=default,float line=0)=>
        Plate(c,p,v(size.x,size.z,size.y),r,Fix(q)*Q.Euler(90,0,0),line);
    void Cross(int c,V p,float w,Q q=default)
    {
        Box(c,p,v(w,w*.34f,.025f),q);
        Box(c,p,v(w*.34f,w,.024f),q);
    }
    Light Pool(V p,int c,float range,float power,V dir=default,float angle=110)
    {
        var l=MakeNode("间接照明",p).gameObject.AddComponent<Light>();
        l.type=LightType.Point;l.range=range;l.shadows=LightShadows.None;
        l.intensity=power;l.color=Ink(c);
        if(dir!=V.zero){
            l.type=LightType.Spot;l.spotAngle=angle;l.innerSpotAngle=angle*.53f;
            l.transform.localRotation=Q.LookRotation(dir,Abs(dir.normalized.y)>.97f?V.forward:V.up);
        }
        return l;
    }
    Transform Shade(V p,float width,float depth)
    {
        if(!shadeMesh){
            shadeMesh=new Mesh{name="脚影"};
            shadeMesh.vertices=new[]{v(-.5f,0,-.5f),v(-.5f,0,.5f),v(.5f,0,.5f),v(.5f,0,-.5f)};
            shadeMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            shadeMesh.triangles=new[]{0,1,2,2,3,0};owned.Add(shadeMesh);
            shade=new Material(Resources.Load<Shader>("Contact"));owned.Add(shade);
        }
        Transform t=MakeNode("环境遮蔽",p+Up*.019f);t.localScale=v(width,1,depth);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=shadeMesh;
        var mr=t.gameObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial=shade;mr.shadowCastingMode=ShadowCastingMode.Off;
        t.gameObject.layer=29;
        return t;
    }

    // High-resolution world-space printed signs. The front normal is local -Z.
    Canvas Sign(V p,Q q,float w,float h)
    {
        var go=new GameObject("标牌",typeof(RectTransform),typeof(Canvas));
        var rt=go.GetComponent<RectTransform>();rt.SetParent(transform,false);
        rt.localPosition=p;rt.localRotation=Fix(q);rt.localScale=V.one/400f;
        rt.sizeDelta=new Vector2(w*400,h*400);
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        return canvas;
    }
    void Label(string s,V p,Q q,float w,float h,int c=0xC8F5F0)
    {
        var canvas=Sign(p,q,w,h*1.75f);
        var g=new GameObject(s,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
        var rt=g.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform,false);
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var text=g.GetComponent<Text>();
        text.font=type;
        text.fontSize=RoundToInt(400*h);text.alignment=TextAnchor.MiddleCenter;
        text.text=s;text.color=Ink(c);text.raycastTarget=false;text.supportRichText=false;
        text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
    }
    void Glass(V p,Q q,float width,float height)
    {
        if(!pane){
            pane=new Texture2D(256,192,TextureFormat.RGBA32,false){name="低铁玻璃",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<192;y++)for(int x=0;x<256;x++){
                float tr=Abs(x-y*.49f-195),tl=Abs(x-y*.37f+45);
                float edge=Min(Min(x,255-x),Min(y,191-y));
                float alpha=.028f+.28f*Exp(-edge/5);
                if(tr<9||tl<12)alpha+=.059f;
                if(Abs(tr-14)<1.15f)alpha+=.11f;
                pane.SetPixel(x,y,new Color(.49f,.83f,.93f,alpha));
            }
            pane.Apply();owned.Add(pane);
        }
        var box=Sign(p,q,width,height);
        var g=new GameObject("玻璃",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
        var rt=g.GetComponent<RectTransform>();rt.SetParent(box.transform,false);
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var image=g.GetComponent<RawImage>();image.texture=pane;image.raycastTarget=false;
    }

    void Build()
    {
        lit=Resources.Load<Material>("Lit");flat=Resources.Load<Material>("Glow");
        type=Resources.Load<Font>("Slate");
        Deck();OuterWalls();Gallery();
        Reception();
        Cubicle(-1,0,3);Cubicle(1,0,9);
        Cubicle(-1,1,0);Cubicle(1,1,17);
        WardEquipment();
        Bake("细部");
    }



    void Deck()
    {
        V origin=v(0,-.09f,6.18f),size=v(18,.18f,18.26f);
        Block(Teal,origin,size);
        var floor=Bake("磨光的防滑地坪").GetChild(0);
        floor.gameObject.layer=29;
        var shader=Resources.Load<Shader>("RingDeck");
        if(shader&&shader.isSupported){
            mirror=new Material(shader){name="环区磨石地面"};owned.Add(mirror);
            mirror.SetFloat("_Indoors",1f);floor.GetComponent<MeshRenderer>().sharedMaterial=mirror;
            buffer=new RenderTexture(560,315,16,RenderTextureFormat.DefaultHDR){name="隔离科倒影",wrapMode=TextureWrapMode.Clamp};
            buffer.Create();owned.Add(buffer);
            cameraBelow=MakeNode("地坪反射",V.zero).gameObject.AddComponent<Camera>();
            cameraBelow.enabled=false;cameraBelow.allowMSAA=false;cameraBelow.allowHDR=true;
            cameraBelow.targetTexture=buffer;cameraBelow.clearFlags=CameraClearFlags.SolidColor;
            mirror.SetTexture("_View",buffer);
        }
        // Painted lanes branch at the bays; the notches count meters.
        for(int sign=-1;sign<=1;sign+=2){
            int ink=sign==1?Soft:Marigold;
            for(int i=0;i<3;i++){
                float z0=new[]{.1f,3.44f,10.24f}[i], z1=new[]{2.39f,9.20f,14.4f}[i];
                Box(ink,v(sign*.80f,.004f,(z0+z1)*.5f),v(.065f,.008f,z1-z0));
            }
            for(int i=0;i<2;i++){
                float z=2.92f+6.8f*i;
                Box(ink,v(sign*1.67f,.004f,z-.53f),v(1.80f,.007f,.068f));
                Box(ink,v(sign*1.67f,.004f,z+.53f),v(1.80f,.007f,.068f));
                for(int k=0;k<3;k++){
                    var a=v(sign*(1.20f+k*.27f),.007f,z);
                    Stroke(ink,a-v(sign*.18f,0,.20f),a,.045f);
                    Stroke(ink,a-v(sign*.18f,0,-.20f),a,.045f);
                }
            }
            for(int i=0;i<29;i++) {
                float z=i*.5f+.5f;
                Box(i%5==0?Cold:Steel,v(sign*.69f,.003f,z),v(i%5==0?.11f:.052f,.006f,.018f));
            }
            for(int i=0;i<9;i++){
                var a=v(sign*2.18f,.008f,i*1.62f+1.02f);
                Box(Base,a,v(.175f,.013f,.54f));
                Box(Emergency?Red:Soft,a+Up*.009f,v(.052f,.011f,.425f));
            }
        }
        Flat(Cold,v(0,.01f,13.57f),v(1.22f,.012f,1.22f),.61f,default,.028f);
        Cross(Cold,v(0,.022f,13.57f),.65f,Q.Euler(90,0,0));
        Bake("病床路线");
    }
    void OuterWalls()
    {
        Block(Base,v(0,1.84f,-2.92f),v(18,3.68f,.22f));
        for(int s=-1;s<=1;s+=2){
            Block(Base,v(s*8.95f,1.84f,6.16f),v(.22f,3.68f,18.36f));
            Block(Midnight,v(s*5.65f,1.84f,.56f),v(6.69f,3.68f,.22f));
            Block(Midnight,v(s*5.65f,1.84f,7.7f),v(6.69f,3.68f,.24f));
            // End wall is a double-skin porthole framed by ceramic cheeks.
            for(int i=0;i<3;i++){
                float x=(i-1)*5.88f;
                if(i==1&&s==1)continue;
                if(i==0&&s==1||i==2&&s==-1)continue;
                float w=i==1?4.80f:6.31f;
                V p=v(x,1.77f,15.21f);
                Plate(Midnight,p,v(w,3.48f,.27f),.81f,default,.475f);
                Plate(Steel,p-v(0,0,.11f),v(w-.42f,3.06f,.18f),.61f,default,.18f);
                Plate(Day?Ivory:Teal,p-v(0,0,.15f),v(w-.62f,2.86f,.12f),.51f,default,.068f);
                Plate(Day?Amber:Soft,p-v(0,0,.193f),v(w-.85f,2.63f,.038f),.395f,default,.022f);
                Glass(p,Q.identity,w-.49f,2.84f);
                Solid(p,v(w,3.65f,.12f));
                Box(Lead,v(x,.245f,15.08f),v(w,.475f,.37f));
                Flat(Cold,v(x,.502f,14.96f),v(w-.36f,.088f,.5f),.17f);
                Box(Lead,v(x,3.41f,15.11f),v(w,.435f,.41f));
                Box(Day?Amber:Soft,v(x,.365f,14.885f),v(w-.55f,.018f,.014f));
                var l=Pool(v(x,2.87f,14.69f),Day?0xFFD58A:0x78C6FF,7.15f,Day?7.35f:3.1f,v(.04f,-.52f,-1),130);
                l.name="窗外漫射";
            }
            for(int i=0;i<6;i++){
                float z=.96f+i*2.31f;
                Box(Rail,v(s*8.77f,1.84f,z),v(.17f,3.62f,.115f));
                Box(Lead,v(s*8.745f,2.81f,z+1.07f),v(.16f,.32f,2.06f));
                Box(Steel,v(s*8.667f,2.81f,z+1.07f),v(.04f,.028f,1.99f));
            }
            Box(Rail,v(s*8.76f,.2f,6.18f),v(.2f,.4f,17.95f));
            Bake("环带外墙");
        }
        Box(Lead,v(0,3.7f,6.1f),v(18,.12f,18.37f));
        for(int z=0;z<=6;z++)Box(Midnight,v(0,3.592f,z*2.9f-2.67f),v(18,.14f,.091f));
        for(int x=-6;x<=6;x++)Box(Midnight,v(x*1.45f,3.61f,6.1f),v(.053f,.086f,18));
        Bake("穿孔顶板");
        // Rear air lock with a small round window, etched cross, and gaskets.
        Plate(Rail,v(0,1.41f,-2.69f),v(3.91f,3.01f,.23f),.49f);
        Plate(Coal,v(0,1.38f,-2.57f),v(3.61f,2.89f,.17f),.39f);
        for(int s=-1;s<=1;s+=2){
            Plate(Teal,v(s*.82f,1.24f,-2.47f),v(1.61f,2.53f,.083f),.14f);
            Plate(Steel,v(s*.77f,1.55f,-2.41f),v(1.16f,.69f,.075f),.26f);
            Plate(Midnight,v(s*.77f,1.55f,-2.37f),v(1.09f,.62f,.042f),.23f);
            Box(Amber,v(s*.034f,1.19f,-2.41f),v(.019f,2.26f,.016f));
            Cross(Mint,v(s*.77f,1.55f,-2.33f),.29f);
        }
        Label("洁净区出口   /   EXIT",v(0,2.666f,-2.38f),Y(180),2.2f,.162f);
        Bake("传递门");
    }

    // Transverse service arches. Each carries its own short throw lamp.
    void Gallery()
    {
        for(int s=-1;s<=1;s+=2){
            Box(Coal,v(s*1.15f,3.49f,6.1f),v(.69f,.235f,18.0f));
            for(int j=0;j<3;j++){
                float x=s*(.934f+j*.22f);
                Box(j==1?Copper:Steel,v(x,3.41f,6.12f),v(.118f,.124f,17.97f));
            }
            Box(Lamp,v(s*2.098f,3.02f,7.7f),v(.036f,.035f,14.36f));
        }
        for(int i=0;i<6;i++){
            float z=-.42f+i*3.07f;
            V center=v(0,1.436f,z);
            Plate(Base,center,v(4.68f,3.74f,.24f),.97f,default,.185f,true);
            Plate(Steel,center-v(0,0,.023f),v(4.52f,3.58f,.252f),.89f,default,.066f,true);
            Plate(i==0||i==5?LampWhite:Lamp,center,v(4.39f,3.45f,.105f),.819f,default,.046f,true);
            // Only the curved head spans the access lane.
            if(i==5){Bake("端部拱圈");continue;}
            Box(Base,v(0,3.285f,z+1.49f),v(1.10f,.284f,2.58f));
            Flat(Cold,v(0,3.143f,z+1.49f),v(.79f,.059f,2.16f),.34f);
            Flat(LampWhite,v(0,3.109f,z+1.49f),v(.68f,.038f,2.06f),.3f);
            for(int j=-2;j<=2;j++)Box(Rail,v(0,3.086f,z+1.49f+j*.32f),v(.73f,.014f,.022f));
            var light=Pool(v(0,2.89f,z+1.12f),Emergency?0xFF4B30:Day?0xFFDC9A:0xBAF1FF,5.2f,Emergency?3.15f:3.23f);
            if(Emergency||ch==6)alarms.Add((light,light.intensity));
            Bake("中廊 / 第"+i+"跨");
        }
        // Suspended back-lit triage header above the incoming lane.
        foreach(int s in new[]{-1,1})
            Box(Steel,v(s*.745f,2.982f,.864f),v(.033f,.36f,.033f));
        Plate(Rail,v(0,2.641f,.864f),v(2.36f,.544f,.164f),.127f);
        Plate(Midnight,v(0,2.641f,.778f),v(2.29f,.474f,.044f),.095f);
        Cross(Amber,v(-.914f,2.643f,.740f),.309f);
        Label("隔 离 病 区    07",v(.186f,2.695f,.729f),Q.identity,1.60f,.177f);
        Label("Q U A R A N T I N E      /      W A R D",v(.185f,2.503f,.729f),Q.identity,1.67f,.057f,0x7EC2CB);
        Plate(Midnight,v(0,2.641f,.957f),v(2.29f,.474f,.044f),.095f);
        Label("↓   离 区 检 测",v(0,2.641f,.99f),Y(180),2.1f,.168f);
        // Lamp housings at the far end remain visible from the title view.
        foreach(int s in new[]{-1,1}){
            Box(Rail,v(s*.4f,2.99f,14.63f),v(.021f,.77f,.021f));
        }
        Plate(Coal,v(0,2.30f,14.63f),v(1.02f,1.02f,.245f),.51f);
        Plate(Lamp,v(0,2.30f,14.469f),v(.93f,.93f,.06f),.465f,default,.026f);
        Cross(Emergency?Red:Amber,v(0,2.3f,14.418f),.539f);
        Bake("导视");
    }


    // All panel art is drawn in the XY plane, facing local -Z.
    void Reception()
    {
        foreach(int s in new[]{-1,1}){
            V origin=v(1.32f*s,0,-.37f);
            var r=Y(-s*21);
            V At(float x,float y,float z)=>origin+r*v(x,y,z);
            string id=s<0?"entryScan":"exitScan";
            int tone=s<0?Mint:Amber;
            Anchor(id,At(0,1.169f,-.21f));
            Solid(origin+Up*.70f,v(.615f,1.396f,.45f),r);
            Shade(origin,1.38f,.92f);
            Flat(Lead,origin+Up*.089f,v(.718f,.165f,.508f),.167f,r);
            Plate(Steel,At(0,.75f,0),v(.488f,1.38f,.34f),.185f,r);
            Plate(Base,At(0,.704f,-.029f),v(.346f,1.26f,.334f),.144f,r);
            Plate(Ivory,At(0,1.159f,0),v(.651f,.67f,.407f),.196f,r);
            foreach(int side in new[]{-1,1}){
                Q q=r*Y(side==1?180:0);
                Plate(Coal,At(0,1.159f,side*.207f),v(.58f,.595f,.028f),.166f,q);
                Plate(tone,At(0,1.161f,side*.224f),v(.523f,.536f,.017f),.143f,q,.015f);
                Cross(tone,At(0,1.223f,side*.24f),.181f,q);
                Label(s<0?"入区消杀":"离区复检",At(0,1.012f,side*.245f),q,.48f,.085f);
                for(int i=0;i<6;i++)Box(Lead,At(0,.59f-i*.044f,side*.19f),v(.242f,.021f,.085f),q);
            }
            Box(tone,At(0,.168f,-.243f),v(.251f,.012f,.018f),r);
            Flat(tone,At(0,.813f,0),v(.556f,.038f,.399f),.16f,r);
            Pool(At(0,1.34f,-.27f),tone,1.06f,.245f);
        }
        // Front desk. Medical devices, emergency handset and an old wall clock.
        V p=v(-4.7f,0,-.76f);var q1=Y(-90);
        V L(float x,float y,float z)=>p+q1*v(x,y,z);
        Solid(p+Up*.481f,v(.944f,.954f,2.39f));Shade(p,1.96f,4.17f);
        Flat(Base,L(0,.449f,0),v(2.34f,.868f,.924f),.25f,q1);
        Flat(Cold,L(0,.892f,0),v(2.46f,.103f,1.057f),.29f,q1);
        Flat(Steel,L(0,.206f,0),v(2.36f,.065f,.95f),.25f,q1);
        Flat(Amber,L(0,.753f,0),v(2.36f,.021f,.937f),.25f,q1);
        Label("护 士 站      /      07",L(0,.50f,-.492f),q1,1.76f,.155f);
        Plate(Lead,L(0,1.264f,-.037f),v(.856f,.544f,.188f),.108f,q1);
        Plate(Coal,L(0,1.264f,-.135f),v(.785f,.484f,.021f),.076f,q1);
        Label(ch==8?"准予复岗":"夜班交接",L(0,1.324f,-.154f),q1,.65f,.102f);
        Label("M E D  ·  0 7 1 2",L(0,1.176f,-.154f),q1,.65f,.059f,0xF5BF70);
        Box(Steel,L(0,.991f,0),v(.084f,.21f,.083f),q1);
        Flat(Ivory,L(0,.963f,-.311f),v(.68f,.044f,.245f),.049f,q1);
        for(int i=0;i<3;i++)for(int j=0;j<10;j++)
            Box(i==0&&j==9?Amber:Teal,L(j*.061f-.272f,.993f,-.25f-.062f*i),v(.055f,.021f,.049f),q1);
        for(int i=0;i<6;i++)
            Flat(i==5?Rust:Ivory,L(.81f,.96f+i*.021f,0),v(.322f,.019f,.423f),.018f,q1*Y(i%2==0?8:-17));
        Plate(PadColor(),L(-.76f,1.118f,-.06f),v(.286f,.352f,.269f),.071f,q1);
        Plate(Coal,L(-.76f,1.314f,-.076f),v(.397f,.073f,.182f),.032f,q1);
        Anchor("station",L(0,1.22f,-.24f));Pool(L(0,2.51f,-.5f),0xFFC683,4.8f,3.88f);
        Box(Base,v(-6.21f,1.6f,-1.134f),v(.435f,3.2f,3.35f));
        Solid(v(-6.21f,1.6f,-1.134f),v(.435f,3.2f,3.35f));
        Plate(Coal,v(-5.91f,1.71f,-.92f),v(2.21f,1.96f,.17f),.32f,q1);
        Plate(Soft,v(-5.82f,1.71f,-.92f),v(2.071f,1.842f,.054f),.255f,q1,.029f);
        Cross(Amber,v(-5.77f,1.976f,-.92f),.524f,q1);
        Label("第 七 环 区  /  传 染 病 医 院",v(-5.76f,1.47f,-.92f),q1,1.918f,.115f);
        Label("N I G H T    S H I F T",v(-5.76f,1.18f,-.92f),q1,1.56f,.07f,0x85DED8);
        Bake("护士工作站");
        // The service lift descends to the transport level.
        V door=v(4.7f,0,-2.67f);
        Q face=Y(180);
        Plate(Rail,door+Up*1.49f,v(3.31f,3.195f,.323f),.395f,face);
        Plate(Coal,door+v(0,1.41f,.201f),v(3.01f,2.917f,.178f),.32f,face);
        Solid(door+v(0,1.5f,.12f),v(3.38f,3,.41f));
        foreach(int s in new[]{-1,1}){
            Plate(Steel,door+v(s*.626f,1.24f,.305f),v(1.24f,2.64f,.066f),.12f,face);
            Box(Lead,door+v(s*.628f,.967f,.344f),v(1.23f,.191f,.03f));
            Box(Amber,door+v(s*1.334f,1.30f,.321f),v(.044f,2.21f,.045f));
            for(int i=0;i<4;i++)Stroke(Base,door+v(s*.25f,1.69f+i*.12f,.368f),door+v(s*.481f,1.69f+i*.12f,.368f),.016f);
        }
        Label("运 送 层    ↓    B1",door+v(0,2.716f,.332f),face,2.11f,.132f);
        Anchor("lift",door+v(-1.493f,1.24f,.461f));
        Plate(Coal,door+v(-1.493f,1.24f,.37f),v(.29f,.53f,.14f),.09f,face);
        Label("▼",door+v(-1.493f,1.24f,.458f),face,.21f,.149f,0xFFD280);
        Pool(v(4.63f,2.74f,-.58f),0xACDAFA,5.5f,2.9f);
        Bake("地下升降");
    }
    int PadColor()=>Emergency?Rust:Wall;

    void Cubicle(int s,int end,int id)
    {
        float dz=end*7.1f;
        float front=end==0?.6f:7.7f,opening=end==0?2.95f:9.65f;
        float stop=end==0?7.7f:15.19f;
        float glassZ=end==0?5.93f:13.14f;
        float gapL=opening-1.206f,gapR=opening+1.206f;
        var side=Y(s*90);int accent=id==0?Amber:Emergency?Red:Mint;
        string digits=id==0?"—":ch==42&&id==3?"031":id.ToString("000");
        V F(float x,float y,float z)=>v(s*x,y,z);
        void Strip(int color,float x,float y,float z,float width,float h,float depth)=>
            Box(color,F(x,y,z),v(width,h,depth));
        // Two distinct zones of collision, leaving the open centre aperture.
        Solid(F(2.35f,1.78f,(front+gapL)*.5f),v(.224f,3.56f,gapL-front));
        Solid(F(2.35f,1.78f,(stop+gapR)*.5f),v(.194f,3.56f,stop-gapR));
        Strip(Rail,2.35f,1.80f,(gapL+front)*.5f,.22f,3.60f,gapL-front);
        Strip(Base,2.35f,1.73f,(gapL+front)*.5f,.244f,3.46f,gapL-front-.10f);
        Strip(Midnight,2.35f,3.22f,(front+stop)*.5f,.245f,.904f,stop-front);
        Strip(Steel,2.35f,2.76f,(front+stop)*.5f,.27f,.082f,stop-front);
        float w=stop-gapR;
        glassZ=(gapR+stop)*.5f;
        Strip(Teal,2.35f,.398f,glassZ,.206f,.786f,w);
        Strip(Base,2.35f,2.62f,glassZ,.206f,.295f,w);
        Strip(Steel,2.35f,.837f,glassZ,.341f,.107f,w);
        Strip(accent,2.196f,.703f,glassZ,.019f,.024f,w-.1f);
        // Deep rounded reveals and narrow glazing bead, with clear sight lines.
        Plate(Rail,F(2.35f,1.66f,glassZ),v(w,1.96f,.178f),.402f,side,.153f);
        Plate(Cold,F(2.35f,1.66f,glassZ),v(w-.205f,1.78f,.145f),.312f,side,.055f);
        Glass(F(2.35f,1.66f,glassZ),side,w-.16f,1.83f);
        for(int m=0;m<9;m++)
            Strip(Cold,2.326f,1.042f,glassZ+(m-4)*.149f,.037f,.036f,.066f);
        for(int m=-1;m<=1;m+=2){
            float edge=opening+m*1.222f;
            Strip(Base,2.35f,1.36f,edge,.315f,2.74f,.21f);
            Strip(Cold,2.35f,1.35f,edge-m*.089f,.343f,2.73f,.075f);
            Strip(Soft,2.177f,1.614f,edge,.019f,1.903f,.032f);
            Strip(Rust,2.35f,.45f,edge,.394f,.252f,.241f);
        }
        Strip(Lead,2.35f,2.565f,opening,.323f,.322f,2.32f);
        Strip(accent,2.35f,2.385f,opening,.27f,.026f,2.211f);
        Label(id==0?"旧 住 院 部    /    封 存":"隔 离 室    /    "+digits,F(2.139f,2.557f,opening),side,2.23f,.128f);
        Label("中 央 走 廊",F(2.563f,2.557f,opening),side*Y(180),2f,.126f);
        Strip(Lead,2.341f,.01f,opening,.273f,.018f,2.33f);
        for(int i=-6;i<=6;i++)Strip(Steel,2.341f,.027f,opening+i*.144f,.163f,.009f,.063f);

        // Blade signs visible head-on down the long axis of the gallery.
        float blade=opening-.922f;
        var sign=F(1.84f,2.224f,blade);
        Plate(Lead,sign,v(.844f,.69f,.163f),.14f);
        foreach(int m in new[]{-1,1}){
            V at=sign+V.forward*m*.089f;
            Plate(Coal,at,v(.787f,.617f,.047f),.11f);
            Q q=Y(m>0?180:0);
            Label(id==0?"旧区":digits,at+v(0,.038f,m*.033f),q,.675f,.311f,id==0?0xFFB85A:0xDDDCCA);
            Box(accent,at+v(0,-.218f,m*.024f),v(.462f,.018f,.016f));
        }
        V head=F(8.66f,1.66f,4.921f+dz);
        Plate(Base,head,v(3.78f,2.796f,.391f),.592f,side);
        Plate(Teal,head-F(.244f,0,0),v(3.50f,2.603f,.155f),.509f,side);
        Plate(Cold,head-F(.329f,0,0),v(3.29f,2.401f,.041f),.431f,side,.043f);
        Label(id==0?"停 用":digits,head+F(-.362f,.55f,0),side,2.2f,.494f);
        Box(Lead,head+F(-.365f,-.04f,0),v(.121f,.211f,2.90f));
        for(int i=-3;i<=3;i++){
            V point=head+F(-.446f,-.029f,i*.322f);
            Box(i%2==0?LightBlue:Steel,point,v(.048f,.094f,.108f));
        }
        Light lamp=Pool(F(4.24f,2.651f,3.968f+dz),Day?0xFFE0B0:Emergency?0xF49773:0xB5D7F5,5.31f,Emergency?1.836f:3.28f);
        if(Emergency||ch==6)alarms.Add((lamp,2.25f));
        Pool(F(7.19f,2.478f,5.29f+dz),id==0?0x76C0FF:0xFFD09B,4.10f,id==0?1.17f:2.46f);
        Flat(Base,F(6.08f,3.446f,4.95f+dz),v(3.21f,.174f,1.11f),.44f);
        Flat(LampWhite,F(6.08f,3.349f,4.95f+dz),v(2.89f,.059f,.79f),.377f,default,.147f);
        Bake("隔离舱 / "+digits);

        Bedstead(s,dz,id);
        if(id>0){
            V foot=id==17?v(3.54f,0,12.4f):F(5.4f,0,4.95f);
            Anchor("feet"+id,foot);
            Anchor("p"+id,id==17?v(2.08f,1.32f,12.40f):foot+F(-.35f,1.318f,0));
            if(id==17)Anchor("glass",v(2.08f,1.256f,12.75f));
            Instrument(s,id,id==17?10.42f:3.41f);
        }
    }


    void Bedstead(int s,float dz,int id)
    {
        V pos=v(s*7.11f,0,4.95f+dz);
        V F(float x,float y,float z)=>pos+v(s*x,y,z);
        Q side=Y(s*90);
        Solid(F(0,.487f,0),v(2.322f,.972f,1.006f));
        Shade(pos,4.1f,2.039f);
        Flat(Lead,F(0,.24f,0),v(1.73f,.122f,.713f),.23f);
        Flat(Steel,F(0,.499f,0),v(.713f,.55f,.45f),.168f);
        Flat(Base,F(0,.602f,0),v(1.837f,.093f,.817f),.14f);
        Flat(Cold,F(0,.716f,0),v(2.29f,.16f,1.014f),.187f);
        Flat(Ivory,F(0,.817f,0),v(2.18f,.141f,.939f),.151f);
        Plate(Bed,F(.753f,.955f,0),v(.676f,.225f,.466f),.111f,side*Q.Euler(13,0,0));
        for(int m=-1;m<=1;m+=2){
            // Medical gas rails, bumper guards and castors.
            Plate(Cold,F(m*1.123f,.895f,0),v(1.065f,.477f,.098f),.128f,side,.067f);
            Box(Rail,F(m*1.12f,.901f,0),v(.059f,.187f,.963f));
            foreach(int d in new[]{-1,1}){
                V wheel=F(m*.787f,.113f,d*.32f);
                Plate(Coal,wheel,v(.209f,.209f,.073f),.105f);
                Plate(Steel,wheel,v(.122f,.122f,.079f),.061f);
            }
            for(int k=0;k<3;k++)Box(Lead,F((k-1)*.535f,.849f,m*.511f),v(.064f,.407f,.052f));
            Box(Steel,F(0,1.048f,m*.503f),v(1.347f,.061f,.063f));
        }
        // Tucked striped cover; several pleats fall past the mattress edge.
        int fabric=id==0?Cold:Bed;
        Flat(fabric,F(-.29f,.911f,0),v(1.496f,.056f,.979f),.103f);
        for(int i=0;i<13;i++){
            float t=-.984f+i*.111f;
            float rise=.007f*Cos(i*1.81f)+.003f*i;
            Flat(i==10?Teal:fabric,F(t,.924f+rise,0),v(.135f,.042f,1),.044f);
            for(int d=-1;d<=1;d+=2){
                float hem=.215f+.084f*Sin(5.2f*t)+.013f*Cos(1.9f*i);
                Box(i==10?Teal:fabric,F(t,.949f+rise-hem*.5f,d*(.502f+.006f*Sin(i))),v(.117f,hem,.024f));
            }
        }
        Label(id==0?"封存   11 Y":ch==42&&id==3?"031":id.ToString("000"),F(-1.17f,.91f,0),side,.761f,.117f);
        // Suspended fluid and monitoring stand clear of the patient's face.
        V a=F(.724f,0,-.902f);
        Shade(a,.67f,.67f);
        Solid(a+Up*.895f,v(.133f,1.79f,.133f));
        for(int i=0;i<3;i++){
            var d=Y(i*60)*V.right*.255f;
            Stroke(Lead,a+Up*.049f-d,a+Up*.049f+d,.042f);
        }
        Box(Steel,a+Up*1.00f,v(.032f,1.97f,.032f));
        Box(Cold,a+Up*1.986f,v(.499f,.029f,.05f));
        V bag=a+v(s*-.144f,1.789f,0);
        Plate(Ivory,bag,v(.155f,.266f,.079f),.038f);
        Box(Teal,bag-v(0,.053f,0),v(.148f,.105f,.086f));
        Box(Steel,bag+Up*.137f,v(.027f,.127f,.043f));
        V last=bag-Up*.115f;
        for(int i=1;i<=12;i++){
            float k=i/12f;
            V pt=V.Lerp(bag-Up*.115f,F(.33f,.905f,-.421f),k)-Up*(.29f*Sin(k*PI));
            Stroke(Cold,last,pt,.011f);last=pt;
        }

        // Headwall cabinets and wall speaker.
        V h=F(.332f,0,1.379f);
        Shade(h,1.96f,1.37f);
        Flat(Lead,h+Up*.455f,v(.804f,.907f,.84f),.118f);
        Solid(h+Up*.471f,v(.819f,.941f,.84f));
        Flat(Ivory,h+Up*.946f,v(.875f,.063f,.912f),.087f);
        for(int i=0;i<3;i++){
            V door=h+v(-s*.404f,.237f+i*.237f,0);
            Plate(Teal,door,v(.698f,.21f,.047f),.061f,side);
            Box(Steel,door+v(-s*.044f,.041f,0),v(.069f,.039f,.258f));
        }
        for(int i=0;i<3;i++){
            V tube=h+v(-.094f+i*.148f,1.056f,.05f);
            Flat(i==2?Copper:Ivory,tube,v(.107f,.181f,.107f),.052f);
            Flat(Teal,tube+Up*.098f,v(.089f,.03f,.089f),.044f);
        }
        // A hanging curtain catches the downdraft from the old ventilation.
        V hook=F(-.202f,3.145f,-1.868f);
        Box(Steel,hook,v(2.945f,.047f,.057f));
        for(int k=-1;k<=1;k+=2)Stroke(Rail,hook+V.right*k,hook+V.right*k+Up*.48f,.037f);
        Bake("病床 / "+id.ToString("000"));
        for(int i=0;i<11;i++){
            float a1=(i%2==0?31:-31)+Sin(4.5f*i)*3f;
            Q q=Y(a1);
            float h1=2.714f+Sin(i*2.69f)*.031f;
            Box(Cold,v(0,-.058f,0),v(.018f,.12f,.021f));
            Box(i%2==0?Bed:Teal,v(0,-.11f-h1*.5f,0),v(.172f,h1,.023f));
            Box(Rail,v(0,-.20f,0),v(.173f,.029f,.025f));
            Box(Teal,v(0,.059f-h1,0),v(.175f,.053f,.025f));
            var curtain=Bake("摆帘",hook+v(s*(1.291f-i*.135f),0,0),q);
            curtains.Add((curtain,q));
        }
        Solid(hook+v(.604f*s,-1.567f,0),v(1.503f,3.12f,.126f));
        var fan=F(1.566f,2.056f,2.066f);
        Plate(Coal,fan,v(.954f,.954f,.093f),.24f,side);
        Plate(Rail,fan+v(-.087f*s,0,0),v(.917f,.917f,.103f),.445f,side,.052f);
        Bake("换气罩");
        for(int i=0;i<5;i++){
            Q q=Q.Euler(0,0,i*72);
            Plate(Teal,q*v(.196f,0,0),v(.366f,.135f,.044f),.066f,q*Q.Euler(30,0,14));
        }
        Plate(Cold,V.zero,v(.149f,.149f,.081f),.074f);
        fans.Add((Bake("排风叶",fan+v(-.103f*s,0,0),side),s*(id==0?24:135)));
    }

    void Instrument(int s,int id,float z)
    {
        V p=v(s*5.09f,0,z);
        Q q=Y(s*87f);
        V A(float x,float y,float f)=>p+q*v(x,y,f);
        Solid(p+Up*.734f,v(1.00f,1.468f,.653f),q);
        Shade(p,1.925f,1.725f);
        Flat(Lead,A(0,.169f,0),v(1.097f,.191f,.731f),.179f,q);
        Flat(Teal,A(0,.595f,0),v(.913f,.792f,.633f),.158f,q);
        for(int side=-1;side<=1;side+=2){
            Box(Steel,A(side*.473f,.628f,0),v(.057f,1.047f,.072f),q);
            Box(Rust,A(side*.474f,.871f,0),v(.081f,.185f,.094f),q);
        }
        Flat(Cold,A(0,.92f,0),v(1.129f,.083f,.86f),.145f,q);
        Plate(Ivory,A(0,1.314f,.048f),v(1.029f,.766f,.432f),.172f,q);
        Plate(Coal,A(0,1.323f,-.173f),v(.933f,.663f,.054f),.14f,q);
        Plate(Dim|0x0B3037,A(0,1.323f,-.205f),v(.853f,.575f,.027f),.091f,q);
        int c=Emergency?Red:Mint;
        Label("IR   /   "+id.ToString("000"),A(-.129f,1.507f,-.234f),q,.517f,.084f);
        Cross(c,A(.305f,1.499f,-.24f),.113f,q);
        // A legible two-channel trace on each physical treatment unit.
        int points=60;
        V Wave(int k){
            float value=k%21;
            float height=value==9?.117f:value==10?-.069f:value==7?-.021f:value==15?.027f:0;
            return A(-.389f+.778f*k/points,1.299f+height,-.234f);
        }
        for(int k=0;k<points;k++)Stroke(c,Wave(k),Wave(k+1),.009f);
        for(int k=0;k<6;k++)Box(k==5?Amber:Soft,A(.094f-k*.089f,1.113f,-.235f),v(.071f,.018f,.009f),q);
        for(int k=0;k<6;k++)Box(Midnight,A(0,.293f+.046f*k,-.307f),v(.553f,.026f,.051f),q);
        Plate(Base,A(0,.712f,-.317f),v(.691f,.217f,.057f),.052f,q);
        Label("干 预 系 统",A(0,.712f,-.359f),q,.635f,.083f);
        for(int k=-1;k<=1;k++){
            V pos=A(.254f*k,.963f,-.302f);
            Flat(Lead,pos,v(.198f,.041f,.122f),.042f,q);
            Flat(k==1?Amber:k==0?Cold:Teal,pos+Up*.022f,v(.146f,.044f,.103f),.022f,q);
        }
        Anchor("unit"+id,A(0,1.276f,-.294f));
        Bake("治疗机");
        Box(Soft,V.zero,v(.012f,.264f,.008f));
        var cursor=Bake("扫描",A(0,1.309f,-.247f),q);
        sweeps.Add((cursor,cursor.localPosition));
        Pool(A(-.23f,1.523f,-.504f),0x7ADFFF,1.232f,.226f);
    }


    void WardEquipment()
    {
        // Fuse panel, return bin and the old call button all sit at the
        // structural breaks, not inside the clear glazing panels.
        for(int i=0;i<3;i++){
            int s=i==0?1:-1;
            Q q=Y(s*90);
            float z=i switch{0=>7.656f,1=>7.068f,_=>8.145f};
            V at=v(s*2.111f,i==1?.686f:1.331f,z);
            V F(float x,float y,float f)=>at+q*v(x,y,f);
            if(i==0){
                Anchor("power",F(0,-.032f,-.21f));
                Solid(F(0,0,.014f),v(.826f,1.07f,.321f),q);
                Plate(Lead,at,v(.826f,1.077f,.307f),.14f,q);
                Plate(Base,F(0,0,-.165f),v(.746f,1.014f,.087f),.111f,q);
                Plate(Copper,F(0,.277f,-.223f),v(.714f,.331f,.059f),.083f,q);
                Label("应 急 电 源",F(0,.273f,-.268f),q,.685f,.114f);
                Box(Coal,F(0,-.172f,-.223f),v(.613f,.451f,.071f),q);
                for(int k=-1;k<=1;k++){
                    Box(Rail,F(k*.175f,-.202f,-.262f),v(.103f,.309f,.034f),q);
                    Box(k==0?Red:Cold,F(k*.175f,k==0?-.284f:-.113f,-.303f),v(.142f,.081f,.114f),q);
                }
                if(Emergency)alarms.Add((Pool(F(0,.3f,-.523f),0xFF4327,2.83f,1.02f),1.02f));
            }else if(i==1){
                Anchor("locker",F(0,.372f,-.39f));
                Solid(at,v(.861f,1.292f,.613f),q);
                Flat(Lead,at,v(.861f,1.293f,.652f),.178f,q);
                Flat(Ivory,F(0,.443f,0),v(.913f,.467f,.699f),.179f,q);
                Plate(Rust,F(0,.364f,-.347f),v(.769f,.182f,.046f),.076f,q);
                Plate(Coal,F(0,.364f,-.372f),v(.703f,.116f,.027f),.041f,q);
                Label("物品回收",F(0,.568f,-.37f),q,.686f,.092f,0x163B45);
                Box(Amber,F(0,.175f,-.329f),v(.556f,.018f,.021f),q);
                Cross(Steel,F(0,-.185f,-.329f),.239f,q);
                Shade(F(0,-.685f,0),1.25f,1.82f);
            }else{
                Anchor("bell",F(0,-.025f,-.181f));
                Plate(Ivory,at,v(.412f,.647f,.184f),.126f,q);
                Plate(Coal,F(0,-.076f,-.099f),v(.287f,.287f,.037f),.143f,q);
                Plate(Red,F(0,-.076f,-.136f),v(.193f,.193f,.093f),.096f,q);
                Label("呼 叫",F(0,.179f,-.11f),q,.341f,.08f,0x182A30);
                alarms.Add((Pool(F(0,-.089f,-.278f),0xFF311F,1.67f,.62f),.62f));
            }
        }
        Bake("应急设备");

        // The old recorder can be hidden independently after it is collected.
        V table=v(-5.33f,0,11.98f);
        Shade(table,1.69f,1.53f);
        Solid(table+Up*.478f,v(.851f,.955f,.693f));
        Flat(Steel,table+Up*.909f,v(.909f,.103f,.698f),.103f);
        Flat(Teal,table+Up*.331f,v(.868f,.077f,.671f),.106f);
        for(int i=0;i<4;i++){
            V leg=table+v(i%2==0?-.385f:.385f,0,i<2?-.28f:.28f);
            Box(Lead,leg+Up*.476f,v(.031f,.91f,.039f));
            Plate(Coal,leg+Up*.062f,v(.12f,.12f,.048f),.059f);
        }
        for(int i=0;i<3;i++)Flat(Cold,table+v(.07f,.388f+i*.025f,0),v(.42f,.019f,.325f),.016f,Y(i*12));
        Bake("推车");
        Flat(Coal,v(0,-.014f,0),v(.379f,.068f,.254f),.04f);
        Flat(Ivory,v(0,.028f,0),v(.34f,.033f,.22f),.027f);
        Flat(Lead,v(0,.051f,.025f),v(.295f,.014f,.14f),.016f);
        for(int side=-1;side<=1;side+=2){
            V reel=v(side*.081f,.063f,.025f);
            Flat(Rail,reel,v(.128f,.018f,.128f),.064f);
            Flat(Ivory,reel+Up*.008f,v(.084f,.012f,.084f),.042f);
            Flat(Coal,reel+Up*.014f,v(.027f,.017f,.027f),.013f);
        }
        for(int i=0;i<5;i++)Box(i==0?Red:Steel,v(i*.048f-.103f,.054f,-.071f),v(.041f,.026f,.031f));
        anchors.Add("recorder",Bake("录音机",table+Up*1.012f,Y(-31)));
        // A folded mattress pad hides the machine on the linen cart.
        Flat(Cold,v(0,.052f,-.18f),v(.77f,.092f,.564f),.084f);
        Flat(Bed,v(0,.101f,-.18f),v(.76f,.044f,.55f),.079f);
        for(int i=0;i<9;i++)
            Flat(i==2?Teal:Ivory,v((i-4)*.078f,.128f,-.18f),v(.069f,.023f,.51f),.012f);
        anchors.Add("pad",Bake("备用褥垫",table+v(0,1.099f,.178f),Y(-4)));
        Pool(table+v(.37f,1.655f,.26f),0xFFB363,1.925f,1.54f);

        V cabinet=v(-8.46f,0,9.623f);
        var face=Y(-90);
        V Shelf(float x,float y,float z)=>cabinet+face*v(x,y,z);
        Solid(cabinet+Up*.965f,v(.844f,1.927f,2.918f));
        Plate(Teal,cabinet+Up*.978f,v(2.919f,1.95f,.819f),.176f,face);
        Label("住 院 档 案      /      转 存",Shelf(0,1.794f,-.425f),face,2.687f,.133f);
        for(int i=0;i<5;i++)for(int j=-2;j<=2;j++){
            bool selected=i==3&&j==0;
            var p=Shelf(j*.539f,.239f+.309f*i,selected?-.566f:-.409f);
            Plate(selected?Copper:Base,p,v(.499f,.269f,selected?.387f:.066f),.047f,face);
            float d=selected?-.217f:-.053f;
            Box(selected?Amber:Steel,p+face*v(0,.046f,d),v(.244f,.049f,.052f),face);
            Box(Ivory,p+face*v(0,-.052f,d),v(.154f,.036f,.014f),face);
            if(selected)Anchor("drawer",p+face*v(0,.017f,d-.038f));
        }
        Pool(Shelf(0,2.18f,-1.15f),0x88D8FF,2.771f,1.423f);
        Bake("病案柜");
        // A raised tread and a physical receiver on the corridor side of 017.
        V wall=v(2.116f,0,11.614f);
        Q rot=Y(90);
        Plate(Cold,wall+Up*1.161f,v(.283f,.588f,.156f),.091f,rot);
        Plate(Lead,wall+v(-.107f,1.188f,0),v(.191f,.475f,.122f),.085f,rot);
        for(int d=-1;d<=1;d+=2)
            Plate(Coal,wall+v(-.168f,1.195f+d*.193f,0),v(.214f,.152f,.109f),.069f,rot);
        Box(Mint,wall+v(-.169f,.942f,0),v(.018f,.016f,.122f));
        for(int i=0;i<17;i++){
            float a=.21f+i*.67f;
            V point=wall+v(-.093f,.885f-.012f*i,.067f*Sin(a));
            Stroke(Lead,point,wall+v(-.097f,.873f-.012f*i,.067f*Sin(a+.67f)),.012f);
        }
        Label("017   /   通话",v(2.13f,.578f,12.41f),rot,1.43f,.102f);
        Bake("通话器");
    }

    void LateUpdate()
    {
        float t=Time.time;
        foreach(var (actor,foot) in feet){
            if(!foot)continue;
            bool visible=actor&&actor.gameObject.activeInHierarchy;
            if(visible!=foot.gameObject.activeSelf)foot.gameObject.SetActive(visible);
            if(visible){
                V pos=actor.position;pos.y=.026f;
                foot.SetPositionAndRotation(pos,Y(actor.eulerAngles.y));
            }
        }
        foreach(var (tip,point) in sweeps)
            tip.localPosition=point+tip.localRotation*V.right*(Repeat(t*.36f,.752f)-.376f);
        for(int i=0;i<curtains.Count;i++){
            var (r,q)=curtains[i];
            r.localRotation=q*Q.Euler(1.22f*Sin(t*1.24f+i*.16f),0,.65f*Sin(t*.628f+i*.13f));
        }
        foreach(var (blade,rate) in fans)blade.Rotate(0,0,rate*Time.deltaTime,Space.Self);
        for(int i=0;i<alarms.Count;i++){
            var (l,p)=alarms[i];
            float pulse=.5f+.5f*Sin(t*3.48f-i*1.53f);
            if(ch==6){
                if(scan!=1)continue;
                l.color=new Color(1,.055f,.02f);l.intensity=p*(.75f+pulse);
            }else if(Emergency&&scan>=0){
                l.color=scan==1?new Color(1,.11f,.055f):new Color(.25f,.77f,.9f);
                l.intensity=p*(scan==1?1.85f:.64f);
            }else l.intensity=p*(.48f+.71f*pulse+.10f*Sin(t*14.55f));
        }
        if(!cameraBelow)return;
        var eye=Camera.main;
        float h=transform.position.y;
        if(!eye || eye.transform.position.y<h+.024f){cameraBelow.enabled=false;return;}
        cameraBelow.enabled=true;
        cameraBelow.cullingMask=eye.cullingMask&~(1<<29);
        cameraBelow.depth=eye.depth-1;
        cameraBelow.aspect=eye.aspect;
        cameraBelow.fieldOfView=Min(121,eye.fieldOfView+6);
        cameraBelow.backgroundColor=eye.backgroundColor;
        cameraBelow.nearClipPlane=.048f;cameraBelow.farClipPlane=65;
        var source=eye.transform;
        cameraBelow.transform.SetPositionAndRotation(V.Reflect(source.position,Up)+Up*2*h,
            Q.LookRotation(V.Reflect(source.forward,Up),-V.Reflect(source.up,Up)));
        var view=cameraBelow.worldToCameraMatrix;
        V top=view.MultiplyPoint(Up*(h+.025f)),normal=view.MultiplyVector(Up).normalized;
        cameraBelow.ResetProjectionMatrix();
        cameraBelow.projectionMatrix=cameraBelow.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-V.Dot(normal,top)));
        mirror.SetMatrix("_MirrorVP",cameraBelow.projectionMatrix*view);
        mirror.SetFloat("_RainClock",t*.24f);
    }
}


