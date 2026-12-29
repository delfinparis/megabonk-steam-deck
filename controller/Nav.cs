using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace BonkQoLController;

/// <summary>
/// Moves from option to option in BonkQoL's menu. The menu doesn't keep a list of its buttons, so small calls are
/// added next to each place it draws one, to note where it is. The choices themselves are made in NavMap.
/// Everything here is optional: if any of it fails, the stick moves a pointer instead.
/// </summary>
public static class Nav
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static Menu _menu;
    static bool _installed, _failed;
    static int _frame, _drawn, _emptyFrames;

    // The frame being drawn
    static List<Item> _building = new(), _items = new();
    static bool _repaint, _inArea, _inScroll, _sawWindow;
    static int _window, _scrolls;
    static float _winX, _winY, _winW, _winH, _areaX, _areaY, _scrollY;

    // The chosen option
    static Item _focus;
    static bool _hasFocus, _scrollToFocus;
    static int _startTab = -1, _startWindow;
    static float _column = float.NaN, _setX = -1, _setY = -1;

    public static bool Ready => _installed && !_failed;
    public static bool Focused => Ready && _hasFocus;
    /// <summary>The window the chosen option is in, or -1.</summary>
    public static int Window => !Ready ? -1 : _hasFocus ? _focus.Window : _startTab >= 0 ? _startWindow : -1;
    public static bool OnSlider => Focused && _focus.Slider >= 0;

    static void Fail(string why)
    {
        if (_failed) return;
        _failed = true;
        Plugin.Warn("moving from option to option is off, so the stick moves a pointer: " + why);
    }

    // ---- Adding the calls ----

    /// <summary>Run once every BonkQoL part is loaded.</summary>
    internal static void Install(Harmony harmony, Menu menu)
    {
        if (_installed || _failed) return;
        try
        {
            _menu = menu;
            Unity.Init();
            harmony.Patch(menu.DrawWindow, prefix: Plugin.Hook(typeof(Nav), nameof(BeforeWindow)));
            int count = 0;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                string name = a.GetName().Name;
                if (!name.StartsWith("BonkQoL.", StringComparison.Ordinal)) continue;
                foreach (Type t in AccessTools.GetTypesFromAssembly(a))
                    foreach (MethodInfo m in t.GetMethods(Any | BindingFlags.DeclaredOnly))
                    {
                        if (m.IsAbstract || m.ContainsGenericParameters || !DrawsOptions(m)) continue;
                        try { harmony.Patch(m, transpiler: Plugin.Hook(typeof(Nav), nameof(AddCalls))); count++; }
                        catch (Exception e) { Plugin.Warn($"options in {t.Name}.{m.Name} can't be reached: {e.Message}"); }
                    }
            }
            if (count == 0) { Fail("no buttons found in the menu's code"); return; }
            _installed = true;
            Plugin.Info($"option-to-option movement is on ({count} parts of the menu).");
        }
        catch (Exception e) { Fail(e.ToString()); }
    }

    enum Kind { None, Button, Slider, BeginArea, EndArea, BeginScroll, EndScroll }

    static Kind KindOf(object operand)
    {
        if (operand is not MethodInfo m || m.DeclaringType == null) return Kind.None;
        if (m.DeclaringType.FullName is not ("UnityEngine.GUI" or "UnityEngine.GUILayout")) return Kind.None;
        return m.Name switch
        {
            "Button" => Kind.Button, "HorizontalSlider" => Kind.Slider, "BeginArea" => Kind.BeginArea, "EndArea" => Kind.EndArea,
            "BeginScrollView" => Kind.BeginScroll, "EndScrollView" => Kind.EndScroll, _ => Kind.None,
        };
    }

    static bool DrawsOptions(MethodInfo m)
    {
        try
        {
            foreach (var pair in PatchProcessor.ReadMethodBody(m)) if (KindOf(pair.Value) != Kind.None) return true;
        }
        catch { } // no body, or it uses something that isn't installed
        return false;
    }

    static IEnumerable<CodeInstruction> AddCalls(IEnumerable<CodeInstruction> code, ILGenerator il)
    {
        static CodeInstruction Call(string name) => new(OpCodes.Call, typeof(Nav).GetMethod(name, Any));
        foreach (CodeInstruction ins in code)
        {
            Kind kind = ins.opcode == OpCodes.Call ? KindOf(ins.operand) : Kind.None;
            if (kind == Kind.None) { yield return ins; continue; }

            var m = (MethodInfo)ins.operand;
            ParameterInfo[] ps = m.GetParameters();
            bool placed = ps.Length > 0 && ps[0].ParameterType.FullName == "UnityEngine.Rect"; // GUI.*, not GUILayout.*
            var args = new LocalBuilder[ps.Length];
            if (placed || kind == Kind.Slider)
            {
                // Copy the arguments on their way in.
                bool first = true;
                for (int i = ps.Length - 1; i >= 0; i--)
                {
                    args[i] = il.DeclareLocal(ps[i].ParameterType);
                    var store = new CodeInstruction(OpCodes.Stloc, args[i]);
                    if (first) { ins.MoveLabelsTo(store); ins.MoveBlocksTo(store); first = false; }
                    yield return store;
                }
                foreach (LocalBuilder arg in args) yield return new CodeInstruction(OpCodes.Ldloc, arg);
            }
            yield return ins;

            switch (kind)
            {
                case Kind.Button:
                case Kind.Slider:
                    if (placed)
                    {
                        yield return new CodeInstruction(OpCodes.Ldloc, args[0]);
                        yield return new CodeInstruction(OpCodes.Box, ps[0].ParameterType);
                    }
                    else yield return new CodeInstruction(OpCodes.Ldnull);
                    for (int i = 0; i < 3; i++)
                        yield return kind == Kind.Slider
                            ? new CodeInstruction(OpCodes.Ldloc, args[(placed ? 1 : 0) + i]) // value, left, right
                            : new CodeInstruction(OpCodes.Ldc_R4, 0f);
                    yield return Call(nameof(Option));
                    break;
                case Kind.BeginArea when placed:
                    yield return new CodeInstruction(OpCodes.Ldloc, args[0]);
                    yield return new CodeInstruction(OpCodes.Box, ps[0].ParameterType);
                    yield return Call(nameof(BeginArea));
                    break;
                case Kind.EndArea: yield return Call(nameof(EndArea)); break;
                case Kind.BeginScroll:
                    yield return new CodeInstruction(OpCodes.Box, m.ReturnType);
                    yield return Call(nameof(BeginScroll));
                    yield return new CodeInstruction(OpCodes.Unbox_Any, m.ReturnType);
                    break;
                case Kind.EndScroll: yield return Call(nameof(EndScroll)); break;
            }
        }
    }

    // ---- Called while the menu draws ----

    static void BeforeWindow(int __0)
    {
        _repaint = false;
        if (!Ready) return;
        try
        {
            if (!Unity.IsRepaint) return;
            if (_drawn != _frame)
            {
                _drawn = _frame;
                (_items, _building) = (_building, _items);
                _building.Clear();
                if (_items.Count > 0) AfterRedraw();
            }
            if (!_menu.WindowRect(__0, out _winX, out _winY, out _winW, out _winH)) return;
            _window = __0;
            _scrolls = 0;
            _inArea = _inScroll = false;
            _repaint = _sawWindow = true;
        }
        catch (Exception e) { Fail(e.ToString()); }
    }

    public static void BeginArea(object rect)
    {
        if (!_repaint) return;
        try { (_areaX, _areaY, _, _) = Unity.Read(rect); _inArea = true; }
        catch (Exception e) { _repaint = false; Fail(e.ToString()); }
    }

    public static void EndArea() => _inArea = false;

    public static object BeginScroll(object scroll)
    {
        if (!_repaint) return scroll;
        try
        {
            _inScroll = true;
            _scrollY = Unity.GetY(scroll);
            if (_scrollToFocus && _hasFocus && _focus.Window == _window && _focus.Scroll == _scrolls)
            {
                _scrollToFocus = false;
                Unity.SetY(scroll, NavMap.ScrollTo(_focus, _scrollY)); // used from the next redraw on
            }
        }
        catch (Exception e) { _repaint = false; Fail(e.ToString()); }
        return scroll;
    }

    public static void EndScroll()
    {
        if (!_repaint) return;
        try
        {
            var (x, y, _, h) = Unity.LastRect();
            x += _winX + _areaX;
            y += _winY + _areaY;
            for (int i = 0; i < _building.Count; i++)
            {
                Item it = _building[i];
                if (it.Window != _window || it.Scroll != _scrolls) continue;
                it.SX = x + it.X;
                it.SY = y + it.Y - _scrollY;
                it.ViewHeight = h;
                it.Visible = it.SY >= y - 1 && it.SY + it.H <= y + h + 1;
                _building[i] = it;
            }
            _inScroll = false;
            _scrolls++;
        }
        catch (Exception e) { _repaint = false; Fail(e.ToString()); }
    }

    /// <summary>A button or slider was just drawn. Without a place of its own, the layout has it.</summary>
    public static void Option(object rect, float value, float left, float right)
    {
        if (!_repaint) return;
        try
        {
            var (x, y, w, h) = rect != null ? Unity.Read(rect) : Unity.LastRect();
            if (w < 2 || h < 2) return;
            var it = new Item
            {
                Window = _window, Scroll = _inScroll ? _scrolls : -1, TitleOrFooter = !_inArea,
                X = x, Y = y, W = w, H = h, Visible = true,
                SX = _winX + x + (_inArea ? _areaX : 0), SY = _winY + y + (_inArea ? _areaY : 0),
                Slider = left == right ? -1 : Math.Clamp((value - left) / (right - left), 0f, 1f),
            };
            _building.Add(it);
            if (_hasFocus && Same(it, _focus)) PointerDrawing.Outline(x, y, w, h);
        }
        catch (Exception e) { _repaint = false; Fail(e.ToString()); }
    }

    static bool Same(Item a, Item b) => a.Window == b.Window && a.Scroll == b.Scroll && a.TitleOrFooter == b.TitleOrFooter
        && Math.Abs(a.X - b.X) < 1 && Math.Abs(a.Y - b.Y) < 1;

    static void AfterRedraw()
    {
        // Leave out options that sit under another window: a click there would go to that window.
        for (int i = 0; i < _items.Count; i++)
        {
            Item it = _items[i];
            if (!it.Visible || !_menu.Covered(it.Window, it.SX + it.W / 2, it.Mid)) continue;
            it.Visible = false;
            _items[i] = it;
        }

        if (_startTab >= 0)
        {
            int start = NavMap.Start(_items, _startWindow, _startTab);
            if (start < 0 && _emptyFrames < 30) return; // that window hasn't been drawn yet
            _startTab = -1;
            _focus = _items[Math.Max(0, start)];
            _hasFocus = true;
            _column = float.NaN;
        }
        else if (_hasFocus) _focus = _items[NavMap.Find(_items, _focus)];
    }

    // ---- Called once per game frame ----

    /// <summary>Starts on the button of the selected tab.</summary>
    public static void StartAtTab(int tab) => Start(_menu?.MainId ?? -1, tab);

    /// <summary>Starts on the first option in a popped-out tab.</summary>
    public static void StartInWindow(int window) => Start(window, 0);

    static void Start(int window, int option)
    {
        _startWindow = window;
        _startTab = Math.Max(0, option);
        _hasFocus = _scrollToFocus = false;
        _items.Clear();
        _building.Clear();
        _emptyFrames = 0;
        _setX = -1;
    }

    public static void Move(int dx, int dy)
    {
        if (!Focused || _items.Count == 0) return;
        int from = NavMap.Find(_items, _focus);
        int next = NavMap.Next(_items, from, dx, dy, ref _column);
        if (next < 0) next = from;
        _focus = _items[next];
        _scrollToFocus = _focus.Scroll >= 0;
    }

    /// <summary>Scrolls back to the chosen option if it's out of sight. False if it can be clicked now.</summary>
    public static bool Reveal()
    {
        if (!Focused || _focus.Visible) return false;
        _scrollToFocus = _focus.Scroll >= 0;
        return true;
    }

    /// <summary>Puts the real pointer on the chosen option, so that A clicks it. Moves it only when the option moves.</summary>
    public static void Frame(bool open, bool holdingA)
    {
        _frame++;
        if (!open || !Ready) return;
        _menu.FollowWindows();
        if (!_hasFocus)
        {
            if (++_emptyFrames > 120) Fail(_sawWindow ? "no options were seen in the menu" : "the menu's drawing wasn't seen");
            return;
        }
        if (holdingA || !_focus.Visible) return;
        float x = _focus.ClickX, y = _focus.Mid;
        if (Math.Abs(x - _setX) < 1 && Math.Abs(y - _setY) < 1) return;
        _setX = x;
        _setY = y;
        _menu.PointAt(x, y);
    }

    /// <summary>The menu's own size or place changed, so point again.</summary>
    public static void Again() => _setX = -1;
}

