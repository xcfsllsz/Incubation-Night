using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

public sealed partial class Ward {
    // Both the observation optics and the physical partition use this plane.
    public const float PaneX=2.35f;
    // One pair per structural bay, in walking order from the nurses' station.
    // 0 is the old ward. The glass stretches occupy the same frontage as a room.
    const int Vista=-1;
    const float BayLength=7.1f, FirstBay=.6f;
    static readonly int[] left={1,2,3,0,4,5,6,7,8};
    static readonly int[] right={Vista,Vista,9,Vista,Vista,Vista,Vista,16,17};
    public static float EndZ=>FirstBay+left.Length*BayLength;
    public static int Side(int id)=>System.Array.IndexOf(left,id)>=0?-1:1;
    public static float Offset(int id){
        int index=System.Array.IndexOf(Side(id)<0?left:right,id);
        if(index<0||id==Vista)throw new System.ArgumentOutOfRangeException(nameof(id));
        return index*BayLength;
    }
    public static float WindowZ(int id)=>Offset(id)+5.55f;
    static bool Staffed(int id)=>id is 3 or 9 or 17;
    readonly Dictionary<int,BoxCollider> shells=new();
    readonly Dictionary<int,Transform> online=new();
    Texture2D frost;

    public void Patch(int id){
        foreach(var entry in online)entry.Value.gameObject.SetActive(entry.Key==id);
    }

