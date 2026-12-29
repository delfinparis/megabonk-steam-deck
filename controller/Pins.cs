using System;
using System.Collections.Generic;
using Assets.Scripts.Camera;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Managers;
using Assets.Scripts.Actors.Player;
using BepInEx.Configuration;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BonkQoLController;

/// <summary>
/// Clearer map icons, your own pins, and arrows to things you've found. Icons are added on top of the game's own, which
/// are only hidden, so switching this off puts them back.
/// </summary>
static class Pins
{
    public static ConfigEntry<bool> Icons, Legend, KeepSpecial, KeepPortals, RevealPortals;
    public static ConfigEntry<int> Button;

    const float FoundAt = 45, SamePin = 12, IconSize = 20;
    const double ScanEvery = 3, LookEvery = 0.25;
    const int IconLayer = 14; // what the map cameras show

    /// <summary>One of our icons, on top of the game's.</summary>
    sealed class Mark { public GameObject Go; public Renderer Covered; public MinimapIcon Turner; }

    /// <summary>Something that gets an arrow on the minimap once you've been near it.</summary>
    sealed class Target
    {
        public BaseInteractable Thing;
        public GameObject Anchor; // the arrow points at this, not at the thing, which the game can delete
        public Color Color;
        public bool Portal;
        public Func<bool> Done;
    }

    static readonly HashSet<int> Handled = new();
    static readonly List<Mark> Marks = new();
    static readonly List<Target> Targets = new();
    static readonly List<GameObject> Own = new();
    static readonly TapWatch Tap = new();
    static readonly Dictionary<(IconKind, int), Texture2D> Textures = new();
    static readonly Dictionary<(IconKind, int), Material> Materials = new();
    static Mesh _quad;
    static Material _template;
    static MinimapCamera _camera;
    static FullMap _fullMap;
    static double _nextScan, _nextLook;
    static float _turned = float.NaN;
    static bool _ready, _failed, _shown, _logged;

    public static bool MapOpen { get; private set; }
    public static bool WantsDrawing => _ready && !_failed && MapOpen && Legend.Value && Icons.Value;
    public static string Problem { get; private set; }

    public static void Install(ConfigFile config, Harmony harmony)
    {
        const string s = "MapPins";
        Icons = config.Bind(s, "Icons", true, "Show a different icon for each kind of thing on the map.");
        Legend = config.Bind(s, "Legend", true, "List what the icons mean while the full map is open.");
        KeepSpecial = config.Bind(s, "KeepLegendary", true, "Keep an arrow to a Legendary Shady Guy, Legendary microwave or golden Charge Shrine once you've been near it.");
        KeepPortals = config.Bind(s, "KeepPortals", true, "Keep an arrow to a boss or stage portal once you've been near it, on every tier.");
        RevealPortals = config.Bind(s, "RevealPortals", false, "Show the boss portal before you've found it. Blocks score uploads for the run.");
        Button = config.Bind(s, "PinButton", 1, "Drops or picks up your own pin: " + string.Join(", ", Array.ConvertAll(TapWatch.Names, n => $"{Array.IndexOf(TapWatch.Names, n)} {n}")) + ".");
        try
        {
            harmony.Patch(AccessTools.Method(typeof(Assets.Scripts.UI.InGame.FullMap.FullMapUi), "OnEnable"), postfix: Plugin.Hook(typeof(Pins), nameof(Opened)));
            harmony.Patch(AccessTools.Method(typeof(Assets.Scripts.UI.InGame.FullMap.FullMapUi), "OnDisable"), postfix: Plugin.Hook(typeof(Pins), nameof(Closed)));
        }
        catch (Exception e) { Plugin.Warn("the map's icon list is off: " + e.Message); }
        _ready = true;
    }

    static void Opened() => MapOpen = true;
    static void Closed() => MapOpen = false;

    // ---- Once per game frame ----

