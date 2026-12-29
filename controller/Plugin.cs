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

/// <summary>Adds gamepad control, map pins, run history and two tabs to the BonkQoL menu. BonkQoL itself is not modified.</summary>
[BepInPlugin("com.delfinparis.bonkqol.controller", "BonkQoL Controller", "1.9.0")]
[BepInDependency("com.nohurry.bonkqol.core")]
public class Plugin : BasePlugin
{
    static ManualLogSource _log;
    static PadLogic _logic;
    static Menu _menu;
    static Harmony _harmony;
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static double _last;
    static bool _failed, _running;
    internal static bool ShowStatus;

    public override void Load()
    {
        _log = Log;
        float speed = Config.Bind("General", "StickSpeed", 800f, "Pointer speed at full stick, in pixels per second.").Value;
        ShowStatus = Config.Bind("General", "ShowReadings", false, "Show live controller readings at the top of the menu.").Value;
        if (Config.Bind("General", "FixScreenShape", true, "If the game starts in a 4:3 picture, set it to 1280 x 800.").Value) ScreenShape.Install();
        try
        {
            Menu menu = _menu = new Menu();
            _logic = new PadLogic(menu, Math.Clamp(speed, 100f, 5000f));
            Harmony harmony = _harmony = new Harmony("com.delfinparis.bonkqol.controller");
            // Follow the game's own per-frame input update. BonkQoL's hotkey check would also do, but it is
            // small enough for .NET to inline, and then the hook silently never runs.
            MethodInfo frame = Type.GetType("MyInputManager, Assembly-CSharp")?.GetMethod("Update", Type.EmptyTypes);
            if (frame == null) Warn("MyInputManager.Update not found; using BonkQoL's hotkey check instead.");
            harmony.Patch(frame ?? menu.PerFrame, postfix: Hook(typeof(Plugin), nameof(AfterFrame)));
            int blocked = GameInput.Install(harmony);
            GamePad.Install();
            PointerDrawing.Install(harmony, menu.DrawWindow, menu.DrawAll);
            Apart("map pins", () => Pins.Install(Config, harmony));
            Apart("run history", () => RunHistory.Install(Config, harmony));
            MapAlert.Install(Config, harmony, menu);
            Log.LogInfo($"Controller ready ({blocked} game input methods covered). Open the BonkQoL menu with F1 or both sticks (L3 + R3).");
        }
        catch (Exception e)
        {
            Log.LogError("Controller support is off; this BonkQoL version may be different. " + e);
        }
    }

    internal static HarmonyMethod Hook(Type type, string name) => new(AccessTools.Method(type, name));

    internal static bool BlockGame => !_failed && _logic != null && _logic.BlockGame;
    internal static void CloseMenu() { if (_menu.MenuOpen) _menu.ToggleMenu(); }
    internal static void Info(string message) => _log.LogInfo("Controller: " + message);
    internal static void Warn(string message) => _log.LogWarning("Controller: " + message);

    // Pins and run history use the game's own types directly. If an update changes one, .NET can fail as soon as the code
    // is reached, so each is kept apart: only that part stops, and the controller keeps working.
    static readonly System.Collections.Generic.HashSet<string> Stopped = new();
    static double _now;
    static Btn _buttons;
    internal static bool LegendWanted;
    static readonly Action PinsFrame = () => { Pins.Frame(_now, _buttons); LegendWanted = Pins.WantsDrawing; };
    static readonly Action RunsFrame = () => RunHistory.Frame(_now);
    static readonly Action Legend = () => Pins.DrawLegend();
    internal static void DrawLegend() => Apart("map pins", Legend);

    static void Apart(string part, Action run)
    {
        if (Stopped.Contains(part)) return;
        try { run(); }
        catch (Exception e) { Stopped.Add(part); LegendWanted &= part != "map pins"; Warn($"{part} can't run in this game version: {e}"); }
    }

