using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

/// <summary>A flooded municipal reading room. The carousel turns above the
/// player. All collision lives on the static shell and furniture.</summary>
[DefaultExecutionOrder(705)]
public sealed class Vault : MonoBehaviour
{
    const int Shell = 0x173242, Metal = 0x436073, Ink = 0x0B1C2B,
        Ceramic = 0xD4D8CA, Brass = 0xD47C37, Rail = 0x73919D,
        Copper = 0xB45B34, Glass=0x092127, Slate=0x254252,
        White = 0xFFE8C1, Blue = 0x87D8F1, Amber = 0xFFAD44;

    static readonly V C = new V(0,0,6.25f), Y=V.up;
    static Q Yaw(float y)=>Q.Euler(0,y,0);
    static V Radial(float y)=>Yaw(y)*V.forward;
    static V Point(float x,float y,float z)=>new V(x,y,z);

    public static Vault Make(Transform parent)
    {
        var room = new GameObject("流行病学 · 第六检索厅").AddComponent<Vault>();
        room.transform.SetParent(parent,false);
        room.Build();
        return room;
    }
    public V P(string id)
    {
        switch (id)
        {
            case "history": return transform.TransformPoint(new V(0,1.1f,5.4f));
            case "caseA": return transform.TransformPoint(new V(-4.4f,1.06f,8.3f));
            case "caseB": return transform.TransformPoint(new V(4.4f,1.06f,8.3f));
            case "verify": return transform.TransformPoint(new V(0,1.12f,11.25f));
            default: throw new System.ArgumentException("Unknown archive unit: "+id);
        }
    }
    readonly List<Object> owned=new List<Object>();
    readonly Dictionary<int,Material> materials=new Dictionary<int,Material>();
    readonly Dictionary<int,Surface> batch=new Dictionary<int,Surface>();
    readonly List<Transform> cursors=new List<Transform>();
    readonly System.Random rand=new System.Random(6107);
    Transform rotor, gimbal, platen;
    public V ReportCenter=>P("history")+transform.TransformVector(Point(.78f,.18f,-.05f));
    Camera reflected;
    RenderTexture buffer;
    Material deck;

    void OnDestroy()
    {
        if(reflected) reflected.targetTexture=null;
        if(buffer) buffer.Release();
        foreach(var item in owned) if(item) Destroy(item);
    }

    Transform Node(string title,V p,Transform parent=null)
    {
        Transform t=new GameObject(title).transform;
        t.SetParent(parent?parent:transform,false);
        t.localPosition=p;
        return t;
    }

    // One mesh per surface finish, not per drawer.
    sealed class Surface
    {
        public readonly List<V> position=new List<V>();
        public readonly List<int> triangles=new List<int>();
        public void Quad(V a,V b,V c,V d)
        {
            int i=position.Count;
            position.Add(a);position.Add(b);position.Add(c);position.Add(d);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            triangles.Add(i+2);triangles.Add(i+3);triangles.Add(i);
        }
        public Mesh Bake(string name)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(position);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }

