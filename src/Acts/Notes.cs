sealed class Notes() : Act("Sticky notes", 1100) {
    public override void Tick(Stage s, int ms) {
        s.Pose(Motion.Knock, 6);
        if (ms >= 550) s.Prop("note", s.Origin.X + 48 * s.P.Scale, s.Origin.Y - 62 * s.P.Scale);
    }
}
