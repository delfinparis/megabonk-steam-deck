using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Scripts._Data.Tomes;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Managers;
using Assets.Scripts.Saves___Serialization.Progression.Stats;
using Assets.Scripts.Utility;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace BonkQoLController;

/// <summary>Saves each run when it ends. Only reads from the game.</summary>
static class RunHistory
{
    static readonly RunWatch Watch = new();
    static bool _ready, _failed, _over;
    public static ConfigEntry<bool> On;
    public static RunStore Store;
    public static string Problem { get; private set; }

    public static void Install(ConfigFile config, Harmony harmony)
    {
        On = config.Bind("RunHistory", "On", true, "Save each run when it ends.");
        try
        {
            Store = new RunStore(Path.Combine(Paths.ConfigPath, "bonkqol-run-history.txt"));
            harmony.Patch(AccessTools.Method(typeof(DeathScreen), "StartDeathScreen"), postfix: Plugin.Hook(typeof(RunHistory), nameof(Ended)));
            _ready = true;
        }
        catch (Exception e) { Fail(e); }
    }

    static void Ended() => _over = true;

    static void Fail(Exception e)
    {
        _failed = true;
        Problem = (e.InnerException ?? e).Message;
        Plugin.Warn("run history stopped: " + e);
    }

    public static void Frame(double now)
    {
        if (!_ready || _failed) return;
        try
        {
            bool inRun = !MapController.IsMainMenu() && MapController.HasPlayerInventory();
            GameManager game = GameManager.Instance;
            bool over = inRun && (_over || game != null && game.isGameOver);
            RunRecord run = Watch.Tick(now, inRun, MyTime.runTimer, over, Read);
            _over = false;
            if (run == null || !On.Value) return;
            Store.Add(run);
            Plugin.Info("run saved: " + run.Title);
        }
        catch (Exception e) { Fail(e); }
    }

    static RunRecord Read()
    {
        PlayerInventory inventory = MapController.inventory;
        var run = new RunRecord
        {
            When = DateTime.Now, Seconds = (int)MyTime.runTimer, Stage = MapController.GetStageIndex() + 1,
            Kills = RunStats.GetStat(EMyStat.kills), Gold = RunStats.GetStat(EMyStat.goldEarned),
        };
        if (MapController.currentMap != null) run.Map = MapController.currentMap.eMap.ToString();
        if (MapController.runConfig != null) run.Tier = MapController.runConfig.mapTierIndex + 1;
        UiManager ui = UiManager.Instance;
        run.Result = ui != null && ui.deathScreen != null && ui.deathScreen.tierVictory ? "Won" : "Died";
        if (inventory == null) return run;

        if (inventory.characterData != null) run.Character = RunRecord.Words(inventory.characterData.eCharacter.ToString());
        if (inventory.playerXp != null) run.Level = inventory.playerXp.level;
        if (inventory.weaponInventory is { weapons: not null } weapons)
            foreach (EWeapon e in Enum.GetValues(typeof(EWeapon)))
                if (weapons.weapons.ContainsKey(e)) run.Weapons.Add(new Named { Name = RunRecord.Words(e.ToString()), Amount = weapons.GetWeaponLevel(e) });
        if (inventory.tomeInventory is { } tomes)
            foreach (ETome e in Enum.GetValues(typeof(ETome)))
                if (tomes.HasTome(e)) run.Tomes.Add(new Named { Name = RunRecord.Words(e.ToString()), Amount = tomes.GetTomeLevel(e) });
        if (inventory.itemInventory is { items: not null } items)
            foreach (EItem e in Enum.GetValues(typeof(EItem)))
                if (items.items.ContainsKey(e)) run.Items.Add(new Named { Name = RunRecord.Words(e.ToString()), Amount = items.GetAmount(e) });
        run.Items.Sort((a, b) => b.Amount.CompareTo(a.Amount));
        ReadDamage(run);
        return run;
    }

    static bool _noDamage;

    static void ReadDamage(RunRecord run)
    {
        if (_noDamage || RunStats.damageSources == null) return;
        try
        {
            foreach (var pair in RunStats.damageSources)
                if (pair.Value != null && pair.Value.damage > 0) run.Damage.Add(new Named { Name = RunRecord.Words(pair.Key), Amount = pair.Value.damage });
            run.Damage = run.Damage.OrderByDescending(d => d.Amount).Take(8).ToList();
        }
        catch (Exception e) { _noDamage = true; Plugin.Warn("run history leaves out damage: " + e.Message); }
    }
}

/// <summary>The Runs tab: a list of past runs, and one run's details.</summary>
public class RunsTab : ModTab
{
    const int PerPage = 10;
    object _scroll;
    RunRecord _open;
    int _page;
    bool _starredOnly, _sure;

    protected override string Id => "runhistory";
    protected override string Caption => "Runs";
    protected override int Place => 80;
    protected override void Opened() { _open = null; _page = 0; _sure = false; }

    protected override void Draw()
    {
        if (RunHistory.Store == null || RunHistory.Problem != null) Gui.Label("Runs can't be saved: " + RunHistory.Problem);
        if (RunHistory.Store == null) return;
        if (_open != null) Details(_open); else List();
    }

    void List()
    {
        List<RunRecord> runs = _starredOnly ? RunHistory.Store.Runs.Where(r => r.Starred).ToList() : RunHistory.Store.Runs;
        int pages = Math.Max(1, (runs.Count + PerPage - 1) / PerPage), page = Math.Clamp(_page, 0, pages - 1);

        Toggle(RunHistory.On.Value, "Save each run when it ends", () => RunHistory.On.Value = !RunHistory.On.Value);
        Gui.BeginRow();
        Pick("All runs", !_starredOnly, () => { _starredOnly = false; _page = 0; });
        Pick("Starred", _starredOnly, () => { _starredOnly = true; _page = 0; });
        Pick("Newer", false, () => _page = Math.Max(0, page - 1));
        Pick("Older", false, () => _page = Math.Min(pages - 1, page + 1));
        Gui.EndRow();
        Gui.Label(runs.Count == 0 ? (_starredOnly ? "No starred runs yet." : "No runs saved yet. Runs you quit or restart in the first minute aren't kept.") : $"Page {page + 1} of {pages}. Choose a run to see its build.");

        _scroll = Gui.BeginScroll(_scroll);
        foreach (RunRecord run in runs.Skip(page * PerPage).Take(PerPage).ToList()) Pick(run.Title, run.Starred, () => { _open = run; _sure = false; });
        Gui.EndScroll();
    }

    void Details(RunRecord run)
    {
        Gui.BeginRow();
        Pick("Back", false, () => _open = null);
        Pick(run.Starred ? "Remove star" : "Star", run.Starred, () => { run.Starred = !run.Starred; RunHistory.Store.Save(); });
        Pick(_sure ? "Press again to delete" : "Delete", false, () =>
        {
            if (!_sure) { _sure = true; return; }
            RunHistory.Store.Remove(run);
            _open = null;
        });
        Gui.EndRow();

        _scroll = Gui.BeginScroll(_scroll);
        Gui.Label(run.Title);
        Gui.Label($"Stage {run.Stage}, level {run.Level}, {run.Gold:N0} gold earned");
        Gui.Label("Weapons: " + RunRecord.List(run.Weapons, "Lv "));
        Gui.Label("Tomes: " + RunRecord.List(run.Tomes, "Lv "));
        Gui.Label("Items: " + RunRecord.List(run.Items, "x"));
        Gui.Label("Most damage: " + RunRecord.List(run.Damage, ""));
        Gui.EndScroll();
    }
}
