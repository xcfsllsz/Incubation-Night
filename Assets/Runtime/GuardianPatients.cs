using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// Ward portraits. Keep the eyes, IK skeleton and the original speaking
// animation; a separate set of clothes and silhouettes identifies each bed.
public sealed partial class Guardian
{
    int patient;
    bool Male => patient==3 || patient==2;
    // Cast slot 2 denotes sample B in the film. The archive labels him 31.
    static string WardId(int slot)=>slot==2?"031":slot.ToString("000");
    string emotion="calm";
    float smile,grief,panic,numb,smileAge,griefAge,panicAge,breathPhase;
    readonly Transform[] trouser=new Transform[2];
    Mesh lips;
    Vector3[] restLips, liveLips;
    float lastCurve=float.NaN;

    public static Guardian Patient(Transform parent,int number)
    {
        if(number!=2 && number!=3 && number!=9 && number!=17)
            throw new System.ArgumentOutOfRangeException(nameof(number));
        var actor=Pivot(parent,"住院    "+WardId(number),V.zero).gameObject.AddComponent<Guardian>();
        actor.patient=number;
        actor.BuildWard();
        actor.breathPhase=number*.74f;
        actor.blinkIn=1.55f+.11f*number;
        actor.Pose("stand");
        return actor;
    }

    /// <summary>Persistent state, independent of locomotion and dialogue.</summary>
    public void Emotion(string mood)
    {
        if(patient==0 || emotion==mood)return;
        emotion=mood;
        if(mood=="grief")griefAge=0;
        if(mood=="smile")smileAge=0;
        if(mood=="panic")panicAge=0;
        if(mood=="grief" || mood=="numb")blinkIn=.1f;
        if(mood=="panic")blinkIn=1.71f;
    }

