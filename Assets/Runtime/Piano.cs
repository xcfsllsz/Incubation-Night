using UnityEngine;
using static UnityEngine.Mathf;

public partial class RainGame {
    const float DefaultMusicGain=.65f;
    AudioSource piano;
    float musicGain,pianoLevel,phraseHold,pianoRest;
    int pianoCursor;
    bool pianoPlaying;

    void SetupPiano(){
        musicGain=Clamp01(PlayerPrefs.GetFloat("music_gain",DefaultMusicGain));
        piano=Channel("交班前");
        piano.clip=Resources.Load<AudioClip>("Music/BeforeHandover");
        piano.spatialBlend=0;
        piano.priority=96;
        if(!piano.clip)Debug.LogError("Missing piano recording: Music/BeforeHandover");
    }

    // Cue the music by location. In the home only the present-day search
    // carries piano. In the archive it enters after the historical footage.
    void CuePiano(int renderChapter){
        pianoLevel=chapter switch {
            0=>.43f,
            1 when street=>.36f,
            // Keep headroom for the quieter voices behind the intercom glass.
            1 or 3 or 4=>.185f,
            5 when renderChapter==7=>.27f,
            7 when inVault && log.admitted=>.20f,
            _=>0
        };
        phraseHold=0;
        if(autoTest && pianoLevel>0)
            TraceRehearsal($"PIANO chapter={chapter} level={pianoLevel:F2} cursor={pianoCursor}");
    }

    // Scene changes stop all audio. Continue the same performance after
    // loading so the opening bars don't repeat on every doorway.
    void RememberPiano(){
        if(piano.isPlaying)pianoCursor=piano.timeSamples;
        pianoPlaying=false;
        piano.volume=0;
    }

    void MixPiano(float dt){
        if(!piano.clip)return;
        if(pianoPlaying && !piano.isPlaying){
            pianoPlaying=false;pianoCursor=0;
            pianoRest=chapter==0?4:25;
        }
        pianoRest=Max(0,pianoRest-dt);
        // Hold the quieter level across breaths and short gaps between lines.
        // Talk keeps the clip assigned through its subtitle's reading time.
        if(DialogueAudible && (speech.clip||voices.isPlaying))phraseHold=.75f;
        else phraseHold=Max(0,phraseHold-dt);
        float level=pianoLevel;
        if(inTransit||chasing||film||frozen||panel=="clearance")level=0;
        else if(intercomBed!=0)level*=.22f;
        else if(phraseHold>0)level*=.32f;

        if(!pianoPlaying){
            if(level<=0||musicGain<=0||pianoRest>0||dark>.95f)return;
            piano.timeSamples=Clamp(pianoCursor,0,piano.clip.samples-1);
            piano.volume=0;
            piano.Play();
            pianoPlaying=true;
        }
        float target=musicGain*level*(1-dark*dark);
        float rate=target>piano.volume?1.1f:dark>.15f||phraseHold>0?11f:3.6f;
        piano.volume=Lerp(piano.volume,target,1-Exp(-rate*dt));
        if((level<=0||musicGain<=0)&&piano.volume<.0001f){
            RememberPiano();
            piano.Stop();
        }
    }
}
