using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using P = UnityEngine.Vector2;

public partial class RainGame
{
    // All four instruments share a bezel, dial controls and the same commit key.
    // In particular, "rehearse" must use the same transitions as a live operator.
    sealed class ConsoleState
    {
        public string mode, note = "";
        public int bed, active, drag = -1, dragStart, candidate = -1, attempts, grip;
        public int[] dials = new int[3];
        public float dragX, progress, next, finishAt = -1;
        public bool done, review, snapped;
        public bool Complete => finishAt >= 0;
        public int Rows => bed == 17 ? 3 : 2;
        public int Delay(int lane)
        {
            // The later consoles are daisy-chained; the upstream adjustment
            // feeds into the following track with a one-stage delay.
            int raw = bed switch {
                3 => lane == 0 ? -3 : 2,
                9 => lane == 0 ? 2 : 1,
                _ => lane == 0 ? 3 : lane == 1 ? -1 : -2
            };
            return raw + dials[lane] + (lane > 0 && bed != 3 ? dials[lane - 1] : 0);
        }
        public int FirstDrift()
        {
            for (int i = 0; i < Rows; i++) if (Delay(i) != 0) return i;
            return -1;
        }
    }

    ConsoleState med;
    const string Phosphor = "8EE6D6", Cathode = "081D26", Enamel = "193844";
    const string Amber = "FFB26C", Letter = "D9E9E3", Greys = "AAC6C4";
    readonly Texture2D[] medPlots = new Texture2D[7];
    readonly int[] medPlotCodes = { -999, -999, -999, -999, -999, -999, -999 };

    IEnumerator Clinic(string mode)
    {
        var s = new ConsoleState { mode = mode, next = 1.1f };
        med = s;
        if (mode.StartsWith("trace")) s.bed = int.Parse(mode.Substring(5));
        if (mode.StartsWith("cure")) s.bed = int.Parse(mode.Substring(4));
        if (mode == "calibrate") s.dials = new[] { 2, 0, 1 };
        panelAge = 0;
        lastTap = Time.frameCount;
        panel = "med_" + mode;
        LogCheck("PANEL " + panel);
        if (autoTest) yield return Shot("UI_" + mode);
        while (!s.done) {
            yield return null;
            if (paused) {
                if (!s.Complete && s.bed != 712) { s.drag = -1; s.grip = 0; s.progress = 0; }
                continue;
            }
            panelAge += Time.deltaTime;
            if (autoTest && !s.snapped && (s.review || s.Complete)) {
                s.snapped = true;
                yield return Shot("UI_" + mode + "_result");
            }
            if (s.Complete && panelAge >= s.finishAt) s.done = true;
        }
        LogCheck("CLINIC " + mode + " OK retries=" + s.attempts);
        med = null; panel = ""; blockInput = true;
        yield return null;
    }

