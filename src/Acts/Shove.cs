sealed class Shove() : Act("Window shove", 3600, 8, true) {
    const int Arrive = 450, Reach = 110;
    public override bool Ready(Stage s) => Native.CanMove(s.Target);
    public override void Start(Stage s) { s.Own("shove"); s.Sound("grunt"); }
    public override void Tick(Stage s, int ms) {
        if (!s.Valid || !s.Test && Native.IsZoomed(s.Target.H)) { s.Abort(); return; }
        var r = s.Target.Rect;
        int dir = r.Right + Reach + 15 < s.P.Area.Right ? 1 : -1;
        if (dir == -1 && r.Left - Reach - 15 < s.P.Area.Left) { s.Abort(); return; }
        int side = dir == 1 ? r.Left - 14 * s.P.Scale : r.Right + 14 * s.P.Scale;
        int feet = Math.Min(s.P.Floor, r.Bottom);
        if (ms < Arrive) { s.Pose(Motion.Jump, 1); s.Leap(new(side, feet), ms / (double)Arrive); return; }
        // Four grunts out, a breather, then he drags it home.
        double u = (ms - Arrive) / (double)(Duration - Arrive);
        int heave = Math.Min(4, (int)(u / .6 * 4) + 1);
        double within = Math.Min(1, (u / .6 * 4 - (heave - 1)) * 2.2);
        double dx = dir * Reach * (u < .6 ? (heave - 1 + within) / 4 : 1 - Math.Clamp((u - .72) / .28, 0, 1));
        s.Reverse = dir < 0;
        s.At(side + dx, feet); s.Pose(Motion.Push, u is > .6 and < .72 ? 3 : 5);
        if (!s.Test) Recovery.Move(s.Target.H, new(r.Left + (int)dx, r.Top));
    }
}
