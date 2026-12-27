using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class RainGame {
    // Left and right share a shuffle history between the two walkers, so they
    // can't play the very same take on top of each other in the hallway.
    readonly System.Random fieldRng=new System.Random();
    readonly Dictionary<string,int> lastSound=new();
    readonly AudioSource[] footChannels=new AudioSource[6];
    readonly int[] recentSteps=new int[6];
    int footChannel,playerFoot,guardianFoot;
    float toStep,stationary;
    AudioSource panOil;
    float panTarget;
    float Variation(float min,float max)=>Lerp(min,max,(float)fieldRng.NextDouble());
    int NextTake(string group,int count){
        if(count<=1)return 1;
        if(!lastSound.TryGetValue(group,out int prev))prev=count;
        int next=fieldRng.Next(1,count);
        if(next>=prev)next++;
        lastSound[group]=next;return next;
    }
    readonly Dictionary<string,AudioClip[]> propTakes=new();
    readonly AudioClip[,] stepTakes=new AudioClip[3,8];
    static readonly string[] surfaces={"home","hall","wet"};
    void SetupFoley(){
        var steps=new Dictionary<string,AudioClip>();
        foreach(var c in Resources.LoadAll<AudioClip>("Steps"))steps.Add(c.name,c);
        for(int floor=0;floor<3;floor++){
            for(int take=0;take<8;take++)
                stepTakes[floor,take]=steps[surfaces[floor]+(take+1).ToString("00")];
        }
        var props=Resources.LoadAll<AudioClip>("Objects");
        foreach(var clip in props)sounds[clip.name]=clip;
        foreach(var clip in props){
            if(char.IsDigit(clip.name[clip.name.Length-1]))continue;
            var takes=new List<AudioClip>{clip};
            for(int i=2;sounds.TryGetValue(clip.name+i,out var variant);i++)takes.Add(variant);
            propTakes.Add(clip.name,takes.ToArray());
        }
        for(int i=0;i<footChannels.Length;i++)footChannels[i]=Channel("落脚 "+i);
        panOil=Channel("煎锅");panOil.clip=sounds["spritz"];
    }
    void Sfx(string key,float gain=.5f){
        if(mute || (paused&&key=="button") || !sounds.TryGetValue(key,out var clip))return;
        if(propTakes.TryGetValue(key,out var group)){
            clip=group[NextTake(key,group.Length)-1];
            gain*=Variation(.91f,1.04f);
        }
        if(key=="button"||key=="ding"||key=="deny")gain*=.58f;
        if(key=="buzz")gain*=.7f;
        fx.PlayOneShot(clip,gain);
        if(autoTest && key=="knock")
            TraceRehearsal($"KNOCK {chapter} {clip.name} {clip.samples} {clip.frequency}");
    }
    void StartFrying(float elapsed=0){
        if(mute)return;
        panTarget=.52f;
        if(elapsed>0&&panOil.isPlaying)return;
        // Return to the sizzle at the same stage of cooking, without a second pan hit.
        panOil.volume=elapsed>0?0:panTarget;
        panOil.time=elapsed;
        panOil.Play();
    }
    void EaseFrying(float dt){
        if(!panOil.isPlaying)return;
        panOil.volume=MoveTowards(panOil.volume,panTarget,dt*2.95f);
        if(panOil.volume<=0)panOil.Stop();
    }
    void Footfall(int floor,bool adult,float gain,float pan){
        if(mute)return;
        int side=(adult?guardianFoot++:playerFoot++)&1;
        int family=floor*2+side;
        int take=fieldRng.Next(3);
        if(recentSteps[family]==0)take=fieldRng.Next(4);
        else if(take>=recentSteps[family]-1)take++;
        recentSteps[family]=take+1;
        var source=footChannels[footChannel++%footChannels.Length];
        var clip=stepTakes[floor,2*take+side];
        source.clip=clip;
        source.pitch=Variation(.986f,1.014f)*(adult?.949f:1);
        source.panStereo=adult?pan:(side==0?-.065f:.065f);
        source.volume=gain*Variation(.89f,1.03f)*(DialogueAudible&&IsSpeaking?.82f:1);
        source.Play();
        if(autoTest)TraceRehearsal($"STEP {(adult?"adult":"child")} {clip.name} {source.volume:F3}");
    }
    void TrackWalk(float traveled,float dt,bool crouch){
        if(dt<=0 || traveled<.10f*dt || traveled>dt*(SprintSpeed+.5f)+.05f){
            stationary+=dt;
            if(stationary>.22f)toStep=.20f;
            return;
        }
        stationary=0;
        float speed=traveled/dt;
        // Lengthen the stride at a sprint without speeding up the camera shake.
        bob+=Min(speed,BobSpeedLimit)*dt*4;
        toStep-=traveled;
        if(toStep>0)return;
        float run=InverseLerp(2.35f,4.45f,speed);
        int floor=street?2:inVault||inWard||inTransit?1:0;
        float volume=crouch?.13f:Lerp(street?.325f:.28f,street?.415f:.35f,run);
        Footfall(floor,!fromBed,volume*Lerp(.48f,1,InverseLerp(.15f,1.15f,speed)),0);
        float stride=crouch?.73f:Max(Lerp(1.025f,1.26f,run),speed/3.7f);
        toStep=Max(.12f,toStep+stride*Variation(.955f,1.045f));
    }
    void HearGuardian(Vector3 feet,float gain){
        Vector3 relative=feet-lens.position;
        float pan=Vector3.Dot(relative.normalized,lens.right)*.61f;
        Footfall(0,true,gain,pan);
    }
}
