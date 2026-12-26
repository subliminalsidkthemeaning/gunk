using System.Runtime.InteropServices;

// Where things are on the taskbar: the Start button, the clock, an app's button.
// Asks Windows for button ids and positions only, never their titles.
static unsafe class Taskbar {
    [DllImport("ole32")] static extern int CoCreateInstance(in Guid cls, nint outer, int ctx, in Guid iid, out nint obj);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern nint FindWindowW(string cls, string? title);
    static volatile Dictionary<string, int> spots = [];
    static long looked = -60000;

    public static int? Start => Spot("StartButton");
    public static bool Blind;
    public static int? Button(string app) {
        if (Blind) return null;
        string key = app switch { "msedge" => "edge", _ => app };
        foreach (var (id, x) in spots) if (id != "StartButton" && id.Contains(key, StringComparison.OrdinalIgnoreCase)) return x;
        return null;
    }
    static int? Spot(string id) => spots.TryGetValue(id, out int x) ? x : null;

    public static void Look(Rectangle area) {
        if (Environment.TickCount64 - looked < 20000) return;
        looked = Environment.TickCount64;
        Task.Run(() => { try { spots = Read(area); } catch { } });
    }

    static Dictionary<string, int> Read(Rectangle area) {
        Dictionary<string, int> found = [];
        nint automation = 0, root = 0, all = 0, list = 0;
        try {
            Guid cls = new("ff48dba4-60ef-4201-aa87-54103eef594e"), iid = new("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee");
            nint bar = FindWindowW("Shell_TrayWnd", null);
            if (bar == 0 || CoCreateInstance(cls, 0, 1, iid, out automation) < 0) return found;
            if (((delegate* unmanaged<nint, nint, out nint, int>)Slot(automation, 6))(automation, bar, out root) < 0 || root == 0) return found;
            if (((delegate* unmanaged<nint, out nint, int>)Slot(automation, 21))(automation, out all) < 0) return found;
            if (((delegate* unmanaged<nint, int, nint, out nint, int>)Slot(root, 6))(root, 4, all, out list) < 0 || list == 0) return found;
            ((delegate* unmanaged<nint, out int, int>)Slot(list, 3))(list, out int count);
            int* box = stackalloc int[4];
            for (int i = 0; i < count; i++) {
                if (((delegate* unmanaged<nint, int, out nint, int>)Slot(list, 4))(list, i, out nint item) < 0 || item == 0) continue;
                nint text = 0;
                ((delegate* unmanaged<nint, out nint, int>)Slot(item, 29))(item, out text);
                ((delegate* unmanaged<nint, int*, int>)Slot(item, 43))(item, box);
                string id = text == 0 ? "" : Marshal.PtrToStringBSTR(text);
                if (text != 0) Marshal.FreeBSTR(text);
                Marshal.Release(item);
                int x = (box[0] + box[2]) / 2;
                if (id != "" && box[2] > box[0] && x > area.Left && x < area.Right) found[id] = x;
            }
            return found;
        } finally {
            foreach (nint p in new[] { list, all, root, automation }) if (p != 0) Marshal.Release(p);
        }
    }
    static nint Slot(nint obj, int index) => (*(nint**)obj)[index];
}
