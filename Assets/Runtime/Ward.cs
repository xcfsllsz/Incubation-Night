using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static UnityEngine.Mathf;

/// <summary>Seventh Ring medical dispatch. The gallery follows the elevated
/// line. x=±2.35 are the two observation walls, with city windows to the right.
/// All furniture has simplified colliders, separate from the finish mesh.</summary>
[DefaultExecutionOrder(710)]
public sealed partial class Ward : MonoBehaviour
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
    Transform liftRoute,liftHandle,liftLeft,liftRight;
    Light carLight;
    bool Day=>ch==8;
    public bool LockedDown {get;private set;}
    public void LockExit()
    {
        LockedDown=true;
        if(liftRoute)liftRoute.gameObject.SetActive(true);
        // Only the exit reader and door change colour. Other amber wayfinding
        // (especially the lift switch) must remain legible during lockdown.
        var red=Paint(Red).GetColor("_BaseColor");
        Paint(ExitSignal).SetColor("_BaseColor",red);
        Paint(ExitClear).SetColor("_BaseColor",red);
    }
    // Washable wall panels, a lower impact band and satin stainless fittings.
    // Only equipment, signals and the actual luminaires need to emit light.
    const int Base=0xC4D1CA, Rail=0x819B97, Steel=0xACBAB9, Teal=0x568B82, Coal=0x182F34,
        Midnight=0x284B4A, Wall=0xF1EEE2, Ivory=0xF8F5E9, Cold=0xDEE6E1, Copper=0xAC7148,
        Bed=0xA5C4BA, Rust=0xB35736, Marigold=0xD9A145, Lead=0x526967,
        Dado=0xA6C9BA, Door=0x87B5A7, Trim=0x46786F, Ceiling=0xE5E6DE,
        Glow=0x1000000, Dim=0x2000000, White=Glow|0xF5F6EC,
        Amber=Glow|0xFFA345, Mint=Glow|0x61EBB8, Red=Glow|0xFF3125, Soft=Dim|0x75A79F,
        ExitSignal=Glow|0xFFB433, ExitClear=Glow|0x65E9B5, LiftGreen=Glow|0x06AD94,
        SignGreen=Dim|0x185C54, SignWhite=Dim|0xF0F2E8, Print=0x133F39, Paper=0xF8FBF4;
    int LampWhite=>Day?Glow|0xFFE7BA:White;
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
            bool metal=key==Rail||key==Steel||key==Lead;
            m.SetFloat("_Metallic",metal?.24f:0);
            m.SetFloat("_Smoothness",metal?.37f:key==Coal?.46f:.19f);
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
    internal static Canvas Sign(Transform parent,V p,Q q,float w,float h,float pixelsPerMeter=400f)
    {
        var go=new GameObject("标牌",typeof(RectTransform),typeof(Canvas));
        var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);
        rt.localPosition=p;rt.localRotation=Fix(q);rt.localScale=V.one/pixelsPerMeter;
        rt.sizeDelta=new Vector2(w,h)*pixelsPerMeter;
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
        return canvas;
    }
    // Physical em heights (metres) across all ward signage. Use one atlas
    // size so a room number and a desk label share the same glyph outlines.
    const float NumberSize=.20f, GuideSize=.14f, PanelSize=.10f, DeviceSize=.075f;
    void Label(string s,V p,Q q,float w,float h,int c=Paper)
        =>PrintSign(transform,type,s,p,q,w,h,c);
    internal static void PrintSign(Transform parent,Font type,string s,V p,Q q,float w,float h,int c)
    {
        const int em=40;
        var canvas=Sign(parent,p,q,w,h*1.6f,em/h);
        var g=new GameObject(s,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
        var rt=g.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform,false);
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var text=g.GetComponent<Text>();
        text.font=type;
        text.fontSize=em;text.alignment=TextAnchor.MiddleCenter;
        text.text=s;text.color=Ink(c);text.raycastTarget=false;text.supportRichText=false;
        text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
        if(Debug.isDebugBuild&&text.preferredWidth*h/em>w+.001f)
            Debug.LogWarning("病区标牌超宽 "+s);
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
        var box=Sign(transform,p,q,width,height);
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
        foreach(int id in left)Cubicle(id);
        foreach(int id in right)if(id!=Vista)Cubicle(id);
        WardEquipment();
        Bake("细部");
    }



    const float BackZ=-2.92f;
    // The outer wall steps back to the handrail at every glazed bay.
    // Cut both slabs to that profile so neither blocks the view down to the ring.
    void Slab(int color,float y,float thickness)
    {
        float edge=PaneX+.1f;
        Box(color,v((edge-9)/2,y,(EndZ+BackZ)/2),v(edge+9,thickness,EndZ-BackZ));
        void Wing(float a,float b)=>Box(color,v((9+edge)/2,y,(a+b)/2),v(9-edge,thickness,b-a));
        Wing(BackZ,FirstBay);
        for(int i=0;i<right.Length;i++)if(right[i]!=Vista)
            Wing(FirstBay+i*BayLength,FirstBay+(i+1)*BayLength);
    }
    void Deck()
    {
        Solid(v(0,-.09f,(EndZ+BackZ)/2),v(18,.18f,EndZ-BackZ));
        Slab(Base,-.09f,.18f);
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
        // Only working observation windows get a branch. The two colours run
        // uninterrupted past the empty rooms and never point into a shutter.
        foreach(int s in new[]{-1,1}){
            int ink=s>0?Trim:Marigold;
            void Lane(float a,float b)=>Box(ink,v(s*.8f,.004f,(a+b)/2),v(.052f,.008f,b-a));
            float start=.1f;
            foreach(int id in s<0?left:right){
                if(!Staffed(id))continue;
                float z=WindowZ(id);
                Lane(start,z-.53f);
                start=z+.53f;
                foreach(int d in new[]{-1,1})
                    Box(ink,v(s*1.43f,.004f,z+d*.53f),v(1.32f,.007f,.068f));
                for(int k=0;k<3;k++){
                    foreach(int d in new[]{-1,1})
                        Box(ink,v(s*(1.065f+k*.241f),.004f,z+d*.086f),
                            v(.049f,.008f,.258f),Y(-s*d*42));
                }
            }
            Lane(start,EndZ-.65f);
        }
        Bake("病床路线");
        if(ch==6){
            // The last pair points to the emergency switch on the left jamb.
            for(float z=3.2f;z<EndZ-1.5f;z+=BayLength*.5f){
                float x=-1.29f*InverseLerp(EndZ-8,EndZ-2,z);
                for(int s=-1;s<=1;s+=2)for(int i=0;i<2;i++)
                    Box(LiftGreen,v(x+s*.15f,.012f,z+i*.27f),v(.083f,.006f,.552f),Y(-s*34));
            }
            liftRoute=Bake("货梯疏散灯");
            liftRoute.gameObject.SetActive(false);
        }
    }

    void CityWindows(float start)
    {
        // Two full-height lights per bay share a low sill and bumper rail.
        float z=start+BayLength/2;
        Solid(v(PaneX,1.82f,z),v(.23f,3.64f,BayLength+.04f));
        Box(Dado,v(PaneX,.19f,z),v(.36f,.38f,BayLength));
        Box(Wall,v(PaneX,3.35f,z),v(.36f,.65f,BayLength));
        Box(Trim,v(2.161f,.069f,z),v(.018f,.138f,BayLength));
        Box(Steel,v(PaneX,.393f,z),v(.43f,.054f,BayLength));
        Flat(Trim,v(2.146f,.882f,z),v(.128f,.09f,BayLength),.06f);
        Q side=Y(90);
        for(int i=0;i<2;i++){
            float mid=start+BayLength*(.25f+i*.5f);
            V p=v(PaneX,1.72f,mid);
            Plate(Base,p,v(BayLength/2,2.88f,.242f),.355f,side,.116f);
            Plate(Steel,p-V.right*.087f,v(BayLength/2-.151f,2.73f,.129f),.281f,side,.045f);
            Plate(Lead,p-V.right*.132f,v(BayLength/2-.23f,2.65f,.049f),.252f,side,.015f);
            Glass(p,side,BayLength/2-.16f,2.73f);
            float post=mid-BayLength/4;
            Box(Rail,v(PaneX,1.73f,post),v(.29f,2.86f,.105f));
            Box(Steel,v(2.22f,.886f,post),v(.217f,.117f,.14f));
        }
        Pool(v(2.01f,2.75f,z),Day?0xFFE3AF:0x9BC6E3,7.2f,Day?4.6f:1.9f,v(-1,-.61f,0),128);
    }

    // At an oblique angle the windows also frame the neighbouring hospital
    // wings. Continue their slab edges and service bays above and below us.
    void WingFacade(float z,int facing)
    {
        const float storey=3.82f;
        for(int level=-7;level<=4;level++){
            float floor=level*storey;
            V At(float x,float y,float depth)=>v(x,floor+y,z+facing*depth);
            Box(0x243C4D,At(5.68f,1.81f,.127f),v(6.6f,storey,.038f));
            Box(0x51707C,At(5.68f,-.066f,.185f),v(6.6f,.21f,.18f));
            Box(Soft,At(5.68f,.061f,.25f),v(6.52f,.021f,.024f));
            for(int k=0;k<3;k++){
                float x=3.49f+k*2.16f;
                Box(0x435E70,At(x,1.83f,.153f),v(2.09f,3.39f,.031f));
                Box(0x152A3B,At(x,1.79f,.181f),v(1.81f,1.38f,.054f));
                bool lit=level!=0&&(level+2*k)%3==0;
                for(int j=0;j<2;j++)
                    Box(lit?Dim|0xA28C64:0x254658,At(x-.43f+j*.86f,1.8f,.215f),v(.79f,1.21f,.02f));
                Box(0x6D8490,At(x,1.06f,.236f),v(1.93f,.091f,.165f));
                Box(0x77929E,At(x+.99f,1.85f,.192f),v(.082f,3.47f,.082f));
            }
            Box(Amber,At(8.91f,2.91f,.246f),v(.043f,.49f,.061f));
        }
    }

    void OuterWalls()
    {
        Block(Wall,v(0,1.84f,BackZ),v(18,3.68f,.22f));
        Block(Wall,v(0,3.12f,EndZ),v(2.5f,1.12f,.22f));
        foreach(int s in new[]{-1,1}){
            Block(Wall,v(s*5.125f,1.84f,EndZ),v(7.75f,3.68f,.22f));
            Block(Base,v(s*8.95f,1.84f,(FirstBay+BackZ)/2),v(.22f,3.68f,FirstBay-BackZ));
            for(int i=0;i<left.Length;i++){
                float a=FirstBay+i*BayLength,z=a+BayLength/2;
                bool glass=s>0&&right[i]==Vista;
                bool prevGlass=s>0&&i>0&&right[i-1]==Vista;
                if(!glass||!prevGlass)
                    Block(Wall,v(s*5.65f,1.84f,a),v(6.69f,3.68f,.22f));
                if(glass!=prevGlass)WingFacade(a,glass?1:-1);
                if(glass){CityWindows(a);continue;}
                Block(Wall,v(s*8.95f,1.84f,z),v(.22f,3.68f,BayLength));
                for(int j=-1;j<=1;j++){
                    float rib=z+j*BayLength/3;
                    Box(Rail,v(s*8.77f,1.84f,rib-1.11f),v(.17f,3.62f,.115f));
                    Box(Lead,v(s*8.745f,2.81f,rib),v(.16f,.32f,2.06f));
                    Box(Steel,v(s*8.667f,2.81f,rib),v(.04f,.028f,1.99f));
                }
                Box(Rail,v(s*8.76f,.2f,z),v(.2f,.4f,BayLength));
            }
            Bake("环带外墙");
        }
        Slab(Ceiling,3.7f,.12f);
        for(float z=BackZ+.28f;z<EndZ;z+=BayLength/2)
            Box(Base,v(-3.3f,3.592f,z),v(11.4f,.14f,.091f));
        for(int x=-6;x<=1;x++)
            Box(Base,v(x*1.45f,3.61f,(EndZ+BackZ)/2),v(.053f,.086f,EndZ-BackZ));
        Bake("穿孔顶板");
        FreightLift();
        // Rear air lock with a small round window, etched cross, and gaskets.
        Plate(Rail,v(0,1.41f,-2.69f),v(3.91f,3.01f,.23f),.49f);
        Plate(Coal,v(0,1.38f,-2.57f),v(3.61f,2.89f,.17f),.39f);
        for(int s=-1;s<=1;s+=2){
            Plate(Teal,v(s*.82f,1.24f,-2.47f),v(1.61f,2.53f,.083f),.14f);
            Plate(Steel,v(s*.77f,1.55f,-2.41f),v(1.16f,.69f,.075f),.26f);
            Plate(Midnight,v(s*.77f,1.55f,-2.37f),v(1.09f,.62f,.042f),.23f);
            Box(ExitSignal,v(s*.034f,1.19f,-2.41f),v(.019f,2.26f,.016f));
            Cross(ExitClear,v(s*.77f,1.55f,-2.33f),.29f);
        }
        Label("洁净区出口",v(0,2.666f,-2.38f),Y(180),2.2f,GuideSize);
        Bake("传递门");
    }

    void Gallery()
    {
        // A smooth service soffit with recessed light panels. Keep the vents
        // above the side signs so the room number is visible from both ends.
        float span=EndZ-BackZ,center=(EndZ+BackZ)/2;
        Box(Ceiling,v(0,3.36f,center),v(4.62f,.30f,span));
        foreach(int s in new[]{-1,1}){
            Box(Base,v(s*1.89f,3.18f,center),v(.81f,.18f,span));
            Box(Rail,v(s*1.495f,3.107f,center),v(.03f,.055f,span));
        }
        float pitch=BayLength/2;
        for(int i=0;i<left.Length*2;i++){
            float z=FirstBay+i*pitch;
            Box(Base,v(0,3.201f,z),v(4.42f,.034f,.028f));
            float mid=z+pitch/2;
            foreach(int s in new[]{-1,1}){
                if(i%2==1)continue;
                Box(Steel,v(1.89f*s,3.084f,mid),v(.41f,.023f,.80f));
                for(int j=-3;j<=3;j++)
                    Box(Lead,v(1.89f*s,3.07f,mid+j*.09f),v(.32f,.01f,.035f));
            }
            Flat(Steel,v(0,3.173f,mid),v(.76f,.085f,1.89f),.064f);
            Flat(LampWhite,v(0,3.127f,mid),v(.675f,.024f,1.81f),.031f);
            Box(Base,v(0,3.112f,mid),v(.68f,.014f,.024f));
            var light=Pool(v(0,2.93f,mid),Day?0xFFE4B9:0xFFF9EC,5.9f,Day?2.6f:4.5f);
            if(ch==6)alarms.Add((light,light.intensity));
            if(i%4==3)Bake("中廊 / 第"+(i/4+1)+"段");
        }

        // Use one grid for all double-sided signs, including the entrance.
        void Board(float z,string first,string second,string reverse,bool hospital=false){
            const float y=2.645f;
            foreach(int s in new[]{-1,1})
                Box(Steel,v(s*.64f,2.999f,z),v(.022f,.446f,.022f));
            Plate(Steel,v(0,y,z),v(1.90f,.40f,.095f),.045f);
            Plate(SignGreen,v(0,y,z),v(1.86f,.364f,.104f),.03f);
            Box(SignWhite,v(0,y,z-.055f),v(.009f,.197f,.004f));
            if(hospital)Cross(SignWhite,v(-.733f,y,z-.068f),.163f);
            Label(first,v(hospital?-.356f:-.45f,y,z-.06f),Q.identity,hospital?.56f:.805f,GuideSize);
            Label(second,v(.45f,y,z-.06f),Q.identity,.805f,GuideSize);
            Label(reverse,v(0,y,z+.06f),Y(180),1.72f,GuideSize);
        }
        Board(1.28f,"07 病区","货梯 ↑","↑ 离区复检",true);
        Board(Offset(3),"← 003","009 →","↑ 护士站 · 出口");
        Board(Offset(0),"← 旧区","货梯 ↑","↑ 003 · 009");
        Board(Offset(6),"← 006","货梯 ↑","↑ 护士站 · 出口");
        Board(Offset(16),"← 007","016–017 →","↑ 旧区 · 护士站");
        Board(Offset(17),"货梯 ↑","017 →","↑ 离区复检");
        Bake("病区导视");
    }

    public void PullLift(float hold)=>liftHandle.localPosition=Up*Lerp(.105f,-.105f,hold);
    public void OpenLift(float amount)
    {
        liftLeft.localPosition=V.left*(amount*1.236f);
        liftRight.localPosition=V.right*(amount*1.236f);
        carLight.intensity=Max(carLight.intensity,amount*3.1f);
    }
    void FreightLift()
    {
        // Each steel leaf carries its own collision surface and slides behind
        // the fixed jamb. The closed stop is 41 cm in front of the end wall.
        V At(float x,float y,float depth)=>v(x,y,EndZ-depth);
        foreach(int s in new[]{-1,1}){
            Plate(Steel,At(s*.622f,1.25f,.21f),v(1.23f,2.62f,.078f),.027f);
            Box(Lead,At(s*.622f,.915f,.255f),v(1.221f,.196f,.02f));
            for(int i=0;i<4;i++)Stroke(Lead,At(s*.25f,1.69f+i*.12f,.255f),At(s*.481f,1.69f+i*.12f,.255f),.016f);
            var leaf=Bake("货梯滑门");
            var stop=leaf.gameObject.AddComponent<BoxCollider>();
            stop.center=At(.625f*s,1.28f,.23f);stop.size=v(1.25f,2.56f,.36f);
            if(s<0)liftLeft=leaf;else liftRight=leaf;
        }
        foreach(int s in new[]{-1,1}){
            Block(Rail,At(1.68f*s,1.48f,.32f),v(.92f,2.96f,.048f));
            Box(Coal,At(1.493f*s,1.28f,.353f),v(.584f,2.56f,.016f));
            Box(LiftGreen,At(s*1.752f,1.34f,.371f),v(.044f,2.24f,.016f));
        }
        Plate(Rail,At(0,2.865f,.24f),v(4.28f,.684f,.18f),.105f);
        Box(Coal,At(0,2.55f,.335f),v(3.568f,.101f,.038f));
        Plate(SignGreen,At(0,2.778f,.34f),v(2.47f,.399f,.075f),.03f);
        Label("货梯 ↓ B1 运送层",At(0,2.778f,.385f),Q.identity,2.32f,NumberSize);
        Plate(Amber,At(-1.49f,1.295f,.365f),v(.424f,.8f,.104f),.073f);
        Plate(Coal,At(-1.49f,1.295f,.419f),v(.38f,.752f,.039f),.059f);
        Label("紧急降层",At(-1.49f,1.545f,.445f),Q.identity,.35f,DeviceSize);
        Box(Lead,At(-1.49f,1.239f,.447f),v(.108f,.331f,.028f));
        Label("▼",At(-1.49f,1.012f,.445f),Q.identity,.22f,PanelSize,0xFFD280);
        Anchor("lift",At(-1.49f,1.24f,.52f));
        Pool(At(0,2.66f,1.88f),0xB6F5F0,4.5f,2.45f);
        Bake("B1 货梯");
        Box(Amber,At(-1.49f,1.24f,.482f),v(.292f,.081f,.067f));
        liftHandle=Bake("紧急降层手柄");PullLift(0);
        // Recessed car behind the fire-rated doors.
        Block(Lead,At(0,-.048f,-1.35f),v(2.64f,.096f,2.7f));
        Box(Steel,At(0,.005f,.11f),v(2.43f,.01f,.56f));
        Box(Amber,At(0,.013f,.27f),v(2.4f,.007f,.041f));
        Block(Steel,At(0,1.35f,-2.68f),v(2.65f,2.7f,.11f));
        Box(Base,At(0,2.61f,-1.35f),v(2.64f,.1f,2.71f));
        Flat(White,At(0,2.54f,-1.35f),v(.78f,.03f,1.96f),.046f);
        for(int s=-1;s<=1;s+=2){
            Block(Rail,At(1.31f*s,1.29f,-1.35f),v(.12f,2.58f,2.72f));
            Box(Lead,At(1.229f*s,.8f,-1.35f),v(.062f,.2f,2.63f));
            Box(Cold,At(1.195f*s,.87f,-1.35f),v(.055f,.06f,2.59f));
            Box(White,At(1.199f*s,1.57f,-2.55f),v(.036f,1.74f,.036f));
        }
        Box(Lead,At(0,.8f,-2.59f),v(2.51f,.2f,.08f));
        Box(Cold,At(0,.87f,-2.53f),v(2.4f,.06f,.05f));
        Plate(SignGreen,At(0,1.65f,-2.56f),v(1.57f,.43f,.07f),.05f);
        Label("▼  B1  运送层",At(0,1.65f,-2.515f),Q.identity,1.45f,NumberSize);
        carLight=Pool(At(0,2.22f,-1.3f),0xDCF8FF,3.84f,0);
        Bake("货梯轿厢");
    }

    // All panel art is drawn in the XY plane, facing local -Z.
    void Reception()
    {
        foreach(int s in new[]{-1,1}){
            V origin=v(1.32f*s,0,-.37f);
            var r=Y(-s*21);
            V At(float x,float y,float z)=>origin+r*v(x,y,z);
            string id=s<0?"entryScan":"exitScan";
            int tone=s<0?Mint:ExitSignal;
            // At checkout the player approaches the ward-facing sensor.
            bool checkout=s>0&&ch==6;
            Anchor(id,At(0,1.169f,checkout?.255f:-.21f));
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
                Label(s<0?"入区检测":"离区复检",At(0,1.012f,side*.245f),q,.48f,DeviceSize);
                for(int i=0;i<6;i++)Box(Lead,At(0,.59f-i*.044f,side*.19f),v(.242f,.021f,.085f),q);
            }
            Box(tone,At(0,.168f,-.243f),v(.251f,.012f,.018f),r);
            Flat(tone,At(0,.813f,0),v(.556f,.038f,.399f),.16f,r);
            var reader=Pool(At(0,1.34f,checkout?.38f:-.27f),tone,1.06f,.245f);
            if(checkout){
                alarms.Add((reader,.85f));
                alarms.Add((Pool(v(.38f,2.47f,-1.38f),Red,4.5f,0),3.6f));
            }
        }
        // Nurses' station, desk phone and handover folders.
        V p=v(-4.7f,0,-.76f);var q1=Y(-90);
        V L(float x,float y,float z)=>p+q1*v(x,y,z);
        Solid(p+Up*.481f,v(.944f,.954f,2.39f));Shade(p,1.96f,4.17f);
        Flat(Base,L(0,.449f,0),v(2.34f,.868f,.924f),.25f,q1);
        Flat(Cold,L(0,.892f,0),v(2.46f,.103f,1.057f),.29f,q1);
        Flat(Steel,L(0,.206f,0),v(2.36f,.065f,.95f),.25f,q1);
        Flat(Trim,L(0,.753f,0),v(2.36f,.046f,.937f),.25f,q1);
        Label("护士站",L(0,.50f,-.492f),q1,1.76f,GuideSize,Print);
        Plate(Lead,L(0,1.264f,-.037f),v(.856f,.544f,.188f),.108f,q1);
        Plate(Coal,L(0,1.264f,-.135f),v(.785f,.484f,.021f),.076f,q1);
        Label("夜班交接",L(0,1.324f,-.154f),q1,.65f,PanelSize);
        Label("工号 0712",L(0,1.176f,-.154f),q1,.65f,DeviceSize,0xB7D9CB);
        Box(Steel,L(0,.991f,0),v(.084f,.21f,.083f),q1);
        Flat(Ivory,L(0,.963f,-.311f),v(.68f,.044f,.245f),.049f,q1);
        for(int i=0;i<3;i++)for(int j=0;j<10;j++)
            Box(i==0&&j==9?Amber:Teal,L(j*.061f-.272f,.993f,-.25f-.062f*i),v(.055f,.021f,.049f),q1);
        for(int i=0;i<6;i++)
            Flat(i==5?Rust:Ivory,L(.81f,.96f+i*.021f,0),v(.322f,.019f,.423f),.018f,q1*Y(i%2==0?8:-17));
        Plate(Wall,L(-.76f,1.082f,-.07f),v(.323f,.274f,.247f),.04f,q1);
        Plate(Midnight,L(-.76f,1.162f,-.197f),v(.226f,.05f,.018f),.012f,q1);
        for(int row=0;row<3;row++)for(int col=-1;col<=1;col++)
            Box(Trim,L(-.76f+col*.053f,1.097f-row*.041f,-.201f),v(.041f,.026f,.021f),q1);
        Plate(Lead,L(-.76f,1.268f,-.067f),v(.397f,.052f,.115f),.025f,q1);
        foreach(int d in new[]{-1,1})
            Plate(Lead,L(-.76f+d*.162f,1.246f,-.067f),v(.083f,.089f,.139f),.026f,q1);
        Anchor("station",L(0,1.22f,-.24f));Pool(L(0,2.51f,-.5f),0xFFE7BF,4.8f,3.1f);
        Box(Base,v(-6.21f,1.6f,-1.134f),v(.435f,3.2f,3.35f));
        Solid(v(-6.21f,1.6f,-1.134f),v(.435f,3.2f,3.35f));
        Plate(SignWhite,v(-5.95f,1.91f,-.92f),v(2.21f,1.12f,.11f),.055f,q1);
        Cross(SignGreen,v(-5.875f,2.12f,-.92f),.34f,q1);
        Label("第七环区传染病医院",v(-5.88f,1.73f,-.92f),q1,1.918f,GuideSize,Print);
        Bake("护士工作站");
        // The unit rolls out from the open docking bay opposite reception.
        V door=v(4.7f,0,-2.67f);
        Q face=Y(180);
        Anchor("dock",door+V.forward*1.04f);
        Plate(Rail,door+Up*1.37f,v(2.71f,2.88f,.22f),.325f,face);
        Plate(Coal,door+v(0,1.14f,.132f),v(2.34f,2.36f,.067f),.21f,face);
        Solid(door+Up*1.38f,v(2.71f,2.81f,.34f));
        foreach(int s in new[]{-1,1}){
            Box(ExitSignal,door+v(s*1.066f,1.18f,.177f),v(.042f,1.96f,.039f));
            Box(Marigold,door+v(s*.857f,.005f,1.05f),v(.062f,.01f,1.76f));
            for(int i=0;i<6;i++)
                Box(Lead,door+v(s*.563f,.69f+i*.107f,.184f),v(.67f,.041f,.041f));
        }
        Label("收容机停靠位",door+v(0,2.54f,.125f),face,1.56f,GuideSize,Print);
        Pool(v(4.63f,2.74f,-.58f),0xACDAFA,5.5f,2.9f);
        Bake("收容机停靠位");
    }

    void Cubicle(int id)
    {
        int s=Side(id);
        float dz=Offset(id),front=FirstBay+dz,stop=front+BayLength,opening=dz+2.95f;
        float gapL=opening-1.206f,gapR=opening+1.206f;
        var side=Y(s*90);int accent=id==0?Marigold:Staffed(id)?Trim:Rail;
        string digits=id==0?"—":ch==42&&id==3?"031":id.ToString("000");
        V F(float x,float y,float z)=>v(s*x,y,z);
        void Strip(int color,float x,float y,float z,float width,float h,float depth)=>
            Box(color,F(x,y,z),v(width,h,depth));
        // Only the pre-epidemic archive film has an open door.
        bool open=ch==42&&id==3;
        if(!open)SealBay(s,id,opening,front,stop,gapR);
        // Wall sections on each side of the service hatch.
        Solid(F(2.35f,1.78f,(front+gapL)*.5f),v(.224f,3.56f,gapL-front));
        Solid(F(2.35f,1.78f,(stop+gapR)*.5f),v(.194f,3.56f,stop-gapR));
        Strip(Rail,2.35f,1.80f,(gapL+front)*.5f,.22f,3.60f,gapL-front);
        Strip(Wall,2.35f,1.73f,(gapL+front)*.5f,.244f,3.46f,gapL-front-.025f);
        Strip(Wall,2.35f,3.22f,(front+stop)*.5f,.245f,.904f,stop-front);
        Strip(Dado,2.346f,.55f,(gapL+front)*.5f,.26f,1.1f,gapL-front);
        Strip(Trim,2.21f,.068f,(gapL+front)*.5f,.04f,.136f,gapL-front);
        Strip(Trim,2.169f,.90f,(gapL+front)*.5f,.093f,.131f,gapL-front-.14f);
        // Wall-mounted hand rub, with a sight gauge and drip tray above the rail.
        if(!open&&(Staffed(id)||id==1)){
            V dispenser=F(2.196f,1.385f,(gapL+front)*.5f);
            Plate(Trim,dispenser,v(.27f,.44f,.072f),.039f,side);
            Plate(Ivory,dispenser-F(.075f,0,0),v(.236f,.399f,.141f),.054f,side);
            Plate(Teal,dispenser-F(.152f,.031f,0),v(.041f,.156f,.013f),.02f,side);
            Cross(Trim,dispenser+F(-.155f,.115f,0),.071f,side);
            Box(Lead,dispenser+F(-.084f,-.213f,0),v(.097f,.041f,.109f));
            Flat(Cold,dispenser+F(-.064f,-.32f,0),v(.234f,.024f,.249f),.04f);
            Box(Steel,dispenser+F(.02f,-.246f,0),v(.04f,.132f,.114f));
        }
        Strip(Steel,2.35f,2.76f,(front+stop)*.5f,.27f,.082f,stop-front);
        float w=stop-gapR;
        float glassZ=(gapR+stop)*.5f;
        Strip(Dado,2.35f,.398f,glassZ,.206f,.786f,w);
        Strip(Trim,2.226f,.068f,glassZ,.042f,.136f,w);
        Strip(Wall,2.35f,2.62f,glassZ,.206f,.295f,w);
        Strip(Steel,2.35f,.837f,glassZ,.341f,.107f,w);
        // Deep rounded reveals and narrow glazing bead, with clear sight lines.
        Plate(Rail,F(2.35f,1.66f,glassZ),v(w,1.96f,.178f),.402f,side,.153f);
        Plate(Cold,F(2.35f,1.66f,glassZ),v(w-.205f,1.78f,.145f),.312f,side,.055f);
        if(open)Glass(F(2.35f,1.66f,glassZ),side,w-.16f,1.83f);
        for(int m=0;m<9;m++)
            Strip(Cold,2.326f,1.042f,glassZ+(m-4)*.149f,.037f,.036f,.066f);
        for(int m=-1;m<=1;m+=2){
            float edge=opening+m*1.222f;
            Strip(Base,2.35f,1.36f,edge,.315f,2.74f,.21f);
            Strip(Cold,2.35f,1.35f,edge-m*.089f,.343f,2.73f,.075f);
            Strip(Trim,2.35f,.45f,edge,.352f,.252f,.208f);
        }
        Strip(Wall,2.35f,2.565f,opening,.323f,.322f,2.32f);
        Strip(accent,2.35f,2.395f,opening,.328f,.027f,2.211f);
        Label(id==0?"旧住院部（封存）":digits+" 病室",F(2.175f,2.565f,opening),side,2.23f,PanelSize,Print);
        Label("清洁走廊",F(2.526f,2.565f,opening),side*Y(180),2f,PanelSize,Print);
        Strip(Lead,2.341f,.01f,opening,.273f,.018f,2.33f);
        for(int i=-6;i<=6;i++)Strip(Steel,2.341f,.027f,opening+i*.144f,.163f,.009f,.063f);

        // Blade signs visible head-on down the long axis of the gallery.
        float blade=opening-.922f;
        var sign=F(1.917f,2.292f,blade);
        Plate(Rail,sign,v(.624f,.356f,.079f),.035f);
        foreach(int m in new[]{-1,1}){
            V at=sign+V.forward*m*.043f;
            Plate(SignWhite,at,v(.60f,.329f,.013f),.025f);
            Q q=Y(m>0?180:0);
            Label(id==0?"旧区":digits,at+v(0,.014f,m*.014f),q,.535f,NumberSize,id==0?0x85451F:Print);
            Box(accent,at+v(0,-.136f,m*.009f),v(.589f,.047f,.007f));
        }
        // Wall-mounted bedhead services. Keep the area behind the patient's
        // face clear, with a reading lamp above and paired medical gas outlets.
        V head=F(8.76f,1.49f,4.921f+dz);
        Plate(Dado,head,v(3.96f,2.98f,.18f),.055f,side);
        Plate(Cold,head-F(.133f,0,0),v(3.33f,.282f,.119f),.034f,side);
        Box(Trim,head+F(-.196f,-.105f,0),v(.01f,.02f,3.28f));
        foreach(int d in new[]{-1,1}){
            V sockets=head+F(-.205f,0,d*1.03f);
            for(int i=0;i<2;i++){
                V point=sockets+F(0,0,i*d*.18f);
                Plate(Steel,point,v(.113f,.113f,.045f),.055f,side);
                Plate(i==0?Trim:Marigold,point-F(.029f,0,0),v(.076f,.076f,.022f),.038f,side);
                Plate(Coal,point-F(.045f,0,0),v(.036f,.036f,.012f),.018f,side);
            }
        }
        Box(Wall,head+F(-.192f,.924f,0),v(.226f,.114f,1.49f));
        Box(Staffed(id)?LampWhite:Cold,head+F(-.22f,.855f,0),v(.168f,.029f,1.386f));
        if(Staffed(id)){
            Light lamp=Pool(F(4.24f,2.651f,3.968f+dz),Day?0xFFE0B0:0xF3F6F1,5.31f,3.18f);
            if(ch==6)alarms.Add((lamp,2.25f));
            Pool(F(7.19f,2.478f,5.29f+dz),0xFFD09B,4.10f,2.46f);
        }else Pool(F(6.1f,2.85f,4.95f+dz),0xDBE9E4,4.6f,1.65f);
        Flat(Base,F(6.08f,3.446f,4.95f+dz),v(3.21f,.174f,1.11f),.44f);
        Flat(Staffed(id)?LampWhite:Soft,F(6.08f,3.349f,4.95f+dz),v(2.89f,.059f,.79f),.377f,default,.147f);
        Bake("隔离舱 / "+digits);

        Bedstead(s,dz,id);
        if(Staffed(id)){
            V foot=open?F(5.4f,0,4.95f+dz):F(3.10f,0,WindowZ(id));
            Anchor("feet"+id,foot);
            Instrument(s,id,3.41f+dz);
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
        Plate(SignWhite,F(-1.17f,.91f,0),v(.374f,.151f,.029f),.014f,side);
        Label(id==0?"封存":ch==42&&id==3?"031":id.ToString("000"),F(-1.193f,.91f,0),side,.34f,DeviceSize,Print);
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
        Solid(hook+v(.604f*s,-1.567f,0),v(1.503f,3.12f,.126f));
        // Keep the unused rooms furnished, but batch the hanging linen and
        // vents with the bed instead of ticking 88 more moving curtains.
        if(!Staffed(id)){
            int folds=6+id%6;
            for(int i=0;i<folds;i++){
                V pleat=hook+v(s*(1.291f-i*.135f),-1.45f,0);
                Q turn=Y(i%2==0?31:-31);
                Box(i%2==0?Bed:Teal,pleat,v(.172f,2.79f,.023f),turn);
                Box(Rail,pleat+Up*1.31f,v(.173f,.041f,.029f),turn);
            }
            V vent=F(1.52f,2.056f,1.84f);
            Box(Lead,vent,v(.94f,.53f,.102f),side);
            for(int i=-2;i<=2;i++)
                Box(Steel,vent+v(-s*.06f,i*.09f,0),v(.84f,.027f,.063f),side);
            Bake("备用病床 / "+id.ToString("000"));
            return;
        }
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
        var fan=F(1.566f,2.356f,2.066f);
        Plate(Lead,fan,v(.914f,.914f,.093f),.06f,side);
        Plate(Cold,fan+v(-.126f*s,0,0),v(.945f,.945f,.158f),.069f,side,.061f);
        for(int slat=-5;slat<=5;slat++)
            Box(Base,fan+v(-.194f*s,slat*.075f,0),v(.835f,.047f,.046f),side);
        Bake("换气罩");
        for(int i=0;i<5;i++){
            Q q=Q.Euler(0,0,i*72);
            Plate(Teal,q*v(.196f,0,0),v(.366f,.135f,.044f),.066f,q*Q.Euler(30,0,14));
        }
        Plate(Cold,V.zero,v(.149f,.149f,.081f),.074f);
        fans.Add((Bake("排风叶",fan+v(-.103f*s,0,0),side),s*135));
    }

    void Instrument(int s,int id,float z)
    {
        bool bedside=ch==8 && id==3;
        V p=bedside?v(-5.78f,0,z+.56f):v(s*5.09f,0,z);
        Q q=Y(bedside?97:s*87f);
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
        int c=Mint;
        Label(bedside?"0712":id.ToString("000")+" 床",A(-.129f,1.507f,-.234f),q,.517f,DeviceSize);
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
        Label("干预系统",A(0,.712f,-.359f),q,.635f,DeviceSize,Print);
        for(int k=-1;k<=1;k++){
            V pos=A(.254f*k,.963f,-.302f);
            Flat(Lead,pos,v(.198f,.041f,.122f),.042f,q);
            if(bedside&&k==0)continue;
            Flat(k==1&&!bedside?Amber:k>=0?Cold:Teal,pos+Up*.022f,v(.146f,.044f,.103f),.022f,q);
        }
        Anchor("chair"+id,A(0,1.276f,-.294f));
        Bake("治疗机");
        Box(Soft,V.zero,v(.012f,.264f,.008f));
        var cursor=Bake("扫描",A(0,1.309f,-.247f),q);
        sweeps.Add((cursor,cursor.localPosition));
        if(bedside){
            Flat(Amber,V.zero,v(.146f,.044f,.103f),.022f);
            anchors.Add("treatmentKey",Bake("启动键",A(0,.985f,-.302f),q));
            Plate(Amber,V.zero,v(.346f,.032f,.014f),.013f);
            anchors.Add("treatmentLamp",Bake("治疗指示灯",A(0,1.064f,-.246f),q));
            Item("treatmentLamp").gameObject.SetActive(false);
        }
        Pool(A(-.23f,1.523f,-.504f),0x7ADFFF,1.232f,.226f);
    }


    void WardEquipment()
    {
        // The return bin and call button share the wall between the two bays.
        for(int i=0;i<2;i++){
            Q q=Y(-90);
            V at=v(-2.111f,i==0?.686f:1.331f,Offset(0)+(i==0?-.032f:1.045f));
            V F(float x,float y,float f)=>at+q*v(x,y,f);
            if(i==0){
                Anchor("locker",F(0,.372f,-.39f));
                Solid(at,v(.861f,1.292f,.613f),q);
                Flat(Lead,at,v(.861f,1.293f,.652f),.178f,q);
                Flat(Ivory,F(0,.443f,0),v(.913f,.467f,.699f),.179f,q);
                Plate(Rust,F(0,.364f,-.347f),v(.769f,.182f,.046f),.076f,q);
                Plate(Coal,F(0,.364f,-.372f),v(.703f,.116f,.027f),.041f,q);
                Label("物品回收",F(0,.568f,-.37f),q,.686f,DeviceSize,Print);
                Box(Amber,F(0,.175f,-.329f),v(.556f,.018f,.021f),q);
                Cross(Steel,F(0,-.185f,-.329f),.239f,q);
                Shade(F(0,-.685f,0),1.25f,1.82f);
            }else{
                Plate(Ivory,at,v(.412f,.647f,.184f),.126f,q);
                Plate(Coal,F(0,-.076f,-.099f),v(.287f,.287f,.037f),.143f,q);
                Plate(Rust,F(0,-.076f,-.136f),v(.193f,.193f,.093f),.096f,q);
                Label("呼叫",F(0,.179f,-.11f),q,.341f,DeviceSize,Print);
                if(ch==6)alarms.Add((Pool(F(0,-.089f,-.278f),0xFF311F,1.67f,0),.62f));
            }
        }
        Bake("应急设备");

        // The old recorder can be hidden independently after it is collected.
        V table=v(-3.14f,0,WindowZ(0));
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

        V cabinet=v(-8.46f,0,Offset(0)+2.523f);
        var face=Y(-90);
        V Shelf(float x,float y,float z)=>cabinet+face*v(x,y,z);
        Solid(cabinet+Up*.965f,v(.844f,1.927f,2.918f));
        Plate(Teal,cabinet+Up*.978f,v(2.919f,1.95f,.819f),.176f,face);
        Label("住院病案柜",Shelf(0,1.794f,-.425f),face,2.687f,PanelSize);
        for(int i=0;i<5;i++)for(int j=-2;j<=2;j++){
            bool selected=i==3&&j==0;
            var p=Shelf(j*.539f,.239f+.309f*i,selected?-.566f:-.409f);
            Plate(selected?Copper:Base,p,v(.499f,.269f,selected?.387f:.066f),.047f,face);
            float d=selected?-.217f:-.053f;
            Box(selected?Amber:Steel,p+face*v(0,.046f,d),v(.244f,.049f,.052f),face);
            Box(Ivory,p+face*v(0,-.052f,d),v(.154f,.036f,.014f),face);
            if(selected)Anchor("sealedDrawer",p+face*v(0,.017f,d-.038f));
        }
        Pool(Shelf(0,2.18f,-1.15f),0x88D8FF,2.771f,1.423f);
        Bake("病案柜");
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
                if(!LockedDown)continue;
                l.color=new Color(1,.055f,.02f);l.intensity=p*(.75f+pulse);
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
        cameraBelow.nearClipPlane=.048f;cameraBelow.farClipPlane=EndZ+65;
        var source=eye.transform;
        cameraBelow.transform.SetPositionAndRotation(V.Reflect(source.position,Up)+Up*2*h,
            Q.LookRotation(V.Reflect(source.forward,Up),-V.Reflect(source.up,Up)));
        var view=cameraBelow.worldToCameraMatrix;
        V top=view.MultiplyPoint(Up*(h+.025f)),normal=view.MultiplyVector(Up).normalized;
        cameraBelow.ResetProjectionMatrix();
        cameraBelow.projectionMatrix=cameraBelow.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-V.Dot(normal,top)));
        mirror.SetMatrix("_MirrorVP",cameraBelow.projectionMatrix*view);
        mirror.SetVector("_WardFinish",LockedDown?new Vector4(.245f,.084f,.064f,1):
            Day?new Vector4(.33f,.325f,.257f,1):new Vector4(.188f,.228f,.216f,1));
        mirror.SetFloat("_RainClock",t*.24f);
    }
}


