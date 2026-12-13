using System;
using System.Collections.Generic;
using System.Linq;
using AutoPalace.Game;
using AutoPalace.Ipc;
using AutoPalace.Learning;
using AutoPalace.Models;

namespace AutoPalace.Engine;

public enum Phase
{
    Idle,
    Travelling,
    Captain,
    Queued,
    Exploring,
    Boss,
    Exiting,
    Dead,
    Finished,
    Error,
}

/// <summary>
/// The conductor. Every frame it looks at where the character is (Quarrymill, the captain's
/// menus, a floor, a boss arena, the way out) and does the next step; VBM does the fighting.
/// </summary>
public sealed partial class Runner : IDisposable
{
    private readonly Plugin plugin;

    public Vbm Vbm { get; } = new();
    public Navmesh Navmesh { get; } = new();
    public Dependencies Deps { get; }
    public Brain Brain { get; }
    public Telemetry Telemetry { get; }
    public PalaceSnapshot Snap { get; } = new();

    public bool Running { get; private set; }
    public Phase Phase { get; private set; } = Phase.Idle;
    public string Step { get; private set; } = "Press Start";
    public string? ErrorText { get; private set; }
    public PlannedRun? Run { get; private set; }
    public FloorPlan? Plan { get; private set; }
    public DateTime StartedAt { get; private set; }

    /// <summary>Things worth telling the user about, newest last.</summary>
    public List<(DateTime Time, string Text)> Events { get; } = [];

    // Session numbers for the Run tab.
    public int SessionFloors { get; private set; }
    public int SessionSets { get; private set; }
    public int SessionDeaths { get; private set; }

    private Configuration Config => plugin.Configuration;
    public CommunityReporter Community { get; }

    private DateTime lastTick = DateTime.MinValue;
    private DateTime nextAction = DateTime.MinValue;
    private bool wasInPalace;
    private bool stopWhenOutside;

    public Runner(Plugin plugin)
    {
        this.plugin = plugin;
        var dir = Plugin.PluginInterface.ConfigDirectory.FullName;
        Brain = new Brain(dir);
        Telemetry = new Telemetry(dir);
        if (!Guid.TryParse(Config.InstallId, out _))
        {
            Config.InstallId = Guid.NewGuid().ToString();
            plugin.ConfigService.Save();
        }
        Community = new CommunityReporter(dir, Config.InstallId, () => Config.ShareAnonymousStats);
        Deps = new Dependencies(Vbm, Navmesh);
        HookPomanderFeedback();
    }

    public void Dispose()
    {
        UnhookPomanderFeedback();
        Community.Dispose();
        if (Running)
        {
            // An update reloads the plugin: carry on afterwards instead of waiting for Start.
            Config.ResumeAfterReload = true;
            plugin.ConfigService.Save();
            Stop("plugin unloading", quiet: true);
        }
        Brain.SaveIfDue(force: true);
    }

    // ------------------------------------------------------------------ start / stop

    /// <summary>Problems that keep AutoPalace from starting, or an empty list.</summary>
    public List<string> Preflight()
    {
        var issues = new List<string>();
        Deps.Refresh(force: true);
        foreach (var d in Deps.Missing)
            issues.Add(d.State == DependencyState.NotResponding
                ? $"{d.Name} is loaded but isn't answering (still starting, or a version AutoPalace doesn't know)."
                : $"{d.Name} isn't installed or is disabled.");
        if (!Plugin.ClientState.IsLoggedIn || GameActions.Player == null)
            issues.Add("Log in first.");
        else if (!GameActions.IsCombatJob)
            issues.Add("Switch to a combat job.");
        if (Config.TitleRun.Active && Config.TitleRun.JobId != 0 && GameActions.Player != null
            && Config.TitleRun.JobId != GameActions.JobId && !JobSwitchIsFree)
            issues.Add($"The title run's save is locked to another job (id {Config.TitleRun.JobId}). Switch back to it, or reset the title run in Settings.");
        return issues;
    }

    private readonly DateTime loadedAt = DateTime.UtcNow;