    static void AfterFrame()
    {
        if (_failed) return;
        try
        {
            if (!_running) { _running = true; _log.LogInfo("Controller: running."); Nav.Install(_harmony, _menu); }
            double now = Clock.Elapsed.TotalSeconds;
            float dt = (float)(now - _last);
            _last = now;
            ScreenShape.Frame(now);
            MapAlert.Frame(now, _menu);
            bool was = _logic.BlockGame;
            // Use both sources together: Windows can report a pad that is connected but never sends anything.
            PadState windows = Native.ReadPad(now), game = GamePad.Read();
            PadState pad = PadLogic.Merge(windows, game);
            Status.Update(windows, game);
            _now = now;
            _buttons = pad.Buttons;
            Apart("map pins", PinsFrame);
            Apart("run history", RunsFrame);
            _logic.Tick(pad, dt);
            Nav.Frame(_menu.MenuOpen, _menu.HoldingA);
            if (_logic.BlockGame && !was) _log.LogInfo("Controller: menu opened. " + Native.Describe() + GamePad.Describe());
        }
        catch (Exception e)
        {
            _failed = true;
            _log.LogError("Controller support stopped: " + e);
        }
    }
}

/// <summary>An area as fractions of the game's screen, 0 to 1.</summary>
struct Box { public float L, T, R, B; }

