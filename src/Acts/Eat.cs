sealed class Eat() : Act("Eats the cursor", Timing.Eat + 700, 8, true) {
    bool gulped;
    public override void Start(Stage s) { gulped = false; }
    public override void Tick(Stage s, int ms) {
        if (Theft.Jump(s, ms)) return;
        if (!gulped) { gulped = true; s.Sound("gulp"); }
        s.InvisiblePointer = true;
        if (!s.HoldPointer(16)) { s.Abort(); return; }
        s.Pose(Motion.Eat, s.Fall() ? 6 : 2);
    }
}
