sealed class Theft() : Act("Cursor theft", Timing.Steal + 500, 10, true) {
    public override void Tick(Stage s, int ms) {
        if (Jump(s, ms)) return;
        bool left = s.Mouse.X > s.P.Area.Left + s.P.Area.Width / 2;
        if (!s.HoldPointer(44)) { s.Abort(); return; }
        if (!s.Fall()) { s.Pose(Motion.Fall, 6); return; }
        s.Go(left ? s.P.Left : s.P.Right, Motion.Carry, ms < 2600 ? 6 : 7);
        if (s.P.X <= s.P.Left || s.P.X >= s.P.Right) s.Pose(Motion.Victory, 7);
    }
    // The pounce that opens every cursor crime.
    public static bool Jump(Stage s, int ms) {
        if (ms >= 500) return false;
        s.Pose(Motion.Jump, 1);
        s.Leap(new(s.Mouse.X, s.Mouse.Y + 44 * s.P.Scale), ms / 500.0);
        return true;
    }
}