    public static void Frame(double now, Btn pressed)
    {
        if (!_ready || _failed) return;
        try { Step(now, pressed); }
        catch (Exception e)
        {
            _failed = true;
            Problem = (e.InnerException ?? e).Message;
            Plugin.Warn("map pins stopped: " + e);
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Step(double now, Btn pressed)
    {
        MyPlayer player = MyPlayer.Instance;
        bool playing = player != null && !MapGenerationController.isGenerating && !MapController.IsMainMenu();
        if (!playing)
        {
            Forget();
            _nextScan = now + 1; // let the new map finish setting itself up
            Tap.Tapped(now, pressed, Button.Value, true);
            return;
        }
        if (_camera == null) _camera = player.minimapCameraScript;
        if (_camera == null) return;

        Vector3 at = player.transform.position;
        if (Tap.Tapped(now, pressed, Button.Value, Plugin.BlockGame)) DropOrTake(at);
        if (now >= _nextScan) { _nextScan = now + ScanEvery; Scan(); }
        if (now >= _nextLook) { _nextLook = now + LookEvery; Look(at); }
        Show();
        Turn();
    }

    /// <summary>The map is gone, and everything on it with it.</summary>
    static void Forget()
    {
        if (Handled.Count + Marks.Count + Targets.Count + Own.Count == 0) return;
        Handled.Clear(); Marks.Clear(); Targets.Clear(); Own.Clear();
        _camera = null;
        _fullMap = null;
        _turned = float.NaN;
        MapOpen = false;
    }

    /// <summary>Looks for things that are new on the map.</summary>
    static void Scan()
    {
        foreach (BaseInteractable x in Object.FindObjectsOfType<BaseInteractable>())
        {
            if (x == null || !Handled.Add(x.GetInstanceID())) continue;
            if (x.TryCast<InteractableShadyGuy>() is { } guy)
            {
                Icon(guy.hideAfterPurchase is { Length: > 0 } hidden ? hidden[0] : null, x, IconKind.Shady, (int)guy.rarity);
                if (guy.rarity == EItemRarity.Legendary) Special(x, () => guy.done);
            }
            else if (x.TryCast<InteractableMicrowave>() is { } microwave)
            {
                Icon(microwave.minimapIcon, x, IconKind.Microwave, (int)microwave.rarity);
                if (microwave.rarity == EItemRarity.Legendary) Special(x, () => microwave.usesLeft <= 0);
            }
            else if (x.TryCast<ChargeShrine>() is { } charge)
            {
                Icon(charge.minimapIcon, x, IconKind.Charge, charge.isGolden ? 3 : 0);
                if (charge.isGolden) Special(x, () => charge.completed);
            }
            else if (x.TryCast<InteractableShrineMoai>() is { } moai) Icon(moai.minimapIcon, x, IconKind.Moai);
            else if (x.TryCast<InteractableShrineCursed>() is { } curse) Icon(curse.minimapIcon, x, IconKind.Curse);
            else if (x.TryCast<InteractableShrineMagnet>() is { } magnet) Icon(magnet.minimapIcon, x, IconKind.Magnet);
            else if (x.TryCast<InteractableShrineChallenge>() is { } challenge) Icon(challenge.minimapIcon, x, IconKind.Challenge);
            else if (x.TryCast<InteractableShrineGreed>() is { } greed) Icon(greed.minimapIcon, x, IconKind.Greed);
            else if (x.TryCast<InteractableShrineBalance>() is { } balance) Icon(balance.minimapIcon, x, IconKind.Bald);
            else if (x.TryCast<InteractableBossSpawner>() is { } boss) Portal(x, _camera.bossColor, () => boss.numBossesDefeated > 0 || boss.bossEnemies != null && boss.bossEnemies.Count > 0);
            else if (x.TryCast<InteractableBossSpawnerFinal>() is { } final) Portal(x, _camera.bossColor, () => final.done);
            else if (x.TryCast<InteractablePortal>() is { } next) Portal(x, _camera.portalColor, () => next.done);
            else if (x.TryCast<InteractablePortalFinal>() is { } last) Portal(x, _camera.portalColor, () => last.done);
        }
    }

    static void Special(BaseInteractable thing, Func<bool> done) => Targets.Add(new Target { Thing = thing, Color = Rgb(IconArt.RarityColors[3]), Done = done });
    static void Portal(BaseInteractable thing, Color color, Func<bool> done) => Targets.Add(new Target { Thing = thing, Color = color, Done = done, Portal = true });

    // ---- Arrows ----

    /// <summary>Adds arrows for things you've come near, and takes them away once they're used.</summary>
    static void Look(Vector3 at)
    {
        for (int i = Targets.Count - 1; i >= 0; i--)
        {
            Target t = Targets[i];
            if (t.Thing == null || !t.Thing.gameObject.activeInHierarchy || t.Done())
            {
                RemoveAnchor(t);
                Targets.RemoveAt(i);
                continue;
            }
            Transform place = t.Thing.transform;
            bool wanted = t.Portal ? KeepPortals.Value || RevealPortals.Value : KeepSpecial.Value;
            // The game has its own arrow for some portals. Don't add a second.
            if (!wanted || t.Portal && _camera.arrowDict.ContainsKey(place)) { RemoveAnchor(t); continue; }
            if (t.Anchor != null) continue;
            bool near = (place.position - at).sqrMagnitude < FoundAt * FoundAt;
            bool reveal = t.Portal && RevealPortals.Value;
            if (!near && !reveal) continue;
            if (!near) BlockScores();
            t.Anchor = new GameObject("BonkQoLArrow");
            t.Anchor.transform.position = place.position;
            _camera.AddArrow(t.Anchor.transform, t.Color);
        }
    }

    static void RemoveAnchor(Target t)
    {
        if (t.Anchor == null) return;
        _camera.RemoveArrow(t.Anchor.transform);
        Object.Destroy(t.Anchor);
        t.Anchor = null;
    }

    /// <summary>Showing something you haven't found is an advantage, so tell BonkQoL not to upload this run.</summary>
    static void BlockScores()
    {
        Type guard = Type.GetType("BonkQoL.Core.Api.LeaderboardGuardState, BonkQoL.Core", true);
        guard.GetMethod("MarkRunTainted").Invoke(null, new object[] { "Boss portal shown before it was found" });
    }

    // ---- Your own pins ----

    static void DropOrTake(Vector3 at)
    {
        for (int i = Own.Count - 1; i >= 0; i--)
        {
            if (Own[i] == null) { Own.RemoveAt(i); continue; }
            Vector3 gap = Own[i].transform.position - at;
            gap.y = 0;
            if (gap.sqrMagnitude > SamePin * SamePin) continue;
            _camera.RemoveArrow(Own[i].transform);
            Object.Destroy(Own[i]);
            Own.RemoveAt(i);
            return;
        }
        FindTemplate();
        var pin = new GameObject("BonkQoLPin");
        pin.transform.position = at + new Vector3(0, 6, 0);
        if (_template != null) Marks.Add(new Mark { Go = Quad(pin.transform, IconKind.Pin, 0, IconSize, IconLayer) });
        Own.Add(pin);
        _turned = float.NaN;
        _camera.AddArrow(pin.transform, Rgb(IconArt.ColorOf(IconKind.Pin, 0)));
    }

    public static int OwnCount => Own.Count;

    public static void ClearOwn()
    {
        foreach (GameObject pin in Own)
            if (pin != null) { if (_camera != null) _camera.RemoveArrow(pin.transform); Object.Destroy(pin); }
        Own.Clear();
    }

    // ---- Icons ----

    static void Icon(GameObject icon, BaseInteractable owner, IconKind kind, int rarity = 0)
    {
        // Only ever cover something on the map's own layer, never part of the thing itself.
        Renderer old = icon != null ? OnMap(icon) : null;
        if (old == null) old = OnMap(owner.gameObject);
        if (old == null) { if (NoIcon.Add(kind)) Plugin.Info($"no map icon found for {kind}, so it keeps the game's."); return; }
        if (_template == null) UseTemplate(old);
        if (_template == null) return;
        Vector3 size = old.bounds.size;
        GameObject go = Quad(old.transform, kind, rarity, Mathf.Clamp(Mathf.Max(size.x, size.z), 16, 26), old.gameObject.layer);
        go.SetActive(false); // Show() turns it on
        Marks.Add(new Mark { Go = go, Covered = old, Turner = old.GetComponent<MinimapIcon>() });
        _shown = false;
    }

    static readonly HashSet<IconKind> NoIcon = new();

    static Renderer OnMap(GameObject go)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.layer == IconLayer && r.gameObject.name != "BonkQoLIcon") return r;
        return null;
    }

