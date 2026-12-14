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
    /// <summary>A Raising is on us already (taken by the game, not used up by a KO yet).</summary>
    public bool RaisingArmed;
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
        // The last Steel and Strength of a set belong to its boss. Both deaths on Nybeth (floor 100,
        // PLD) came after 91-99 had spent every one on monsters: the boss was fought with none.
        var hardSet = c.Kind == RunKind.Title && !p.IsBossFloor && (p.Floor % 10 >= 6 || p.Floor is >= 91 and <= 99 or >= 181 and <= 189);
        bool Spare(Pomander x) => Fresh(x) && (!hardSet || x is not (Pomander.Steel or Pomander.Strength) || p.Count(x) > 1);

        // ------------------------------------------------------------ big pulls
        // Floor 64 (attempt 9, MCH): six on us twelve seconds into the floor, none down in 21s; Witching
        // waited for the emergency HP, went off at 29% and two seconds too late. Three or more on us is
        // what it's for: frogs and imps right away, whatever the HP.
        if (cfg.PomanderEmergency && c.InCombat && c.Aggro >= 3 && !p.IsBossFloor && Fresh(Pomander.Witching))
            return (Pomander.Witching, $"{c.Aggro} enemies on us");

        // ------------------------------------------------------------ emergencies
        if (cfg.PomanderEmergency && c.InCombat && c.HpRatio < c.Plan.EmergencyHp)
        {
            // Witching does nothing to a boss (floor 80: not even taken).
            if (c.Aggro >= 2 && Fresh(Pomander.Witching) && !p.IsBossFloor)
                return (Pomander.Witching, $"HP {c.HpRatio:P0} with {c.Aggro} enemies on us");
            if (Spare(Pomander.Steel) && !GameActions.HasStatus(Ids.Steel) && !GameActions.HasStatusNamed("Steel"))
                return (Pomander.Steel, $"HP {c.HpRatio:P0}: harden up");
            // No Lust or Rage as a last resort: transformed we can't heal or drink a potion. Floor 96
            // (attempt 10, DRG): Lust at 39% against three, dead 12s later; raised, Lust at 35%, dead again.
        }

        // ------------------------------------------------------------ cures
        if (cfg.PomanderPurity && GameActions.HasStatus(Ids.Pox) && Has(Pomander.Purity))
            return (Pomander.Purity, "Pox");
        if (cfg.PomanderSerenity && !c.InCombat && GameActions.HasAnyStatus(Ids.BadEnchantments) && Fresh(Pomander.Serenity))
            return (Pomander.Serenity, "Bad floor enchantment");

        // 191-199 (Maygi): Resolution kills most in ~3 hits; a group on us is what it's for.
        if (c.InCombat && c.Kind == RunKind.Title && p.Floor >= 191 && !p.IsBossFloor && c.Aggro >= 2 && Fresh(Pomander.Resolution))
            return (Pomander.Resolution, $"{c.Aggro} enemies on 191+: Resolution");

        if (c.InCombat) return null;

        // From 71 a death mid-set ends the run as surely as one on the boss (Maygi: Raising at the start
        // of the dangerous sets). Keep one on us all the time; it re-arms on the next floor after a KO.
        if (c.Kind == RunKind.Title && p.Floor >= 71 && !c.RaisingArmed && Fresh(Pomander.Raising))
            return (Pomander.Raising, "Dangerous floors: a second life ready");

        // ------------------------------------------------------------ boss floor, before the pull
        if (p.IsBossFloor && !c.BossEngaged && !c.BossBuffsDone)
        {
            if (cfg.PomanderRaisingOnBoss && c.Kind == RunKind.Title && Fresh(Pomander.Raising) && !c.RaisingArmed)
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
            if (Spare(Pomander.Steel))
                return (Pomander.Steel, "Dangerous monster nearby");
            if (Spare(Pomander.Strength))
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
                // 187-189 (Maygi): Rage one-shots everything; the leftover carries to the next floor.
                if (p.Floor is >= 187 and <= 189 && Fresh(Pomander.Rage))
                    return (Pomander.Rage, "187-189: Rage through the floor");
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
                // Only early in a bag tier (1/51/101/151) and not past the 7th floor of a set (Maygi).
                if ((p.Floor - 1) % 50 < 10 && p.Floor % 10 is >= 1 and <= 7 && Fresh(Pomander.Intuition))
                    return (Pomander.Intuition, "Look for the Accursed Hoard");
            }
        }

        // ------------------------------------------------------------ make room
        foreach (var x in Palace.All())
        {
            if (p.Count(x) < 3 || Transformations.Contains(x)) continue;
            if (x == Pomander.Witching) continue; // only does something in combat
            if (!Spare(x)) continue;
            if (x is Pomander.Raising && !p.IsBossFloor && c.Kind == RunKind.Title && p.Floor % 10 != 9) continue;
            if (x is Pomander.Affluence or Pomander.Flight or Pomander.Alteration && p.Floor % 10 == 9) continue; // the boss floor wouldn't benefit
            return (x, "Full stack: making room for the next one");
        }

        return null;
    }
}
