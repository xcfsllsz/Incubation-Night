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
    IEnumerator OnDuty(){
        BeginReview("intake");
        yield return Say(109);yield return AwaitResponse(1);
        reviewStep=2;yield return Say(110,111);yield return AwaitResponse(3);
        Sfx("switch",.4f);reviewStep=4;yield return Say(112,113);
        reviewStep=5;yield return Say(114);
        reviewStep=6;Sfx("ding");yield return Say(104);
        yield return Shot("01_Baseline");yield return AwaitResponse(6);
        Note("入院检测阴性。工号 0712。已留存问询录音和腕带样本。");
        CloseReview();
    }
    void RegisterTreatment(int bed){
        log.treated|=bed switch{3=>1,9=>2,17=>4,_=>throw new System.ArgumentOutOfRangeException(nameof(bed))};
        LogCheck("TREATED "+bed.ToString("000"));
    }
    IEnumerator AccessArchive(){
        bool retried=false,checkedIndex=false;
        for(;;){
            if(!retried)yield return Go("history","档案台还认得你的工牌。查询这份被剪掉编号的病历","申请调阅 31 号原始病例",.78f,2.6f);
            else {
                var apply=Spot("history","重新申请调阅 31 号原始病例",.78f,2.6f);
                var view=Spot("verify","复查匿名索引",.4f,2.6f);
                yield return Seek("封存未解除。可重新申请，或在读卡器核对复测索引",
                    autoTest&&alternate&&!checkedIndex?new[]{view,apply}:new[]{apply,view});
                if(used=="verify"){checkedIndex=true;yield return Page("review");continue;}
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
        yield return Say(718);
        BeginReview("clearance");withdrewOnce=retried;
        yield return Sec(.82f);Sfx("switch",.33f);reviewStep=1;
        yield return Say(719);reviewStep=2;yield return Say(720);
        yield return Sec(.75f);reviewStep=3;yield return Say(721);
        yield return Sec(1.55f);reviewStep=4;yield return Say(722);
        yield return Sec(.65f);reviewStep=5;if(!soundCheck)yield return Shot("07_Consent");
        yield return AwaitResponse(5);
    }
    IEnumerator SignPermission(){
        LogCheck("ACCESS SIGNED");reviewStep=7;Sfx("switch",.47f);
        yield return Say(723);yield return Sec(.62f);Sfx("lock",.88f);reviewStep=8;
        yield return Sec(.5f);yield return Say(724);if(!soundCheck)yield return Shot("07_Signed");
        if(!log.copies.Contains("consentCopy"))log.copies.Add("consentCopy");
        Note("我以本班责任医师的身份，签署了 31 号高危档案查阅申请。");
        yield return Sec(.85f);
        // Keep the signed page in place until the cut to the 16mm record.
    }
    void DrawReview(){
        switch(panel){
        case "intake":case "outgoing":case "cleared":DrawWrist();break;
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
    void DrawWrist(){
        bool away=panel=="outgoing",clear=panel=="cleared",ready=reviewStep==6;
        string c=away&&ready?Red:Mint;
        ReviewFrame("职工检测    /    0712",clear?"干预后复检":away?"值班期间自动复检":"入院问询",clear?"06    /    00":away?"05    /    12":"01    /    36",c);
        string a,b,d;
        if(clear){a="复述录音     /     0712";b="妈妈，我爱你。";d="复述无误。未检出关联反应。";}
        else if(away){a="入院问询录音    /    01:36";b="她在门口站了十一分钟。";d="入院留样     0712     阴性";}
        else if(reviewStep<2){a="问询记录   /   01";b="和您共同生活时间最长的人";d="按档案中的关系作答。";}
        else if(reviewStep<4){a="问询记录   /   02";b="监护合同结束的那一天";d="监护员     /     合同期七年";}
        else {a="监护合同   /   末次考勤";b="19:00   合同终止      19:11   补签";d="经办人     /     被监护人本人";}
        Txt(new Rect(210,287,680,42),a,21,Dust);
        Txt(new Rect(210,348,691,76),b,31,Milk,Left,true);
        Txt(new Rect(210,438,692,47),d,22,away?Mint:Dust);
        Box(new Rect(937,231,450,262),away&&ready?"392428":"12313A");
        Txt(new Rect(948,246,427,55),clear?"复检样本    /    0712":away?"当班样本    /    0712":"入院样本    /    0712",20,c,Mid);
        Txt(new Rect(948,308,427,120),ready?away?"阳  性":"阴  性":away||reviewStep==5?"比对中":"待采样",ready?62:37,c,Mid,true);
        Txt(new Rect(948,425,427,47),ready?clear?"准予复岗":away?"新增    /    工作人员":"样本已留存":"腕带已连接",19,Dust,Mid);
        Line(209,538,1178);
        if(answerOpen){
            string label=reviewStep==1?"报告监护关系":reviewStep==3?"调取当天的签退记录":"确认阴性，进入病区";
            if(Tap(new Rect(936,566,451,63),label,false,true)||!blockInput&&KeyDown(Key.Enter))answerOpen=false;
        }
        Txt(new Rect(211,564,700,64),clear?"本班干预记录已由三例更正为四例。":away?"三例已完成      新增收容对象  0712":"本班责任医师     /     0712",21,Dust);
    }
    int revealedWords;
    static readonly string[] pencilIds={"n611","n612","n613","n614","n705"};
    void DrawImprint(){
        Fill("061018",.98f);
        Box(new Rect(427,100,762,509),"000409");
        Box(new Rect(418,91,762,509),"EADDBD",1,stationery);
        Box(new Rect(418,91,762,509),"FFFFFF",.06f,drawing);
        // The folds of the six reassembled scraps run through the erased note.
        for(int i=1;i<=2;i++){
            Box(new Rect(416+i*254,91,2,509),"6A523A",.16f);
            Box(new Rect(418+i*254,91,3,509),"FFFFFF",.4f);
        }
        Box(new Rect(418,345,762,2),"6A523A",.14f);
        Box(new Rect(418,347,762,3),"FFFFFF",.46f);
        for(int i=0;i<revealedWords;i++){
            int y=149+i*69+(i==4?31:0);
            Txt(new Rect(496,y,622,62),script[pencilIds[i]].text,27,"424950",Left,true);
        }
    }
    void DrawClearance(){
        bool verified=reviewStep>=1,allowed=reviewStep>=2,warning=reviewStep>=3;
        bool signed=reviewStep>=7,sealedAgain=reviewStep==6;
        if(!stationery)MakeStock();
        Fill("050D13",.982f);
        Box(new Rect(348,67,934,590),"000309",.92f);
        Box(new Rect(340,59,932,590),"6D5945",1,stationery);
        Box(new Rect(334,51,932,590),"F2E5C9",1,stationery);
        Txt(new Rect(414,87,640,63),"第三十一号病历调阅告知书",34,vermilion,Left,true);
        string seal=sealedAgain?"封  存":reviewStep==8?"准  阅":signed?"签  署":"高  危";
        Box(new Rect(1056,89,130,56),vermilion,.86f);
        Box(new Rect(1059,92,124,50),"F4E5CF",1,stationery);
        Txt(new Rect(1056,87,130,56),seal,26,vermilion,Mid,true);
        Line(413,169,774,vermilion,.88f);Line(413,175,774,vermilion,.53f);
        Txt(new Rect(414,195,782,61),verified?"0712 号医生，":"正在核验值班医师身份……",28,printer,Left,true);
        if(allowed){
            Txt(new Rect(414,256,782,57),"　　您尚未签退。根据异常复核条例，您有权",28,printer,Left,true);
            Txt(new Rect(414,304,782,57),"调阅这份病历的原始影像和当年的诊断书。",28,printer,Left,true);
        }
        if(warning)Txt(new Rect(414,373,782,59),"　　查阅本档案，可能改变您本人的检测结果。",28,vermilion,Left,true);
        if(reviewStep>=4){
            string question=sealedAgain?"申请已撤回。档案仍在封存。":
                reviewStep==8?"查阅登记生效。阅览室已落锁。":signed?"0712 号医生已签署。":"是否查询该高危档案？";
            Txt(new Rect(414,455,782,64),"　　"+question,30,printer,Left,true);
        }
        Txt(new Rect(416,545,770,58),"医研所病案室",25,printer,Right,true);
        if(allowed)Txt(new Rect(415,545,539,58),"签署后，系统会向防疫署回传阅览室位置。",19,vermilion,Left,true);
        if(reviewStep!=5)return;
        var cancel=new Rect(334,691,255,70);var sign=new Rect(604,691,662,70);
        bool wantCancel=autoTest&&alternate&&!withdrewOnce;
        if(Turn(cancel,"撤回申请",wantCancel)&&answerOpen){
            withdraw=true;answerOpen=false;signature=0;return;
        }
        bool mouseOver=sign.Contains(pointer);
        bool down=answerOpen&&!blockInput&&(autoTest?!wantCancel&&panelAge>.5f:
            KeyHeld(Key.E)||mouseOver&&mouse!=null&&mouse.leftButton.isPressed);
        // Verify that a short press on reapplication can't carry over.
        if(autoTest&&alternate&&withdrewOnce&&panelAge>1.22f&&panelAge<1.94f)down=false;
        if(!down&&signature>0&&signature<1)LogCheck("SIGNATURE RESET");
        signature=down?Min(1,signature+Time.deltaTime/1.8f):0;
        string label=down?"签署中，松开取消":"按住 E 或此处，以 0712 的身份签署";
        Txt(sign,label,24,down||mouseOver?Rust:Milk,Mid,true);
        Line(sign.x+50,sign.yMax-2,sign.width-100,Milk,.35f);
        Box(new Rect(sign.x+50,sign.yMax-4,(sign.width-100)*signature,4),Rust);
        if(signature>=1){withdraw=false;answerOpen=false;}
    }
}
