using UnityEngine;

public partial class RainGame {
    int lastTap;
    float panelAge,errorTime;
    bool dismissed,chasing,film,inspectCuff;
    void Reject(string s){msg=s;Sfx("deny",.23f);errorTime=3.6f;}
    void DrawKeepsake(){
        Fill("07131B",.91f);
        Box(new Rect(360,54,900,600),"03090F",.65f);
        Box(new Rect(350,42,900,600),"FFFFFF",1,drawing);
        Txt(new Rect(218,664,1164,54),"画里我穿着这件红外套，一只手拿风车，一只手牵着她。",27,Milk,Mid,true);
        Txt(new Rect(218,717,1164,42),"纸背上有几行很浅的铅笔印，已经看不清了。",21,Dust,Mid);
        if(Turn(new Rect(369,787,407,68),"E    看看外套的袖口",!alternate,PaperReady)||NextLeaf){
            inspectCuff=true;dismissed=true;
        }else if(Turn(new Rect(821,787,407,68),"收好画",alternate,PaperReady)){
            inspectCuff=false;dismissed=true;
        }
    }
}