    /// <summary>Each frame while stopped: picks a run back up after a plugin reload.</summary>
    public void ResumeIfReloaded()
    {
        if (Running) return;
        // A "resume.flag" file in the config folder works too: set from outside before an update.
        var flag = System.IO.Path.Combine(Plugin.PluginInterface.ConfigDirectory.FullName, "resume.flag");
        var fromFile = System.IO.File.Exists(flag);
        if (!Config.ResumeAfterReload && !fromFile) return;
        if (DateTime.UtcNow - loadedAt < TimeSpan.FromSeconds(5)) return;
        if (!Plugin.ClientState.IsLoggedIn || GameActions.Player == null || GameActions.BetweenAreas) return;
        Config.ResumeAfterReload = false;
        plugin.ConfigService.Save();
        if (fromFile)
            try { System.IO.File.Delete(flag); } catch { /* next load would just resume again */ }
        Note("Picking the run back up after the plugin reloaded.");
        Start();
    }

    /// <summary>A different job while the title run is still in its first set: nothing to lose.</summary>
    private bool JobSwitchIsFree => Config.TitleRun.NextFloor <= 10;

    public bool Start()
    {
        if (Running) return true;
        var issues = Preflight();
        // Switching job early: the title run starts over as the new job (its slot is reset on entry).
        var t = Config.TitleRun;
        if (issues.Count == 0 && t.Active && t.JobId != 0 && GameActions.Player != null && t.JobId != GameActions.JobId && JobSwitchIsFree)
        {
            t.Active = false;
            t.JobId = 0;
            t.NextFloor = 1;
            plugin.ConfigService.Save();
            Say($"New job ({GameActions.JobAbbreviation}): the title run starts over with it.");
        }
        if (issues.Count > 0)
        {
            ErrorText = string.Join(" ", issues);
            Phase = Phase.Error;
            Step = "Can't start";
            Say(ErrorText, error: true);
            return false;
        }

        ErrorText = null;
        Running = true;
        stopWhenOutside = false;
        StartedAt = DateTime.UtcNow;
        Vbm.InvalidateCache();
        Plugin.Log.Info("Driving {Backend}", Vbm.BackendName);
        Vbm.Prepare();
        if (!Vbm.EnsurePreset(Config.VbmPreset))
            Note($"{Vbm.BackendName} preset couldn't be set up ({Vbm.LastError}); its own active preset will be used.");

        var potions = GameActions.ItemCount(Ids.SustainingPotion);
        if (potions < Config.MinSustainingPotions)
            Note($"Only {potions} Sustaining Potions in your bags: buy more from the vendor in Quarrymill.");

        ResetOutsideState();
        Say("Started. Sit back.");
        return true;
    }

    public void Stop(string why = "stopped", bool quiet = false)
    {
        if (!Running) return;
        Running = false;
        Navmesh.Stop();
        SetWalking(false);
        ReleaseVbmHolds();
        // Stop means stop: the preset's NormalMovement module would keep walking otherwise.
        Vbm.ClearPreset();
        Vbm.EnableAi(false);
        Brain.SaveIfDue(force: true);
        plugin.ConfigService.Save();
        if (Phase is not (Phase.Finished or Phase.Error))
            Phase = Phase.Idle;
        Step = $"Stopped: {why}";
        if (!quiet) Say($"Stopped: {why}.");
    }

    public void Toggle()
    {
        if (Running) Stop("you pressed Stop");
        else Start();
    }

    /// <summary>Finish the set in progress, then stop.</summary>
    public void StopAfterSet()
    {
        stopWhenOutside = true;
        Note("Will stop once this set is over.");
    }

    private void Fail(string why)
    {
        ErrorText = why;
        Phase = Phase.Error;
        Say(why, error: true);
        Stop(why, quiet: true);
        Phase = Phase.Error;
    }

    // ------------------------------------------------------------------ dependencies

    private int announcedRevision = -1;
    private bool announcedOnce;
    private DateTime lastDepCheck = DateTime.MinValue;