/// <summary>Drives BonkQoL's menu by reflection, because its state is private.</summary>
sealed class Menu : IMenuOutput
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const string Ui = "BonkQoL.Core.UI.";

    public readonly MethodInfo PerFrame, DrawWindow, DrawAll;
    readonly FieldInfo _instance, _isOpen, _selected, _tabs;
    readonly MethodInfo _toggle, _poppedOut;
    readonly PropertyInfo _tabId;

    public Menu()
    {
        Assembly core = Assembly.Load("BonkQoL.Core");
        Type host = core.GetType(Ui + "ModMenuHost", true);
        _instance = Need(host.GetField("Instance", Any), "Instance");
        _isOpen = Need(host.GetField("_isOpen", Any), "_isOpen");
        _selected = Need(host.GetField("_selectedTab", Any), "_selectedTab");
        _toggle = Need(host.GetMethod("Toggle", Any), "Toggle");
        DrawWindow = Need(host.GetMethod("DrawAnyWindow", Any), "DrawAnyWindow");
        _poppedOut = host.GetMethod("IsPoppedOut", Any);
        _tabId = core.GetType("BonkQoL.Core.Api.IModMenuTab")?.GetProperty("TabId");
        DrawAll = host.GetMethod("OnGUI", Any);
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
            return host != null && (bool)_isOpen.GetValue(host);
        }
    }

    public void ToggleMenu()
    {
        object host = Host;
        if (host != null) _toggle.Invoke(host, null);
    }

    PropertyInfo _drawing;

    /// <summary>Turns BonkQoL's drawing on or off without opening its menu, which draws nothing while closed.</summary>
    public void SetDrawing(bool on)
    {
        if (Host is not object host) return;
        _drawing ??= Need(host.GetType().GetProperty("enabled"), "enabled");
        if ((bool)_drawing.GetValue(host) != on) _drawing.SetValue(host, on);
    }

    /// <summary>Starts the pointer in the middle of the menu. The middle of the screen can be outside it.</summary>
    public void CenterPointer()
    {
        Box? box = null;
        try { if (MainWindow is object w) box = BoxOf(w); }
        catch (Exception e) { NoSize(e); }
        Native.CenterPointer(box);
        StartInFront();
    }

    int SelectedTab => Host is object host ? (int)_selected.GetValue(host) : 0;
    public bool HoldingA => _held;
    public bool CanNavigate => Nav.Ready;
    public void Navigate(int dx, int dy) => Nav.Move(dx, dy);
    public bool Reveal() => Nav.Reveal();

    /// <summary>Puts the pointer at a place in Unity's screen coordinates.</summary>
    public void PointAt(float x, float y) => Native.PointAt(x / (int)_screenW.GetValue(null), y / (int)_screenH.GetValue(null));

    public int MainId => MainWindow is object w ? (int)_id.GetValue(w) : -1;

    (float X, float Y, float W, float H) Place(object window)
    {
        object r = _rect.GetValue(window);
        float Get(PropertyInfo p) => (float)p.GetValue(r);
        return (Get(_rx), Get(_ry), Get(_rw), Get(_rh));
    }

    public bool WindowRect(int id, out float x, out float y, out float w, out float h)
    {
        x = y = w = h = 0;
        if (MainWindow == null) return false;
        foreach (object window in (IEnumerable)_order.GetValue(Host))
            if ((int)_id.GetValue(window) == id) { (x, y, w, h) = Place(window); return true; }
        return false;
    }

    /// <summary>True if another window is in front at this place. BonkQoL keeps the front window last.</summary>
    public bool Covered(int id, float x, float y)
    {
        bool above = false;
        foreach (object window in (IEnumerable)_order.GetValue(Host))
        {
            if (above) { var p = Place(window); if (x >= p.X && x <= p.X + p.W && y >= p.Y && y <= p.Y + p.H) return true; }
            else above = (int)_id.GetValue(window) == id;
        }
        return false;
    }

    /// <summary>Goes to the next tab. One that's popped out gets its window brought to the front.</summary>
    public void ChangeTab(int step)
    {
        object host = Host;
        var tabs = (IList)_tabs.GetValue(null);
        int count = tabs.Count;
        if (host == null || count == 0) return;
        int tab = (int)_selected.GetValue(host);
        if (FindPopouts())
            try
            {
                for (int i = 0; i < count; i++) // the chosen option can be in a popped-out tab
                    if (PopoutOf(tabs[i]) is object w && (int)_id.GetValue(w) == Nav.Window) tab = i;
                tab = (tab + step + count) % count;
                if (PopoutOf(tabs[tab]) is object window)
                {
                    _setMinimized.Invoke(window, new object[] { false });
                    ToFront(window);
                    Nav.StartInWindow((int)_id.GetValue(window));
                    return;
                }
                _selected.SetValue(host, tab);
                ToFront(MainWindow);
                Nav.StartAtTab(tab);
                return;
            }
            catch (Exception e) { NoPopouts(e); tab = (int)_selected.GetValue(host); }

        for (int i = 0; i < count; i++) // can't reach popped-out tabs, and BonkQoL won't select them, so skip them
        {
            tab = (tab + step + count) % count;
            if (_poppedOut == null || _tabId == null) break;
            if (!(bool)_poppedOut.Invoke(host, new[] { _tabId.GetValue(tabs[tab]) })) break;
        }
        _selected.SetValue(host, tab);
        Nav.StartAtTab(tab);
    }

    // Popped-out tabs. Optional: without these, L1 and R1 skip them.
    MethodInfo _findPopout, _setMinimized, _toFront;
    FieldInfo _popoutWindow, _bringToFront;
    bool _noPopouts;
    int _windows;

    void NoPopouts(Exception e) { _noPopouts = true; Plugin.Warn("popped-out tabs can't be reached with L1 and R1: " + (e.InnerException ?? e).Message); }

    bool FindPopouts()
    {
        if (_noPopouts || MainWindow == null) return false;
        if (_bringToFront != null) return true;
        try
        {
            Type host = Host.GetType();
            Need(_tabId, "TabId");
            _findPopout = Need(host.GetMethod("FindPopout", Any), "FindPopout");
            _popoutWindow = Need(_findPopout.ReturnType.GetField("Window", Any), "Window");
            _setMinimized = Need(_popoutWindow.FieldType.GetMethod("SetMinimized", Any), "SetMinimized");
            _toFront = Need(host.GetMethod("MoveToFront", Any), "MoveToFront");
            _bringToFront = Need(host.GetField("_pendingBringToFrontId", Any), "_pendingBringToFrontId");
            return true;
        }
        catch (Exception e) { NoPopouts(e); return false; }
    }

    object PopoutOf(object tab) => _findPopout.Invoke(Host, new[] { _tabId.GetValue(tab) }) is object entry ? _popoutWindow.GetValue(entry) : null;

    void ToFront(object window)
    {
        _toFront.Invoke(Host, new[] { window });
        _bringToFront.SetValue(Host, _id.GetValue(window)); // BonkQoL passes this on to Unity at its next redraw
    }

    /// <summary>Starts in the front window: the menu, or a popped-out tab.</summary>
    void StartInFront()
    {
        int front = -1;
        if (MainWindow != null && _order.GetValue(Host) is IList { Count: > 0 } order)
        {
            _windows = order.Count;
            front = (int)_id.GetValue(order[^1]);
        }
        if (front < 0 || front == MainId) Nav.StartAtTab(SelectedTab); else Nav.StartInWindow(front);
    }

    /// <summary>When a tab is popped out or docked, goes along with it.</summary>
    public void FollowWindows()
    {
        if (MainWindow == null || _order.GetValue(Host) is not IList order || order.Count == _windows) return;
        bool docked = order.Count < _windows;
        _windows = order.Count;
        if (!docked) { StartInFront(); return; }
        if (FindPopouts()) ToFront(MainWindow);
        Nav.StartAtTab(SelectedTab);
    }

    // Size of the menu's windows. Optional: without it, the X button stops working and the pointer can leave the menu.
    FieldInfo _window, _order, _id, _rect, _height, _minimized;
    PropertyInfo _screenW, _screenH, _rx, _ry, _rw, _rh;
    bool _sizeFailed;

    void NoSize(Exception e) { _sizeFailed = true; Plugin.Warn("the menu's size can't be read or changed: " + e.Message); }

    object MainWindow
    {
        get
        {
            object host = Host;
            if (host == null || _sizeFailed) return null;
            if (_window == null)
            {
                FieldInfo window = Need(host.GetType().GetField("_mainWindow", Any), "_mainWindow");
                _order = Need(host.GetType().GetField("_windowOrder", Any), "_windowOrder");
                Type t = window.FieldType;
                _id = Need(t.GetField("WindowId", Any), "WindowId");
                _rect = Need(t.GetField("Rect", Any), "Rect");
                (_rx, _ry) = (_rect.FieldType.GetProperty("x"), _rect.FieldType.GetProperty("y"));
                (_rw, _rh) = (_rect.FieldType.GetProperty("width"), _rect.FieldType.GetProperty("height"));
                _height = Need(t.GetField("ExpandedHeight", Any), "ExpandedHeight");
                _minimized = Need(t.GetField("Minimized", Any), "Minimized");
                Type screen = Type.GetType("UnityEngine.Screen, UnityEngine.CoreModule", true);
                _screenW = Need(screen.GetProperty("width"), "Screen.width");
                _screenH = Need(screen.GetProperty("height"), "Screen.height");
                _window = window;
            }
            return _window.GetValue(host);
        }
    }

    /// <summary>A window's place as fractions of the screen.</summary>
    Box BoxOf(object window)
    {
        var (x, y, w, h) = Place(window);
        float sw = (int)_screenW.GetValue(null), sh = (int)_screenH.GetValue(null);
        return new Box { L = x / sw, T = y / sh, R = (x + w) / sw, B = (y + h) / sh };
    }

    /// <summary>The area covering the menu and any popped-out tabs.</summary>
    Box? AllWindows()
    {
        try
        {
            object main = MainWindow;
            if (main == null) return null;
            Box all = BoxOf(main);
            if (_order?.GetValue(Host) is IEnumerable windows)
                foreach (object w in windows)
                {
                    Box b = BoxOf(w);
                    all = new Box { L = Math.Min(all.L, b.L), T = Math.Min(all.T, b.T), R = Math.Max(all.R, b.R), B = Math.Max(all.B, b.B) };
                }
            return all;
        }
        catch (Exception e) { NoSize(e); return null; }
    }

    /// <summary>Fills the screen, or goes back to BonkQoL's normal size. BonkQoL saves the result itself.</summary>
    public void ToggleFullSize()
    {
        try
        {
            object window = MainWindow;
            if (window == null) return;

            const float edge = 8f, normalX = 36f, normalWidth = 580f, normalHeight = 680f;
            float fullWidth = (int)_screenW.GetValue(null) - 2 * edge, fullHeight = (int)_screenH.GetValue(null) - 2 * edge;
            object now = _rect.GetValue(window);
            bool isFull = !(bool)_minimized.GetValue(window)
                && (float)_rect.FieldType.GetProperty("width").GetValue(now) >= fullWidth - 1
                && (float)_height.GetValue(window) >= fullHeight - 1;
            float x = isFull ? normalX : edge, w = isFull ? normalWidth : fullWidth;
            float h = isFull ? Math.Min(normalHeight, fullHeight) : fullHeight;
            _minimized.SetValue(window, false);
            _height.SetValue(window, h);
            _rect.SetValue(window, Activator.CreateInstance(_rect.FieldType, x, x, w, h));
        }
        catch (Exception e) { NoSize(e); }
        if (Nav.Focused) Nav.Again(); else CenterPointer();
    }

    bool _held;

    /// <summary>Keeps the pointer on the menu, except while A is held: dragging an edge outward has to leave it.</summary>
    public void MovePointer(int dx, int dy)
    {
        // With an option chosen this only happens while A is held. Sliding off a button would lose the click.
        if (Nav.Focused && !Nav.OnSlider) return;
        Native.MovePointer(dx, dy, _held ? null : AllWindows());
    }
    public void LeftButton(bool down)
    {
        _held = down;
        if (!down) Nav.Again();
        if (down) Status.Clicks++;
        Native.Mouse(down ? 0x0002u : 0x0004u, 0);
    }
    public void Scroll(int amount) => Native.Mouse(0x0800, amount);
}

