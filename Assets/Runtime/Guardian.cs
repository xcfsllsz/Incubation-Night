using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;

/// <summary>
/// The guardian is a small articulated sculpture built in metres. The apron,
/// blouse and both crossed straps share a pivot, so rolling her shoulders
/// never pushes either strap through the cloth. +Z forward, +X her right.
/// </summary>
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public sealed partial class Guardian : MonoBehaviour
{
    public Transform Face { get; private set; }
    public string CurrentPose => action;

    Transform chest, head, mouth, standing, seated, folded;
    readonly Transform[] lids = new Transform[2], pupils = new Transform[2],
        brows = new Transform[2], tears = new Transform[2], wrists = new Transform[2], pinches = new Transform[2],
        upper = new Transform[2], lower = new Transform[2], shoes = new Transform[2],
        sheets = new Transform[2];
    Transform lookAt;
    string action;
    float age, turning, worry, gait, gazeYaw, gazePitch, blinkIn = 2.75f, blinkAt = -2;
    float hesitation=10, speaking, voiceAge;
    AudioSource voiceSource;
    AudioClip voiceClip;
    float[] voiceWindow, outputWindow;
    float jaw, inflection;
    bool voiced, readClip;
    bool firstFrame;
    static readonly V X = V.right, Y = V.up, Z = V.forward;
    const int Skin = 0xEDB28E, Flush = 0xD48A72, Cocoa = 0x492729,
        Hair = 0x542D29, LightHair = 0x693731, Cream = 0xFFF1D7, Seam = 0xDBC9AF,
        Indigo = 0x174459, Navy = 0x103445, Braid = 0x255364, Ink = 0x27191F;

    public static Guardian Make(Transform parent)
    {
        var g = Pivot(parent,"育儿监护员",V.zero).gameObject.AddComponent<Guardian>();
        g.Build();
        g.Pose("stand");
        return g;
    }

    public void Pose(string pose, Transform gaze = null)
    {
        if(patient!=0 && (pose=="sit" || pose=="kneel" || pose=="turn"))pose="stand";
        lookAt = gaze;
        if(action == pose) return;
        bool reorient = pose == "turn" && action == "kneel";
        bool bent = pose == "turn" || pose == "kneel";
        seated.gameObject.SetActive(pose == "sit");
        folded.gameObject.SetActive(bent);
        standing.gameObject.SetActive(!bent && pose != "sit");
        for(int j=0; j<2; j++) {
            shoes[j].gameObject.SetActive(!bent);
            wrists[j].gameObject.SetActive(!bent);
            pinches[j].gameObject.SetActive(bent);
            sheets[j].gameObject.SetActive(bent || pose=="offer" || pose=="drop");
            tears[j].gameObject.SetActive(bent);
        }
        action = pose;
        age=0;
        if(!voiced) speaking=0;
        hesitation=10;
        if(!reorient) {
            turning=pose=="turn"?1:0;
            worry=bent ? .85f : 0;
            gazeYaw = gazePitch = 0;
        }
        firstFrame=true;
        Animate(0);
        firstFrame=!reorient;
    }

    /// <summary>Gentle lip and brow motion for a line of dialogue.</summary>
    public void Speak(float seconds)
    {
        voiced=false;
        voiceSource=null;
        voiceClip=null;
        jaw=inflection=0;
        speaking=Mathf.Max(0,seconds);
        voiceAge=0;
    }

    /// <summary>
    /// Bind after AudioSource.Play(). Duration is the dialogue's upper bound
    /// in game seconds. A different clip on the same channel ends this line.
    /// Passing no recording keeps the existing timed performance.
    /// </summary>
    public void SpeakVoice(AudioSource source,float duration)
    {
        Speak(duration);
        if(speaking<=0 || !source || !source.clip) return;
        var clip=source.clip;
        if(clip.loadState==AudioDataLoadState.Failed) return;
        voiceSource=source;
        voiceClip=clip;
        voiced=true;
        readClip=clip.loadType==AudioClipLoadType.DecompressOnLoad &&
            clip.channels>0 && clip.frequency>0 && clip.samples>0;
        if(readClip) {
            int frames=Mathf.Clamp(Mathf.RoundToInt(clip.frequency*.042f),1,clip.samples);
            int count=frames*clip.channels;
            if(voiceWindow==null || voiceWindow.Length!=count) voiceWindow=new float[count];
        }
    }

    float VoiceLevel()
    {
        // Centre a 42 ms window just ahead of the playing sample. The lips
        // start to form the next vowel before it sounds. Never wrap the last
        // window to the first syllable. Sample offsets count frames, not floats.
        if(readClip && voiceClip.loadState==AudioDataLoadState.Loaded) {
            int channels=voiceClip.channels;
            int frames=voiceWindow.Length/channels;
            int start=Mathf.Clamp(voiceSource.timeSamples-frames/4,0,voiceClip.samples-frames);
            if(voiceClip.GetData(voiceWindow,start)) return Envelope(voiceWindow,channels,1);
            readClip=false;
        }
        // Compressed or streaming clips cannot expose their PCM via GetData.
        // Meter this source alone, so rain and the other actors stay out.
        outputWindow??=new float[1024];
        voiceSource.GetOutputData(outputWindow,0);
        return Envelope(outputWindow,1,1/Mathf.Max(.18f,voiceSource.volume));
    }

    static float Envelope(float[] samples,int channels,float gain)
    {
        float power=0,edges=0;
        for(int i=0;i<samples.Length;i++) {
            float x=samples[i];
            power+=x*x;
            if(i>=channels) {
                float d=x-samples[i-channels];
                edges+=d*d;
            }
        }
        float rms=Mathf.Sqrt(power/samples.Length)*gain;
        if(rms<.0035f)return 0;
        float db=20*Mathf.Log10(rms);
        float gate=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-49,-35,db));
        float openness=Mathf.Lerp(.13f,.98f,Mathf.InverseLerp(-43,-14,db));
        // Unvoiced fricatives have more high-frequency energy than vowels.
        // Keep the lips close even when those consonants are quite loud.
        float fricative=Mathf.InverseLerp(.10f,1.08f,edges/Mathf.Max(power,1e-8f));
        return gate*openness*(1-.62f*fricative);
    }

    void Articulate(float dt,out float whisper,out float syllable)
    {
        if(voiced && (!voiceSource || !voiceClip || voiceSource.clip!=voiceClip ||
                      !voiceSource.isActiveAndEnabled)) Speak(0);
        if(dt>0 && !AudioListener.pause) {
            speaking=Mathf.Max(0,speaking-dt);
            voiceAge+=dt;
            if(voiced) {
                if(speaking<=0 || !voiceSource.isPlaying) Speak(0);
                else {
                    float level=VoiceLevel();
                    // Pitch affects the clip cursor independently of game time.
                    // Use the audio clock's pace for articulation and a slower
                    // contour for the eyebrows. No periodic motion in silences.
                    float step=Time.unscaledDeltaTime*Mathf.Clamp(Mathf.Abs(voiceSource.pitch),.25f,3f);
                    jaw=Mathf.Lerp(jaw,level,1-Mathf.Exp(-step*(level>jaw?37:21)));
                    inflection=Mathf.Lerp(inflection,Mathf.Clamp01(level*2.1f),1-Mathf.Exp(-step*8));
                }
            }
        }
        if(voiced) {
            syllable=jaw;
            whisper=inflection;
        } else {
            whisper=Mathf.Clamp01(Mathf.Min(voiceAge,speaking)*7.3f);
            syllable=whisper*(.51f+.26f*Mathf.Sin(voiceAge*19.7f)+.18f*Mathf.Sin(voiceAge*28.9f));
        }
    }

    /// <summary>Look down at the breakfast, then search the child's eyes.</summary>
    public void Hesitate()
    {
        hesitation=0;
        blinkIn=.28f;
    }

    static Transform Pivot(Transform parent, string title, V p)
    {
        var t=new GameObject(title).transform;
        t.SetParent(parent,false);
        t.localPosition=p;
        return t;
    }

    // Cache the small immutable sculpture parts across chapter changes.
    sealed class Part { public Mesh mesh; public Material[] paint; }
    static readonly Dictionary<string,Part> library = new Dictionary<string,Part>();
    static Material fabric, paper;
    static readonly Dictionary<int,Material> fallback = new Dictionary<int,Material>();

    static Material Lit(int hex)
    {
        if(fallback.TryGetValue(hex,out var m) && m) return m;
        var baseMat=Resources.Load<Material>("Lit");
        m=baseMat? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor",Swatch(hex));
        m.SetFloat("_Smoothness",.12f);
        fallback[hex]=m;
        return m;
    }
    static Color Swatch(int hex) => new Color((hex>>16&255)/255f,(hex>>8&255)/255f,(hex&255)/255f);
    static V P(float x,float y,float z) => new V(x,y,z) * .001f;
    static V Spin(float a, float x=1, float z=1) => new V(Mathf.Sin(a)*x,0,Mathf.Cos(a)*z);
    static float Round(float value,float power) => Mathf.Sign(value)*Mathf.Pow(Mathf.Abs(value),power);

    // Each surface carries its own normals and pigment. A small blend with
    // the elliptical normal retains facets without hard lines across the face.
    sealed class Studio
    {
        readonly List<V> points=new List<V>(), normals=new List<V>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> pigments=new List<int>();
        readonly bool linear = QualitySettings.activeColorSpace==ColorSpace.Linear;
        public void Tri(int paint,V a,V b,V c, V na=default, V nb=default, V nc=default, float blend=0)
        {
            var normal=(V.Cross(b-a,c-a)*1e6f).normalized;
            if(normal.sqrMagnitude<.1f) return;
            points.Add(a);points.Add(b);points.Add(c);
            normals.Add(V.Lerp(normal,na,blend).normalized);
            normals.Add(V.Lerp(normal,nb,blend).normalized);
            normals.Add(V.Lerp(normal,nc,blend).normalized);
            var tint=Swatch(paint);
            if(linear) tint=tint.linear;
            tint.a=(paint==Skin || paint==Flush) ? 1 : 0;
            colors.Add(tint); colors.Add(tint); colors.Add(tint);
            pigments.Add(paint);
        }
        public void Quad(int paint,V a,V b,V c,V d,bool both=false)
        {
            Tri(paint,a,b,c);Tri(paint,a,c,d);
            if(both){Tri(paint,c,b,a);Tri(paint,d,c,a);}
        }
        public void Rings(int paint,int n,int count,Func<int,int,V> shape,float soften=0,bool caps=true)
        {
            V[,] p=new V[count,n],norms=new V[count,n];
            V[] centers=new V[count];
            for(int k=0;k<count;k++) {
                for(int i=0;i<n;i++) { p[k,i]=shape(k,i); centers[k]+=p[k,i]; }
                centers[k]/=n;
            }
            if(soften>0)
                for(int k=0;k<count;k++) for(int i=0;i<n;i++) {
                    V tangent=p[k,(i+1)%n]-p[k,(i+n-1)%n];
                    V slope=p[Mathf.Min(count-1,k+1),i]-p[Mathf.Max(0,k-1),i];
                    norms[k,i]=V.Cross(tangent,slope).normalized;
                }
            int last=count-1;
            for(int i=0;i<n;i++) {
                int j=(i+1)%n;
                for(int k=0;k<last;k++) {
                    int h=k+1;
                    Tri(paint,p[k,i],p[k,j],p[h,j],norms[k,i],norms[k,j],norms[h,j],soften);
                    Tri(paint,p[k,i],p[h,j],p[h,i],norms[k,i],norms[h,j],norms[h,i],soften);
                }
                if(caps) { Tri(paint,centers[0],p[0,j],p[0,i]);Tri(paint,centers[last],p[last,i],p[last,j]); }
            }
        }
        // Each profile row contains height, half-width, half-depth and z offset in mm.
        public void Lathe(int paint,int n,float smooth,params (float y,float x,float d,float z)[] rows)
        {
            Rings(paint,n,rows.Length,(k,i)=>{
                var r=rows[k];return (Spin(2*Mathf.PI*i/n,r.x,r.d)+new V(0,r.y,r.z))*.001f;
            },smooth);
        }
        public void Stone(int paint,V center,V radii,int n=9,int bands=5,Q rot=default,float soft=.15f)
        {
            if(rot.Equals(default(Q))) rot=Q.identity;
            Rings(paint,n,bands,(k,i)=>{
                float a=Mathf.PI*((k+.44f)/(bands-.12f)-.5f);
                return center+rot*V.Scale(radii,Spin(Mathf.PI*2*(i+.3f*(k%2))/n)*Mathf.Cos(a)+Y*Mathf.Sin(a));
            },soft);
        }
        public void Stroke(int paint,V from,V to,float r,float end=-1,int n=7)
        {
            if(end<0) end=r;
            var angle=Q.FromToRotation(Y,to-from);
            Rings(paint,n,2,(k,i)=>(k==0?from:to)+angle*Spin(i*2*Mathf.PI/n)*(k==0?r:end)*.001f,.36f);
        }
        public void Ribbon(int paint,V across,params V[] path)
        {
            for(int i=1;i<path.Length;i++) {
                V a=path[i-1],b=path[i];
                Quad(paint,a-across,a+across,b+across,b-across,true);
            }
        }
        public Transform Finish(Transform parent,string name,V at=default)
        {
            if(!library.TryGetValue(name,out var part) || !part.mesh) {
                var m=new Mesh{name="监护员 · "+name};
                m.SetVertices(points);
                m.SetNormals(normals);
                m.SetColors(colors);
                if(!fabric) {
                    var sh=Resources.Load<Shader>("GuardianVelvet");
                    if(sh && sh.isSupported) fabric=new Material(sh){name="布料与瓷光"};
                }
                part=new Part{mesh=m};
                if(fabric) {
                    int[] indices=new int[points.Count];
                    for(int i=0;i<indices.Length;i++) indices[i]=i;
                    m.triangles=indices;
                    part.paint=new[]{fabric};
                } else {
                    var groups=new Dictionary<int,List<int>>();
                    for(int i=0;i<pigments.Count;i++) {
                        if(!groups.TryGetValue(pigments[i],out var tris))
                            groups.Add(pigments[i],tris=new List<int>());
                        tris.Add(3*i); tris.Add(3*i+1); tris.Add(3*i+2);
                    }
                    part.paint=new Material[groups.Count]; m.subMeshCount=groups.Count;
                    int j=0;foreach(var g in groups){part.paint[j]=Lit(g.Key);m.SetTriangles(g.Value,j++);}
                }
                library[name]=part;
            }
            var t=Pivot(parent,name,at);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=part.mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=part.paint;
            return t;
        }
    }

    // In the guardian's first memory the badge matches the print in her bag.
    // The child walks across the paint, stops and glances back over his shoulder.
    public static Action<float> Crossing(Transform parent)
    {
        const int coat=0xDEA459,bag=0xB8472A,trim=0xF17E43;
        Transform feet=Pivot(parent,"过黄线",V.zero);
        var s=new Studio();
        s.Lathe(coat,14,.34f,(-90,157,108,0),(32,147,103,0),(231,154,98,0),(290,137,85,0),(319,68,76,2));
        s.Lathe(Cream,14,.38f,(272,143,109,-21),(319,122,115,-13),(344,83,79,-5));
        s.Lathe(Skin,12,.4f,(316,51,49,3),(391,47,48,4));
        s.Stroke(Navy,P(0,-64,106),P(0,273,101),4);
        s.Lathe(bag,12,.23f,(-47,123,57,-127),(-23,149,70,-133),(177,142,69,-141),(225,122,65,-137),(238,93,47,-130));
        s.Lathe(trim,12,.25f,(121,144,75,-143),(201,146,74,-145),(235,119,57,-132));
        s.Quad(Cream,P(-73,13,-207),P(-73,99,-207),P(73,99,-207),P(73,13,-207),true);
        for(int d=-1;d<=1;d+=2){
            s.Ribbon(Navy,P(17,0,0),P(d*103,25,-154),P(d*128,243,-102),P(d*105,303,0),P(d*89,238,88),P(d*116,53,72),P(d*147,-9,-84));
            float x=d*29;
            for(int k=-1;k<=1;k++)if(k!=0||d==1)
                s.Stroke(Indigo,P(x-16,56+k*27,-212),P(x+16,56+k*27,-212),4);
            for(int k=-1;k<=1;k+=2)s.Stroke(Indigo,P(x+k*16,29,-212),P(x+k*16,83,-212),4);
        }
        var torso=s.Finish(feet,"小雨衣与书包",P(0,628,0));
        s=new Studio();
        s.Lathe(Skin,16,.7f,(3,48,53,47),(30,92,88,27),(94,128,129,13),(183,140,137,7),(261,108,102,2));
        s.Stone(0x39242A,P(0,206,-19),P(154,138,160),15,9);
        s.Stone(0x39242A,P(0,148,-71),P(137,99,108),14,7);
        for(int d=-1;d<=1;d+=2) {
            s.Stone(Skin,P(131*d,103,-3),P(22,33,18));
            s.Stone(Cream,P(56*d,112,131),P(26,14,8));
            s.Stone(Ink,P(56*d,112,139),P(13,14,6));
            s.Stone(Cream,P(53*d,117,145),P(4,4,3));
            s.Stroke(Cocoa,P(36*d,147,137),P(80*d,143,119),4);
        }
        for(int k=-2;k<=2;k++)s.Stone(0x452B2B,P(46*k,226-6*Mathf.Abs(k),111-10*Mathf.Abs(k)),P(42,71,42),9,6,Q.Euler(-8,0,26));
        s.Stone(Skin,P(0,81,144),P(10,12,11));
        s.Stroke(Cocoa,P(-17,42,130),P(17,42,130),2.4f);
        var face=s.Finish(torso,"回头",P(0,346,4));
        Transform[] legs=new Transform[2],arms=new Transform[2];
        for(int i=0;i<2;i++){
            int d=i*2-1;
            s=new Studio();
            s.Lathe(Indigo,10,.21f,(-545,51,48,2),(-331,59,65,16),(-286,63,68,22),(-67,74,92,0),(0,67,69,0));
            s.Stone(Cream,P(0,-572,40),P(66,56,121),11,6);
            s.Stroke(trim,P(-56,-561,68),P(56,-561,68),12);
            legs[i]=s.Finish(feet,"雨鞋与裤脚",P(74*d,628,0));
            s=new Studio();
            s.Stone(coat,V.zero,P(55,51,54));
            s.Stroke(coat,V.zero,P(18*d,-194,-2),55,45);
            s.Stroke(coat,P(18*d,-188,-2),P(26*d,-357,34),49,42);
            s.Stone(Skin,P(24*d,-392,44),P(33,57,41));
            arms[i]=s.Finish(torso,"雨袖"+i,P(148*d,251,0));
        }
        return seconds=>{
            float t=Mathf.Clamp01(seconds/2.5f);
            float swing=Mathf.Sin(t*Mathf.PI*6);
            float turn=Mathf.SmoothStep(0,1,(seconds-2.35f)/1.27f);
            float distance=17.8f+2.18f*t;
            feet.position=Ring.Point(distance,1.15f-1.48f*t);
            feet.rotation=Ring.Bearing(distance)*Q.Euler(0,-33-turn*21,0);
            torso.localPosition=P(0,628-16*swing*swing,0);
            torso.localRotation=Q.Euler(4-turn*4,6*swing-turn*37,0);
            face.localRotation=Q.Euler(6-12*turn,-76*Mathf.SmoothStep(0,1,(seconds-2.22f)/.84f),-4*turn);
            for(int i=0;i<2;i++){
                float a=swing*(2*i-1);
                legs[i].localRotation=Q.Euler(a*21,0,0);
                arms[i].localRotation=Q.Euler(-a*20,0,(2*i-1)*3);
            }
        };
    }

    void Build()
    {
        var s=new Studio();
        s.Lathe(Cream,18,.32f,(-15,137,95,-3),(35,141,98,0),(85,139,96,2),
            (144,149,113,9),(218,165,120,16),(285,174,102,9),(326,181,91,1),(358,164,80,0),(395,64,59,0));
        s.Lathe(Skin,14,.66f,(365,63,56,4),(401,50,49,1),(465,49,46,2),(506,67,56,8));
        // Apron front with a real sloping bib and brass fasteners.
        for(int j=-4;j<4;j++) {
            V Front(int index,int k) {
                float u=index/4f; float[] radius={112,111,116,102,94};
                float[] z={106,126,145,133,119};
                float[] h={4,141,212,264,291};
                return P(u*radius[k],h[k]+u*u*2,z[k]-u*u*28);
            }
            for(int k=0;k<4;k++)
                s.Quad(Indigo,Front(j,k),Front(j+1,k),Front(j+1,k+1),Front(j,k+1));
        }
        for(int i=-1;i<=1;i+=2) {
            s.Ribbon(Braid,X*.017f,P(i*81,266,119),P(i*84,312,94),P(i*101,357,66),P(i*109,388,7),
                P(i*112,364,-57),P(i*99,316,-88),P(i*51,251,-109),P(0,186,-111+i*2),
                P(-i*57,115,-103),P(-i*112,32,-77),P(-i*126,6,-60));
            s.Stone(0xCA9554,P(i*81,282,108),P(9,9,5));
            s.Quad(Seam,P(i*4,345,102),P(i*16,378,74),P(i*61,397,15),P(i*71,329,89),true);
            s.Tri(Cream,P(i*4,345,102),P(i*71,329,89),P(i*34,311,104));
            s.Tri(Cream,P(i*4,345,102),P(i*34,311,104),P(i*71,329,89));
        }
        s.Lathe(Braid,20,.25f,(-19,146,107,0),(-9,148,110,0),(32,150,108,0),(38,146,107,0));
        s.Stone(Braid,P(0,3,-116),P(24,23,21));
        for(int i=-1;i<=1;i+=2) {
            s.Stone(Indigo,P(i*40,5,-123),P(38,22,16),8,4,Q.Euler(0,0,i*12));
            s.Ribbon(Braid,P(12,0,0),P(i*10,5,-138),P(i*44,-45,-169),P(i*48,-89,-178),P(i*32,-133,-185));
        }
        chest=s.Finish(transform,"交叉围裙");
        standing=Dress(0);seated=Dress(1);folded=Dress(2);
        BuildHead();
        for(int j=0;j<2;j++) {
            s=new Studio();
            s.Lathe(Skin,10,.48f,(-321,30,31,0),(-302,38,36,0),(-207,44,43,0),(-130,51,47,0),(-32,51,49,0));
            s.Lathe(Cream,12,.33f,(-180,66,65,0),(-137,67,67,0),(-55,72,75,0),(0,68,69,0),(32,48,50,0),(42,21,25,0));
            s.Lathe(Seam,12,.35f,(-185,68,67,0),(-169,69,69,0),(-164,67,66,0));
            upper[j]=s.Finish(transform,"衣袖");
            s=new Studio();
            s.Lathe(Skin,10,.52f,(-261,23,20,0),(-231,25,22,0),(-167,29,27,0),(-76,37,37,0),(-17,36,36,0),(17,31,29,0));
            s.Stone(Skin,V.zero,P(38,38,38));
            lower[j]=s.Finish(transform,"手臂");
            wrists[j]=Hand(transform,j==0?-1:1,false);
            pinches[j]=Pinch(transform,j==0?-1:1);
            shoes[j]=Shoe(transform);
            sheets[j]=Paper(transform,j);
        }
    }

    Transform Dress(int pose)
    {
        var s=new Studio();
        (float y,float x,float d,float z)[] profile;
        if(pose==2) {
            profile=new (float,float,float,float)[]{
                (14,235,294,36),(54,256,324,41),(117,250,319,40),
                (207,228,290,54),(262,205,246,48),(322,192,184,16),
                (404,169,142,1),(489,139,100,-2),(510,137,93,0)};
            for(int i=-1;i<=1;i+=2) {
                s.Stone(Cream,P(i*79,62,-291),P(60,55,124),10,5,Q.Euler(-7,i*7,0));
                s.Stone(Seam,P(i*79,26,-302),P(59,23,111));
            }
        } else if(pose==1) {
            profile=new (float,float,float,float)[]{
                (154,201,177,319),(272,202,177,320),(384,211,184,311),(429,218,322,156),
                (510,226,324,152),(577,205,287,146),(619,161,125,5),(670,141,97,0)};
        } else {
            profile=new (float,float,float,float)[]{
                (152,294,247,0),(168,293,246,0),(431,260,220,0),(652,225,187,1),
                (805,197,147,-3),(891,188,138,-8),(982,160,110,-5),(1050,136,94,0)};
        }
        int n=32;
        s.Rings(Indigo,n,profile.Length,(k,i)=>{
            var row=profile[k];
            float a=i*Mathf.PI*2/n;
            float fold=Mathf.Min(1,(profile.Length-1-k)*.44f)*((i%4==0)?-.061f:.012f);
            return P(0,row.y,row.z)+(1+fold)*Spin(a,row.x,row.d)*.001f;
        },.13f);
        return s.Finish(transform,new[]{"裙褶","坐姿裙褶","跪姿裙褶"}[pose]);
    }

    static Transform Shoe(Transform parent)
    {
        var s=new Studio();
        s.Lathe(Cream,10,.24f,(39,42,44,-11),(79,39,39,-5),(120,37,39,-4),(283,53,51,0));
        s.Stone(Seam,P(0,22,46),P(58,23,127),12,5);
        s.Stone(Cream,P(0,45,47),P(59,38,123),12,5);
        s.Stone(0xE5D4B7,P(0,60,8),P(58,42,72));
        return s.Finish(parent,"布鞋");
    }

    void BuildHead()
    {
        var s=new Studio();
        // Width is generous at the temple, narrows under the cheekbone, then
        // ends in a small forward chin. The skin and hair use different loops.
        (float y,float x,float d,float z)[] face={
            (-155,24,27,51),(-147,43,43,45),(-127,67,63,35),
            (-98,87,82,24),(-54,105,99,13),(-26,115,106,8),
            (0,118,110,5),(33,119,112,5),(71,114,104,6),(103,91,88,5),(125,49,47,5)};
        if(Male){
            face[0]=(-164,34,29,50);
            face[1]=(-155,60,48,40);
            face[2]=(-130,90,67,30);
            face[3]=(-98,101,86,19);
        }
        s.Rings(Skin,24,face.Length,(k,i)=>{
            var r=face[k];
            V u=Spin(i*Mathf.PI/12);
            return P(r.x*u.x,r.y,r.z+r.d*Round(u.z,.83f));
        },.73f);

        // Nose, tip and two planes under the bridge.
        V b=P(0,15,114),a=P(0,-52,138),l=P(-14,-56,111),r=P(14,-56,111);
        s.Tri(Skin,l,a,b,Z,Z,Z,.48f);s.Tri(Skin,a,r,b,Z,Z,Z,.48f);
        s.Tri(Flush,l,P(0,-66,110),a);s.Tri(Flush,a,P(0,-66,110),r);
        s.Stone(0xC87E64,P(0,-59,119),P(6,1.5f,4));
        for(int sign=-1;sign<=1;sign+=2) {
            s.Stone(Skin,P(sign*114,-24,-8),P(20,34,19),9,5,Q.Euler(-15,0,0));
            s.Stone(Flush,P(sign*128,-23,-4),P(7,19,11));
            if(attendant)continue;
            if(patient==0 || patient==17)s.Stone(0xBC844A,P(sign*121,-49,1),P(6,6,6));
            if(patient!=0 && patient!=17)continue;
            for(int k=0;k<5;k++) {
                float x=sign*(50+7*k);
                float y=-34-(k*13+sign*7+45)%13;
                float depth=10+103*Mathf.Pow(1-(x*x)/(111*111),.415f);
                s.Stone(0xBF795F,P(x,y,depth-.3f),P(1.6f,1.4f,1.6f),6,3);
            }
        }
        if(patient!=0)MatureDetails(s);
        if(attendant)CapAndMask(s);
        else if(Male)SilverCrop(s);
        else if(patient==9)Spectacles(s);
        else {
        // Asymmetrical side part and a low looped bun.
        s.Rings(Hair,22,6,(k,i)=>{
            float theta=i*2*Mathf.PI/22;
            V u=Spin(theta);
            float temple=78-38*u.x-87*(1-u.z);
            if(u.z<0) temple=-26+u.z*88;
            switch(k) {
                case 0:return P(u.x*113,temple-9,u.z*126-12);
                case 1:return P(u.x*139,temple+5,u.z*156-18);
                case 2:return P(u.x*151,Mathf.Lerp(temple,138,.42f),u.z*167-24);
                case 3:return P(u.x*131-4,121+(u.z-1)*22,u.z*148-24);
                case 4:return P(u.x*85-10,157+(u.z-1)*9,u.z*93-27);
                default:return P(u.x*32-18,168,u.z*34-32);
            }
        },.18f,false);
        s.Stone(Hair,P(-18,161,-32),P(49,10,55),10,4);
        s.Stone(Hair,P(0,-9,-102),P(129,116,79),13,6,Q.Euler(-9,0,0));
        s.Stone(Cocoa,P(-3,-64,-191),P(112,91,90),12,6,Q.Euler(13,18,-7));
        s.Stone(Hair,P(14,-60,-214),P(101,76,79),10,5,Q.Euler(0,9,23));
        s.Stone(LightHair,P(-34,-36,-244),P(70,46,49),9,5,Q.Euler(18,28,31));
        // Split forehead locks, swept to either side of the parting.
        V[] curve={P(-48,105,113),P(-15,90,134),P(29,73,136),P(83,48,110),
            P(119,29,73),P(135,17,9),P(128,2,-56),P(102,-16,-110)};
        V[] lowerEdge={P(-41,85,100),P(-17,70,115),P(29,47,114),P(70,19,96),
            P(100,-5,65),P(125,-18,15),P(124,-32,-44),P(98,-42,-102)};
        V[] upperEdge={P(-45,129,96),P(-9,127,114),P(43,113,117),P(104,94,95),
            P(141,66,56),P(153,38,0),P(143,31,-67),P(105,25,-116)};
        for(int i=1;i<curve.Length;i++) {
            s.Quad(Cocoa,lowerEdge[i-1],lowerEdge[i],curve[i],curve[i-1],true);
            s.Quad(i==2||i==3?LightHair:Hair,curve[i-1],curve[i],upperEdge[i],upperEdge[i-1],true);
        }
        s.Stone(Hair,P(-95,50,66),P(43,85,50),9,5,Q.Euler(-4,0,-31));
        s.Stone(Cocoa,P(-117,9,48),P(19,55,27),8,5,Q.Euler(29,0,-13));
        s.Stone(Cocoa,P(116,2,41),P(20,53,30),8,5,Q.Euler(12,15,-18));
        }
        head=s.Finish(chest,attendant?"夜班医护":patient==0?"栗色发髻":"住院 · 轮廓 "+patient,P(0,550,18));

        Face=Pivot(head,"目光",P(0,0,115));
        // The lashes close with each eyelid, while the brow stays independent.
        for(int j=0;j<2;j++) {
            int sign=j*2-1;
            Transform orbit=Pivot(head,"眼眶",P(sign*48,-2,106));
            orbit.localRotation=Q.Euler(0,sign*20,0);
            s=new Studio();
            for(int i=0;i<12;i++) {
                float t=i/6f-1,u=(i+1)/6f-1;
                V Top(float x)=>P(x*29,15.5f*(1-x*x)+sign*x*.6f,5-3*x*x);
                V Bottom(float x)=>P(x*29,-14*(1-x*x)+sign*x*.6f,5-3*x*x);
                s.Quad(0xFAE4CD,Bottom(t),Bottom(u),Top(u),Top(t));
                s.Stroke(Cocoa,Top(t)+Z*.001f,Top(u)+Z*.001f,2.3f+t*sign*.9f);
            }
            s.Stroke(Cocoa,P(sign*25,5,3),P(sign*34,6,0),2.7f,.45f);
            lids[j]=s.Finish(orbit,"睫毛"+j);
            s=new Studio();
            s.Stone(0x322125,P(0,1,6),P(12.2f,13.5f,2.4f),14,8,Q.identity,.86f);
            s.Stone(0x724334,P(0,-4,7.2f),P(10,8,1.6f),14,8);
            s.Stone(0x21191D,P(0,2,9),P(8,10,1.6f),12,7);
            s.Stone(Cream,P(-3.5f,6,10.6f),P(2.55f,2.55f,1.15f),7,5);
            s.Stone(0xDCA679,P(3,-6,10),P(1.1f,1.3f,.5f),7,5);
            pupils[j]=s.Finish(lids[j],"虹膜");
            s=new Studio();
            s.Stroke(Cocoa,P(-sign*25,-1,3),P(-sign*11,3,5),3.2f,4.3f);
            s.Stroke(Cocoa,P(-sign*11,3,5),P(sign*8,4,6),4.3f,4.5f);
            s.Stroke(Cocoa,P(sign*8,4,6),P(sign*20,1,5),4.5f,3);
            s.Stroke(Cocoa,P(sign*20,1,5),P(sign*32,-6,0),3,.6f);
            brows[j]=s.Finish(orbit,"眉梢"+j);
            if(Male)brows[j].localScale=new V(1.1f,1.44f,1);
            s=new Studio();
            s.Stone(0xEAECDD,P(sign*13,-14,6),P(5,1.75f,1.85f));
            if(j==1) {
                s.Stone(0xEFD6BD,P(17,-19,5),P(2.6f,5,2));
                s.Stone(Cream,P(17,-21,7),P(1.3f,2,1.1f));
            }
            tears[j]=s.Finish(orbit,"泪光"+j);
        }
        s=new Studio();
        for(int k=-5;k<5;k++) {
            float u=k/5f,v=(k+1)/5f;
            V Lip(float x,float y)=>P(25*x,y*(1-x*x),4-4*x*x);
            s.Quad(0x763F3B,Lip(u,-2),Lip(v,-2),Lip(v,8),Lip(u,8));
            s.Quad(Ink,Lip(u,-.15f)+Z*.0005f,Lip(v,-.15f)+Z*.0005f,
                Lip(v,5.8f)+Z*.0005f,Lip(u,5.8f)+Z*.0005f);
            s.Stroke(Flush,Lip(u,-3),Lip(v,-3),1.75f);
        }
        mouth=s.Finish(head,"低语",P(0,-96,107));
        if(patient!=0)PrepareExpression();
    }

    /// <summary>Hands in local plate space, +Z towards the wrists.</summary>
    public static Transform HoldPlate(Transform plate,int d)
    {
        var s=new Studio();
        V A(float x,float y,float z)=>P(x*d,y,z);
        // The rim is 186 mm from the centre. The thumb rests on top and
        // four fingertips support the curved underside at different depths.
        var sleeve=A(295,-92,325); var cuff=A(222,-21,87);
        s.Stroke(0xB85831,sleeve,cuff,55,37,14);
        s.Stroke(0xD78150,A(227,-25,105),cuff,40,38,14);
        s.Stroke(Skin,cuff,A(199,-9,49),28,25,13);
        s.Stone(Skin,A(192,-9,29),P(32,25,54),14,8,Q.Euler(0,19*d,0),.7f);
        for(int i=0;i<4;i++){
            float z=47-i*19;
            float end=122+Mathf.Abs(i-1)*6+i*2;
            s.Stroke(Skin,A(188,-13,z),A(153,-10,z-9),11.3f,9.3f,10);
            s.Stroke(Skin,A(153,-10,z-9),A(end,-8,z-10),9.3f,8.5f,10);
            s.Stone(Skin,A(end,-8,z-10),P(9,8,8),9,6);
        }
        s.Stroke(Skin,A(201,3,48),A(184,27,47),18,13.4f,12);
        s.Stone(Skin,A(184,27,47),P(13.5f,13.5f,13.5f),12,7);
        s.Stroke(Skin,A(184,27,47),A(151,35,30),13.4f,11,12);
        s.Stone(Skin,A(151,35,30),P(12,10,11),12,7);
        s.Stone(0xFFCEAC,A(152,43.7f,30),P(8,2,6),10,5,Q.Euler(0,-25*d,0));
        return s.Finish(plate,"托盘"+d);
    }

    public static Transform ChildHand(Transform parent)
    {
        var s=new Studio();
        s.Lathe(0xB85831,12,.46f,(-324,57,49,0),(-167,47,42,1),(-31,39,35,0),(-8,35,31,0));
        s.Lathe(0xD78150,12,.39f,(-37,39,35,0),(-34,42,38,0),(-16,40,36,0),(-10,36,32,0));
        // Palm and wrist lean into the jamb. Keep the dorsal side broad and
        // continue the knuckles into the palm instead of joining separate rods.
        (float x,float y,float z,float w,float d)[] palm={
            (0,-16,0,23,18),(1,6,0,25,18),(3,22,1,30,20),
            (6,42,2,37,21),(8,60,0,39,18),(9,73,-1,37,15),(9,80,-2,31,10)};
        s.Rings(Skin,16,palm.Length,(k,i)=>{
            var p=palm[k];V u=Spin(i*Mathf.PI/8);
            return P(p.x+u.x*p.w,p.y+u.x*k*.68f,p.z+Round(u.z,.64f)*p.d);
        },.86f);

        // Sweep one continuous, softly tapered mesh per digit. The last few
        // sections curl away from the lens and over the edge of the door.
        void Finger(V a,V b,V c,V d,V e,float radius)
        {
            V[] line={a,V.Lerp(a,b,.55f),b,V.Lerp(b,c,.51f),c,V.Lerp(c,d,.56f),
                d,V.Lerp(d,e,.49f),V.Lerp(d,e,.76f),V.Lerp(d,e,.91f),e};
            float[] width={1.19f,1.09f,1,.97f,.97f,.91f,.89f,.89f,.81f,.64f,.33f};
            s.Rings(Skin,12,line.Length,(k,i)=>{
                V tangent=(line[Mathf.Min(line.Length-1,k+1)]-line[Mathf.Max(0,k-1)]).normalized;
                V across=V.ProjectOnPlane(X,tangent).normalized;
                V pad=V.Cross(across,tangent);
                V dir=Spin(i*Mathf.PI/6);
                return line[k]+(across*dir.x+pad*(dir.z*.94f))*(radius*width[k]*.001f);
            },.88f);
        }
        Finger(P(-19,52,0),P(-20,79,-5),P(-18,99,1),P(-13,109,16),P(-11,108,35),9.4f);
        Finger(P(-2,57,-2),P(-2,90,-7),P(1,112,-1),P(6,123,15),P(9,123,37),10.6f);
        Finger(P(16,58,-2),P(18,94,-7),P(22,116,-1),P(27,129,14),P(31,128,36),10.9f);
        Finger(P(33,59,1),P(39,88,-4),P(44,106,2),P(50,115,17),P(53,111,36),10.3f);
        Finger(P(23,24,9),P(38,43,12),P(47,60,22),P(53,70,35),P(52,73,54),12.1f);
        var wrist=s.Finish(parent,"门边的小手");
        var mesh=wrist.GetComponent<MeshFilter>().sharedMesh;
        var dye=mesh.colors;
        for(int j=0;j<dye.Length;j++)if(dye[j].a>0)dye[j].a=.5f;
        mesh.colors=dye;
        wrist.localScale=V.one*.81f;
        return wrist;
    }

    static Transform Pinch(Transform parent,int sign)
    {
        // Fingers fold behind the sheet while the thumb stays on the drawing.
        var s=new Studio();
        s.Lathe(Skin,10,.58f,(-16,23,21,0),(6,24,18,0),(43,34,18,1),(64,34,14,1),(76,29,13,4));
        for(int f=0;f<4;f++) {
            float x=sign*(f-1.5f)*16;
            V a=P(x,64,2),b=P(x,97-4*f,5+f*2),c=P(x-1,113-4*f,20+f),d=P(x-2,106-4*f,38);
            s.Stroke(Skin,a,b,9,8.3f);
            s.Stone(Skin,b,P(8.3f,8.3f,8.3f),7,4);
            s.Stroke(Skin,b,c,8.3f,7.7f);
            s.Stone(Skin,c,P(7.7f,7.7f,7.7f),7,4);
            s.Stroke(Skin,c,d,7.7f,7);
            s.Stone(Skin,d,P(7,7,7),7,4);
        }
        V u=P(-sign*27,33,0),v=P(-sign*44,63,-4),w=P(-sign*48,91,2);
        s.Stone(Skin,u,P(15,19,13));s.Stroke(Skin,u,v,14,10);
        s.Stroke(Skin,v,w,10,9);s.Stone(Skin,w,P(9,10,9));
        return s.Finish(parent,"捏住纸边"+sign);
    }

    static Transform Hand(Transform parent,int sign,bool child,int paint=Skin)
    {
        var s=new Studio();
        if(child) {
            s.Lathe(0xB85831,11,.23f,(-367,62,55,0),(-190,50,47,0),(-38,42,40,0),(-8,40,37,0));
            s.Lathe(0xD78150,11,.24f,(-48,43,40,0),(-34,45,42,0),(-16,43,40,0),(-10,40,39,0));
        }
        s.Lathe(paint,10,.5f,(-19,24,22,0),(5,24,20,0),(41,38,20,1),(71,37,15,0),(83,31,13,1));
        for(int f=0;f<4;f++) {
            float u=sign*(f-1.5f)*17;
            float spread=(child?.35f:.13f)*u;
            float len=f==0?68:f==1?75:f==2?66:52;
            V a=P(u,68,0), b=P(u+spread*.74f,76+len*.52f,3+f),
                c=P(u+spread,76+len*.87f,child?15:14+f*2),d=P(u+spread,76+len,child?26:30+f*2);
            float w=f==3?7.9f:8.8f;
            s.Stroke(paint,a,b,w+1,w);
            s.Stone(paint,b,V.one*(w*.001f),7,4);
            s.Stroke(paint,b,c,w,w-.8f);
            s.Stroke(paint,c,d,w-.8f,w-1.6f);
            s.Stone(paint,d,V.one*((w-1.6f)*.001f),7,4);
        }
        V t=P(-sign*21,27,9),m=P(-sign*43,56,16),e=P(-sign*(child?59:45),87,35);
        s.Stone(paint,t,P(19,22,16));s.Stroke(paint,t,m,16,12);
        s.Stroke(paint,m,e,12,9);s.Stone(paint,e,P(9,10,9));
        var wri=s.Finish(parent,child?"门边的小手":paint==Skin?"指尖"+sign:"医用手套"+sign);
        if(child) wri.localScale=V.one*.81f;
        return wri;
    }

    static Transform Paper(Transform parent,int side)
    {
        var t=Pivot(parent,side==0?"左半幅":"右半幅",V.zero);
        string key="折痕"+side;
        if(!paper) {
            paper=new Material(Lit(0xFFF4DF));
            paper.SetTexture("_BaseMap",Resources.Load<Texture2D>("Drawing"));
            paper.SetTexture("_EmissionMap",paper.GetTexture("_BaseMap"));
            paper.SetColor("_EmissionColor",new Color(.113f,.092f,.082f));
            paper.EnableKeyword("_EMISSION");
            paper.SetFloat("_Smoothness",.06f);
        }
        if(!library.TryGetValue(key,out var p) || !p.mesh) {
            var points=new List<V>(); var uv=new List<Vector2>();var triangles=new List<int>();
            // Both edges follow the same jagged line. The center of the crease
            // remains aligned with the image when the intact sheet is carried.
            const int count=26;
            for(int i=0;i<=count;i++) {
                float v=(float)i/count;
                float edge=.5f+.011f*Mathf.Sin(i*31.41f+2*i)+.0085f*Mathf.Cos(i*1.7f);
                for(int j=0;j<2;j++) {
                    float u=j==side?side:edge;
                    uv.Add(new Vector2(u,v));
                    points.Add(new V((u-.5f)*.277f,(v-.5f)*.185f,
                        (u-.5f)*(u-.5f)*.022f+Mathf.Sin(5*v)*.002f));
                }
                if(i>0) {
                    int b=(i-1)*2;
                    triangles.AddRange(new[]{b,b+2,b+1,b+1,b+2,b+3});
                }
            }
            int front=points.Count,faces=triangles.Count;
            points.AddRange(points.ToArray());uv.AddRange(uv.ToArray());
            for(int i=faces-1;i>=0;i--) triangles.Add(triangles[i]+front);
            var mesh=new Mesh {name=key};
            mesh.SetVertices(points); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            p=new Part{mesh=mesh};library.Add(key,p);
        }
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=p.mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paper;
        return t;
    }

    void LateUpdate() => Animate(Time.deltaTime);

    void Animate(float dt)
    {
        if(!chest) return;
        age+=dt;
        hesitation+=dt;
        Articulate(dt,out float whisper,out float syllable);
        float pause=Mathf.SmoothStep(0,1,(hesitation-.22f)/.77f)*
            (1-Mathf.SmoothStep(0,1,(hesitation-1.54f)/.69f));
        bool sit=action=="sit", bent=action=="kneel" || action=="turn", walk=action=="walk";
        bool dropping=action=="drop", offer=action=="offer", cook=action=="cook";
        float lift=action=="turn"?Mathf.SmoothStep(0,1,(age-.12f)/1.06f):0;
        if(action=="turn") turning=Mathf.Max(turning,lift);
        float down=dropping?Mathf.SmoothStep(0,1,(age-.12f)/1.45f):0;
        float breath=Mathf.Sin(Time.time*(bent?3.65f:1.78f));
        if(walk) gait+=dt*7.7f;
        float stride=walk?Mathf.Sin(gait):0;
        float expression=bent?1:dropping||action=="watch"?.57f:.08f;
        if(patient!=0)PatientBreath(dt,ref breath,ref expression,ref pause);
        worry=Mathf.MoveTowards(worry,Mathf.Clamp01(expression+.53f*pause+.19f*whisper),dt*2.2f);

        float waist=sit?.641f:bent?.49f:1.03f;
        chest.localPosition=new V(.009f*stride,waist+.002f*breath+.012f*stride*stride,0);
        float lean=sit?4:bent?22-7*turning:cook?13:offer?7:dropping?9+17*down:walk?5:0;
        if(patient!=0)lean+=Posture();
        if(attendant)lean+=8+8*armReach;
        float turn=bent?10+11*turning:walk?stride*5:0;
        chest.localRotation=Q.Euler(lean+.4f*breath,turn,walk?-stride*2:0);

        float px=bent?34-24*turning:cook?30:offer?15:dropping?32:sit?4:3;
        float py=bent?14+79*turning:0;
        float eyeTurn=0, eyePitch=0;
        if(lookAt && action!="kneel") {
            var dir=transform.InverseTransformPoint(lookAt.position)-transform.InverseTransformPoint(head.position);
            float desiredYaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
            float desiredPitch=-Mathf.Atan2(dir.y,new V(dir.x,0,dir.z).magnitude)*Mathf.Rad2Deg;
            float blend=bent?turning:1;
            if(bent && desiredYaw<0) desiredYaw+=360;
            py=Mathf.Lerp(py,Mathf.Clamp(desiredYaw,turn-65,turn+74),blend);
            px=Mathf.Lerp(px,Mathf.Clamp(desiredPitch,-14,37),blend);
            eyeTurn=Mathf.Clamp(Mathf.DeltaAngle(py,desiredYaw),-22,22)*blend;
            eyePitch=Mathf.Clamp(desiredPitch-px,-10,10)*blend;
        }
        float follow=firstFrame ? 1 : 1-Mathf.Exp(-dt*7.4f);
        gazeYaw=Mathf.Lerp(gazeYaw,py,follow);
        gazePitch=Mathf.Lerp(gazePitch,Mathf.Lerp(px,27,pause)+syllable*1.65f,follow);
        head.localRotation=Q.Inverse(chest.localRotation)*Q.Euler(gazePitch+.46f*breath,
            gazeYaw+.65f*Mathf.Sin(Time.time*1.27f)+2.8f*pause,bent?-7:action=="watch"?-4.5f:-1-5*pause);
        if(patient!=0)HeadAct();
        firstFrame=false;
        blinkIn-=dt;
        if(blinkIn<0) { blinkAt=Time.time; blinkIn=3.25f+Mathf.Sin(Time.time*2.57f); }
        float blink=Mathf.Clamp01(1-Mathf.Abs(Time.time-blinkAt-.09f)/.09f);
        mouth.localPosition=P(0,-96-(voiced?3.4f*syllable:0),107);
        mouth.localScale=new V(1-.14f*syllable,.29f+.59f*worry+.045f*breath+1.12f*syllable,1);
        if(patient!=0)SetExpression(syllable);
        float rip=bent?(action=="turn"?1:Mathf.SmoothStep(0,1,(age-.62f)/1.28f)):0;
        for(int j=0;j<2;j++) {
            int side=2*j-1;
            lids[j].localScale=new V(1,(1-blink*.94f)*(.92f+.08f*worry),1);
            pupils[j].localPosition=P(eyeTurn*.26f,-1-eyePitch*.17f-pause*2.5f,.05f);
            brows[j].localPosition=P(0,27+worry*7,1);
            brows[j].localRotation=Q.Euler(0,0,side*(-16*worry+2));
            if(patient!=0)EyeAct(j,side,blink);
            shoes[j].localPosition=new V(side*.091f,walk?.057f*Mathf.Max(0,Mathf.Cos(gait)*side):0,
                sit?.34f:stride*side*.195f);
            shoes[j].localRotation=Q.Euler(0,side*6,0);

            // Shoulder and wrist define a two-link IK chain with an inward
            // elbow bend. Paper and fingers are bound to the same edge.
            V shoulder=chest.localPosition+chest.localRotation*P(side*(Male?198:178),321,0);
            V wrist, palm, normal;
            normal=-side*X;
            if(bent) {
                V center=P(194,550+breath*2,363);
                var orient=Q.Euler(-6,-58,0);
                var rot=orient*Q.Euler(0,0,-side*8*rip);
                var offset=orient*P(side*19*rip,-side*15*rip,0);
                sheets[j].localPosition=center+offset;
                sheets[j].localRotation=rot;
                V grip=center+offset+rot*P(side*106,-side*87,-17);
                palm=(rot*P(82,side>0?16:-31,0)).normalized;
                normal=rot*Z;
                wrist=grip-palm*.084f;
            } else if(dropping || offer) {
                var rot=Q.Euler(offer?52:77,180,0);
                var paperPos=offer?P(0,1050+breath*4,505):P(0,1030-235*down,422+142*down);
                sheets[j].localPosition=paperPos;
                sheets[j].localRotation=rot;
                V grip=paperPos+rot*P(-side*119,54,-4);
                palm=(Z-X*side*.4f+Y*.14f).normalized;
                normal=Y;
                wrist=grip-palm*.082f;
            } else if(sit) {
                wrist=P(side*121,615+breath*1.6f,224);
                palm=(Z-X*side*.55f-Y*.09f).normalized;
                normal=-Y;
            } else if(cook) {
                wrist=P(side*(159+29*Mathf.Cos(Time.time*2)),989+23*Mathf.Sin(Time.time*2+side),467);
                palm=(Z-X*side*.55f-Y*.27f).normalized;
                normal=-Y;
            } else if(attendant) {
                TreatingHands(side,breath,out wrist,out palm,out normal);
            } else if(patient!=0 && !walk) {
                PatientHands(side,breath,out wrist,out palm,out normal);
            } else {
                wrist=P(side*205,829+36*stride*stride,64-side*193*stride);
                palm=(-Y+Z*(.19f-side*.46f*stride)).normalized;
            }
            var hand=bent?pinches[j]:wrists[j];
            hand.localPosition=wrist;
            hand.localRotation=Q.LookRotation(normal,palm);
            V span=wrist-shoulder;
            float reach=span.magnitude;
            V axis=span.normalized;
            V pole=bent && j==0 ? new V(-1,-.84f,.57f) : new V(side*.32f,-.87f,-.84f);
            if(patient!=0)pole=new V(side*.93f,-.74f,-.61f);
            V bend=V.ProjectOnPlane(pole,axis).normalized;
            float half=(reach*reach+.302f*.302f-.251f*.251f)/(2*Mathf.Max(.01f,reach));
            float radius=Mathf.Sqrt(Mathf.Max(.00045f,.302f*.302f-half*half));
            V elbow=shoulder+axis*half+bend*radius;
            Link(upper[j],shoulder,elbow,.302f);
            Link(lower[j],elbow,wrist,.251f);
        }
    }

    static void Link(Transform part,V start,V end,float length)
    {
        part.localPosition=start;
        part.localRotation=Q.FromToRotation(-Y,end-start);
        part.localScale=new V(1,(end-start).magnitude/length,1);
    }
}

