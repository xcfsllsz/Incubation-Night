using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class RainGame {
    IEnumerator Standards(){
        if(!resumeArchive){
            yield return Pursuit();
            if(SaveStory){
                PlayerPrefs.SetString("custody4.inStacks",JsonUtility.ToJson(log));
                PlayerPrefs.SetInt("custody4.escapeDone",1);PlayerPrefs.Save();
            }
        }
        resumeArchive=false;
        yield return Place("Repository",true);Spawn(V.zero,0,-5);Free(false);
        Sfx("lock");distress=.84f;
        yield return Reveal(false);yield return Sec(.65f);yield return Reflect(740);
        yield return Shot("07_Archive");StopPressure();
        Sfx("slide",.5f);
        yield return Go("history","看看前面出纸口的文件","查看复印件",.32f,2.45f);
        var report=room.vault.ReportCenter;
        yield return Dolly(report+v(-.30f,.38f,-.78f),report,36,.62f);
        if(autoTest)StartCoroutine(Shot("07_Tray"));
        yield return Say(741);
        Sfx("paper");yield return Page("found31",746,316,718);
        AddCopy("preaccess");AddCopy("review");
        Note("017 的复检单附着一页旧病历。同样是复述无误，我写的是干预有效，当年的医生却让病人继续住院。");
        yield return Back();
        yield return AccessArchive();
        log.admitted=true;CloseReview();
        yield return Fade(1,.88f);
        yield return Place("Ward",true,false,42);Patient(2,"numb");
        film=true;letters=1;reel="2031 年 1 月 4 日    初诊";
        V bay=V.forward*Ward.Offset(3);
        Frame(bay+v(-3.75f,1.6f,4.53f),she.Face.position-Up*.1f,32);
        yield return Reveal(false);yield return Say(404,410);
        yield return Sec(1.15f);yield return Shot("07_Before");yield return Say(411,413);
        yield return Fade(1,.5f);Sfx("switch");reel="2031 年 4 月 4 日    复诊";
        she.Emotion("calm");
        Frame(bay+v(-3.13f,1.52f,3.88f),she.Face.position-Up*.33f,43);
        yield return Fade(0,.65f);yield return Say(414,416);
        she.Emotion("panic");Sfx("slide",.33f);
        yield return Say(417);she.Pose("walk");
        V start=she.transform.position,dest=bay+v(-2.32f,0,2.96f),camera=bay+v(-3.15f,1.56f,4.84f);
        she.transform.rotation=Quaternion.LookRotation(dest-start);
        bool step=false;
        for(float t=0;t<1.94f;t+=Time.deltaTime){
            float q=SmoothStep(0,1,t/1.94f);
            she.transform.position=V.Lerp(start,dest,q);Frame(camera,she.transform.position+Up*1.27f,52);
            bool side=FloorToInt(t/.36f)%2==1;
            if(step!=side)Footfall(1,true,.37f,.27f);step=side;yield return null;
        }
        she.Pose("stand");yield return Shot("07_After");
        yield return Fade(1,.35f);reel="录音仍在继续";yield return Say(418);yield return Sec(1);
        yield return Say(419);yield return Sec(1.5f);film=false;yield return Say(726);
        yield return Place("Repository",true);Spawn(v(-3.18f,0,7.09f),38);Free(false);
        yield return Reveal(false);
        yield return WalkTo("verify","把送伞那段复诊片拿到尽头的检测仪","按本院现行标准复测",.62f,2.6f,743);
        Sfx("switch");yield return Say(420);
        // Keep the historical correspondence available without forcing a detour.
        AddCopy("past1");AddCopy("past2");AddCopy("past3");
        Sfx("paper");yield return Page("past4");
        Note("他追出去给妻子送伞。旧病历上写着恢复健康。我用今天的仪器测了一遍，阳性。");
        Notice("旧病历附信已收进随记，按 Tab 可查阅",4.5f);
        pianoLevel=0;
        yield return Reflect(421,744);
        yield return Sec(.6f);
        yield return WalkTo("history","查查合同到期那天，017 是几点走的","调出 017 的签退记录",.45f,2.6f,745);
        Sfx("paper");BeginReview("signout");
        yield return Sec(1.1f);
        CloseReview();
        readingSignOut=true;
        if(autoTest)StartCoroutine(Shot("07_SignOut"));
        yield return Reflect(112,113,727);
        readingSignOut=false;
        Sfx("paper",.45f);yield return Page("imprint");
        yield return Fade(1,.26f);Sfx("paper");mark="back";dark=0;
        for(int i=0;i<pencilIds.Length;i++){
            if(i==pencilIds.Length-1)yield return Sec(.85f);
            revealedWords=i+1;
            yield return Talk(pencilIds[i]);
        }
        yield return Shot("07_Pencil");
        if(!log.copies.Contains("reverse"))log.copies.Add("reverse");
        yield return Sec(2.4f);
        yield return Fade(1,.74f);mark="";
        Note("她在门口等了十一分钟。我替她签了退。");
    }
    const string DrawingNote="十七天前，她从床底翻出一张我小时候画的画。那天她的腕带亮了红灯。";
    const string KnockNote="敲两下，回来一声。每次打雷，她都坐在门外的走廊上。";
    IEnumerator Match(){
        yield return Corridor(v(.17f,0,Ward.Offset(3)+1.2f),10,9,"numb");
        yield return Go("locker","走廊左侧的回收柜响了","核对待销毁物品",.55f,2.52f);
        yield return Page("locker");Note(log.kept?"003 的转录副本已登记为复核留样。":"我同意销毁 003 的转录副本。");
        Patient(17);yield return Go("glass","沿窗边长廊走到尽头，在右侧 017 观察窗接诊","接通 017 的对讲机",.4f,2.57f);
        yield return CloseUp(17);yield return Say(504,505);
        yield return Sec(.62f);
        if(autoTest)StartCoroutine(Shot("04_Recognition"));
        yield return Say(506);
        yield return Sec(.56f);yield return Say(513);yield return Say(507);
        yield return Say(514);she.Emotion("grief");
        if(autoTest)StartCoroutine(Shot("04_OldDrawing"));
        yield return Say(515);
        yield return EndCall();StopPressure();
        yield return Say(508);
        yield return Go("station","回护士站核对旧监护卡，查看能否换人接诊","将调令与旧卡叠合",.48f,2.5f);
        yield return Page("match");yield return Reflect(509,510,511);
        Note("017 照顾了我七年。我记得她走那天，在门口站了好一会儿。");
        yield return Say(512);
        Note(DrawingNote);
        yield return Go("exitScan","回到 26–08，找出她提到的那张画","刷临时外出证",.51f,2.5f);
    }
    IEnumerator BeatOnWall(string action){
        task=action;
        for(int i=0;i<2;i++){
            prompt="E    敲一下      "+i+"  /  2";float t=0;
            do {yield return null;if(!paused)t+=Time.deltaTime;}while(paused||!(autoTest?t>.58f:press));
            blockInput=true;
            if(chapter==6&&!reduced){
                // Stop the knuckles at the pane. The glass stays between both hands.
                Arm(0,0,0,12,1.06f);
                var touch=v(Ward.PaneX-.146f,1.30f,Ward.WindowZ(17)-.21f);
                var ready=touch-V.right*.128f-Up*.069f;
                yield return Slide(hand,ready,touch,.115f);
                Sfx("knock",.59f);
                if(i==0)yield return Shot("06_Knock");
                yield return Slide(hand,touch,ready,.18f);Release();
            }else{
                Sfx("knock",.55f);
                if(!reduced){Arm(.17f,-.21f,.35f,15,.58f);yield return Sec(.13f);Release();}
            }
        }
        task=prompt="";yield return Sec(1.36f);
    }
    IEnumerator ReturnHome(){
        yield return Place("Residence",true,false,7);H.Snap("childDoor",true);H.Snap("roomDoor",true);
        Spawn(v(3.77f,0,-4.41f),321,2);Free(false);yield return Reveal();yield return Reflect(601);yield return Shot("05_Home");
        yield return Keepsakes();
        yield return WallMemory();
    }
    IEnumerator Keepsakes(){
        yield return Go("tin","去儿童房，在床下找那张画","拉出铁盒",1.45f,2.4f);
        H.Open("tin",true);Sfx("lid");Arm(-.12f,-.195f,.33f,-26,.65f);
        yield return Dolly(v(-3.91f,.73f,1.09f),v(-4.71f,.23f,1.4f),46,1.6f);
        Release();yield return Shot("05_Tin");
        var picture=H.Item("childDrawing");
        V center=H.P("tin")+v(-.14f,.12f,0);
        yield return Dolly(center+v(.37f,.61f,0),center,38,.82f);
        if(autoTest)StartCoroutine(Shot("05_Keepsakes"));
        yield return Reflect(602);
        Sfx("paper",.46f);
        picture.gameObject.SetActive(false);
        inspectCuff=false;
        yield return Page("keepsake");
        Note("铁盒里，画就放在红外套上。画里我穿着它，一只手拿风车，一只手牵着她。");
        if(inspectCuff){
            V cuff=H.P("mendedCuff");
            yield return Dolly(cuff+v(.17f,.26f,-.044f),cuff,37,.82f);
            yield return Reflect(617,619);
            Note("袖口还留着拆线的小孔。发了新外套，她还是把这件的袖子放长了。");
        }
        Sfx("paper",.35f);yield return Back();
    }
    IEnumerator WallMemory(){
        // The doctor has to examine the marks before the memory starts.
        yield return Go("wax","看看儿童房门边的墙，那里有两道圆痕","俯身查看敲痕",.48f,2.24f);
        yield return Dolly(v(-2.35f,1.1f,.26f),H.P("wax")+Up*.068f,42,.74f);
        Notice("离门框半米，离地不到一米。两道圆痕。",3.2f);
        yield return Shot("05_Marks");yield return Sec(2.6f);
        yield return Fade(1,.62f);yield return Place("Residence",true,false,1);
        H.Snap("childDoor",false);Frame(v(-6,.99f,.29f),v(-6,1.29f,2.55f),52);
        Woman(v(-6,0,2.55f),180,"watch",lens);letters=1;
        titleText="七岁那年，打雷的夜里";yield return Reveal(false);yield return Sec(1.5f);titleText="";
        yield return Say(606);yield return Shot("05_Bed");
        yield return Fade(1,.59f);she.gameObject.SetActive(false);Sfx("lock");
        fromBed=true;Spawn(v(-4.16f,0,1.23f),109,6);Free(false);
        yield return Fade(0,.55f);
        yield return WalkTo("wax","走到门边，在以前敲过的地方试一试","贴近隔墙",.35f,1.95f,607);
        yield return Dolly(v(-2.3f,1.05f,.24f),H.P("wax")+Up*.05f,46,.73f);yield return Shot("05_Knock");
        yield return BeatOnWall("像小时候一样，敲两下墙");Sfx("knock",.29f);yield return Sec(1.22f);yield return Reflect(608);fromBed=false;
        yield return Fade(1,.65f);yield return Place("Residence",true,false,7);
        H.Snap("childDoor",true);Spawn(v(-4.23f,0,1.3f),84);Free(false);
        H.Snap("tin",true);H.Item("childDrawing").gameObject.SetActive(false);yield return Reveal(false);
        yield return Seek("绕到门外，找出敲击声传来的位置",Spot("reply","挪开椅子查看墙面",.55f,2.28f),Spot("pipe","试着敲一敲水管",.43f,2.4f));
        if(used=="pipe"){
            Sfx("lid",.34f);yield return Sec(.83f);
            Notice("管子穿过了另一间卧室。离门框也太远了。",4);
            yield return Go("reply","找离儿童房门框半米的那一段墙","挪开椅子查看墙面",.55f,2.28f);
        }
        yield return Dolly(v(-.543f,1.31f,-.239f),v(-1.39f,.884f,.31f),48,.79f);
        var chair=H.Item("dutySeat");
        V seat=chair.position;
        Sfx("slide",.37f);
        yield return Slide(chair,seat,seat+v(.16f,0,-.88f),1.12f,.025f);
        yield return Dolly(v(-.66f,1.077f,.365f),H.P("reply")+Up*.022f,42,.84f);
        Notice("同样的高度。墙的这一面只有一道圆痕。",3.8f);
        yield return Shot("05_Chair");yield return Sec(2.44f);
        yield return Reflect(609);yield return Fade(1,.51f);
        chair.position=seat;H.Snap("childDoor",false);Woman(v(-.94f,0,.25f),84,"sit");
        Frame(v(1.22f,1.11f,2.94f),v(-.93f,1.04f,.41f),48);
        letters=1;yield return Fade(0,.94f);yield return Reflect(610,618);
        yield return Fade(1,.88f);Sfx("paper");letters=0;she.gameObject.SetActive(false);
        Note(KnockNote);
    }
    IEnumerator Intervene(){
        yield return Corridor(v(-.21f,0,Ward.Offset(0)+3.47f),10,17,"grief");
        yield return Go("glass","回到 017 观察窗，把画贴在玻璃外侧","接通对讲，展开画纸",.66f,2.36f);
        yield return CloseUp(17);
        var sheet=W.EvidenceDrawing(drawing);V rest=sheet.position;
        Sfx("paper");yield return Slide(sheet,rest-Up*.52f,rest,.66f);
        yield return Shot("06_Drawing");yield return Say(701);
        yield return Sec(.75f);yield return Say(704);
        yield return Sec(.55f);yield return Say(734,735);
        yield return Sec(.8f);
        if(autoTest)StartCoroutine(Shot("06_Offer"));
        yield return Say(736);yield return Sec(.65f);
        yield return Say(707);she.Emotion("calm");yield return Sec(.92f);yield return Say(708);
        Sfx("paper",.28f);yield return Slide(sheet,rest,rest-Up*.53f,.48f);Destroy(sheet.gameObject);
        yield return EndCall();
        yield return Go("unit17","在玻璃外的分机接入三份记录","启动远程干预",.88f,2.44f);
        yield return Clinic("trace17");yield return Clinic("cure17");
        RegisterTreatment(17);she.Emotion("numb");
        yield return CloseUp(17);yield return Say(711);yield return Sec(1.2f);
        yield return Say(801,803);yield return Shot("06_Thanks");
        yield return Say(813,814);
        yield return Sec(1.6f);
        yield return Dolly(v(1.41f,1.524f,Ward.WindowZ(17)),she.Face.position-Up*.147f,55,.8f);
        yield return BeatOnWall("像小时候那样，在玻璃上敲两下");
        yield return Sec(2.15f);yield return EndCall();
        Note("我敲了两下。她一直在等我说话。");
        Sfx("ding");yield return Say(712);
        yield return CheckOut();
    }
}
