using System;
using System.Collections.Generic;
using AutoPalace.Game;
using AutoPalace.Models;

namespace AutoPalace.Engine;

/// <summary>What the pomander policy needs to know about the moment.</summary>
public sealed class PomanderContext
{
    public required PalaceSnapshot Palace;
    public required Configuration Config;
    public required RunKind Kind;
    public required FloorPlan Plan;
    public bool InCombat;
    public float HpRatio;
    public int Aggro;
    public bool DangerNear;
    public bool FloorStartDone;
    public bool BossBuffsDone;
    public bool DangerBuffsDone;
    public bool BossEngaged;
    public HashSet<Pomander> UsedThisFloor = [];
}

/// <summary>
/// Which pomander to use right now, if any. Emergencies first, then cures, then the
/// floor-start routine, then making room so a full stack never wastes a coffer.
/// </summary>
public static class PomanderPolicy
{
    /// <summary>Turn you into something else: never used just to make room.</summary>
    private static readonly HashSet<Pomander> Transformations = [Pomander.Rage, Pomander.Lust, Pomander.Resolution];

    public static (Pomander Pomander, string Why)? Decide(PomanderContext c)
    {
        var p = c.Palace;
        var cfg = c.Config;
        if (!cfg.AutoPomanders) return null;
        if (GameActions.HasStatus(Ids.ItemPenalty)) return null;
        if (GameActions.HasStatus(Ids.Transfigured)) return null;

        bool Has(Pomander x) => p.Count(x) > 0;
        bool Fresh(Pomander x) => Has(x) && !c.UsedThisFloor.Contains(x);

        // ------------------------------------------------------------ emergencies
        if (cfg.PomanderEmergency && c.InCombat && c.HpRatio < c.Plan.EmergencyHp)
        {
            // Witching does nothing to a boss (floor 80: not even taken).
            if (c.Aggro >= 2 && Fresh(Pomander.Witching) && !p.IsBossFloor)
                return (Pomander.Witching, $"HP {c.HpRatio:P0} with {c.Aggro} enemies on us");
            if (Fresh(Pomander.Steel) && !GameActions.HasStatus(Ids.Steel) && !GameActions.HasStatusNamed("Steel"))
                return (Pomander.Steel, $"HP {c.HpRatio:P0}: harden up");
            if (c.HpRatio < c.Plan.EmergencyHp * 0.7 && !p.IsBossFloor)
            {
                if (c.Aggro >= 2 && Has(Pomander.Lust))
                    return (Pomander.Lust, $"HP {c.HpRatio:P0}: last resort against {c.Aggro} enemies");
                if (Has(Pomander.Rage))
                    return (Pomander.Rage, $"HP {c.HpRatio:P0}: last resort");
            }
        }

        // ------------------------------------------------------------ cures
        if (cfg.PomanderPurity && GameActions.HasStatus(Ids.Pox) && Has(Pomander.Purity))
            return (Pomander.Purity, "Pox");
        if (cfg.PomanderSerenity && !c.InCombat && GameActions.HasAnyStatus(Ids.BadEnchantments) && Fresh(Pomander.Serenity))
            return (Pomander.Serenity, "Bad floor enchantment");

        if (c.InCombat) return null;

        // ------------------------------------------------------------ boss floor, before the pull
        if (p.IsBossFloor && !c.BossEngaged && !c.BossBuffsDone)
        {
            if (cfg.PomanderRaisingOnBoss && c.Kind == RunKind.Title && Fresh(Pomander.Raising))
                return (Pomander.Raising, "Boss ahead: a second life");
            if (cfg.PomanderBuffsOnBoss && Fresh(Pomander.Steel))
                return (Pomander.Steel, "Boss ahead");
            if (cfg.PomanderBuffsOnBoss && Fresh(Pomander.Strength))
                return (Pomander.Strength, "Boss ahead");
            return null;
        }

        // ------------------------------------------------------------ a known killer is close
        if (c.DangerNear && !c.DangerBuffsDone && c.Kind == RunKind.Title)
        {
            // Close to a boss the last Steel/Strength belong to it: floor 98 (attempt 2) spent the
            // last Steel on a monster and Nybeth was fought without one.
            var keep = p.Floor % 10 >= 6 ? 1 : 0;
            if (Fresh(Pomander.Steel) && p.Count(Pomander.Steel) > keep)
                return (Pomander.Steel, "Dangerous monster nearby");
            if (Fresh(Pomander.Strength) && p.Count(Pomander.Strength) > keep)
                return (Pomander.Strength, "Dangerous monster nearby");
        }

        // ------------------------------------------------------------ floor start
        if (!c.FloorStartDone && !p.IsBossFloor)
        {
            var deep = p.Floor >= 101;
            // From 51 the traps hurt (toads, big landmines) and Palantir doesn't know every spot:
            // spend the spares, keep one Safety for getting boxed in.
            var mid = p.Floor >= 51;
            if (c.Kind == RunKind.Title)
            {
                // Past 100 traps can end a run: see them, or switch them off.
                if (mid && p.Count(Pomander.Safety) >= 2 && Fresh(Pomander.Safety))
                    return (Pomander.Safety, deep ? "Deep floor: disarm the traps" : "Disarm the traps (a spare Safety)");
                if (mid && p.Count(Pomander.Sight) >= (deep ? 1 : 2) && Fresh(Pomander.Sight) && !c.UsedThisFloor.Contains(Pomander.Safety))
                    return (Pomander.Sight, deep ? "Deep floor: show the traps" : "Show the traps (a spare Sight)");
                // Fewer monsters on the next floor is always welcome when every death is final.
                if (p.Floor % 10 != 9 && p.Count(Pomander.Flight) >= 1 && Fresh(Pomander.Flight) && (deep || p.Count(Pomander.Flight) >= 2))
                    return (Pomander.Flight, "Fewer monsters on the next floor");
            }
            else
            {
                // Practice wants coffers: aetherpool and pomanders.
                if (p.Floor % 10 != 9 && Fresh(Pomander.Affluence))
                    return (Pomander.Affluence, "More coffers on the next floor");
                if (Fresh(Pomander.Fortune))
                    return (Pomander.Fortune, "Better coffers");
                if (p.Floor % 10 >= 5 && Fresh(Pomander.Intuition))
                    return (Pomander.Intuition, "Look for the Accursed Hoard");
            }
        }

        // ------------------------------------------------------------ make room
        foreach (var x in Palace.All())
        {
            if (p.Count(x) < 3 || Transformations.Contains(x)) continue;
            if (x == Pomander.Witching) continue; // only does something in combat
            if (x is Pomander.Raising && !p.IsBossFloor && c.Kind == RunKind.Title && p.Floor % 10 != 9) continue;
            if (x is Pomander.Affluence or Pomander.Flight or Pomander.Alteration && p.Floor % 10 == 9) continue; // the boss floor wouldn't benefit
            return (x, "Full stack: making room for the next one");
        }

        return null;
    }
}
