// Everything a crime may touch. Reset puts all of it back.
sealed class Stage(Physics p, bool test) {
    public const double Gravity = 1950;
    public readonly Physics P = p;
    public readonly bool Test = test;
    public Motion Motion;
    public int Face;
    public bool Reverse, Stop, Failed, Sulk, InvisiblePointer, Night;
    public Target Target;
    public Point Origin, Mouse;
    public long BrowserTime, Clock;
    public double Dt;
    public Recovery? Receipt;
    public Action<string, int, int> Prop = (_, _, _) => { };
    public Action<string> Sound = _ => { };
    public Action Clean = () => { };
    long posed;
    double fall;
    int shake;

    public int Frame => (int)((Clock - posed) / Timing.Cell(Motion));
    public void Pose(Motion m, int face = 0) {
        if (m != Motion) posed = Clock;
        Motion = m; Face = face;
    }
    public void Begin(Target target) {
        Target = target; Mouse = Cursor.Position;
        Stop = Failed = Sulk = false;
        Mark();
    }
    public void Mark() { Origin = new((int)P.X, (int)P.Y); fall = 0; shake = 0; }
    public void Own(string kind) {
        Receipt = new() {
            Kind = kind,
            Handle = Target.H,
            Pid = Target.Pid,
            Birth = Target.Birth,
            Original = Target.Rect,
            WasMax = Target.Max,
            Pointer = Mouse,
            Sent = Mouse,
            Input = Native.Last
        };
        if (!Test) Receipt.Save();
    }
    public void Reset() {
        if (Receipt != null && !Test) {
            if (Receipt.Kind == "tab") TabDebt.Owe(Receipt);
            else { Receipt.Undo(); Recovery.Clear(); }
        }
        Receipt = null;
        InvisiblePointer = Night = false;
        Clean();
    }
    public void Forget() { Receipt = null; if (!Test) Recovery.Clear(); }

    public void At(double x, double y) {
        P.X = Math.Clamp(x, P.Left, P.Right);
        P.Y = Math.Clamp(y, P.Area.Top + 50 * P.Scale, P.Floor);
    }
    public void Leap(Point to, double u) {
        u = Math.Clamp(u, 0, 1);
        Reverse = to.X < Origin.X;
        At(Origin.X + (to.X - Origin.X) * u, Origin.Y + (to.Y - Origin.Y) * u - 340 * u * (1 - u));
    }
    // True once he is standing on the floor.
    public bool Fall() {
        if (P.Y >= P.Floor) { P.Y = P.Floor; return true; }
        fall += Gravity * Dt;
        P.Y = Math.Min(P.Floor, P.Y + fall * Dt);
        return false;
    }
    // True once he has reached x.
    public bool Go(double x, Motion how, int face = 0) {
        double step = Timing.Speed(how, P.Scale) * Dt;
        x = Math.Clamp(x, P.Left, P.Right);
        if (Math.Abs(x - P.X) <= step + 1) { P.X = x; return true; }
        Reverse = x < P.X;
        P.X += Reverse ? -step : step;
        Pose(how, face);
        return false;
    }
    // Moves the real pointer along with him. False means the user pulled it away.
    public bool HoldPointer(int lift) {
        if (Receipt == null) Own("cursor");
        if (Test) return true;
        var r = Receipt!;
        var m = Cursor.Position;
        shake = Math.Max(0, shake - 4) + Math.Abs(m.X - r.Sent.X) + Math.Abs(m.Y - r.Sent.Y);
        if (shake > 100 || Native.Held) return false;
        var b = Screen.FromPoint(P.Center).Bounds;
        var to = new Point(Math.Clamp((int)P.X, b.Left, b.Right - 1), Math.Clamp((int)P.Y - lift * P.Scale, b.Top, b.Bottom - 1));
        r.Track(to);
        Cursor.Position = to;
        return true;
    }
    public void Abort() { Stop = Failed = true; }
    public bool Valid => Test || Target.Same && !Native.IsIconic(Target.H) && !Native.Held;
}
