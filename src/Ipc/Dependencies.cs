using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoPalace.Ipc;

public enum DependencyState
{
    /// <summary>Not installed, or installed but disabled.</summary>
    Missing,

    /// <summary>Loaded, but not answering AutoPalace yet (still starting, or an incompatible version).</summary>
    NotResponding,

    Ready,
}

/// <summary>One plugin AutoPalace works with, and whether it's there.</summary>
public sealed class Dependency(string name, string[] internalNames, bool required, string why, string? repoUrl, Func<bool>? responds = null)
{
    public string Name { get; } = name;
    public string[] InternalNames { get; } = internalNames;
    public bool Required { get; } = required;
    public string Why { get; } = why;

    /// <summary>Custom repository it's published in, when it isn't on the official one.</summary>
    public string? RepoUrl { get; } = repoUrl;

    public DependencyState State { get; internal set; }
    public string? LoadedAs { get; internal set; }
    public string? Version { get; internal set; }

    internal Func<bool>? Responds { get; } = responds;

    public bool Loaded => State != DependencyState.Missing;
    public bool Ok => State == DependencyState.Ready;
}

/// <summary>A plugin that does some of AutoPalace's job too and would fight it.</summary>
public sealed record Conflict(string Name, string[] InternalNames, string Why, bool AllTogether = false)
{
    public bool Loaded { get; internal set; }
}

/// <summary>Checks which plugins AutoPalace drives are installed, loaded and answering, and which would get in its way.</summary>
public sealed class Dependencies
{
    private const string VeynRepo = "https://puni.sh/api/repository/veyn";

    public IReadOnlyList<Dependency> All { get; }

    public IReadOnlyList<Conflict> Conflicts { get; } =
    [
        new("RotationSolver Reborn", ["RotationSolver"], "Casts its own rotation on top of VBM's: turn its auto mode off, or disable it while AutoPalace runs."),
        new("Wrath Combo", ["WrathCombo", "XIVSlothCombo"], "Its auto-rotation would fight VBM's. Turn Auto-Rotation off while AutoPalace runs."),
        new("AutoDuty", ["AutoDuty"], "Drives VBM and movement too: don't run both at once."),
        new("VBM + BossModReborn", ["BossMod", "BossModReborn"], "Both are loaded: BossModReborn takes over the shared BossMod IPC, so AutoPalace drives BossModReborn and VBM sits idle. Disable one of the two to avoid double inputs.", AllTogether: true),
        new("Pandora's Box", ["PandorasBox"], "Its auto-open coffer and auto-interact features fight VBM's Deep Dungeon module. Turn them off."),
        new("YesAlready", ["YesAlready"], "May answer the captain's prompts before AutoPalace does. Usually harmless; disable it if entering misbehaves."),
    ];

    private DateTime lastCheck = DateTime.MinValue;

    /// <summary>Bumped when anything changes, so the UI and chat only react to changes.</summary>
    public int Revision { get; private set; }

    public Dependencies(Vbm vbm, Navmesh navmesh)
    {
        All =
        [
            new("BossMod (VBM or BossModReborn)", ["BossModReborn", "BossMod"], true, "Fights, dodges, explores each floor and opens coffers. Either VBM or BossModReborn works.", VeynRepo, () => vbm.Available),
            new("vnavmesh", ["vnavmesh"], true, "Walks to the captain and the vendor in Quarrymill, and around boss arenas.", VeynRepo, () => navmesh.Available),
            new("Palantir", ["Palantir", "PalacePal"], true, "Known trap locations: VBM, the walks round and the stuck helpers all steer around them. Without it only revealed traps are avoided, and that has cost runs.", null),
        ];
    }

    public bool RequiredOk => All.Where(d => d.Required).All(d => d.Ok);

    public IEnumerable<Dependency> Missing => All.Where(d => d.Required && !d.Ok);

    public IEnumerable<Conflict> ActiveConflicts => Conflicts.Where(c => c.Loaded);

    /// <summary>One line naming what's missing, for chat and errors.</summary>
    public string MissingSummary => string.Join(", ", Missing.Select(d => d.State == DependencyState.NotResponding ? $"{d.Name} (loaded but not answering: disable and re-enable it in /xlplugins)" : d.Name));

    public void Refresh(bool force = false)
    {
        if (!force && DateTime.UtcNow - lastCheck < TimeSpan.FromSeconds(3)) return;
        lastCheck = DateTime.UtcNow;
        try
        {
            var plugins = Plugin.PluginInterface.InstalledPlugins.Where(p => p.IsLoaded).ToList();
            var before = Signature();

            foreach (var d in All)
            {
                var hit = plugins.FirstOrDefault(p => d.InternalNames.Contains(p.InternalName, StringComparer.OrdinalIgnoreCase));
                d.LoadedAs = hit?.InternalName;
                d.Version = hit?.Version?.ToString();
                if (hit == null)
                    d.State = DependencyState.Missing;
                else
                    d.State = d.Responds == null || d.Responds() ? DependencyState.Ready : DependencyState.NotResponding;
            }

            foreach (var c in Conflicts)
                c.Loaded = c.AllTogether
                    ? c.InternalNames.All(n => plugins.Any(p => string.Equals(p.InternalName, n, StringComparison.OrdinalIgnoreCase)))
                    : plugins.Any(p => c.InternalNames.Contains(p.InternalName, StringComparer.OrdinalIgnoreCase));

            if (Signature() != before)
                Revision++;
        }
        catch (Exception ex)
        {
            Plugin.Log.Debug(ex, "Couldn't list installed plugins");
        }
    }

    private string Signature()
        => string.Join(";", All.Select(d => $"{d.Name}={d.State}")) + "|" + string.Join(";", Conflicts.Where(c => c.Loaded).Select(c => c.Name));

    /// <summary>Opens Dalamud's plugin installer, searching for the plugin.</summary>
    public static void OpenInstaller(string search)
    {
        try
        {
            Plugin.PluginInterface.OpenPluginInstallerTo(Dalamud.Interface.PluginInstallerOpenKind.AllPlugins, search);
        }
        catch (Exception ex)
        {
            Plugin.Log.Warning(ex, "Couldn't open the plugin installer");
        }
    }
}