/// <summary>Hides input from the game while the mod menu is open. The game reads everything through Rewired.</summary>
static class GameInput
{
    static readonly string[] Names =
    {
        "GetButton", "GetButtonDown", "GetButtonUp", "GetNegativeButton", "GetNegativeButtonDown",
        "GetNegativeButtonUp", "GetAxis", "GetAxisRaw",
    };

    public static int Install(Harmony harmony)
    {
        int count = 0;
        Type player = Type.GetType("Rewired.Player, Rewired_Core");
        if (player == null) Plugin.Warn("Rewired.Player not found, so the game will still react to the controller.");
        else
            foreach (MethodInfo m in player.GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                string hook = m.ReturnType == typeof(bool) ? nameof(NoButton) : m.ReturnType == typeof(float) ? nameof(NoAxis) : null;
                if (hook != null && Array.IndexOf(Names, m.Name) >= 0) count += Patch(harmony, m, hook);
            }

        // The game's menu cursor and mouse clicks. Without this, clicks go through to the buttons behind.
        const string module = "Rewired.Integration.UnityUI.RewiredStandaloneInputModule, ";
        Type ui = Type.GetType(module + "Assembly-CSharp") ?? Type.GetType(module + "Assembly-CSharp-firstpass")
            ?? Type.GetType(module + "Rewired_Core") ?? AccessTools.TypeByName(module.TrimEnd(',', ' '));
        MethodInfo process = ui?.GetMethod("Process", Type.EmptyTypes);
        if (process == null) Plugin.Warn("the game's menu input module was not found.");
        else count += Patch(harmony, process, nameof(Allow));
        return count;
    }

