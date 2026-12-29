using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace BonkQoLController;

/// <summary>Counts what's on each new stage 1 and shows a message saying whether it's a good map. Changes nothing in the game.</summary>
static class MapAlert
{
    static readonly MapWatch Watch = new();
    static readonly ConfigEntry<int>[] Preset = new ConfigEntry<int>[2];
    static readonly ConfigEntry<int>[,] Custom = new ConfigEntry<int>[2, MapRule.Fields];
    static readonly ConfigEntry<bool>[] Either = new ConfigEntry<bool>[2];
    public static ConfigEntry<bool> On, ShowMisses, LegendaryShady, LegendaryMicrowaves, GoldenShrines;
    static ConfigEntry<float> _seconds;

    static bool _ready, _failed;
    static string _why;
    static double _now, _until = -1;
    static bool _hostOn;

    // The message being shown, and the last map counted
    static string _title, _line1, _line2, _bonus;
    static bool _good;
    public static MapCounts Last;
    public static bool HasLast, LastGraveyard;
    public static int Seen, Good;

    public static string LegendaryProblem => Game.NoRarity;
    public static string Problem => _failed ? "Can't read maps in this game version: " + _why : null;

    public static void Install(ConfigFile config, Harmony harmony, Menu menu)
    {
        On = config.Bind("MapAlert", "On", true, "Show a message about each new stage 1 map.");
        ShowMisses = config.Bind("MapAlert", "ShowMisses", true, "Also show a message when the map isn't a good one, with what it lacks.");
        LegendaryShady = config.Bind("MapAlert", "LegendaryShadyGuy", true, "Say when a map has a Legendary Shady Guy, even if it isn't a good map.");
        LegendaryMicrowaves = config.Bind("MapAlert", "LegendaryMicrowave", true, "Say when a map has a Legendary microwave, even if it isn't a good map.");
        GoldenShrines = config.Bind("MapAlert", "GoldenChargeShrine", true, "Say when a map has a golden Charge Shrine, even if it isn't a good map.");
        _seconds = config.Bind("MapAlert", "Seconds", 8f, "How long the message stays up.");
        for (int g = 0; g < 2; g++)
        {
            string section = g == 1 ? "MapAlert.Graveyard" : "MapAlert.ForestAndDesert";
            Preset[g] = config.Bind(section, "Preset", MapPresets.Suggested, "0 Casual, 1 Suggested, 2 Great, 3 Dream, 4 Custom (the numbers below).");
            MapRule start = MapPresets.Rule(g == 1, MapPresets.Suggested);
            for (int i = 0; i < MapRule.Fields; i++)
                Custom[g, i] = config.Bind(section, "Custom" + MapRule.Names[i].Replace(" ", "").Replace("+", "And"), start[i], $"Least {MapRule.Names[i]} for Custom. 0 means it doesn't matter.");
            Either[g] = config.Bind(section, "CustomEitherMoaiRule", start.Either, "For Custom: enough Moai, or enough Moai + Shady together, will do.");
        }
        try
        {
            Gui.Init();
            if (menu.DrawAll == null) throw new MissingMemberException("BonkQoL's drawing method not found");
            harmony.Patch(menu.DrawAll, postfix: Plugin.Hook(typeof(MapAlert), nameof(DrawMessage)));
            ModTab.Register<MapTab>();
            ModTab.Register<RunsTab>();
            _ready = true;
        }
        catch (Exception e) { Plugin.Warn("no map alert: " + e); }
    }

    // ---- Settings ----

    static int G(bool graveyard) => graveyard ? 1 : 0;

    public static int PresetOf(bool graveyard) => Math.Clamp(Preset[G(graveyard)].Value, 0, MapPresets.Custom);
    public static void Choose(bool graveyard, int preset) => Preset[G(graveyard)].Value = preset;

    public static MapRule RuleOf(bool graveyard)
    {
        int g = G(graveyard), preset = PresetOf(graveyard);
        if (preset != MapPresets.Custom) return MapPresets.Rule(graveyard, preset);
        var rule = new MapRule { Either = Either[g].Value };
        for (int i = 0; i < MapRule.Fields; i++) rule[i] = Math.Clamp(Custom[g, i].Value, 0, MapRule.Most);
        return rule;
    }