    bool MedAuto => autoTest && panelAge > med.next && Time.frameCount > lastTap + 1;
    bool MedClick => !autoTest && !blockInput && click && Time.frameCount > lastTap;
    void MedStep(string clip = "switch")
    {
        med.next = panelAge + .23f;
        lastTap = Time.frameCount;
        med.note = "";
        Sfx(clip, .24f);
    }
    void MedReject(string message)
    {
        med.attempts++;
        med.note = message;
        med.next = panelAge + .8f;
        LogCheck("RECHECK " + med.mode);
        Sfx("deny", .37f);
    }
    void MedFinish(string message, float hold = 1.25f)
    {
        med.note = message;
        med.finishAt = panelAge + hold;
        med.drag = -1;
        Sfx("ding", .53f);
    }
    void DrawClinic()
    {
        if (med == null || paused) return;
        switch (med.mode) {
            case "fuse": MedPower(); break;
            case "calibrate": MedArchive(); break;
            case "trace3": case "trace9": case "trace17": MedTrace(); break;
            case "cure3": case "cure9": case "cure17": case "cure712": MedCure(); break;
            default: throw new System.ArgumentException("Unknown console " + med.mode);
        }
    }
    void MedFrame(string serial, string title, string instruction, string badge)
    {
        Fill("040E15", .72f);
        Box(new Rect(110, 67, 1390, 785), "000708", .57f);
        Box(new Rect(102, 56, 1396, 784), "4F6D72");
        Box(new Rect(104, 58, 1392, 780), "102C36");
        Box(new Rect(104, 58, 1392, 6), Amber);
        for (int i = 0; i < 4; i++) {
            float x = i % 2 == 0 ? 121 : 1464, y = i < 2 ? 78 : 807;
            Box(new Rect(x, y, 12, 12), "527179");
            Box(new Rect(x + 2, y + 5, 8, 2), Cathode);
        }
        Box(new Rect(164, 92, 20, 6), Amber);
        Box(new Rect(171, 85, 6, 20), Amber);
        Txt(new Rect(202, 77, 920, 36), "第七环区传染病医院     /     " + serial, 19, Amber);
        Txt(new Rect(160, 118, 1030, 58), title, 39, Milk, Left, true);
        Txt(new Rect(162, 182, 1260, 38), instruction, 22, Letter);
        Box(new Rect(1118, 103, 312, 59), Cathode);
        Box(new Rect(1137, 128, 10, 10), med.Complete ? Phosphor : Amber);
        Txt(new Rect(1156, 103, 253, 59), badge, 20, Milk, Right);
        Line(162, 231, 1270);
        Line(162, 686, 1270);
    }
    void MedFooter(string hint, string key, bool scripted, System.Action submit)
    {
        var s = med;
        string color = s.Complete ? Phosphor : s.note != "" ? Red : Greys;
        Box(new Rect(164, 722, 4, 53), color);
        Txt(new Rect(189, 709, 887, 80), s.note == "" ? hint : s.note, 21, color);
        var r = new Rect(1092, 713, 340, 72);
        if (!s.Complete) {
            if (Tap(r, key + "    ›", false, scripted, 23)) submit();
        } else {
            Box(r, Phosphor); Txt(r, "已确认", 24, Blue, Mid);
        }
    }

    // Disposable plot buffers are rasterized only when the operator changes
    // a dial. A single UI quad per trace keeps the layout pool small.
    sealed class MedGlass
    {
        readonly Color32[] pixels;
        readonly int w, h;
        public MedGlass(int width, int height)
        {
            w = width; h = height; pixels = new Color32[w * h];
        }
        void Dot(int x, int y, Color32 c)
        {
            if ((uint)x < w && (uint)y < h) pixels[(h - y - 1) * w + x] = c;
        }
        public void Wire(int x0, int y0, int x1, int y1, Color32 c, int thickness = 1)
        {
            int n = Max(Max(Abs(x1-x0), Abs(y1-y0)), 1);
            for (int i = 0; i <= n; i++) {
                int x = x0 + i * (x1-x0) / n;
                int y = y0 + i * (y1-y0) / n;
                for (int b = -thickness; b <= thickness; b++)
                    for (int a = -thickness; a <= thickness; a++)
                        Dot(x+a, y+b, c);
            }
        }
        public void Publish(Texture2D t) { t.SetPixels32(pixels); t.Apply(false, false); }
    }
    Texture2D MedSheet(int slot, int w, int h, int code, System.Action<MedGlass> paint)
    {
        if (!medPlots[slot]) {
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.name = "临床终端 " + slot;
            medPlots[slot] = tex;
        }
        if (medPlotCodes[slot] != code) {
            var buffer = new MedGlass(w,h);
            paint(buffer); buffer.Publish(medPlots[slot]); medPlotCodes[slot] = code;
        }
        return medPlots[slot];
    }
    static float MedPeak(float x) => Exp(-x*x);
    static float MedWave(float x, int lane)
    {
        float pulse = x - 19 - lane;
        return .026f * Sin(x * 3.4f + lane) + .018f * Sin(x * 5.19f)
            + (.31f + lane * .1f) * MedPeak((x - 13 - lane) * .85f)
            - .23f * MedPeak((pulse + .63f) * 3.9f)
            + 1.0f * MedPeak(pulse * 3.38f) - .73f * MedPeak((pulse - .52f) * 3.2f)
            + (.48f - .08f * lane) * MedPeak((x - 24 - lane) * .94f);
    }
    Texture2D MedScope(int lane, int delay, bool damped, bool solo = false)
    {
        return MedSheet(lane, 720, 120, delay + 50 + (damped ? 200 : 0) + (solo ? 400 : 0), g => {
            Color32 grid = Hex("1B4149"), axis = Hex("376269");
            for (int x = 0; x < 720; x += 18)
                g.Wire(x,0,x,119, x%90 == 0 ? axis : grid,0);
            for (int y = 0; y < 120; y += 20)
                g.Wire(0,y,719,y, y == 60 ? axis : grid,0);
            for (int layer = 0; layer < (solo ? 1 : 2); layer++) {
                bool refLine = layer == 0 && !solo;
                float amount = !refLine && damped ? .08f : 1;
                Color32 tint = Hex(refLine ? "78BBB2" : (delay != 0 && !solo) || damped ? Amber : Phosphor);
                int prev = 60;
                for (int x = 0; x < 720; x++) {
                    int y = 60 - RoundToInt(50 * amount * MedWave(x/18f - (refLine ? 0 : delay),lane));
                    if (refLine || solo || delay != 0 || damped || (x & 7) < 5)
                        g.Wire(x-1,prev,x,y,tint,refLine ? 1 : 2);
                    prev = y;
                }
            }
        });
    }
    void MedSweep(Rect r)
    {
        if (reduced || med.Complete) return;
        float now = r.width * Repeat(panelAge / 3.7f, 1);
        Box(new Rect(r.x + Max(0,now-24),r.y,Min(now,24),r.height), Phosphor,.045f);
        Box(new Rect(r.x + now,r.y,2,r.height), Phosphor,.48f);
    }