    static int Patch(Harmony harmony, MethodInfo target, string hook)
    {
        try { harmony.Patch(target, prefix: Plugin.Hook(typeof(GameInput), hook)); return 1; }
        catch (Exception e) { Plugin.Warn($"could not cover {target.Name}: {e.Message}"); return 0; }
    }

    /// <summary>Set while this plugin itself asks the game for input.</summary>
    public static bool Reading;

    static bool Allow() => !Plugin.BlockGame;
    static bool NoButton(ref bool __result) { if (Reading || !Plugin.BlockGame) return true; __result = false; return false; }
    static bool NoAxis(ref float __result) { if (Reading || !Plugin.BlockGame) return true; __result = 0f; return false; }
}

/// <summary>Reads the pad through the game itself, for when Windows' own gamepad API doesn't report one.</summary>
static class GamePad
{
    static readonly (int Key, Btn Button)[] Keys = // UnityEngine.KeyCode.JoystickButton0 is 330
    {
        (330, Btn.A), (331, Btn.B), (332, Btn.X), (334, Btn.LB), (335, Btn.RB), (338, Btn.L3), (339, Btn.R3),
    };
    static readonly (string Name, Btn Button)[] Actions =
    {
        ("UISubmit", Btn.A), ("UICancel", Btn.B), ("UIShoulderLeft", Btn.LB), ("UIShoulderRight", Btn.RB),
    };
    static MethodInfo _axis, _button;
    static PropertyInfo[] _actions = Array.Empty<PropertyInfo>();
    static Func<int, bool> _key;
    static PropertyInfo _horizontal, _vertical;
    static bool _ready;

