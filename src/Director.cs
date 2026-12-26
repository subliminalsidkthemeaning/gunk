enum Phase { Air, Intro, Roam, Errand, Climb, Windup, Act, Fail, Caught, Win, Drag, Land }

sealed partial class Director {
    public readonly Stage S;
    Physics P => S.P;
    public Mood Mood = Mood.Annoying;
    public HashSet<string> Off = [];
    public Phase State;
    public long Since, Next, Calm, Grudge;
    public Action<string> Say = _ => { };
    public bool Swear;
    public Act? Current;
    Act? previous;
    Phase? after;
    bool first = true, behaving;
    long lastStep, now, ignored;
    int duration, fail, tail;
    Motion roam;
    double errand;
    Action arrive = () => { };
    static Random R => Random.Shared;

    public Director(Stage s) { S = s; Schedule(); }
    public void Schedule() { Next = now + Timing.Interval(Mood); }
    void Enter(Phase phase) { Since = now; State = phase; }
    // Lands him on the floor first if he is up somewhere, then carries on with that phase.
    void Settle(Phase next) {
        P.X = Math.Clamp(P.X, P.Left, P.Right);
        if (P.Y >= P.Floor && P.Ledge.H == 0) { P.Y = P.Floor; Enter(next); return; }
        P.Drop(); after = next; Enter(Phase.Air);
    }

    // With the microphone on he walks, sits and sleeps. No crimes, no talking, no climbing.
    public bool Behave {
        get => behaving;
        set {
            if (behaving == value) return;
            behaving = value;
            if (value) {
                if (State is Phase.Act or Phase.Fail or Phase.Windup or Phase.Climb or Phase.Errand) Stop();
                else if (State is Phase.Win or Phase.Caught or Phase.Roam && P.Ledge.H == 0) Roam();
            }
            Schedule();
        }
    }
    public void Suspend() {
        if (State is Phase.Act or Phase.Fail or Phase.Windup or Phase.Drag or Phase.Climb or Phase.Errand || P.Ledge.H != 0) Stop();
    }
    public void Resume(long delta) { Since += delta; Next += delta; }
    public void Stop() {
        Current?.Cancel(S); Current = null;
        P.Dragging = false;
        P.Drop(); after = Phase.Roam; Enter(Phase.Air);
        Schedule(); S.Clean();
    }
    public void Catch() {
        Calm = 0; ignored = 0;
        if (State is not (Phase.Windup or Phase.Act or Phase.Fail)) return;
        Current?.Cancel(S); Current = null;
        TabDebt.Hurry();
        Schedule();
        Settle(Phase.Caught);
        S.Pose(P.Air ? Motion.Fall : Motion.Idle, 2);
        if (R.Next(4) == 0) Say("i let you win");
    }
    public void Grab() { Stop(); P.Dragging = true; P.Air = false; Enter(Phase.Drag); }
    public void Throw(double vx, double vy) { P.Dragging = false; P.Drop(vx, vy); after = null; Enter(Phase.Air); }

    static readonly Motion[] Calmly = [Motion.Walk, Motion.Walk, Motion.Walk, Motion.Idle, Motion.Sit, Motion.Sit, Motion.Sleep];
    static readonly Motion[] Bored = [
        Motion.Walk, Motion.Walk, Motion.Walk, Motion.Walk, Motion.Walk, Motion.Idle, Motion.Sit, Motion.Sit, Motion.Sleep,
        Motion.Mimic, Motion.Shuffle, Motion.Cry, Motion.Tongue, Motion.Type, Motion.Dust
    ];
    void Roam() {
        Enter(Phase.Roam);
        var options = behaving ? Calmly : Bored;
        Motion next;
        do next = P.Ledge.H != 0 ? Motion.Walk : options[R.Next(options.Length)]; while (next == roam && next != Motion.Walk);
        roam = next;
        duration = roam switch {
            Motion.Sleep => R.Next(18000, 45000),
            Motion.Sit => R.Next(5000, 14000),
            Motion.Walk => R.Next(4000, 11000),
            Motion.Idle or Motion.Mimic => R.Next(2500, 7000),
            _ => R.Next(2200, 4200)
        };
        if (P.Ledge.H == 0) S.Reverse = P.X > P.Right - 120 || P.X > P.Left + 120 && R.Next(2) == 0;
    }
    void Linger(Motion m, int time) { Enter(Phase.Roam); roam = m; duration = time; }
    void Errand(double x, Action then) { errand = x; arrive = then; Enter(Phase.Errand); }

    // Between crimes he finds somewhere to be.
    void Wander(Target t) {
        Taskbar.Look(P.Area);
        int pick = R.Next(12);
        if (pick < 2 && !behaving && CanClimb(t)) {
            Errand(t.Rect.Left, () => { S.Target = t; Enter(Phase.Climb); });
        } else if (pick == 2 && Taskbar.Start is int start) {
            Errand(start + 30 * P.Scale, () => { S.Reverse = true; Linger(Motion.Sleep, R.Next(18000, 40000)); });
        } else if (pick == 3) {
            Errand(P.Right, () => { S.Reverse = false; Linger(Motion.Sit, R.Next(6000, 12000)); });
        } else Roam();
    }
    bool CanClimb(Target t) => Native.CanMove(t) && t.Rect.Top > P.Area.Top + 52 * P.Scale && t.Rect.Top < P.Floor - 160 &&
        t.Rect.Left > P.Left && t.Rect.Left < P.Right - 150;

