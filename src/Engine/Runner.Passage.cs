using System;

namespace AutoPalace.Engine;

/// <summary>
/// How far the Cairn of Passage is from opening. The game doesn't say how many kills a floor needs, only the
/// director's progress (0 up to 11, open at 11), which grows with every kill. Kills so far against the progress they
/// made give the kills left, roughly. Each change is logged, to learn how the count really works.
/// </summary>
public sealed partial class Runner
{
    private int passageSeen = -1;
    private int passageFloor;

    private const int PassageOpen = 11;

    private void TrackPassage()
    {
        if (!Snap.InPalace || Snap.IsBossFloor || floor == 0) return;
        if (passageFloor != floor) { passageFloor = floor; passageSeen = -1; }
        var p = Snap.PassageProgress;
        if (p == passageSeen) return;
        passageSeen = p;
        Plugin.Log.Info("Floor {Floor}: Cairn progress {Progress}/{Open} after {Kills} kills", floor, p, PassageOpen, record?.Kills ?? 0);
    }

    /// <summary>Kills still needed to open the Cairn, estimated; null when there's nothing to go by yet.</summary>
    public int? KillsToOpen
    {
        get
        {
            var p = Snap.PassageProgress;
            var kills = record?.Kills ?? 0;
            if (Snap.PassageActive) return 0;
            if (p <= 0 || kills <= 0) return null;
            return Math.Max(1, (int)Math.Ceiling((PassageOpen - p) * (double)kills / p));
        }
    }

    /// <summary>For the overlay: the Cairn's state on this floor.</summary>
    public string? PassageLine
    {
        get
        {
            if (!Snap.InPalace || Snap.IsBossFloor || floor == 0) return null;
            if (Snap.PassageActive) return "Cairn open";
            var p = Snap.PassageProgress;
            var left = KillsToOpen;
            return left is { } k
                ? $"Cairn {p * 100 / PassageOpen}% · about {k} kill{(k == 1 ? "" : "s")} left"
                : $"Cairn {p * 100 / PassageOpen}%";
        }
    }
}
