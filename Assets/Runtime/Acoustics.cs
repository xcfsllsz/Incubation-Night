using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class RainGame {
    [System.Serializable] class Cue { public string id,text,role; }
    [System.Serializable] class Sheet { public Cue[] lines; }
    readonly Dictionary<string,Cue> script=new();
    readonly Dictionary<string,AudioClip> dialogue=new(), sounds=new();
    AudioSource fx,voices,rain,mechanical,draft,pulse,air,hiss,speech;
    AudioSource[] environment;
    bool mute,holdingBreath;
    float distress,paDelay,dialogueGain;
    bool DialogueAudible=>dialogueGain>.01f;
    bool IsSpeaking=>speech && speech.isPlaying && (!autoTest || soundCheck);
    AudioSource Channel(string name,string clip=null){
        var s=Node<AudioSource>(name,transform);s.playOnAwake=false;s.volume=0;
        if(clip!=null){s.loop=true;s.clip=sounds[clip];}
        return s;
    }
    void SetupSound(){
        foreach(var s in Resources.LoadAll<AudioClip>("Foley"))sounds[s.name]=s;
        foreach(var s in Resources.LoadAll<AudioClip>("Air"))sounds[s.name]=s;
        SetupFoley();
        foreach(var s in Resources.LoadAll<AudioClip>("Dialogue"))dialogue.Add(s.name,s);
        var sheet=JsonUtility.FromJson<Sheet>(Resources.Load<TextAsset>("Cues").text);
        foreach(var line in sheet.lines){
            script.Add(line.id,line);
            
        }
        dialogueGain=Clamp01(PlayerPrefs.GetFloat("dialog_gain",1));
        speech=Channel("对白");speech.priority=4;
        fx=Channel("近景");voices=Channel("社区");voices.volume=.5f;fx.volume=1;
        rain=Channel("窗","rain_window");mechanical=Channel("垂井","room");draft=Channel("过境","wind");pulse=Channel("心率","heart");air=Channel("换气","breath");hiss=Channel("记录仪","static");
        var world=new List<AudioSource>{fx,voices,rain,mechanical,draft,pulse,air,hiss,panOil};
        world.AddRange(footChannels);environment=world.ToArray();
    }
    void StopSpeech(){
        speech.Stop();speech.clip=null;
        if(she)she.Speak(0);
    }
    float PlaySpeech(string id){
        StopSpeech();
        // Muting the world leaves only the two dry recordings in the dark.
        bool black=frozen && chapter==8 && (id=="n810" || id=="n811");
        if((mute&&!black)||!dialogue.TryGetValue(id,out var clip)){
            Debug.LogError("Unavailable cue "+id);return 0;
        }
        voices.Stop();
        paDelay=Max(paDelay,id=="n102"?20:5);
        speech.clip=clip;speech.volume=dialogueGain;speech.Play();
        if(autoTest)TraceRehearsal($"VOICE {id} {clip.length:F3} worldOff={mute} dry={System.Array.TrueForAll(environment,s=>!s.isPlaying)}");
        return clip.length;
    }
    void StopPressure(){distress=0;holdingBreath=false;}
    void CutAudio(){mute=true;holdingBreath=false;panTarget=0;StopSpeech();foreach(var s in environment)s.Stop();}
    void Soundscape(bool on){
        if(!on){CutAudio();return;}
        mute=false;voices.Stop();paDelay=street?3:chapter==1?24:12;
        rain.clip=sounds[street?"rain_open":"rain_window"];
        foreach(var s in new[]{rain,mechanical,draft,pulse,air,hiss})if(!s.isPlaying){
            s.volume=0;
            if(s!=air&&s!=pulse)s.time=Variation(0,Max(0,s.clip.length-.25f));
            s.Play();
        }
        AudioListener.volume=master;
    }
    void Mix(){
        AudioListener.volume=master;speech.volume=dialogueGain;
        if(mute)return;
        float dt=Time.unscaledDeltaTime;
        EaseFrying(dt);
        bool sunlit=chapter==8&&inWard;
        if(street&&panel==""&&popup==""&&
                subtitle==""&&!IsSpeaking&&dark<.1f){
            paDelay-=Time.deltaTime;
            if(paDelay<=0){voices.clip=sounds[street?"spray":"loud"];voices.Play();paDelay=street?Variation(22,28):Variation(23,35);}
        }
        voices.volume=dialogueGain*(street?.47f:.29f);
        float duck=panel=="clearance"?.047f:!DialogueAudible?1:voices.isPlaying?.59f:IsSpeaking?.52f:1;
        void Ease(AudioSource s,float target){s.volume=MoveTowards(s.volume,duck*target,dt*(s.volume>duck*target?1.2f:.46f));}
        Ease(rain,inTransit||sunlit?0:inVault?.05f:inWard?.11f:street?.32f:night?.14f:.20f);
        Ease(mechanical,inTransit?.29f:sunlit?.041f:inVault?.20f:inWard?.18f:street?.07f:.145f);
        Ease(draft,street?.23f:night?.033f:.025f);
        Ease(pulse,distress*.48f);Ease(air,holdingBreath?0:distress*.39f);
        Ease(hiss,film?.092f:0);
    }
}
