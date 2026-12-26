sealed class Crash() : Act("Fake crash", 4500) {
    public override void Tick(Stage s, int ms) {
        s.Pose(ms < 3000 ? Motion.Death : Motion.Laugh, ms < 2850 ? 9 : 7);
        if (ms < 3000) s.Prop("stone", s.Origin.X + 60, s.P.Floor - 28);
        else s.Clean();
    }
}
