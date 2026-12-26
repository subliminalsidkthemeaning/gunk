sealed class Physics {
    public double X, Y, Vx, Vy;
    public Rectangle Area;
    public int Scale;
    public Target Ledge;
    public bool Air, Dragging;
    public int Floor => Ledge.H != 0 ? Ledge.Rect.Top : Area.Bottom;
    public int Margin => 25 * Scale;
    public int Left => Area.Left + Margin;
    public int Right => Area.Right - Margin;
    public Point Center => new((int)X, (int)Y - Scale * 24);

    public Physics() {
        var (area, thickness) = Native.Floor(Cursor.Position);
        Area = area;
        Scale = Math.Clamp((int)Math.Round((thickness == 0 ? 48 : thickness) * 1.82 / 50), 1, 3);
        X = area.Left + area.Width * .58; Y = area.Top; Air = true;
    }
    public void Refresh() {
        Area = Native.Floor(Center).space;
        if (Air || Dragging) return;
        if (Y < Floor) Drop();
        else Y = Floor;
    }
    // The window under him moved, closed, or something else was put on top of it.
    public void CheckLedge(Target front) {
        if (Ledge.H == 0) return;
        bool covered = front.H != 0 && front.H != Ledge.H && front.Rect.Contains(Center);
        if (covered || Native.Rect(Ledge.H) != Ledge.Rect || Native.IsIconic(Ledge.H) || !Native.IsWindowVisible(Ledge.H)) Drop();
    }
    public void Drop(double vx = 0, double vy = 0) { Ledge = default; Air = true; Vx = vx; Vy = vy; }
    // True on the frame he lands.
    public bool Fly(double dt) {
        Vy += Stage.Gravity * dt; Y += Vy * dt; X += Vx * dt;
        if (X < Left || X > Right) { X = Math.Clamp(X, Left, Right); Vx *= -.64; }
        if (Y < Area.Top + Scale * 50 && Vy < 0) { Vy *= -.5; Y = Area.Top + Scale * 50; }
        if (Y < Floor) return false;
        Y = Floor;
        if (Vy > 820 && Math.Abs(Vx) > 60) { Vy *= -.37; Vx *= .73; return false; }
        Air = false; Vx = Vy = 0;
        return true;
    }
    // True when he ran out of floor.
    public bool Move(double speed, double dt) {
        X += speed * dt;
        if (Ledge.H != 0 && (X < Ledge.Rect.Left + Margin || X > Ledge.Rect.Right - Margin)) {
            Drop(speed, -245);
            return true;
        }
        if (X >= Left && X <= Right) return false;
        X = Math.Clamp(X, Left, Right);
        return true;
    }
}
