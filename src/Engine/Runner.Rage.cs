using System;
using AutoPalace.Game;

namespace AutoPalace.Engine;

/// <summary>
/// Under Rage (the manticore, a couple of hits for anything but a boss) there's nothing to walk round (user: "don't
/// walk around the monsters, it just kills them"): no detours round sleeping monsters, no sneaking past sound aggro,
/// and VBM may pull as many as it meets.
/// </summary>
public sealed partial class Runner
{
    private const int RagePull = 10;
    private bool ragePullApplied;

    /// <summary>Transformed, and the last transformation we took was Rage (not Lust or Resolution).</summary>
    private bool Raging
    {
        get
        {
            if (!GameActions.HasStatus(Ids.Transfigured) || !pomanderLastUsed.TryGetValue(Pomander.Rage, out var rage)) return false;
            foreach (var other in new[] { Pomander.Lust, Pomander.Resolution })
                if (pomanderLastUsed.TryGetValue(other, out var at) && at > rage) return false;
            return true;
        }
    }

    private void RageFreely()
    {
        var on = Raging && !Snap.IsBossFloor;
        if (on == ragePullApplied) return;
        ragePullApplied = on;
        if (on)
        {
            Vbm.Set("AutoDDConfig", "MaxPull", RagePull.ToString());
            Plugin.Log.Info("Floor {Floor}: Rage on: no walking round monsters, VBM pulls what it meets", floor);
        }
        else ApplyPlan(); // the floor plan's pull limit back
    }
}