    /// <summary>Icons copy one of the game's icon materials, because the map only shows some kinds.</summary>
    static void UseTemplate(Renderer from)
    {
        Material m = from.sharedMaterial;
        if (m == null || !m.HasProperty("_MainTex")) return;
        _template = new Material(m) { hideFlags = HideFlags.HideAndDontSave };
        if (!_logged) { _logged = true; Plugin.Info("map icons use " + m.shader.name + "."); }
    }

    static void FindTemplate()
    {
        if (_template != null) return;
        foreach (MinimapIcon icon in Object.FindObjectsOfType<MinimapIcon>())
        {
            if (icon.GetComponent<Renderer>() is { } r && r != null) UseTemplate(r);
            if (_template != null) return;
        }
        if (_template == null) Plugin.Warn("no map icon to copy, so your pins only get an arrow.");
    }

    static GameObject Quad(Transform parent, IconKind kind, int rarity, float size, int layer)
    {
        var go = new GameObject("BonkQoLIcon") { layer = layer };
        go.transform.SetParent(parent, false);
        go.transform.position = parent.position + new Vector3(0, 0.5f, 0);
        Vector3 scale = parent.lossyScale;
        float by = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        go.transform.localScale = Vector3.one * (size / Mathf.Max(by, 0.001f));
        go.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
        go.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(kind, rarity);
        return go;
    }

