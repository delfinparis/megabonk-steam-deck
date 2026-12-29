using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace BonkQoLController;

public sealed class Named
{
    public string Name { get; set; }
    public double Amount { get; set; }
}

/// <summary>One finished run.</summary>
public sealed class RunRecord
{
    public DateTime When { get; set; }
    /// <summary>Won, Died or Left (restarted or quit).</summary>
    public string Result { get; set; } = "Left";
    public string Character { get; set; } = "?";
    public string Map { get; set; } = "?";
    public int Tier { get; set; }
    public int Stage { get; set; }
    public int Seconds { get; set; }
    public int Level { get; set; }
    public int Kills { get; set; }
    public int Gold { get; set; }
    public bool Starred { get; set; }
    public List<Named> Weapons { get; set; } = new();
    public List<Named> Tomes { get; set; } = new();
    public List<Named> Items { get; set; } = new();
    public List<Named> Damage { get; set; } = new();

    public string Clock => Seconds >= 3600 ? $"{Seconds / 3600}:{Seconds / 60 % 60:00}:{Seconds % 60:00}" : $"{Seconds / 60}:{Seconds % 60:00}";
    public string Title => $"{(Starred ? "* " : "")}{When:MMM d, HH:mm}  {Result}  {Character}, {Map} T{Tier}  {Clock}  {Kills:N0} kills";

    /// <summary>EnumNames like "GoldenShield" as words.</summary>
    public static string Words(string name)
    {
        var s = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) s.Append(' ');
            s.Append(name[i]);
        }
        return s.ToString();
    }

    public static string List(List<Named> list, string before) =>
        list.Count == 0 ? "none" : string.Join(", ", list.Select(n => $"{n.Name} {before}{Short(n.Amount)}"));

    public static string Short(double n) => n >= 1e9 ? $"{n / 1e9:0.0}B" : n >= 1e6 ? $"{n / 1e6:0.0}M" : n >= 1e4 ? $"{n / 1e3:0.0}K" : $"{n:0}";
}

/// <summary>
/// Works out when a run has ended. The game says so when you die or win. If you restart or quit it doesn't, so a copy
/// is kept every few seconds and the last one is used.
/// </summary>
public sealed class RunWatch
{
    const double Every = 5, Gone = 8;
    const int Shortest = 60; // don't fill the list with quick restarts

    RunRecord _last;
    bool _saved;
    float _time;
    double _nextCopy, _goneSince = -1;

    /// <summary>Returns a run to save, or null.</summary>
    public RunRecord Tick(double now, bool inRun, float time, bool over, Func<RunRecord> read)
    {
        if (!inRun)
        {
            // Loading the next stage can look like this for a moment.
            if (_goneSince < 0) _goneSince = now;
            return now - _goneSince < Gone ? null : Finish();
        }
        _goneSince = -1;
        RunRecord ended = null;
        if (time < _time - 1) ended = Finish(); // the clock went back: a new run
        _time = time;
        if (ended != null) return ended;
        if (_saved) return null;
        if (over)
        {
            RunRecord final = read();
            if (_last != null && final.Weapons.Count == 0) // already cleared away
                (final.Weapons, final.Tomes, final.Items) = (_last.Weapons, _last.Tomes, _last.Items);
            if (_last != null) { final.Level = Math.Max(final.Level, _last.Level); final.Kills = Math.Max(final.Kills, _last.Kills); }
            _saved = true;
            return final;
        }
        if (now >= _nextCopy) { _nextCopy = now + Every; _last = read(); }
        return null;
    }

    RunRecord Finish()
    {
        RunRecord run = _saved || _last == null || _last.Seconds < Shortest ? null : _last;
        if (run != null) run.Result = "Left";
        _last = null;
        _saved = false;
        _time = 0;
        _nextCopy = 0;
        return run;
    }
}

/// <summary>The saved runs, newest first, in a text file with one run per line.</summary>
public sealed class RunStore
{
    public const int Most = 200; // starred runs don't count

    readonly string _path;
    readonly List<string> _unread = new(); // lines this version can't read are kept as they are
    public readonly List<RunRecord> Runs = new();

    public RunStore(string path)
    {
        _path = path;
        if (!File.Exists(path)) return;
        foreach (string line in File.ReadAllLines(path))
        {
            if (line.Trim().Length == 0) continue;
            try { Runs.Add(JsonSerializer.Deserialize<RunRecord>(line)); }
            catch (JsonException) { _unread.Add(line); }
        }
        Runs.Sort((a, b) => b.When.CompareTo(a.When));
    }

    public void Add(RunRecord run)
    {
        Runs.Insert(0, run);
        int plain = 0;
        Runs.RemoveAll(r => !r.Starred && ++plain > Most);
        Save();
    }

    public void Remove(RunRecord run) { if (Runs.Remove(run)) Save(); }

    public void Save()
    {
        string next = _path + ".new";
        File.WriteAllLines(next, Runs.Select(r => JsonSerializer.Serialize(r)).Concat(_unread));
        File.Move(next, _path, true); // in one step, so a crash can't leave half a file
    }
}
