// Ten ways it goes wrong. Each one ends with him on the floor, dusting himself off.
sealed partial class Director {
    void Fail(int ms) {
        if (tail == 0) {
            if (!Flop(ms)) return;
            Current?.Undo(S); Current = null; Schedule();
            tail = Math.Max(1, ms);
        }
        int left = ms - tail;
        P.Y = P.Floor; P.X = Math.Clamp(P.X, P.Left, P.Right);
        S.Pose(left < 350 ? Motion.Idle : Motion.Dust, left < 700 ? 3 : 4);
        if (left < 1700) return;
        if (R.Next(4) == 0) Say("meant to do that");
        Roam();
    }

    // True when the disaster is over.
    bool Flop(int ms) => fail switch {
        0 => OffTheEdge(ms),
        1 => JustLeaning(ms),
        2 => TooEarly(ms),
        3 => DidAnyoneSee(ms),
        4 => Missed(ms),
        5 => LostGrip(ms),
        6 => SoreHand(ms),
        7 => BadLunch(ms),
        8 => StompedHimself(ms),
        _ => DozedOff(ms)
    };

    bool exited;
    int gone;
    int Edge => S.Origin.X > P.Area.Left + P.Area.Width / 2 ? 1 : -1;
    double Beyond(int sign) => sign == 1 ? P.Area.Right + 40 * P.Scale : P.Area.Left - 40 * P.Scale;
    // Strolls back in from the side he left by. True once he is properly back.
    bool WalkBackIn(int sign, int ms) {
        if (ms < 900) { P.X = Beyond(sign); return false; }
        S.Reverse = sign == 1; S.Pose(Motion.Walk, 4); P.Y = P.Floor;
        P.X -= sign * Timing.Speed(Motion.Walk, P.Scale) * S.Dt;
        return sign == 1 ? P.X <= P.Right : P.X >= P.Left;
    }

    // Steals the cursor, turns round to laugh, then runs straight off the screen.
    bool OffTheEdge(int ms) {
        if (Theft.Jump(S, ms)) { exited = false; return false; }
        int sign = S.Mouse.X > P.Area.Left + P.Area.Width / 2 ? 1 : -1;
        if (exited) return WalkBackIn(sign, ms - gone);
        if (Current is Theft && !S.HoldPointer(44)) { Catch(); return false; }
        if (!S.Fall()) { S.Pose(Motion.Fall, 6); gone = ms; return false; }
        S.Reverse = sign < 0;
        if (ms - gone < 700) { S.Pose(Motion.Laugh, 7); return false; }
        // Long screens get a faster gremlin: the cursor has to be back within four seconds.
        double left = Math.Max(250, 3800 - ms);
        double pace = Math.Max(Timing.Speed(Motion.Carry, P.Scale), Math.Abs(Beyond(sign) - P.X) * 1000 / left);
        S.Pose(Motion.Carry, ms - gone < 1000 ? 7 : 6);
        P.X += sign * pace * S.Dt;
        if (Math.Abs(P.X - Beyond(sign)) > 40 && Math.Sign(Beyond(sign) - P.X) == sign && ms < 4400) return false;
        exited = true; gone = ms;
        Current?.Undo(S);
        return false;
    }

    // The window won't budge. He was only leaning on it.
    bool JustLeaning(int ms) {
        var r = S.Target.Rect;
        Point grip = new(Math.Max(r.Left, P.Left) + 70, r.Top + 26 + 50 * P.Scale);
        if (ms < 450) { S.Pose(Motion.Jump, 1); S.Leap(grip, ms / 450.0); return false; }
        if (ms < 2300) { S.At(grip.X, grip.Y + (ms / 300 % 2) * P.Scale); S.Pose(Motion.Climb, 5); return false; }
        if (ms < 3700) { S.Reverse = ms > 3000; S.Pose(Motion.Idle, 4); return false; }
        S.Pose(Motion.Fall, 2);
        return S.Fall();
    }

    // Celebrates too close to the edge of the taskbar.
    bool TooEarly(int ms) {
        if (ms < 1700) { S.Pose(Motion.Victory, 7); return false; }
        if (ms < 1950) { S.Pose(Motion.Victory, 2); return false; }
        double deep = 110 * P.Scale;
        if (ms < 3300) { double u = (ms - 1950) / 1000.0; S.Pose(Motion.Fall, 2); P.Y = P.Floor + Math.Min(deep, Stage.Gravity / 2 * u * u); return false; }
        P.Y = P.Floor + deep * Math.Max(0, 1 - (ms - 3300) / 1300.0);
        S.Pose(Motion.Climb, 4);
        return ms >= 4600;
    }

