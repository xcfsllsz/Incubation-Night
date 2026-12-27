using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

// Keep the patient's head on the pillow. Only the direction of the gaze
// changes when the attendant reaches across to the physical switch.
public partial class RainGame {
    bool lastAnswer;
    IEnumerator Bedside(){
        yield return Place("Ward",false,false,8);
        sun.intensity=2.65f;
        float z=Ward.Offset(3)+4.95f;
        var eyeAt=v(-7.86f,1.285f,z);
        var key=W.Item("treatmentKey");
        var start=key.position;
        var initial=v(-6.72f,0,z-1.34f);
        var clinician=Guardian.Attend(room.transform,initial,lens,key);
        W.Ground(clinician.transform);
        Guardian.PatientView(room.transform,z);
        var face=v(-6.62f,1.44f,z-1.03f);
        var controls=v(-6.48f,1.178f,z-.77f);
        pianoLevel=0;letters=0;distress=.16f;
        Frame(eyeAt,controls,52);
        yield return Reveal(false);
        yield return Shot("08_Bed");
        yield return Dolly(eyeAt,face,47,1.15f);
        yield return Sec(.65f);
        yield return BedsideLine("n830","08_Question",clinician);
        yield return Sec(.74f);
        yield return BedsideLine("n831","08_Before");
        yield return Sec(1.06f);
        clinician.Pose("attend",key);
        yield return Sec(.32f);
        for(float t=0;t<1.82f;t+=Time.deltaTime){
            float turn=SmoothStep(0,1,t/1.25f);
            float reach=SmoothStep(0,1,(t-.47f)/1.35f);
            clinician.Reach(initial,turn,reach);
            float glance=SmoothStep(0,1,(t-.38f)/1.42f);
            Frame(eyeAt,V.Lerp(face,controls,glance),Lerp(47,52,glance));
            yield return null;
        }
        clinician.Reach(initial,1,1);
        key.position=start-Up*.014f;
        W.Item("treatmentLamp").gameObject.SetActive(true);
        Sfx("switch",.77f);LogCheck("TREATMENT 0712");
        yield return Sec(.19f);
        yield return Shot("08_Treatment");
        Sfx("lock",.48f);
        // The five relay ticks are the same sound heard from the other side of the glass.
        for(int i=0;i<5;i++){
            Sfx("button",.32f);
            if(i==1)key.position=start;
            for(float t=0;t<.45f;t+=Time.deltaTime){
                float phase=i+t/.45f;
                clinician.Reach(initial,1,1-.58f*SmoothStep(0,1,(phase-.74f)/1.86f));
                distress=.2f+.32f*Clamp01(phase/4);
                dark=SmoothStep(0,1,(phase-2.3f)/2.7f);
                yield return null;
            }
        }
        StopPressure();dark=1;CutAudio();
        yield return Sec(2.65f);
        frozen=true;
        yield return BedsideLine("n830","08_Black");
        yield return Sec(1.15f);
        lastAnswer=true;
        yield return BedsideLine("n832","08_Final");
        lastAnswer=false;frozen=false;
        LogCheck("ROUTE CURED");
    }

    IEnumerator BedsideLine(string id,string capture,Guardian clinician=null){
        // Repeat the very same recording. With dialogue muted, retain the
        // question as an accessibility fallback, then clear it before the reply.
        bool question=id=="n830";
        subtitle=frozen&&question&&master*dialogueGain>0?"":script[id].text;
        speaker=script[id].role;
        float len=PlaySpeech(id);
        if(clinician)clinician.SpeakVoice(speech,len);
        yield return Shot(capture);
        float hold=lastAnswer?5.4f:question?2.32f:2.45f;
        yield return Sec(Max(hold,len+.3f));
        while(IsSpeaking)yield return null;
        StopSpeech();subtitle=speaker="";
    }
}

public sealed partial class Guardian {
    bool attendant;
    float armReach;
    Transform treatmentKey;
    const int Scrub=0x32767A, Binding=0x244E55, Glove=0x8ECACB, Coat=0xECF2EB;

