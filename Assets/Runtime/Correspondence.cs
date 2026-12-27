using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// Documents belong to people in the ward. Each sheet has a sender, a recipient
// and one continuous text. Only the machines below them use controls.
public partial class RainGame {
    sealed class Leaf {
        public readonly string letterhead, date, to, body, signed, next, stamp;
        public readonly bool ruled;
        public Leaf(string h,string d,string dear,string text,string name,string action,string seal="",bool lines=false){
            letterhead=h;date=d;to=dear;body=text;signed=name;next=action;stamp=seal;ruled=lines;
        }
    }
    static readonly Dictionary<string,Leaf[]> post=new(){
        ["consentCopy"]=new[]{
            new Leaf("病历调阅回执","第三十一号病历","0712 号医生，",
                "您是本班责任医师。根据异常复核条例，您有权调阅这份病历的原始影像和当年的诊断书。\n"+
                "查阅本档案，可能改变您本人的检测结果。您已经听取告知，亲自确认了这次查询。我们按您的要求，在调阅记录上写下了您的工号。",
                "医研所病案室","收好回执","准  阅")
        },
        ["reverse"]=new[]{
            new Leaf("画纸背面","铅笔字","给你，",
                "我想，你可能早就不记得这张画了。\n要是我好了，你却开始想我。你要上哪儿找我去？\n所以，把它撕了吧。\n所以我想，只要你不知道，就不会生病。",
                "017","把画收好","",true)
        },
        ["review"]=new[]{
            new Leaf("匿名复测回函","凌晨五点三十二分","0712 医生，",
                "您送来的乙卷是三十一号的记录。一月四日和四月四日，他都在第四室接受检查，用的是同一台仪器。\n"+
                "您问过为什么在目录里找不到它。三十一号从公开索引撤下时，档案员只抽走了正卡，装订在旧柜背板里的底联还在。\n"+
                "您撤回了申请。原始病例依旧封存，系统只核验过您本班的医师签章。如果您想知道当年的诊断，随时可以回档案台重新签署。",
                "医研所设备室","收起回函","复  核")
        },
        ["order"]=new[]{
            new Leaf("第七环区应急署","凌晨一点十分","致北环综合门诊的 0712 号医生",
                "请您于今日凌晨一点半前到传染病医院报到。隔离层还差一名医生，最后三位患者由您接手。早晨六点，下一班会来接替您。\n"+
                "您原先填过一份回避申请，我们收到了。这次调派优先考虑与病人有过接触的人。听到熟悉的声音，他们往往肯早一点开口。\n"+
                "请把随身物品留在更衣室。离岗前请到出口复检，不得将患者的私人物品带出病区。",
                "应急署调度室","签收调令","急  件")
        },
        ["roster"]=new[]{
            new Leaf("隔离层交班簿","凌晨一点四十二分","接夜班的医生，",
                "钥匙就夹在这一页。碰到拧不动的锁，往上提一下门把手就好。\n"+
                "003 又没睡。他说隔壁有个女人在咳嗽。那间病房停用十一年了，我进去看过，床上没有人。\n"+
                "一点四十分，偏偏是那张空床响了铃。我关掉呼叫器，床垫底下还在说话。麻烦你过去听听。\n"+
                "009 带来的汇款凭证我放回她手里了。017 还在路上，听说一直不肯把东西交出来。",
                "前班护士　小周","取走钥匙","",true)
        },
        ["tape"]=new[]{
            new Leaf("夹在电池盖里的纸条","铅笔写在背面","借用这台录音机的人，",
                "听完了，麻烦你倒回原来的地方。倒过了头也没事，按旁边的小键，它每隔四分钟就会从头再放一遍。\n"+
                "一点三十二分，我把带子翻了个面。放到第三遍的时候，我按了床头的铃，想请护士替她找件厚一点的衣服。\n"+
                "请把时间拨回响铃的那一分钟。别把后面那段洗掉。",
                "住在隔壁的人","拿起录音机","",true)
        },
        ["receipts"]=new[]{
            new Leaf("市立第九学校","昨日随原件寄出","老师，您好。",
                "您问起小时候免学费的事，我们把八年的账本又翻了一遍。那几张收据都在，按年份装在信封里了。\n"+
                "从您入学到毕业，每年九月都有人替您交钱。一共八笔，一笔也没断。对方托旧住院部代汇，嘱咐我们只告诉您，学费免了。\n"+
                "签名潦草，认不出是谁。方章的右下角缺了一小块，底下的三位住院号只认得末尾的 46。也许医院还留着当年的登记。",
                "第九学校财务室","翻开住院登记","存  根")
        },
        ["locker"]=new[]{
            new Leaf("物品回收柜","凌晨三点零八分","0712 医生，",
                "003 走的时候，把那台录音机留在了窗台上。我追出去还给他，他说自己用不着了。\n"+
                "我记得他刚来的时候，抱着它不肯松手，换电池还得让我替他按住带子。他怕一松手，就找不回第二段了。\n"+
                "按规定，没人认领的东西交班时就得销毁。如果复检还要用到这盘带子，请你在封套上签个名。我连同里面两节新电池一起留给你。",
                "回收处值班员","处理封套","",true)
        },
        ["match"]=new[]{
            new Leaf("分配中心档案室","凌晨三点十九分","致本班责任医师",
                "按您的要求，随信附上今夜调令和 017 号的旧监护卡。两张纸都在装订时裁去了一边。\n"+
                "调令上只剩工号开头的 07。旧卡上正好相反，孩子的编号只留下末尾的 12。那是她接手的第七个孩子，登记时刚满七岁。\n"+
                "孩子成年后，原编号会一直沿用。请把两张纸叠在一起，补齐那个四位数。如果确系同一人，就能取出未裁切的原件。",
                "分配中心保管员","叠合原件","核  对")
        },
        ["letter"]=new[]{
            new Leaf("分配中心来信","十七天前签收","017 号监护员，您好。",
                "我们清理旧库房时，在 26–08 的领用记录里找到一份申请。您签过收条，信上的名字当时按孩子的要求遮住了。\n"+
                "申请人现已成年，匿名保管期已满。照规定，原信退还给您。信封上的 0712 是这孩子的编号。\n"+
                "信纸折得很小，夹在那张收条里面。我们照原样放回去了。",
                "分配中心退件室","展开那张小纸条","退  回"),
            new Leaf("领用申请","七岁那年","发点心的阿姨，",
                "这个月我也少领一份点心。上次您说，再攒一份就够换一条毯子了。现在够了吗？\n"+
                "请您给上夜班的那个人。要长一点的，她坐在椅子上，盖住了膝盖，脚就露在外面。\n"+
                "别说是我换的。她知道了，肯定又把点心放回来。\n"+
                "您就说，值夜班的人都有。",
                "住在八室的小孩","翻到信封背面","",true),
            new Leaf("信封背面","墨迹很新","给自己留个记号",
                "今天才知道，那条毯子是他拿点心换的。\n"+
                "有一阵他每次领完点心都说自己吃过了。我还问他，怎么连一点饼干屑都没掉在衣服上。\n"+
                "床底的铁盒里还有一张画。趁他回来以前，得把那张也处理掉。",
                "十七天前，夜里","收好信和信封","",true)
        },
    };