    public static void Install()
    {
        try
        {
            Type key = Type.GetType("UnityEngine.KeyCode, UnityEngine.CoreModule") ?? Type.GetType("UnityEngine.KeyCode, UnityEngine.InputLegacyModule");
            MethodInfo getKey = Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule", true).GetMethod("GetKey", new[] { key });
            _key = (Func<int, bool>)Delegate.CreateDelegate(typeof(Func<int, bool>), getKey);
            Type game = Type.GetType("MyInputManager, Assembly-CSharp", true);
            _axis = game.GetMethod("GetAxis", new[] { typeof(string) });
            _horizontal = game.GetProperty("UIHorizontal");
            _vertical = game.GetProperty("UIVertical");
            _button = game.GetMethod("GetButton", new[] { typeof(string) });
            if (_button != null) _actions = Array.ConvertAll(Actions, a => game.GetProperty(a.Name));
            _ready = _axis != null && _horizontal != null && _vertical != null;
            if (!_ready) Plugin.Warn("backup controller reading has buttons only.");
        }
        catch (Exception e) { Plugin.Warn("no backup controller reading: " + e.Message); }
    }

    public static PadState Read()
    {
        var s = new PadState();
        if (_key == null) return s;
        foreach (var (key, button) in Keys) if (_key(key)) s.Buttons |= button;
        if (!_ready) return s;
        GameInput.Reading = true;
        try
        {
            for (int i = 0; i < _actions.Length; i++)
                if (_actions[i] != null && (bool)_button.Invoke(null, new[] { _actions[i].GetValue(null) })) s.Buttons |= Actions[i].Button;
            s.LX = (float)_axis.Invoke(null, new[] { _horizontal.GetValue(null) });
            s.LY = (float)_axis.Invoke(null, new[] { _vertical.GetValue(null) });
        }
        catch (Exception e) { _ready = false; Plugin.Warn("backup stick reading stopped: " + e.Message); }
        finally { GameInput.Reading = false; }
        return s;
    }

    public static string Describe() => $" backup={(_key == null ? "off" : _ready ? "on" : "buttons only")}";
}

/// <summary>One line of live readings, so a photo of the menu shows which part isn't working.</summary>
static class Status
{
    static PadState _windows, _game;
    static bool _loggedWindows, _loggedGame;
    public static int Clicks, Seen; // sent by us, received by the menu

    public static void Update(PadState windows, PadState game)
    {
        _windows = windows;
        _game = game;
        if (!_loggedWindows && Active(windows)) { _loggedWindows = true; Plugin.Info("first input from Windows: " + Show(windows)); }
        if (!_loggedGame && Active(game)) { _loggedGame = true; Plugin.Info("first input from the game: " + Show(game)); }
    }

    static bool Active(PadState s) => s.Buttons != 0 || Math.Abs(s.LX) > 0.5f || Math.Abs(s.LY) > 0.5f;
    static string Show(PadState s) => $"{s.LX:0.0},{s.LY:0.0} {(s.Buttons == 0 ? "-" : s.Buttons.ToString())}";

    public static string Line(float x, float y) =>
        $"v1.9.0 win{Native.Pads}: {Show(_windows)} | game: {Show(_game)} | ptr {Native.Pointer} sees {x:0},{y:0} clicks {Clicks}/{Seen}";
}

/// <summary>Draws a pointer inside the menu, because SteamOS can hide the real one.</summary>
static class PointerDrawing
{
    const int MouseDown = 0, Repaint = 7;
    static PropertyInfo _event, _type, _mouse, _color;
    static MemberInfo _x, _y;
    static MethodInfo _draw;
    static ConstructorInfo _rect;
    static object _white, _black, _yellow;
    static PropertyInfo _texture, _skin, _labelStyle;
    static MethodInfo _label;
    static bool _failed;