    /// <summary>Changing any number starts from what's chosen now and makes it Custom.</summary>
    public static void Save(bool graveyard, MapRule rule)
    {
        int g = G(graveyard);
        for (int i = 0; i < MapRule.Fields; i++) Custom[g, i].Value = Math.Clamp(rule[i], 0, MapRule.Most);
        Either[g].Value = rule.Either;
        Choose(graveyard, MapPresets.Custom);
    }

    // ---- Once per game frame ----

    public static void Frame(double now, Menu menu)
    {
        if (!_ready) return;
        _now = now;
        if (!_failed)
            try
            {
                Game.Init();
                if (Game.Building) _until = -1; // the last map's message is out of date
                if (Watch.Ready(now, Game.Building, Game.Seed, Game.OnStageOne, Game.Count, out MapCounts counts)) NewMap(counts);
            }
            catch (Exception e)
            {
                _failed = true;
                _why = (e.InnerException ?? e).Message;
                Plugin.Warn("the map alert stopped: " + e);
            }

        // BonkQoL's drawing is switched off while its menu is closed, so switch it on for as long as a message shows.
        bool showing = now < _until || Plugin.LegendWanted;
        if (menu.MenuOpen) _hostOn = false;
        else if (showing) { menu.SetDrawing(true); _hostOn = true; }
        else if (_hostOn) { menu.SetDrawing(false); _hostOn = false; }
    }

    /// <summary>The Legendary finds on a map, going by which ones are switched on.</summary>
    public static string Bonus(MapCounts counts) => counts.Legendary(LegendaryShady.Value, LegendaryMicrowaves.Value, GoldenShrines.Value);

    static void NewMap(MapCounts counts)
    {
        Game.CountLegendary(ref counts);
        (Last, LastGraveyard, HasLast) = (counts, Game.Graveyard, true);
        List<string> missing = RuleOf(LastGraveyard).Missing(counts);
        Seen++;
        if (missing.Count == 0) Good++;
        Plugin.Info($"new map (type {Game.MapType}): {counts.Text(LastGraveyard)}. " + (missing.Count == 0 ? "Good map." : "Needs " + string.Join(", ", missing) + ".")
            + $" Legendary: {counts.LegendaryShady} Shady, {counts.LegendaryMicrowaves} microwave, {counts.GoldenShrines} golden Charge Shrine.");
        if (On.Value && (missing.Count == 0 || ShowMisses.Value || Bonus(counts) != null)) Show(counts, LastGraveyard, missing);
    }

    static void Show(MapCounts counts, bool graveyard, List<string> missing)
    {
        _good = missing.Count == 0;
        _bonus = Bonus(counts);
        _title = _good ? "GOOD MAP" : _bonus != null ? "LEGENDARY FOUND" : "Not a good map";
        _line1 = counts.Text(graveyard);
        _line2 = _good ? "Matches your " + MapPresets.Names[PresetOf(graveyard)] + " setting" : "Needs " + string.Join(", ", missing);
        _until = _now + Math.Clamp(_seconds.Value, 1f, 60f);
    }

    /// <summary>Shows what a good map would say, to check that messages work.</summary>
    public static void Example(bool graveyard)
    {
        MapRule r = RuleOf(graveyard);
        var c = new MapCounts { Bald = r.Bald, Moai = r.Moai, Shady = Math.Max(r.Shady, r.Together - r.Moai), Microwaves = r.Microwaves, Curses = r.Curses, LegendaryShady = 1, LegendaryMicrowaves = 1, GoldenShrines = 1 };
        Show(c, graveyard, r.Missing(c));
        _title = "GOOD MAP (example)";
    }

    static bool _drawFailed;

    static void DrawMessage()
    {
        if (!Plugin.BlockGame && Plugin.LegendWanted && Unity.IsRepaint) Plugin.DrawLegend();
        if (_drawFailed || _now >= _until || Plugin.BlockGame) return;
        try { if (Unity.IsRepaint) Gui.Message(_title, _line1, _line2, _bonus, _good); }
        catch (Exception e) { _drawFailed = true; Plugin.Warn("map messages can't be drawn: " + e); }
    }