/// <summary>Unity's drawing types, by reflection.</summary>
static class Unity
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static PropertyInfo _event, _type, _x, _y, _w, _h;
    static MemberInfo _vy;
    static MethodInfo _last;
    static bool _lastFails;

    public static void Init()
    {
        if (_type != null) return;
        Type T(string name, string module) => Type.GetType($"UnityEngine.{name}, UnityEngine.{module}", true);
        Type rect = T("Rect", "CoreModule"), ev = T("Event", "IMGUIModule");
        (_x, _y, _w, _h) = (rect.GetProperty("x"), rect.GetProperty("y"), rect.GetProperty("width"), rect.GetProperty("height"));
        _event = ev.GetProperty("current");
        _type = ev.GetProperty("type");
        _vy = T("Vector2", "CoreModule").GetMember("y")[0];
        _last = T("GUILayoutUtility", "IMGUIModule").GetMethod("GetLastRect", Type.EmptyTypes);
        if (_x == null || _y == null || _w == null || _h == null || _event == null || _type == null)
            throw new MissingMemberException("Unity GUI member not found");
    }

    public static bool IsRepaint => _event.GetValue(null) is object ev && Convert.ToInt32(_type.GetValue(ev)) == 7;

    public static (float, float, float, float) Read(object r) =>
        ((float)_x.GetValue(r), (float)_y.GetValue(r), (float)_w.GetValue(r), (float)_h.GetValue(r));

    public static float GetY(object v) => (float)Get(_vy, v);
    public static void SetY(object v, float y) { if (_vy is FieldInfo f) f.SetValue(v, y); else ((PropertyInfo)_vy).SetValue(v, y); }

    /// <summary>The place of the thing laid out last.</summary>
    public static (float, float, float, float) LastRect()
    {
        if (_last != null && !_lastFails)
            try { return Read(_last.Invoke(null, null)); }
            catch (Exception e)
            {
                _lastFails = true;
                Plugin.Info("GetLastRect isn't in this game, reading the layout directly: " + (e.InnerException ?? e).Message);
            }

        // The same thing by hand: the last entry of the current layout group.
        object cache = Get(Member(Type.GetType("UnityEngine.GUILayoutUtility, UnityEngine.IMGUIModule", true), "current"), null);
        object group = Get(Member(cache.GetType(), "topLevel"), cache);
        int cursor = (int)Get(Member(group.GetType(), "m_Cursor"), group);
        object entries = Get(Member(group.GetType(), "entries"), group);
        if (cursor < 1) return default;
        object entry = entries.GetType().GetProperty("Item").GetValue(entries, new object[] { cursor - 1 });
        return Read(Get(Member(entry.GetType(), "rect"), entry));
    }

    public static MemberInfo Member(Type type, string name)
    {
        for (Type t = type; t != null; t = t.BaseType)
        {
            if (t.GetProperty(name, Any | BindingFlags.DeclaredOnly) is PropertyInfo p) return p;
            if (t.GetField(name, Any | BindingFlags.DeclaredOnly) is FieldInfo f) return f;
        }
        throw new MissingMemberException(type.FullName, name);
    }

    public static Type TypeOf(MemberInfo m) => m is FieldInfo f ? f.FieldType : ((PropertyInfo)m).PropertyType;
    public static object Get(MemberInfo m, object on) => m is FieldInfo f ? f.GetValue(on) : ((PropertyInfo)m).GetValue(on);
}