    void BuildWard()
    {
        bool male=Male;
        int cloth=male?0x7EABAD:patient==9?0xC2AE91:0x85A9B8;
        int facing=male?0x2B535F:patient==9?0x7A4639:0x305369;
        int stitch=male?0xC3D8CF:patient==9?0xF0D3A5:0xCEDDD7;
        int stripe=male?0xE3A052:patient==9?0x5FAFA8:0xD87754;
        if(patient==2) {
            cloth=0xB27749; facing=0x583126;
            stitch=0xE9C992; stripe=0x9A3F26;
        }
        float w=male?1.1f:1;
        transform.localScale=male?new V(1.04f,1.042f,1.04f):
            patient==9?new V(.985f,.944f,.972f):new V(1,.982f,1);
        var s=new Studio();
        // Tailored short tunic, slightly flared where the side slits open.
        s.Lathe(cloth,24,.34f,(-211,198*w,153,0),(-170,194*w,147,0),(-28,172*w,122,3),
            (88,166*w,119,4),(195,178*w,124,9),(277,181*w,113,3),(337,187*w,95,0),
            (366,154*w,78,0),(389,68,61,-4));
        s.Lathe(facing,24,.25f,(-215,199*w,154,0),(-198,199*w,154,0));
        s.Lathe(stitch,24,.38f,(-189,197*w,152,0),(-186,197*w,152,0));
        s.Lathe(Skin,16,.61f,(336,74,66,4),(404,54,53,0),(453,52,51,0),(512,68,65,2));
        // Open neck with woven dark collar.
        s.Quad(Skin,P(-62,379,70),P(-27,321,104),P(29,321,104),P(62,379,70),true);
        s.Tri(Skin,P(-28,322,104),P(0,295,115),P(29,322,104));
        if(patient==2) {
            // The old institute issued collared cotton jackets over cream vests.
            s.Quad(stitch,P(-57,358,98),P(-24,307,118),P(24,307,118),P(57,358,98),true);
            s.Tri(stitch,P(-24,307,118),P(0,279,122),P(24,307,118));
            s.Stroke(Cream,P(-52,358,99),P(0,351,103),3);
            s.Stroke(Cream,P(0,351,103),P(52,358,99),3);
        }
        for(int d=-1;d<=1;d+=2){
            s.Ribbon(facing,P(13,0,0),P(63*d,375,-55),P(70*d,401,-7),
                P(69*d,393,56),P(41*d,347,100),P(1*d,283+d*3,119));
            s.Ribbon(stitch,P(2,0,0),P(79*d,396,15),P(79*d,393,58),P(51*d,347,102),P(9*d,284,121));
            if(patient==2) {
                V top=P(d*65,391,62),neck=P(d*32,332,115);
                V point=P(d*85,286,119),outer=P(d*104,350,88);
                s.Quad(0x845032,top,neck,point,outer,true);
                s.Stroke(stitch,neck,point,2);
                s.Stroke(stitch,point,outer,2);
            }
            // Double stitched patch pockets with a slim line of piping.
            s.Quad(facing,P(54*d,-144,142),P(146*d,-137,110),P(146*d,-8,86),P(54*d,-8,126),true);
            s.Quad(cloth,P(57*d,-139,144),P(143*d,-133,114),P(143*d,-11,89),P(57*d,-12,127),true);
            s.Stroke(stitch,P(54*d,-11,128),P(146*d,-11,89),2.4f);
            s.Stroke(facing,P(178*w*d,346,17),P(85*d,387,15),3);
        }
        s.Ribbon(facing,P(7,0,0),P(0,288,119),P(0,196,135),P(0,88,127),P(0,-22,127),P(0,-173,150),P(0,-198,154));
        int[] depth={135,135,128,131,151};
        for(int i=0;i<depth.Length;i++)s.Stone(Cream,P(0,229-88*i,depth[i]),P(5,5,4),7,4);
        // Woven ID strip, digits raised above the vinyl, readable in close views.
        V Tag(float x,float y,float z=0) => P(-90+x,215+y,125+.335f*x+z);
        void Plate(int c,float a,float b,float y,float h,float z)=>
            s.Quad(c,Tag(a,y,z),Tag(b,y,z),Tag(b,y+h,z),Tag(a,y+h,z),true);
        Plate(facing,-55,55,-29,58,0);
        Plate(Cream,-52,52,-26,52,1);
        Plate(stripe,36,52,-26,52,2);
        string name=WardId(patient);
        int[] mask={63,6,91,79,102,109,125,7,127,111};
        for(int i=0;i<3;i++) {
            // Viewer's left is the character's right.
            int bits=mask[name[i]-'0'];
            float x=17-i*26;
            void Mark(int b,float x1,float y1,float x2,float y2) {
                if((bits&(1<<b))!=0)s.Stroke(Ink,Tag(x+x1,y1,3),Tag(x+x2,y2,3),1.85f);
            }
            Mark(0,-7,15,7,15);Mark(1,-7,15,-7,0);Mark(2,-7,0,-7,-15);
            Mark(3,-7,-15,7,-15);Mark(4,7,0,7,-15);Mark(5,7,15,7,0);Mark(6,-7,0,7,0);
        }
        chest=s.Finish(transform,"病号服  "+name);
        standing=Pivot(transform,"长裤",V.zero);
        seated=Pivot(transform,"坐姿",V.zero);
        folded=Pivot(transform,"伏姿",V.zero);
        BuildHead();
        if(patient==2) {
            head.localScale=new V(.963f,1.007f,1.021f);
            foreach(var brow in brows)brow.localScale=new V(.94f,1.02f,1);
        }
        else if(male)head.localScale=new V(1.055f,1.045f,1.015f);
        for(int j=0;j<2;j++) {
            int sign=j*2-1;
            s=new Studio();
            s.Lathe(cloth,14,.29f,(-222,62,63,0),(-183,67,68,1),(-78,72,74,0),(-15,76,71,0),
                (20,61,54,0),(34,37,37,0),(39,21,21,0));
            s.Lathe(facing,14,.31f,(-227,64,64,0),(-208,66,66,0));
            s.Lathe(stripe,14,.4f,(-204,66,66,0),(-199,67,67,0));
            s.Lathe(Skin,12,.56f,(-310,37,35,0),(-271,43,41,0),(-188,51,50,0));
            upper[j]=s.Finish(transform,"上臂 "+name);
            s=new Studio();
            s.Lathe(Skin,12,.55f,(-258,23,21,0),(-211,29,25,0),(-104,37,34,1),(-35,43,40,0),(10,37,36,0));
            s.Stone(Skin,V.zero,P(39,36,37));
            if(j==0) {
                s.Lathe(facing,14,.26f,(-234,31,28,0),(-200,32,30,0));
                s.Lathe(stitch,14,.28f,(-229,32,29,0),(-205,33,31,0));
                s.Lathe(stripe,14,.3f,(-211,34,32,0),(-206,34,32,0));
            }
            lower[j]=s.Finish(transform,"手腕 "+name+j);
            wrists[j]=Hand(transform,sign,false);
            pinches[j]=Pivot(transform,"折痕",V.zero);
            sheets[j]=Pivot(transform,"纸面",V.zero);
            shoes[j]=Shoe(transform);
            s=new Studio();
            s.Lathe(facing,14,.28f,(-799,65,61,0),(-776,69,63,0),(-731,63,65,0),
                (-502,77,75,8),(-413,75,80,9),(-331,84,97,3),(-115,94,115,0),(0,87,100,0));
            s.Lathe(cloth,14,.26f,(-774,70,64,0),(-765,70,65,0));
            trouser[j]=s.Finish(standing,"裤管 "+name,P(sign*89,905,0));
        }
    }