    // Check actual colliders all along each bay, including both edges, the
    // former doorway and the observation pane at crouching and eye heights.
    public int RoomCount=>shells.Count;
    public bool Sealed(){
        foreach(int s in new[]{-1,1})for(int bay=0;bay<left.Length;bay++){
            int id=(s<0?left:right)[bay];
            float a=FirstBay+bay*BayLength;
            if(id!=Vista&&(!shells.TryGetValue(id,out var wall)||!wall.enabled))return false;
            for(int i=0;i<=30;i++)foreach(float y in new[]{.31f,.89f,1.61f,2.22f}){
                var ray=new Ray(v(0,y,a+BayLength*i/30f),s*V.right);
                if(id==Vista){
                    if(!Physics.Raycast(ray,PaneX+.03f))return false;
                }else if(!shells[id].Raycast(ray,out _,PaneX+.03f))return false;
            }
        }
        // The first obstacle must be the lift door. Its face projects 41 cm
        // into the hall, and the swept capsule contacts it one radius earlier.
        return Physics.CapsuleCast(v(0,.36f,0),v(0,1.42f,0),.31f,V.forward,out var hit,EndZ)
            &&hit.point.z>=EndZ-.45f&&hit.point.z<=EndZ;
    }
    public Transform EvidenceDrawing(Texture2D paper){
        // The picture faces the patient. The doctor sees the reversed lines
        // through a thin sheet, against the clean side of the pane.
        var q=Y(90);
        var pos=v(PaneX-.047f,1.297f,WindowZ(17))+q*v(.419f,0,0);
        var sheet=Sign(transform,pos,q*Q.Euler(0,0,-4),.504f,.336f);
        var child=new GameObject("蜡笔画",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
        var rt=child.GetComponent<RectTransform>();rt.SetParent(sheet.transform,false);
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var image=child.GetComponent<RawImage>();image.texture=paper;image.raycastTarget=false;
        image.uvRect=new Rect(1,0,-1,1);image.color=new Color(.86f,.87f,.8f,1f);
        return sheet.transform;
    }

    void SealBay(int s,int id,float hatch,float front,float stop,float gapR){
        var shell=MakeNode("连续隔离墙 "+id,v(s*PaneX,1.81f,(front+stop)*.5f)).gameObject.AddComponent<BoxCollider>();
        shell.size=v(.21f,3.62f,stop-front+.07f);shells.Add(id,shell);
        Q q=Y(s*90);
        V D(float a,float y,float k=0)=>v(s*PaneX,0,hatch)+q*v(a,y,k);
        // Sealed hospital doors with privacy glass, impact rails and a
        // single lock indicator. Retain the continuous isolation collider.
        Box(Rail,D(0,1.23f),v(2.42f,2.49f,.16f),q);
        foreach(int d in new[]{-1,1}){
            Box(Door,D(d*.59f,1.21f,-.093f),v(1.16f,2.38f,.106f),q);
            Box(Steel,D(d*.59f,.19f,-.153f),v(1.15f,.304f,.026f),q);
            Box(Trim,D(d*.59f,.90f,-.174f),v(1.15f,.132f,.062f),q);
            Box(Cold,D(d*.59f,.93f,-.208f),v(1.14f,.012f,.008f),q);
            Plate(Cold,D(d*.315f,1.68f,-.164f),v(.319f,.838f,.054f),.088f,q);
            Plate(Lead,D(d*.315f,1.68f,-.196f),v(.274f,.795f,.023f),.071f,q);
            Plate(0x659294,D(d*.315f,1.68f,-.214f),v(.242f,.76f,.017f),.065f,q);
            for(int k=0;k<3;k++)
                Box(Cold,D(d*.315f,1.61f+k*.048f,-.225f),v(.24f,.016f,.007f),q);
        }
        Box(Lead,D(0,1.21f,-.137f),v(.016f,2.38f,.027f),q);
        Plate(SignWhite,D(0,1.124f,-.196f),v(.803f,.178f,.067f),.02f,q);
        Box(Rust,D(-.368f,1.124f,-.235f),v(.056f,.17f,.013f),q);
        Label("隔离门常闭",D(.023f,1.124f,-.241f),q,.671f,PanelSize,0x834325);
        Plate(Lead,D(0,2.24f,-.18f),v(.272f,.076f,.052f),.019f,q);
        Box(Red,D(0,2.24f,-.211f),v(.173f,.019f,.013f),q);
        Solid(D(0,1.29f,-.21f),v(2.21f,2.47f,.162f),q);
        Bake("闭锁隔离门");

        float z=WindowZ(id);
        V A(float a,float y,float k=0)=>v(s*PaneX,0,z)+q*v(a,y,k);
        foreach(int d in new[]{-1,1}){
            float wall=d<0?gapR:stop,border=z+d*.87f;
            Box(Wall,v(s*PaneX,1.655f,(border+wall)*.5f),v(.168f,1.74f,Abs(border-wall)));
            Box(Steel,A(d*.96f,1.65f,-.105f),v(.062f,1.73f,.082f),q);
        }
        Box(Wall,A(0,2.337f),v(1.83f,.477f,.169f),q);
        Box(Dado,A(0,.903f),v(1.83f,.203f,.172f),q);
        Plate(Base,A(0,1.56f),v(1.92f,1.385f,.31f),.185f,q,.123f);
        Plate(Steel,A(0,1.56f,-.043f),v(1.787f,1.266f,.246f),.127f,q,.063f);
        Plate(Coal,A(0,1.56f,-.038f),v(1.691f,1.173f,.192f),.09f,q,.042f);
        Glazing(A(0,1.56f,-.009f),q);
        string code=id==0?"旧区":id.ToString("000");
        Plate(SignGreen,A(0,2.359f,-.136f),v(1.08f,.184f,.022f),.015f,q);
        Label(id==0?"旧住院部":code+" 观察窗",A(0,2.359f,-.155f),q,.98f,PanelSize);
        // Ceramic sill, intercom grille and talk lamp on the clean face.
        Flat(Cold,A(0,.931f,-.18f),v(2.17f,.082f,.39f),.079f,q);
        Solid(A(0,.965f,-.22f),v(2.14f,1.93f,.274f),q);
        if(!Staffed(id)){
            Plate(SignWhite,A(0,.625f,-.135f),v(.55f,.163f,.043f),.018f,q);
            Label(id==0?"已封存":"备用病室",A(0,.625f,-.165f),q,.48f,DeviceSize,Print);
            Bake("备用观察窗 "+code);
            return;
        }
        Plate(Base,A(-.816f,1.337f,-.189f),v(.294f,.672f,.115f),.078f,q);
        Plate(Cold,A(-.816f,1.337f,-.259f),v(.254f,.613f,.05f),.063f,q);
        Plate(Coal,A(-.816f,1.456f,-.292f),v(.208f,.284f,.017f),.048f,q);
        for(int k=-4;k<=4;k++)
            Box(Lead,A(-.816f,1.453f+k*.023f,-.308f),v(.167f,.011f,.012f),q);
        Plate(Rail,A(-.816f,1.159f,-.287f),v(.162f,.16f,.061f),.077f,q);
        Plate(Amber,A(-.816f,1.159f,-.323f),v(.127f,.126f,.031f),.062f,q);
        Box(Coal,A(-.816f,1.271f,-.294f),v(.176f,.044f,.021f),q);
        // Keep the glass clear during the close-up. Identification belongs on the frame.
        for(int k=0;k<7;k++)Box(Cold,A(.721f,1.785f-k*.037f,-.021f),v(k%3==0?.073f:.035f,.004f,.005f),q);
        Bake("观察窗 "+code);
        Box(Mint,A(-.816f,1.271f,-.313f),v(.142f,.022f,.014f),q);
        online.Add(id,Bake("对讲接通 "+code));online[id].gameObject.SetActive(false);
        // Recessed treatment controls. Only the external slave can be operated.
        var press=A(-.816f,1.237f,-.36f);
        Anchor("p"+id,press);if(id==17)Anchor("glass",press);
        Anchor("unit"+id,A(.473f,.763f,-.417f));
        Plate(Lead,A(.47f,.687f,-.238f),v(.998f,.519f,.261f),.082f,q);
        Plate(Coal,A(.47f,.693f,-.375f),v(.884f,.416f,.022f),.052f,q);
        Label("远程干预",A(.469f,.794f,-.401f),q,.805f,DeviceSize);
        for(int j=-2;j<=2;j++)Box(j==2?Amber:Soft,A(.473f+j*.146f,.584f,-.403f),v(.107f,.051f,.026f),q);
        if(id==9){
            Plate(Midnight,A(-.515f,.708f,-.234f),v(.81f,.39f,.261f),.049f,q);
            Plate(Copper,A(-.515f,.708f,-.375f),v(.748f,.32f,.052f),.033f,q);
            Label("旧区档案副本",A(-.515f,.763f,-.414f),q,.727f,DeviceSize);
            Box(Steel,A(-.515f,.626f,-.415f),v(.371f,.034f,.076f),q);
            Anchor("drawer",A(-.515f,.66f,-.46f));
        }
        Pool(A(.25f,2.24f,.24f),0xC8E6F5,2.21f,.66f);
        Bake("清洁侧分机");
    }

    // A translucent surface in world space. The reflections stay on the pane
    // as the player's view changes, including when looking out from the chair.
    void Glazing(V p,Q q){
        if(!frost){
            const int w=640,h=416;
            frost=new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,name="双层观察窗"};
            var pix=new Color32[w*h];var rng=new System.Random(712);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float u=x/(float)w,vv=y/(float)h,edge=Min(Min(u,1-u),Min(vv,1-vv)*.67f);
                float band=u-vv*.265f;
                float a=.052f+.25f*Exp(-edge*26f);
                float g=Abs(band-.614f),b=Abs(band-.105f);
                a+=(g<.041f?.098f:g<.067f&&g>.059f?.126f:0)+(b<.019f?.057f:0);
                a+=Max(0,1f-edge*9f)*((float)rng.NextDouble()*.095f+.055f*Sin(x*1.91f));
                pix[y*w+x]=new Color(.63f,.87f,.96f,a);
            }
            frost.SetPixels32(pix);frost.Apply(true,true);owned.Add(frost);
        }
        var canvas=Sign(transform,p,q,1.692f,1.171f);
        var item=new GameObject("密封玻璃",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
        var rt=item.GetComponent<RectTransform>();rt.SetParent(canvas.transform,false);
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var raw=item.GetComponent<RawImage>();raw.texture=frost;raw.raycastTarget=false;
    }
}
