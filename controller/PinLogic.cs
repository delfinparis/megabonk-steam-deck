using System;

namespace BonkQoLController;

/// <summary>Notices a short press of one button. Both sticks together open the menu, so that never counts.</summary>
public sealed class TapWatch
{
    const double Longest = 0.5;

    public static readonly string[] Names = { "Off", "Right stick click", "Left stick click", "D-pad up", "D-pad down", "D-pad left", "D-pad right" };
    static readonly Btn[] Buttons = { Btn.None, Btn.R3, Btn.L3, Btn.Up, Btn.Down, Btn.Left, Btn.Right };

    double _since = -1;
    bool _wait;

    /// <summary>True once, when the button is let go after a short press.</summary>
    public bool Tapped(double now, Btn pressed, int choice, bool blocked)
    {
        Btn button = Buttons[Math.Clamp(choice, 0, Buttons.Length - 1)];
        bool down = button != Btn.None && (pressed & button) != 0;
        if (blocked || (pressed & PadLogic.OpenCombo) == PadLogic.OpenCombo) _wait = true;
        if (_wait) { _since = -1; if (!down && !blocked) _wait = false; return false; }
        if (down) { if (_since < 0) _since = now; return false; }
        bool tap = _since >= 0 && now - _since <= Longest;
        _since = -1;
        return tap;
    }
}
