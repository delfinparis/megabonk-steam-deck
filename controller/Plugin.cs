using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace BonkQoLController;

/// <summary>Adds gamepad control to the BonkQoL menu. BonkQoL itself is not modified.</summary>
[BepInPlugin("com.delfinparis.bonkqol.controller", "BonkQoL Controller", "1.0.0")]
[BepInDependency("com.nohurry.bonkqol.core")]
public class Plugin : BasePlugin
{
    static ManualLogSource _log;
    static PadLogic _logic;
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static double _last;
    static bool _failed;

    public override void Load()
    {
        _log = Log;
        float speed = Config.Bind("General", "PointerSpeed", 1100f, "Pointer speed at full stick, in pixels per second.").Value;
        try
        {
            var menu = new Menu();
            _logic = new PadLogic(menu, Math.Clamp(speed, 100f, 5000f));
            // BonkQoL's own hotkey check runs every frame on the main thread, so follow it.
            new Harmony("com.delfinparis.bonkqol.controller").Patch(menu.PerFrame,
                postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterFrame)));
            Log.LogInfo("Ready. Click both sticks (L3 + R3) to open the BonkQoL menu.");
        }
        catch (Exception e)
        {
            Log.LogError("Controller support is off; this BonkQoL version may be different. " + e);
        }
    }

    static void AfterFrame()
    {
        if (_failed) return;
        try
        {
            double now = Clock.Elapsed.TotalSeconds;
            float dt = (float)(now - _last);
            _last = now;
            _logic.Tick(Native.GameFocused() ? Native.ReadPad(now) : default, dt);
        }
        catch (Exception e)
        {
            _failed = true;
            _log.LogError("Controller support stopped: " + e);
        }
    }
}

/// <summary>Drives BonkQoL's menu by reflection, because its state is private.</summary>
sealed class Menu : IMenuOutput
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const string Ui = "BonkQoL.Core.UI.";

    public readonly MethodInfo PerFrame;
    readonly FieldInfo _instance, _isOpen, _selected, _tabs;
    readonly MethodInfo _toggle;

    // The game's own menus read the pad too. While ours is open, ask Unity's UI to ignore it.
    object _eventSystem;
    PropertyInfo _navigation;

    public Menu()
    {
        Assembly core = Assembly.Load("BonkQoL.Core");
        Type host = core.GetType(Ui + "ModMenuHost", true);
        _instance = Need(host.GetField("Instance", Any), "Instance");
        _isOpen = Need(host.GetField("_isOpen", Any), "_isOpen");
        _selected = Need(host.GetField("_selectedTab", Any), "_selectedTab");
        _toggle = Need(host.GetMethod("Toggle", Any), "Toggle");
        _tabs = Need(core.GetType(Ui + "ModMenuRegistry", true).GetField("Tabs", Any), "Tabs");
        PerFrame = Need(core.GetType(Ui + "MenuHotkeyWatcher", true).GetMethod("Update", Any), "Update");
    }

    static T Need<T>(T member, string name) where T : class =>
        member ?? throw new MissingMemberException("BonkQoL.Core", name);

    object Host => _instance.GetValue(null);

    public bool MenuOpen
    {
        get
        {
            object host = Host;
            bool open = host != null && (bool)_isOpen.GetValue(host);
            if (!open) RestoreNavigation(); // also covers closing with F1 or the X button
            return open;
        }
    }

    public void ToggleMenu()
    {
        object host = Host;
        if (host == null) return;
        _toggle.Invoke(host, null);
        if (MenuOpen)
        {
            Native.CenterPointer();
            PauseNavigation();
        }
    }

    public void ChangeTab(int step)
    {
        object host = Host;
        int count = ((ICollection)_tabs.GetValue(null)).Count;
        if (host == null || count == 0) return;
        _selected.SetValue(host, ((int)_selected.GetValue(host) + step + count) % count);
    }

    public void MovePointer(int dx, int dy) => Native.MovePointer(dx, dy);
    public void LeftButton(bool down) => Native.Mouse(down ? 0x0002u : 0x0004u, 0);
    public void Scroll(int amount) => Native.Mouse(0x0800, amount);

    void PauseNavigation()
    {
        try
        {
            Type t = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI");
            object es = t?.GetProperty("current")?.GetValue(null);
            PropertyInfo nav = t?.GetProperty("sendNavigationEvents");
            if (es == null || nav == null || !(bool)nav.GetValue(es)) return;
            nav.SetValue(es, false);
            _eventSystem = es;
            _navigation = nav;
        }
        catch (Exception) { /* optional: the menu still works without it */ }
    }

    void RestoreNavigation()
    {
        if (_eventSystem == null) return;
        object es = _eventSystem;
        _eventSystem = null;
        try { _navigation.SetValue(es, true); }
        catch (Exception) { /* that screen is gone, so there is nothing to restore */ }
    }
}

static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    struct XState
    {
        public uint Packet;
        public ushort Buttons;
        public byte LT, RT;
        public short LX, LY, RX, RY;
    }
    [StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int L, T, R, B; }

    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index, out XState state);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref Point point);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);

    static readonly uint Pid = (uint)Environment.ProcessId;
    static readonly double[] RetryAt = new double[4];

    public static bool GameFocused()
    {
        IntPtr w = GetForegroundWindow();
        if (w == IntPtr.Zero) return false;
        GetWindowThreadProcessId(w, out uint pid);
        return pid == Pid;
    }

    /// <summary>Merges every connected pad, so it doesn't matter which slot Steam uses.</summary>
    public static PadState ReadPad(double now)
    {
        var s = new PadState();
        for (uint i = 0; i < 4; i++)
        {
            if (now < RetryAt[i]) continue;
            if (XInputGetState(i, out XState x) != 0) { RetryAt[i] = now + 2; continue; } // empty slots are slow to poll
            s.Buttons |= (Btn)x.Buttons;
            s.LX = Larger(s.LX, x.LX);
            s.LY = Larger(s.LY, x.LY);
            s.RY = Larger(s.RY, x.RY);
        }
        return s;
    }

    static float Larger(float current, short raw)
    {
        float v = Math.Max(-1f, raw / 32767f);
        return Math.Abs(v) > Math.Abs(current) ? v : current;
    }

    static bool GameArea(out Rect area)
    {
        area = default;
        IntPtr w = GetForegroundWindow();
        var origin = new Point();
        if (!GetClientRect(w, out Rect r) || !ClientToScreen(w, ref origin) || r.R <= 0 || r.B <= 0) return false;
        area = new Rect { L = origin.X, T = origin.Y, R = origin.X + r.R - 1, B = origin.Y + r.B - 1 };
        return true;
    }

    public static void CenterPointer()
    {
        if (GameArea(out Rect a)) SetCursorPos((a.L + a.R) / 2, (a.T + a.B) / 2);
    }

    public static void MovePointer(int dx, int dy)
    {
        if (!GetCursorPos(out Point p) || !GameArea(out Rect a)) return;
        SetCursorPos(Math.Clamp(p.X + dx, a.L, a.R), Math.Clamp(p.Y + dy, a.T, a.B));
    }

    public static void Mouse(uint flags, int data) => mouse_event(flags, 0, 0, data, UIntPtr.Zero);
}
