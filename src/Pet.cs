using Timer = System.Windows.Forms.Timer;

// Owns the windows and the clock: reads input, asks the guard, runs the director, draws the frame.
sealed class Pet : IDisposable {
    readonly Physics p = new();
    readonly Overlay view = new();
    readonly Timer timer = new() { Interval = 15 };
    readonly Sounds sounds = new();
    readonly Director d;
    readonly Stage s;
    readonly Extras extras;
    readonly Tray tray;
    long now, last, started, paused, escape, guard, devices, pressed, nextBlink, blinkUntil;
    bool pass, suspended, leaving, mine;
    string? screen, watched;
    bool mic;
    Target front;
    string? browser;
    Point mouse, offset;
    long dragged;
    double vx, vy;
    readonly Petting petting = new();
    readonly Queue<long> throws = new();
    int key = -1, px, py;

    public Director Director => d;
    public Stage Stage => s;
    public Physics Physics => p;
#if LAB
    public Cursor Pointer { set => view.Cursor = value; }
#endif
    public Action<long> Watch = _ => { };

    public Pet() {
        s = new(p, false); d = new(s); extras = new(s);
        tray = new(d) { Exit = Quit, Status = Status };
        s.Sound = name => { if (tray.Audio && !d.Behave) sounds.Play(name); };
        s.Prop = extras.Prop;
        s.Clean = extras.Clean;
        d.Say = line => { if (!d.Behave) extras.Speech(line); };
        view.MouseDown += (_, e) => Press(e.Button);
        view.MouseUp += (_, _) => Release();
        timer.Tick += (_, _) => Tick();
    }

    // Why he is hiding or being good, in words for the tray.
    public string? Status() {
        if (tray.Pause > Environment.TickCount64) return $"gone for {(tray.Pause - Environment.TickCount64) / 60000 + 1} more minutes";
        if ((screen ?? watched) is string why) return "hiding: " + why;
        return mic && !tray.IgnoreMic ? "behaving: mic is on" : null;
    }

    void Press(MouseButtons button) {
        if (button == MouseButtons.Right) { tray.Menu(); return; }
        if (button != MouseButtons.Left) return;
        if (mine && d.State is (Phase.Caught or Phase.Air)) return;
        mine = true;
        if (d.State is Phase.Windup or Phase.Act or Phase.Fail) { d.Catch(); return; }
        mouse = Cursor.Position; offset = new((int)p.X - mouse.X, (int)p.Y - mouse.Y);
        dragged = Environment.TickCount64; vx = vy = 0;
        d.Grab(); view.Capture = true;
    }
    bool OnHim(Point pos) => Math.Abs(pos.X - p.X) < 18 * p.Scale && pos.Y < p.Y && pos.Y > p.Y - 50 * p.Scale;
    void Release() {
        if (!p.Dragging) return;
        view.Capture = false;
        long t = Environment.TickCount64;
        if (t - dragged > 120) vx = vy = 0;
        d.Throw(vx, vy);
        if (Math.Abs(vx) + Math.Abs(vy) < 320) return;
        throws.Enqueue(t);
        while (throws.Peek() < t - Timing.ThrowWindow) throws.Dequeue();
        if (throws.Count >= 3) d.Grudge = t - started + Timing.Calm;
    }
    void Drag(Point pos) {
        if (!Native.Held) { Release(); return; }
        if (pos == mouse) return;
        double rate = 1000.0 / Math.Max(8, now - dragged);
        vx = Math.Clamp((pos.X - mouse.X) * rate, -2400, 2400); vy = Math.Clamp((pos.Y - mouse.Y) * rate, -2400, 2400);
        p.X = pos.X + offset.X; p.Y = pos.Y + offset.Y; mouse = pos; dragged = now;
        if (!p.Area.Contains(pos)) p.Area = Native.Floor(pos).space;
    }

    // True while he has to be invisible.
    bool Hidden(long elapsed) {
        nint h = Native.GetForegroundWindow();
        if (now >= guard || h != 0 && front.H != h) {
            guard = now + 350;
            // Windows reports no front window for a moment during every switch. Keep the old answer.
            if (h != 0) front = Native.Front();
            screen = Guard.Screen(front, p.Center);
            if (browser != front.Name) { browser = front.Name; s.BrowserTime = 0; }
            if (d.State is not (Phase.Climb or Phase.Act or Phase.Fail)) p.Refresh();
            Timing.Tempo = Night.Late ? .65 : 1;
        }
        if (now >= devices) { devices = now + 1800; watched = Guard.Watched(); mic = Guard.Microphone(); }
        d.Behave = mic && !tray.IgnoreMic;
        p.CheckLedge(front);
        if (front.Browser) s.BrowserTime += elapsed;

        // A held button means dragging or selecting, so he gets out of the way. A plain click doesn't count.
        if (!Native.Held) { pressed = 0; mine = false; } else if (pressed == 0) pressed = now;
        bool busy = pressed != 0 && !mine && !p.Dragging && now - pressed > Timing.HeldGrace;
        return screen != null || watched != null || tray.Pause > now || busy;
    }

