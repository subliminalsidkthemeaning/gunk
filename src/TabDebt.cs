// A flipped tab can only be put back with keys, and keys are only safe when nobody else is using them.
// So the way back is owed, and paid at the first safe moment.
static class TabDebt {
    static Recovery? owed;
    static bool quick;
    static long since;
    static Point mouse;
    static uint seen;
    static bool escaping;

    public static bool Open => owed != null;
    public static void Owe(Recovery receipt) {
        owed = receipt; quick = false; since = Environment.TickCount64;
        mouse = Cursor.Position; seen = receipt.Input; escaping = Native.Escape;
    }
    // The user dealt with Gunk himself (caught him, or told him to leave), so don't wait for an idle PC.
    public static void Hurry() { if (owed != null) quick = true; }
    public static void Focus() { if (owed != null) Native.SetForegroundWindow((nint)owed.Handle); }

    // True if that input means the user is steering the browser and the tab is theirs now.
    public static bool TakenOver(nint h, uint before, uint now, Point was, bool esc) =>
        Native.GetForegroundWindow() == h && (Native.Held || now != before && Cursor.Position == was && !esc);

    public static void Tick() {
        if (owed == null) return;
        long now = Environment.TickCount64;
        nint h = (nint)owed.Handle;
        uint last = Native.Last;
        bool esc = Native.Escape;
        bool stolen = !quick && TakenOver(h, seen, last, mouse, esc || escaping);
        seen = last; mouse = Cursor.Position; escaping = esc;
        if (stolen || now - since > 60000 || Native.Id(h) != owed.Pid) { Drop(); return; }
        // Ctrl+Shift with Esc held opens Task Manager, so every key has to be up first.
        if (Native.AnyKey || Native.GetForegroundWindow() != h) return;
        if (!quick && Native.Idle < Timing.IdleCheck) return;
        Recovery.Switch(h, true);
        Drop();
    }
    static void Drop() { owed = null; Recovery.Clear(); }
}
