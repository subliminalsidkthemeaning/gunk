using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Text.Json;

sealed class Tray : IDisposable {
    [DllImport("user32")] static extern nint CreatePopupMenu();
    [DllImport("user32")] static extern bool DestroyMenu(nint h);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool AppendMenu(nint h, int flags, nint id, string text);
    [DllImport("user32")] static extern int TrackPopupMenu(nint menu, int flags, int x, int y, int r, nint owner, nint rect);
    [DllImport("user32")] static extern bool SetForegroundWindow(nint h);
    [DllImport("user32")] static extern bool DestroyIcon(nint icon);
    readonly NotifyIcon tray = new();
    readonly Form owner = new() { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None };
    readonly Director d;
    public bool Audio, IgnoreMic;
    public long Pause;
    public Action Exit = () => { };
    public Func<string?> Status = () => null;
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    record Options(Mood Mood, int Size, bool Audio, bool Swear, HashSet<string> Off, bool IgnoreMic = false);
    string PathName => Path.Combine(Recovery.Root, "options.json");
    public Tray(Director director) {
        d = director;
        try {
            if (File.Exists(PathName) && JsonSerializer.Deserialize<Options>(File.ReadAllText(PathName)) is Options opts) {
                d.Mood = opts.Mood; d.S.P.Scale = Math.Clamp(opts.Size, 1, 3); Audio = opts.Audio;
                d.Swear = opts.Swear; IgnoreMic = opts.IgnoreMic; d.Off = opts.Off ?? []; d.Schedule();
            }
        } catch { }
        using var sprite = Sprite.Frame(Motion.Idle, 0, 1);
        nint h = sprite.GetHicon();
        using var icon = Icon.FromHandle(h); tray.Icon = (Icon)icon.Clone(); DestroyIcon(h);
        tray.Text = Resting;
        tray.MouseMove += (_, _) => tray.Text = Status() is string why ? "Gunk · " + why : Resting;
        tray.MouseClick += (_, _) => Menu(); tray.Visible = true;
    }
    const string Resting = "Gunk · hold Esc for two seconds to quit";
    bool open;
    public void Menu() {
        if (open) return;
        open = true;
        nint menu = CreatePopupMenu();
        List<Action> commands = [() => { }];
        void Add(nint m, string title, Action fn, bool check = false) {
            AppendMenu(m, check ? 8 : 0, commands.Count, title); commands.Add(fn);
        }
        nint Sub(string name) { var sub = CreatePopupMenu(); AppendMenu(menu, 16, sub, name); return sub; }
        try {
            if (Status() is string why) { AppendMenu(menu, 3, 0, why); AppendMenu(menu, 0x800, 0, ""); }
            bool paused = Pause > Environment.TickCount64;
            Add(menu, paused ? "Come back" : "Leave me alone for 1 hour", () => { Pause = paused ? 0 : Environment.TickCount64 + Timing.Pause; d.Stop(); });
            var mood = Sub("Mood");
            foreach (var mode in Enum.GetValues<Mood>()) Add(mood, mode.ToString(), () => { d.Stop(); d.Mood = mode; d.Schedule(); }, mode == d.Mood);
            var size = Sub("Size");
            foreach (int i in new[] { 1, 2, 3 }) Add(size, new[] { "", "Small", "Normal", "Big" }[i], () => d.S.P.Scale = i, d.S.P.Scale == i);
            var crimes = Sub("Crimes");
            foreach (var a in Act.All) Add(crimes, a.Name, () => {
                if (!d.Off.Remove(a.Name)) { d.Off.Add(a.Name); if (d.Current == a) d.Stop(); }
            }, !d.Off.Contains(a.Name));
            Add(menu, "Sound", () => Audio = !Audio, Audio);
            Add(menu, "Mild swearing", () => d.Swear = !d.Swear, d.Swear);
            Add(menu, "Ignore the microphone", () => IgnoreMic = !IgnoreMic, IgnoreMic);
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            bool startup = run?.GetValue("Gunk") != null;
            Add(menu, "Start with Windows", () => {
                using var write = Registry.CurrentUser.CreateSubKey(RunKey);
                if (startup) write.DeleteValue("Gunk", false); else write.SetValue("Gunk", "\"" + Environment.ProcessPath + "\"");
            }, startup);
            AppendMenu(menu, 0x800, 0, ""); Add(menu, "Quit", () => Exit());
            var p = Cursor.Position; SetForegroundWindow(owner.Handle);
            int id = TrackPopupMenu(menu, 258, p.X, p.Y, 0, owner.Handle, 0);
            if (id > 0) {
                commands[id]();
                if (id != commands.Count - 1) {
                    Directory.CreateDirectory(Recovery.Root);
                    File.WriteAllText(PathName, JsonSerializer.Serialize(new Options(d.Mood, d.S.P.Scale, Audio, d.Swear, d.Off, IgnoreMic)));
                }
            }
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { tray.ShowBalloonTip(3000, "Gunk", "couldn't save that", ToolTipIcon.None); } finally { DestroyMenu(menu); open = false; }
    }
    public void Hide() => tray.Visible = false;
    public void Dispose() { tray.Visible = false; tray.Icon?.Dispose(); tray.Dispose(); owner.Dispose(); }
}
