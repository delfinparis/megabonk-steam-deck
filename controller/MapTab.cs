using System;
using System.Collections;
using System.Reflection;

namespace BonkQoLController;

/// <summary>The Map tab in BonkQoL's menu. It stands in for BonkQoL's own tab type, which isn't available when this is built.</summary>
public class MapTab : DispatchProxy
{
    static object _scroll;
    static bool _graveyard;
    static Action _change;

    internal static void Install()
    {
        Assembly core = Assembly.Load("BonkQoL.Core");
        Type tab = core.GetType("BonkQoL.Core.Api.IModMenuTab", true);
        object made = typeof(DispatchProxy).GetMethod("Create", 2, Type.EmptyTypes).MakeGenericMethod(tab, typeof(MapTab)).Invoke(null, null);
        core.GetType("BonkQoL.Core.UI.ModMenuRegistry", true).GetMethod("RegisterTab").Invoke(null, new[] { made });
    }

    protected override object Invoke(MethodInfo method, object[] args)
    {
        switch (method.Name)
        {
            case "get_TabId": return "mapalert";
            case "get_Title": return "Map";
            case "get_Order": return 70;
            case "OnMenuOpened": if (MapAlert.HasLast) _graveyard = MapAlert.LastGraveyard; return null;
            case "DrawTab": DrawSafely(); return null;
            default: return null;
        }
    }

    // Unity draws in two passes that must match, so changes wait until the end of a pass.
    static void Later(bool pressed, Action change) { if (pressed) _change = change; }

    static string _broken;

    /// <summary>Keeps a problem in this tab from breaking the rest of the menu.</summary>
    static void DrawSafely()
    {
        if (_broken != null)
        {
            try { Gui.Label("This tab stopped working: " + _broken); } catch { } // already logged
            return;
        }
        object back = null;
        _change = null;
        try { back = Gui.Background; Draw(); }
        catch (Exception e)
        {
            _broken = (e.InnerException ?? e).Message;
            _change = null;
            Plugin.Warn("the Map tab stopped: " + e);
            Gui.CloseOpen();
        }
        finally { if (back != null) Gui.Background = back; }

        try { _change?.Invoke(); }
        catch (Exception e) { Plugin.Warn("a Map tab change didn't work: " + e); }
    }

