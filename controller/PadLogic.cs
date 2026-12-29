using System;

namespace BonkQoLController;

[Flags]
public enum Btn : ushort
{
    None = 0, Up = 1, Down = 2, Left = 4, Right = 8, L3 = 0x40, R3 = 0x80, LB = 0x100, RB = 0x200, A = 0x1000, B = 0x2000, X = 0x4000,
}

public struct PadState
{
    public Btn Buttons;
    public float LX, LY, RY; // -1..1, up is positive
}

/// <summary>What the logic can do. The plugin backs it with Windows + the mod menu; tests use a fake.</summary>
public interface IMenuOutput
{
    bool MenuOpen { get; }
    void ToggleMenu();
    void CenterPointer();
    void ChangeTab(int step);
    void ToggleFullSize();
    void MovePointer(int dx, int dy);
    void LeftButton(bool down);
    void Scroll(int amount);
}

/// <summary>Turns gamepad state into menu actions. Call once per frame.</summary>
public sealed class PadLogic
{
    public const Btn OpenCombo = Btn.L3 | Btn.R3;
    const float DeadZone = 0.2f, DPadPerSecond = 220f, ScrollPerSecond = 1200f;

    readonly IMenuOutput _out;
    readonly float _speed;
    Btn _prev;
    bool _held, _wasOpen;
    float _fx, _fy, _fs; // sub-pixel remainders

    /// <summary>Combines two readings of the same pad.</summary>
    public static PadState Merge(PadState a, PadState b)
    {
        static float Larger(float x, float y) => Math.Abs(x) >= Math.Abs(y) ? x : y;
        return new PadState
        {
            Buttons = a.Buttons | b.Buttons, LX = Larger(a.LX, b.LX), LY = Larger(a.LY, b.LY), RY = Larger(a.RY, b.RY),
        };
    }

    /// <summary>True while the game must not see input: the menu is open, or the button that closed it is still down.</summary>
    public bool BlockGame { get; private set; }

    public PadLogic(IMenuOutput output, float pixelsPerSecond) { _out = output; _speed = pixelsPerSecond; }

    public void Tick(PadState s, float dt)
    {
        // The menu can also be opened or closed by F1 or its X button, so follow its state, not our own presses.
        if (_out.MenuOpen && !_wasOpen) { _wasOpen = true; _out.CenterPointer(); }
        Step(s, dt);
        bool open = _out.MenuOpen;
        if (open && !_wasOpen) _out.CenterPointer();
        _wasOpen = open;
        BlockGame = open || (BlockGame && s.Buttons != 0);
    }

    void Step(PadState s, float dt)
    {
        dt = Math.Clamp(dt, 0f, 0.05f);
        Btn prev = _prev;
        _prev = s.Buttons;
        bool Pressed(Btn b) => (s.Buttons & b) == b && (prev & b) != b;

        if (Pressed(OpenCombo)) { Release(); _out.ToggleMenu(); return; }
        if (!_out.MenuOpen) { Release(); _fx = _fy = _fs = 0; return; }
        if (Pressed(Btn.B)) { Release(); _out.ToggleMenu(); return; }

        if (Pressed(Btn.LB)) _out.ChangeTab(-1);
        if (Pressed(Btn.RB)) _out.ChangeTab(1);
        if (Pressed(Btn.X)) { Release(); _out.ToggleFullSize(); }

        // The D-pad moves slowly and evenly, for small buttons.
        float Dir(Btn plus, Btn minus) => ((s.Buttons & plus) != 0 ? 1 : 0) - ((s.Buttons & minus) != 0 ? 1 : 0);
        _fx += Dir(Btn.Right, Btn.Left) * DPadPerSecond * dt;
        _fy += Dir(Btn.Down, Btn.Up) * DPadPerSecond * dt;

        // Move before clicking so a press lands where the pointer is now.
        float len = MathF.Sqrt(s.LX * s.LX + s.LY * s.LY);
        if (len > DeadZone)
        {
            float t = Math.Min(1f, (len - DeadZone) / (1f - DeadZone));
            float v = t * t * _speed * dt / len; // squared: slow near centre, fast at the edge
            _fx += s.LX * v;
            _fy -= s.LY * v;
        }
        int dx = (int)_fx, dy = (int)_fy;
        _fx -= dx; _fy -= dy;
        if (dx != 0 || dy != 0) _out.MovePointer(dx, dy);

        bool a = (s.Buttons & Btn.A) != 0;
        if (Pressed(Btn.A)) { _held = true; _out.LeftButton(true); }
        else if (!a) Release();

        if (Math.Abs(s.RY) > DeadZone)
        {
            _fs += s.RY * ScrollPerSecond * dt;
            int notches = (int)(_fs / 120f);
            if (notches != 0) { _fs -= notches * 120f; _out.Scroll(notches * 120); }
        }
        else _fs = 0;
    }

    void Release()
    {
        if (!_held) return;
        _held = false;
        _out.LeftButton(false);
    }
}