    void Tick() {
        now = Environment.TickCount64;
        long elapsed = now - last; last = now;
        TabDebt.Tick();
        if (leaving) {
            if (!TabDebt.Open || now - escape > 10000) Application.ExitThread();
            return;
        }
        if (Native.Escape) { if (escape == 0) escape = now; } else escape = 0;
        if (escape != 0 && now - escape >= Timing.Escape) { Quit(); return; }
        // The PC slept. Undo anything half done and carry on as if no time passed.
        if (elapsed > 5000) { d.Stop(); d.Resume(elapsed); elapsed = 0; }
        if (Hidden(elapsed)) {
            if (!suspended) { suspended = true; paused = now; d.Suspend(); view.Pointer(false); view.Hide(); extras.Dispose(); key = -1; }
            timer.Interval = 100;
            return;
        }
        if (suspended) { d.Resume(now - paused); suspended = false; elapsed = 0; }
        var pos = Cursor.Position;
        // He can move between the click and its message, so a press on him counts as soon as it's seen.
        if (!mine && d.State is (Phase.Windup or Phase.Act or Phase.Fail) && Native.Held && OnHim(pos)) { mine = true; d.Catch(); }
        if (p.Dragging) Drag(pos);
        else if (petting.Stroked(now, pos, p)) { d.Catch(); d.Calm = now - started + Timing.Calm; }
        d.Tick(now - started, Math.Min(.055, elapsed * .001), front);
        extras.Tick(now);
        Draw(pos);
        Watch(now - started);
    }

    void Draw(Point pos) {
        if (now >= nextBlink) { blinkUntil = now + 125; nextBlink = now + Random.Shared.Next(2100, 6500); }
        // His feet hang over the taskbar, but clicks there still belong to the taskbar.
        bool through = pos.Y >= p.Area.Bottom && !p.Dragging && !s.InvisiblePointer;
        if (through != pass) view.Pass = pass = through;
        int look = Math.Sign(pos.X - (int)p.X) * (s.Reverse ? -1 : 1);
        int vertical = Math.Clamp((pos.Y - (int)p.Y + 35 * p.Scale) / 100, -1, 1);
        int frame = s.Motion == Motion.Mimic ? Mimic(pos) : s.Frame & 7;
        int turns = d.Rolling ? s.Frame & 3 : 0;
        bool blink = now < blinkUntil, night = s.Night || Night.Late;
        int hash = HashCode.Combine(s.Motion, frame, p.Scale * 8 + turns, s.Face, s.Reverse, look + vertical * 3, blink, night);
        int x = (int)p.X - p.Scale * 36, y = (int)p.Y - p.Scale * 64;
        if (hash != key) {
            using var b = Sprite.Frame(s.Motion, frame, p.Scale, s.Face, s.Reverse, look, blink, night, vertical, turns);
            view.PaintAt(b, x, y); key = hash;
        } else if (x != px || y != py) view.Place(x, y);
        px = x; py = y;
        view.Pointer(s.InvisiblePointer);
        timer.Interval = s.Motion == Motion.Sleep ? 60 : 15;
    }
    // Bored, he tilts his head after the cursor.
    int Mimic(Point pos) => Math.Clamp((pos.X - (int)p.X) * (s.Reverse ? -1 : 1) / 90 + 4, 0, 7);

    public void Run() { started = last = Environment.TickCount64; timer.Start(); Application.Run(); }
    public void Quit() {
        if (leaving) return;
        leaving = true;
        escape = Environment.TickCount64;
        TabDebt.Hurry();
        d.Stop(); view.Pointer(false); view.Hide(); extras.Dispose(); tray.Hide();
        TabDebt.Hurry();
        if (!TabDebt.Open) { timer.Stop(); Application.ExitThread(); return; }
        if (!Native.Escape) TabDebt.Focus();
        timer.Interval = 15;
    }
    public void Dispose() {
        timer.Dispose(); d.Stop(); view.Pointer(false); view.Dispose(); tray.Dispose(); extras.Dispose(); sounds.Dispose();
    }
}

// Three slow circles on his head count as petting.
sealed class Petting {
    double angle, stroke;
    long seen;
    public bool Stroked(long now, Point pos, Physics p) {
        double dx = pos.X - p.X, dy = pos.Y - p.Y + 34 * p.Scale;
        double dist = Math.Sqrt(dx * dx + dy * dy) / p.Scale;
        if (dist is < 2 or > 15) { stroke = 0; return false; }
        double at = Math.Atan2(dy, dx), delta = Math.IEEERemainder(at - angle, Math.PI * 2);
        if (now - seen > 500 || Math.Abs(delta) > .75) stroke = 0;
        else stroke += delta;
        angle = at; seen = now;
        if (Math.Abs(stroke) < Math.PI * 6) return false;
        stroke = 0;
        return true;
    }
}