    static void Draw()
    {
        MapRule rule = MapAlert.RuleOf(_graveyard);
        int preset = MapAlert.PresetOf(_graveyard);

        Gui.Label(MapAlert.Problem ?? "Checks each new stage 1 and tells you if it's worth keeping.");
        _scroll = Gui.BeginScroll(_scroll);

        Toggle(MapAlert.On.Value, "Tell me about each new map", () => MapAlert.On.Value = !MapAlert.On.Value);
        Toggle(MapAlert.ShowMisses.Value, "Also say what's missing when it isn't a good map", () => MapAlert.ShowMisses.Value = !MapAlert.ShowMisses.Value);

        string unread = MapAlert.LegendaryProblem == null ? "" : " (can't be read in this game version)";
        Toggle(MapAlert.LegendaryShady.Value, "Always tell me about a Legendary Shady Guy" + unread, () => MapAlert.LegendaryShady.Value = !MapAlert.LegendaryShady.Value);
        Toggle(MapAlert.LegendaryMicrowaves.Value, "Always tell me about a Legendary microwave" + unread, () => MapAlert.LegendaryMicrowaves.Value = !MapAlert.LegendaryMicrowaves.Value);
        Toggle(MapAlert.GoldenShrines.Value, "Always tell me about a golden Charge Shrine" + unread, () => MapAlert.GoldenShrines.Value = !MapAlert.GoldenShrines.Value);

        Gui.BeginRow();
        Pick("Forest and Desert", !_graveyard, () => _graveyard = false);
        Pick("Graveyard", _graveyard, () => _graveyard = true);
        Gui.EndRow();

        Gui.BeginRow();
        for (int i = 0; i < MapPresets.Names.Length; i++)
        {
            int choice = i;
            Pick(MapPresets.Names[i], preset == i, () => MapAlert.Choose(_graveyard, choice));
        }
        Gui.EndRow();

        Gui.Label("Good map: " + rule.Text());
        Gui.Label(preset == MapPresets.Custom ? "Your own numbers." : $"About 1 map in {MapPresets.OneIn(_graveyard, preset)}. Change a number to make your own.");

        for (int i = 0; i < MapRule.Fields; i++)
        {
            if (i == 0 && !_graveyard) continue; // only Graveyard has Bald Heads
            int field = i;
            void Add(int by)
            {
                MapRule changed = rule;
                changed[field] = Math.Clamp(rule[field] + by, 0, MapRule.Most);
                MapAlert.Save(_graveyard, changed);
            }
            Gui.BeginRow();
            Gui.Background = Gui.Grey;
            Later(Gui.Button("-", 44), () => Add(-1));
            Gui.Label(rule[i] == 0 ? "any" : rule[i] + "+", 44);
            Later(Gui.Button("+", 44), () => Add(1));
            Gui.Label(MapRule.Names[i]);
            Gui.EndRow();
        }
        Toggle(rule.Either, "Enough Moai, or enough Moai + Shady together, will do", () =>
        {
            MapRule changed = rule;
            changed.Either = !changed.Either;
            MapAlert.Save(_graveyard, changed);
        });

        Gui.BeginRow();
        Pick("Reset to Suggested", false, () => MapAlert.Choose(_graveyard, MapPresets.Suggested));
        Pick("Close and show an example", false, () => { MapAlert.Example(_graveyard); Plugin.CloseMenu(); });
        Gui.EndRow();

        string last = "No map counted yet.";
        if (MapAlert.HasLast)
        {
            var missing = MapAlert.RuleOf(MapAlert.LastGraveyard).Missing(MapAlert.Last);
            string bonus = MapAlert.Bonus(MapAlert.Last);
            last = $"Last map: {MapAlert.Last.Text(MapAlert.LastGraveyard)}. " + (bonus == null ? "" : bonus + ". ") + (missing.Count == 0 ? "Good map." : "Needs " + string.Join(", ", missing) + ".");
        }
        Gui.Label(last);
        Gui.Label($"Maps since the game started: {MapAlert.Seen}, good ones: {MapAlert.Good}.");

        Gui.EndScroll();
    }

    static void Toggle(bool on, string text, Action change)
    {
        Gui.BeginRow();
        Gui.Background = on ? Gui.Green : Gui.Grey;
        Later(Gui.Button(on ? "ON" : "OFF", 64), change);
        Gui.Label(text);
        Gui.EndRow();
    }

    static void Pick(string text, bool chosen, Action change)
    {
        Gui.Background = chosen ? Gui.Blue : Gui.Grey;
        Later(Gui.Button(text), change);
    }
}

/// <summary>Unity's drawing calls, by reflection. Uses only ones BonkQoL itself uses, since the game leaves out the rest.</summary>
static class Gui
{
    static MethodInfo _button, _label, _beginRow, _endRow, _beginScroll, _endScroll, _width, _height, _labelAt, _texture;
    static PropertyInfo _background, _color, _skin, _skinLabel, _white, _screenW, _screenH;
    static ConstructorInfo _rect, _copyStyle;
    static Type _option, _style;
    static object _title, _text, _emptyScroll;
    public static object Grey, Green, Blue;
    static object _shade, _gold, _plain, _dim;

    // BonkQoL's own look. Optional.
    static MethodInfo _build;
    static PropertyInfo _themeSkin, _font;