    /// <summary>The game's own state and its own count of shrines.</summary>
    static class Game
    {
        const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static bool _init;
        static Func<bool> _building, _inMenu;
        static Func<int> _seed, _index;
        static MemberInfo _map, _mapType, _counts, _total;
        static MethodInfo _find;

        public static void Init()
        {
            if (_init) return;
            Type controller = Find("MapController"), generation = Find("MapGenerationController");
            _building = Getter<bool>(generation, "isGenerating");
            _seed = Getter<int>(generation, "mapSeed");
            _index = Getter<int>(controller, "index");
            _inMenu = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), controller.GetMethod("IsMainMenu", Statics) ?? throw new MissingMemberException("IsMainMenu"));
            _map = Unity.Member(controller, "currentMap");
            _mapType = Unity.Member(Unity.TypeOf(_map), "eMap");
            _counts = Unity.Member(Find("InteractablesStatus"), "interactablesByName");
            Type list = Unity.TypeOf(_counts);
            _find = list.GetMethod("TryGetValue") ?? throw new MissingMemberException("TryGetValue");
            _total = Unity.Member(list.GetGenericArguments()[1], "numTotal");
            _init = true;
        }

        public static string NoRarity;

        /// <summary>
        /// The shrine counter doesn't know rarity, so look at the Shady Guys, microwaves and Charge Shrines themselves. Once per map, because
        /// searching is slow. Optional: if it fails, only the Legendary alerts are lost.
        /// </summary>
        public static void CountLegendary(ref MapCounts c)
        {
            if (NoRarity != null) return;
            try
            {
                c.LegendaryShady = Special("InteractableShadyGuy", "rarity", "Legendary");
                c.LegendaryMicrowaves = Special("InteractableMicrowave", "rarity", "Legendary");
                c.GoldenShrines = Special("ChargeShrine", "isGolden", "True");
            }
            catch (Exception e)
            {
                NoRarity = (e.InnerException ?? e).Message;
                Plugin.Warn("no Legendary alerts: " + e);
            }
        }

        static int Special(string kind, string member, string wanted)
        {
            Type type = Find(kind);
            MemberInfo mark = Unity.Member(type, member);
            MethodInfo search = null;
            foreach (MethodInfo m in Type.GetType("UnityEngine.Object, UnityEngine.CoreModule", true).GetMethods(BindingFlags.Static | BindingFlags.Public))
                if (m.Name == "FindObjectsOfType" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0) search = m;
            if (search == null) throw new MissingMemberException("FindObjectsOfType");
            int count = 0;
            if (search.MakeGenericMethod(type).Invoke(null, null) is IEnumerable found)
                foreach (object x in found)
                    if (x != null && Unity.Get(mark, x).ToString() == wanted) count++;
            return count;
        }

        static Type Find(string name)
        {
            Assembly game = Assembly.Load("Assembly-CSharp");
            Type t = game.GetType("Assets.Scripts.Managers." + name) ?? game.GetType(name);
            if (t != null) return t;
            foreach (Type x in AccessTools.GetTypesFromAssembly(game)) if (x.Name == name) return x;
            throw new TypeLoadException(name + " not found");
        }

        /// <summary>A fast way to read a static value every frame.</summary>
        static Func<T> Getter<T>(Type type, string name)
        {
            MemberInfo m = Unity.Member(type, name);
            if (m is PropertyInfo p) return (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), p.GetMethod);
            return () => (T)Unity.Get(m, null);
        }

        public static bool Building => _building();
        public static int Seed => _seed();
        public static bool OnStageOne => _index() == 0 && !_inMenu() && Unity.Get(_map, null) != null;
        public static int MapType => Unity.Get(_map, null) is object map ? Convert.ToInt32(Unity.Get(_mapType, map)) : -1;
        public static bool Graveyard => MapType == 8;

        public static MapCounts Count()
        {
            object list = Unity.Get(_counts, null);
            int Total(string name)
            {
                if (list == null) return 0;
                var args = new object[] { name, null };
                return (bool)_find.Invoke(list, args) && args[1] != null ? (int)Unity.Get(_total, args[1]) : 0;
            }
            return new MapCounts
            {
                Moai = Total("Moais"), Shady = Total("Shady Guy"), Microwaves = Total("Microwaves"), Curses = Total("Boss Curses"), Bald = Total("Bald Heads"),
            };
        }
    }
}
