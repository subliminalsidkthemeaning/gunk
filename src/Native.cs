using System.Runtime.InteropServices;
using System.Diagnostics;

record struct Target(nint H, uint Pid, long Birth, Rectangle Rect, string Name, bool Max) {
    public bool Browser => Native.Allowed(Pid) && Name is ("chrome" or "msedge" or "firefox" or "brave" or "opera" or "vivaldi");
    public bool Same => H != 0 && Native.Id(H) == Pid && Native.Birth(Pid) == Birth;
}
static class Native {
    // Test builds narrow this to windows the test opened itself.
    public static Func<uint, bool> Allowed = _ => true;
    [DllImport("user32")] public static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint h, out uint id);
    [DllImport("user32")] static extern bool GetWindowRect(nint h, out RECT rect);
    [DllImport("user32")] public static extern bool IsIconic(nint h);
    [DllImport("user32")] public static extern bool IsZoomed(nint h);
    [DllImport("user32")] public static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] public static extern int GetWindowLongW(nint h, int i);
    [DllImport("user32")] public static extern bool ShowWindowAsync(nint h, int cmd);
    [DllImport("user32")] public static extern bool SetWindowPos(nint h, nint z, int x, int y, int w, int height, int flags);
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern bool GetLastInputInfo(ref InputInfo data);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern nint FindWindowEx(nint p, nint prev, string cls, string? caption);
    [DllImport("user32")] public static extern bool SetForegroundWindow(nint h);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] struct InputInfo { public uint size, time; }
    public static uint Id(nint h) { GetWindowThreadProcessId(h, out uint id); return id; }
    public static long Birth(uint pid) {
        try { using var p = Process.GetProcessById((int)pid); return p.StartTime.ToFileTimeUtc(); } catch { return 0; }
    }
    public static Rectangle Rect(nint h) => GetWindowRect(h, out var r) ? Rectangle.FromLTRB(r.l, r.t, r.r, r.b) : default;
    public static Target Front() {
        var h = GetForegroundWindow(); var id = Id(h);
        try {
            using var p = Process.GetProcessById((int)id);
            return new(h, id, Birth(id), Rect(h), p.ProcessName.ToLowerInvariant(), IsZoomed(h));
        } catch { return new(h, id, 0, Rect(h), "", false); }
    }
    public static uint Last {
        get { InputInfo d = new() { size = 8 }; return GetLastInputInfo(ref d) ? d.time : (uint)Environment.TickCount; }
    }
    public static uint Idle => unchecked((uint)Environment.TickCount - Last);
    public static bool AnyKey {
        get { for (int k = 1; k < 255; k++) if (GetAsyncKeyState(k) < 0) return true; return false; }
    }
    public static bool Escape => GetAsyncKeyState(27) < 0;
    public static bool Held => GetAsyncKeyState(1) < 0 || GetAsyncKeyState(2) < 0 || GetAsyncKeyState(4) < 0 || GetAsyncKeyState(5) < 0 || GetAsyncKeyState(6) < 0;
    public static bool CanMove(Target t) => Allowed(t.Pid) && t.Birth != 0 && t.Pid != Environment.ProcessId && t.Rect.Width > 240 && t.Rect.Height > 140 &&
        !t.Max && !IsIconic(t.H) && (GetWindowLongW(t.H, -16) & 0x00c40000) == 0x00c40000 &&
        t.Name is not ("explorer" or "shellexperiencehost" or "applicationframehost" or "taskmgr" or "systemsettings" or "gunk");
    public static (Rectangle space, int thickness) Floor(Point point) {
        var screen = Screen.FromPoint(point); var b = screen.Bounds;
        foreach (string cls in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" }) {
            nint h = 0;
            while ((h = FindWindowEx(0, h, cls, null)) != 0) {
                var r = Rect(h); var v = Rectangle.Intersect(b, r);
                if (!IsWindowVisible(h) || v.Width < 4 || v.Height < 4) continue;
                if (v.Width > b.Width / 2 && v.Height < b.Height / 3)
                    return (v.Top > b.Top + b.Height / 2 ? Rectangle.FromLTRB(b.Left, b.Top, b.Right, v.Top) : Rectangle.FromLTRB(b.Left, v.Bottom, b.Right, b.Bottom), v.Height);
                if (v.Height > b.Height / 2 && v.Width < b.Width / 3)
                    return (v.Left > b.Left + b.Width / 2 ? Rectangle.FromLTRB(b.Left, b.Top, v.Left, b.Bottom) : Rectangle.FromLTRB(v.Right, b.Top, b.Right, b.Bottom), v.Width);
            }
        }
        return (b, 0);
    }
}
