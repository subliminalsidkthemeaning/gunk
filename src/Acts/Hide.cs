sealed class Hide() : Act("Hide a window", Timing.Hide + 1550, 7, true) {
    const int Grip = 450, Pull = 1550;
    bool hidden, arrived;
    long danced;
    public override bool Ready(Stage s) => s.Target.Browser && s.Target.Birth != 0 && !Native.IsIconic(s.Target.H);
    public override void Start(Stage s) { s.Own("hide"); hidden = arrived = false; Taskbar.Look(s.P.Area); }
    public override void Tick(Stage s, int ms) {
        var t = s.Target; var r = t.Rect;
        int x = r.Left + r.Width / 2, y = r.Top + 26 + 50 * s.P.Scale;
        if (ms < Pull) {
            if (!s.Valid) { s.Abort(); return; }
            if (ms < Grip) { s.Pose(Motion.Jump, 1); s.Leap(new(x, y), ms / (double)Grip); return; }
            // Two tugs, the second one goes all the way.
            double u = (ms - Grip) / (double)(Pull - Grip);
            int dy = (int)(u < .35 ? 26 * Math.Sin(u / .35 * Math.PI) : 90 * Math.Pow((u - .35) / .65, 2));
            s.Pose(Motion.Climb, 5); s.At(x, y + dy);
            if (!s.Test && !t.Max) Recovery.Move(t.H, new(r.Left, r.Top + dy));
            return;
        }
        if (!hidden) {
            if (!s.Valid) { s.Abort(); return; }
            if (!s.Test) { if (!t.Max) Recovery.Move(t.H, r.Location); Native.ShowWindowAsync(t.H, 6); }
            hidden = true;
        }
        if (!s.Test && ms > Pull + 700 && !Native.IsIconic(t.H)) { s.Forget(); s.Sulk = s.Stop = true; return; }
        if (!s.Fall()) { s.Pose(Motion.Fall, 7); return; }
        if (!arrived) {
            arrived = s.Go(Taskbar.Button(t.Name) ?? s.Origin.X, Motion.Run, 7);
            danced = s.Clock;
            return;
        }
        s.Sulk = ms > Duration - 1200;
        if (s.Clock - danced < 2400) s.Pose(Motion.Hip, 7);
        else s.Pose(s.Sulk ? Motion.Cry : Motion.Sit, s.Sulk ? 8 : 0);
    }
}
