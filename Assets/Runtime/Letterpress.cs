using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using P=UnityEngine.Vector2;

public partial class RainGame {
    Canvas canvas;
    RectTransform page;
    Font slate,ink;
    Texture2D drawing,shade;
    readonly List<Graphic> slots=new();
    int cursor,notepage;
    float ratio,lastW,lastH;
    P pointer;
    const string Milk="FAF1DC",Mint="90CEC8",Rust="F1AA68",Blue="142C35",Dust="A1B9BC",Red="F5826B";
    const TextAnchor Left=TextAnchor.MiddleLeft,Mid=TextAnchor.MiddleCenter,Right=TextAnchor.MiddleRight;
    void SetupUI(){
        BindAnnals();
        canvas=Node<Canvas>("版面",transform);canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        page=new GameObject("铅字",typeof(RectTransform)).GetComponent<RectTransform>();
        page.SetParent(canvas.transform,false);page.anchorMin=page.anchorMax=new P(.5f,.5f);page.pivot=new P(0,1);
        page.sizeDelta=new P(1600,900);
        slate=Resources.Load<Font>("Slate");ink=Resources.Load<Font>("Ink");
        drawing=Resources.Load<Texture2D>("Drawing");
        shade=new Texture2D(256,1,TextureFormat.RGBA32,false);shade.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<256;i++)shade.SetPixel(i,0,Hex("06121B",.95f*(1-SmoothStep(0,1,InverseLerp(.22f,.89f,i/255f)))));shade.Apply();
    }
    T Layout<T>(Rect r) where T:Graphic{
        if(cursor>=slots.Count||slots[cursor] is not T){
            var a=new GameObject(typeof(T).Name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T)).GetComponent<T>();
            a.rectTransform.SetParent(page,false);a.raycastTarget=false;
            a.rectTransform.anchorMin=a.rectTransform.anchorMax=a.rectTransform.pivot=new P(0,1);
            if(cursor<slots.Count){slots[cursor].gameObject.SetActive(false);slots[cursor].transform.SetAsLastSibling();Destroy(slots[cursor].gameObject);slots[cursor]=a;a.transform.SetSiblingIndex(cursor);}
            else slots.Add(a);
        }
        var g=(T)slots[cursor++];
        if(g.transform.GetSiblingIndex()!=cursor-1)g.transform.SetSiblingIndex(cursor-1);
        if(!g.gameObject.activeSelf)g.gameObject.SetActive(true);
        g.rectTransform.anchoredPosition=new P(r.x,-r.y);g.rectTransform.sizeDelta=r.size;
        return g;
    }
    void Box(Rect r,string c,float a=1,Texture tex=null){
        var g=Layout<RawImage>(r);g.texture=tex??Texture2D.whiteTexture;g.color=Hex(c,a);
    }
    void Fill(string c,float a=1)=>Box(new Rect(-2000,-1200,5600,3300),c,a);
    void Txt(Rect r,string s,int size=24,string c=Milk,TextAnchor align=Left,bool book=false,float alpha=1){
        var t=Layout<Text>(r);t.font=book?ink:slate;t.fontSize=size;t.color=Hex(c,alpha);t.alignment=align;t.text=s;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.supportRichText=false;t.lineSpacing=1.09f;
    }
    void Line(float x,float y,float w,string c=Dust,float a=.35f)=>Box(new Rect(x,y,w,1.6f),c,a);
    bool Tap(Rect r,string label,bool selected=false,bool scripted=false,int size=23){
        bool hot=r.Contains(pointer);Box(r,hot?Milk:selected?Mint:"23434C",hot||selected?.99f:.93f);
        if(!hot&&!selected)Box(new Rect(r.x,r.y,3,r.height),Mint,.58f);
        Txt(new Rect(r.x+16,r.y,r.width-32,r.height),label,size,hot||selected?Blue:Milk,Mid);
        bool hit=hot&&click||autoTest&&scripted&&panelAge>.65f&&Time.frameCount>lastTap+1;
        if(hit){lastTap=Time.frameCount;Sfx("button",.34f);}
        return hit;
    }
    void Paint(){
        ratio=Min(Screen.width/1600f,Screen.height/900f);
        if(ratio<=0)return;
        page.localScale=V.one*ratio;page.anchoredPosition=new P(-800,450)*ratio;
        P p=mouse==null?P.zero:mouse.position.ReadValue();
        pointer=new P(800+(p.x-Screen.width*.5f)/ratio,450+(Screen.height*.5f-p.y)/ratio);
        cursor=0;
        
        if(inPrologue)DrawPrologue();
        else if(popup!=""||paused){
            Shell();
            if(popup=="menu"&&dark>0)Fill("000000",dark);
        }
        
        else{
            if(panel.StartsWith("med_"))DrawClinic();else if(panel!="")DrawWork();else Hud();
            if(dark>0)Fill("000000",dark);
            if(subtitle!="") Caption();
        }
        for(int i=cursor;i<slots.Count;i++)if(slots[i].gameObject.activeSelf)slots[i].gameObject.SetActive(false);
    }
    void Caption(){
        int size=RoundToInt((frozen?36:29)*captionScale);
        if(!frozen){
            float w=Min(1340,Max(286,subtitle.Length*size+86));
            float h=subtitle.Length*size>1280?126:82;
            Box(new Rect(800-w/2,770-h/2,w,h),"071219",.83f);
            if(speaker!=""){
                if(inWard||inVault){
                    float nameWidth=Max(114,76+19*speaker.Length);
                    Box(new Rect(800-nameWidth/2,713-h/2,nameWidth,36),"071219",.82f);
                }
                Txt(new Rect(250,713-h/2,1100,inWard||inVault?36:54),"「 "+speaker+" 」",19,speaker=="她"?Rust:Mint,Mid);
            }
            Txt(new Rect(160,770-h/2,1280,h),subtitle,size,Milk,Mid,true);
        }else Txt(new Rect(90,390,1420,120),subtitle,size,lastAnswer?"FFFFFF":Milk,Mid,true);
    }
    void Hud(){
        NightHud();
        
        if(letters>0){Box(new Rect(-1600,-900,4800,900+51*letters),"000000");Box(new Rect(-1600,900-51*letters,4800,900),"000000");}
        if(chapterCard>0&&!frozen){
            float a=Clamp01(chapterCard);
            Box(new Rect(-40,118,553,119),"FFFFFF",.76f*a,shade);
            Box(new Rect(52,135,3,84),Rust,a);Txt(new Rect(76,130,540,35),Chapter(chapter)+"    /    0"+chapter,19,Rust,Left,false,a);
            Txt(new Rect(74,160,540,65),names[chapter],36,Milk,Left,true,a);
        }
        if(task!=""){
            float w=Min(1050,Max(325,task.Length*24+80));
            Box(new Rect(44,44,w,60),"081921",.81f);
            Box(new Rect(44,44,4,60),Mint);
            Txt(new Rect(65,44,w-28,60),task,22);
            if(inWard)Box(new Rect(1298,44,272,60),"081921",.76f);
            Txt(new Rect(1190,44,360,60),"TAB   记录     /     ESC   暂停",18,Milk,Right);
        }
        if(timeLeft>0){Box(new Rect(675,111,250,43),"081921",.9f);Txt(new Rect(680,111,240,43),(chasing?"应急门禁   ":"锁芯复位   ")+CeilToInt(timeLeft)+" 秒",23,Red,Mid);}
        if((roaming||freeLook)&&!frozen&&!framedThought){
            if(assist&&targets.Count>0){
                foreach(var f in targets){
                    if(f==chosen)continue;
                    V view=eye.WorldToScreenPoint(f.at);
                    P rel=new P(view.x-Screen.width*.5f,Screen.height*.5f-view.y)/ratio;
                    if(view.z<0){rel=-rel;if(rel.sqrMagnitude<.01f)rel=P.right;rel=rel.normalized*1800;}
                    float k=Max(1,Abs(rel.x)/718,Abs(rel.y)/323);
                    if(k>1&&targets.Count>1&&f!=targets[0])continue;
                    P c=new P(800,450)+rel/k;
                    float d=V.Distance(lens.position,f.at);
                    string sign=k>1?(rel.x>0?"›":"‹"):"◇";
                    if(inWard)Txt(new Rect(c.x-40,c.y-24,80,52),sign,k>1?32:24,Blue,Mid);
                    Txt(new Rect(c.x-40,c.y-26,80,52),sign,k>1?32:24,Rust,Mid);
                    if(!chasing&&(d>2.15f||k>1)){
                        if(inWard)Box(new Rect(c.x-31,c.y+18,62,28),"081921",.76f);
                        Txt(new Rect(c.x-70,c.y+13,140,38),CeilToInt(d)+" m",17,Milk,Mid);
                    }
                }
            }
            Box(new Rect(797,447,6,6),chosen==null?Milk:Rust);
        }
        // Leave the label below the exit reader's cross visible while holding E.
        float promptY=chapter==6&&chosen?.id=="exitScan"?650:514;
        if(prompt!=""){
            float width=walkingThought?628:450;
            Box(new Rect(800-width*.5f,promptY,width,52),"071C24",.92f);
            Txt(new Rect(800-width*.5f,promptY,width,52),prompt,22,Milk,Mid);
        }
        if(fill>0){Box(new Rect(650,promptY+60,300,4),Dust,.25f);Box(new Rect(650,promptY+60,300*fill,4),Rust);}
        if(aside!=""&&subtitle==""){
            Box(new Rect(266,754,1068,63),"071821",.81f);Txt(new Rect(280,754,1040,63),aside,23,Milk,Mid,true);
        }
        if(titleText!="")Txt(new Rect(100,375,1400,150),titleText,44,Milk,Mid,true);
    }
    string activeSetting;
    void ChapterMenu(){
        Txt(new Rect(194,211,1212,47),"任选一章开始，之后按顺序游玩。不会改动「继续」的存档。",23,Dust);
        for(int i=1;i<names.Length;i++){
            int index=i-1;
            var r=new Rect(194+index%2*620,286+index/2*99,592,82);
            bool hover=r.Contains(pointer);
            bool current=paused && i==chapter;
            Box(r,hover?Milk:"193843",.96f);
            Box(new Rect(r.x,r.y,4,r.height),current||hover?Rust:Mint);
            Txt(new Rect(r.x+28,r.y,108,r.height),Chapter(i),21,hover?Blue:current?Rust:Mint);
            Txt(new Rect(r.x+142,r.y,325,r.height),names[i],28,hover?Blue:Milk,Left,true);
            Txt(new Rect(r.x+466,r.y,95,r.height),current?"当前":"›",current?19:29,hover?Blue:current?Rust:Dust,Right);
            if(hover&&click || KeyDown((Key)((int)Key.Digit1+index))){
                SelectChapter(i);
                return;
            }
        }
        Line(194,697,1212);
        if(Tap(new Rect(194,735,406,60),"第七章   ·   直接进入档案库"))SelectChapter(7,true);
        Txt(new Rect(632,735,480,60),"数字键 1–8 也可快速选章",20,Dust);
    }
    void Shell(){
        var id=paused?overlay:popup;
        if(activeSetting!=null&&(id!="settings"||mouse==null||!mouse.leftButton.isPressed)){
            activeSetting=null;
            PlayerPrefs.Save();
        }
        if(id=="notes"){Notes();return;}
        if(id=="menu"){
            Box(new Rect(-Max(0,Screen.width/ratio*.5f-800),-400,Max(1,Screen.width/ratio*.5f-800)+970,1750),"FFFFFF",1,shade);
            Box(new Rect(-870,-440,1790,1800),"FFFFFF",.94f,shade);
            Box(new Rect(94,117,54,4),Rust);
            Txt(new Rect(92,133,560,38),"I N C U B A T I O N     /     夜 班",21,Rust);
            Txt(new Rect(80,176,690,151),"潜 伏 期",102,Milk,Left,true);
            Txt(new Rect(93,323,486,80),"雨已经下了七天。\n天亮以前，治好最后三名患者。",23,Milk,Left,true);
            int row=0;
            bool Option(string s){
                Rect rect=new Rect(92,442+row++*56,310,51);bool hover=rect.Contains(pointer);
                Txt(rect,(hover?"   ›   ":"")+s,hover?30:26,hover?Rust:Milk,Left,true);
                return dark<.75f&&hover&&click;
            }
            bool enter=dark<.75f&&KeyDown(Key.Enter);
            if(saved>0&&(Option("继续  ·  "+Chapter(saved))||enter))Begin(saved,true);
            else if(Option("开始游戏")||enter){if(saved>0)popup="restart";else Begin(1);}
            else if(Option("章节选择"))popup="chapters";
            else if(Option("设置"))popup="settings";
            else if(Option("制作名单"))popup="credit";
            else if(Option("退出"))Quit();
            Txt(new Rect(93,822,800,40),"架空科幻作品，文中疾病、制度与机构均为虚构",17,Dust);
            return;
        }
        Fill("07161D",id=="credit"&&end?1:.91f);
        string header=id switch{"chapters"=>"章节选择","settings"=>"设置","notes"=>"值班记录","credit"=>"潜 伏 期","restart"=>"重新开始",_=>"暂停"};
        Txt(new Rect(192,96,1216,83),header,53,Milk,Left,true);Line(194,193,1212,Rust);
        if(id=="pause"){
            Txt(new Rect(200,224,800,57),Chapter(chapter)+"   /   "+names[chapter],25,Rust);
            if(Tap(new Rect(200,310,420,62),"回到现场")){overlay="";SyncPause();}
            else if(Tap(new Rect(200,391,420,62),"设置"))overlay="settings";
            else if(Tap(new Rect(200,472,420,62),"本章重来"))RestartChapter();
            else if(Tap(new Rect(200,553,420,62),"章节选择"))overlay="chapters";
            else if(Tap(new Rect(200,634,420,62),"回到标题"))Begin(0);
            else if(Tap(new Rect(200,715,420,62),"退出游戏"))Quit();
            string skip="略过当前对白";
            string progress=chapterPlay?"自由选章中，不会改动「继续」的存档。":"章节开始时自动存档。";
            Txt(new Rect(750,290,661,407),"W A S D     移动       Shift     跑步       C     蹲下\n\n鼠标     环顾      右键     近看      E / 左键     操作\n\n空格     "+skip+"       Tab     记录\n\n"+progress,23,Dust);
            return;
        }
        if(id=="restart"){
            Txt(new Rect(199,292,1180,84),"从头开始会更新续玩位置。想保留原进度，请返回并选择「章节选择」。",27,Milk,Left,true);
            if(Tap(new Rect(200,455,412,73),"从头开始")) Begin(1);
        }else if(id=="chapters"){
            ChapterMenu();
        }else if(id=="settings"){
            void Scale(string label,float y,ref float value,float low,float high,float step,string key){
                const float start=878, width=418;
                var track=new Rect(start-15,y,width+30,56);
                bool hovered=track.Contains(pointer);
                float previous=value;
                if(Tap(new Rect(777,y,68,56),"－"))value=Max(low,value-step);
                if(Tap(new Rect(1329,y,68,56),"＋"))value=Min(high,value+step);
                if(hovered&&click)activeSetting=key;
                if(activeSetting==key)value=Lerp(low,high,InverseLerp(start,start+width,pointer.x));
                if(value!=previous)PlayerPrefs.SetFloat(key,value);
                float position=width*InverseLerp(low,high,value);
                string number=key=="look"?value.ToString("0.000"):RoundToInt(100*value)+"%";
                Txt(new Rect(204,y,365,56),label,25);
                Txt(new Rect(591,y,143,56),number,23,Mint,Right);
                Box(new Rect(start,y+25,width,6),Dust,.35f);
                Box(new Rect(start,y+25,position,6),Rust);
                Box(new Rect(start+position-6,y+13,12,30),hovered||activeSetting==key?Milk:Rust);
            }
            Scale("总音量",212,ref master,0,1,.1f,"gain");
            Scale("配音音量",281,ref dialogueGain,0,1,.1f,"dialog_gain");
            Scale("音乐音量",350,ref musicGain,0,1,.05f,"music_gain");
            Scale("转身灵敏度",419,ref sensitivity,.035f,.235f,.02f,"look");
            Scale("字幕大小",488,ref captionScale,.8f,1.4f,.1f,"type");
            Line(204,562,1193);
            if(Tap(new Rect(204,596,377,62),"方位提示     "+(assist?"开":"关"))){assist=!assist;PlayerPrefs.SetInt("guide",assist?1:0);}
            if(Tap(new Rect(612,596,377,62),"减少晃动     "+(reduced?"开":"关"))){reduced=!reduced;PlayerPrefs.SetInt("reduce",reduced?1:0);}
            if(Tap(new Rect(1020,596,377,62),Screen.fullScreen?"窗口显示":"全屏显示"))Screen.fullScreen=!Screen.fullScreen;
            if(click)PlayerPrefs.Save();
        }else{
            Txt(new Rect(200,219,1168,112),!end?"雨已经下了七天。\n天亮以前，治好最后三名患者。":"潜伏期",35,Milk,Left,true);
            Txt(new Rect(204,338,1168,44),end?"48 小时创作    /    命题「我爱你」":"48 小时创作",22,Rust);
            void Credit(float y,string role,string people){
                Txt(new Rect(204,y,306,46),role,22,Dust);
                Txt(new Rect(534,y,862,46),people,23,Milk);
            }
            Credit(389,"故事与概念设计","《潜伏期》创作组");
            Credit(432,"美术、程序与演出","Codex 协作");
            Credit(475,"角色配音与档案录音","千问语音合成");
            Credit(518,"社区广播","千问语音合成与 Sound");
            Credit(561,"钢琴配乐","《交班前》  /  OpenAI Sound");
            Credit(604,"音效","Freesound  /  PDSounds  /  CC0 音效库");
            Credit(647,"字体","Noto Sans SC  /  Noto Serif SC");
            Line(204,703,1193);
            Txt(new Rect(204,735,820,60),"许可与来源见随附的 Notices 文件夹。",20,Dust);
        }
        if(Tap(new Rect(1165,735,232,60),end?"回到标题":"返回")||(!paused&&KeyDown(Key.Escape))){
            if(end)Begin(0);else if(paused){overlay=id=="settings"||id=="chapters"?"pause":"";SyncPause();}else popup="menu";
        }
    }
    void Quit(){Application.Quit();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
        #endif
    }
}
