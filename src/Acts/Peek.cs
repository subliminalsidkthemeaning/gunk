sealed class Peek() : Act("Peekaboo", Timing.Peek + 450) {
    public override void Tick(Stage s, int ms) {
        var a = s.P.Area; var r = Rectangle.Intersect(s.Target.Rect, a);
        Point corner = new(r.Width > 100 ? r.Right - 40 : a.Right - 40, a.Top + 54 * s.P.Scale);
        if (ms < 450) { s.Pose(Motion.Jump, 1); s.Leap(corner, ms / 450.0); return; }
        s.At(corner.X, corner.Y);
        s.Pose(Motion.Peek, ms < 2100 ? 1 : 6);
    }
}