    // Each candidate accounts for a different subset of the time-locked
    // reactions. Filtering a candidate visibly removes only its own signal.
    sealed class Chart
    {
        public readonly string[] scenes, clues, filters;
        public readonly int[] masks;
        public Chart(string[] scenes, string[] clues, string[] filters, int[] masks)
        {
            this.scenes = scenes; this.clues = clues; this.filters = filters; this.masks = masks;
        }
        public int All => (1 << scenes.Length) - 1;
        public int Match => System.Array.IndexOf(masks, All);
    }
    static readonly Chart Chart3 = new(
        new[] { "临终录音", "生活录音" },
        new[] { "她在咳嗽", "她在笑" },
        new[] { "呼吸杂音", "说话的女人", "设备按键声" },
        new[] { 1, 3, 2 });
    static readonly Chart Chart9 = new(
        new[] { "匿名汇款", "旧登记单" },
        new[] { "同一签名", "签名与肖像" },
        new[] { "汇款金额", "照片的背景", "签名的主人" },
        new[] { 1, 2, 3 });
    static readonly Chart Chart17 = new(
        new[] { "敲墙声", "蜡笔画", "监护记录" },
        new[] { "男孩敲墙", "男孩画的两个人", "住户 0712" },
        new[] { "当年的孩子", "住宅隔墙", "纸上笔迹" },
        new[] { 7, 3, 6 });
    void MedDial(int lane, int value)
    {
        var s = med;
        s.active = lane;
        value = Clamp(value, -4, 4);
        if (s.dials[lane] == value) return;
        s.dials[lane] = value;
        s.candidate = -1;
        MedStep(s.Delay(lane) == 0 ? "ding" : "switch");
    }
    void MedTrace()
    {
        var s = med;
        var chart = s.bed == 3 ? Chart3 : s.bed == 9 ? Chart9 : Chart17;
        int count = s.Rows;
        int drift = s.FirstDrift();
        MedFrame("01     /     刺激源定位", "反应轨迹比对",
            "横向拖动波形，让橙色尖峰与青色标尺重合。再试着屏蔽一项，使所有反应平息。",
            $"床位    {s.bed:000}     /     术前");
        const int x0 = 162, width = 853;
        Txt(new Rect(x0, 245, 279, 40),"同步记录    /    0" + count,20,Phosphor);
        Txt(new Rect(431,245,584,40), s.bed == 3 ? "单轨调节    ·    点击 ＋ 或 － 微调" :
            "串联调节    ·    上一轨会带动下一轨，请从上往下调",19,Amber,Right);
        if (!s.Complete) {
            if (KeyDown(Key.UpArrow)) s.active = (s.active + count - 1) % count;
            if (KeyDown(Key.DownArrow)) s.active = (s.active + 1) % count;
            if (KeyDown(Key.LeftArrow)) MedDial(s.active, s.dials[s.active] - 1);
            if (KeyDown(Key.RightArrow)) MedDial(s.active, s.dials[s.active] + 1);
        }
        float dy = 367f/count;
        for (int i = 0; i < count; i++) {
            float y = 292 + dy*i, h = dy - 12;
            int delay = s.Delay(i);
            bool ready = delay == 0;
            bool muted = s.candidate >= 0 && (chart.masks[s.candidate] & (1 << i)) != 0;
            Box(new Rect(x0,y,width,h),Enamel);
            Box(new Rect(x0,y,4,h),ready ? Phosphor : s.active == i ? Amber : "41616C");
            float center = y + h*.5f;
            Txt(new Rect(x0+20,center-34,124,36),chart.scenes[i],22,Milk);
            Txt(new Rect(x0+20,center+2,131,36),chart.clues[i],18,Greys);
            var r = new Rect(315,center-48,510,96);
            Box(r,Cathode);
            Box(r,"FFFFFF",1,MedScope(i,delay,muted));
            MedSweep(r);
            if (!s.Complete && MedClick && r.Contains(pointer)) {
                s.drag = s.active = i;
                s.dragStart = s.dials[i]; s.dragX = pointer.x;
            }
            if (s.drag == i) {
                if (holding) MedDial(i,s.dragStart+RoundToInt((pointer.x-s.dragX)*40/r.width));
                else s.drag = -1;
            }
            string dial = s.dials[i] > 0 ? "+" + s.dials[i] : s.dials[i].ToString();
            Txt(new Rect(837,center-44,166,31), muted ? "已平息" : ready ?
                s.candidate < 0 ? "已同步" : "仍有反应" : "待同步",18,
                muted || (ready && s.candidate < 0) ? Phosphor : Amber,Mid);
            Txt(new Rect(892,center-9,56,49),dial,23,Milk,Mid);
            if (!s.Complete) {
                if (Tap(new Rect(836,center-9,58,49),"－",false, MedAuto && drift == i && delay > 0,20))
                    MedDial(i,s.dials[i]-1);
                if (Tap(new Rect(946,center-9,58,49),"＋",false, MedAuto && drift == i && delay < 0,20))
                    MedDial(i,s.dials[i]+1);
            }
        }
        Box(new Rect(1037,292,395,355),Cathode);
        Txt(new Rect(1065,308,336,42),"屏蔽试验",25,Milk,Left,true);
        Txt(new Rect(1066,355,336,34), drift >= 0 ? "先同步左侧全部记录" : "选择单项，观察各轨反应",19,Greys);
        int target = alternate && s.attempts == 0 ? (chart.Match + 1)%3 : chart.Match;
        for (int i = 0; i < 3; i++) {
            var r = new Rect(1063,403+76*i,343,62);
            if (s.Complete || drift >= 0) {
                Box(r,Enamel,.73f);
                Txt(r,chart.filters[i],22, i == s.candidate ? Phosphor : Greys,Mid);
            } else if (Tap(r,chart.filters[i],i == s.candidate,MedAuto && i == target && s.candidate != i,22)) {
                s.candidate = s.candidate == i ? -1 : i;
                MedStep("switch");
            }
        }
        string help = drift >= 0 ? "方向键上下选轨，左右微调。每格对应一档。" :
            s.candidate < 0 ? "已对时。找出几段记录里让患者产生反应的同一个对象。" :
            "再点选中项可解除屏蔽。确认前请检查每条轨迹。";
        MedFooter(help,"确认关联对象",MedAuto && s.candidate == target,() => {
            int first = s.FirstDrift();
            if (first >= 0) {
                s.active = first;
                MedReject("「" + chart.scenes[first] + "」还差几格，试着把橙峰往" + (s.Delay(first)>0?"左":"右") + "移。");
            } else if (s.candidate < 0) MedReject("请在右侧选择要屏蔽的对象。");
            else if (chart.masks[s.candidate] != chart.All) {
                int i = 0;
                while ((chart.masks[s.candidate] & (1 << i)) != 0) i++;
                MedReject("「" + chart.scenes[i] + "」仍有反应。比较几段记录里出现的人。");
            } else MedFinish("共同刺激源    /    " + chart.filters[s.candidate] + "      关联已定位。");
        });
    }

