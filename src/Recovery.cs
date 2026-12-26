using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text.Json;

// A receipt exists only while Gunk owns a reversible change.
sealed class Recovery {
    public long Handle { get; set; }
    public uint Pid { get; set; }
    public long Birth { get; set; }
    public string Kind { get; set; } = "";
    public Rectangle Original { get; set; }
    public Point Pointer { get; set; }
    public Point Sent { get; set; }
    public uint Input { get; set; }
    public bool WasMax { get; set; }
    public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Gunk");
    static string FileName => Path.Combine(Root, "receipt.json");
    static bool watcher;
    static string Trail => Path.Combine(Root, "pointer.bin");
    static FileStream? trail;
    public static Func<string> WatchArgs = () => "--watch " + Environment.ProcessId;
    public void Track(Point point) {
        Sent = point;
        trail ??= new FileStream(Trail, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite);
        Span<byte> buffer = stackalloc byte[8];
        BitConverter.TryWriteBytes(buffer, point.X);
        BitConverter.TryWriteBytes(buffer[4..], point.Y);
        RandomAccess.Write(trail.SafeFileHandle, buffer, 0);
    }
    public void Save() {
        Directory.CreateDirectory(Root);
        if (Kind == "cursor") Track(Pointer);
        using (var stream = File.Create(FileName)) { JsonSerializer.Serialize(stream, this); stream.Flush(true); }
        if (watcher) return;
        using var proc = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, WatchArgs()) { UseShellExecute = false, CreateNoWindow = true });
        watcher = proc != null;
    }
    public static void Watch(int pid) {
        try { using var parent = Process.GetProcessById(pid); if (!string.Equals(parent.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return; parent.WaitForExit(); } catch (ArgumentException) { }
        Repair();
    }
    public static void Clear() { try { if (trail != null) { trail.SetLength(0); trail.Dispose(); trail = null; } if (File.Exists(FileName)) File.WriteAllText(FileName, "null"); } catch { } }
    public static void Repair() {
        try {
            if (!File.Exists(FileName)) return;
            var r = JsonSerializer.Deserialize<Recovery>(File.ReadAllText(FileName));
            if (r == null) return;
            if (r.Kind == "cursor" && File.Exists(Trail)) {
                using var stream = new FileStream(Trail, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new BinaryReader(stream); r.Sent = new(reader.ReadInt32(), reader.ReadInt32());
            }
            if (r.Kind == "tab") r.PayTab(); else r.Undo();
            Clear();
        } catch { }
    }
    // Gunk died with a tab flipped. Put it back only if nobody has touched the PC since.
    void PayTab() {
        nint h = (nint)Handle;
        for (int i = 0; i < 60 && Native.Last == Input; i++) {
            if (Native.Id(h) != Pid || Native.Birth(Pid) != Birth || Native.GetForegroundWindow() != h) return;
            if (Native.Idle >= Timing.IdleCheck && !Native.AnyKey) { Switch(h, true); return; }
            Thread.Sleep(100);
        }
    }
    public void Undo() {
        if (Kind == "cursor") {
            if (Cursor.Position == Sent && !Native.Held) Cursor.Position = Pointer;
            return;
        }
        nint h = (nint)Handle;
        if (h == 0 || Birth == 0 || Native.Id(h) != Pid || Native.Birth(Pid) != Birth) return;
        if (Kind == "hide" && Native.IsIconic(h)) Native.ShowWindowAsync(h, WasMax ? 3 : 4);
        else if (Kind is "shove" or "hide" && !WasMax && !Native.IsZoomed(h)) {
            var now = Native.Rect(h);
            if (now.Size == Original.Size && Math.Abs(now.X - Original.X) <= 130 && Math.Abs(now.Y - Original.Y) <= 110)
                Move(h, Original.Location);
        }
    }
    public static bool Move(nint h, Point pt) => Native.SetWindowPos(h, 0, pt.X, pt.Y, 0, 0, 0x15 | 0x4000);
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct Key {
        [FieldOffset(0)] public int type;
        [FieldOffset(8)] public ushort code;
        [FieldOffset(12)] public int flags;
        public Key(ushort vk, bool release = false) { type = 1; code = vk; flags = release ? 2 : 0; }
    }
    [DllImport("user32")] static extern uint SendInput(uint count, Key[] keys, int size);
    // Ctrl+Tab or Ctrl+Shift+Tab, the only keys he ever sends.
    public static bool Switch(nint h, bool back) {
        Key[] keys = back ? [new(17), new(16), new(9), new(9, true), new(16, true), new(17, true)] :
            [new(17), new(9), new(9, true), new(17, true)];
        if (!Environment.Is64BitProcess || Native.AnyKey || Native.GetForegroundWindow() != h) return false;
        uint sent = SendInput((uint)keys.Length, keys, 40);
        if (sent != 0 && sent != keys.Length) {
            Key[] up = keys.Take((int)sent).Where(k => k.flags == 0).Reverse().Select(k => new Key(k.code, true)).ToArray();
            SendInput((uint)up.Length, up, 40);
        }
        return sent == keys.Length;
    }
}
