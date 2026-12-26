sealed class Flip() : Act("Tab flip", Timing.Flip + 600, 7, true) {
    uint seen;
    bool escaping;
    Point mouse;
    public override bool Ready(Stage s) => s.Target.Browser && Native.Idle >= Timing.IdleCheck && !TabDebt.Open;
    public override void Tick(Stage s, int ms) {
        s.Pose(ms < 600 ? Motion.Knock : Motion.Laugh, ms < 600 ? 1 : 7);
        if (ms < 600) return;
        if (s.Receipt != null) { Watch(s, ms); return; }
        if (!s.Test && (!s.Valid || !Ready(s) || Native.GetForegroundWindow() != s.Target.H)) { s.Abort(); return; }
        s.Own("tab");
        if (s.Test) return;
        if (!Recovery.Switch(s.Target.H, false)) { s.Forget(); s.Abort(); return; }
        s.Receipt!.Input = seen = Native.Last;
        s.Receipt.Save();
        mouse = Cursor.Position;
    }
    void Watch(Stage s, int ms) {
        if (s.Test || ms < 800) { seen = Native.Last; return; }
        uint last = Native.Last;
        bool esc = Native.Escape;
        if (TabDebt.TakenOver(s.Target.H, seen, last, mouse, esc || escaping)) { s.Forget(); s.Stop = true; } else if (s.Receipt != null) s.Receipt.Input = last;
        seen = last; mouse = Cursor.Position; escaping = esc;
    }
}
