using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class RainGame
{
    // Clinical instruments share a bezel, dial controls and the same commit key.
    // In particular, "rehearse" must use the same transitions as a live operator.
    sealed class ConsoleState
    {
        public string mode, note = "";
        public int bed, active, drag = -1, dragStart, candidate = -1, attempts, grip;
        public readonly int[] dials = new int[3];
        public float dragX, progress, next, finishAt = -1;
        public bool done, snapped;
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
    readonly Texture2D[] medPlots = new Texture2D[3];
    readonly int[] medPlotCodes = { -999, -999, -999 };

    IEnumerator Clinic(string mode)
    {
        var s = new ConsoleState { mode = mode, next = 1.1f };
        med = s;
        if (mode.StartsWith("trace")) s.bed = int.Parse(mode.Substring(5));
        if (mode.StartsWith("cure")) s.bed = int.Parse(mode.Substring(4));
        panelAge = 0;
        lastTap = Time.frameCount;
        panel = "med_" + mode;
        LogCheck("PANEL " + panel);
        if (autoTest) yield return Shot("UI_" + mode);
        while (!s.done) {
            yield return null;
            if (paused) {
                if (!s.Complete) { s.drag = -1; s.grip = 0; s.progress = 0; }
                continue;
            }
            panelAge += Time.deltaTime;
            if (autoTest && !s.snapped && s.Complete) {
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
            case "trace3": case "trace9": case "trace17": MedTrace(); break;
            case "cure3": case "cure9": case "cure17": MedCure(); break;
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
        new[] { "她的请求", "她的解释" },
        new[] { "帮我带件外套", "晚上有点冷" },
        new[] { "外套", "妻子", "夜里的寒冷" },
        new[] { 1, 3, 2 });
    static readonly Chart Chart9 = new(
        new[] { "读者来信", "签收回执" },
        new[] { "信背的请求", "签名下的留言" },
        new[] { "信封的邮戳", "收件地址", "写信的人" },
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
        Txt(new Rect(x0, 245, 279, 40),s.bed == 3 ? "同一录音    /    两次反应" : "同步记录    /    0" + count,20,Phosphor);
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
            s.candidate < 0 ? (s.bed == 3 ? "已对时。试着屏蔽一项，让两次反应同时平息。" : "已对时。找出几段记录里让患者产生反应的同一个对象。") :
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
                MedReject("「" + chart.scenes[i] + "」仍有反应。" + (s.bed == 3 ? "想想这两句话是谁说的。" : "比较几段记录里出现的人。"));
            } else MedFinish("共同刺激源    /    " + chart.filters[s.candidate] + "      关联已定位。");
        });
    }

    // This is always the same spring-loaded key. Moving off its face,
    // lifting the finger, or pausing disarms it without applying an effect.
    void MedCure()
    {
        var s = med;
        int ordinal = s.bed == 3 ? 1 : s.bed == 9 ? 2 : 3;
        var confirm = new Rect(1043,327,350,132);
        if (!s.Complete) {
            bool useE = KeyHeld(Key.E);
            bool left = mouse != null && mouse.leftButton.isPressed;
            if (autoTest) {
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
                s.progress = Min(1,p + Time.deltaTime/2.2f);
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
        MedFrame("02     /     定向干预", "记忆关联干预",
            "按住执行键，直到指示条填满。完成前松手可撤回。", $"床位    {s.bed:000}     /     第 {ordinal} 例");
        float damping = s.progress;
        Box(new Rect(163,266,802,380),Cathode);
        Txt(new Rect(193,286,680,42),"关联反应    /    " + (s.bed == 3 ? Chart3.filters[Chart3.Match] : s.bed == 9 ? Chart9.filters[Chart9.Match] : "当年的孩子"),24,Milk);
        var graph = new Rect(191,353,748,178);
        Box(graph,"FFFFFF",1,MedScope(0,0,true,true));
        float amp = graph.height*(1-damping*.93f);
        Box(new Rect(graph.x,graph.center.y-amp/2,graph.width,amp),"FFFFFF", 1-damping,MedScope(1,0,false,true));
        MedSweep(graph);
        Txt(new Rect(192,566,409,43),"身份与事实记忆      保留",21,Greys);
        Txt(new Rect(584,566,352,43),s.Complete ? "反应平息" :
            damping > 0 ? "干预准备中" : "等待执行",21,Phosphor,Right);
        Box(new Rect(1004,266,428,380),Enamel);
        Txt(new Rect(1044,275,354,44),"执行键     /     按住 E 或左键",19,Letter);
        bool down = s.grip != 0;
        Box(new Rect(confirm.x-5,confirm.y-5,360,151),"091C23");
        Box(new Rect(confirm.x,confirm.y+10,350,132),"975738");
        Rect face = confirm;
        if (down) face.y += 8;
        Box(face,down ? Rust : confirm.Contains(pointer) ? "FFD697" : "EDAC6F");
        Box(new Rect(face.x,face.y,face.width,4),"FFE4B2");
        Txt(face, s.Complete ? "干预完成" : "执行干预",32,"251F1A",Mid,true);
        for (int i=0;i<20;i++)
            Box(new Rect(1043+17.6f*i,494,15,15),i < FloorToInt(s.progress*20) ? s.Complete ? Phosphor : Amber : "35505B");
        int completed = s.Complete ? ordinal : ordinal-1;
        Txt(new Rect(1043,542,350,72),$"本班已完成      {completed} / 3",21,s.Complete ? Phosphor : Dust,Mid);
        Txt(new Rect(166,717,1040,64),s.note == "" ?
            "患者已签署干预同意书。干预完成后无法撤回。" : s.note,23,s.Complete ? Phosphor : Milk);
        Txt(new Rect(1200,708,230,78),FloorToInt(100*s.progress) + " %",38,s.Complete ? Phosphor : Amber,Right);
    }
}
