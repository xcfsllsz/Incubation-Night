using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

public partial class RainGame {
    // All three patients must have come off the machine before the
    // doctor's wristband interrupts the same shift. The ward lights latch.
    IEnumerator PositiveAlert(){
        if(log.treated!=7)throw new System.InvalidOperationException("Unfinished patient on the night shift");
        BeginReview("outgoing");
        Sfx("switch",.42f);yield return Sec(1.26f);reviewStep=6;
        W.scan=1;distress=.72f;Sfx("deny",1);
        LogCheck("WRIST POSITIVE");
        yield return Say(809);yield return Shot("06_Positive");
        CloseReview();
        Sfx("buzz",1);Sfx("lock",.88f);yield return Sec(.53f);
        yield return Say(732);yield return Say(733);
        Note("三份复检单都是阴性。警报响的时候，我以为又有病人来了。红灯在我自己手上。");
        yield return Shot("06_Lockdown");
    }

    // The creased filing jacket is the first time 031 becomes a physical object.
    // The face of the card gives dates, never the name or original diagnosis.
    void DrawFolder(){
        if(!stationery)MakeStock();
        Fill("030D12",.93f);
        Box(new Rect(405,154,835,581),"000104",.75f);
        Box(new Rect(381,111,845,572),"B59974",1,stationery);
        Box(new Rect(397,126,817,116),"F0DEBA",1,stationery);
        Box(new Rect(374,71,258,88),"C7A57F",1,stationery);
        Txt(new Rect(400,77,248,59),"内科　　留底",24,"534331",Left,true);
        Box(new Rect(374,148,852,554),"D8B484",1,stationery);
        Box(new Rect(383,159,7,536),"765837",.49f);
        Box(new Rect(413,153,4,543),"805F42",.48f);
        Box(new Rect(423,155,3,543),"FAE4B9",.56f);
        Box(new Rect(502,221,635,344),"664B38",.4f);
        Box(new Rect(497,215,635,344),"F5EBD4",1,stationery);
        Line(540,296,546,vermilion,.74f);
        Txt(new Rect(541,233,520,53),"第七环区传染病医院　　病案室",23,vermilion,Left,true);
        Txt(new Rect(540,309,548,124),"0 3 1",78,printer,Mid,true);
        Line(540,442,546,vermilion,.55f);
        Txt(new Rect(540,455,548,69),"原片两卷，另附历次修订文件",25,printer,Mid,true);
        Box(new Rect(1082,120,38,581),"852C23",.88f,stationery);
        Line(1081,263,40,"D6935B",.8f);
        Box(new Rect(476,550,714,38),"8E3229",1,stationery);
        Box(new Rect(1055,519,93,95),"612720",1,stationery);
        Box(new Rect(1061,525,81,83),"A6372B",1,stationery);
        Txt(new Rect(1060,523,83,84),"封",42,"F6D9AC",Mid,true);
        Txt(new Rect(483,612,626,55),"没有出库日期。这里本来只有十六和四十二。",23,"4B3627",Mid,true);
        if(Turn(new Rect(468,765,664,67),"E    把封条上的编号贴近读卡器",true,PaperReady)||NextLeaf)dismissed=true;
    }

