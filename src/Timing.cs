enum Mood { Chill, Annoying, Feral }

static class Timing {
    public const int Windup = 1600, Frame = 110, Escape = 2000, Pause = 3600000, Calm = 300000,
        Judge = 2700000, Hide = 15000, Flip = 4000, Steal = 3700, Eat = 2000, Peek = 3000,
        IdleCheck = 3000, Print = 20000, Note = 30000, ThrowWindow = 60000, HeldGrace = 300;

    public static int Interval(Mood mood) => mood switch {
        Mood.Chill => Random.Shared.Next(480000, 720001),
        Mood.Feral => Random.Shared.Next(40000, 90001),
        _ => Random.Shared.Next(180000, 300001)
    };

    // Below 1 he does everything slower. Used at night.
    public static double Tempo = 1;
    public static int Cell(Motion m) => (int)(m switch {
        Motion.Walk => 83,
        Motion.Run or Motion.Carry => 60,
        Motion.Sneak => 120,
        Motion.Sleep => 450,
        _ => Frame
    } / Tempo);

    // Sprite pixels a planted foot travels per frame. tools/poses.py draws the same numbers,
    // so ground speed comes from the drawing and his feet don't slide.
    static int Stride(Motion m) => m switch {
        Motion.Walk => 3,
        Motion.Run or Motion.Carry => 5,
        Motion.Sneak => 2,
        _ => 0
    };
    public static double Speed(Motion m, int scale) => Stride(m) * scale * 1000.0 / Cell(m);
}
