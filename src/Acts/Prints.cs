sealed class Prints() : Act("Footprints", 5200) {
    double next;
    bool left;
    public override void Start(Stage s) { left = s.P.X > s.P.Area.Left + s.P.Area.Width / 2; next = s.P.X; }
    public override void Tick(Stage s, int ms) {
        s.Go(left ? s.P.Left : s.P.Right, Motion.Walk, 4);
        if (left ? s.P.X > next : s.P.X < next) return;
        s.Prop("print", (int)s.P.X, s.P.Floor - 6);
        next = s.P.X + (left ? -12 : 12) * s.P.Scale;
    }
}
