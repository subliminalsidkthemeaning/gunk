sealed class Night() : Act("Night shift", 8000, 24) {
    public static bool Late => DateTime.Now.Hour is >= 2 and < 6;
    public override bool Ready(Stage s) => Late;
    public override void Tick(Stage s, int ms) {
        s.Night = true;
        s.Pose(ms < 3200 ? Motion.Knock : ms < 5600 ? Motion.Stomp : Motion.Sit, ms < 5600 ? 5 : 4);
    }
}
