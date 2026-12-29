using System;
using System.Reflection;

namespace BonkQoLController;

/// <summary>Reads and sets the game's picture size, by reflection.</summary>
static class ScreenShape
{
    static readonly ShapeWatch Watch = new();
    static PropertyInfo _w, _h, _mode;
    static MethodInfo _set;
    static string _last;
    static bool _off = true;

    public static void Install()
    {
        try
        {
            Type screen = Type.GetType("UnityEngine.Screen, UnityEngine.CoreModule", true);
            Type mode = Type.GetType("UnityEngine.FullScreenMode, UnityEngine.CoreModule", true);
            _w = screen.GetProperty("width");
            _h = screen.GetProperty("height");
            _mode = screen.GetProperty("fullScreenMode");
            _set = screen.GetMethod("SetResolution", new[] { typeof(int), typeof(int), mode });
            _off = _w == null || _h == null || _mode == null || _set == null;
            if (_off) Plugin.Warn("the picture's shape can't be corrected in this game version.");
        }
        catch (Exception e) { Plugin.Warn("the picture's shape can't be corrected: " + e.Message); }
    }

    public static void Frame(double now)
    {
        if (_off) return;
        try
        {
            int w = (int)_w.GetValue(null), h = (int)_h.GetValue(null);
            object mode = _mode.GetValue(null);
            string size = $"{w}x{h} {mode}";
            if (size != _last) { _last = size; Plugin.Info("picture is " + size); }
            if (!Watch.Check(now, w, h)) return;
            // Keep the game's own mode at first. If that doesn't take, use a borderless window (1), which has no mode to switch.
            if (Watch.Tries > 1) mode = Enum.ToObject(_mode.PropertyType, 1);
            Plugin.Info($"wrong shape for the Deck, setting {ShapeWatch.Width}x{ShapeWatch.Height} {mode}");
            _set.Invoke(null, new[] { ShapeWatch.Width, ShapeWatch.Height, mode });
        }
        catch (Exception e) { _off = true; Plugin.Warn("stopped correcting the picture's shape: " + (e.InnerException ?? e).Message); }
    }
}
