using System;

namespace AutoPalace.Engine;

/// <summary>
/// How far the Cairn of Passage is from opening. The director's progress isn't a share but a stage: 0, then 3, 5, 6,
/// 7... one step per kill, and 11 (open) on the kill that reaches the floor's hidden quota (floors 19-24, attempt 35:
/// four kills on 19, five on 21-24). So the gauge counts kills, against the quota the last floors opened at.
/// Each change is logged.
/// </summary>
public sealed partial class Runner
{
    private int passageSeen = -1;
    private int passageFloor;
    private int passageKills;

    /// <summary>Kills the last floor's Cairn needed (5 until one has opened: floors 21-24).</summary>
    public int CairnQuota { get; private set; } = 5;

    /// <summary>Kills counted toward this floor's Cairn, from the director's stage (0, 3, 5, 6, 7...).</summary>
    public int CairnKills => passageKills;

    private static int KillsAtStage(int stage) => stage <= 0 ? 0 : stage <= 3 ? 1 : stage - 3;

    private const int PassageOpen = 11;

    private void TrackPassage()
    {
        if (!Snap.InPalace || Snap.IsBossFloor || floor == 0) return;
        if (passageFloor != floor) { passageFloor = floor; passageSeen = -1; passageKills = 0; }
        var p = Snap.PassageProgress;
        if (p == passageSeen) return;
        // Opening: the kill that did it was one more than the last stage counted.
        if (p >= PassageOpen && passageSeen >= 0 && passageSeen < PassageOpen)
        {
            CairnQuota = Math.Clamp(KillsAtStage(passageSeen) + 1, 1, 12);
            passageKills = CairnQuota;
        }
        else if (p < PassageOpen) passageKills = KillsAtStage(p);
        passageSeen = p;
        Plugin.Log.Info("Floor {Floor}: Cairn progress {Progress}/{Open} after {Kills} kills", floor, p, PassageOpen, record?.Kills ?? 0);
    }

    /// <summary>For the overlay: the Cairn's state on this floor.</summary>
    public string? PassageLine
    {
        get
        {
            if (!Snap.InPalace || Snap.IsBossFloor || floor == 0) return null;
            return Snap.PassageActive ? "Cairn open" : $"Cairn {passageKills} kills";
        }
    }
}