    // Trips mid-sneak, then checks for witnesses.
    bool DidAnyoneSee(int ms) {
        if (ms < 1300) { S.Pose(Motion.Sneak, 1); P.Move((S.Reverse ? -1 : 1) * Timing.Speed(Motion.Sneak, P.Scale), S.Dt); return false; }
        if (ms < 2500) { S.Pose(Motion.Plant, 9); return false; }
        S.Pose(Motion.Idle, 3); S.Reverse = ms is > 3000 and < 3500 or > 4000;
        return ms >= 4500;
    }

    // Pounces, misses, and slides clean out of view.
    bool Missed(int ms) {
        if (ms < 500) { exited = false; S.Pose(Motion.Jump, 1); S.Leap(new(S.Mouse.X, S.Mouse.Y + 70 * P.Scale), ms / 500.0); return false; }
        int sign = Edge;
        if (exited) return WalkBackIn(sign, ms - gone);
        bool down = S.Fall();
        S.Pose(down ? Motion.Plant : Motion.Fall, down ? 9 : 2);
        P.X += sign * 950 * S.Dt;
        if (sign == 1 ? P.X < Beyond(1) : P.X > Beyond(-1)) return false;
        exited = true; gone = ms;
        return false;
    }

    // Heaves at something heavy, loses it, rolls the length of the taskbar.
    bool LostGrip(int ms) {
        var r = S.Target.Rect;
        bool window = Current is Shove && r.Width > 0;
        int sign = window ? (P.Right - r.Right >= r.Left - P.Left ? 1 : -1) : S.Origin.X > P.Area.Left + P.Area.Width / 2 ? -1 : 1;
        if (ms < 450) {
            exited = false;
            if (!window) { S.Pose(Motion.Push, 5); return false; }
            S.Pose(Motion.Jump, 1);
            S.Leap(new(sign > 0 ? r.Right + 14 * P.Scale : r.Left - 14 * P.Scale, Math.Min(P.Floor, r.Bottom)), ms / 450.0);
            return false;
        }
        S.Reverse = sign > 0;
        if (ms < 2100) { S.Pose(Motion.Push, ms < 1500 ? 5 : 6); return false; }
        if (!exited) {
            S.Fall();
            S.Pose(Motion.Dizzy, 2);
            P.X += sign * 700 * S.Dt;
            if (P.X > P.Left && P.X < P.Right) return false;
            exited = true; gone = ms; S.Sound("thud");
        }
        S.Pose(Motion.Dizzy, 9);
        return ms - gone > 1100;
    }
    public bool Rolling => State == Phase.Fail && fail == 5 && S.Motion == Motion.Dizzy && !exited;

    // Knocks too hard.
    bool SoreHand(int ms) {
        if (ms < 1300) { S.Pose(Motion.Knock, 1); return false; }
        S.Pose(Motion.Grab, ms < 1700 ? 2 : 8);
        P.Y = P.Floor - 22 * P.Scale * Math.Abs(Math.Sin((ms - 1300) * .0075));
        return ms >= 3400;
    }
    // Eats something he found on the taskbar.
    bool BadLunch(int ms) {
        S.Pose(ms < 1500 ? Motion.Eat : ms < 2100 ? Motion.Idle : Motion.Cry, ms < 1500 ? 6 : ms < 2100 ? 2 : 8);
        return ms >= 3600;
    }
    // Stomps so hard he leaves the ground.
    bool StompedHimself(int ms) {
        if (ms < 1300) { S.Pose(Motion.Stomp, 5); return false; }
        double u = (ms - 1300) / 700.0;
        S.Pose(u < 1 ? Motion.Fall : Motion.Land, 2);
        P.Y = P.Floor - (u < 1 ? 70 * P.Scale * 4 * u * (1 - u) : 0);
        return ms >= 2880;
    }
    // Falls asleep halfway through his own plan.
    bool DozedOff(int ms) {
        S.Pose(ms < 1900 ? Motion.Type : ms < 4300 ? Motion.Sleep : Motion.Idle, ms < 1500 ? 1 : ms < 4300 ? 10 : 2);
        return ms >= 4700;
    }
}
