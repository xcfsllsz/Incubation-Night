using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class RainGame {
    string reel="";
    IEnumerator Talk(string id,bool thought=false){
        Cue cue=script[id];speaker=thought?"我 · 心声":cue.role;subtitle=cue.text;
        V start=autoTest&&thought?body.position:V.zero;
        if(autoTest&&thought&&(!roaming||!freeLook||!motor.enabled||panel!=""||popup!="")){
            LogCheck("BREACH IMMOBILE "+id);FinishTest(3);yield break;
        }
        float len=dialogue.ContainsKey(id)?PlaySpeech(id):0;
        if(len==0)LogCheck("MISSING "+id);
        if(she && she.gameObject.activeInHierarchy && (cue.role=="003"||cue.role=="009"||cue.role=="017"||cue.role=="样本 B")&&!frozen)
            she.SpeakVoice(speech,len);
        float wait=Max(1.68f,subtitle.Length*.212f+.62f,len+.19f);
        if(frozen&&autoTest&&!soundCheck)yield return Shot(id=="n810"?"08_Call":"08_Reply");
        for(float t=0;t<wait||IsSpeaking;t+=Time.deltaTime){
            yield return null;
            if(thought&&!roaming)break; // A new interaction takes over the audio channel.
            if(!paused&&!frozen&&!autoTest&&t>.53f&&KeyDown(Key.Space))break;
        }
        if(autoTest&&thought)TraceRehearsal($"THOUGHT {id} moved={Dist(start,body.position):F2}");
        subtitle=speaker="";StopSpeech();if(!frozen&&(!thought||roaming))yield return Sec(.29f);
    }
    // A close-up remains framed until the player takes control. Never move
    // the character behind a modal page or while an intercom call is live.
    IEnumerator Reflect(params int[] lines){
        Free(true);
        framedThought=readingSignOut||V.Distance(body.position+Up*eyes,lens.position)>.1f;
        foreach(int number in lines){
            if(autoTest&&number==619)StartCoroutine(Shot("05_Sleeve"));
            if(number==618){yield return Shot("05_Sentinel");yield return Sec(1.1f);}
            yield return Talk("n"+number,thought:true);
        }
        Free(false);
    }
    // Put the destination in the world before the first word. Reaching it
    // does nothing by itself. Choosing it ends the remaining inner speech.
    bool walkingThought;
    IEnumerator WalkTo(string id,string taskText,string action,float seconds,float reach,params int[] lines){
        walkingThought=true;
        var arrival=StartCoroutine(Go(id,taskText,action,seconds,reach));
        bool knocked=false;
        foreach(int n in lines){
            if(!roaming)break;
            if(n==126){
                Sfx("knock",.75f);knocked=true;
                yield return Sec(.42f);
                if(!roaming)break;
            }
            if(autoTest){
                string shot=n switch{131=>"01_Contract",126=>"01_Duty",233=>"02_Thought",_=>null};
                if(shot!=null)StartCoroutine(Shot(shot));
            }
            yield return Talk("n"+n,thought:true);
        }
        walkingThought=false;
        yield return arrival;
        if(id=="p3"&&!knocked)Sfx("knock",.75f);
    }
    IEnumerator Say(int first,int last=0){
        for(int i=first;i<=Max(first,last);i++)yield return Talk("n"+i);
    }
    void Patient(int n,string face="calm"){
        if(she)Destroy(she.gameObject);
        she=Guardian.Patient(room.transform,n);
        she.transform.SetPositionAndRotation(W.P("feet"+(n==2?3:n)),Quaternion.Euler(0,n==3||n==2?90:-90,0));
        W.Ground(she.transform);she.Pose("stand",lens);she.Emotion(face);
    }
    int intercomBed;
    void PatchCall(int id){
        if(intercomBed==id)return;
        intercomBed=id;
        if(inWard&&room&&W)W.Patch(id==0?-1:id);
        Sfx("switch",id==0?.24f:.45f);
        LogCheck(id==0?"LINK OFF":"LINK "+id.ToString("000"));
    }
    V WindowEye(int id,float fov){
        // Keep the edge of the pane in frame when changing focal length.
        float back=Clamp(.517f/Tan(fov*Deg2Rad*.5f),1.28f,1.85f);
        return v(Ward.Side(id)*(Ward.PaneX-back),1.535f,Ward.WindowZ(id)+Ward.Side(id)*.079f);
    }
    IEnumerator CloseUp(int id,float sec=.68f,float fov=39){
        PatchCall(id);
        var pos=WindowEye(id,fov);
        yield return Dolly(pos,she.Face.position-Up*.105f,fov,sec);
    }
    IEnumerator EndCall(){
        PatchCall(0);yield return Back();
    }
    void ShowCall(){
        if(intercomBed==0||dark>=1)return;
        // Let the person speaking stay in focus. The small meter follows
        // actual audio on the patient line, not the doctor's microphone.
        bool receiving=speech==intercomSpeech&&speech.clip;
        Box(new Rect(60,58,280,51),"071921",.91f);
        Box(new Rect(60,58,4,51),Mint);
        Txt(new Rect(84,59,211,48),"对讲    "+intercomBed.ToString("000")+"    /    接通",20,Milk);
        for(int i=0;i<5;i++){
            float h=receiving?8+18*Abs(Sin(Time.time*10+i*1.29f)):4;
            Box(new Rect(285+i*7,83-h*.5f,4,h),Mint);
        }
    }
    IEnumerator Corridor(V feet,float facing,int patient=0,string face="calm",bool card=true,int render=-1){
        yield return Place("Ward",chapter!=8,false,render);
        if(chapter>2){W.Item("recorder").gameObject.SetActive(false);W.Item("pad").gameObject.SetActive(false);}
        if(autoTest&&chapter==1){
            if(!W.Sealed()){LogCheck("BREACH WALL");FinishTest(3);yield break;}
            LogCheck($"BARRIER TEST {W.RoomCount} SEALED");
        }
        if(patient>0)Patient(patient,face);
        Spawn(feet,facing);Free(false);yield return Reveal(card);
    }
    const string TransferNote="今晚从北环综合门诊调到隔离层，接手三位病人。早上六点交班。";
    const string RoutineNote="我出生的时候，整座城市就已经能自动运转了。从上学到工作，我的日子一直过得按部就班。";
    IEnumerator Dispatch(){
        yield return Place("Causeway",true);
        Frame(Ring.Point(3,-1)+Up*1.55f,Ring.Point(26)+Up*2,60);
        yield return Reveal();yield return Shot("01_Rain");yield return Say(101,102);
        Spawn(Ring.Point(3,-1),7);Notice("W A S D  移动    鼠标转向    Shift  跑步    右键  细看    空格  略过对白",7);
        yield return Go("dispenser","在连廊右侧领取夜班调令","取出调令",.6f,2.62f);
        Sfx("paper");yield return Page("order");
        Note(TransferNote);
        var gate=StartCoroutine(Go("gate","穿过连廊，前往第七环区传染病医院","刷卡入院",.72f,2.75f));
        yield return Talk("n115",thought:true);
        if(autoTest)StartCoroutine(Shot("01_City"));
        yield return Talk("n116",thought:true);
        yield return Talk("n117",thought:true);
        // Keep the explanation of attachment and the example together on
        // the ward side of the reader, regardless of the player's pace.
        int symptom=122;
        while(symptom<=124&&used!="gate")yield return Talk("n"+symptom++,thought:true);
        yield return gate;
        Free(false);yield return Fade(1,.74f);
        yield return Corridor(v(-.21f,0,-1.42f),8,3,"calm",false);
        yield return Shot("01_Ward");
        if(autoTest)yield return GalleryViews();
        Note(RoutineNote);
        yield return WalkTo("entryScan","入口旁进行职工检测","贴上手腕",1.05f,2.4f,103,121);
        yield return OnDuty();
        yield return Handover();
        Notice("按 Tab 可翻看随记和已读的信件。",5);
        var ward=new System.Collections.Generic.List<int>();
        while(symptom<=124)ward.Add(symptom++);
        ward.AddRange(new[]{127,128,129,130,131,125,126});
        yield return WalkTo("p3","沿走廊去左侧的 003 观察窗，接诊第一位患者","接通 003 对讲",.46f,2.24f,ward.ToArray());
        yield return CloseUp(3);
        if(autoTest)StartCoroutine(Shot("01_Link"));
        yield return Say(209);
        Note("003 睡不着，请我帮他。窗下的分机里有他的录音。");
        yield return EndCall();
    }
    const string CoatNote="她只说过一次冷，他却每隔四分钟就得听一遍。一个人的思想竟然能被另一个人完全占据。";
    IEnumerator Consult003(bool resume){
        // Exercise the chapter restart on the alternate rehearsal; keep the live visit continuous.
        if(resume || (autoTest&&alternate)){
            yield return Corridor(v(-.44f,0,Ward.WindowZ(3)),277,3);
            yield return Shot("02_Resume003");
        }
        else {chapterCard=5.3f;CuePiano(-1);}
        yield return Go("unit3","在 003 窗下的分机查看患者的录音","查看录音记录",.42f,2.52f);
        Sfx("paper");yield return Page("tape");
        yield return CloseUp(3);yield return Say(201);
        Sfx("switch");she.Emotion("grief");yield return Say(202,203);
        yield return Say(204,207);yield return Sec(1);yield return Say(208);
        if(autoTest)StartCoroutine(Shot("02_Spouse"));
        yield return Say(226,228);
        if(autoTest)StartCoroutine(Shot("02_Coat"));
        yield return Say(229);yield return Sec(.55f);
        yield return Say(230);yield return Sec(.8f);yield return Say(210,211);
        Note("003 说她是他的妻子。病区里就有外套，他却一直在想那天没亲手给她送去。");
        // Close the microphone before the doctor's private reaction.
        yield return EndCall();
        Note(CoatNote);
        yield return WalkTo("unit3","在窗下的分机查看 003 听录音时的反应","启动干预",.52f,2.52f,231,232,233);
        yield return Clinic("trace3");yield return Clinic("cure3");RegisterTreatment(3);
        she.Emotion("numb");yield return Sec(1.3f);yield return Say(218);
        yield return CloseUp(3,.6f,36);Sfx("switch");yield return Say(202,203);
        yield return Shot("02_After");yield return Sec(1.4f);
        yield return Say(219,222);yield return Sec(.85f);yield return Say(223,224);
        PatchCall(0);yield return Sec(.9f);yield return Say(225);
        Note("003 复检阴性。今晚他总算能睡个好觉了。转录副本交回收处。");
        yield return Sec(.65f);
    }
    void NightHud(){
        if(readingSignOut&&framedThought)DrawSignOut();
        PursuitHud();if(task=="")ShowCall();
        if(mark=="back")DrawImprint();
        if(film){
            Fill("876B40",.078f);
            for(int i=48;i<855;i+=6)Box(new Rect(0,i,1600,1),"00182A",.093f);
            Box(new Rect(70,80,522,65),"0F1718",.77f);
            Txt(new Rect(91,80,497,65),"B  /  31     •     "+reel,23,Milk);
            Txt(new Rect(1140,80,380,65),"医研所   16 mm    ▷",20,Milk,Right);
        }
    }
    const string TeacherNote="009 昨天备课时才知道，学习机念的是一位病人写给她的信。昨晚失眠，想知道他出院后有没有收到下一期校刊。";
    const string TeacherFollowUp="009 复检阴性。她答应两个学生，明早去看他们的画。";
    IEnumerator ConsultTeacher(){
        // 009 is across the corridor from 003. The patient stays at her window.
        yield return Corridor(v(-.86f,0,Ward.WindowZ(9)-1.07f),69,9);
        Sfx("ding",.52f);
        if(autoTest)StartCoroutine(Shot("03_Window"));
        yield return Go("p9","009 想找一位旧病人，去对面观察窗接诊","接通 009 对讲",.45f,2.36f);
        yield return CloseUp(9);yield return Say(305,308);yield return Say(318);
        if(autoTest)StartCoroutine(Shot("03_Yesterday"));
        yield return Say(319,320);
        yield return EndCall();
        yield return Go("drawer","查看母校昨天送来的画稿，查找写信的人","拉开 009 窗下的读档抽屉",.45f,2.47f);
        Sfx("slide",.42f);yield return FocusOn(Loc("drawer"),42);
        Sfx("paper");yield return Page("receipts");
        yield return CloseUp(9);yield return Say(309,313);
        yield return Say(321);
        she.Emotion("smile");
        if(autoTest)StartCoroutine(Shot("03_Teacher"));
        yield return Say(314);yield return Say(317);she.Emotion("calm");
        Note(TeacherNote);
        yield return EndCall();
        yield return Go("unit9","在窗下的分机比对读者来信和签收回执","接入读卡器",.58f,2.55f);
        yield return Clinic("trace9");Sfx("ding");yield return Say(315);
        Note("009 号确诊。反应时面带笑容，仍按阳性处理。");
        yield return Go("p9","向 009 确认她本人的意愿","接通 009 对讲",.39f,2.38f);
        yield return CloseUp(9);yield return Say(501,502);yield return EndCall();
        yield return Go("unit9","在玻璃外为 009 执行干预","启动远程干预",.62f,2.5f);
        yield return Clinic("cure9");RegisterTreatment(9);she.Emotion("numb");
        yield return CloseUp(9);yield return Say(503);yield return Sec(1.1f);PatchCall(0);
        Note(TeacherFollowUp);
    }
}
