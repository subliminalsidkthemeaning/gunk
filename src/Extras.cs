using System.Media;

sealed class Extras(Stage s) : IDisposable {
    sealed record Item(string Kind, Overlay View, long End);
    readonly List<Item> items = [];
    static readonly Random R = Random.Shared;
    static readonly string[] Notes = ["iou", "no.", "due yesterday", "fix later", "top secret", "ask again", "mine", "approved"];
    static readonly Color Ink = Color.FromArgb(23, 19, 33), Paper = Color.FromArgb(255, 245, 189), Curl = Color.FromArgb(255, 220, 24);
    // Drawn at 1x and doubled with him, so the words have the same pixels he does.
    static Bitmap Label(string text, bool note, int k) {
        int w = PixelFont.Width(text) + 10, h = note ? 20 : 18;
        var grid = new Color[w, h];
        int bottom = note ? h : h - 4;
        for (int y = 0; y < bottom; y++) for (int x = 0; x < w; x++) {
            bool side = x == 0 || x == w - 1, end = y == 0 || y == bottom - 1;
            if (!(side && end)) grid[x, y] = side || end ? Ink : Paper;
        }
        if (note) for (int i = 0; i < 5; i++) for (int j = 0; j <= i; j++) grid[w - 2 - j, h - 7 + i] = i == j ? Ink : Curl;
        else for (int j = 0; j < 4; j++) for (int i = j; i <= 6 - j; i++) grid[w / 2 - 3 + i, bottom - 1 + j] = j == 3 || i == j || i == 6 - j ? Ink : Paper;
        PixelFont.Draw(text, 5, note ? 5 : 3, (x, y) => grid[x, y] = Ink);
        var b = new Bitmap(w * k, h * k);
        for (int y = 0; y < h * k; y++) for (int x = 0; x < w * k; x++) b.SetPixel(x, y, grid[x / k, y / k]);
        return b;
    }
    static Bitmap Icon(string kind) {
        string[] rows = kind switch {
            "stone" => ["...111111...", "..12233331..", ".1223333331.", ".1233131331.", ".1233131331.", ".1233333331.", ".1231111331.", ".1233333331.", ".1233333331.", "111111111111"],
            "chair" => ["1141.........", "1411.........", "1411.........", "1411.........", "1411.........", "1444444444441", "1111111111111", ".141......141", ".141......141", ".111......111"],
            _ => [".5.5.5", "......", "..555.", ".55555", ".55555", "..555."]
        };
        int k = kind == "print" ? 2 : 4;
        Color[] colors = [Color.Transparent, Color.FromArgb(25, 19, 33), Color.WhiteSmoke, Color.SlateGray, Color.Peru, Color.OliveDrab];
        Bitmap b = new(rows[0].Length * k, rows.Length * k);
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) {
            char c = rows[y / k][x / k]; if (c != '.') b.SetPixel(x, y, colors[c - '0']);
        }
        return b;
    }
    public void Speech(string line) => Show("bubble", (int)s.P.X, (int)s.P.Y - 55 * s.P.Scale - 25, line);
    Point Above(Size size) {
        var a = s.P.Area;
        return new(Math.Clamp((int)s.P.X - size.Width / 2, a.Left, Math.Max(a.Left, a.Right - size.Width)), Math.Clamp((int)s.P.Y - 51 * s.P.Scale - size.Height, a.Top, a.Bottom - size.Height));
    }
    public void Prop(string kind, int x, int y) => Show(kind, x, y, "");
    long noteAt;
    void Show(string kind, int x, int y, string text) {
        long now = Environment.TickCount64;
        if (kind == "note") {
            if (now - noteAt < 1300 || items.Count(i => i.Kind == kind) >= 2) return;
            noteAt = now;
        }
        var old = items.Find(i => i.Kind == kind);
        if (kind is not ("print" or "note" or "bubble") && old != null) {
            if (kind != "friend") return;
            if (now - friendAt < 80) { old.View.Place(x - 36 * s.P.Scale, y - 64 * s.P.Scale); return; }
            friendAt = now;
            using var next = Friend(now);
            old.View.PaintAt(next, x - 36 * s.P.Scale, y - 64 * s.P.Scale); return;
        }
        if (kind == "bubble" && old != null) { old.View.Dispose(); items.Remove(old); }
        if (kind == "friend") friendAt = now;
        using Bitmap b = kind switch {
            "note" => Label(Notes[R.Next(Notes.Length)], true, s.P.Scale),
            "bubble" => Label(text, false, s.P.Scale),
            "friend" => Friend(now),
            _ => Icon(kind)
        };
        var o = new Overlay();
        if (kind == "note") o.MouseDown += (_, _) => o.Dispose();
        else o.Pass = true;
        var a = s.P.Area;
        if (kind == "friend") o.PaintAt(b, x - 36 * s.P.Scale, y - 64 * s.P.Scale);
        else o.PaintAt(b, Math.Clamp(x - b.Width / 2, a.Left, a.Right - b.Width), Math.Clamp(y - b.Height / 2, a.Top, a.Bottom - b.Height));
        items.Add(new(kind, o, now + (kind switch { "print" => Timing.Print, "note" => Timing.Note, "bubble" => 3900, _ => 20000 })));
    }
    Bitmap Friend(long now) => Sprite.Frame(Motion.Push, (int)(now / 110), s.P.Scale, 5, !s.Reverse);
    long friendAt;
    public void Tick(long now) {
        var bubble = items.Find(i => i.Kind == "bubble");
        if (bubble != null) { var at = Above(bubble.View.Size); bubble.View.Place(at.X, at.Y); }
        for (int i = items.Count - 1; i >= 0; i--) {
            var it = items[i];
            if (it.End <= now || it.View.IsDisposed) { it.View.Dispose(); items.RemoveAt(i); } else if (it.Kind == "print" && it.End - now < 5000) it.View.Fade((byte)((it.End - now) * 255 / 5000));
        }
    }
    public void Clean() => Remove(false);
    public void Dispose() => Remove(true);
    void Remove(bool all) => items.RemoveAll(i => {
        if (!all && i.Kind is "note" or "print" or "bubble") return false;
        i.View.Dispose(); return true;
    });
}
sealed class Sounds : IDisposable {
    readonly Dictionary<string, SoundPlayer> sounds = [];
    public void Play(string key) {
        if (!sounds.TryGetValue(key, out var player)) {
            int len = key switch { "step" => 390, "thud" => 960, "gulp" => 1700, "giggle" => 2600, _ => 1500 };
            var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, System.Text.Encoding.ASCII, true)) {
                w.Write("RIFF"u8); w.Write(36 + len); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(8000); w.Write(8000); w.Write((short)1); w.Write((short)8); w.Write("data"u8); w.Write(len);
                double phase = 0;
                for (int i = 0; i < len; i++) {
                    double u = (double)i / len;
                    phase += (key switch { "step" => 180, "thud" => 145 - 110 * u, "gulp" => 190 + 510 * u * u, "giggle" => 500 + (i / 430 % 2) * 245, _ => 130 + 32 * Math.Sin(u * 6) }) / 8000;
                    w.Write((byte)(128 + Math.Sign(Math.Sin(phase * 6.28)) * 20 * (1 - u)));
                }
            }
            stream.Position = 0; player = new SoundPlayer(stream); sounds[key] = player;
        }
        player.Play();
    }
    public void Dispose() { foreach (var v in sounds.Values) v.Dispose(); }
}
