// Simulated checks. No real windows, cursor or keys: the stage is in test mode throughout.
static class Checks {
    static void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); }
    static Target Fake(Physics p) => new(0, 0, 0, new(p.Left + 30, p.Area.Top + 150, 520, 320), "chrome", false);
    static (Physics, Stage, Director) Fresh() {
        Physics p = new() { Air = false }; p.Y = p.Floor;
        Stage s = new(p, true);
        return (p, s, new(s));
    }
    static void Clean(Physics p, Stage s, Director d, string why) =>
        Check(s.Receipt == null && !s.InvisiblePointer && !s.Night && d.Current == null && p.X >= p.Left && p.X <= p.Right && p.Y == p.Floor, why);

    public static int Run(string which, string root) {
        using var log = new StreamWriter(Path.Combine(root, which[2..] + ".txt")) { AutoFlush = true };
        try {
            if (which == "--verify-acts") Acts(log);
            if (which == "--verify-art") Art(log);
            if (which == "--verify-pace") Pace(log);
            log.WriteLine("OK");
            return 0;
        } catch (Exception ex) { log.WriteLine(ex); return 1; }
    }
    static void Acts(StreamWriter log) {
        long t = 0;
        foreach (var act in Act.All) for (int fail = -1; fail < 10; fail++) {
            var (p, s, d) = Fresh();
            void Play(int ms) { for (int i = 0; i < ms; i += 16) d.Tick(t += 16, .016, Fake(p)); }
            d.Tick(t, .016, Fake(p));
            // Stopped at eight different moments, by a click or by quitting, then given time to land.
            for (int cut = 200; cut < 6600; cut += 800) foreach (bool click in new[] { true, false }) {
                d.Start(act, Fake(p), fail); Play(cut);
                if (d.State is Phase.Windup or Phase.Act or Phase.Fail) {
                    if (click) { d.Catch(); Check(d.State is Phase.Caught or Phase.Air, act.Name + " catch"); } else d.Stop();
                    Check(s.Receipt == null && !s.InvisiblePointer, act.Name + " undo");
                }
                Play(6000);
                Clean(p, s, d, $"{act.Name} fail {fail} cut {cut}");
            }
            d.Start(act, Fake(p), fail);
            for (int i = 0; i < 40000 && d.Current != null; i += 16) Play(16);
            Check(d.Current == null, act.Name + " never ended");
            Play(8000); Clean(p, s, d, act.Name + " finish");
            act.Undo(s); act.Cancel(s); Clean(p, s, d, act.Name + " double undo");
        }
        log.WriteLine($"{Act.All.Length} crimes x 11 outcomes x 16 interruptions");
    }
    static void Art(StreamWriter log) {
        foreach (var line in Lines.All.Append("hi. hold Esc to make me leave").Append("i let you win").Append("meant to do that")) Check(PixelFont.Knows(line), "no letters for: " + line);
        log.WriteLine(Lines.All.Length + " lines, all drawable");
        int n = 0;
        foreach (var m in Enum.GetValues<Motion>()) for (int f = 0; f < 8; f++) for (int face = 0; face < 11; face++) {
            using var one = Sprite.Frame(m, f, 1, face);
            using var three = Sprite.Frame(m, f, 3, face);
            for (int x = 0; x < 72; x += 3) for (int y = 0; y < 72; y += 3) for (int k = 0; k < 3; k++)
                Check(one.GetPixel(x, y) == three.GetPixel(3 * x + k, 3 * y + k), "scale");
            n++;
        }
        log.WriteLine(n + " body and face combinations, 1x against 3x");
    }
    static void Pace(StreamWriter log) {
        foreach (var mood in Enum.GetValues<Mood>()) {
            var (p, s, d) = Fresh(); d.Mood = mood; d.Schedule();
            int crimes = 0; Act? last = null; Phase was = d.State; long gap = long.MaxValue, at = 0;
            for (int t = 0; t < 7200000; t += 16) {
                d.Tick(t, .016, Fake(p));
                if (d.State == Phase.Windup && was != Phase.Windup) {
                    Check(d.Current != last, "same crime twice");
                    Check(mood != Mood.Chill || !d.Current!.Disruptive, "chill touched something");
                    if (crimes++ > 0) gap = Math.Min(gap, t - at);
                    at = t; last = d.Current;
                }
                was = d.State;
            }
            log.WriteLine($"{mood}: {crimes} crimes in two simulated hours, shortest gap {gap / 1000}s");
        }
        var (q, stage, quiet) = Fresh(); quiet.Behave = true;
        HashSet<Motion> seen = [];
        for (int t = 0; t < 3600000; t += 16) {
            quiet.Tick(t, .016, Fake(q)); seen.Add(stage.Motion);
            Check(quiet.State is Phase.Roam or Phase.Errand or Phase.Air or Phase.Intro, "mic on, but " + quiet.State);
        }
        log.WriteLine("mic on for an hour: only " + string.Join(", ", seen));
    }
}