    void MatureDetails(Studio s)
    {
        if(patient==2)return;
        int crease=Male?0xAA655A:0xC9816A;
        for(int d=-1;d<=1;d+=2) {
            // Lower lid and crows' feet follow the cheek surface.
            s.Stroke(crease,P(d*28,-21,112),P(d*46,-24,108),1,1.5f);
            s.Stroke(crease,P(d*46,-24,108),P(d*68,-19,96),1.5f,.4f);
            s.Stroke(crease,P(d*79,-6,91),P(d*90,-10,82),1.55f,.4f);
            if(Male || patient==9) {
                s.Stroke(crease,P(d*76,-11,94),P(d*90,-19,80),1.45f,.5f);
                s.Stroke(crease,P(d*19,-60,111),P(d*36,-81,104),.65f,1.2f);
                s.Stroke(crease,P(d*36,-81,104),P(d*41,-93,100),1.2f,.6f);
            }
        }
        if(patient==17) {
            // Echo the same auburn bun from the childhood memory, but let the
            // front locks turn silver around the temples after fourteen years.
            s.Ribbon(0xB89A88,P(2,3,0),P(54,86,134),P(88,57,112),P(125,37,74),P(139,10,22));
            s.Ribbon(0xD8C0A9,P(2,2,0),P(86,46,112),P(112,29,89),P(129,9,61),P(134,-8,32));
            s.Ribbon(0xAC9383,P(4,0,0),P(-90,99,103),P(-119,60,98),P(-134,6,72),P(-125,-20,55));
        }
    }

    static void ArchivePortrait(Studio s)
    {
        // A full, side-parted wave, clean jaw and dark rectangular frames.
        // The silhouette stays legible when the 16 mm image loses detail.
        const int hair=0x302020,shadow=0x201619,warm=0x482D25;
        s.Rings(hair,24,6,(k,i)=>{
            V u=Spin(i*Mathf.PI/12);
            float edge=u.z<=0?-34+91*u.z:
                -34+111*Mathf.Sqrt(u.z)+13*u.x-12*Mathf.Sin(4*u.x);
            return k switch {
                0=>P(112*u.x,edge,113*u.z-5),
                1=>P(135*u.x,edge+6,141*u.z-9),
                2=>P(142*u.x,72+28*u.z,149*u.z-14),
                3=>P(128*u.x-10,128-12*u.x,137*u.z-12),
                4=>P(97*u.x-15,161-12*u.x,105*u.z-2),
                _=>P(39*u.x-23,175,58*u.z)
            };
        },.23f);
        s.Stone(shadow,P(0,-4,-80),P(122,128,76),14,9);
        s.Stone(hair,P(-40,115,91),P(110,54,65),14,7,Q.Euler(5,-9,19));
        s.Stone(warm,P(-31,96,122),P(101,30,35),12,6,Q.Euler(6,-8,19));
        s.Stone(hair,P(-44,85,126),P(82,21,28),12,6,Q.Euler(7,-10,16));
        s.Stone(warm,P(88,105,75),P(62,35,61),12,7,Q.Euler(15,26,-29));
        s.Ribbon(0x644337,P(0,2,2),P(51,135,152),P(11,128,160),
            P(-38,113,158),P(-82,99,143),P(-114,88,117));
        for(int d=-1;d<=1;d+=2){
            s.Stone(hair,P(118*d,41,28),P(21,70,54),10,6,Q.Euler(-15,0,6*d));
            s.Stroke(shadow,P(116*d,21,47),P(115*d,-32,33),13,7);
            const int shell=0x352221,bronze=0xAA7040;
            // Bend the bridge and the temples around the face. The lenses
            // remain open geometry so that eye acting survives film glare.
            V Rim(int i){
                float a=i*Mathf.PI/12;
                float x=55+43*Round(Mathf.Cos(a),.44f);
                return P(d*x,-5+27*Round(Mathf.Sin(a),.52f),131-.155f*(x-55));
            }
            for(int i=0;i<24;i++)s.Stroke(i<12?shell:0x653B2D,Rim(i),Rim(i+1),i<12?4.3f:2.7f);
            s.Stroke(shell,P(97*d,10,125),P(128*d,5,-12),4.1f);
            s.Stone(bronze,P(96*d,11,126),P(6,3,4));
            s.Stroke(bronze,Rim(3)+Z*.004f,Rim(5)+Z*.004f,1.2f);
            s.Stroke(shell,P(12*d,9,138),P(0,11,140),3.8f);
        }
    }

