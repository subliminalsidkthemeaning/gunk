using System.Runtime.InteropServices;
using System.Drawing.Imaging;
using System.Reflection;

sealed class Overlay : Form {
    [DllImport("user32")] static extern bool UpdateLayeredWindow(nint w, nint dc, ref Point pt, ref Size size, nint src, ref Point start, int key, ref uint blend, int flags);
    [DllImport("gdi32")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32")] static extern bool DeleteObject(nint obj);
    [DllImport("gdi32")] static extern bool DeleteDC(nint dc);
    [DllImport("user32")] static extern bool SetWindowPos(nint w, nint after, int x, int y, int cx, int cy, int flags);
    protected override CreateParams CreateParams {
        get { var p = base.CreateParams; p.ExStyle |= 0x8080088; return p; }
    }
    protected override bool ShowWithoutActivation => true;
    public Overlay() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual; Location = new(-10000, -10000);
    }
    [DllImport("user32")] static extern nint SetCursor(nint cursor);
    [DllImport("user32")] static extern nint SetWindowLongPtrW(nint h, int field, nint value);
    public bool NoPointer;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Pass {
        set {
            int flags = Native.GetWindowLongW(Handle, -20);
            SetWindowLongPtrW(Handle, -20, value ? flags | 32 : flags & ~32);
        }
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x20 && NoPointer) { SetCursor(0); m.Result = 1; return; }
        if (m.Msg == 0x21) { m.Result = 3; return; }
        base.WndProc(ref m);
    }
    public void Pointer(bool hide) {
        if (hide == NoPointer) return;
        NoPointer = hide;
        if (hide && Bounds.Contains(Cursor.Position)) SetCursor(0);
        else SetCursor(Cursors.Default.Handle);
    }
    Bitmap? faded;
    public void Fade(byte alpha) { if (faded != null) PaintAt(faded, Left, Top, alpha); }
    protected override void Dispose(bool disposing) { if (disposing) faded?.Dispose(); base.Dispose(disposing); }
    public void Place(int x, int y) => SetWindowPos(Handle, -1, x, y, 0, 0, 17);
    public void PaintAt(Bitmap bitmap, int x, int y, byte alpha = 255) {
        if (bitmap.Width == 12) faded ??= (Bitmap)bitmap.Clone();
        var dc = CreateCompatibleDC(0); var h = bitmap.GetHbitmap(Color.FromArgb(0));
        var prev = SelectObject(dc, h);
        Point dest = new(x, y), origin = new(); var size = bitmap.Size; uint blend = 0x01000000u | ((uint)alpha << 16);
        bool ok = UpdateLayeredWindow(Handle, 0, ref dest, ref size, dc, ref origin, 0, ref blend, 2);
        SelectObject(dc, prev); DeleteObject(h); DeleteDC(dc);
        if (!ok) throw new InvalidOperationException("Layer update failed");
        if (!Visible) Show();
    }
}
static class Sprite {
    static readonly int Motions = Enum.GetValues<Motion>().Length;
    static readonly byte[] art;
    static readonly int[] palette = new int[16];
    static Sprite() {
        using var file = Assembly.GetExecutingAssembly().GetManifestResourceStream("Gunk.art.bin")!;
        art = new byte[file.Length]; file.ReadExactly(art);
        for (int i = 1; i < 16; i++) palette[i] = Color.FromArgb(art[3 * i], art[3 * i + 1], art[3 * i + 2]).ToArgb();
    }
    public static unsafe Bitmap Frame(Motion motion, int f, int scale, int face = 0, bool flip = false, int look = 0, bool blink = false, bool night = false, int vertical = 0, int turns = 0) {
        int ears = face switch { 1 => 1, 3 => 2, _ => 0 };
        int offset = 48 + 315 * 11 + ((ears * Motions + (int)motion) * 8 + (f & 7)) * 5187;
        int x = art[offset++], y = art[offset++], angle = art[offset++];
        Span<byte> grid = stackalloc byte[5184]; art.AsSpan(offset, 5184).CopyTo(grid);
        for (int j = 0; j < 15; j++) for (int i = 0; i < 21; i++) {
            int k = 48 + face * 315 + j * 21 + i;
            byte v = art[k];
            int u = i - 10, w = j - 7;
            for (int a = 0; a < angle; a++) (u, w) = (-w, u);
            int dst = (y + 7 + w) * 72 + x + 10 + u;
            if ((motion is Motion.Fall or Motion.Plant && grid[dst] is 8 or 9) || (motion == Motion.Cry && grid[dst] == 14)) continue;
            if (blink && face is not (7 or 9 or 10) && j >= 4 && j < 10)
                v = (byte)(j == 7 && (i < 9 || i >= 12) ? 1 : 0);
            else if (face is 0 or 1 or 2 or 3 or 4 or 5 or 8 && j >= 4 && j < 10) {
                int eye = i < 10 ? 4 : 16;
                if (v == 1 && (art[k - 1] == 6 || art[k + 1] == 6) && Math.Abs(i - eye) < 2) v = 6;
                int pupilY = (face is 2 or 3 or 8 ? 7 : 6) + vertical;
                if (v == 6 && (i - eye == look || i - eye == look - 1) && (j == pupilY || j == pupilY + 1)) v = 1;
            }
            if (v != 0) grid[dst] = v;
        }
        if (night && angle == 0)
            for (int row = y + 17; row < Math.Min(y + 30, 64); row++)
                for (int col = x; col < x + 21; col++) {
                    int dst = row * 72 + col;
                    if (grid[dst] is 3 or 4 or 5) grid[dst] = (byte)((col / 3) % 2 == 0 ? 15 : 14);
                }
        for (; turns > 0; turns--) Tumble(grid, turns == 1);
        int n = 72 * scale;
        var b = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
        var data = b.LockBits(new(0, 0, n, n), ImageLockMode.WriteOnly, b.PixelFormat);
        for (int r = 0; r < n; r++) {
            int* line = (int*)((byte*)data.Scan0 + r * data.Stride);
            for (int c = 0; c < n; c++) line[c] = palette[grid[r / scale * 72 + (flip ? 71 - c / scale : c / scale)]];
        }
        b.UnlockBits(data); return b;
    }
    // A quarter turn, then back down onto the baseline, so he rolls on the floor and not above it.
    static void Tumble(Span<byte> grid, bool land) {
        Span<byte> old = stackalloc byte[5184]; grid.CopyTo(old);
        for (int y = 0; y < 72; y++) for (int x = 0; x < 72; x++) grid[y * 72 + x] = old[(71 - x) * 72 + y];
        if (!land) return;
        int low = 71;
        while (low > 0 && grid.Slice(low * 72, 72).IndexOfAnyExcept((byte)0) < 0) low--;
        int shift = (63 - low) * 72;
        if (shift == 0) return;
        grid.CopyTo(old); grid.Clear();
        if (shift > 0) old[..(5184 - shift)].CopyTo(grid[shift..]);
        else old[-shift..].CopyTo(grid);
    }
}
