sealed class Judge() : Act("YouTube judge", 12000, 100) {
    public override bool Ready(Stage s) => s.BrowserTime >= Timing.Judge && s.Target.Browser;
    public override void Start(Stage s) { s.BrowserTime = 0; }
    public override void Tick(Stage s, int ms) {
        s.Pose(Motion.Sit, 4); s.Prop("chair", s.Origin.X - 10, s.P.Floor - 20);
    }
}