    public static void Install(Harmony harmony, MethodInfo drawWindow, MethodInfo drawAll)
    {
        try
        {
            Type T(string name, string module) => Type.GetType($"UnityEngine.{name}, UnityEngine.{module}", true);
            Type ev = T("Event", "IMGUIModule"), gui = T("GUI", "IMGUIModule"), rect = T("Rect", "CoreModule");
            Type color = T("Color", "CoreModule"), v2 = T("Vector2", "CoreModule");
            _event = ev.GetProperty("current");
            _type = ev.GetProperty("type");
            _mouse = ev.GetProperty("mousePosition");
            _color = gui.GetProperty("color");
            _x = v2.GetMember("x")[0];
            _y = v2.GetMember("y")[0];
            _draw = gui.GetMethod("DrawTexture", new[] { rect, T("Texture", "CoreModule") });
            _rect = rect.GetConstructor(new[] { typeof(float), typeof(float), typeof(float), typeof(float) });
            _texture = T("Texture2D", "CoreModule").GetProperty("whiteTexture");
            _white = Activator.CreateInstance(color, 1f, 1f, 1f, 1f);
            _yellow = Activator.CreateInstance(color, 1f, 0.9f, 0f, 1f);
            _black = Activator.CreateInstance(color, 0f, 0f, 0f, 1f);
            Type style = T("GUIStyle", "IMGUIModule");
            _label = gui.GetMethod("Label", new[] { rect, typeof(string), style });
            _skin = gui.GetProperty("skin");
            _labelStyle = T("GUISkin", "IMGUIModule").GetProperty("label");
            if (_event == null || _type == null || _mouse == null || _color == null || _draw == null || _rect == null || _texture == null)
                throw new MissingMemberException("Unity GUI member not found");
            harmony.Patch(drawWindow, postfix: Plugin.Hook(typeof(PointerDrawing), nameof(AfterWindow)));
            // Inside a window, drawing stops at its edge. This covers the rest of the screen.
            if (drawAll != null) harmony.Patch(drawAll, prefix: Plugin.Hook(typeof(PointerDrawing), nameof(BeforeAll)), postfix: Plugin.Hook(typeof(PointerDrawing), nameof(AfterAll)));
        }
        catch (Exception e) { Plugin.Warn("no drawn pointer: " + e.Message); }
    }

    static void BeforeAll()
    {
        if (_failed) return;
        try
        {
            object ev = _event.GetValue(null);
            if (ev != null && Convert.ToInt32(_type.GetValue(ev)) == MouseDown) Status.Seen++;
        }
        catch (Exception e) { _failed = true; Plugin.Warn("drawn pointer stopped: " + e.Message); }
    }

    static void AfterWindow() => Draw(Plugin.ShowStatus || !Nav.Ready);
    static void AfterAll() { if (Plugin.BlockGame) Draw(false); }

    static void Draw(bool status)
    {
        if (_failed) return;
        try
        {
            object ev = _event.GetValue(null);
            if (ev == null || Convert.ToInt32(_type.GetValue(ev)) != Repaint) return;
            object at = _mouse.GetValue(ev), old = _color.GetValue(null), tex = _texture.GetValue(null);
            float x = Get(_x, at), y = Get(_y, at);
            if (status && _label != null && _skin != null && _labelStyle != null)
            {
                _color.SetValue(null, _black);
                _draw.Invoke(null, new[] { _rect.Invoke(new object[] { 0f, 0f, 510f, 28f }), tex });
                _color.SetValue(null, _white);
                _label.Invoke(null, new[] { _rect.Invoke(new object[] { 4f, 2f, 504f, 26f }), Status.Line(x, y), _labelStyle.GetValue(_skin.GetValue(null)) });
            }
            if (Nav.Focused) { _color.SetValue(null, old); return; } // the chosen option is outlined instead
            Box(_black, tex, x, y, 9); // outline, then a yellow square centred on the exact click point
            Box(_yellow, tex, x, y, 7);
            Box(_black, tex, x, y, 1);
            _color.SetValue(null, old);
        }
        catch (Exception e) { _failed = true; Plugin.Warn("drawn pointer stopped: " + e.Message); }
    }

    /// <summary>A yellow frame around the chosen option. Call right after it is drawn.</summary>
    public static void Outline(float x, float y, float w, float h)
    {
        if (_failed || _texture == null) return;
        object old = _color.GetValue(null), tex = _texture.GetValue(null);
        void Frame(object color, float inset, float t)
        {
            _color.SetValue(null, color);
            void Bar(float bx, float by, float bw, float bh) => _draw.Invoke(null, new[] { _rect.Invoke(new object[] { bx, by, bw, bh }), tex });
            float l = x + inset, top = y + inset, fw = w - 2 * inset, fh = h - 2 * inset;
            Bar(l, top, fw, t); Bar(l, top + fh - t, fw, t); Bar(l, top, t, fh); Bar(l + fw - t, top, t, fh);
        }
        Frame(_black, -2, 5);
        Frame(_yellow, -1, 3);
        _color.SetValue(null, old);
    }