    public static void Init()
    {
        Unity.Init();
        Type T(string name, string module) => Type.GetType($"UnityEngine.{name}, UnityEngine.{module}", true);
        Type gui = T("GUI", "IMGUIModule"), layout = T("GUILayout", "IMGUIModule"), rect = T("Rect", "CoreModule"), color = T("Color", "CoreModule"), screen = T("Screen", "CoreModule");
        _option = T("GUILayoutOption", "IMGUIModule");
        _style = T("GUIStyle", "IMGUIModule");
        Type vector = T("Vector2", "CoreModule");

        // The last parameter is a list of layout options, in one of two array types.
        MethodInfo Laid(string name, params Type[] first)
        {
            MethodInfo found = null;
            foreach (MethodInfo m in layout.GetMethods(BindingFlags.Static | BindingFlags.Public))
            {
                ParameterInfo[] ps = m.GetParameters();
                if (m.Name != name || m.IsGenericMethod || ps.Length != first.Length + 1) continue;
                bool same = Holds(ps[^1].ParameterType);
                for (int i = 0; i < first.Length; i++) same &= ps[i].ParameterType == first[i];
                if (same && (found == null || ps[^1].ParameterType.IsArray)) found = m;
            }
            return found ?? throw new MissingMemberException("GUILayout." + name);
        }
        static P Need<P>(P member, string name) where P : class => member ?? throw new MissingMemberException(name);
        object Color(float r, float g, float b, float a) => Activator.CreateInstance(color, r, g, b, a);

        _button = Laid("Button", typeof(string));
        _label = Laid("Label", typeof(string));
        _beginRow = Laid("BeginHorizontal");
        _endRow = Need(layout.GetMethod("EndHorizontal", Type.EmptyTypes), "EndHorizontal");
        _beginScroll = Laid("BeginScrollView", vector);
        _endScroll = Need(layout.GetMethod("EndScrollView", Type.EmptyTypes), "EndScrollView");
        _width = Need(layout.GetMethod("Width", new[] { typeof(float) }), "Width");
        _height = Need(layout.GetMethod("Height", new[] { typeof(float) }), "Height");
        _labelAt = Need(gui.GetMethod("Label", new[] { rect, typeof(string), _style }), "GUI.Label");
        _texture = Need(gui.GetMethod("DrawTexture", new[] { rect, T("Texture", "CoreModule") }), "DrawTexture");
        _background = Need(gui.GetProperty("backgroundColor"), "backgroundColor");
        _color = Need(gui.GetProperty("color"), "color");
        _skin = Need(gui.GetProperty("skin"), "skin");
        _skinLabel = Need(T("GUISkin", "IMGUIModule").GetProperty("label"), "GUISkin.label");
        _white = Need(T("Texture2D", "CoreModule").GetProperty("whiteTexture"), "whiteTexture");
        _screenW = Need(screen.GetProperty("width"), "Screen.width");
        _screenH = Need(screen.GetProperty("height"), "Screen.height");
        _rect = Need(rect.GetConstructor(new[] { typeof(float), typeof(float), typeof(float), typeof(float) }), "Rect");
        _copyStyle = Need(_style.GetConstructor(new[] { _style }), "GUIStyle");
        foreach (string name in new[] { "alignment", "fontSize", "wordWrap", "font" }) Need(_style.GetProperty(name), "GUIStyle." + name);
        _emptyScroll = Activator.CreateInstance(vector);

        (Grey, Green, Blue) = (Color(0.45f, 0.45f, 0.5f, 1), Color(0.2f, 0.65f, 0.3f, 1), Color(0.06f, 0.56f, 0.8f, 1));
        (_shade, _gold, _plain, _dim) = (Color(0, 0, 0, 0.8f), Color(0.98f, 0.8f, 0.08f, 1), Color(1, 1, 1, 1), Color(0.75f, 0.75f, 0.75f, 1));

        Type theme = Assembly.Load("BonkQoL.Core").GetType("BonkQoL.Core.UI.BonkTheme");
        _build = theme?.GetMethod("EnsureBuilt", Type.EmptyTypes);
        _themeSkin = theme?.GetProperty("Skin");
        _font = theme?.GetProperty("HudFont");
    }

    static bool Holds(Type list) => list == _option.MakeArrayType() || list.IsGenericType && list.GetGenericArguments()[0] == _option;

    static object Options(MethodInfo m, params object[] options)
    {
        Type list = m.GetParameters()[^1].ParameterType;
        Array a = Array.CreateInstance(_option, options.Length);
        for (int i = 0; i < options.Length; i++) a.SetValue(options[i], i);
        return list.IsArray ? a : options.Length == 0 ? null : Activator.CreateInstance(list, a);
    }

    static object Width(float w) => _width.Invoke(null, new object[] { w });
    static object Tall => _height.Invoke(null, new object[] { 26f });

