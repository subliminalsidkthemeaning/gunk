using System.Globalization;

// Test builds only. Runs the real app against windows the test opened, and logs what he did.
// root=folder only=pid,pid act=name fail=n after=ms mood=Feral seconds=n mic=obey|ignore|on x=n seed=n
static class Lab {
    [System.Runtime.InteropServices.DllImport("user32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern nint LoadCursorFromFileW(string path);
    public static int Run(string[] args) {
        var o = args.Where(a => a.Contains('=')).ToDictionary(a => a[..a.IndexOf('=')], a => a[(a.IndexOf('=') + 1)..]);
        string Get(string k, string other) => o.GetValueOrDefault(k, other);
        string root = Path.GetFullPath(Get("root", ".test/data"));
        Directory.CreateDirectory(root);
        Recovery.Root = root;
        uint[] mine = Get("only", "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(uint.Parse).ToArray();
        Native.Allowed = mine.Contains;
        if (args.Contains("--repair")) { Recovery.Repair(); return 0; }
        if (args.Length > 0 && args[0].StartsWith("--verify")) return Checks.Run(args[0], root);
        Recovery.WatchArgs = () => $"--watch {Environment.ProcessId}";
        Environment.SetEnvironmentVariable("GUNK_LAB_ROOT", root);

        File.WriteAllText(Path.Combine(root, "options.json"),
            $"{{\"Mood\":{(int)Enum.Parse<Mood>(Get("mood", "Annoying"))},\"Size\":{Get("size", "2")},\"Audio\":false,\"Swear\":false,\"Off\":[],\"IgnoreMic\":{(Get("mic", "ignore") == "ignore" ? "true" : "false")}}}");
        using var log = new StreamWriter(Path.Combine(root, "log.csv")) { AutoFlush = true };
        Taskbar.Blind = Get("blind", "0") == "1";
        using var pet = new Pet();
        if (o.TryGetValue("arrow", out var arrow)) pet.Pointer = new Cursor(LoadCursorFromFileW(arrow));
        var d = pet.Director;
        string? wanted = o.GetValueOrDefault("act");
        int fail = int.Parse(Get("fail", "-1")), after = int.Parse(Get("after", "4500")), seconds = int.Parse(Get("seconds", "0"));
        bool begun = false;
        if (o.TryGetValue("x", out var at)) pet.Physics.X = int.Parse(at);
        string was = "";
        long start = Environment.TickCount64, sample = 0;
        void Log(long t) {
            var p = pet.Physics;
            string line = $"{d.State},{pet.Stage.Motion},{pet.Stage.Face},{d.Current?.Name},{pet.Status()}";
            if (line == was && t < sample) return;
            was = line; sample = t + 1000;
            log.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{t},{line},{p.X:F0},{p.Y:F0},{Cursor.Position.X},{Cursor.Position.Y}"));
        }
        pet.Watch = t => {
            if (!begun && wanted != null && t > after && d.State == Phase.Roam) {
                begun = true;
                var act = Act.All.First(a => a.Name == wanted);
                var front = Native.Front();
                if (act.Disruptive && !Native.Allowed(front.Pid) && act is Hide or Shove or Flip) log.WriteLine($"{t},REFUSED front window is not a test window");
                else d.Start(act, front, fail);
            }
            if (wanted != null) d.Next = long.MaxValue / 2;
            Log(t);
        };
        using var end = new System.Windows.Forms.Timer { Interval = 200 };
        end.Tick += (_, _) => {
            long t = Environment.TickCount64 - start;
            if (pet.Status() is string why && why.StartsWith("hiding")) Log(t);
            if (seconds > 0 && t > seconds * 1000L) pet.Quit();
        };
        end.Start();
        Application.ThreadException += (_, e) => { log.WriteLine("EXCEPTION " + e.Exception); pet.Quit(); };
        pet.Run();
        log.WriteLine($"{Environment.TickCount64 - start},QUIT,,,,,,,{Cursor.Position.X},{Cursor.Position.Y}");
        return 0;
    }
}