    static float Get(MemberInfo m, object v) => (float)(m is FieldInfo f ? f.GetValue(v) : ((PropertyInfo)m).GetValue(v));

    static void Box(object color, object tex, float x, float y, float r)
    {
        _color.SetValue(null, color);
        _draw.Invoke(null, new[] { _rect.Invoke(new object[] { x - r, y - r, r * 2, r * 2 }), tex });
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
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref Point point);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);

    static readonly uint Pid = (uint)Environment.ProcessId;
    static readonly double[] RetryAt = new double[4];

    static IntPtr _window;
    static int _pads;

    /// <summary>Unity's own window. The mod loader's console belongs to the same process, so go by class name.</summary>
    static IntPtr GameWindow()
    {
        if (_window != IntPtr.Zero && GetClientRect(_window, out _)) return _window;
        IntPtr w = IntPtr.Zero;
        while ((w = FindWindowExW(IntPtr.Zero, w, "UnityWndClass", null)) != IntPtr.Zero)
        {
            GetWindowThreadProcessId(w, out uint pid);
            if (pid == Pid) break;
        }
        return _window = w;
    }

    public static int Pads => _pads;
    public static string Pointer => GetCursorPos(out Point p) ? $"{p.X},{p.Y}" : "?";

    public static string Describe()
    {
        bool area = GameArea(out Rect a);
        GetCursorPos(out Point p);
        return $"pads={_pads} window={(area ? $"{a.L},{a.T}-{a.R},{a.B}" : "not found")} pointer={p.X},{p.Y}";
    }

    /// <summary>Merges every connected pad, so it doesn't matter which slot Steam uses.</summary>
    public static PadState ReadPad(double now)
    {
        var s = new PadState();
        _pads = 0;
        for (uint i = 0; i < 4; i++)
        {
            if (now < RetryAt[i]) continue;
            if (XInputGetState(i, out XState x) != 0) { RetryAt[i] = now + 2; continue; } // empty slots are slow to poll
            _pads++;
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
        IntPtr w = GameWindow();
        var origin = new Point();
        if (w == IntPtr.Zero || !GetClientRect(w, out Rect r) || !ClientToScreen(w, ref origin) || r.R <= 0 || r.B <= 0) return false;
        area = new Rect { L = origin.X, T = origin.Y, R = origin.X + r.R - 1, B = origin.Y + r.B - 1 };
        return true;
    }

    /// <summary>The part of the game's window that the box covers, a little inside its edges.</summary>
    static bool PointerArea(Box? box, out Rect area)
    {
        if (!GameArea(out area)) return false;
        if (box is not Box b) return true;
        const int inset = 6;
        int w = area.R - area.L, h = area.B - area.T;
        var a = new Rect
        {
            L = area.L + Math.Clamp((int)(b.L * w) + inset, 0, w), R = area.L + Math.Clamp((int)(b.R * w) - inset, 0, w),
            T = area.T + Math.Clamp((int)(b.T * h) + inset, 0, h), B = area.T + Math.Clamp((int)(b.B * h) - inset, 0, h),
        };
        if (a.L < a.R && a.T < a.B) area = a;
        return true;
    }

    public static void PointAt(float x, float y)
    {
        if (GameArea(out Rect a)) SetCursorPos(a.L + (int)(x * (a.R - a.L + 1)), a.T + (int)(y * (a.B - a.T + 1)));
    }

    public static void CenterPointer(Box? box)
    {
        if (PointerArea(box, out Rect a)) SetCursorPos((a.L + a.R) / 2, (a.T + a.B) / 2);
    }

    public static void MovePointer(int dx, int dy, Box? box)
    {
        if (!GetCursorPos(out Point p) || !PointerArea(box, out Rect a)) return;
        SetCursorPos(Math.Clamp(p.X + dx, a.L, a.R), Math.Clamp(p.Y + dy, a.T, a.B));
    }

    public static void Mouse(uint flags, int data) => mouse_event(flags, 0, 0, data, UIntPtr.Zero);
}
