using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class RainGame {
    int[] wheels=new int[4];
    void ResetWork(){
        ResetPursuit();
        errors=notepage=0;panelAge=errorTime=0;
        ResetReview();dismissed=false;lastTap=Time.frameCount;med=null;
    }
    IEnumerator Page(string key,params int[] narration){
        leafNo=fileNo=0;changedSheet=stagedBack=false;
        panel=key;errorTime=panelAge=0;msg="";
        lastTap=Time.frameCount;dismissed=false;
        wheels=key=="match"?new[]{0,5,2,0}:new[]{0,2,2,0};
        LogCheck("PANEL "+key);yield return Shot("UI_"+key);
        // Leave the actual document on screen while the doctor reads it.
        foreach(int line in narration)yield return Say(line);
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
        panel="";blockInput=true;msg="";yield return null;
    }
    void DrawWork(){
        if(Readable)ReadFile();
        else if(panel=="keepsake")DrawKeepsake();
        else DrawReview();
    }
}