    /// <summary>
    /// Runs every frame, running or not: tells the user once after login (and on every change)
    /// when something AutoPalace needs is missing, and stops a run that loses one.
    /// </summary>
    public void WatchDependencies()
    {
        var now = DateTime.UtcNow;
        if (now - lastDepCheck < TimeSpan.FromSeconds(3)) return;
        lastDepCheck = now;
        if (!Plugin.ClientState.IsLoggedIn) return;

        Deps.Refresh(force: true);

        if (Running && !Deps.RequiredOk)
        {
            Navmesh.Stop();
            Fail($"Stopped for safety: {Deps.MissingSummary} went away.");
            return;
        }

        if (Deps.Revision == announcedRevision) return;
        announcedRevision = Deps.Revision;

        if (!Deps.RequiredOk)
        {
            Say($"Missing: {Deps.MissingSummary}. Open /apal to install {(Deps.Missing.Count() > 1 ? "them" : "it")}.", error: true);
            DependenciesNeedAttention = true;
        }
        else if (announcedOnce)
        {
            Say("Everything AutoPalace needs is ready.");
        }

        foreach (var c in Deps.ActiveConflicts)
            Note($"Heads-up: {c.Name} is loaded. {c.Why}");

        announcedOnce = true;
    }

    /// <summary>Set when the window should open on the dependency list.</summary>
    public bool DependenciesNeedAttention { get; set; }

    // ------------------------------------------------------------------ frame

    public void Update()
    {
        if (!Running) return;
        var now = DateTime.UtcNow;
        if (now - lastTick < TimeSpan.FromMilliseconds(100)) return;
        lastTick = now;

        if (!Plugin.ClientState.IsLoggedIn || GameActions.Player == null)
        {
            Step = "Waiting for the character";
            return;
        }

        Palace.Read(Snap);
        if (Snap.InPalace)
            RememberAetherpool();

        if (Snap.InPalace)
        {
            wasInPalace = true;
            UpdatePalace(now);
        }
        else
        {
            if (wasInPalace)
            {
                wasInPalace = false;
                OnLeftPalace();
                if (!Running) return;
            }

            if (GameActions.BoundByDuty)
                UpdateDutyExit(now);
            else
                UpdateOutside(now);
        }

        Brain.SaveIfDue();
    }

    private void RememberAetherpool()
    {
        // WeaponLevel/ArmorLevel are the real +N; the synced value only matters inside.
        if (Snap.WeaponLevel == Config.AetherpoolArm && Snap.ArmorLevel == Config.AetherpoolArmor) return;
        if (Snap.WeaponLevel == 0 && Snap.ArmorLevel == 0) return;
        Config.AetherpoolArm = Snap.WeaponLevel;
        Config.AetherpoolArmor = Snap.ArmorLevel;
        plugin.ConfigService.Save();
    }

    /// <summary>True (and starts the cooldown) when the next game action may be sent.</summary>
    private bool ActionReady(double seconds = 0.6)
    {
        var now = DateTime.UtcNow;
        if (now < nextAction) return false;
        nextAction = now.AddSeconds(seconds);
        return true;
    }

    // ------------------------------------------------------------------ feedback

    public void Note(string text)
    {
        Events.Add((DateTime.Now, text));
        if (Events.Count > 200) Events.RemoveRange(0, Events.Count - 200);
        Plugin.Log.Info("{Text}", text);
    }

    private void Say(string text, bool error = false)
    {
        Note(text);
        if (!Config.EchoToChat) return;
        if (error) Plugin.ChatGui.PrintError(text, "AutoPalace");
        else Plugin.ChatGui.Print(text, "AutoPalace");
    }

    private string previousStep = "";

    private void SetStep(Phase phase, string step)
    {
        // Two labels taking turns every tick (e.g. walking to / standing on the Cairn) are logged once.
        if ((Phase != phase || Step != step) && step != previousStep)
            Plugin.Log.Debug("[{Phase}] {Step}", phase, step);
        if (Step != step) previousStep = Step;
        Phase = phase;
        Step = step;
    }
}