    public static object Background { get => _background.GetValue(null); set => _background.SetValue(null, value); }

    public static bool Button(string text, float width = 0)
    {
        var pressed = (bool)_button.Invoke(null, new[] { text, width > 0 ? Options(_button, Width(width), Tall) : Options(_button, Tall) });
        Nav.Option(null, 0, 0, 0);
        return pressed;
    }

    public static void Label(string text, float width = 0) =>
        _label.Invoke(null, new[] { text, width > 0 ? Options(_label, Width(width)) : Options(_label) });

    static int _openRows, _openScrolls;

    public static void BeginRow() { _beginRow.Invoke(null, new[] { Options(_beginRow) }); _openRows++; }
    public static void EndRow() { _openRows--; _endRow.Invoke(null, null); }

    /// <summary>Ends whatever a failed drawing left open, since Unity needs every start to have an end.</summary>
    public static void CloseOpen()
    {
        try
        {
            while (_openRows > 0) EndRow();
            while (_openScrolls > 0) EndScroll();
        }
        catch (Exception e) { Plugin.Warn("the Map tab's layout couldn't be closed: " + e.Message); }
    }

    public static object BeginScroll(object at)
    {
        object now = _beginScroll.Invoke(null, new[] { at ?? _emptyScroll, Options(_beginScroll) });
        _openScrolls++;
        return Nav.BeginScroll(now);
    }
    public static void EndScroll() { _openScrolls--; _endScroll.Invoke(null, null); Nav.EndScroll(); }

    static object Style(int size)
    {
        object style = _copyStyle.Invoke(new[] { _skinLabel.GetValue(_skin.GetValue(null)) });
        void Set(string name, object value) => _style.GetProperty(name).SetValue(style, value);
        Set("alignment", Enum.ToObject(_style.GetProperty("alignment").PropertyType, 4)); // middle
        Set("wordWrap", true);
        if (_font?.GetValue(null) is object font) Set("font", font);
        Set("fontSize", size);
        return style;
    }

    static float _madeFor;

    /// <summary>A box near the top of the screen.</summary>
    public static void Message(string title, string line1, string line2, string bonus, bool good)
    {
        float sw = (int)_screenW.GetValue(null), sh = (int)_screenH.GetValue(null), unit = sh / 800f;
        object skin = _skin.GetValue(null), color = _color.GetValue(null);
        try
        {
            _build?.Invoke(null, null);
            if (_themeSkin?.GetValue(null) is object themed) _skin.SetValue(null, themed);
            if (_title == null || _madeFor != sh)
            {
                (_title, _text) = (Style((int)(32 * unit)), Style((int)(20 * unit)));
                _madeFor = sh;
            }
            float w = Math.Min(760 * unit, sw - 20), h = (bonus == null ? 150 : 186) * unit, x = (sw - w) / 2, y = sh * 0.15f, edge = 3 * unit;
            object R(float rx, float ry, float rw, float rh) => _rect.Invoke(new object[] { rx, ry, rw, rh });
            void Fill(object c, float rx, float ry, float rw, float rh)
            {
                _color.SetValue(null, c);
                _texture.Invoke(null, new[] { R(rx, ry, rw, rh), _white.GetValue(null) });
            }
            void Write(object c, string text, object style, float ry, float rh)
            {
                _color.SetValue(null, c);
                _labelAt.Invoke(null, new[] { R(x + 12, ry, w - 24, rh), text, style });
            }
            object accent = good || bonus != null ? _gold : _dim;
            Fill(_shade, x, y, w, h);
            Fill(accent, x, y, w, edge);
            Fill(accent, x, y + h - edge, w, edge);
            Fill(accent, x, y, edge, h);
            Fill(accent, x + w - edge, y, edge, h);
            Write(accent, title, _title, y + 8 * unit, 42 * unit);
            Write(_plain, line1, _text, y + 52 * unit, 36 * unit);
            if (bonus != null) Write(_gold, bonus, _text, y + 88 * unit, 36 * unit);
            Write(_plain, line2, _text, y + (bonus == null ? 90 : 126) * unit, 52 * unit);
        }
        finally { _skin.SetValue(null, skin); _color.SetValue(null, color); }
    }
}
