using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

// Decides when he has to disappear, when he only has to behave, and says why in plain words.
static class Guard {
    [DllImport("user32")] static extern nint OpenInputDesktop(int f, bool inherit, int rights);
    [DllImport("user32")] static extern bool CloseDesktop(nint d);
    [DllImport("shell32")] static extern int SHQueryUserNotificationState(out int result);
    [DllImport("ntdll")] static extern int NtQueryWnfStateData(ref ulong id, nint type, nint scope, out uint stamp, out uint data, ref uint length);
    [DllImport("user32")] static extern nint WindowFromPoint(Point p);
    [DllImport("user32")] static extern nint GetAncestor(nint h, int kind);

    const string Consent = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
    static readonly string[] Games = ["cs2", "dota2", "javaw", "robloxplayerbeta", "overwatch", "eldenring", "league of legends", "r5apex", "gta5", "rustclient"];
    static readonly string[] GameHints = ["anticheat", "battleye", "beservice", "vgtray", "valorant", "fortnite", "shipping", "gamebar", "easyanti"];

    // Cheap, checked several times a second.
    public static string? Screen(Target front, Point where) {
        nint desk = OpenInputDesktop(0, false, 1);
        if (desk == 0) return "the PC is locked";
        CloseDesktop(desk);
        if (front.Name is "consent" or "lockapp" or "logonui") return "the PC is locked";
        if (SHQueryUserNotificationState(out int state) == 0) {
            if (state == 4) return "you're presenting";
            if (state is 2 or 3 or 7) return "something is fullscreen";
        }
        if (Games.Contains(front.Name) || GameHints.Any(front.Name.Contains)) return "a game is in front";
        if (Covers(front.H, front.Name)) return "something is fullscreen";
        nint under = GetAncestor(WindowFromPoint(where), 2);
        if (under != 0 && under != front.H && Covers(under, null)) return "something is fullscreen";
        return Focused() ? "do not disturb is on" : null;
    }

    static bool Covers(nint h, string? name) {
        if (h == 0 || !Native.Rect(h).Contains(System.Windows.Forms.Screen.FromHandle(h).Bounds)) return false;
        // With an auto-hide taskbar a maximized window is this big too, but it still has its title bar.
        if (Native.IsZoomed(h) && (Native.GetWindowLongW(h, -16) & 0x00C00000) == 0x00C00000) return false;
        if (name == null) {
            try { using var p = Process.GetProcessById((int)Native.Id(h)); name = p.ProcessName.ToLowerInvariant(); } catch { return false; }
        }
        return name is not ("explorer" or "gunk");
    }

    // Reads the registry, so it's checked every couple of seconds.
    public static string? Watched() {
        try {
            if (InUse("webcam")) return "the camera is on";
            if (InUse("graphicsCaptureProgrammatic") || InUse("graphicsCaptureWithoutBorder")) return "your screen is being shared";
            return null;
        } catch { return null; }
    }
    public static bool Microphone() {
        try { return InUse("microphone"); } catch { return false; }
    }
    static bool InUse(string device) {
        using var key = Registry.CurrentUser.OpenSubKey(Consent + device);
        return key != null && InUse(key);
    }
    static bool InUse(RegistryKey key) {
        if (key.GetValue("LastUsedTimeStart") is long start && start != 0 && key.GetValue("LastUsedTimeStop") is long stop && stop < start) {
            // An app that crashed never writes the stop time, so ignore entries from before this boot.
            if (start < (DateTime.UtcNow - TimeSpan.FromMilliseconds(Environment.TickCount64)).ToFileTimeUtc()) return false;
            string leaf = key.Name.Split('\\')[^1];
            if (!leaf.Contains('#')) return true;
            var running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(leaf.Replace('#', '\\')));
            foreach (var p in running) p.Dispose();
            return running.Length > 0;
        }
        foreach (var name in key.GetSubKeyNames()) {
            using var child = key.OpenSubKey(name);
            if (child != null && InUse(child)) return true;
        }
        return false;
    }

    static bool Focused() {
        // Focus sessions and Do Not Disturb can be on independently.
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)) {
            try {
                if (Windows.Foundation.Metadata.ApiInformation.IsTypePresent("Windows.UI.Shell.FocusSessionManager") &&
                    Windows.UI.Shell.FocusSessionManager.GetDefault()?.IsFocusActive == true) return true;
            } catch (COMException) { }
        }
        try {
            ulong id = 0x0D83063EA3BF1C75;
            uint length = 4;
            return NtQueryWnfStateData(ref id, 0, 0, out _, out uint data, ref length) >= 0 && data is 1 or 2;
        } catch (EntryPointNotFoundException) { return false; }
    }
}
