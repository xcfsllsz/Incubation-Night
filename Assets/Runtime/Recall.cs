using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class RainGame {
    IEnumerator Standards(){
        if(!resumeArchive){
            yield return Pursuit();
            if(!autoTest){
                PlayerPrefs.SetString("custody4.inStacks",JsonUtility.ToJson(log));
                PlayerPrefs.SetInt("custody4.escapeDone",1);PlayerPrefs.Save();
            }
        }
        resumeArchive=false;
        yield return Place("Repository",true);Spawn(V.zero,0,-5);Free(false);
        Sfx("lock");distress=.84f;
        yield return Reveal(false);yield return Sec(1.4f);yield return Say(740);yield return Shot("07_Archive");
        StopPressure();
        yield return Go("history","到熟悉的值班台找备用出口","查看夹在钥匙下的便笺",.43f,2.6f);
        Sfx("paper");yield return Page("preaccess");
        yield return Say(316);
        Note("库房的旧柜里多出一张没有号的底联。初诊是一月四日，同一台机器，正好隔了三个月。");
        yield return Go("caseA","核对左侧柜架上的录音","装上第一卷",.46f,2.5f);
        Sfx("switch");yield return Say(402);Note("甲卷里的人往幕布后面冲。");
        yield return Go("caseB","听右侧柜架上的另一卷录音","放映第二卷",.46f,2.5f);
        Sfx("switch");yield return Say(403);Note("丙卷里的老人忘了住址，认得戒指内圈的划痕。");
        yield return Go("verify","在尽头的读卡器辨认没有编号的底联","插入底联和两卷标签",1,2.52f);
        yield return Clinic("calibrate");
        Sfx("slide");yield return Page("found31");yield return Say(741);
        Sfx("deny",.75f);yield return Say(742);
        Note("十六号和四十二号之间，藏着一份我从来没见过的三十一号病历。");
        yield return AccessArchive();
        log.admitted=true;
        CloseReview();Sfx("paper");yield return Page("past1");
        yield return Fade(1,.88f);
        yield return Place("Ward",true,false,42);Patient(2,"numb");
        film=true;letters=1;reel="2031 年 1 月 4 日    初诊";
        Frame(v(-3.75f,1.6f,4.53f),she.Face.position-Up*.1f,32);
        yield return Reveal(false);yield return Say(404,410);
        yield return Sec(1.15f);yield return Shot("07_Before");yield return Say(411,413);
        yield return Fade(1,.5f);Sfx("switch");reel="2031 年 4 月 4 日    复诊";
        she.Emotion("calm");
        Frame(v(-3.13f,1.52f,3.88f),she.Face.position-Up*.33f,43);
        yield return Fade(0,.65f);yield return Say(414,416);
        she.Emotion("panic");Sfx("slide",.33f);
        yield return Say(417);she.Pose("walk");
        V start=she.transform.position,dest=v(-2.32f,0,2.96f),camera=v(-3.15f,1.56f,4.84f);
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
        yield return Place("Repository",true);Spawn(v(.02f,0,9.32f),0);Free(false);
        yield return Reveal(false);Sfx("paper");
        yield return Page("past2");
        yield return Go("caseB","沿着信里提到的拨款记录，找到当年的立法原件","抽出压在底下的公报",.52f,2.6f);
        Sfx("lid");yield return Page("past3");
        yield return Go("verify","用今天的标准复测当年的健康样本","送入四月四日的底片",1.35f,2.6f);
        yield return Say(420);yield return Page("past4");
        Note("旧档的治疗目标是恢复爱。今天，同一份复诊记录被判定为阳性。");
        yield return Say(421);
        yield return Go("history","在值班席重听自己入院时的回答","回放问询记录",.45f,2.6f);
        Sfx("switch");yield return Say(112,113);yield return Sec(1.6f);yield return Say(727);
        Sfx("paper",.45f);yield return Page("imprint");
        yield return Fade(1,.26f);Sfx("paper");mark="back";dark=0;
        for(int id=611;id<=614;id++){
            revealedWords=id-610;
            yield return Say(id);
        }
        yield return Shot("07_Pencil");yield return Sec(.85f);revealedWords=5;yield return Say(705);
        if(!log.copies.Contains("reverse"))log.copies.Add("reverse");
        yield return Fade(1,.5f);mark="";yield return Say(615);
        Note("她在门口等了十一分钟。我替她签了退。");
    }
    IEnumerator Match(){
        yield return Corridor(v(.17f,0,1.2f),10,9,"numb");
        yield return Go("locker","走廊左侧的回收柜响了","核对待销毁物品",.55f,2.52f);
        yield return Page("locker");Note(log.kept?"003 的录音机已登记为复核留样。":"我同意销毁 003 的录音机。");
        Patient(17);yield return Go("glass","隔着观察窗接诊最后一位患者","接通 017 的对讲机",.4f,2.57f);
        yield return CloseUp(17);yield return Say(504,505);
        she.Emotion("panic");distress=.4f;yield return Sec(.62f);yield return Shot("04_Recognition");yield return Say(506,508);
        yield return Back();StopPressure();
        yield return Go("station","回护士站调取既往监护记录","将调令与旧卡叠合",.48f,2.5f);
        yield return Page("match");yield return Say(509,511);
        Note("017 是我的监护员。调度系统优先派遣与患者有旧关系的人。");
        yield return Say(512);yield return Go("exitScan","前往原住址 26–08，收集刺激物","刷临时外出证",.51f,2.5f);
    }
    IEnumerator BeatOnWall(string action){
        task=action;
        for(int i=0;i<2;i++){
            prompt="E    敲一下      "+i+"  /  2";float t=0;
            do {yield return null;if(!paused)t+=Time.deltaTime;}while(paused||!(autoTest?t>.58f:press));
            Sfx("knock",.55f);blockInput=true;
            if(!reduced) {Arm(.17f,-.21f,.35f,15,.58f);yield return Sec(.13f);Release();}
        }
        task=prompt="";yield return Sec(1.36f);
    }
    IEnumerator ReturnHome(){
        yield return Place("Residence",true,false,7);H.Snap("childDoor",true);H.Snap("roomDoor",true);
        Spawn(v(3.77f,0,-4.41f),321,2);Free(false);yield return Reveal();yield return Say(601);yield return Shot("05_Home");
        yield return Go("closet","搜查旧卧室的衣柜","推开柜门",.77f,2.4f);
        H.Open("closet",true);Sfx("slide");
        yield return Fade(1,.19f);
        Frame(v(-4.68f,1.51f,-2.76f),v(-4.70f,1.61f,-4.78f),54);
        yield return Fade(0,.22f);
        yield return Dolly(v(-4.67f,1.47f,-2.94f),v(-4.70f,1.61f,-4.78f),52,.82f);
        yield return Sec(.45f);yield return Shot("05_Wardrobe");yield return Say(602);
        yield return Dolly(v(-4.32f,1.39f,-3.38f),v(-4.68f,1.4f,-4.76f),42,1.4f);
        yield return Say(617);Note("袖子上有两道折痕。我只穿过一个冬天，她还在替我放长。");
        yield return Fade(1,.18f);Frame(body.position+Up*eyes,body.position+Up*eyes+Quaternion.Euler(pitch,yaw,0)*V.forward,zoom);yield return Fade(0,.2f);
        yield return Go("drawer","沿衣柜左侧的墙寻找退件","拉开写字台抽屉",.68f,2.42f);
        H.Open("drawer",true);Sfx("slide");yield return Sec(.74f);
        yield return FocusOn(Loc("drawer"),42);yield return Say(603);
        yield return Page("letter");yield return Say(604,605);
        Note("十七天前，分配中心退还了匿名领用单。她终于知道那条毯子是谁送的。");
        yield return Back();
        yield return Go("tin","到隔壁儿童房，在床下找旧铁盒","拉出铁盒",1.45f,2.4f);
        H.Open("tin",true);Sfx("lid");Arm(-.12f,-.195f,.33f,-26,.65f);
        yield return Dolly(v(-3.91f,.73f,1.09f),v(-4.71f,.18f,1.4f),46,1.6f);Release();yield return Shot("05_Tin");
        yield return Fade(1,.39f);yield return Place("Residence",true,false,3);
        H.Snap("childDoor",true);Frame(v(-1.69f,.82f,1.36f),v(.47f,.65f,1.46f),38);
        Woman(v(.47f,0,1.55f),158,"kneel");letters=.5f;
        titleText="十七天前    /    住宅安防记录";yield return Reveal(false);yield return Sec(1.4f);titleText="";
        Sfx("tear",.69f);yield return Sec(.81f);yield return Shot("05_Torn");
        she.Pose("turn",lens);distress=.72f;yield return Say(616);
        yield return Fade(1,.23f);StopPressure();Sfx("paper");dark=0;yield return Page("pieces");
        yield return Fade(1,.62f);yield return Place("Residence",true,false,1);
        H.Snap("childDoor",false);Frame(v(-6,.99f,.29f),v(-6,1.29f,2.55f),52);
        Woman(v(-6,0,2.55f),180,"watch",lens);letters=1;
        titleText="我七岁那年";yield return Reveal(false);yield return Sec(1.5f);titleText="";
        yield return Say(606);yield return Shot("05_Bed");
        yield return Fade(1,.59f);she.gameObject.SetActive(false);Sfx("lock");
        fromBed=true;Spawn(v(-4.16f,0,1.23f),109,6);Free(false);
        yield return Fade(0,.55f);yield return Say(607);
        yield return Go("wax","到门边，找到用蜡笔画过星星的地方","贴近隔墙",.35f,1.95f);
        yield return Dolly(v(-2.3f,1.05f,.24f),H.P("wax")+Up*.094f,46,.73f);yield return Shot("05_Star");
        yield return BeatOnWall("像小时候一样，敲两下墙");Sfx("knock",.29f);yield return Sec(1.22f);yield return Say(608);fromBed=false;
        yield return Fade(1,.65f);yield return Place("Residence",true,false,7);
        H.Snap("childDoor",true);Spawn(v(-4.23f,0,1.3f),84);Free(false);yield return Reveal(false);
        yield return Go("wax","回到那颗星星前，量一量它的位置","对照门框的刻度",.58f,2.26f);
        yield return FocusOn(H.P("wax")+Up*.095f,35);
        Notice("离门框半米，离地不到一米。两道圆痕。",4.5f);
        yield return Sec(2.4f);yield return Back();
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
        yield return Say(609);yield return Fade(1,.51f);
        chair.position=seat;H.Snap("childDoor",false);Woman(v(-.94f,0,.25f),84,"sit");
        Frame(v(1.22f,1.11f,2.94f),v(-.93f,1.04f,.41f),48);
        letters=1;yield return Fade(0,.94f);yield return Say(610);yield return Shot("05_Sentinel");yield return Sec(1.1f);yield return Say(618);
        yield return Fade(1,.88f);Sfx("paper");letters=0;she.gameObject.SetActive(false);
        Note("敲两下，回来一声。每次打雷，她都坐在门外的走廊上。");
    }
    IEnumerator Intervene(){
        yield return Corridor(v(-.21f,0,3.47f),10,17,"grief");
        yield return Go("glass","把拼好的画带到 017 的观察窗前","摊开画纸",.66f,2.6f);
        Sfx("paper");yield return CloseUp(17);yield return Say(701,704);
        yield return Sec(1);yield return Say(706,707);she.Emotion("calm");yield return Sec(.92f);yield return Say(708);
        yield return Back();yield return Go("unit17","进入 017 病房，接入带回的三份记录","启动仪器",.88f,2.66f);
        yield return Clinic("trace17");yield return Clinic("cure17");
        RegisterTreatment(17);she.Emotion("numb");
        yield return CloseUp(17);yield return Say(711);yield return Sec(1.2f);
        yield return Say(801,803);yield return Shot("06_Thanks");
        yield return Say(813,814);
        yield return Sec(1.6f);
        yield return BeatOnWall("再试一次。像小时候那样，敲两下");
        yield return Sec(2.15f);yield return Back();
        Note("我敲了两下。她一直在等我说话。");
        Sfx("ding");yield return Say(712);
        yield return Say(730);yield return Sec(1.3f);
        distress=.37f;yield return Say(731);
        yield return Sec(1.05f);
        yield return PositiveAlert();
        yield return Go("lift","警报已响。从走廊尽头的货梯离开","扳下紧急降层开关",.62f,2.58f);
        Sfx("slide");yield return Sec(.35f);Sfx("lock");StopPressure();
    }
}
