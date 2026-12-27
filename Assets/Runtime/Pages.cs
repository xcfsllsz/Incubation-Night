using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using P=UnityEngine.Vector2;

public partial class RainGame {
    int[] wheels=new int[4];
    void ResetWork(){
        ResetPursuit();
        errors=notepage=index=completeMask=0;grab=-1;alarmFlash=scanAge=panelAge=errorTime=0;
        ResetReview();scanning=dismissed=false;lastTap=Time.frameCount;med=null;
    }
    IEnumerator Page(string key){
        leafNo=fileNo=0;changedSheet=stagedBack=false;
        panel=key;index=completeMask=0;grab=-1;errorTime=panelAge=0;msg="";
        lastTap=Time.frameCount;dismissed=false;
        wheels=key=="match"?new[]{0,5,2,0}:new[]{0,2,2,0};
        for(int i=0;i<6;i++)piece[i]=new P(order[i]<3?165:1195,83+255*(order[i]%3));
        LogCheck("PANEL "+key);yield return Shot("UI_"+key);
        do{
            yield return null;if(paused)continue;
            if(changedSheet){
                changedSheet=false;
                string pageID=leafNo==0?"back":leafNo<post[key].Length?(leafNo+1).ToString():
                    key=="receipts"?(fileNo+1)+"book":"dial";
                LogCheck("LEAF "+key+" "+pageID);
                yield return Shot("UI_"+key+"_"+pageID);
            }
            panelAge+=Time.deltaTime;errorTime-=Time.deltaTime;
        }while(!dismissed);
        if(Readable&&!log.copies.Contains(key))log.copies.Add(key);
        if(key=="pieces")yield return Shot("05_Restored");
        panel="";blockInput=true;msg="";yield return null;
    }
    void DrawWork(){
        if(Readable)ReadFile();
        else if(panel=="pieces")Puzzle();
        else DrawReview();
    }
}
