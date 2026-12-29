using System.Collections.Generic;

namespace BonkQoLController;

/// <summary>What a map has.</summary>
public struct MapCounts
{
    public int Moai, Shady, Microwaves, Curses, Bald;
    /// <summary>How many of the Shady Guys and microwaves are Legendary, and how many Charge Shrines are golden (Legendary upgrades only).</summary>
    public int LegendaryShady, LegendaryMicrowaves, GoldenShrines;

    public bool Any => Moai + Shady + Microwaves + Curses + Bald > 0;

    /// <summary>The Legendary finds the player wants to hear about, or null.</summary>
    public string Legendary(bool shady, bool microwaves, bool shrines)
    {
        var found = new List<string>();
        void Add(bool wanted, int n, string one) { if (wanted && n > 0) found.Add(n == 1 ? one : $"{n} {one}s"); }
        Add(shady, LegendaryShady, "Legendary Shady Guy");
        Add(microwaves, LegendaryMicrowaves, "Legendary microwave");
        Add(shrines, GoldenShrines, "golden Charge Shrine");
        return found.Count == 0 ? null : string.Join(", ", found);
    }

    public string Text(bool graveyard) =>
        (graveyard ? $"{Bald} Bald Heads, " : "") + $"{Moai} Moai, {Shady} Shady, {Microwaves} {(Microwaves == 1 ? "microwave" : "microwaves")}, {Curses} {(Curses == 1 ? "Boss Curse" : "Boss Curses")}";
}

/// <summary>The least a map needs to count as good. 0 means it doesn't matter.</summary>
public struct MapRule
{
    public const int Fields = 6, Most = 20;
    public static readonly string[] Names = { "Bald Heads", "Moai", "Shady Guys", "Moai + Shady together", "Microwaves", "Boss Curses" };

    public int Bald, Moai, Shady, Together, Microwaves, Curses;
    /// <summary>Enough Moai, or enough Moai and Shady Guys together, will do.</summary>
    public bool Either;

    public int this[int field]
    {
        get => field switch { 0 => Bald, 1 => Moai, 2 => Shady, 3 => Together, 4 => Microwaves, _ => Curses };
        set
        {
            switch (field)
            {
                case 0: Bald = value; break;
                case 1: Moai = value; break;
                case 2: Shady = value; break;
                case 3: Together = value; break;
                case 4: Microwaves = value; break;
                default: Curses = value; break;
            }
        }
    }

    static int Has(MapCounts c, int field) =>
        field switch { 0 => c.Bald, 1 => c.Moai, 2 => c.Shady, 3 => c.Moai + c.Shady, 4 => c.Microwaves, _ => c.Curses };

    static readonly string[] Short = { "Bald Heads", "Moai", "Shady", "Moai + Shady", "microwaves", "Boss Curses" };

    bool UsesEither => Either && Moai > 0 && Together > 0;

    /// <summary>What the map lacks, or nothing if it's a good one.</summary>
    public List<string> Missing(MapCounts c)
    {
        var missing = new List<string>();
        if (UsesEither && c.Moai < Moai && c.Moai + c.Shady < Together) missing.Add($"{Moai} Moai or {Together} Moai + Shady");
        for (int i = 0; i < Fields; i++)
            if (!(UsesEither && (i == 1 || i == 3)) && Has(c, i) < this[i]) missing.Add($"{this[i]} {Short[i]}");
        return missing;
    }

    /// <summary>The rule in words.</summary>
    public string Text()
    {
        var parts = new List<string>();
        for (int i = 0; i < Fields; i++)
        {
            if (this[i] == 0 || UsesEither && i == 3) continue;
            parts.Add(UsesEither && i == 1 ? $"{Moai}+ Moai (or {Together}+ Moai + Shady)" : $"{this[i]}+ {Short[i]}");
        }
        return parts.Count == 0 ? "anything, so every map counts as good" : string.Join(", ", parts);
    }
}

/// <summary>The ready-made rules. The research behind them is in docs/map-alert.md.</summary>
public static class MapPresets
{
    public const int Suggested = 1, Custom = 4;
    public static readonly string[] Names = { "Casual", "Suggested", "Great", "Dream", "Custom" };

    static readonly MapRule[] Forest =
    {
        new() { Together = 7 },
        new() { Microwaves = 2, Moai = 4, Together = 8, Either = true },
        new() { Microwaves = 2, Together = 8, Curses = 2 },
        new() { Microwaves = 2, Together = 9, Curses = 3 },
    };
    static readonly MapRule[] Graveyard = { new() { Bald = 6 }, new() { Bald = 7 }, new() { Bald = 9 }, new() { Bald = 10 } };
    static readonly int[] ForestOdds = { 3, 6, 23, 196 }, GraveyardOdds = { 3, 6, 30, 85 };

    public static MapRule Rule(bool graveyard, int preset) => (graveyard ? Graveyard : Forest)[preset];
    public static int OneIn(bool graveyard, int preset) => (graveyard ? GraveyardOdds : ForestOdds)[preset];
}

/// <summary>
/// Decides when a new stage 1 is finished and can be counted. The game can show the new map's number while it still
/// holds the old map's shrines, so this waits to see the map being built, then for the counts to stop changing.
/// </summary>
public sealed class MapWatch
{
    const double Settle = 1, NoBuildSeen = 4, GiveUp = 30;

    int? _seed;
    bool _waiting, _built;
    double _since, _stableSince;
    MapCounts _last;

    /// <summary>True once per new map. Counts are only asked for when needed.</summary>
    public bool Ready(double now, bool building, int seed, bool onStageOne, System.Func<MapCounts> count, out MapCounts counts)
    {
        counts = default;
        if (building || _seed != seed)
        {
            _seed = seed;
            _built = building || _waiting && _built;
            _waiting = true;
            _since = _stableSince = now;
            _last = default;
            return false;
        }
        if (!_waiting) return false;
        if (now - _since > GiveUp) { _waiting = _built = false; return false; }
        if (!onStageOne || !_built && now - _since < NoBuildSeen) return false;
        MapCounts c = count();
        if (!c.Any || !c.Equals(_last)) { _last = c; _stableSince = now; return false; }
        if (now - _stableSince < Settle) return false;
        _waiting = _built = false;
        counts = c;
        return true;
    }
}
