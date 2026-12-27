using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class RainGame {
    // Only the clinical completion mask crosses chapter boundaries. A pending
    // request, its signature and the disconnect switches belong to this visit.
    int reviewStep;
    bool answerOpen,withdraw,withdrewOnce;
    float signature;
    void ResetReview(){
        reviewStep=0;answerOpen=withdraw=withdrewOnce=false;signature=0;
    }
    void BeginReview(string kind){
        ResetReview();panel=kind;panelAge=0;blockInput=true;
        lastTap=Time.frameCount;LogCheck("PANEL "+kind);
    }
    void CloseReview(){panel="";answerOpen=false;blockInput=true;}
    IEnumerator AwaitResponse(int step){
        panelAge=0;answerOpen=true;reviewStep=step;blockInput=true;
        lastTap=Time.frameCount;
        do{
            yield return null;
            if(!paused)panelAge+=Time.deltaTime;
        }while(answerOpen);
        blockInput=true;
    }
    const string CheckInNote="01:36，刷腕带报到。入院检测阴性。";
    IEnumerator OnDuty(){
        BeginReview("intake");
        Sfx("ding");
        if(autoTest)StartCoroutine(Shot("01_Baseline"));
        yield return Say(104);
        Note(CheckInNote);
        CloseReview();
    }
    // These are observations from earlier admissions, not a diagnosis of all three patients.
    const string OutbreakNote="胸闷、气短，血氧正常。微笑时眼角仍有清亮液体溢出。病毒引起的病理性依恋，严重时能压过求生本能。传播途径不明。";
    const string GuardianNote="上周有个监护员冲回火场救孩子。我查过，他和那孩子的监护合同两年前就到期了。";
    IEnumerator Handover(){
        BeginReview("handover");
        if(autoTest)StartCoroutine(Shot("01_Handover"));
        yield return Say(105);
        CloseReview();
        Note(OutbreakNote);
        Note(GuardianNote);
    }
    void RegisterTreatment(int bed){
        log.treated|=bed switch{3=>1,9=>2,17=>4,_=>throw new System.ArgumentOutOfRangeException(nameof(bed))};
        LogCheck("TREATED "+bed.ToString("000"));
    }
    void AddCopy(string key){
        if(!log.copies.Contains(key))log.copies.Add(key);
    }
    IEnumerator AccessArchive(){
        bool retried=false,checkedFile=false;
        for(;;){
            if(!retried)yield return Go("caseA","到左侧放映机，看看他们当年怎么治的","放入 031 号原片",.46f,2.6f);
            else {
                var play=Spot("caseA","重新放入原片",.46f,2.6f);
                var view=Spot("history","重看 017 的复检单",.32f,2.45f);
                yield return Seek("左侧放映机可以重放原片，也可以回到出纸口核对复检单",
                    autoTest&&alternate&&!checkedFile?new[]{view,play}:new[]{play,view});
                if(used=="history"){checkedFile=true;Sfx("paper");yield return Page("found31");continue;}
            }
            yield return AskPermission(retried);
            if(!withdraw)break;
            LogCheck("ACCESS WITHDRAW");reviewStep=6;
            yield return Say(725);yield return Shot("07_Sealed");CloseReview();retried=true;
            yield return null;
        }
        yield return SignPermission();
    }
    IEnumerator AskPermission(bool retried){
        BeginReview("clearance");withdrewOnce=retried;
        Sfx("switch",.33f);yield return Say(721);
        reviewStep=5;if(!soundCheck)yield return Shot("07_Consent");
        yield return AwaitResponse(5);
    }
    IEnumerator SignPermission(){
        LogCheck("ACCESS SIGNED");reviewStep=7;Sfx("switch",.47f);
        yield return Say(723);Sfx("lock",.88f);
        if(!soundCheck)yield return Shot("07_Signed");
        AddCopy("consentCopy");
        Note("我放了原片。机器把我所在的阅览室报给了防疫署。");
        yield return Sec(.48f);
    }
    void DrawReview(){
        switch(panel){
        case "intake":DrawCheckIn();break;
        case "outgoing":DrawExitScan();break;
        case "signout":DrawSignOut();break;
        case "handover":DrawHandover();break;
        case "found31":DrawFolder();break;
        case "imprint":
            Fill("061018",.978f);
            Box(new Rect(421,87,758,510),"E9D7B0",.6f);
            Box(new Rect(431,96,738,492),"FFFFFF",.99f,drawing);
            Txt(new Rect(230,610,1140,59),"底片灯斜照过来。画纸背后，被擦掉的字显了出来。",24,Milk,Mid,true);
            if(Turn(new Rect(528,698,544,67),"E     翻过画纸",true,PaperReady)||NextLeaf)dismissed=true;
            break;
        case "clearance":DrawClearance();break;
        }
    }
    void ReviewFrame(string department,string title,string time,string tint){
        Fill("030D14",.955f);
        Box(new Rect(159,78,1282,579),"0E222C");
        Box(new Rect(159,78,1282,4),tint);
        Box(new Rect(208,122,21,5),tint);Box(new Rect(216,114,5,21),tint);
        Txt(new Rect(248,100,840,48),"第七环区传染病医院      /      "+department,19,tint);
        Txt(new Rect(1109,100,277,48),time,20,tint,Right);
        Line(208,164,1177,tint,.37f);
        Txt(new Rect(209,178,1070,77),title,39,Milk,Left,true);
    }
    void DrawHandover(){
        ReviewFrame("隔离层夜班    /    0712","近期病例摘录","01:36",Mint);
        Txt(new Rect(944,187,441,62),"本班接诊    3 人     /     1 人转运中",21,Dust,Right);
        const int height=66;
        void Row(int index,string label,string value){
            int y=260+index*height;
            Line(209,y,1177,Dust,.21f);
            Txt(new Rect(210,y,208,height),label,22,index==3?Mint:Dust);
            Txt(new Rect(422,y,950,height),value,27,Milk,Left,true);
        }
        Row(0,"主诉","胸闷，气短。");
        Row(1,"监测记录","静息时呼吸频率增快，血氧饱和度正常。");
        Row(2,"查体所见","双眼可见清亮液体溢出，微笑时仍持续。");
        Row(3,"行为表现","对特定个体产生病理性依恋。");
        Line(209,524,1177,Dust,.21f);
        Txt(new Rect(210,545,1175,74),"接诊时请使用观察窗对讲机，避免直接接触患者。",22,Rust);
    }
    void DrawCheckIn(){
        Box(new Rect(427,290,746,188),"0E222C",.96f);
        Box(new Rect(427,290,746,4),Mint);
        Txt(new Rect(468,306,518,54),"隔离层夜班    /    0712",22,Dust);
        Txt(new Rect(976,306,156,54),"01:36",22,Dust,Right);
        Line(468,361,664,Dust,.26f);
        Txt(new Rect(468,369,470,88),"腕带检测",31,Milk,Left,true);
        Txt(new Rect(938,369,194,88),"阴  性",38,Mint,Right,true);
    }
    void DrawExitScan(){
        // Keep the physical reader in view as its light changes.
        bool locked=W.LockedDown;
        string tint=locked?Red:Rust;
        Box(new Rect(998,257,529,333),"0E222C",.96f);
        Box(new Rect(998,257,529,5),tint);
        Txt(new Rect(1034,276,456,52),"职工腕带    /    0712",23,Milk);
        Line(1034,337,456,Dust,.32f);
        Txt(new Rect(1034,345,308,56),"01:36    入区检测",23,Dust);
        Txt(new Rect(1352,345,138,56),"阴  性",24,Mint,Right);
        Txt(new Rect(1034,403,308,78),"05:12    离区复检",25,Milk);
        Txt(new Rect(1340,403,150,78),locked?"阳  性":"检测中",locked?43:28,tint,Right,true);
        Line(1034,494,456,Dust,.32f);
        Txt(new Rect(1034,504,456,70),locked?"出口已锁定，请原地等候。":"请保持手腕贴合。",23,tint);
    }

    void DrawSignOut(){
        if(!stationery)MakeStock();
        Fill("061018",.9f);
        Box(new Rect(371,151,878,458),"000409",.65f);
        Box(new Rect(361,141,878,458),"F3E1BB",1,stationery);
        Txt(new Rect(422,174,500,62),"分配中心　监护卡存根",31,printer,Left,true);
        Txt(new Rect(920,185,257,46),"原住址　26–08",21,pencil,Right);
        Line(422,246,755,printer,.68f);
        Txt(new Rect(423,253,375,75),"监护员　017",24,printer);
        Txt(new Rect(800,253,376,75),"儿童编号　0712",24,printer,Right);
        Line(422,331,755,printer,.36f);
        Txt(new Rect(423,339,385,87),"合同到期",23,printer);
        Txt(new Rect(884,339,292,87),"19:00",36,printer,Right);
        Line(422,433,755,printer,.24f);
        Txt(new Rect(423,444,405,87),"签退　　0712 代签",25,pencil,Left,true);
        Txt(new Rect(884,444,292,87),"19:11",36,pencil,Right,true);
        Line(422,535,755,printer,.36f);
    }
    int revealedWords;
    static readonly string[] pencilIds={"n611","n612","n613"};
    int pencilCount=-1;
    System.Collections.Generic.List<string> pencilLines;
    void DrawImprint(){
        Fill("061018",.98f);
        Box(new Rect(427,100,762,509),"000409");
        Box(new Rect(418,91,762,509),"EADDBD",1,stationery);
        Box(new Rect(418,91,762,509),"FFFFFF",.06f,drawing);
        if(pencilCount!=revealedWords){
            string body="";
            for(int i=0;i<revealedWords;i++)body+=script[pencilIds[i]].text;
            pencilLines=Compose(body,27,612);
            pencilCount=revealedWords;
        }
        var letter=post["reverse"][0];
        Txt(new Rect(496,137,622,62),letter.to,27,"424950",Left,true);
        for(int i=0;i<pencilLines.Count;i++)
            Txt(new Rect(496,197+i*61,622,62),pencilLines[i],27,"424950",Left,true);
        if(revealedWords==pencilIds.Length)
            Txt(new Rect(496,479,608,62),letter.signed,27,"424950",Right,true);
    }
    void DrawClearance(){
        bool signed=reviewStep==7,sealedAgain=reviewStep==6;
        ReviewFrame("病案室    /    原片放映","031 号　门诊影像","值班医师　0712",Rust);
        Line(210,269,1175,Dust,.27f);
        Txt(new Rect(211,287,175,52),"第一卷",22,Dust);
        Txt(new Rect(406,287,860,52),"2031 年 1 月 4 日　　 初诊",26,Milk,Left,true);
        Txt(new Rect(211,354,175,52),"第二卷",22,Dust);
        Txt(new Rect(406,354,860,52),"2031 年 4 月 4 日　　 复诊",26,Milk,Left,true);
        Line(210,432,1175,Dust,.27f);
        string line=sealedAgain?"原片已退出。未发送位置。":signed?"已向防疫署发送位置。阅览室已落锁。":"放映原片将向防疫署上报这间阅览室的位置。";
        Txt(new Rect(211,465,1174,70),line,29,sealedAgain?Dust:Rust,Left,true);
        Txt(new Rect(211,548,1174,50),signed?"正在放映第一卷……":sealedAgain?"您可以重新放入原片。":"放映期间，阅览室将自动落锁。",22,Dust);
        if(reviewStep!=5)return;
        var cancel=new Rect(334,691,255,70);var sign=new Rect(604,691,662,70);
        bool wantCancel=autoTest&&alternate&&!withdrewOnce;
        if(Turn(cancel,"先不放",wantCancel)&&answerOpen){
            withdraw=true;answerOpen=false;signature=0;return;
        }
        bool mouseOver=sign.Contains(pointer);
        bool down=answerOpen&&!blockInput&&(autoTest?!wantCancel&&panelAge>.5f:
            KeyHeld(Key.E)||mouseOver&&mouse!=null&&mouse.leftButton.isPressed);
        // Verify that a short press on reapplication can't carry over.
        if(autoTest&&alternate&&withdrewOnce&&panelAge>1.22f&&panelAge<1.94f)down=false;
        if(!down&&signature>0&&signature<1)LogCheck("SIGNATURE RESET");
        signature=down?Min(1,signature+Time.deltaTime/1.8f):0;
        string label=down?"确认中，松开取消":"按住 E 或此处，确认放映";
        Txt(sign,label,24,down||mouseOver?Rust:Milk,Mid,true);
        Line(sign.x+50,sign.yMax-2,sign.width-100,Milk,.35f);
        Box(new Rect(sign.x+50,sign.yMax-4,(sign.width-100)*signature,4),Rust);
        if(signature>=1){withdraw=false;answerOpen=false;}
    }
}
