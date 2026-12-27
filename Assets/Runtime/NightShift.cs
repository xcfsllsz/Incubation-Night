using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class RainGame {
    bool scanning;
    float scanAge,alarmFlash;
    string reel="";
    V lastFeet;
    bool redBeam=>scanning&&scanAge>=4.15f;
    IEnumerator Talk(string id){
        Cue cue=script[id];speaker=cue.role;subtitle=cue.text;
        float len=dialogue.ContainsKey(id)?PlaySpeech(id):0;
        if(len==0)LogCheck("MISSING "+id);
        if(she && she.gameObject.activeInHierarchy && (cue.role=="003"||cue.role=="009"||cue.role=="017"||cue.role=="样本 B")&&!frozen)
            she.SpeakVoice(speech,len);
        float wait=Max(1.68f,subtitle.Length*.212f+.62f,len+.19f);
        if(frozen&&autoTest&&!soundCheck)yield return Shot(id=="n810"?"08_Call":"08_Reply");
        for(float t=0;t<wait||IsSpeaking;t+=Time.deltaTime){
            yield return null;
            if(!paused&&!frozen&&!autoTest&&t>.53f&&KeyDown(Key.Space))break;
        }
        subtitle=speaker="";StopSpeech();if(!frozen)yield return Sec(.29f);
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
    IEnumerator CloseUp(int id,float sec=.68f,float fov=36){
        V p=id==17?v(1.08f,1.5f,12.11f):v(id==9?3.7f:-3.7f,1.56f,4.67f);
        yield return Dolly(p,she.Face.position-Up*.10f,id==17?fov-8:fov,sec);
    }
    IEnumerator Corridor(V feet,float facing,int patient=0,string face="calm",bool card=true,int render=-1){
        yield return Place("Ward",chapter!=8,false,render);
        if(chapter>2){W.Item("recorder").gameObject.SetActive(false);W.Item("pad").gameObject.SetActive(false);}
        if(patient>0)Patient(patient,face);
        Spawn(feet,facing);Free(false);yield return Reveal(card);
    }
    IEnumerator Dispatch(){
        yield return Place("Causeway",true);
        Frame(Ring.Point(3,-1)+Up*1.55f,Ring.Point(26)+Up*2,60);
        yield return Reveal();yield return Shot("01_Rain");yield return Say(101,102);
        Spawn(Ring.Point(3,-1),7);Notice("W A S D  移动    鼠标转向    Shift  跑步    右键  细看    空格  略过对白",7);
        yield return Go("dispenser","在连廊右侧领取夜班调令","取出调令",.6f,2.62f);
        Sfx("paper");yield return Page("order");Note("我从北环调到这里。调度室驳回了我的回避申请，限我六点前完成三例干预。");Notice("按 Tab 可翻看随记和已读的信件。",5);
        yield return Say(103);
        yield return Go("gate","穿过连廊，前往第七环区传染病医院","刷卡入院",.72f,2.75f);
        Sfx("slide");yield return Fade(1,.74f);
        yield return Corridor(v(-.21f,0,-1.42f),8,0,"",false);
        yield return Shot("01_Ward");
        yield return Go("entryScan","入口旁进行职工检测","贴上手腕",1.05f,2.4f);
        yield return OnDuty();
        yield return Say(105);
        yield return Go("station","到护士站查收交班记录","取走病区钥匙",.43f,2.5f);
        yield return Page("roster");Note("夜里 01:40，停用的病房响了铃。003 一直要求开门。");
        Sfx("knock",.78f);yield return Say(106);Sfx("ding",.84f);
        yield return Go("bell","沿走廊向里，查看一直亮着的呼叫铃","切断呼叫",.5f,2.45f);
        Sfx("switch");yield return Say(107);
        yield return FocusOn(Loc("recorder"),43);yield return Say(108);
    }
    IEnumerator TwoTapes(){
        yield return Corridor(v(-1.32f,0,8.45f),-42,3,"grief");
        yield return Go("recorder","到停用病房里找声音的来源","掀开床垫",.8f,2.46f);
        var pad=W.Item("pad");
        Sfx("slide",.39f);
        yield return Slide(pad,pad.position,pad.position+Up*.31f+V.left*.53f,.73f,.08f);
        pad.gameObject.SetActive(false);
        yield return Dolly(v(-4.67f,1.59f,11.38f),Loc("recorder")+Up*.045f,36,.86f);yield return Shot("02_Recorder");
        Sfx("lid");yield return Say(201);yield return Page("tape");
        Sfx("switch");yield return Say(202,203);Sfx("switch");
        W.Item("recorder").gameObject.SetActive(false);
        yield return Back();yield return Go("p3","把录音机带回 003 床边","询问录音的来历",0,2.33f);
        yield return CloseUp(3);yield return Say(204,207);yield return Sec(1);yield return Say(208,211);
        Note("003 的病源已确认。反复播放死者生前的一段录音。");
        Note("003 要求保留录音。与治疗无关，不作答复。");
        yield return Back();yield return Go("unit3","在床头仪器上播放第二段录音","播放  /  B 面",.52f,2.52f);
        Sfx("switch");yield return CloseUp(3);yield return Say(212,214);
        she.Emotion("smile");yield return Sec(.78f);yield return Shot("02_Smile");yield return Say(215,217);
        Note("第二段录音同样能诱发反应。两段均可用于复检。");
        yield return Clinic("trace3");yield return Clinic("cure3");RegisterTreatment(3);
        she.Emotion("numb");yield return Sec(1.3f);yield return Say(218);
        yield return Back();yield return Go("unit3","复检 003，按原顺序再次放音","播放原带",.6f,2.55f);
        Sfx("switch");yield return CloseUp(3,.6f,31);yield return Say(202);yield return Sec(.64f);
        Sfx("switch");yield return Say(212,217);yield return Shot("02_After");yield return Sec(1.4f);
        yield return Say(219,222);yield return Sec(.85f);yield return Say(223,224);
        yield return Sec(.9f);yield return Say(225);
        Note("003 复检阴性。事实复述无误。个人物品转回收处。");
        Sfx("buzz",.65f);yield return Sec(.3f);
    }
    void PatrolTick(){
        if(!scanning||!roaming)return;
        bool was=redBeam;scanAge=Repeat(scanAge+Time.deltaTime,6.9f);
        if(!was&&redBeam){
            Sfx("buzz",.38f);lastFeet=body.position;
            if(autoTest&&!shotTarget)StartCoroutine(Shot("03_Scan"));
        }
        W.scan=redBeam?1:0;
        alarmFlash=Max(0,alarmFlash-Time.deltaTime);
        if(redBeam&&Dist(lastFeet,body.position)>.37f){
            lastFeet=body.position;
            if(alarmFlash<=0){
                Sfx("deny",.57f);alarmFlash=1.1f;errors++;
                Notice("巡检发现移动，门禁复位。红光熄灭后再走。",2.6f);
                Spawn(v(.12f,0,-.26f),4);lastFeet=body.position;scanAge=0;
            }
        }
        distress=alarmFlash>0?.87f:redBeam?.54f:.24f;
    }
    void NightHud(){
        PursuitHud();
        if(mark=="back")DrawImprint();
        if(scanning){
            if(redBeam||alarmFlash>0)Fill("BA170E",alarmFlash>0?.39f:.22f);
            float rest=redBeam?6.9f-scanAge:4.15f-scanAge;
            string c=redBeam||rest<1?Red:Mint;
            Box(new Rect(590,126,420,56),"071921",.9f);
            Txt(new Rect(590,125,420,52),(redBeam?"停 步     /     扫描中    ":"通 行     /     下次扫描    ")+rest.ToString("0.0")+" s",23,c,Mid);
            Box(new Rect(590,179,420*rest/(redBeam?2.75f:4.15f),4),c);
        }
        if(film){
            Fill("876B40",.078f);
            for(int i=48;i<855;i+=6)Box(new Rect(0,i,1600,1),"00182A",.093f);
            Box(new Rect(70,80,522,65),"0F1718",.77f);
            Txt(new Rect(91,80,497,65),"B  /  31     •     "+reel,23,Milk);
            Txt(new Rect(1140,80,380,65),"医研所   16 mm    ▷",20,Milk,Right);
        }
    }
    IEnumerator Outage(){
        yield return Corridor(v(.12f,0,-.26f),4);
        yield return Say(301,302);
        scanning=true;scanAge=3.01f;lastFeet=body.position;
        yield return Shot("03_Alarm");
        yield return Go("power","红灯停步，去走廊右侧接通应急电源","打开配电柜",.35f,2.3f);
        scanning=false;StopPressure();yield return Clinic("fuse");Sfx("switch");
        var p=body.position;p.y=0;yield return Fade(1,.42f);yield return Corridor(p,304,0,"",false,2);
        Patient(9,"panic");she.transform.SetPositionAndRotation(v(-7.37f,0,9.62f),Quaternion.Euler(0,122,0));
        Footfall(1,true,.61f,-.81f);yield return Say(303,304);
        yield return Go("drawer","循声进入停用病房，找到 009","拉住最后一只抽屉",.75f,2.38f);
        Sfx("slide");yield return Fade(1,.36f);
        Frame(v(-6.05f,1.56f,8.92f),she.Face.position-Up*.097f,44);
        yield return Fade(0,.52f);she.Emotion("calm");yield return Say(305,308);
        Sfx("paper");yield return Page("receipts");yield return Say(309,313);
        she.Emotion("smile");yield return Say(314);yield return Shot("03_Teacher");yield return Say(317);she.Emotion("calm");
        Note("009 昨天才得知有人为她交了八年学费。两人从没见过。");
        yield return Fade(1,.78f);she.transform.SetPositionAndRotation(W.P("feet9"),Quaternion.Euler(0,-90,0));
        Spawn(v(-2.99f,0,9.62f),140);Free(false);yield return Fade(0,.75f);
        yield return Go("unit9","回到 009 病房，分别测试两份凭证","接入读卡器",.58f,2.55f);
        yield return Clinic("trace9");Sfx("ding");yield return Say(315);
        Note("009 号确诊。反应时面带笑容，仍按阳性处理。");
        yield return Go("p9","向 009 确认她本人的意愿","征询患者意愿",0,2.49f);
        yield return CloseUp(9);yield return Say(501,502);yield return Back();
        yield return Go("unit9","完成 009 要求的干预","开启干预仪",.62f,2.5f);
        yield return Clinic("cure9");RegisterTreatment(9);she.Emotion("numb");
        yield return CloseUp(9);yield return Say(503);yield return Sec(1.1f);
        Note("009 复检阴性。具备复工条件，转出。");
    }
}