    public void Start(Act act, Target target, int failure = -1) {
        Current = previous = act; S.Begin(target); Enter(Phase.Windup); fail = failure;
        S.Reverse = S.Mouse.X < P.X;
        ignored++;
    }
    void Choose(Target t) {
        S.Target = t;
        Schedule();
        if (TabDebt.Open) return;
        var choices = Act.All.Where(a => a != previous && !Off.Contains(a.Name) && (Mood != Mood.Chill || !a.Disruptive) && a.Ready(S)).ToArray();
        if (choices.Length == 0) return;
        int Weight(Act a) => a.Weight * (a.Disruptive ? 1 + (int)Math.Min(ignored, 3) + (now < Grudge ? 3 : 0) : 1);
        int n = R.Next(choices.Sum(Weight));
        var which = choices.First(a => (n -= Weight(a)) < 0);
        int bad = R.Next(3) != 0 ? -1 : which switch { Theft => 0, Hide => 1, Shove => 5, Eat => 4, Judge or Friend => -1, _ => R.Next(2, 10) };
        Start(which, t, bad);
    }

    public void Tick(long clock, double dt, Target t) {
        now = clock; S.Clock = clock; S.Dt = dt;
        int ms = (int)(now - Since);
        if (P.Air && State != Phase.Air) { after = null; Enter(Phase.Air); ms = 0; }
        switch (State) {
            case Phase.Drag: S.Pose(Motion.Grab, ms < 230 ? 2 : 5); return;
            case Phase.Air:
                S.Pose(P.Vy < 0 ? Motion.Jump : Motion.Fall, 2);
                if (!P.Fly(dt)) return;
                S.Sound("thud");
                if (first) { first = false; Enter(Phase.Intro); } else if (after == Phase.Roam) Roam();
                else Enter(after ?? Phase.Land);
                after = null;
                return;
            case Phase.Intro:
                S.Pose(ms < 1300 ? Motion.Plant : Motion.Idle, ms < 880 ? 9 : ms < 1700 ? 3 : 0);
                if (ms >= 1700) { Say("hi. hold Esc to make me leave"); Linger(Motion.Idle, 4500); }
                return;
            case Phase.Land:
                S.Pose(ms < 840 ? Motion.Land : Motion.Stomp, 5);
                if (ms > 1740) Roam();
                return;
            case Phase.Errand:
                Step();
                if (S.Go(errand, Motion.Walk)) arrive();
                return;
            case Phase.Climb:
                if (Native.Rect(t.H) != S.Target.Rect || t.H != S.Target.H || Native.IsIconic(t.H)) { P.Drop(); return; }
                S.Pose(Motion.Climb, 1); P.Y -= dt * 225;
                if (P.Y <= t.Rect.Top) { P.Ledge = t; P.Y = P.Floor; P.X = t.Rect.Left + P.Margin + 2; Roam(); S.Reverse = false; }
                return;
            case Phase.Roam:
                if (!behaving && now >= Next && now >= Calm && P.Ledge.H == 0 && roam != Motion.Sleep) { Choose(t); if (State != Phase.Roam) return; }
                if (ms > duration) {
                    if (P.Ledge.H != 0) { P.Drop(130, -310); return; }
                    Wander(t);
                    if (State != Phase.Roam) return;
                }
                S.Pose(roam, roam switch { Motion.Sleep => 10, Motion.Cry => 8, Motion.Shuffle or Motion.Type => 4, _ => 0 });
                if (roam == Motion.Walk) {
                    Step();
                    if (P.Move((S.Reverse ? -1 : 1) * Timing.Speed(roam, P.Scale), dt)) S.Reverse = !S.Reverse;
                }
                return;
            case Phase.Windup:
                // The face gives him away a beat before the feet do.
                if (ms < 250) S.Pose(Motion.Idle, 1);
                else if (ms < 1050) { S.Pose(Motion.Sneak, 1); P.Move((S.Reverse ? -1 : 1) * Timing.Speed(Motion.Sneak, P.Scale), dt); } else S.Pose(Motion.Pounce, ms < 1200 ? 1 : 6);
                if (ms < Timing.Windup) return;
                S.Mark(); S.Mouse = Cursor.Position;
                if (fail >= 0) { tail = 0; Enter(Phase.Fail); return; }
                Current!.Start(S); Enter(Phase.Act);
                if (R.Next(4) == 0) Say(Lines.Pick(Swear));
                return;
            case Phase.Act:
                if (ms < Current!.Duration && !S.Stop) { Current.Tick(S, ms); return; }
                Current.Undo(S); Current = null; Schedule();
                if (S.Failed) Settle(Phase.Land);
                else { S.Sound("giggle"); Settle(Phase.Win); }
                return;
            case Phase.Win:
                if (S.Sulk) S.Pose(Motion.Stomp, 5);
                else S.Pose(Motion.Victory, ms < 220 ? 6 : 7);
                if (ms <= 1900) return;
                if (Mood == Mood.Feral && !S.Sulk && R.Next(4) == 0) Next = now + 3000;
                Roam();
                return;
            case Phase.Caught:
                S.Pose(ms < 440 ? Motion.Idle : ms < 2050 ? Motion.Clap : Motion.Run, ms < 300 ? 2 : ms < 1850 ? 3 : 0);
                if (ms > 2050 && P.Move((S.Reverse ? -1 : 1) * Timing.Speed(Motion.Run, P.Scale), dt)) S.Reverse = !S.Reverse;
                if (ms > 3500) Roam();
                return;
            case Phase.Fail: Fail(ms); return;
        }
    }
    void Step() {
        if (now - lastStep < Timing.Cell(Motion.Walk) * 4) return;
        S.Sound("step"); lastStep = now;
    }
}
