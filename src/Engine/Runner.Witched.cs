using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Every monster on us witched (frogs, imps, chickens: next to no damage). Nothing to run from (user: "with a ranged
/// job under Witching, running off like from a normal monster makes no sense"): no pull-away. And for a job with little
/// AoE (MCH) one at a time, single target, instead of AoE on a handful of frogs.
/// </summary>
public sealed partial class Runner
{
    /// <summary>Jobs whose AoE isn't worth it on witched monsters, with their VBM module.</summary>
    private static readonly System.Collections.Generic.Dictionary<string, string> SingleTargetWhenWitched = new()
    {
        ["MCH"] = "BossMod.Autorotation.xan.MCH",
    };

    private bool witchedFight;
    private string? witchedStModule;
    private DateTime lastWitchedTick = DateTime.MinValue;

    private void WatchWitchedFight(DateTime now)
    {
        if (now - lastWitchedTick < TimeSpan.FromSeconds(0.5)) return;
        lastWitchedTick = now;
        var player = GameActions.Player;
        var on = false;
        if (player != null && GameActions.InCombat && !GameActions.IsDead && !Snap.IsBossFloor)
        {
            var onUs = Plugin.ObjectTable.OfType<IBattleNpc>()
                .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && InFight(n)
                            && Vector3.Distance(n.Position, player.Position) < 30f)
                .ToList();
            on = onUs.Count > 0 && onUs.All(n => n.StatusList.Any(st => Ids.Disabling.Contains(st.StatusId)));
        }
        if (on == witchedFight) return;
        witchedFight = on;
        if (on)
        {
            Plugin.Log.Info("Floor {Floor}: everything on us is witched: no pull-away{St}", floor,
                SingleTargetWhenWitched.ContainsKey(GameActions.JobAbbreviation) ? ", single target" : "");
            EndDrag();
            if (SingleTargetWhenWitched.TryGetValue(GameActions.JobAbbreviation, out var module))
            {
                var ok = false;
                foreach (var preset in new[] { Config.VbmPreset, Ipc.Vbm.FocusName(Config.VbmPreset) })
                    ok |= Vbm.SetTransient(preset, module, "AOE", "ST");
                witchedStModule = ok ? module : null;
                if (!ok) Plugin.Log.Debug("Floor {Floor}: VBM wouldn't take single target for {Module}", floor, module);
            }
        }
        else EndWitchedFight();
    }

    private void EndWitchedFight()
    {
        witchedFight = false;
        if (witchedStModule == null) return;
        foreach (var preset in new[] { Config.VbmPreset, Ipc.Vbm.FocusName(Config.VbmPreset) })
            Vbm.ClearTransient(preset, witchedStModule, "AOE");
        witchedStModule = null;
    }
}