    void SilverCrop(Studio s)
    {
        if(patient==2){ArchivePortrait(s);return;}
        const int pewter=0x606368,slate=0x46494E,light=0xB7B1A4;
        // Receded hairline with grey temples, short combed-back crown.
        s.Rings(pewter,24,6,(k,i)=>{
            V u=Spin(i*Mathf.PI/12);
            float boundary=u.z>0?Mathf.Lerp(-32,105,Mathf.Pow(u.z,.55f))-19*Mathf.Pow(u.z,5):-31+u.z*87;
            return k switch {
                0=>P(113*u.x,boundary,115*u.z-5),
                1=>P(129*u.x,boundary+8,133*u.z-9),
                2=>P(132*u.x,76+u.z*38,139*u.z-12),
                3=>P(109*u.x,120+u.z*9,118*u.z-10),
                4=>P(72*u.x-6,142,86*u.z-7),
                _=>P(35*u.x-11,150,42*u.z-9)
            };
        },.22f);
        s.Stone(pewter,P(0,7,-77),P(113,123,64),12,8);
        s.Stone(slate,P(-13,112,48),P(91,30,71),11,7,Q.Euler(5,0,7));
        s.Stone(0x83827F,P(29,129,67),P(84,24,57),11,6,Q.Euler(-12,0,-7));
        for(int d=-1;d<=1;d+=2){
            s.Stone(slate,P(d*116,33,32),P(18,55,33),9,5,Q.Euler(-17,0,0));
            s.Stone(0x989993,P(d*115,50,35),P(18,43,47),10,5,Q.Euler(-15,0,d*8));
            s.Ribbon(light,P(3*d,0,1),P(d*105,93,72),P(d*127,61,66),P(d*133,29,47),P(d*125,1,29));
            s.Ribbon(0x75777A,P(3*d,0,1),P(d*95,100,78),P(d*114,71,77),P(d*125,28,66),P(d*125,-8,50));
            s.Stroke(slate,P(d*115,3,51),P(d*116,-22,36),9,5);
            // Two-day stubble picks up the planes of the cheekbones.
            for(int i=0;i<7;i++){
                float x=d*(11+9*i);
                float z=30+68.5f*Mathf.Pow(1-x*x/8100,.415f);
                s.Stroke(0x946D62,P(x,-127,z),P(x+d,-131,z),.92f,.61f,5);
            }
        }
        s.Stroke(0xC8866B,P(-28,58,110),P(2,60,115),1.1f);
        s.Stroke(0xC8866B,P(2,60,115),P(32,57,110),1.1f);
        s.Stone(0xA67C68,P(0,-144,70),P(64,19,25),14,6);
        s.Stone(0xAB8876,P(0,-153,66),P(49,15,23),12,6);
    }