    static Mesh QuadMesh()
    {
        if (_quad != null) return _quad;
        _quad = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        _quad.vertices = new Il2CppStructArray<Vector3>(new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) });
        _quad.uv = new Il2CppStructArray<Vector2>(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
        _quad.triangles = new Il2CppStructArray<int>(new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 }); // seen from both sides
        _quad.RecalculateNormals();
        _quad.RecalculateBounds();
        return _quad;
    }

    static Material MaterialFor(IconKind kind, int rarity)
    {
        if (Materials.TryGetValue((kind, rarity), out Material m) && m != null) return m;
        m = new Material(_template) { hideFlags = HideFlags.HideAndDontSave, mainTexture = TextureFor(kind, rarity) };
        if (m.HasProperty("_Color")) m.color = Color.white;
        return Materials[(kind, rarity)] = m;
    }

    public static Texture2D TextureFor(IconKind kind, int rarity)
    {
        if (Textures.TryGetValue((kind, rarity), out Texture2D t) && t != null) return t;
        uint[] from = IconArt.Pixels(kind, rarity);
        var pixels = new Il2CppStructArray<Color32>(from.Length);
        for (int i = 0; i < from.Length; i++) pixels[i] = new Color32((byte)(from[i] >> 16), (byte)(from[i] >> 8), (byte)from[i], (byte)(from[i] >> 24));
        t = new Texture2D(IconArt.Size, IconArt.Size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
        t.SetPixels32(pixels);
        t.Apply();
        return Textures[(kind, rarity)] = t;
    }

    static Color Rgb(uint c) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, 1);

    /// <summary>Swaps between our icons and the game's.</summary>
    static void Show()
    {
        bool on = Icons.Value;
        if (_shown && on == _on) return;
        _shown = true;
        _on = on;
        _turned = float.NaN;
        for (int i = Marks.Count - 1; i >= 0; i--)
        {
            Mark m = Marks[i];
            if (m.Go == null) { Marks.RemoveAt(i); continue; }
            if (m.Covered == null) continue; // your own pins always show
            m.Go.SetActive(on);
            m.Covered.enabled = !on;
            if (m.Turner != null) m.Turner.enabled = !on; // or the game would turn ours too
        }
    }
    static bool _on;

    /// <summary>Keeps icons upright on whichever map is showing.</summary>
    static void Turn()
    {
        float y = _camera.minimapCamera.transform.eulerAngles.y;
        if (MapOpen)
        {
            if (_fullMap == null) _fullMap = Object.FindObjectOfType<FullMap>();
            if (_fullMap != null && _fullMap.mapCamera != null) y = _fullMap.mapCamera.transform.eulerAngles.y;
        }
        if (Mathf.Abs(y - _turned) < 0.5f) return;
        _turned = y;
        Quaternion q = Quaternion.Euler(90, y, 0);
        for (int i = Marks.Count - 1; i >= 0; i--)
        {
            if (Marks[i].Go == null) Marks.RemoveAt(i);
            else Marks[i].Go.transform.rotation = q;
        }
    }

    // ---- The list beside the full map ----

    static bool _legendFailed;

    public static void DrawLegend()
    {
        if (!WantsDrawing || _legendFailed) return;
        try
        {
            bool graveyard = MapController.currentMap != null && (int)MapController.currentMap.eMap == 8;
            var rows = new List<(object, string)>();
            foreach (IconKind kind in Enum.GetValues(typeof(IconKind)))
                if (kind != IconKind.Bald || graveyard) rows.Add((TextureFor(kind, 0), IconArt.Names[(int)kind]));
            rows.Add((TextureFor(IconKind.Shady, 3), "Gold: Legendary"));
            Gui.Legend(rows);
        }
        catch (Exception e) { _legendFailed = true; Plugin.Warn("the map's icon list can't be drawn: " + e); }
    }
}