    // A reusable sheet lit from the upper left. Slight discolouration follows
    // old folds. Keep this off the global random stream used by the simulation.
    Texture2D stationery;
    void MakeStock(){
        const int w=884,h=782;
        var stock=new Color32[w*h];var rng=new System.Random(1184);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float dx=x-442,dy=y-391;
            float fold=Abs(dy+.008f*dx+7);
            float fiber=(float)rng.NextDouble()*7-3.5f;
            float wear=Min(Min(y,h-1-y),Min(x,w-1-x));
            float grey=250+fiber-7*(x/(float)w-y/(float)h)-.000032f*(dx*dx+dy*dy)
                -9*Exp(-wear*.075f)-3*Exp(-fold*.17f)+(fold<2.2f?7:0);
            byte k=(byte)Clamp(grey,0,255);
            stock[y*w+x]=new Color32(k,k,(byte)Max(0,k-2),255);
        }
        for(int i=0;i<4300;i++){
            int p=rng.Next(stock.Length-12),n=rng.Next(2,9);byte v=(byte)rng.Next(210,249);
            for(int j=0;j<n;j++)stock[p+j]=new Color32(v,v,v,255);
        }
        stationery=new Texture2D(w,h,TextureFormat.RGBA32,false){name="棉纸",wrapMode=TextureWrapMode.Clamp};
        stationery.SetPixels32(stock);stationery.Apply(false,true);
    }
    const string printer="283134",pencil="35485A",vermilion="903E32";
    void DrawStock(bool ruled,bool old=false){
        if(!stationery)MakeStock();
        Fill("04111A",.88f);
        for(int i=6;i>=1;i--)Box(new Rect(365-i*3,42-i*3,884+i*6,782+i*6),"000509",.091f);
        Box(new Rect(370,41,883,782),ruled?"B2AF96":"A79B85",1,stationery);
        Box(new Rect(363,36,884,782),old?"C5AF8D":"CBBFA5",1,stationery);
        Box(new Rect(358,30,884,782),old?"F3E1BB":ruled?"F7F2DC":"FFF4DA",1,stationery);
        if(ruled)Box(new Rect(412,31,1.4f,780),"AC6A59",.38f);
    }
    static List<string> Compose(string text,int columns){
        var result=new List<string>();
        foreach(string paragraph in text.Split('\n')){
            string s="　　"+paragraph;
            int start=0;
            while(start<s.Length){
                int i=start;float width=0;
                while(i<s.Length){
                    float next=s[i]<128?.62f:1;
                    if(width+next>columns)break;
                    width+=next;i++;
                }
                if(i<s.Length){
                    if(s.Length-i<=4)i=Max(start+1,s.Length-7);
                    while(i>start+1&&("，。！？；、」』”）…".Contains(s[i].ToString())||
                           "「『“（".Contains(s[i-1].ToString())||(char.IsDigit(s[i])&&char.IsDigit(s[i-1]))))i--;
                }
                result.Add(s.Substring(start,i-start));start=i;
            }
        }
        return result;
    }
    Leaf laidOut;
    List<string> inkLines;
    int typeSize;
    void PrintLeaf(Leaf leaf,bool old=false){
        bool child=leaf==post["letter"][1];
        if(laidOut!=leaf){
            laidOut=leaf;
            for(typeSize=child?32:28;typeSize>=23;typeSize--){
                inkLines=Compose(leaf.body,738/typeSize);
                if(inkLines.Count<=12||typeSize==23)break;
            }
            if(inkLines.Count>13)Debug.LogError("Too many lines on "+leaf.letterhead);
        }
        bool lined=leaf.ruled;
        string pen=lined?pencil:printer,spot=lined?"445B67":vermilion;
        DrawStock(lined,old);
        Txt(new Rect(433,67,487,57),leaf.letterhead,lined?30:32,spot,Left,true);
        Txt(new Rect(911,72,254,52),leaf.date,21,spot,Right,true);
        Line(431,133,737,spot,.72f);
        if(!lined)Line(431,138,737,spot,.5f);
        float step=Min(child?54:47,512f/Max(1,inkLines.Count));
        if(lined)for(float y=208;y<776;y+=step)Line(414,y,777,"557682",.24f);
        Txt(new Rect(433,151,748,59),leaf.to,typeSize,pen,Left,true);
        for(int i=0;i<inkLines.Count;i++)
            Txt(new Rect(432,152+(i+1)*step,756,58),inkLines[i],typeSize,pen,Left,true);
        float bottom=lined?152+Min(Floor(558/step),Max(inkLines.Count+2,Round(494/step)))*step:Min(722,Max(654,165+(inkLines.Count+1)*step));
        Txt(new Rect(660,bottom,500,53),leaf.signed,25,pen,Right,true);
        if(leaf.stamp!=""){
            float x=439,y=bottom+1;
            Box(new Rect(x,y,116,50),vermilion,.77f);
            Box(new Rect(x+2.8f,y+2.8f,110.4f,44.4f),old?"EDDBB5":"FBF0D5",1,stationery);
            Txt(new Rect(x,y-1,116,50),leaf.stamp,23,vermilion,Mid,true,.9f);
        }
    }
    bool Turn(Rect r,string label,bool script=false,bool enabled=true){
        bool hot=enabled&&r.Contains(pointer);
        Txt(r,label,24,hot?Rust:Milk,Mid,true,enabled?1:.42f);
        Line(r.center.x-r.width*.35f,r.yMax-9,r.width*.7f,Rust,hot?.8f:0);
        return enabled&&((hot&&click)||(autoTest&&!paused&&script&&panelAge>.88f&&Time.frameCount>lastTap+1));
    }
    int leafNo,fileNo;
    bool changedSheet,stagedBack;
    bool Readable=>post.ContainsKey(panel);
    bool PaperReady=>panelAge>.28f&&!blockInput&&Time.frameCount>lastTap+1;
    bool NextLeaf=>PaperReady&&(KeyDown(Key.E)||KeyDown(Key.Enter)||KeyDown(Key.RightArrow));
    bool PrevLeaf=>PaperReady&&(KeyDown(Key.LeftArrow)||KeyDown(Key.Backspace));
    void TurnTo(int n){
        leafNo=n;changedSheet=true;errorTime=panelAge=0;lastTap=Time.frameCount;
        Sfx("paper",.51f);
    }
    void ReadFile(){
        var leaves=post[panel];
        if(leafNo==leaves.Length){
            if(panel=="receipts")RegisterBook();else Dial();
            return;
        }
        Leaf f=leaves[leafNo];PrintLeaf(f,panel.StartsWith("past")||panel=="letter");
        if(panel=="locker"){
            if(Turn(new Rect(382,826,400,58),"签名留作复检",!alternate,PaperReady)){
                log.kept=true;dismissed=true;Sfx("paper");
            }else if(Turn(new Rect(818,826,400,58),"交回销毁",alternate,PaperReady)){
                log.kept=false;dismissed=true;Sfx("tear");
            }
            return;
        }
        bool checkBack=autoTest&&alternate&&panel=="letter"&&leafNo==1&&!stagedBack;
        if(leafNo>0&&(Turn(new Rect(370,824,240,63),"‹   上一页",checkBack,PaperReady)||PrevLeaf)){
            if(checkBack)stagedBack=true;
            TurnTo(leafNo-1);return;
        }
        if(leaves.Length>1)Txt(new Rect(672,824,200,63),(leafNo+1)+"  /  "+leaves.Length,20,Dust,Mid);
        if(Turn(new Rect(leaves.Length>1?867:552,824,leaves.Length>1?414:496,63),"E    "+f.next+"   ›",!checkBack,PaperReady)||NextLeaf){
            if(leafNo+1<leaves.Length||panel=="receipts"||panel=="match"||panel=="tape")TurnTo(leafNo+1);
            else {Sfx("paper",.48f);dismissed=true;}
        }
    }
    static readonly Leaf[] ledger={
        new Leaf("住院登记　第一四六号","旧住院部","档案室代抄的汇款记录",
            "住院期间，病人托我在每年九月开学以前汇出一笔钱，指定交给第九学校，收款人一栏一直空着。\n我查了六年的底单，前后一共六笔。每张都盖了住院部的方章，右下角有个小缺口。","经办人　陈","核对登记","存  根"),
        new Leaf("住院登记　第二四六号","旧住院部","档案室代抄的汇款记录",
            "他每年九月都来问一遍，钱到学校了没有。最后一年手抖得厉害，签字的时候，我替他扶着纸。\n八张底单都在，方章的右下角缺了一块。签名和入院时的一样，照片贴在封底。\n最后一笔汇出后不久，他就去世了。算到今天，已经过去二十七年。","经办人　陈","核对登记","存  根"),
        new Leaf("住院登记　第三四六号","旧住院部","档案室代抄的汇款记录",
            "病人委托我们替学校的一个孩子付学费。头一年是九月，以后也都照这个月份去办了。前后一共汇过八笔。\n那几年，我们用的已经是新刻的圆章。月底查账时，有人还来问过，为什么和旧章的形状不一样。","经办人　陈","核对登记","存  根")
    };
    void RegisterBook(){
        PrintLeaf(ledger[fileNo],true);
        if(Turn(new Rect(320,828,204,58),"重读回信",false,PaperReady)||PrevLeaf){TurnTo(0);return;}
        if(Turn(new Rect(546,828,158,58),"‹  前一份",false,PaperReady&&fileNo>0)){fileNo--;TurnTo(1);return;}
        if(Turn(new Rect(725,828,175,58),"后一份  ›",fileNo==0,PaperReady&&fileNo<2)){fileNo++;TurnTo(1);return;}
        if(Turn(new Rect(939,828,312,58),"E   取出这份登记",fileNo==1,PaperReady)||NextLeaf){
            if(fileNo==1){Sfx("paper");dismissed=true;}else Reject(fileNo==0?"回信说每年一笔，一共交了八年。":"回信上提过，方章缺了一角。");
        }
        if(errorTime>0)Txt(new Rect(440,595,720,50),msg,22,vermilion,Mid,true);
    }

    void Dial(){
        bool tape=panel=="tape";
        Fill("04141C",.82f);
        string target=tape?"0140":"0712",value="";
        Txt(new Rect(260,92,1080,91),tape?"把磁带拨到铃响的那一分钟":"补齐两个编号重合的部分",36,Milk,Mid,true);
        Txt(new Rect(220,177,1160,58),tape?"一点三十二分换面，每四分钟循环一次。第三遍刚开始，铃就响了。":"把残缺的工号和孩子的编号拼在一起。",24,Dust,Mid,true);
        Box(new Rect(383,301,846,348),"020B0E",.72f);
        Box(new Rect(376,286,848,350),tape?"594F43":"3B5254");
        Box(new Rect(383,293,834,336),tape?"282722":"192D32");
        for(int i=0;i<4;i++){
            int x=439+i*180+(i>1?20:0),cap=tape&&i==0?3:tape&&i==2?6:10;
            int delta=(target[i]-'0'-wheels[i]+cap)%cap;
            if(Tap(new Rect(x,335,162,54),"＋",false,delta>0&&delta<=cap/2))wheels[i]=(wheels[i]+1)%cap;
            if(Tap(new Rect(x,529,162,54),"－",false,delta>cap/2))wheels[i]=(wheels[i]+cap-1)%cap;
            Box(new Rect(x,398,162,122),"0C1518");
            Txt(new Rect(x,395,162,122),wheels[i].ToString(),68,tape?Rust:Mint,Mid);
            value+=wheels[i];
        }
        if(tape)Txt(new Rect(773,403,54,103),"∶",30,Rust,Mid);
        Txt(new Rect(235,650,1130,73),errorTime>0?msg:"点击加减键调节数字",23,errorTime>0?Rust:Dust,Mid);
        if(Turn(new Rect(392,757,325,60),"‹    再读一遍",false,PaperReady)||PrevLeaf){TurnTo(0);return;}
        if(Turn(new Rect(806,757,433,60),tape?"E    定位并放音":"E    抽出监护卡",value==target,PaperReady)||NextLeaf){
            if(value==target){dismissed=true;Sfx("switch");}
            else Reject(tape?"再核对一下空床响铃的时间。":"调令在前，旧卡在后。");
        }
    }
    // File copies share the journal's checkpoint. Turning a copy can never
    // operate equipment, sign anything or replay a story trigger.
    readonly List<Leaf> binder=new();
    int firstCopy;
    void BindNotes(){
        binder.Clear();
        var notes=log.lines;
        for(int i=0;i<Max(1,notes.Count);i+=4){
            string body=notes.Count==0?"雨下到第七天了。":string.Join("\n",notes.GetRange(i,Min(4,notes.Count-i)));
            binder.Add(new Leaf("夜班随记",Chapter(chapter),"第七环区传染病医院",body,"值班医师　0712","",lines:true));
        }
        firstCopy=binder.Count;
        foreach(string id in log.copies){
            if(post.TryGetValue(id,out var sheets))binder.AddRange(sheets);
            if(id=="receipts")binder.Add(ledger[1]);
        }
        notepage=firstCopy-1;
    }
    void Notes(){
        if(binder.Count==0)BindNotes();
        Leaf copy=binder[notepage];
        bool old=Array.IndexOf(post["letter"],copy)>=0||copy.stamp=="封  存"||copy==ledger[1];
        PrintLeaf(copy,old);
        bool earlier=notepage>0,later=notepage+1<binder.Count;
        if(Turn(new Rect(321,825,171,58),"‹   前一页",false,earlier)||earlier&&KeyDown(Key.LeftArrow))notepage--;
        else if(Turn(new Rect(587,825,171,58),"后一页   ›",false,later)||later&&KeyDown(Key.RightArrow))notepage++;
        else if(Turn(new Rect(793,825,237,58),notepage<firstCopy?"翻到信件":"回到随记",false,firstCopy<binder.Count))notepage=notepage<firstCopy?firstCopy:firstCopy-1;
        else if(Turn(new Rect(1043,825,250,58),"Tab    合上")){overlay="";SyncPause();}
        Txt(new Rect(478,825,126,58),(notepage+1)+" / "+binder.Count,20,Dust,Mid);
    }
}
