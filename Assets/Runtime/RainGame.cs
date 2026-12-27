using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class RainGame:MonoBehaviour {
    Camera eye;
    Transform lens,body,hand;
    CharacterController motor;
    Light sun;
    Volume lensFx;
    VolumeProfile profile;
    RoomLayer room;
    House H=>room.home;
    Ward W=>room.ward;
    bool inWard,fromBed,soundCheck;
    float eyes=>fromBed?1.22f:1.61f;
    Guardian she;
    static V Up=>V.up;
    static V v(float x,float y,float z)=>new V(x,y,z);
    static Color Hex(string c,float a=1){ColorUtility.TryParseHtmlString("#"+c,out var t);t.a=a;return t;}
    static float Dist(V a,V b){a.y=b.y;return V.Distance(a,b);}
    static Keyboard kb=>Keyboard.current;
    static Mouse mouse=>Mouse.current;
    static bool KeyDown(Key k)=>kb!=null&&kb[k].wasPressedThisFrame;
    static bool KeyHeld(Key k)=>kb!=null&&kb[k].isPressed;
    bool press=>!blockInput&&(KeyDown(Key.E)||click);
    bool holding=>!paused&&!blockInput&&(KeyHeld(Key.E)||(mouse!=null&&mouse.leftButton.isPressed));
    bool click=>mouse!=null&&mouse.leftButton.wasPressedThisFrame;
    bool paused=>overlay!="";
    bool loading,blockInput;
    bool roaming,freeLook,frozen,end,autoTest,ran,night,street,inVault,inTransit;
    string overlay="",popup="",task="",subtitle="",speaker="",prompt="",aside="",panel="",msg="",mark="",titleText="";
    float yaw,pitch,bob,dark,letters,zoom=62,asideTime,lookX,lookY,fill,timeLeft,cutTime,chapterCard,elapsed;
    int chapter,errors;
    int saved=>autoTest?0:Clamp(PlayerPrefs.GetInt("custody4.part"),0,8);
    float sensitivity,master,captionScale;
    bool assist,reduced;
    [Serializable] public class Journal { public List<string> lines=new(); public List<string> copies=new();public bool kept,admitted; public int treated; }
    Journal log=new();
    static readonly string[] names={"","夜班调令","一件外套","旧住院部","第七个孩子","墙的另一边","第三例干预","封锁","最后的复检"};
    static readonly string[] numbers={"","一","二","三","四","五","六","七","终"};
    static string Chapter(int i)=>i==8?"尾声":"第"+numbers[i]+"章";
    static T Node<T>(string n,Transform parent=null) where T:Component{
        var g=new GameObject(n);g.transform.SetParent(parent,false);return g.AddComponent<T>();
    }
    void Awake(){
        Application.runInBackground=true; Application.targetFrameRate=75;
        QualitySettings.vSyncCount=0;
        sensitivity=PlayerPrefs.GetFloat("look",.095f); master=PlayerPrefs.GetFloat("gain",.85f);
        captionScale=PlayerPrefs.GetFloat("type",1); assist=PlayerPrefs.GetInt("guide",1)>0;reduced=PlayerPrefs.GetInt("reduce",0)>0;
        eye=Node<Camera>("视点",transform);lens=eye.transform;eye.tag="MainCamera";
        eye.backgroundColor=Color.black;
        eye.clearFlags=CameraClearFlags.SolidColor;eye.farClipPlane=360;eye.nearClipPlane=.025f;eye.allowHDR=true;
        eye.gameObject.AddComponent<AudioListener>();
        var data=eye.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality=AntialiasingQuality.High;
        motor=Node<CharacterController>("寄居人",transform);body=motor.transform;
        motor.radius=.235f;motor.height=1.72f;motor.center=Up*.87f;motor.skinWidth=.023f;motor.stepOffset=.18f; motor.enabled=false;
        sun=Node<Light>("塔隙的光",transform);sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
        sun.shadowStrength=.87f;sun.shadowBias=.025f;sun.shadowNormalBias=.14f;
        lensFx=Node<Volume>("显影",transform);lensFx.isGlobal=true;lensFx.priority=99;
        profile=lensFx.profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom=profile.Add<Bloom>();bloom.intensity.Override(.23f);bloom.threshold.Override(1.1f);bloom.scatter.Override(.54f);
        var split=profile.Add<SplitToning>();split.shadows.Override(Hex("707F88"));split.highlights.Override(Hex("897F78"));
        var vignette=profile.Add<Vignette>();vignette.intensity.Override(.23f);vignette.smoothness.Override(.45f);
        profile.Add<ColorAdjustments>();
        SetupUI();SetupSound();SetupTest();
        Begin(0);
    }
    void OnDestroy(){
        if(schoolDrawings)Destroy(schoolDrawings);
        Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;AudioListener.pause=false;AudioListener.volume=1;
    }
    void SetCursor(bool visible){
        if(autoTest)return;
        var mode=visible?CursorLockMode.None:CursorLockMode.Locked;
        if(Cursor.lockState!=mode) Cursor.lockState=mode;
        Cursor.visible=visible;
    }
    bool resumeArchive;
    void Begin(int from,bool continuing=false,Journal visit=null,bool archive=false){
        chapterPlay=visit!=null;
        chapterSnapshot=null;
        resumeArchive=from==7&&(chapterPlay?archive:continuing&&PlayerPrefs.GetInt("custody4.escapeDone",0)==1);
        intercomBed=0;StopAllCoroutines();Time.timeScale=autoTest&&!soundCheck?5:1;AudioListener.pause=false;CutAudio();
        overlay=popup=panel=task=subtitle=speaker=prompt=aside=msg=mark=titleText="";
        end=ran=frozen=lastAnswer=freeLook=roaming=walkingThought=framedThought=readingSignOut=false;releaseView=0;
        dark=1;letters=fill=timeLeft=chapterCard=0;targets.Clear();chosen=null;
        titleText="";StopPressure();film=fromBed=chasing=false; ResetWork();chapter=from;
        log=visit??ReadChapter(from,resumeArchive)??new Journal();
        // A missing or incomplete chapter snapshot must never bypass a patient.
        int required=PriorTreatments(from);
        if((log.treated&required)!=required||(from==8&&!log.admitted)){from=chapter=1;resumeArchive=false;log=new Journal();}
        log.lines??=new List<string>();log.copies??=new List<string>();
        // Old chapter saves keep the notebook text, unlike the live document copies.
        log.copies.RemoveAll(id=>id=="letter");
        log.lines.RemoveAll(line=>line?.StartsWith("第二段录音同样")==true||
                                  line?.StartsWith("口袋里的转录副本响了")==true||
                                  line?.StartsWith("十七天前，分配中心")==true||
                                  line?.StartsWith("她说腕带亮红灯那天")==true);
        if(from>=5&&!log.lines.Contains(DrawingNote)){
            int guardian=log.lines.FindIndex(line=>line?.StartsWith("017 照顾了我")==true);
            if(guardian>=0)log.lines.Insert(guardian+1,DrawingNote);
        }
        for(int i=0;i<log.lines.Count;i++){
            string line=log.lines[i];
            if(line?.StartsWith("入院检测阴性。工号 0712。")==true)log.lines[i]=CheckInNote;
            else if(line?.StartsWith("每天按时上班，按时回家。")==true)log.lines[i]=RoutineNote;
            else if(line?.StartsWith("她只说过一次冷，")==true)log.lines[i]=CoatNote;
            else if(line?.StartsWith("三份复检单都是阴性。警报响的时候")==true)log.lines[i]=ExitNote;
            else if(line?.StartsWith("我在北环综合门诊当医生。调度室驳回")==true)log.lines[i]=TransferNote;
            else if(line?.StartsWith("009 昨天才得知有人为她交了")==true||
                    line?.StartsWith("009 昨天收到八封旧信。")==true)log.lines[i]=TeacherNote;
            else if(line?.StartsWith("009 复检阴性。明早她能照常")==true)log.lines[i]=TeacherFollowUp;
        }
        StartCoroutine(Route(from));
    }
    IEnumerator Route(int from){
        if(soundCheck){yield return CheckMix();yield break;}
        if(autoTest&&Array.IndexOf(Environment.GetCommandLineArgs(),"-archivecheck")>=0){
            chapter=7;log.treated=7;resumeArchive=true;log.kept=!alternate;
            LogCheck("CHAPTER 7");yield return Standards();
            yield return Fade(1,.45f);chapter=8;LogCheck("CHAPTER 8");
            yield return Custody();yield return TestDone();yield break;
        }
        if(autoTest&&Array.IndexOf(Environment.GetCommandLineArgs(),"-wardcheck")>=0){
            chapter=6;log.treated=3;
            LogCheck("CHAPTER 6");yield return Intervene();
            yield return Fade(1,.45f);chapter=7;LogCheck("CHAPTER 7");
            yield return Pursuit();yield return TestDone();yield break;
        }
        if(autoTest&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-homecheck")>=0){
            chapter=5;log.treated=3;
            LogCheck("CHAPTER 5");yield return ReturnHome();yield return TestDone();yield break;
        }
        if(autoTest&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-teachercheck")>=0){
            chapter=3;log.treated=1; // The previous patient has already been treated.
            LogCheck("CHAPTER 3");yield return ConsultTeacher();yield return TestDone();yield break;
        }
        if(autoTest&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bedcheck")>=0){
            chapter=8;yield return Bedside();yield return TestDone();yield break;
        }
        if(autoTest&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-pursuitcheck")>=0){
            chapter=7; yield return Pursuit(); yield return TestDone();yield break;
        }
        if(autoTest&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-papercheck")>=0){
            yield return InspectPages();yield break;
        }
        if(from==0){
            if(!prologuePlayed)yield return Prologue();
            yield return Place("Ward",true);
            MenuShot(); popup="menu"; Soundscape(true);yield return Fade(0,1.25f);
            if(autoTest){
                yield return Shot("00_Title");
                if(OpeningCheck){yield return TestDone();yield break;}
                if(checkChapters){
                    popup="chapters";yield return Shot("00_Chapters");
                    SelectChapter(1);yield break;
                }
                popup="settings";yield return Shot("00_Settings");
                popup="";Begin(1);
            }
            yield break;
        }
        for(chapter=from;chapter<=8;chapter++){
            LogCheck("CHAPTER "+chapter);
            if(chapterPlay){
                chapterSnapshot=JsonUtility.ToJson(log);
                chapterStartsInArchive=resumeArchive;
                if(checkChapters)StartCoroutine(CheckChapterEntry(chapter,chapterStartsInArchive));
            }
            if(SaveStory){
                PlayerPrefs.SetInt("custody4.part",chapter);
                if(!resumeArchive){
                    PlayerPrefs.SetInt("custody4.escapeDone",0);
                    PlayerPrefs.SetString("custody4.log"+chapter,JsonUtility.ToJson(log));
                }
                PlayerPrefs.Save();
            }
            yield return chapter switch {1=>Dispatch(),2=>Consult003(from==2),3=>ConsultTeacher(),4=>Match(),5=>ReturnHome(),6=>Intervene(),7=>Standards(),_=>Custody()};
            if(chapter>1&&chapter<8) {yield return Fade(1,1.1f);yield return Sec(.45f);}
        }
        chapter=8;end=true;ran=true;LogCheck("ENDING");if(SaveStory){PlayerPrefs.SetInt("custody4.finished",1);PlayerPrefs.Save();}
        if(autoTest) yield return TestDone();else {yield return Sec(5);popup="credit";}
    }
    IEnumerator Place(string where="Residence",bool late=false,bool silent=false,int renderChapter=-1){
        intercomBed=0;ResetPursuit();CutAudio();
        dark=1;Free(false);motor.enabled=false;targets.Clear();she=null;
        mark=task=prompt=subtitle=aside=panel=msg="";timeLeft=letters=chapterCard=fill=0;StopPressure();
        loading=true;
        foreach(Transform child in lens) Destroy(child.gameObject);
        hand=null;
        if(room){
            var prev=room.gameObject.scene;
            SceneManager.SetActiveScene(gameObject.scene);
            yield return SceneManager.UnloadSceneAsync(prev);
            yield return Resources.UnloadUnusedAssets();
        }
        yield return SceneManager.LoadSceneAsync(where,LoadSceneMode.Additive);
        var next=SceneManager.GetSceneByName(where); SceneManager.SetActiveScene(next);
        room=next.GetRootGameObjects()[0].GetComponent<RoomLayer>();
        inWard=where=="Ward";night=late;street=where=="Causeway";inVault=where=="Repository";inTransit=where=="Transit";
        bool day=chapter==8&&inWard;
        RenderSettings.sun=sun;RenderSettings.skybox=null;RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Exponential;
        RenderSettings.fogDensity=inTransit?.032f:street?.012f:inVault?.025f:.016f;
        eye.backgroundColor=RenderSettings.fogColor=Hex(inTransit?"162A35":day?"F6D6A4":street?"507A96":inVault?"192D3A":night?"20415B":"7498AC");
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=Hex(day?"FFE2BB":inWard?"98ADA9":inVault?"91AEC0":street?"9EC2DF":night?"567795":"A1BCCF");
        RenderSettings.ambientEquatorColor=Hex(day?"C4A989":inWard?"718781":inVault?"758898":night?"344E69":"768E9A");
        RenderSettings.ambientGroundColor=Hex(day?"917362":inWard?"485B59":night?"242F42":"485561");
        sun.color=Hex(day?"FFCA81":night?"88C9FF":"C3E5FF");
        sun.intensity=day?3.6f:street?1.24f:inTransit?.4f:inVault?.6f:night?.9f:1.72f;
        sun.transform.rotation=Quaternion.Euler(day?23:34,day?154:205,0);
        profile.TryGet(out ColorAdjustments color);color.postExposure.Override(day?.4f:night?.55f:.2f);color.saturation.Override(-6);
        room.Furnish(renderChapter<0?chapter:renderChapter,night); Physics.SyncTransforms();
        Soundscape(!silent,renderChapter); yield return null;loading=false;
    }
    void Woman(V at,float angle,string pose,Transform gaze=null){
        if(!she) {she=Guardian.Make(room.transform);H.Ground(she.transform);}
        she.gameObject.SetActive(true);she.transform.SetPositionAndRotation(at,Quaternion.Euler(0,angle,0));she.Pose(pose,gaze);
    }
    void Show(string id,bool visible){var obj=H.Item(id);if(obj)obj.gameObject.SetActive(visible);}
    void Note(string line){if(!log.lines.Contains(line))log.lines.Add(line);}
    void Notice(string line,float duration=3){aside=line;asideTime=duration;}
    void MenuShot(){float s=Sin(Time.time*.16f);Frame(v(-.18f+s*.08f,1.43f,-1.54f),v(-1.15f,1.83f,9.5f),59+s);}
    void Frame(V at,V to,float fov=55){
        lens.SetPositionAndRotation(at,Quaternion.LookRotation(to-at));eye.fieldOfView=fov;
    }
    IEnumerator Dolly(V at,V to,float fov,float duration){
        V start=lens.position;var init=lens.rotation;float before=eye.fieldOfView;
        var final=Quaternion.LookRotation(to-at);
        for(float t=0;t<duration;t+=Time.deltaTime){
            float q=SmoothStep(0,1,t/duration);lens.SetPositionAndRotation(V.Lerp(start,at,q),Quaternion.Slerp(init,final,q));
            eye.fieldOfView=Lerp(before,fov,q);yield return null;}
        Frame(at,to,fov);
    }
    IEnumerator Fade(float to,float duration){
        float a=dark;for(float t=0;t<duration;t+=Time.deltaTime){dark=SmoothStep(a,to,t/duration);yield return null;}dark=to;
    }
    IEnumerator Reveal(bool card=true){
        if(card)chapterCard=5.3f;yield return Fade(0,1.25f);
    }
    IEnumerator Sec(float duration){yield return new WaitForSeconds(duration);}
    bool framedThought,readingSignOut;
    float releaseView;
    void Free(bool yes){
        roaming=freeLook=yes;
        if(!yes){
            framedThought=false;releaseView=0;
            targets.Clear();prompt=task="";chosen=null;fill=0;
        }
    }
    void Spawn(V feet,float angle,float slope=0){
        motor.enabled=false;body.position=feet+Up*.035f;motor.enabled=true;yaw=angle;pitch=slope;bob=0;toStep=.2f;stationary=0;
        lens.position=body.position+Up*eyes;lens.rotation=Quaternion.Euler(pitch,yaw,0);eye.fieldOfView=zoom;Free(true);
    }
    void Update(){
        if(paused&&!Application.isFocused&&!autoTest)return;
        if(!click&&!KeyHeld(Key.E)&&(mouse==null||!mouse.leftButton.isPressed))blockInput=false;
        if(!loading&&!end&&popup==""&&(KeyDown(Key.Escape)||KeyDown(Key.Tab))){
            overlay=overlay=="chapters"&&KeyDown(Key.Escape)?"pause":paused?"":KeyDown(Key.Tab)?"notes":"pause";
            if(overlay=="notes")BindNotes();SyncPause();
        }
        bool ui=paused||popup!=""||panel!="";
        SetCursor(ui);
        if(!paused){
            elapsed+=Time.deltaTime;chapterCard-=Time.deltaTime;asideTime-=Time.deltaTime;
            if(asideTime<=0)aside="";
            if(popup=="menu"&&room) MenuShot();
            if(!ui&&freeLook)Move();
            Mix();TestTick();
        }
        Paint();
    }
    void SyncPause(){blockInput=true;Time.timeScale=paused?0:autoTest&&!soundCheck?5:1;AudioListener.pause=paused;SetCursor(paused);}
    const float WalkSpeed=2.27f, BobSpeedLimit=4.7f;
    float SprintSpeed=>street?7.2f:6.2f;
    void Move(){
        float dt=Time.deltaTime;
        var delta=mouse!=null?mouse.delta.ReadValue()*sensitivity:Vector2.zero;
        if(autoTest)delta=Vector2.zero;
        var move=v((KeyHeld(Key.D)?1:0)-(KeyHeld(Key.A)?1:0),0,(KeyHeld(Key.W)?1:0)-(KeyHeld(Key.S)?1:0)).normalized;
        if(framedThought){
            if(autoTest?testVelocity==V.zero:move==V.zero&&delta.sqrMagnitude<.001f)return;
            framedThought=false;
            releaseView=reduced?0:.26f;
        }
        V oldPos=lens.position;
        Quaternion oldRotation=lens.rotation;
        yaw+=delta.x;pitch=Clamp(pitch-delta.y,-78,80);
        bool slow=KeyHeld(Key.LeftCtrl)||KeyHeld(Key.C);
        float walk=slow?1.2f:KeyHeld(Key.LeftShift)?SprintSpeed:WalkSpeed;
        var rot=Quaternion.Euler(0,yaw,0);
        if(roaming){
            V speed=rot*move*walk;
            if(autoTest)speed=testVelocity;
            if(she&&she.gameObject.activeInHierarchy&&!inWard){
                V to=she.transform.position-body.position;to.y=0;
                float approach=V.Dot(speed,to.normalized);
                if(approach>0&&to.magnitude<.53f+approach*dt)
                    speed-=to.normalized*Max(0,approach-Max(0,to.magnitude-.53f)/Max(.001f,dt));
            }
            V beforeStep=body.position;
            motor.Move((speed-Up*2f)*dt);
            if(body.position.y< -2)Spawn(street?Ring.Point(0):inVault||inWard||inTransit?V.zero:v(-3,0,1),0);
            else TrackWalk(speed.sqrMagnitude>.01f?Dist(beforeStep,body.position):0,dt,slow);
            lens.position=body.position+Up*(Lerp(lens.position.y-body.position.y,slow?.89f:eyes,Min(1,dt*10))+(reduced?0:Sin(bob)*.002f*Min(speed.magnitude,BobSpeedLimit)));
            eye.fieldOfView=Lerp(eye.fieldOfView,mouse!=null&&mouse.rightButton.isPressed?39:zoom,dt*7);
        }
        lens.rotation=Quaternion.Euler(pitch,yaw,0);
        if(releaseView>0){
            float blend=Clamp01(dt/releaseView);
            lens.position=V.Lerp(oldPos,lens.position,blend);
            lens.rotation=Quaternion.Slerp(oldRotation,lens.rotation,blend);
            releaseView-=dt;
        }
    }
}

