using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoPalace.UI;

/// <summary>What a single release note is about, which drives its colour and tag.</summary>
public enum NoteKind
{
    Added,
    Changed,
    Improved,
    Fixed,
    Removed,
}

/// <summary>One line in a release's notes.</summary>
public readonly record struct Note(NoteKind Kind, string Text);

/// <summary>One published version and everything that went into it.</summary>
public readonly record struct Release(string Version, string Headline, Note[] Notes);

/// <summary>
/// The release notes shown after an update. Newest first - add a new entry at the top
/// whenever the assembly version in AutoPalace.csproj changes.
/// </summary>
public static class Changelog
{
    public static readonly Release[] Releases =
    [
        new("0.1.0", "Welcome to AutoPalace",
        [
            new(NoteKind.Added, "Press Start and AutoPalace runs the Palace of the Dead solo: teleport to Quarrymill, the captain's "
                                + "menus and save slots, every floor, every boss and the way out."),
            new(NoteKind.Added, "A campaign towards floor 200: warm-up sets and aetherpool farming on floors 51-60 first, then the "
                                + "title run from floor 1, coming back to farm when the next floors need stronger gear."),
            new(NoteKind.Added, "A brain that learns on its own from every floor: how hard to pull, when to head straight for the exit, "
                                + "which monsters hurt, and when to panic. It experiments on practice runs and plays it safe on the real one."),
            new(NoteKind.Added, "Pomanders used on purpose: Steel, Strength and Raising before bosses, Sight and Safety past floor 100, "
                                + "Serenity and Purity as cures, Witching and Lust when a pull goes wrong, and never a wasted coffer."),
            new(NoteKind.Added, "Built on BossMod (VBM) for every combat job: its AI, its rotations and its Deep Dungeon module, plus "
                                + "vnavmesh for walking outside and in boss arenas."),
            new(NoteKind.Added, "A watchdog that notices when the character stands still and gets it moving again, and keeps each set "
                                + "inside its 60 minutes."),
            new(NoteKind.Added, "Sustaining Potions bought by itself: when they run low it trades Gelmorran Potsherds at the vendor next "
                                + "to the captain, and plays a practice set to earn more potsherds when there aren't enough for the title run."),
            new(NoteKind.Added, "A dependency check: it tells you after login what's missing, opens the plugin installer on it, warns "
                                + "about plugins that would fight it, and stops safely if VBM or vnavmesh goes away mid-run."),
            new(NoteKind.Added, "Run, Brain, Settings and Diagnostics tabs, and a small overlay with what it's doing right now."),
        ]),
    ];

    /// <summary>The running assembly's version, formatted the way the notes list them.</summary>
    public static string CurrentVersion
    {
        get
        {
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            return v is null ? "0.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    /// <summary>The newest release, or null when the list is empty.</summary>
    public static Release? Latest => Releases.Length > 0 ? Releases[0] : null;

    /// <summary>
    /// Everything published since <paramref name="sinceVersion"/>. An unknown or missing
    /// version yields just the newest release, so an upgrade never dumps the whole history.
    /// </summary>
    public static IReadOnlyList<Release> Since(string sinceVersion)
    {
        if (!Version.TryParse(sinceVersion, out var seen))
            return Latest.HasValue ? [Latest.Value] : [];

        return Releases
            .Where(r => Version.TryParse(r.Version, out var v) && v > seen)
            .ToList();
    }

    public static string KindLabel(NoteKind kind) => kind switch
    {
        NoteKind.Added => "NEW",
        NoteKind.Changed => "CHANGED",
        NoteKind.Improved => "IMPROVED",
        NoteKind.Fixed => "FIXED",
        NoteKind.Removed => "REMOVED",
        _ => "NOTE",
    };

    public static System.Numerics.Vector4 KindColor(NoteKind kind) => kind switch
    {
        NoteKind.Added => Theme.Good,
        NoteKind.Changed => Theme.Crystal,
        NoteKind.Improved => Theme.Gold,
        NoteKind.Fixed => Theme.Warn,
        NoteKind.Removed => Theme.Bad,
        _ => Theme.TextMuted,
    };
}