    public static Guardian Attend(Transform parent,V at,Transform gaze,Transform key){
        var g=Pivot(parent,"值班医护",at).gameObject.AddComponent<Guardian>();
        g.attendant=true;g.treatmentKey=key;
        g.BuildAttendant();
        g.Reach(at,0,0);
        g.Pose("attend",gaze);
        return g;
    }
    public void Reach(V start,float turn,float reach){
        armReach=reach;
        transform.SetPositionAndRotation(start+new V(.108f,0,.046f)*turn,Q.Euler(0,Lerp(-28,50,turn),0));
    }
    void TreatingHands(int side,float breath,out V wrist,out V palm,out V normal){
        float u=side>0?armReach:0;
        float lift=Sin(PI*u);
        var direction=new V(.74f,0,.67f).normalized;
        V press=treatmentKey.position+Y*.127f-direction*.099f;
        wrist=V.Lerp(P(side*198,970+breath*2,247),transform.InverseTransformPoint(press),u)+Y*(.105f*lift);
        V forward=transform.InverseTransformDirection(direction);
        V tip=forward*.84f-Y*.54f;
        palm=V.Slerp((Z*.67f-X*side*.35f-Y*.45f).normalized,tip,u);
        normal=V.Slerp(-Y-X*side*.55f,-Y*.84f-forward*.54f,u);
    }
    static void CapAndMask(Studio s){
        const int cloth=0x8CC9C0, band=0xC4E4D9, fold=0x5D9D9A;
        s.Lathe(0x36333A,22,.5f,(-80,97,60,-62),(10,124,101,-31),(87,110,99,-21));
        s.Lathe(Scrub,28,.45f,(48,125,131,-6),(54,142,142,-10),(99,148,146,-15),
            (145,126,133,-19),(175,73,88,-17),(180,34,39,-22));
        s.Lathe(0x6CADAA,28,.38f,(44,126,130,-4),(57,138,139,-6),(64,139,141,-8));
        // The top seam runs over the bridge of the nose. Four folded cloth
        // panels wrap around the cheeks, with elastic bands behind the ears.
        V Point(float x,int row){
            float k=Abs(x);
            float y=row switch{0=>-20-19*k,1=>-61,2=>-84,3=>-107,_=>-156+53*k*k};
            float depth=row switch{0=>141,1=>152,2=>143,3=>134,_=>92};
            return P((row==4?90:112)*x,y,Lerp(depth,48,k*k));
        }
        for(int i=-6;i<6;i++){
            float a=i/6f,b=(i+1)/6f;
            for(int j=0;j<4;j++){
                V l=Point(a,j),r=Point(b,j);
                s.Quad(cloth,l,r,Point(b,j+1),Point(a,j+1),true);
                s.Stroke(j==0?band:fold,l,r,j==0?3.1f:1.5f);
            }
        }
        for(int d=-1;d<=1;d+=2){
            s.Stroke(band,Point(d,0),P(d*125,1,-9),2.6f);
            s.Stroke(band,Point(d,4),P(d*124,-47,-17),2.6f);
        }
    }