    static Color Tint(int num)=>new Color(((num>>16)&255)/255f,((num>>8)&255)/255f,(num&255)/255f);
    const int Beam=0x1000000;
    Material Paint(int number)
    {
        if(materials.TryGetValue(number,out var previous)) return previous;
        bool lit=(number & Beam)==0;
        Material template=Resources.Load<Material>(lit?"Lit":"Glow");
        var mat=template? new Material(template):new Material(Shader.Find("Universal Render Pipeline/"+(lit?"Lit":"Unlit")));
        mat.name="封存 / "+number.ToString("X");
        mat.SetColor("_BaseColor",Tint(number)*(lit?1:1.69f));
        if(lit) {
            mat.SetFloat("_Smoothness",number==Glass?.95f:number==Ceramic?.44f:.54f);
            mat.SetFloat("_Metallic",number==Metal||number==Rail?.45f:.06f);
        }
        materials.Add(number,mat);owned.Add(mat);
        return mat;
    }
    Surface Get(int color)
    {
        if(!batch.TryGetValue(color,out var s)) batch.Add(color,s=new Surface());
        return s;
    }
    Transform End(string title,V pivot)
    {
        var group=Node(title,pivot);
        foreach(var pair in batch) {
            var mesh=pair.Value.Bake(title);
            owned.Add(mesh);
            var t=Node(title,V.zero,group);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Paint(pair.Key);
            if((pair.Key&Beam)!=0) renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        batch.Clear();
        return group;
    }

    void Box(int color,V pos,V size,Q q=default)
    {
        if(q.Equals(default(Q))) q=Q.identity;
        V x=q*V.right*size.x*.5f,y=q*Y*size.y*.5f,z=q*V.forward*size.z*.5f;
        var m=Get(color);
        m.Quad(pos-x-y-z,pos-x+y-z,pos+x+y-z,pos+x-y-z);
        m.Quad(pos-x-y+z,pos+x-y+z,pos+x+y+z,pos-x+y+z);
        m.Quad(pos+x-y-z,pos+x+y-z,pos+x+y+z,pos+x-y+z);
        m.Quad(pos-x-y-z,pos-x-y+z,pos-x+y+z,pos-x+y-z);
        m.Quad(pos-x+y-z,pos-x+y+z,pos+x+y+z,pos+x+y-z);
        m.Quad(pos-x-y-z,pos+x-y-z,pos+x-y+z,pos-x-y+z);
    }
    void Solid(V at,V size,Q q=default)
    {
        var t=Node("结构",at);
        if(!q.Equals(default(Q))) t.localRotation=q;
        t.gameObject.AddComponent<BoxCollider>().size=size;
    }
    // Rounded appliance with a recessed front, facing local -Z.
    void ShellBox(int color,V pos,V size,Q q,float bevel)
    {
        var m=Get(color);
        var axis=q*V.forward*size.z*.5f;
        V prev=default;
        for(int i=0;i<=20;i++) {
            int corner=i/5%4;
            var angle=(90*corner+i%5*22.5f)*M.Deg2Rad;
            V rim=pos+q*Point((corner==0||corner==3?1:-1)*(size.x*.5f-bevel)+bevel*M.Cos(angle),
                (corner<2?1:-1)*(size.y*.5f-bevel)+bevel*M.Sin(angle),0);
            if(i!=0) {
                m.Quad(prev-axis,rim-axis,rim+axis,prev+axis);
                m.Quad(pos-axis,rim-axis,prev-axis,pos-axis);
                m.Quad(pos+axis,prev+axis,rim+axis,pos+axis);
            }
            prev=rim;
        }
    }

    void Arc(int color,V center,float radius,float width,float height,int count=64,float start=0,float degrees=360)
    {
        var m=Get(color);
        V y=Y*height*.5f;
        float iRad=radius-width*.5f,oRad=radius+width*.5f;
        for(int i=0;i<count;i++) {
            var f=Radial(start+degrees*i/count);
            var g=Radial(start+degrees*(i+1)/count);
            V a=center+f*iRad,b=center+f*oRad,c=center+g*oRad,d=center+g*iRad;
            m.Quad(b-y,c-y,c+y,b+y);
            m.Quad(a+y,d+y,d-y,a-y);
            m.Quad(a+y,b+y,c+y,d+y);
            m.Quad(a-y,d-y,c-y,b-y);
            if(i==0 && degrees<360)m.Quad(a-y,b-y,b+y,a+y);
            if(i==count-1 && degrees<360)m.Quad(c-y,d-y,d+y,c+y);
        }
    }
    void Disc(int color,V center,float radius,float height,int n=32)=>Arc(color,center,radius*.5f,radius,height,n);
    void Pipe(int color,V a,V b,float w)
    {
        if((b-a).sqrMagnitude<1e-6f) return;
        Box(color,(a+b)*.5f,new V(w,w,(b-a).magnitude),Q.LookRotation(b-a,M.Abs((b-a).normalized.y)>.99f?V.right:Y));
    }
    void Pool(V point,int color,float range,float power)
    {
        var light=Node("检索照明",point).gameObject.AddComponent<Light>();
        light.type=LightType.Point;light.range=range;
        light.color=Tint(color);light.intensity=power;
        light.shadows=LightShadows.None;
    }

    void Build()
    {
        Floor();
        Perimeter();
        Console("history",0,0);
        Console("caseA",-41,1);
        Console("caseB",41,2);
        Console("verify",0,3);
        Chassis();
        V tray=transform.InverseTransformPoint(ReportCenter);
        Q tilt=Yaw(16)*Q.Euler(29,0,0);
        OutputTray(tray,tilt);
        End("档案厅",V.zero);
        PatientReport(tray,tilt);
        Carousel();
        Pool(C+Point(0,2.6f,-1.45f),0x91DCFF,6,4.2f);
        Pool(C+Point(0,3.2f,3.2f),0x87C6E8,6,3.8f);
        for(int j=-1;j<=1;j+=2) Pool(C+Point(5.9f*j,3,-2.6f),0x8CCEE7,7,5);
    }

    void Floor()
    {
        Solid(C-.1f*Y,new V(19,.2f,19));
        Disc(Slate,C,9.28f,.012f,64);
        var floor=End("积水石板",Y*-.006f);
        floor.GetChild(0).gameObject.layer=29;
        var shader=Resources.Load<Shader>("RingDeck");
        if(shader && shader.isSupported) {
            deck=new Material(shader){name="水洗地坪"};
            deck.SetFloat("_Indoors",1);
            owned.Add(deck);
            floor.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial=deck;
            buffer=new RenderTexture(560,315,16,RenderTextureFormat.DefaultHDR){name="档案厅倒影",wrapMode=TextureWrapMode.Clamp};
            buffer.Create();owned.Add(buffer);
            reflected=Node("地面镜像",V.zero).gameObject.AddComponent<Camera>();
            reflected.enabled=false;reflected.allowMSAA=false;reflected.allowHDR=true;
            reflected.targetTexture=buffer;
            reflected.clearFlags=CameraClearFlags.SolidColor;
            deck.SetTexture("_View",buffer);
        }
        Arc(Brass,C+.005f*Y,2.2f,.075f,.006f,96);
        Arc(Rail,C+.005f*Y,2.09f,.018f,.006f,96);
        Arc(Metal,C+.003f*Y,6.72f,.162f,.005f,128);
        Arc(Ink,C+.008f*Y,6.72f,.087f,.006f,128);
        for(int i=0;i<80;i++) {
            V radial=Radial(i*4.5f);
            Box(i%5==0?Brass:Metal,C+radial*2.34f+.006f*Y,new V(.028f,.008f,i%5==0?.18f:.094f),Yaw(i*4.5f));
            if(i%5<2) Arc(Amber|Beam,C+.013f*Y,6.72f,.025f,.008f,2,4.5f*i,4);
        }
        for(int s=-1;s<=1;s+=2) {
            Box(Brass,new V(s*.69f,.004f,.93f),new V(.062f,.006f,4.85f));
            Arc(Brass,C+.004f*Y,3.37f,.062f,.006f,42,s<0?252:90,18);
            V next=C+Radial(65*s)*3.14f;
            Pipe(Brass,next+.009f*Y,C+Radial(65*s)*2.2f+.009f*Y,.016f);
            for(int i=0;i<3;i++) {
                V p=C+Radial(65*s)*(3.1f+i*.32f)+Y*.01f;
                Box(i==2?Brass:Ceramic,p,new V(.36f,.008f,.077f),Yaw(s*65));
            }
        }
        for(int i=0;i<4;i++) {
            var p=new V(0,.011f,.36f+i*.77f);
            Pipe(Brass,p+Point(-.19f,0,-.14f),p,.016f);
            Pipe(Brass,p+Point(.19f,0,-.14f),p,.016f);
        }
    }

    void Perimeter()
    {
        Arc(Ink,C+Y*8.6f,8.94f,.3f,17.5f,56);
        Disc(Ink,C+Y*17.27f,8.9f,.25f,56);
        for(int j=0;j<4;j++) {
            float h=.19f+4.1f*j;
            Arc(Shell,C+Y*h,8.32f,1.06f,.35f,56);
            Arc(Rail,C+Y*(h+.17f),8.25f,.96f,.07f,56);
            Arc(Blue|Beam,C+Y*(h-.098f),7.775f,.032f,.032f,56);
            if(j>0) {
                Arc(Ink,C+Y*(h-.34f),7.98f,.7f,.32f,56);
                Arc(Metal,C+Y*(h-.51f),7.87f,.52f,.06f,56);
            }
        }
        for(int i=0;i<28;i++) {
            float angle=i*360f/28;
            var q=Yaw(angle);
            var outWall=C+Radial(angle)*8.34f;
            V Wall(float x,float y,float z)=>outWall+q*Point(x,y,z);
            Solid(Wall(0,2,-.24f),new V(2,4,.77f),q);
            if(i==14 || i==0) Gate(outWall,q,i==14);
            for(int tier=0;tier<4;tier++) {
                if((i==14 || i==0) && tier==0) continue;
                float floor=tier*4.1f+.39f;
                Box(Shell,Wall(0,floor+1.60f,.13f),new V(1.8f,3.38f,.66f),q);
                Box(Ink,Wall(.02f,floor+1.59f,-.21f),new V(1.51f,3.23f,.14f),q);
                for(int row=0;row<6;row++) {
                    float ht=floor+.29f+row*.514f;
                    bool old=(i*17+tier*3+row)%23==0;
                    float z=-.30f-.025f*(float)rand.NextDouble();
                    Box(old?Copper:(row+i)%3==0?Shell:Slate,Wall(0,ht,z),new V(1.45f,.47f,.095f),q);
                    Box(Metal,Wall(.08f,ht-.11f,z-.066f),new V(.54f,.05f,.055f),q);
                    Box(Ink,Wall(-.433f,ht+.025f,z-.057f),new V(.34f,.194f,.044f),q);
                    int light=old?Amber:Blue;
                    for(int l=0;l<3;l++) {
                        float w=l==0?.19f:l==1?.127f:.23f;
                        Box(l==0 && rand.NextDouble()<.19?light|Beam:Rail,
                            Wall(-.55f+w*.5f,ht+.067f-l*.041f,z-.082f),new V(w,.019f,.014f),q);
                    }
                    Box(old||rand.Next(5)==0?Beam|light:Rail,Wall(.57f,ht+.043f,z-.055f),new V(.075f,.075f,.023f),q);
                }
                Box(Metal,Wall(.82f,floor+1.62f,-.39f),new V(.09f,3.34f,.146f),q);
                if(i%4==1) {
                    Box(Ink,Wall(.82f,floor+1.62f,-.46f),new V(.20f,3.34f,.26f),q);
                    Box(Beam|White,Wall(.82f,floor+1.65f,-.603f),new V(.068f,2.48f,.035f),q);
                    for(int k=0;k<3;k++) Box(Beam|Amber,Wall(.82f,floor+.255f-k*.064f,-.60f),new V(.068f,.03f,.024f),q);
                }
            }
            if(i%2==1) {
                Box(Shell,Wall(-.9f,8.4f,-.41f),new V(.26f,16.8f,.4f),q);
                Box(Metal,Wall(-.94f,8.4f,-.65f),new V(.108f,16.8f,.09f),q);
            }
        }
    }

    void Gate(V pivot,Q q,bool closed)
    {
        V At(float x,float y,float z)=>pivot+q*Point(x,y,z);
        ShellBox(Metal,At(0,1.89f,-.31f),new V(1.92f,3.55f,.53f),q,.32f);
        ShellBox(Ink,At(0,1.59f,-.6f),new V(1.66f,3.15f,.17f),q,.29f);
        for(int j=-1;j<=1;j+=2) {
            Box(Slate,At(j*.368f,1.48f,-.694f),new V(.711f,2.86f,.105f),q);
            Box(Rail,At(j*.07f,1.47f,-.752f),new V(.055f,2.85f,.04f),q);
            Box((closed?Amber:Blue)|Beam,At(j*.43f,2.34f,-.779f),new V(.29f,.033f,.02f),q);
        }
        Stripe(At(0,3.31f,-.606f),q,closed?"01":"04",.031f,closed?Amber:Blue);
    }

    // The same seven-segment enamel placards identify the two evidence bays.
    void Stripe(V p,Q q,string value,float w,int color)
    {
        int[] digits={63,6,91,79,102,109,125,7,127,111,119,124,57,94};
        for(int i=0;i<value.Length;i++) {
            char ch=value[i];
            int bits=digits[ch>='A'?10+ch-'A':ch-'0'];
            V pivot=p+q*V.right*((i-.5f*(value.Length-1))*6*w);
            for(int j=0;j<7;j++) {
                if((bits&(1<<j))==0) continue;
                bool horiz=j==0||j==3||j==6;
                float x=horiz?0:(j<=2?2:-2);
                float y=j==0?4:j==3?-4:j==6?0:j==1||j==5?2:-2;
                Box(color|Beam,pivot+q*Point(x*w,y*w,0),
                    new V(horiz?3.62f:.68f,horiz?.68f:3.58f,.42f)*w,q);
            }
        }
    }

    void Console(string id,float yaw,int index)
    {
        V p=transform.InverseTransformPoint(P(id));
        Q q=Yaw(yaw);
        V At(float x,float y,float z)=>p+q*Point(x,y,z);
        var floor=p-Y*p.y;
        int indicator=index==0||index==3?Blue:Amber;
        V basePt=floor+q*Point(0,0,.23f);
        Arc(Brass,basePt+Y*.007f,1.02f,.026f,.006f,44,105+yaw,150);
        Disc(Ink,basePt+Y*.057f,.69f,.102f,16);
        Disc(Metal,basePt+Y*.139f,.56f,.09f,16);
        Arc(indicator|Beam,basePt+Y*.147f,.56f,.016f,.02f,16);
        ShellBox(Slate,basePt+Y*.58f,new V(.89f,.9f,.58f),q,.11f);
        ShellBox(Shell,basePt+Y*.55f-q*V.forward*.29f,new V(.71f,.51f,.056f),q,.064f);
        Box(Rail,basePt+Y*.685f-q*V.forward*.32f,new V(.34f,.025f,.042f),q);
        for(int k=0;k<3;k++) Box(Metal,basePt+Y*(.36f+.046f*k)-q*V.forward*.32f,new V(.43f,.02f,.038f),q);
        Solid(floor+q*Point(0,.689f,.227f),new V(1.28f,1.38f,.727f),q);
        ShellBox(Ink,At(0,-.128f,.19f),new V(1.26f,.29f,.785f),q,.079f);
        ShellBox(Ceramic,At(0,-.081f,.19f),new V(1.30f,.24f,.79f),q,.069f);
        Box(Glass,At(0,-.091f,-.207f),new V(.82f,.037f,.011f),q);
        Box(Beam|indicator,At(.41f,-.091f,-.216f),new V(.057f,.015f,.012f),q);
        Box(Copper,At(-.459f,-.086f,-.217f),new V(.04f,.139f,.02f),q);
        // The tilted CRT and keys stay visually distinct from the player UI.
        Q tilt=q*Q.Euler(19,0,0);
        V screen=At(0,.224f,.212f);
        V Display(float x,float y,float z)=>screen+tilt*Point(x,y,z);
        ShellBox(Shell,Display(0,0,.119f),new V(1.135f,.591f,.344f),tilt,.105f);
        ShellBox(Rail,Display(0,0,-.046f),new V(1.104f,.553f,.073f),tilt,.09f);
        ShellBox(Ink,Display(0,0,-.077f),new V(1.042f,.487f,.044f),tilt,.079f);
        ShellBox(Glass,Display(-.068f,0,-.103f),new V(.85f,.417f,.024f),tilt,.048f);
        Stripe(Display(-.31f,.048f,-.123f),tilt,new[]{"00","A1","B2","04"}[index],.02f,indicator);
        Box(indicator|Beam,Display(-.30f,-.096f,-.122f),new V(.208f,.008f,.006f),tilt);
        for(int k=0;k<19;k++) {
            float h=rand.Next(1,6)*.018f;
            if(k==5||k==13) h=.23f;
            Box((k==5||k==13?indicator|Beam:Rail),Display(-.115f+.023f*k,.027f,-.121f),new V(.008f,h,.008f),tilt);
        }
        for(int k=0;k<5;k++) Box(k==0?indicator|Beam:Metal,Display(.432f,.109f-.055f*k,-.103f),new V(.049f,.032f,.019f),tilt);
        for(int k=0;k<13;k++) Box(k==12?Brass:Metal,At(-.416f+.069f*k,.044f,-.087f),new V(.061f,.038f,.092f),q);
        Pool(At(0,.71f,-.33f),indicator,2.71f,1.37f);

        if(index==1||index==2) {
            // Archive envelopes waiting beside the two human case files.
            V trays=basePt+q*Point(index==1?-.87f:.87f,.8f,.02f);
            ShellBox(Shell,trays,new V(.56f,.12f,.62f),q,.033f);
            Solid(trays,new V(.55f,.14f,.63f),q);
            for(int k=0;k<4;k++) {
                Q folder=q*Yaw(-8+rand.Next(15));
                var pos=trays+Y*(.072f+k*.015f);
                Box(k==2?Copper:Ceramic,pos,new V(.35f,.014f,.46f),folder);
                Box(Metal,pos+folder*Point(-.11f,.009f,0),new V(.045f,.004f,.426f),folder);
                Box(Brass,pos+folder*Point(.029f,.009f,.126f),new V(.16f,.005f,.043f),folder);
            }
            V sign=At(0,1.02f,.65f);
            Box(Metal,At(0,.684f,.67f),new V(.094f,.86f,.063f),q);
            ShellBox(Ink,sign,new V(.636f,.638f,.12f),q,.118f);
            Stripe(sign-q*V.forward*.07f,q,index==1?"A":"B",.042f,Amber);
        }
        if(index==3) {
            Box(Slate,At(0,.63f,.97f),new V(1.46f,3.5f,.42f),q);
            ShellBox(Ink,At(0,1.31f,.741f),new V(1.22f,1.81f,.127f),q,.18f);
            for(int k=0;k<6;k++) Box((k==2?White|Beam:Rail),At(0,.893f+.192f*k,.66f),new V(.59f-.052f*M.Abs(k-3),.045f,.046f),q);
            Solid(At(0,.63f,.97f),new V(1.46f,3.5f,.42f),q);
        }
    }
    void OutputTray(V center,Q tilt)
    {
        V At(float x,float y,float z)=>center+tilt*Point(x,y,z);
        // The mounting arm runs under the right edge of the console.
        Box(Metal,center+Point(-.116f,-.21f,.175f),Point(.345f,.088f,.178f));
        Box(Slate,center+Point(.03f,-.135f,.125f),Point(.156f,.175f,.181f));
        ShellBox(Shell,At(0,0,.034f),Point(.326f,.453f,.052f),tilt,.023f);
        ShellBox(Ink,At(0,0,.007f),Point(.302f,.422f,.006f),tilt,.012f);
        Box(Rail,At(0,-.205f,-.008f),Point(.31f,.018f,.041f),tilt);
        ShellBox(Metal,At(0,.207f,-.006f),Point(.321f,.043f,.048f),tilt,.011f);
        Box(Ink,At(0,.191f,-.031f),Point(.281f,.008f,.003f),tilt);
    }

    void PatientReport(V center,Q tilt)
    {
        // Build the paper in the plane of the tray, slightly askew.
        const int red=0xAF3020;
        Box(0xE7B469,V.zero,Point(.276f,.376f,.008f));
        Box(0xE7B469,Point(.138f,.097f,0),Point(.018f,.074f,.007f));
        Box(Ceramic,Point(-.003f,.002f,-.006f),Point(.253f,.356f,.004f));
        Box(White,Point(.002f,.005f,-.009f),Point(.248f,.354f,.002f));
        Box(red,Point(-.113f,.005f,-.011f),Point(.007f,.354f,.002f));
        void Rule(int color,float x,float y,float width,float height)=>
            Box(color,Point(x,y,-.011f),Point(width,height,.002f));
        Rule(red,.004f,.078f,.204f,.002f);
        for(int row=0;row<4;row++)Rule(Rail,.004f,.036f-.037f*row,.202f,.0008f);
        Box(red,Point(.062f,-.121f,-.012f),Point(.077f,.031f,.003f),Q.Euler(0,0,6));
        Transform paper=End("017 干预记录",center);
        paper.localRotation=tilt*Q.Euler(0,0,-2);
        var face=Resources.Load<Font>("Slate");
        void Print(string s,float x,float y,float width,float size,int color=Ink)=>
            Ward.PrintSign(paper,face,s,Point(x,y,-.014f),Q.identity,width,size,color);
        Print("017",-.049f,.126f,.112f,.051f,red);
        Print("隔离层",.062f,.141f,.084f,.014f);
        Print("复检单",.062f,.113f,.084f,.019f);
        string[] keys={"医师","记忆","复检","附页"};
        string[] values={"0712","完整","阴性","031 号初诊记录"};
        for(int i=0;i<keys.Length;i++){
            float y=.054f-i*.037f;
            Print(keys[i],-.067f,y,.05f,.014f,Slate);
            Print(values[i],.045f,y,.131f,.014f);
        }
        Print("病案室留存",-.051f,-.119f,.09f,.012f,Slate);
        Ward.PrintSign(paper,face,"已归档",Point(.062f,-.121f,-.015f),Q.Euler(0,0,6),.066f,.016f,White);
    }

    void Chassis()
    {
        Disc(Ink,C+Y*.108f,.723f,.208f);
        Disc(Slate,C+Y*.249f,.683f,.11f);
        Disc(Metal,C+Y*.886f,.457f,1.22f);
        Arc(Ceramic,C+Y*1.504f,.41f,.26f,.19f);
        Arc(Amber|Beam,C+Y*1.557f,.546f,.017f,.032f);
        Arc(Rail,C+Y*1.61f,.39f,.19f,.054f);
        Disc(Ink,C+Y*1.669f,.401f,.067f);
        Disc(Blue|Beam,C+Y*1.71f,.198f,.024f);
        Solid(C+Y*.9f,new V(1.13f,1.78f,1.13f));
        for(int i=0;i<8;i++) {
            V spoke=Radial(i*45);
            Box(Slate,C+spoke*.446f+Y*.902f,new V(.131f,1.22f,.118f),Yaw(i*45));
            Box(Rail,C+spoke*.486f+Y*.934f,new V(.029f,.742f,.074f),Yaw(i*45));
        }
        // Suspended spindle clears the camera on all reachable routes.
        Disc(Ink,C+Y*9.6f,.584f,12.75f);
        Disc(Shell,C+Y*3.232f,.721f,.179f);
        Disc(Blue|Beam,C+Y*3.132f,.238f,.044f);
        Arc(Ceramic,C+Y*3.241f,.681f,.149f,.122f);
        for(int j=0;j<3;j++) {
            float h=j*4.1f+5.7f;
            Arc(Metal,C+Y*h,5.98f,.322f,.342f,84);
            Arc(Blue|Beam,C+Y*(h-.184f),5.92f,.091f,.027f,84);
            Arc(Ink,C+Y*(h+.327f),5.82f,.22f,.45f,84);
            for(int i=0;i<12;i++) {
                Q q=Yaw(i*30);
                Box(Shell,C+Y*h+q*V.forward*6.94f,new V(.32f,.28f,2.07f),q);
                Box(j==0?White|Beam:Rail,C+Y*(h-.153f)+q*V.forward*7,new V(.09f,.033f,.95f),q);
                Box(Metal,C+Y*(h+1.75f)+q*V.forward*5.99f,new V(.075f,3.54f,.087f),q);
            }
        }
    }

    void Carousel()
    {
        // Narrow shutters, lamps and numbered ceramic cassette racks interlock.
        Arc(Shell,Y*3.785f,1.509f,1.063f,.347f);
        Arc(Ceramic,Y*3.591f,1.648f,.791f,.071f);
        Arc(Blue|Beam,Y*3.548f,1.92f,.098f,.036f);
        Arc(Rail,Y*3.951f,1.97f,.187f,.078f);
        Arc(Ink,Y*4.486f,1.687f,.624f,.885f);
        Arc(Shell,Y*5.044f,1.566f,.951f,.26f);
        Arc(Amber|Beam,Y*5.014f,2.056f,.071f,.025f);
        for(int i=0;i<24;i++) {
            var q=Yaw(i*15f);
            var p=q*V.forward*2.089f;
            Box(i%6==0?Brass:Slate,p+Y*4.459f,new V(.487f,.914f,.317f),q);
            Box(Ink,p+q*V.forward*.176f+Y*4.51f,new V(.382f,.684f,.066f),q);
            Box(i%6==0?Amber|Beam:Rail,p+q*V.forward*.22f+Y*4.31f,new V(.164f,.021f,.043f),q);
            Box(Blue|Beam,p+q*V.forward*.22f+Y*4.69f,new V(.06f,.21f,.025f),q);
            Box(Metal,q*V.forward*.915f+Y*3.82f,new V(.1f,.127f,.753f),q);
        }
        rotor=End("悬挂式编目器",C);

        Arc(Shell,Y*3.086f,2.482f,.182f,.088f,64,0,333);
        Arc(Blue|Beam,Y*3.023f,2.492f,.041f,.038f,64,0,333);
        Arc(Metal,Y*3.329f,2.651f,.21f,.17f,64,25,287);
        for(int j=0;j<8;j++) {
            Q q=Yaw(j*44+11);
            Box(Metal,q*V.forward*2.491f+Y*3.274f,new V(.179f,.449f,.277f),q);
            Box(j==4?Amber|Beam:Ceramic,q*V.forward*2.491f+Y*3.077f,new V(.19f,.085f,.302f),q);
        }
        gimbal=End("机械索引环",C);

        // A floating stack of microfilm slices sits between two projector lenses.
        Disc(Slate,V.zero,.259f,.574f,18);
        Arc(Beam|Amber,-Y*.254f,.288f,.069f,.039f,24);
        Arc(Beam|Amber,Y*.254f,.288f,.069f,.039f,24);
        for(int i=0;i<16;i++) {
            Q q=Yaw(i*22.5f);
            Box(i%4==0?Amber|Beam:Ceramic,q*V.forward*.263f,new V(.068f,.392f,.036f),q);
        }
        platen=End("母片",C+Y*2.4f);

        for(int n=0;n<2;n++) {
            int side=n==0?-1:1;
            Box(Amber|Beam,V.zero,new V(.041f,.054f,.65f));
            Box(Metal,Y*.086f,new V(.17f,.107f,.72f));
            cursors.Add(End("磁头",C+Point(7.29f*side,2,0)));
        }
    }

    void LateUpdate()
    {
        float t=Time.time;
        rotor.localRotation=Yaw(t*6.4f);
        gimbal.localRotation=Yaw(-t*11f);
        platen.localPosition=C+Y*(2.421f+.091f*M.Sin(t*1.06f));
        platen.localRotation=Yaw(28*t);
        for(int i=0;i<cursors.Count;i++)
            cursors[i].localPosition=C+Point(i==0?-7.29f:7.29f,3.5f+2.46f*M.Sin(t*.44f+2.58f*i),0);
        if(!reflected) return;
        Camera eye=Camera.main;
        float h=transform.position.y;
        if(!eye || eye.transform.position.y<h+.02f) {reflected.enabled=false;return;}
        reflected.enabled=true;
        reflected.cullingMask=eye.cullingMask&~(1<<29);
        reflected.depth=eye.depth-1;
        reflected.aspect=eye.aspect;
        reflected.fieldOfView=M.Min(122,eye.fieldOfView+5);
        reflected.backgroundColor=eye.backgroundColor;
        reflected.nearClipPlane=.048f;reflected.farClipPlane=45;
        var source=eye.transform;
        reflected.transform.SetPositionAndRotation(V.Reflect(source.position,Y)+Y*2*h,
            Q.LookRotation(V.Reflect(source.forward,Y),-V.Reflect(source.up,Y)));
        var view=reflected.worldToCameraMatrix;
        V top=view.MultiplyPoint(Y*(h+.019f)),n=view.MultiplyVector(Y).normalized;
        reflected.ResetProjectionMatrix();
        reflected.projectionMatrix=reflected.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-V.Dot(n,top)));
        deck.SetMatrix("_MirrorVP",reflected.projectionMatrix*view);
        deck.SetFloat("_RainClock",t*.22f);
    }
}