    // This is always the same spring-loaded key. Moving off its face,
    // lifting the finger, or pausing disarms it without applying an effect.
    void MedCure()
    {
        var s = med;
        bool compulsory=s.bed==712;
        int ordinal = s.bed == 3 ? 1 : s.bed == 9 ? 2 : compulsory?4:3;
        var confirm = new Rect(1043,327,350,132);
        if (!s.Complete) {
            bool useE = KeyHeld(Key.E);
            bool left = mouse != null && mouse.leftButton.isPressed;
            if(compulsory) {
                if(panelAge>=1.92f)s.grip=1;
            } else if (autoTest) {
                if (panelAge >= .97f) {
                    if (s.attempts == 0 && alternate && s.progress > .27f) s.grip = 0;
                    else s.grip = 1;
                }
            } else if (!blockInput && panelAge > .18f) {
                if (MedClick && confirm.Contains(pointer)) s.grip = 1;
                if (KeyDown(Key.E)) s.grip = 2;
                if ((s.grip == 1 && (!left || !confirm.Contains(pointer))) ||
                    (s.grip == 2 && !useE)) s.grip = 0;
            } else s.grip = 0;
            float p = s.progress;
            if (s.grip != 0) {
                s.progress = Min(1,p + Time.deltaTime/(compulsory?4.1f:2.2f));
                if (p == 0) { Sfx("switch",.35f); s.note = ""; }
                if (FloorToInt(p*5) != FloorToInt(s.progress*5)) Sfx("button",.3f);
            } else if (p > 0) {
                s.progress = 0; s.attempts++; s.note = "已松开，干预未执行。";
                Sfx("switch",.29f);
                LogCheck("CANCEL HOLD " + s.mode);
            }
            if (s.progress >= 1) {
                MedFinish($"已完成第 {ordinal} 例干预。事实记忆保留，关联反应已消退。",2.1f);
            }
        }
        MedFrame("02     /     定向干预", compulsory?"强制记忆关联干预":"记忆关联干预",
            compulsory?"防疫署已接管执行权限。":"按住执行键，直到指示条填满。完成前松手可撤回。", compulsory?"医师 0712   /   第四例":$"床位    {s.bed:000}     /     第 {ordinal} 例");
        float damping = s.progress;
        Box(new Rect(163,266,802,380),Cathode);
        Txt(new Rect(193,286,680,42),"关联反应    /    " + (s.bed == 3 ? "说话的女人" : s.bed == 9 ? "签名的主人" : compulsory?"017 号监护员":"当年的孩子"),24,Milk);
        var graph = new Rect(191,353,748,178);
        Box(graph,"FFFFFF",1,MedScope(0,0,true,true));
        float amp = graph.height*(1-damping*.93f);
        Box(new Rect(graph.x,graph.center.y-amp/2,graph.width,amp),"FFFFFF", 1-damping,MedScope(1,0,false,true));
        MedSweep(graph);
        Txt(new Rect(192,566,409,43),"身份与事实记忆      保留",21,Greys);
        Txt(new Rect(584,566,352,43),s.Complete ? "反应平息" :
            damping > 0 ? "干预准备中" : "等待执行",21,Phosphor,Right);
        Box(new Rect(1004,266,428,380),Enamel);
        Txt(new Rect(1044,275,354,44),compulsory?"执行方     /     防疫署":"执行键     /     按住 E 或左键",19,Letter);
        bool down = s.grip != 0;
        Box(new Rect(confirm.x-5,confirm.y-5,360,151),"091C23");
        Box(new Rect(confirm.x,confirm.y+10,350,132),"975738");
        Rect face = confirm;
        if (down) face.y += 8;
        Box(face,down ? Rust : confirm.Contains(pointer) ? "FFD697" : "EDAC6F");
        Box(new Rect(face.x,face.y,face.width,4),"FFE4B2");
        Txt(face, s.Complete ? "干预完成" : compulsory?"远程执行":"执行干预",32,"251F1A",Mid,true);
        for (int i=0;i<20;i++)
            Box(new Rect(1043+17.6f*i,494,15,15),i < FloorToInt(s.progress*20) ? s.Complete ? Phosphor : Amber : "35505B");
        int completed = s.Complete ? ordinal : ordinal-1;
        Txt(new Rect(1043,542,350,72),compulsory?$"本班已完成      {completed} / 4":$"本班已完成      {completed} / 3",21,s.Complete ? Phosphor : Dust,Mid);
        Txt(new Rect(166,717,1040,64),s.note == "" ?
            compulsory?"已免除本人签字。事实记忆将完整保留。":"患者已签署干预同意书。干预完成后无法撤回。" : s.note,23,s.Complete ? Phosphor : Milk);
        Txt(new Rect(1200,708,230,78),FloorToInt(100*s.progress) + " %",38,s.Complete ? Phosphor : Amber,Right);
    }
    // Three points in a four-wire bus. At each column the operator can bridge
    // one adjacent pair. A line travelling three rows therefore has one route.
    static readonly int[] FeedOrder = {4,1,2,3};
    static readonly string[] Feeds = {"照明", "门禁", "呼叫", "监测"};
    readonly int[] feedNow = new int[4];
    void MedBridge(int col, int direction)
    {
        med.dials[col] = (med.dials[col] + direction + 4)%4;
        MedStep("lock");
    }
    Texture2D MedCircuit()
    {
        int[] d = med.dials;
        return MedSheet(3,828,296,d[0]+4*d[1]+16*d[2], g => {
            for (int i=0;i<4;i++) feedNow[i]=i+1;
            Color32[] tone = { Hex("F5BA71"),Hex("7AD6C9"),Hex("DDD5ED"),Hex("F38468") };
            for (int x=9;x<826;x+=18)
                for (int y=9;y<296;y+=18) g.Wire(x,y,x,y,Hex("23414B"),1);
            for (int i=0;i<3;i++) {
                int x = 276*i;
                if (i>0) g.Wire(x,0,x,295,Hex("44616A"),1);
                int slot = d[i];
                for (int j=0;j<4;j++) {
                    int target = slot==0 ? j : j==slot ? j-1 : j+1==slot ? j+1 : j;
                    int y = 37+74*j, v = 37+74*target;
                    var tint = tone[feedNow[j]-1];
                    g.Wire(x, y, x+74, y, tint, 2);
                    g.Wire(x+74, y, x+202, v, Hex(Cathode), 6);
                    g.Wire(x+74, y, x+202, v, tint, 2);
                    g.Wire(x+202, v, x+276, v, tint, 2);
                    g.Wire(x+74,y,x+74,y,tint,5);
                    g.Wire(x+202,v,x+202,v,tint,5);
                    if (target != j) {
                        g.Wire(x+74,y,x+74,y,Hex(Cathode),2);
                        g.Wire(x+202,v,x+202,v,Hex(Cathode),2);
                    }
                }
                if (slot > 0) (feedNow[slot-1],feedNow[slot]) = (feedNow[slot],feedNow[slot-1]);
            }
        });
    }
    void MedPower()
    {
        var s=med;
        MedFrame("00     /     电力抢修","应急馈线切换",
            "点击各段上方的箭头，切换交叉的两路导线。让右侧每个接口的来线编号与铭牌相符。",
            s.Complete ? "旧住院部     /     通电" : "旧住院部     /     离线");
        const int x=340,y=315;
        Txt(new Rect(164,252,154,48),"备用电源",21,Amber);
        Txt(new Rect(1190,252,242,48),"来线     /     铭牌",20,Greys);
        for (int i=0;i<3;i++) {
            float a = x+276*i;
            int step=s.dials[i];
            string state = step==0 ? "直通" : "换 " + step + "、" + (step+1);
            Txt(new Rect(a+58,247,160,55),((char)('A'+i))+"   "+state,21,step==0 ? Letter : Amber,Mid);
            if (s.Complete) continue;
            bool aid = MedAuto && (!alternate || s.attempts>0) && step!=3-i;
            if (Tap(new Rect(a+6,247,52,55),"‹",false,aid && step==0 && i==0,26)) MedBridge(i,-1);
            else if (Tap(new Rect(a+218,247,52,55),"›",false,aid,26)) MedBridge(i,1);
        }
        Box(new Rect(x,y,828,296),Cathode);
        Box(new Rect(x,y,828,296),"FFFFFF",1,MedCircuit());
        int right=0;
        for (int j=0;j<4;j++) {
            bool match=feedNow[j]==FeedOrder[j];
            if (match) right++;
            var a=new Rect(164,y+74*j+7,176,60);
            var b=new Rect(1168,a.y,264,60);
            Box(a,Enamel);Box(b,match ? "285A54" : Enamel);
            Txt(a, "输入    0"+(j+1),22,Milk,Mid);
            Txt(new Rect(1186,a.y,52,60),"0"+feedNow[j],23,match ? Phosphor : Amber,Mid);
            Txt(new Rect(1251,a.y,172,60),"/     0"+FeedOrder[j]+"   "+Feeds[j],21,Milk);
            Box(new Rect(1426,a.y,6,60),match ? Phosphor : Amber);
        }
        Txt(new Rect(166,620,920,50),"看准交叉点。每段最多让一条线升高或降低一层。",21,Letter);
        Txt(new Rect(1132,620,298,50),right+"  /  4    已接通",21,Phosphor,Right);
        MedFooter("从最下方的 04 号电源开始，沿线找到通往照明的路径。","合上总闸",
            MedAuto && (right==4 || (alternate && s.attempts==0)),() => {
                if (right==4) { Sfx("switch",.56f); MedFinish("电力恢复。照明、门禁、呼叫与监测均已接通。"); }
                else MedReject("线路错接。04 要上升三层，每段都必须让它向上走一格。");
            });
    }