    void BuildAttendant(){
        var s=new Studio();
        s.Lathe(Coat,24,.3f,(-300,209,156,0),(-140,195,135,0),(55,161,123,0),
            (260,188,119,1),(330,178,95,0),(375,129,78,0),(392,66,63,-1));
        s.Lathe(Skin,16,.6f,(375,58,56,0),(430,50,53,0),(511,61,62,0));
        s.Quad(Scrub,P(-67,381,82),P(-50,307,122),P(50,307,122),P(67,381,82),true);
        s.Tri(Scrub,P(-50,307,122),P(0,211,132),P(50,307,122));
        for(int d=-1;d<=1;d+=2){
            s.Ribbon(0xB3CDC6,P(9,0,0),P(d*71,392,28),P(d*68,369,91),
                P(d*55,308,113),P(0,204,132));
            s.Quad(0xD5E3DC,P(60*d,72,122),P(145*d,72,88),P(145*d,80,88),P(60*d,80,122),true);
        }
        // Stitched hospital cross, ID badge, clip and coat buttons.
        V Tag(float u,float h)=>P(-94+u,h,118+.34f*u);
        void Strip(int c,float x0,float x1,float y0,float y1,float z){
            s.Quad(c,Tag(x0,y0)+Z*z,Tag(x1,y0)+Z*z,Tag(x1,y1)+Z*z,Tag(x0,y1)+Z*z,true);
        }
        Strip(Binding,-44,44,132,249,0);Strip(Coat,-39,39,137,243,.002f);
        Strip(Scrub,-28,28,196,213,.004f);Strip(Scrub,-8,8,177,231,.005f);
        Strip(Binding,-29,29,150,157,.004f);Strip(0x859992,-13,13,236,260,.007f);
        for(int i=0;i<5;i++)s.Stone(0xAEC8BE,P(0,166-94*i,i<3?126:144),P(5,5,4));
        chest=s.Finish(transform,"值班白衣");
        standing=Pivot(transform,"医护长裤",V.zero);
        seated=Pivot(transform,"坐姿",V.zero);folded=Pivot(transform,"俯身",V.zero);
        BuildHead();
        for(int j=0;j<2;j++){
            int d=j*2-1;
            s=new Studio();
            s.Lathe(Coat,14,.42f,(-318,55,52,0),(-211,61,59,0),(-42,73,71,0),(13,66,65,0),(56,36,36,0));
            upper[j]=s.Finish(transform,"白衣上袖");
            s=new Studio();
            s.Lathe(Coat,14,.42f,(-237,35,34,0),(-191,46,45,0),(-66,52,54,0),(0,57,56,0),(34,35,36,0));
            s.Lathe(Glove,14,.45f,(-263,27,24,0),(-231,34,32,0),(-203,46,45,0),(-186,47,46,0));
            lower[j]=s.Finish(transform,"白衣手套袖口");
            wrists[j]=Hand(transform,d,false,Glove);
            pinches[j]=Pivot(transform,"指尖",V.zero);sheets[j]=Pivot(transform,"夹页",V.zero);
            shoes[j]=Shoe(transform);
            s=new Studio();
            s.Lathe(Binding,14,.3f,(-808,73,69,0),(-461,76,78,0),(-153,77,71,0),(0,76,78,0));
            s.Finish(standing,"深青长裤",P(d*77,911,0));
        }
    }
    public static void PatientView(Transform parent,float z){
        // A raised coverlet and the doctor's own wrist anchor the reverse view.
        var s=new Studio();
        s.Stone(0x92B6AE,P(0,20,0),P(820,168,385),26,12);
        s.Stone(0x96BDB5,P(473,25,0),P(369,151,303),16,8);
        s.Finish(parent,"病床被单",new V(-7.046f,.934f,z));
        var arm=Pivot(parent,"0712 右腕",new V(-7.208f,1.084f,z-.34f));
        s=new Studio();
        s.Lathe(Skin,15,.56f,(-301,49,45,0),(-200,41,42,0),(-65,32,29,0),(2,25,21,0));
        s.Lathe(0x659596,16,.41f,(-670,86,86,0),(-414,70,67,0),(-317,65,62,0),(-283,55,56,0),(-263,60,62,0),(-184,48,45,0));
        s.Lathe(0x406C72,16,.4f,(-225,55,51,0),(-191,53,49,0));
        s.Lathe(0xF5ECCA,18,.41f,(-114,39,39,0),(-54,36,36,0));
        s.Lathe(0xC8743D,18,.44f,(-105,40,40,0),(-94,40,40,0));
        s.Finish(arm,"病人腕带");
        Hand(arm,1,false);
        arm.localRotation=Q.LookRotation(-Y,X);
    }
}