    static void Spectacles(Studio s)
    {
        const int frame=0x75412E, glint=0xE4B674, silver=0xA69D92;
        s.Stone(0x756D6D,P(0,25,-70),P(147,145,109),15,9);
        s.Stone(silver,P(-8,105,-26),P(141,69,146),16,7,Q.Euler(4,0,9));
        s.Stone(0xBCB1A4,P(39,105,82),P(101,56,61),10,6,Q.Euler(-4,11,-20));
        s.Stone(0x8A8079,P(-89,87,67),P(62,63,67),10,7,Q.Euler(-16,-16,18));
        for(int d=-1;d<=1;d+=2) {
            s.Stone(0x827975,P(d*115,1,-33),P(41,116,97),10,7,Q.Euler(-8,0,d*8));
            s.Stone(silver,P(d*116,65,38),P(39,67,52),9,5,Q.Euler(8,0,d*7));
            s.Stone(0xCCC3B5,P(d*112,99,20),P(38,42,55),8,6);
            s.Stroke(frame,P(95*d,-1,121),P(128*d,1,0),2.9f);
            s.Stone(glint,P(90*d,-3,125),P(6,4,4));
            V Rim(int index) {
                float a=index*Mathf.PI/12;
                float x=53+40*Round(Mathf.Cos(a),.84f);
                return P(x*d,-6+33*Round(Mathf.Sin(a),.83f),131-(x-53)*.13f);
            }
            for(int i=0;i<24;i++)s.Stroke(i<12?frame:0xB2784B,Rim(i),Rim(i+1),i<12?3.5f:2.6f);
            s.Stroke(glint,Rim(2)+Z*.003f,Rim(4)+Z*.003f,1.1f);
        }
        s.Stroke(frame,P(-14,-3,136),P(0,1,139),2.7f);
        s.Stroke(frame,P(0,1,139),P(14,-3,136),2.7f);
    }
    void PrepareExpression()
    {
        // This small part is instanced. Never move the neutral sculpture in
        // the shared catalogue, which is also used in the earlier memories.
        lips=mouth.GetComponent<MeshFilter>().mesh;
        lips.MarkDynamic();
        restLips=lips.vertices;
        liveLips=new V[restLips.Length];
    }
    void OnDestroy() { if(lips)Destroy(lips); }

    void SetExpression(float syllable)
    {
        float weight=.46f+.21f*panic+.22f*grief+1.12f*syllable;
        float widening=(Male?1.17f:1)+.22f*smile-.12f*grief-.09f*syllable;
        mouth.localPosition=P(0,-96-4*syllable+2*smile-2*grief,107.5f);
        mouth.localScale=new V(widening,weight,1);
        // Curvature remains independent from lip opening, even in dialogue.
        float curve=(10.6f*smile-5.8f*grief-2.8f*panic-.58f*numb)/weight;
        if(!float.IsNaN(lastCurve) && Mathf.Abs(curve-lastCurve)<.09f)return;
        lastCurve=curve;
        for(int i=0;i<restLips.Length;i++){
            V p=restLips[i];
            float u=p.x/.025f;
            p.y+=curve*u*u*.001f;
            p.z-=smile*.0014f*u*u;
            liveLips[i]=p;
        }
        lips.vertices=liveLips;
        lips.RecalculateBounds();
    }

    void PatientBreath(float dt,ref float breath,ref float expression,ref float pause)
    {
        // Outgoing movements must continue where they left off during a fade.
        // In particular, treatment should not restart the startle reflex.
        smileAge+=dt;
        griefAge+=dt;
        panicAge+=dt;
        float speed=dt*(emotion=="panic"?3.7f:emotion=="numb"?1.14f:1.78f);
        smile=Mathf.MoveTowards(smile,emotion=="smile"?1:0,speed);
        grief=Mathf.MoveTowards(grief,emotion=="grief"?1:0,speed);
        panic=Mathf.MoveTowards(panic,emotion=="panic"?1:0,speed);
        numb=Mathf.MoveTowards(numb,emotion=="numb"?1:0,speed);
        breathPhase+=dt*(1.66f+patient*.011f+panic*2.9f-.26f*numb+.5f*grief);
        breath=Mathf.Sin(breathPhase)*(1+.47f*panic-.41f*numb)+.15f*grief*Mathf.Sin(9*griefAge);
        expression=.1f+.63f*panic+.71f*grief-.095f*numb;
        pause=Mathf.Max(pause,.39f*grief+.31f*smile*Mathf.Clamp01(1-smileAge*.6f));
    }

    float Posture() => (Male?4.3f:patient==9?3.1f:1.1f)+8*grief+4*panic-2*smile-1.6f*numb;