    // The public index contains anonymous stimuli and timestamps only.
    static readonly string[] OldSample = { "42    /    09:05", "16    /    09:15", "31    /    09:35" };
    static readonly string[] OldScenes = { "A   ·   人物跌倒", "B   ·   静态照片", "C   ·   戒指特写" };
    static readonly string[] OldNotes = { "动态影像     /     远景", "单张相纸     /     正面", "动态影像     /     近景" };
    static readonly string[] RepeatDates = { "01 月 05 日", "04 月 04 日", "01 月 11 日" };
    static readonly int[] OldOrder = {1,2,0};
    static Rect Slip(int i) => new Rect(176+i*430,470,382,81);
    void MedExchange(int a,int b)
    {
        int[] d=med.dials;
        (d[a],d[b])=(d[b],d[a]);
        med.drag=med.candidate=-1;
        MedStep("paper");
    }
    void MedSlip(Rect rect, int sample, bool selected)
    {
        Box(rect,selected ? "FFE3B4" : "D3CBB2");
        Box(new Rect(rect.x+10,rect.y+9,5,rect.height-18),selected ? "C16638" : "5A7574");
        Txt(new Rect(rect.x+31,rect.y+6,338,24),"原始标签      /      采样室  04",16,"456061");
        Txt(new Rect(rect.x+30,rect.y+28,332,42),"N°  "+OldSample[sample],26,"1A333A");
        for (int i=0;i<10;i++) Box(new Rect(rect.x+304+6*i,rect.y+32,i%3==0 ? 4 : 2,32),"486268");
    }
    Texture2D MedStill(int card)
    {
        return MedSheet(4+card,384,95,card,g => {
            Color32 pale=Hex("B4D0C6"),light=Hex("E3B57D"),dim=Hex("35525A"),black=Hex("122D37");
            void Path(Color32 c,int w,params int[] xy) {
                for(int i=2;i<xy.Length;i+=2) g.Wire(xy[i-2],xy[i-1],xy[i],xy[i+1],c,w);
            }
            void Oval(int x,int y,int rx,int ry,int w,Color32 c){
                for(int i=0;i<48;i++) {
                    float a=PI*i/24,b=PI*(i+1)/24;
                    g.Wire(x+RoundToInt(Cos(a)*rx),y+RoundToInt(Sin(a)*ry),
                           x+RoundToInt(Cos(b)*rx),y+RoundToInt(Sin(b)*ry),c,w);
                }
            }
            for(int x=10;x<383;x+=18) {
                g.Wire(x,3,x+4,3,dim,2);
                g.Wire(x,91,x+4,91,dim,2);
            }
            if(card==0){
                Path(dim,1,32,78,355,78);
                Path(dim,1,55,78,55,19,120,19,120,78);
                Path(dim,1,278,78,302,51,328,76);
                Oval(92,31,7,7,2,pale);
                Path(pale,3,86,41,78,60,68,74);
                Path(pale,2,78,58,96,62,99,74);
                Path(pale,2,87,42,101,47,118,40);
                Oval(233,43,8,8,3,light);
                Path(light,4,223,51,201,65);
                Path(light,2,202,64,185,53,174,73);
                Path(light,2,203,66,188,71,159,68);
                Path(light,2,217,55,234,72,244,73);
                Path(light,1,218,54,208,35,191,32);
            } else if(card==1){
                Path(dim,2,118,16,118,78,265,78,265,16,118,16);
                Path(pale,1,159,75,162,64,184,55,184,49,178,40,178,27,187,21,199,21,206,27,206,40,199,49,199,55,222,64,225,75);
                Path(light,3,175,56,174,32,180,23,193,19,206,23,211,34,211,56);
                Path(light,1,184,55,192,65,199,55);
                Path(dim,1,63,26,96,26,96,67,63,67,63,26);
                Path(dim,1,287,26,320,26,320,67,287,67,287,26);
            } else {
                Oval(190,65,64,12,2,dim);
                Oval(189,49,50,29,4,light);
                Oval(189,46,42,22,1,pale);
                Path(black,1,180,35,201,35);
                Path(pale,2,220,28,236,20,241,23,240,34,232,39,224,39,220,28);
                Path(dim,1,96,18,96,76,116,76);
                Path(dim,1,282,18,282,76,262,76);
            }
            for(int i=9;i<89;i+=4) g.Wire(0,i,383,i,new Color32(27,56,64,145),0);
        });
    }
    void MedArchive()
    {
        var s = med;
        MedFrame("03     /     旧柜底联", s.review ? "核对复测日期" : "复原采样标签",
            s.review ? "比对两次采样的日期。请选择间隔整三个月的那一份样本，查找缺失卷号。" :
            "对照放映员的留言。依次点选两张纸签即可交换，也可直接拖动纸签。","匿名样本     /     三卷");
        int first = -1;
        for (int i=0;i<3;i++) if (s.dials[i]!=OldOrder[i]) { first=i; break; }
        bool skipFix=alternate && s.attempts==0;
        for(int i=0;i<3;i++) {
            int x=162+i*430;
            Box(new Rect(x,255,410,313),Cathode);
            Box(new Rect(x+13,269,384,95),"FFFFFF",1,MedStill(i));
            Txt(new Rect(x+18,374,376,41),OldScenes[i],24,Milk,Left,true);
            Txt(new Rect(x+18,418,376,33),s.review ? "样本    /    "+OldSample[s.dials[i]] : OldNotes[i],19,Greys);
            var r=Slip(i);
            if (s.review) {
                Box(r,Enamel);
                Txt(r, "初测    /    01 月 04 日",22,Letter,Mid);
                if (Tap(new Rect(x,576,410,68), "复测    /    " + RepeatDates[i],
                    s.candidate==i, MedAuto && s.candidate!=1 && i==1, 22) && !s.Complete) {
                    s.candidate=i; MedStep("paper");
                }
            } else {
                if (MedClick && r.Contains(pointer)) {
                    if (s.candidate>=0 && s.candidate!=i) MedExchange(s.candidate,i);
                    else {
                        s.drag=i;
                        s.candidate=s.candidate==i ? -1 : i;
                        MedStep("paper");
                    }
                }
                MedSlip(r,s.dials[i],s.candidate==i || (r.Contains(pointer)&&s.drag<0));
            }
        }
        if(!s.review) {
            if(s.drag>=0) {
                if(holding) MedSlip(new Rect(Clamp(pointer.x-191,117,1098),Clamp(pointer.y-40,78,734),382,81),s.dials[s.drag],true);
                else {
                    int a=s.drag; s.drag=-1;
                    for(int b=0;b<3;b++)
                        if (a!=b && new Rect(162+b*430,255,410,313).Contains(pointer)) MedExchange(a,b);
                }
            }
            if(MedAuto && !skipFix && first>=0)
                MedExchange(first,System.Array.IndexOf(s.dials,OldOrder[first]));
            Txt(new Rect(164,581,1250,39),"「那天我先拍了戒指，过了整十分钟才拍到有人跌倒。",21,Letter);
            Txt(new Rect(164,625,1250,39),"　第三次采样只用了一张照片，放映机都没开。」　　—— 放映员",21,Letter);
        }
        if(!s.review) {
            MedFooter(s.candidate>=0 ? "再点另一张纸签交换位置。" : "纸签标有样本编号和采样时间。归位后可核对复测日期。",
                "恢复标本索引",MedAuto && (first<0 || skipFix),() => {
                    if (first>=0) {
                        MedReject(s.dials[1]!=2 ? "31 号用的是静态照片，核对 B 卷下的样本编号。" :
                            "再看时刻。拍戒指在前，拍人物在后，两卷相隔十分钟。");
                    } else {
                        s.review=true; s.candidate=s.drag=-1;
                        MedStep("ding"); s.next=panelAge+1.2f;
                        LogCheck("ARCHIVE LABELS 16 31 42");
                    }
                });
        } else {
            MedFooter("点击样本的复测日期。核对后，从进纸口取回编号。","查找卷号",
                MedAuto && s.candidate==1,() => {
                    if(s.candidate!=1) MedReject("初测是 1 月 4 日。请找出 4 月 4 日复测的样本。");
                    else MedFinish("31 号索引已提交。原始影像尚未授权。");
                });
        }
    }
}
