using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

public partial class RainGame {
    const string ExitNote="05:12，我在出口刷了腕带。三个病人都是阴性。阳性的是我。";
    IEnumerator CheckOut(){
        if(log.treated!=7)throw new System.InvalidOperationException("Unfinished patient on the night shift");
        // The doctor can feel unwell on the walk back. Only the reader at
        // the clean-zone door can return a result and lock down the ward.
        var scan=StartCoroutine(Go("exitScan","回到出口，在亮黄灯的「离区复检」机上刷腕带","贴上手腕",1.05f,1.65f));
        yield return Talk("n730",thought:true);
        yield return Sec(1.3f);
        distress=.37f;if(roaming)yield return Talk("n731",thought:true);
        yield return scan;
        BeginReview("outgoing");
        Sfx("switch",.42f);
        yield return Shot("06_ExitScan");
        yield return Sec(1.26f);
        W.LockExit();distress=.72f;Sfx("deny",1);
        LogCheck("WRIST POSITIVE");
        yield return Sec(.32f);
        Sfx("lock",.88f);Sfx("buzz",.75f);
        LogCheck("WARD LOCKDOWN");
        Note(ExitNote);
        yield return WardEscape();
    }

    // The two records share a phrase, but the doctors reached opposite decisions.
    void DrawFolder(){
        if(!stationery)MakeStock();
        Fill("030D12",.94f);
        Box(new Rect(326,60,971,572),"000104",.78f);
        Box(new Rect(307,45,984,567),"E7DDC7",1,stationery);
        Box(new Rect(307,45,984,7),"326868");
        Txt(new Rect(377,76,560,56),"隔离层　干预复检单",34,printer,Left,true);
        Txt(new Rect(947,82,271,46),"本班医师　0712",22,pencil,Right,true);
        Line(377,146,841,printer,.5f);
        Txt(new Rect(377,165,350,56),"患者　017",27,printer,Left,true);
        Txt(new Rect(724,165,494,56),"记忆完整　　复检阴性",27,"265B58",Right,true);
        Txt(new Rect(377,226,856,48),"判定依据　　阴性对照影像　031 号 · 初诊",23,printer);
        Box(new Rect(346,316,959,341),"000104",.7f);
        Box(new Rect(334,301,961,343),"F2E1BE",1,stationery);
        Box(new Rect(334,301,9,343),"A47D51");
        Txt(new Rect(394,323,542,57),"附页　　031 号初诊病历摘录",27,printer,Left,true);
        Txt(new Rect(950,324,271,54),"2031 年 1 月 4 日",22,pencil,Right);
        Line(394,391,828,vermilion,.55f);
        Txt(new Rect(394,407,838,54),"能认出妻子。询及两人相识的经过，复述无误。",26,printer);
        Txt(new Rect(394,466,838,54),"自述见到妻子时，心里一点感觉也没有。",26,printer);
        Txt(new Rect(394,550,837,53),"医嘱　　病情未见好转，继续住院治疗。",27,vermilion,Left,true);
        if(panelAge<=0)return;
        if(Turn(new Rect(468,745,664,70),"E    收起复检单",true,PaperReady)||NextLeaf)dismissed=true;
    }

    IEnumerator BlackCall(){
        Free(false);dark=1;CutAudio();frozen=true;
        yield return Sec(3.8f);
        yield return Talk("n810");yield return Sec(4.5f);
        yield return Talk("n811");yield return Sec(4);
        frozen=false;
    }
    IEnumerator Custody(){
        // Return to the terminal that printed the last patient record.
        yield return Place("Repository",true);
        Spawn(v(.75f,0,7.8f),194,5);Free(false);yield return Reveal();
        yield return Go("history","用档案台的内线接通隔离层","呼叫 017 号病房",.56f,2.62f);
        Sfx("switch");
        if(log.kept){
            Sfx("lid",.46f);yield return Say(203);
            Note("我又听见她说，病房里晚上有点冷。");
            yield return Sec(.68f);
        }
        yield return Say(820);
        yield return Fade(1,.68f);
        // The internal line picks up the camera on the outside of the window.
        yield return Place("Ward",true,false,6);Patient(17,"numb");
        Frame(WindowEye(17,39),she.Face.position-Up*.105f,39);
        PatchCall(17);titleText="";letters=1;
        yield return Fade(0,.74f);yield return Shot("08_Line");yield return Sec(1.1f);
        yield return Fade(1,.83f);yield return BlackCall();
        yield return Place("Repository",true);Sfx("deny",.95f);
        yield return Say(821);Sfx("lock",.88f);
        yield return Detain();
        yield return Bedside();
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
