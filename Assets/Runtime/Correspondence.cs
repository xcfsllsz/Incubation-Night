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
            new Leaf("原片放映回执","第三十一号病历","0712 号医生，",
                "您已在病案室确认放映第三十一号病历所附的两卷门诊影像。第一卷摄于一月四日，第二卷摄于同年四月四日。两卷均保留当时的现场录音。"+
                "放映机已将您的工号和这间阅览室的位置送交防疫署。门锁由接收人员在室外解除。",
                "医研所病案室","收好回执","已  阅")
        },
        ["reverse"]=new[]{
            new Leaf("画纸背面","铅笔字","给你，",
                "我想，你可能早就不记得这张画了。要是我好了，你却开始想我，你要上哪儿找我去？",
                "017","把画收好","",true)
        },
        ["review"]=new[]{
            new Leaf("初诊病历摘录","2031 年 1 月 4 日","住院部同事，",
                "三十一号能认出妻子。询及两人相识的经过，复述无误。妻子坐在旁边等他，他说看见她跟看见候诊室里其他人一样，心里一点感觉也没有。"+
                "他还记得她爱吃什么，连桃子要挑几分熟的都记得。上次来也是这样。病情未见好转，建议继续住院治疗。",
                "门诊部　林医生","收起病历","抄  件")
        },
        ["order"]=new[]{
            new Leaf("第七环区应急署","凌晨一点十分","致北环综合门诊的 0712 号医生",
                "请您于今日凌晨一点半前到传染病医院报到。隔离层还差一名医生，最后三位患者由您接手。早晨六点，下一班会来接替您。"+
                "到病区入口刷一下腕带，就能查到交班记录。请先去 003 号观察窗，上一班说他一直没睡。"+
                "请在走廊用观察窗对讲机问诊，使用窗边分机远程干预。隔离门全程闭锁。离岗前请到出口复检，不得带走患者的私人物品。",
                "应急署调度室","签收调令","急  件")
        },
        ["tape"]=new[]{
            new Leaf("003 号床交班记录","凌晨一点四十二分","接夜班的医生，",
                "003 一直没睡，说想再听一遍妻子的声音，听完就睡。我照他说的，在床垫底下找到了录音机，已经接到他窗下的分机上了。"+
                "凌晨一点三十二分放的第一遍，之后每隔四分钟重放一次。放到第三遍，他敲了敲玻璃，招手叫我也听听。你就从这遍听起吧。",
                "前班护士　小周","定位第三遍录音","",true)
        },
        ["receipts"]=new[]{
            new Leaf("市立第九学校","昨日下午随画稿送达","老师，您好。",
                "您备课要用的旧校刊找到了。我们还翻出了您小时候画的《蜗牛去看海》，稿袋里夹着八封读者来信。"+
                "当年学习机只念给小作者的提问。末封背面托我们转寄校刊的附言，您应该没听过。"+
                "八封信都没署名。信封上是旧住院部的方章，右下角缺了一块。住院号只留了末两位 46。",
                "第九学校校刊编辑室","调阅旧住院部登记","回  函")
        },
        ["locker"]=new[]{
            new Leaf("物品回收柜","凌晨三点零八分","0712 医生，",
                "003 复检后没要录音机，机器和原带都已封存。封套里是他妻子那条留言的副本。"+
                "要留作复核，请您签收。要是用不上，就交回柜里销毁。",
                "回收处值班员","处理转录副本","",true)
        },
        ["match"]=new[]{
            new Leaf("分配中心档案室","凌晨三点十九分","致本班责任医师",
                "调度室优先派与患者有过接触的医生。随信附上这次调派的两份依据，今夜的调令和 017 号的旧监护卡。装订时各裁去了一边。"+
                "调令上只剩工号开头的 07。旧卡上正好相反，孩子的编号只留下末尾的 12。那是她接手的第七个孩子，登记时刚满七岁。"+
                "孩子成年后，原编号会一直沿用。请把两张纸叠在一起，补齐那个四位数。如果确系同一人，就能取出未裁切的原件。",
                "分配中心保管员","叠合原件","核  对")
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
    // Each letter has one paragraph. Journal entries retain their own indents.
    // Soft wraps keep closing punctuation and identifiers together.
    List<string> Compose(string text,int size,int width){
        ink.RequestCharactersInTexture("　"+text,size);
        var result=new List<string>();
        foreach(string paragraph in text.Split('\n')){
            string s="　　"+paragraph;
            int start=0;
            while(start<s.Length){
                int i=start,used=0;
                while(i<s.Length){
                    int advance=ink.GetCharacterInfo(s[i],out var glyph,size)?glyph.advance:size;
                    if(i>start&&used+advance>width)break;
                    used+=advance;i++;
                }
                if(i<s.Length){
                    while(i>start+1&&("，。！？；：、」』”’）…》".IndexOf(s[i])>=0||
                           "「『“‘（《".IndexOf(s[i-1])>=0||InsideNumber(s,i)))i--;
                }
                result.Add(s.Substring(start,i-start).TrimEnd(' '));
                start=i;
                while(start<s.Length&&s[start]==' ')start++;
            }
        }
        return result;
    }
    static bool InsideNumber(string s,int i){
        bool Numeric(char c)=>char.IsDigit(c)||c==':'||c=='–'||c=='-';
        return Numeric(s[i-1])&&Numeric(s[i]);
    }
    Leaf laidOut;
    List<string> inkLines;
    int typeSize;
    void PrintLeaf(Leaf leaf,bool old=false){
        if(laidOut!=leaf){
            laidOut=leaf;
            for(typeSize=28;typeSize>=23;typeSize--){
                inkLines=Compose(leaf.body,typeSize,738);
                if(inkLines.Count<=12||typeSize==23)break;
            }
            // If only a word and punctuation fall on the last line, reflow
            // one character narrower without changing font size or line count.
            if(inkLines.Count>1 && inkLines[^1].Length<5 && !leaf.body.Contains('\n')){
                var balanced=Compose(leaf.body,typeSize,738-typeSize);
                if(balanced.Count==inkLines.Count && balanced[^1].Length>inkLines[^1].Length)
                    inkLines=balanced;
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
        bool illustrated=leaf==post["receipts"][0];
        float step=Min(47,(illustrated?326f:512f)/Max(1,inkLines.Count));
        if(lined)for(float y=208;y<776;y+=step)Line(414,y,777,"557682",.24f);
        Txt(new Rect(433,151,748,59),leaf.to,typeSize,pen,Left,true);
        for(int i=0;i<inkLines.Count;i++)
            Txt(new Rect(432,152+(i+1)*step,756,58),inkLines[i],typeSize,pen,Left,true);
        if(illustrated)DrawSchoolDrawings(new Rect(431,501,738,160));
        float bottom=illustrated?689:lined?152+Min(Floor(558/step),Max(inkLines.Count+2,Round(494/step)))*step:Min(722,Max(654,165+(inkLines.Count+1)*step));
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
        Leaf f=leaves[leafNo];PrintLeaf(f,panel.StartsWith("past"));
        if(panel=="locker"){
            if(Turn(new Rect(382,826,400,58),"签收转录副本",!alternate,PaperReady)){
                log.kept=true;dismissed=true;Sfx("paper");
            }else if(Turn(new Rect(818,826,400,58),"交回销毁",alternate,PaperReady)){
                log.kept=false;dismissed=true;Sfx("tear");
            }
            return;
        }
        bool checkBack=autoTest&&alternate&&panel=="past2"&&leafNo==1&&!stagedBack;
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
        new Leaf("住院登记　第一四六号","旧住院部","寄往第九学校校刊编辑室",
            "每周五收一次信。病人自己把信封好，我给他盖章。那枚方章右下角磕掉了一块，得用力按才盖得清。"+
            "第六封寄出那天，他办了出院。往后就没再托我们寄过信。","经办人　陈","核对登记","存  根"),
        new Leaf("住院登记　第二四六号","旧住院部","寄往第九学校校刊编辑室",
            "每周一封，共八封。方章右下角缺了一块。病案室查过了，他在二十七年前病故。"+
            "他出院那周，学校把新一期校刊送到了病房。我照他留下的地址寄到他家里去了。"+
            "回执是他本人签的。名字底下还写了一行小字。"+
            "“它总算爬过那根草了。”","经办人　陈","核对登记","存  根"),
        new Leaf("住院登记　第三四六号","旧住院部","寄往第九学校校刊编辑室",
            "住院八周，每周寄一封，共八封。头一封赶上住院部换章，病人见我盖的是圆章，怕学校不收。"+
            "我打去学校问过，换了章的信照收。余下的七封也都盖了圆章。","经办人　陈","核对登记","存  根")
    };
    void RegisterBook(){
        PrintLeaf(ledger[fileNo],true);
        if(Turn(new Rect(320,828,204,58),"重读回信",false,PaperReady)||PrevLeaf){TurnTo(0);return;}
        if(Turn(new Rect(546,828,158,58),"‹  前一份",false,PaperReady&&fileNo>0)){fileNo--;TurnTo(1);return;}
        if(Turn(new Rect(725,828,175,58),"后一份  ›",fileNo==0,PaperReady&&fileNo<2)){fileNo++;TurnTo(1);return;}
        if(Turn(new Rect(939,828,312,58),"E   调取这份登记",fileNo==1,PaperReady)||NextLeaf){
            if(fileNo==1){Sfx("paper");dismissed=true;}else Reject(fileNo==0?"这里只有六封。学校寄回了八封信。":"信封上是右下角有缺口的方章。");
        }
        if(errorTime>0)Txt(new Rect(440,595,720,50),msg,22,vermilion,Mid,true);
    }

    void Dial(){
        bool tape=panel=="tape";
        Fill("04141C",.82f);
        string target=tape?"0140":"0712",value="";
        Txt(new Rect(260,92,1080,91),tape?"调到第三遍录音开始的时间":"补齐两个编号重合的部分",36,Milk,Mid,true);
        Txt(new Rect(220,177,1160,58),tape?"第一遍从凌晨 01:32 开始，每隔四分钟重放一次。":"把残缺的工号和孩子的编号拼在一起。",24,Dust,Mid,true);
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
        if(Turn(new Rect(806,757,433,60),tape?"E    定位并转录":"E    抽出监护卡",value==target,PaperReady)||NextLeaf){
            if(value==target){dismissed=true;Sfx("switch");}
            else Reject(tape?"第二遍从 01:36 开始，再往后推四分钟。":"调令在前，旧卡在后。");
        }
    }
    // File copies share the journal's checkpoint. Turning a copy can never
    // operate equipment, sign anything or replay a story trigger.
    readonly List<Leaf> binder=new();
    int firstCopy,firstArchive;
    void BindNotes(){
        binder.Clear();
        var notes=log.lines;
        for(int i=0;i<Max(1,notes.Count);i+=4){
            string body=notes.Count==0?"雨下到第七天了。":string.Join("\n",notes.GetRange(i,Min(4,notes.Count-i)));
            binder.Add(new Leaf("夜班随记",Chapter(chapter),"第七环区传染病医院",body,"值班医师　0712","",lines:true));
        }
        firstCopy=binder.Count;firstArchive=-1;
        foreach(string id in log.copies){
            if(id=="past1")firstArchive=binder.Count;
            if(post.TryGetValue(id,out var sheets))binder.AddRange(sheets);
            if(id=="receipts")binder.Add(ledger[1]);
        }
        notepage=firstCopy-1;
    }
    void Notes(){
        if(binder.Count==0)BindNotes();
        Leaf copy=binder[notepage];
        bool old=copy.stamp=="封  存"||copy==ledger[1];
        PrintLeaf(copy,old);
        bool earlier=notepage>0,later=notepage+1<binder.Count;
        if(firstArchive>=0&&Turn(new Rect(112,825,197,58),"旧病历附信"))notepage=firstArchive;
        else if(Turn(new Rect(321,825,171,58),"‹   前一页",false,earlier)||earlier&&KeyDown(Key.LeftArrow))notepage--;
        else if(Turn(new Rect(587,825,171,58),"后一页   ›",false,later)||later&&KeyDown(Key.RightArrow))notepage++;
        else if(Turn(new Rect(793,825,237,58),notepage<firstCopy?"翻到信件":"回到随记",false,firstCopy<binder.Count))notepage=notepage<firstCopy?firstCopy:firstCopy-1;
        else if(Turn(new Rect(1043,825,250,58),"Tab    合上")){overlay="";SyncPause();}
        Txt(new Rect(478,825,126,58),(notepage+1)+" / "+binder.Count,20,Dust,Mid);
    }
}
