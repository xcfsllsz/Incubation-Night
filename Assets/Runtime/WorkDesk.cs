using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using P=UnityEngine.Vector2;

public partial class RainGame {
    int index,grab=-1,lastTap,completeMask;
    float panelAge,errorTime;
    bool dismissed,chasing,film;
    P[] piece=new P[6];
    P grabOffset;
    static readonly int[] order={3,1,5,2,4,0};
    void Reject(string s){msg=s;Sfx("deny",.23f);errorTime=3.6f;}
    P Slot(int i)=>new P(488+(i%3)*208,229+(i/3)*208)-P.one*16.64f;
    void Puzzle(){
        Fill("081820",.964f);
        Txt(new Rect(445,50,710,85),"把那一天拼回去",38,Milk,Mid,true);
        Txt(new Rect(455,135,690,56),"按住纸片拖到中央    /    "+index+" 片已归位",22,Dust,Mid);
        Box(new Rect(483,224,634,426),"243941",1);
        for(int i=0;i<6;i++)Box(new Rect(Slot(i)+P.one*17,P.one*206),"06121B",.52f);
        // Feed the same hit test, drag offset and release code when rehearsing.
        P point=pointer;
        bool down=click,held=holding;
        if(autoTest&&index<6) {
            int target=order[index];
            float t=panelAge-1.4f-index*.86f;
            down=t>=0&&grab<0;held=down||t<.64f;
            P home=new P(order[target]<3?165:1195,83+255*(order[target]%3));
            point=(down?home:P.Lerp(home,Slot(target),Clamp01(t/.53f)))+new P(124,97);
        }
        if(down&&grab<0)for(int i=5;i>=0;i--){
            if((completeMask&(1<<i))==0&&new Rect(piece[i]+P.one*15,P.one*210).Contains(point)){
                grab=i;grabOffset=point-piece[i];Sfx("paper",.3f);break;}}
        if(grab>=0){
            P pos=point-grabOffset;piece[grab]=new P(Clamp(pos.x,8,1350),Clamp(pos.y,8,650));
            if(!held){
                if(P.Distance(piece[grab],Slot(grab))<86)SnapPiece(grab);
                else {piece[grab]=new P(order[grab]<3?165:1195,83+255*(order[grab]%3));Reject("撕痕没有对齐。");}
                grab=-1;
            }
        }
        for(int i=0;i<6;i++)if(i!=grab)Box(new Rect(piece[i],P.one*241.28f),"FFFFFF",1,scraps[i]);
        if(grab>=0)Box(new Rect(piece[grab],P.one*241.28f),"FFFFFF",1,scraps[grab]);
        if(index==6){
            Txt(new Rect(352,655,896,54),"纸上有铅笔压痕。字已经被擦掉了。",21,Dust,Mid,true);
            if(Tap(new Rect(583,722,434,72),"抚平折痕",false,true))dismissed=true;
        }
        else Txt(new Rect(436,684,733,61),errorTime>0?msg:"阳光在右上角。",22,Milk,Mid,true);
    }
    void SnapPiece(int i){
        completeMask|=1<<i;piece[i]=Slot(i);index++;LogCheck("PIECE "+index);Sfx("paper",.38f);errorTime=0;
    }
}

