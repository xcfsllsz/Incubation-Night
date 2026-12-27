using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class RainGame {
    // Keep the page still as it fills, including the empty columns to the left.
    static readonly (int x, string words)[] openingColumns={
        (1130,"二三七一年　第七环区"),
        (998,"这里的人都戴着腕带。"),
        (916,"感染后，绿灯就会变红。"),
        (794,"疫情刚开始时，我问过一个病人。"),
        (712,"「您什么时候开始不舒服的？」"),
        (590,"他低头看了看手腕。"),
        (508,"「我没病啊。我就是想见她。」")
    };
    const float openingLead=.8f, inkTime=.095f, openingFade=.9f;
    bool prologuePlayed,inPrologue;
    float openingAge,openingFadeAt;
    readonly List<(Rect cell,string glyph,int size,float start)> openingInk=new();
    bool OpeningCheck=>autoTest&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-openingcheck")>=0;

    void SetOpeningType(){
        float at=openingLead;
        for(int col=0;col<openingColumns.Length;col++){
            var (x,words)=openingColumns[col];
            int size=col==0?33:39;
            float y=135;
            foreach(char c in words){
                if(c=='　'){y+=33;at+=.23f;continue;}
                // The ink font includes upright CJK corner brackets and punctuation.
                string glyph=c switch {
                    '，'=>"︐",'。'=>"︒",'？'=>"︖",'「'=>"﹁",'」'=>"﹂",_=>c.ToString()
                };
                openingInk.Add((new Rect(x-30,y-30,60,60),glyph,size,at));
                y+=size+6;
                at+=c switch {'，'=>.24f,'。' or '？'=>.36f,_=>.108f};
            }
            at+=col switch {0 or 2 or 5=>.46f,_=>.19f};
        }
        openingFadeAt=at+3.1f;
    }

    void DrawPrologue(){
        Fill("000000");
        float fade=1-SmoothStep(0,1,InverseLerp(openingFadeAt,openingFadeAt+openingFade,openingAge));
        foreach(var letter in openingInk){
            if(letter.start>=openingAge)break;
            float alpha=fade*Clamp01((openingAge-letter.start)/inkTime);
            Txt(letter.cell,letter.glyph,letter.size,letter.size==33?"A4B7BC":"F1EBDD",Mid,true,alpha);
        }
    }

    IEnumerator Prologue(){
        prologuePlayed=inPrologue=loading=true;
        SetCursor(false);
        SetOpeningType();
        LogCheck("PROLOGUE BEGIN");
        if(autoTest)yield return Shot("00_Black");
        bool capture=OpeningCheck,first=false,full=false;
        int frame=0;
        while(openingAge<openingFadeAt+openingFade+.12f){
            if(capture){
                if(frame%120==0)LogCheck("PROLOGUE FRAME "+frame);
                yield return Shot($"00_Reel_{frame:D4}");
                openingAge=++frame/30f;
            }else{
                yield return null;
                if(!autoTest&&!Application.isFocused)continue;
                // Don't let startup stalls reveal a whole column in one frame.
                openingAge+=Min(.1f,Time.deltaTime);
            }
            if(autoTest&&!first&&openingAge>=openingLead+inkTime){
                first=true;
                float now=openingAge;
                openingAge=openingLead+inkTime;
                yield return Shot("00_First");
                openingAge=now;
            }
            if(autoTest?alternate&&first:KeyDown(Key.Space)||KeyDown(Key.Escape)){
                LogCheck("PROLOGUE SKIP");
                break;
            }
            if(autoTest&&!full&&openingAge>=openingInk[^1].start+inkTime){
                full=true;
                yield return Shot("00_Story");
            }
        }
        openingAge=openingFadeAt+openingFade;
        if(autoTest)yield return Shot("00_Clear");
        // Place keeps input locked until the title scene is ready.
        inPrologue=false;
        openingInk.Clear();
        LogCheck("PROLOGUE END");
    }
}
