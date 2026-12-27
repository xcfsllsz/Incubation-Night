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
            return V.ClampMagnitude(step / Mathf.Max(.0001f, Time.deltaTime), street ? 4.7f : 3.85f);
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
    IEnumerator InspectPages()
    {
        yield return Place("Ward",true);MenuShot();dark=0;
        chapter=1;
        foreach (var key in new[]{"order","roster","tape","receipts","locker","match","letter","preaccess","found31","review","past1","past2","past3","past4","reverse"})
            yield return Page(key);
        Note("我从北环调到这里。调度室驳回了我的回避申请，限我六点前完成三例干预。");
        Note("入院检测阴性。工号 0712。已留存问询录音和腕带样本。");
        Note("夜里 01:40，停用的病房响了铃。003 一直要求开门。");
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
            var path = RouteProbe.Find(body.position, origin, .34f, street, inVault||inWard, motor);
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
        if (!roaming || !freeLook || !motor.enabled || targets.Count == 0 || panel != "" || popup != "") return;
        if (WallTime < retryAfter) return;
        if (rehearsalGoal == null || !targets.Contains(rehearsalGoal))
        {
            rehearsalGoal = targets[alternate && chapter is 2 or 5 ? targets.Count-1:0];
            waypoints = null;
            detour = 0;
        }
        var f = rehearsalGoal;
        if (alternate&&chapter==2&&timeLeft>0)return;
        if (Visible(f))
        {
            AimAt(f.at);
            return;
        }
        if (waypoints == null)
        {
            waypoints = RouteProbe.Find(body.position, f.at, f.reach, street, inVault||inWard, motor);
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
    bool TestUse(Focus f)
    {
        return autoTest && !chasing && !(alternate&&chapter==2&&timeLeft>0) && f == rehearsalGoal && Visible(f);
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
            if (street && room)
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