    void HeadAct()
    {
        // Grief gradually pulls the gaze away. Panic follows the left and
        // right boundaries of the room, while the medicated face stays still.
        float Shiver(float age)=>Mathf.Sin(age*17.7f)*Mathf.Clamp01(1-age*.23f);
        float shift=panic*5.3f*Mathf.Sin(panicAge*5f)+grief*7;
        head.localRotation*=Q.Euler(4*grief-4*smile-2*panic+Shiver(griefAge)*grief,
            shift,-3.4f*smile+grief*4+panic*Shiver(panicAge)*.75f);
    }

    void EyeAct(int j,int side,float blink)
    {
        V b=brows[j].localPosition;
        b.y+=.001f*(7*panic+1.8f*smile-3.6f*numb+side*(panic+smile));
        brows[j].localPosition=b;
        brows[j].localRotation*=Q.Euler(0,0,side*(smile*5-grief*4));
        float aperture=(patient==2?1:Male?.82f:.94f)-.29f*smile-.22f*grief+.23f*panic-.12f*numb;
        lids[j].localScale=new V(Male?1.02f:1,(1-.94f*blink)*aperture,1);
        pupils[j].localPosition+=P(panic*2.1f*Mathf.Sin(panicAge*5),-grief*1.2f,0);
        bool crying=grief>.5f;
        if(crying!=tears[j].gameObject.activeSelf)tears[j].gameObject.SetActive(crying);
        if(crying)tears[j].localPosition=P(0,-5*Mathf.Clamp01((griefAge-.8f)/3),.4f);
        float step=action=="walk"?Mathf.Sin(gait)*side:0;
        trouser[j].localRotation=Q.Euler(-13.5f*step,side*3,0);
        trouser[j].localPosition=P(side*89,905+24*Mathf.Max(0,Mathf.Cos(gait)*side)*Mathf.Abs(step),0);
    }

    void PatientHands(int side,float breath,out V wrist,out V palm,out V normal)
    {
        // Palms hover clear of the gown. Elbows are solved after the hands
        // so the medical bracelet follows the forearm in every gesture.
        V rest=P(side*(Male?241:221),829,66);
        V hang=(-Y+Z*.13f).normalized;
        V normalAtSide=-side*X;
        float pulse=Mathf.Sin(breathPhase*.53f);
        V gesture;
        if(Male){
            // Hands near one another. The fingers separate and fall still
            // when the recording loses its personal significance.
            wrist=P(side*126,974+side*24+4*breath+23*smile,235+side*7+6*pulse);
            palm=(-side*X*.82f-Y*.51f+Z*.19f).normalized;
            normal=(-Z-Y*(side*.26f)).normalized;
        } else if(patient==9 && side==1) {
            wrist=P(126,1104+breath*5+smile*59,215+4*pulse);
            palm=(-X*.71f+Y*.66f).normalized;
            normal=-Z;
        } else {
            wrist=rest;
            palm=hang;
            normal=normalAtSide;
        }
        // Rotate the wrist as a unit when the patient turns their palms out.
        // Interpolating two separate axes can flip the thumb as the hand rises.
        if(grief==0 && panic==0 && numb==0)return;
        Q rotation=Q.LookRotation(normal,palm);
        if(grief>0){
            gesture=side==1?P(79,1214+breath*5,244):P(-142,939+breath*3,212);
            wrist=V.Lerp(wrist,gesture,grief);
            var clutch=Q.LookRotation(-Z,side==1?P(-61,83,-8):P(33,-90,-14));
            rotation=Q.Slerp(rotation,clutch,grief);
        }
        if(panic>0){
            float startled=Mathf.Exp(-panicAge*.65f);
            gesture=P(side*(153-24*startled),1158+59*side+8*breath+35*startled,289+68*startled);
            wrist=V.Lerp(wrist,gesture,panic);
            var brace=Q.LookRotation(Z-X*.31f*side,-side*X*.28f+Y*.98f+Z*.1f);
            rotation=Q.Slerp(rotation,brace,panic);
        }
        if(numb>0){
            wrist=V.Lerp(wrist,rest,numb);
            rotation=Q.Slerp(rotation,Q.LookRotation(normalAtSide,hang),numb);
        }
        palm=rotation*Y;
        normal=rotation*Z;
    }
}
