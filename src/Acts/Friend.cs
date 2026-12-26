sealed class Friend() : Act("Friend call", 5000, 1, true) {
    public override void Tick(Stage s, int ms) {
        int k = s.P.Scale, dir = s.Origin.X < s.P.Area.Left + s.P.Area.Width / 2 ? 1 : -1;
        s.Leap(new(s.Mouse.X - dir * 20 * k, s.Mouse.Y + 24 * k), ms / 700.0);
        s.Reverse = dir < 0;
        double u = Math.Max(0, ms - 3600) / 1000.0;
        double fight = ms < 3600 ? 4 * k * Math.Sin(ms * .012) : 0;
        if (ms is > 700 and < 3600) s.P.X += fight;
        s.Pose(ms < 700 ? Motion.Jump : ms < 3600 ? Motion.Push : Motion.Laugh, ms < 3600 ? 5 : 7);
        double enter = Math.Max(0, 700 - ms) * .9;
        s.Prop("friend", (int)(s.P.X + dir * (40 * k + enter + u * 1700)), (int)(s.P.Y - 420 * u + 900 * u * u));
    }
}
