using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using V = UnityEngine.Vector3;

// Explicit play-through mode. Movement goes through Move and CharacterController
// exactly as it does during a normal run. Only Scan may confirm an interaction.
public partial class RainGame
{
    Focus rehearsalGoal;
    List<V> waypoints;
    int walkIndex, detour, checkpointCount;
    bool following, finishing,alternate;
    V manualVelocity, nextStep, progressPoint;
    double lastCheckpoint, lastTravel, rehearsalStart, retryAfter;
    string previousCheck, proofFolder, proofLog;
    RenderTexture shotTarget;
    bool gateApproachShot, gateReaderShot, checkChapters, checkedRestart;
    static double WallTime => Time.realtimeSinceStartupAsDouble;

    // Read by Move on the following frame. Clamp using that frame's delta to
    // avoid overshooting doorways when timeScale is high and FPS fluctuates.
    V testVelocity
    {
        get
        {
            if (!following || chasing) return manualVelocity;
            V step = nextStep - body.position;
            step.y = 0;
            // Exercise a walking and a running arrival at the ward.
            return V.ClampMagnitude(step / Mathf.Max(.0001f, Time.deltaTime), street && !alternate ? WalkSpeed : SprintSpeed);
        }
        set { following = false; manualVelocity = value; }
    }

    void SetupTest()
    {
        autoTest = Array.Exists(Environment.GetCommandLineArgs(),
            x => string.Equals(x, "-rehearse", StringComparison.OrdinalIgnoreCase));
#if UNITY_EDITOR
        autoTest |= UnityEditor.SessionState.GetBool("IncubationRehearsal", false);
        if (autoTest) UnityEditor.SessionState.EraseBool("IncubationRehearsal");
#endif
        if (!autoTest) return;
        checkChapters = Array.Exists(Environment.GetCommandLineArgs(),x=>x=="-chaptercheck");
        soundCheck = Array.Exists(Environment.GetCommandLineArgs(),x=>x=="-soundcheck");
        alternate = Array.Exists(Environment.GetCommandLineArgs(),x=>x=="-alternate");
        proofFolder = Path.Combine(Directory.GetCurrentDirectory(), "Proof");
        Directory.CreateDirectory(proofFolder);
        proofLog = Path.Combine(proofFolder, "Rehearsal.log");
        File.WriteAllText(proofLog, "INCUBATION | " + DateTime.Now.ToString("s") + Environment.NewLine);
        rehearsalStart = WallTime;
        LogCheck(alternate?"START ALT":"START");
        TraceRehearsal($"BANK {dialogue.Count} WAV / {script.Count} spoken lines");
        TraceRehearsal($"DEVICE {SystemInfo.graphicsDeviceType} / {Screen.width} x {Screen.height} / {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
    }

    void TraceRehearsal(string message)
    {
        string row = $"[Rehearsal] {WallTime - rehearsalStart,7:F2}s {elapsed,7:F2}g  {message}";
        Debug.Log(row);
        File.AppendAllText(proofLog, row + Environment.NewLine);
    }
    void LogCheck(string message)
    {
        if (!autoTest || finishing) return;
        previousCheck = message;
        lastCheckpoint = WallTime;
        checkpointCount++;
        TraceRehearsal(message + "  " + body.position.ToString("F2"));
        if (message == "USE timeout" && !chasing)
            TraceRehearsal("TIMED OUT " + TestContext());
    }
    string TestContext()
    {
        string focus = rehearsalGoal == null ? "-" : $"{rehearsalGoal.id}@{rehearsalGoal.at} r={rehearsalGoal.reach}";
        return $"last={previousCheck} chapter={chapter} task={task} panel={panel} subtitle={subtitle} " +
               $"goal={focus} selected={chosen?.id} feet={body.position} eye={lens.position} " +
               $"step={walkIndex}/{waypoints?.Count} next={nextStep} chasing={chasing} paused={paused}";
    }
    void FinishTest(int code)
    {
        if (finishing) return;
        finishing = true;
        testVelocity = V.zero;
        TraceRehearsal($"EXIT {code}  checks={checkpointCount}");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(code);
#else
        Application.Quit(code);
#endif
    }
    // A clean profile must be able to enter every scene, including chapter 7
    // on either side of the chase, and reach the ending from a direct jump.
    IEnumerator CheckChapterEntry(int n, bool archive)
    {
        // Chapter 1 opens on a fixed camera before the player spawns.
        do { yield return null; } while (loading || !room || dark > .01f || !motor.enabled || shotTarget);
        string scene = n switch {1=>"Causeway",5=>"Residence",7 when !archive=>"Transit",
                                 7 or 8=>"Repository",_=>"Ward"};
        if (chapter!=n || room.gameObject.scene.name!=scene || !chapterPlay || !motor.enabled ||
            log.treated!=PriorTreatments(n) || log.admitted!=(n==8) || string.IsNullOrEmpty(chapterSnapshot)) {
            TraceRehearsal("BREACH chapter entry " + n + " " + TestContext());
            FinishTest(3);yield break;
        }
        LogCheck($"VISIT {n} {scene} treated={log.treated} copies={log.copies.Count}");
        if (n==8) yield break;
        overlay="pause";SyncPause();
        if (n==5 && !checkedRestart) {
            yield return Shot("05_Pause");
            checkedRestart=true;
            log.treated=7;
            RestartChapter();yield break;
        }
        overlay="chapters";
        if (n==5) yield return Shot("05_Chapters");
        if (n==7 && !archive) SelectChapter(7,true);
        else SelectChapter(n+1);
    }

    IEnumerator InspectPages()
    {
        yield return Place("Ward",true);MenuShot();dark=0;
        chapter=1;
        foreach (var key in new[]{"order","tape","receipts","locker","match","preaccess","found31","review","consentCopy","past1","past2","past3","past4","reverse"})
            yield return Page(key);
        // The story selects the second record. Inspect the last one here too.
        panel="receipts";leafNo=post[panel].Length;fileNo=2;
        yield return Shot("UI_receipts_3book");
        panel="";
        Note(TransferNote);Note(RoutineNote);
        Note(CheckInNote);
        Note(OutbreakNote);
        Note(GuardianNote);
        Note("003 睡不着，请我帮他。窗下的分机里有他的录音。");
        BindNotes();overlay="notes";yield return Shot("Notebook");
        notepage=firstCopy;yield return Shot("Copy");
        overlay="";
        panel="clearance";reviewStep=5;yield return Shot("Consent");
        yield return TestDone();
    }
    IEnumerator TestDone()
    {
        if (!autoTest) yield break;
        yield return null;
        TraceRehearsal("COMPLETE  " + TestContext());
        FinishTest(0);
    }
    void LateUpdate()
    {
        if (!autoTest || finishing) return;
        if(inWard&&!loading&&!soundCheck&&chapter>=1&&chapter<=6&&dark<.99f){
            bool Outside(V p)=>p.z>.67f&&Mathf.Abs(p.x)>=Ward.PaneX;
            if(Outside(body.position)||Outside(lens.position)||
                (intercomBed!=0&&(!she||Ward.Side(intercomBed)*she.Face.position.x<=Ward.PaneX))){
                LogCheck("BREACH "+TestContext());FinishTest(3);return;
            }
        }
        if (WallTime - lastCheckpoint > 45)
        {
            TraceRehearsal("BLOCKED for 45 real seconds  " + TestContext());
            FinishTest(2);
            return;
        }
        // Paint sizes the page for the Game view, which may differ from the
        // offscreen target in the editor. Fit the same 1600 x 900 layout.
        if (shotTarget)
        {
            float scale = Mathf.Min(shotTarget.width / 1600f, shotTarget.height / 900f);
            page.localScale = V.one * scale;
            page.anchoredPosition = new Vector2(-800, 450) * scale;
        }
    }

    void ResetRoute()
    {
        if (!autoTest || chasing) return;
        testVelocity = V.zero;
        rehearsalGoal = null;
        waypoints = null;
        walkIndex = detour = 0;
        retryAfter = 0;
        progressPoint = body.position;
        lastTravel = WallTime;
    }

    void AimAt(V point)
    {
        V direction = point - lens.position;
        if (direction.sqrMagnitude < .0001f) return;
        yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(-Mathf.Asin(direction.normalized.y) * Mathf.Rad2Deg, -78, 80);
        lens.rotation = Quaternion.Euler(pitch, yaw, 0);
    }

    // Try another physically reachable viewing angle if the real interaction
    // ray meets the front of a deep cabinet before the target marker.
    List<V> SideView(Focus f)
    {
        float dy = f.at.y - 1.63f;
        float r = Mathf.Sqrt(Mathf.Max(.01f, f.reach * f.reach - dy * dy)) * .78f;
        for (int i = 0; i < 24; ++i)
        {
            int n = detour++ % 24;
            float a = n * 7 * Mathf.PI / 12;
            V point = v(f.at.x + r * Mathf.Cos(a), 0, f.at.z + r * Mathf.Sin(a));
            V origin = point + Up * 1.63f;
            V ray = f.at - origin;
            if (Physics.Raycast(origin, ray, ray.magnitude - .49f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var path = RouteProbe.Find(body.position, origin, .34f, street, inVault, inWard, motor);
            if (path != null && path.Count > 0) return path;
        }
        return null;
    }
    void TestTick()
    {
        if (!autoTest || finishing) return;
        Time.timeScale = soundCheck ? 1 : 7;
        if (chasing) return;
        testVelocity = V.zero;
        // Back away from the box on the alternate route, after the close-up
        // has been captured. Exercise the same controller and camera release.
        if(alternate&&chapter==5&&roaming&&panel==""&&!shotTarget&&subtitle==script["n602"].text){
            testVelocity=V.right*.32f;
            return;
        }
        if (!roaming || !freeLook || !motor.enabled || targets.Count == 0 || panel != "" || popup != "") return;
        if (WallTime < retryAfter) return;
        if (rehearsalGoal == null || !targets.Contains(rehearsalGoal))
        {
            bool last = alternate && chapter is 2 or 5;
            rehearsalGoal = last ? targets[^1] : targets[0];
            waypoints = null;
            detour = 0;
        }
        var f = rehearsalGoal;
        if (alternate&&chapter==2&&timeLeft>0)return;
        // Capture the actual walk and swipe views, including HUD and subtitles.
        if(f.id=="gate"&&!gateApproachShot&&V.Distance(f.at,lens.position)<7.2f)
        {
            gateApproachShot=true;
            StartCoroutine(Shot("01_GateApproach"));
        }
        if (Visible(f))
        {
            AimAt(f.at);
            if(f.id=="gate"&&!gateReaderShot)
            {
                gateReaderShot=true;
                StartCoroutine(Shot("01_GateReader"));
            }
            return;
        }
        if (waypoints == null)
        {
            waypoints = RouteProbe.Find(body.position, f.at, f.reach, street, inVault, inWard, motor);
            walkIndex = 0;
            lastTravel = WallTime;
            progressPoint = body.position;
            TraceRehearsal($"PLAN {f.id}  {body.position} -> {f.at}  steps={waypoints?.Count ?? -1}");
        }
        while (waypoints != null && walkIndex < waypoints.Count &&
               Dist(body.position, waypoints[walkIndex]) < .036f) ++walkIndex;
        if (waypoints == null || walkIndex == waypoints.Count)
        {
            TraceRehearsal("APPROACH NOT VISIBLE  " + TestContext());
            waypoints = SideView(f);
            walkIndex = 0;
            if (waypoints == null)
            {
                retryAfter = WallTime + 1.5;
                return;
            }
            TraceRehearsal($"ALTERNATE APPROACH {f.id}  steps={waypoints.Count}");
            lastTravel = WallTime;
        }
        if (Dist(progressPoint, body.position) > .12f)
        {
            lastTravel = WallTime;
            progressPoint = body.position;
        }
        else if (WallTime - lastTravel > .68)
        {
            TraceRehearsal("MOVEMENT OBSTRUCTED  " + TestContext());
            waypoints = null;
            return;
        }
        following = true;
        nextStep = waypoints[walkIndex];
        AimAt(nextStep + Up * 1.63f);
    }
    float waitingAtExit;
    bool TestUse(Focus f)
    {
        if(!autoTest || chasing || f!=rehearsalGoal || !Visible(f))return false;
        // Listen on the main route. Also test starting the console early on
        // the alternate route once the camera has captured the last thought.
        if(walkingThought&&!(alternate&&chapter==2&&f.id=="unit3"&&!shotTarget&&subtitle==script["n233"].text))return false;
        if(alternate&&chapter==2&&timeLeft>0)return false;
        // Stand at the reader without touching it. Proximity alone must not
        // start the test, even after the doctor has finished speaking.
        if(alternate&&chapter==6&&f.id=="exitScan"&&waitingAtExit<3f){
            if(waitingAtExit==0)StartCoroutine(Shot("06_AwaitWrist"));
            waitingAtExit+=Time.deltaTime;
            if(W.LockedDown){LogCheck("BREACH EARLY LOCKDOWN");FinishTest(3);}
            return false;
        }
        return true;
    }

    IEnumerator GalleryViews()
    {
        V pos=lens.position;
        var rotation=lens.rotation;
        float fov=eye.fieldOfView;
        Frame(v(-.84f,1.61f,2.75f),v(1.45f,1.54f,13.2f),62);
        yield return Shot("01_Gallery");
        float z=Ward.Offset(4)+2;
        Frame(v(-.77f,1.61f,z),v(5.9f,1.2f,z+6.85f),65);
        yield return Shot("01_RingView");
        Frame(v(.7f,1.61f,Ward.WindowZ(17)),v(-.77f,1.59f,Ward.Offset(6)),60);
        yield return Shot("01_Return");
        Frame(v(.69f,1.61f,Ward.Offset(3)+2.28f),v(-2.31f,1.54f,Ward.Offset(3)+4.14f),58);
        yield return Shot("01_Signage");
        Frame(v(-1.52f,1.61f,-1.25f),v(-4.7f,1.42f,-.76f),54);
        yield return Shot("01_NursesStation");
        lens.SetPositionAndRotation(pos,rotation);
        eye.fieldOfView=fov;
    }

    IEnumerator Shot(string name)
    {
        if (!autoTest) yield break;
        while (shotTarget) yield return null;
        var oldTarget = eye.targetTexture;
        var oldMode = canvas.renderMode;
        var oldCamera = canvas.worldCamera;
        float oldDistance = canvas.planeDistance;
        var oldScale = page.localScale;
        var oldOffset = page.anchoredPosition;
        Texture2D pixels = null;
        shotTarget = new RenderTexture(1280, 720, 24) { name = "Rehearsal frame" };
        try
        {
            eye.targetTexture = shotTarget;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = eye;
            canvas.planeDistance = .04f;
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return null;
            // Hidden desktop windows can skip their entire frame. Force the same
            // camera and UI through URP before reading the review target.
            Canvas.ForceUpdateCanvases();
            if (!shotTarget.IsCreated()) shotTarget.Create();
            if ((street || inWard) && room)
                foreach (Camera c in room.GetComponentsInChildren<Camera>())
                    if (c.enabled && c.targetTexture && c.depth < eye.depth) c.Render();
            eye.Render();
            var oldActive = RenderTexture.active;
            try
            {
                RenderTexture.active = shotTarget;
                pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                pixels.Apply(false);
            }
            finally { RenderTexture.active = oldActive; }
            string file = Path.GetFileNameWithoutExtension(name) + ".jpg";
            File.WriteAllBytes(Path.Combine(proofFolder, file), pixels.EncodeToJPG(95));
            TraceRehearsal("SHOT " + file);
        }
        finally
        {
            eye.targetTexture = oldTarget;
            canvas.worldCamera = oldCamera;
            canvas.planeDistance = oldDistance;
            canvas.renderMode = oldMode;
            page.localScale = oldScale;
            page.anchoredPosition = oldOffset;
            if (pixels) Destroy(pixels);
            shotTarget.Release();
            Destroy(shotTarget);
            shotTarget = null;
        }
    }
}