    IEnumerator BlackCall(){
        Free(false);dark=1;CutAudio();frozen=true;
        yield return Sec(3.8f);
        yield return Talk("n810");yield return Sec(4.5f);
        yield return Talk("n811");yield return Sec(4);
        frozen=false;
    }
    IEnumerator Custody(){
        // The first shot is the same desk at which the doctor signed in.
        yield return Place("Repository",true);
        Spawn(v(.75f,0,7.8f),194,5);Free(false);yield return Reveal();
        yield return Go("history","用档案台的内线接通隔离层","呼叫 017 号病房",.56f,2.62f);
        Sfx("switch");
        if(log.kept){
            Sfx("lid",.46f);yield return Say(216,217);
            Note("口袋里的录音机响了。我听完了第二段。");
            yield return Sec(.68f);
        }
        yield return Say(820);
        yield return Fade(1,.83f);yield return BlackCall();
        Soundscape(true);Sfx("deny",.95f);
        yield return Say(821);Sfx("lock",.88f);
        yield return Detain();
        // Return to the applicator at bed 003, now seen from the chair.
        yield return Place("Ward",false,false,8);
        W.Item("recorder").gameObject.SetActive(false);W.Item("pad").gameObject.SetActive(false);
        V unit=W.P("unit3");
        V view=unit+v(1.68f,-.10f,.29f);
        Frame(view,unit+Up*.14f,56);
        yield return Reveal(false);
        Sfx("switch");yield return Say(822);
        yield return Shot("08_Chair");
        yield return Dolly(view-Up*.055f,unit,46,.66f);
        Sfx("lock",.79f);yield return Say(823);
        yield return Sec(.68f);
        // 003's request was refused too. No consent prompt for the fourth case.
        yield return Clinic("cure712");LogCheck("FORCED 0712");
        yield return Fade(1,.7f);
        yield return Sec(1.21f);
        Frame(view,unit,54);
        yield return Fade(0,.9f);
        yield return Say(824);
        yield return ReportPrompt("照原话复述");
        yield return Say(825);yield return Sec(1.45f);
        yield return Say(826);yield return Sec(1.2f);yield return Say(827);
        Sfx("ding",.83f);BeginReview("cleared");reviewStep=6;
        yield return Say(828);yield return Shot("08_Negative");yield return Sec(1.86f);
        LogCheck("WRIST NEGATIVE");CloseReview();
        // The shift starts again. Wait for a familiar reply which never comes.
        yield return Fade(1,.82f);
        Frame(v(-3.03f,1.41f,-1.24f),v(-4.57f,1.29f,-.79f),48);
        yield return Fade(0,1.7f);yield return Shot("08_Return");
        Sfx("knock",.52f);yield return Sec(.47f);Sfx("knock",.52f);yield return Sec(3.5f);
        yield return ReportPrompt("接通下一位患者");
        Sfx("switch",.44f);yield return Say(829);
        yield return Fade(1,.42f);CutAudio();
        LogCheck("ROUTE CURED");yield return Sec(4);
    }
    IEnumerator ReportPrompt(string text){
        prompt="E     "+text;blockInput=true;
        float t=0;
        do{yield return null;if(!paused)t+=Time.deltaTime;}while(paused||t<.35f||!(autoTest?t>.86f:press));
        prompt="";blockInput=true;
    }
    IEnumerator Detain(){
        var unit=Transit.Robot(room.transform);
        unit.SetPositionAndRotation(v(0,0,.32f),Quaternion.identity);
        var red=Node<Light>("收容警示",unit);
        red.type=LightType.Point;red.range=3.8f;red.color=Hex("FF3318");red.intensity=1.4f;
        red.transform.localPosition=v(0,1.57f,.68f);
        var servo=Node<AudioSource>("履带",unit);
        servo.loop=true;servo.clip=sounds["room"];servo.pitch=1.55f;servo.volume=.45f;servo.Play();
        V a=v(.14f,1.56f,4.53f),b=v(.04f,1.44f,4.76f);
        Frame(a,v(0,1.32f,0),62);letters=1;distress=.87f;
        Sfx("slide",.65f);yield return Fade(0,.55f);
        LogCheck("DETENTION");bool captured=false;
        for(float time=0;time<4.35f;time+=Time.deltaTime){
            float t=Clamp01(time/4.35f);
            float k=SmoothStep(0,1,t);
            unit.position=v(0,0,Lerp(.32f,3.39f,k));
            red.intensity=reduced?1.75f:2.12f+.63f*Sin(6*time);
            servo.pitch=1.16f+.65f*Sin(PI*t);
            Frame(V.Lerp(a,b,k),unit.position+Up*Lerp(1.20f,1.55f,k),62-6*k);
            if(!captured&&t>.69f){captured=true;Sfx("buzz",.56f);yield return Shot("08_Capture");}
            yield return null;
        }
        yield return Shot("08_Lens");Sfx("lock",1);yield return Fade(1,.14f);servo.Stop();
        StopPressure();letters=0;yield return Sec(1.55f);
    }
}
