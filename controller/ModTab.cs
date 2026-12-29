using System;
using System.Reflection;

namespace BonkQoLController;

/// <summary>A tab in BonkQoL's menu. It stands in for BonkQoL's own tab type, which isn't available when this is built.</summary>
/// <remarks>Members here must not share a name with BonkQoL's tab type (TabId, Title, Order...), or the two call each other forever.</remarks>
public abstract class ModTab : DispatchProxy
{
    protected abstract string Id { get; }
    protected abstract string Caption { get; }
    protected abstract int Place { get; }
    protected abstract void Draw();
    protected virtual void Opened() { }

    internal static void Register<T>() where T : ModTab
    {
        Assembly core = Assembly.Load("BonkQoL.Core");
        Type tab = core.GetType("BonkQoL.Core.Api.IModMenuTab", true);
        object made = typeof(DispatchProxy).GetMethod("Create", 2, Type.EmptyTypes).MakeGenericMethod(tab, typeof(T)).Invoke(null, null);
        core.GetType("BonkQoL.Core.UI.ModMenuRegistry", true).GetMethod("RegisterTab").Invoke(null, new[] { made });
    }

    protected override object Invoke(MethodInfo method, object[] args)
    {
        switch (method.Name)
        {
            case "get_TabId": return Id;
            case "get_Title": return Caption;
            case "get_Order": return Place;
            case "OnMenuOpened": Opened(); return null;
            case "DrawTab": DrawSafely(); return null;
            default: return null;
        }
    }

    // Unity draws in two passes that must match, so changes wait until the end of a pass.
    static Action _change;
    protected static void Later(bool pressed, Action change) { if (pressed) _change = change; }

    string _broken;

    /// <summary>Keeps a problem in this tab from breaking the rest of the menu.</summary>
    void DrawSafely()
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
            Plugin.Warn($"the {Caption} tab stopped: " + e);
            Gui.CloseOpen();
        }
        finally { if (back != null) Gui.Background = back; }

        try { _change?.Invoke(); }
        catch (Exception e) { Plugin.Warn($"a {Caption} tab change didn't work: " + e); }
    }

    protected static void Toggle(bool on, string text, Action change)
    {
        Gui.BeginRow();
        Gui.Background = on ? Gui.Green : Gui.Grey;
        Later(Gui.Button(on ? "ON" : "OFF", 64), change);
        Gui.Label(text);
        Gui.EndRow();
    }

    protected static void Pick(string text, bool chosen, Action change)
    {
        Gui.Background = chosen ? Gui.Blue : Gui.Grey;
        Later(Gui.Button(text), change);
    }
}
