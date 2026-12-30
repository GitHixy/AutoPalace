using System;
using System.Collections.Generic;
using AutoPalace.Dungeons;
using AutoPalace.Game;
using AutoPalace.Models;

namespace AutoPalace.Engine;

/// <summary>
/// Which pomander to use right now, if any. Big pulls and emergencies first, then cures, then the boss and
/// danger buffs, then the floor-start routine. "Maygi" refers to Maygi's Palace of the Dead solo guide.
/// </summary>
public static class PomanderPolicy
{
    /// <summary>Turn you into something else: never used just to make room.</summary>
    private static readonly HashSet<Pomander> Transformations = [Pomander.Rage, Pomander.Lust, Pomander.Resolution];

    /// <summary>A spare Rage only while the Cairn still wants several kills, and with this many monsters within reach.</summary>
    private const int SpareRageUntil = 5;
    private const int SpareRageMonsters = 3;

    public static (Pomander Pomander, string Why)? Decide(PomanderContext c)
    {
        var p = c.Palace;
        var cfg = c.Config;
        if (!cfg.AutoPomanders) return null;
        if (c.Transfigured) return null;

        bool Has(Pomander x) => p.Count(x) > 0;
        bool Fresh(Pomander x) => Has(x) && !c.UsedThisFloor.Contains(x);
        // No items: Serenity is the only way out (Maygi), since a whole floor without potions can kill.
        // If the game refuses it too, the refusal cap leaves it for the floor.
        if (c.ItemPenalty)
            return cfg.PomanderSerenity && p.Floor > 30 && Fresh(Pomander.Serenity) && c.LiftItemPenalty(30)
                ? (Pomander.Serenity, "No items on this floor") : null;
        // Rage does nothing with knockback disabled (Maygi).
        var rageWorks = !c.KnockbackPenalty;
        // Steel and Strength last minutes and carry over floors: a new one while the last has more than two
        // minutes left only throws the rest away.
        bool Lasts(Pomander x) => x switch
        {
            Pomander.Steel => c.SteelLeft > 120,
            Pomander.Strength => c.StrengthLeft > 120,
            _ => false,
        };
        // Witching is for each new pack, not once a floor, but never two on the same pack: a second one only
        // for two or more enemies the first didn't catch.
        bool WitchingReady() => Has(Pomander.Witching)
                                && (!c.UsedThisFloor.Contains(Pomander.Witching)
                                    || (c.SinceWitching > TimeSpan.FromSeconds(25) && c.FreshAggro >= 2));
        // The last Steel and Strength of a set belong to its boss: spending them all on 91-99 left Nybeth
        // to be fought with none.
        var hardSet = c.Kind == RunKind.Title && !p.IsBossFloor && (p.Floor % 10 >= 6 || p.Floor is >= 91 and <= 99 or >= 181 and <= 189);
        // A damage dealer's last Steel from 131 on is the boss's too, on every floor of the set: at 150, 160 and 170 they died
        // 14 times in 15 without one, 14 in 72 with it.
        var bossSteel = c is { Dps: true, Kind: RunKind.Title, HpRatio: >= 0.25f } && !p.IsBossFloor && p.Floor is >= 131 and <= 199
                        && p.Count(Pomander.Steel) == 1;
        bool Spare(Pomander x) => Fresh(x) && (!hardSet || x is not (Pomander.Steel or Pomander.Strength) || p.Count(x) > 1);

        // ------------------------------------------------------------ big pulls
        // Three or more on us is what Witching is for: at once, whatever the HP (waiting for the emergency HP
        // was too late).
        // A tank taking packs holds them on purpose: only once the HP is really going (under 50% with four,
        // under 40% with three). Five or more is never a pack a tank chose: at once.
        var bigPull = c.TankPacks ? c.Aggro >= 5 || (c.Aggro >= 4 && c.HpRatio < 0.5f) || (c.Aggro >= 3 && c.HpRatio < 0.4f) : c.Aggro >= 3;
        if (cfg.PomanderEmergency && c.InCombat && bigPull && !p.IsBossFloor && WitchingReady())
            return (Pomander.Witching, $"{c.Aggro} enemies on us");
        if (cfg.PomanderEmergency && c.SpareWitching && WitchingReady())
            return (Pomander.Witching, $"{c.Aggro} enemies on us: one of three Witchings");

        // No Witching left for this pack past floor 100: Rage (the manticore kills most things in a couple of hits)
        // while there's still HP to spend, since transformed we can't heal or drink. One Rage is kept for 187-189
        // until the set before them, unless five or more hit us: of 18 such fights with only the last one left, the five that
        // ended in a KO had it still in the bag, or asked for too late (it takes two seconds). The ones a Witching has just caught don't hit us:
        // only the others count.
        var hitting = c.Aggro - c.Witched;
        if (cfg.PomanderEmergency && c.InCombat && c.Kind == RunKind.Title && p.Floor > 100 && !p.IsBossFloor
            && !WitchingReady() && (hitting >= 3 || (hitting >= 2 && c.HpRatio < 0.75f)) && c.HpRatio >= 0.5f
            && rageWorks && Fresh(Pomander.Rage) && (p.Count(Pomander.Rage) >= 2 || p.Floor >= 181 || (hitting >= 5 && c.HpRatio < 0.8f)))
            return (Pomander.Rage, $"{hitting} enemies on us and no Witching: Rage");

        // The set's hour running out (25 minutes left, any floor): a Rage one-shots the kills the Cairn still wants.
        // Only healthy (no healing while transformed), with the Cairn still closed and a fight on. One Rage stays in
        // the bag under 100, two past it (187-189 want them).
        if (c.InCombat && c.Kind == RunKind.Title && c.RageForTime && !p.IsBossFloor && !p.PassageActive && c.Aggro >= 1
            && !c.HoardAhead && c.HpRatio >= 0.6f && rageWorks && Fresh(Pomander.Rage)
            && p.Count(Pomander.Rage) >= (p.Floor >= 181 ? 1 : p.Floor > 100 ? 3 : 2))
            return (Pomander.Rage, "the set's clock is running out: Rage for the kills");
        // Three of them: the next one found stays in its coffer. One for the floor's kills, early on and with several
        // monsters around; two are left, as many as 187-189 want.
        if (c.InCombat && c.Kind == RunKind.Title && !c.TankPacks && p.Floor is >= 21 and <= 180 && !p.IsBossFloor
            && p.PassageProgress <= SpareRageUntil && c.Aggro >= 1 && c.MonstersNear >= SpareRageMonsters && !c.HoardAhead
            && c.HpRatio >= 0.6f && rageWorks && p.Count(Pomander.Rage) >= 3 && Fresh(Pomander.Rage))
            return (Pomander.Rage, "one of three Rages for the kills");

        // ------------------------------------------------------------ emergencies
        if (cfg.PomanderEmergency && c.InCombat && c.HpRatio < c.Plan.EmergencyHp)
        {
            // A second life first, even mid-fight (Maygi). Out of combat it goes on anyway; this covers a KO that
            // used it with another in the bag.
            if (c.Kind == RunKind.Title && !c.RaisingArmed && Has(Pomander.Raising))
                return (Pomander.Raising, $"HP {c.HpRatio:P0}: a second life now");
            // Witching does nothing to a boss.
            if (c.Aggro >= 2 && WitchingReady() && !p.IsBossFloor)
                return (Pomander.Witching, $"HP {c.HpRatio:P0} with {c.Aggro} enemies on us");
            // Steel on any floor. On a boss, or under half HP anywhere, even the last one goes: a run that dies
            // holding it for later gains nothing.
            if (!c.AllWitched && !bossSteel && (p.IsBossFloor || c.HpRatio < 0.5f ? Fresh(Pomander.Steel) : Spare(Pomander.Steel)) && c.SteelLeft <= 0)
                return (Pomander.Steel, $"HP {c.HpRatio:P0}: harden up");
            // Rage as the last resort past 100, whatever is kept for 181-189: the manticore ends the fight in a hit or
            // two, and a run that dies here never sees 181. Not Lust: it doesn't end a fight that fast.
            if (c.Kind == RunKind.Title && p.Floor > 100 && !p.IsBossFloor && rageWorks && Fresh(Pomander.Rage)
                && !c.AllWitched && (c.Aggro >= 2 || c.HpRatio < 0.4f) && c.Aggro >= 1 && c.HpRatio >= 0.3f)
                return (Pomander.Rage, $"HP {c.HpRatio:P0} with {c.Aggro} on us: Rage to end it");
        }

        // ------------------------------------------------------------ cures
        // Pox is matched by name too (the Runner fills c.Pox): one variant's id wasn't in our list.
        if (cfg.PomanderPurity && c.Pox && Has(Pomander.Purity))
            return (Pomander.Purity, "Pox");
        // Serenity: against Amnesia (no abilities, and VBM's openers stall on it), the last one too. Against other bad
        // enchantments, and Gloom past 170 (Maygi: Gloom's double auto-attacks are the danger of 171-189), only
        // from a stack of two: the last one is kept for a no-items floor.
        if (cfg.PomanderSerenity && Fresh(Pomander.Serenity) && c.CureAmnesia)
            return (Pomander.Serenity, "Amnesia: no abilities");
        if (cfg.PomanderSerenity && !c.InCombat && Fresh(Pomander.Serenity) && p.Count(Pomander.Serenity) >= (p.PassageActive ? 3 : 2)
            && (c.BadEnchantment || (p.Floor > 170 && c.Gloom)))
            return (Pomander.Serenity, "Bad floor enchantment");

        // 91-99: every monster is undead and Resolution one-shots them (Maygi), and it's the community's deadliest
        // set. Two or more on us, or one that has us under 60%: Resolution.
        if (c.InCombat && c.Kind == RunKind.Title && p.Floor is >= 91 and <= 99 && Fresh(Pomander.Resolution)
            && c.HpRatio >= 0.35f && (c.Aggro >= 2 || (c.Aggro >= 1 && c.HpRatio < 0.6f))
            // Three are kept for Nybeth, one per Corse wave so each stays down, whatever the HP: arriving with three
            // the fight ends in about 280 s; with one the Corses keep coming back and most of those runs die.
            && p.Count(Pomander.Resolution) > 3)
            return (Pomander.Resolution, $"{c.Aggro} on us on 91-99 (undead): Resolution");

        // 191-199: Resolution kills most in about three hits (Maygi); a group on us is what it's for.
        if (c.InCombat && c.Kind == RunKind.Title && p.Floor >= 191 && !p.IsBossFloor && c.Aggro >= 2 && Fresh(Pomander.Resolution))
            return (Pomander.Resolution, $"{c.Aggro} enemies on 191+: Resolution");

        if (c.InCombat) return null;

        // Keep a Raising on us all the time: it stays until a KO uses it or the set ends, so arming it early costs
        // nothing, and a death with one still in the bag ends the run for no reason.
        if (cfg.PomanderRaisingOnBoss && c.Kind == RunKind.Title && !c.RaisingArmed && Fresh(Pomander.Raising))
            return (Pomander.Raising, "A second life ready");

        // ------------------------------------------------------------ boss floor, before the pull
        if (p.IsBossFloor && !c.BossEngaged && !c.BossBuffsDone)
        {
            if (cfg.PomanderRaisingOnBoss && c.Kind == RunKind.Title && Fresh(Pomander.Raising) && !c.RaisingArmed)
                return (Pomander.Raising, "Boss ahead: a second life");
            // Bosses from 90 on get everything. Before that: Steel on bosses 20-40 even if it's the only one (their
            // big hits hurt a low-level character), and both buffs from a stack of two. On 10 the only one is kept:
            // Spurge's Leafstorm on 20 takes half our HP without it, about a fifth with it.
            bool ForBoss(Pomander x) => Fresh(x) && !Lasts(x) && (c.Kind != RunKind.Title || p.Floor >= 90
                || x == Pomander.Steel && (p.Floor is >= 20 and <= 40 || p.Count(x) >= 2)
                || p.Count(x) >= 2);
            if (cfg.PomanderBuffsOnBoss && ForBoss(Pomander.Steel))
                return (Pomander.Steel, "Boss ahead");
            if (cfg.PomanderBuffsOnBoss && ForBoss(Pomander.Strength))
                return (Pomander.Strength, "Boss ahead");
            return null;
        }

        // ------------------------------------------------------------ a known killer is close
        if (c.DangerNear && !c.DangerBuffsDone && c.Kind == RunKind.Title)
        {
            // Not before 51 (the low floors' monsters don't need them). Below 100 only from a full stack (so a
            // coffer's one isn't wasted), past it from two: the last one is always the boss's.
            bool Plenty(Pomander x) => Spare(x) && !Lasts(x) && p.Floor > 50 && (p.Floor < 100 ? p.Count(x) >= 3 : p.Count(x) >= 2);
            if (Plenty(Pomander.Steel))
                return (Pomander.Steel, "Dangerous monster nearby");
            if (Plenty(Pomander.Strength))
                return (Pomander.Strength, "Dangerous monster nearby");
        }

        // ------------------------------------------------------------ the clock past 140
        // Past 140 the set's hour gets tight and most of it is fighting. Strength is for catching up on time (Maygi):
        // one on every floor while two or more are left (the last is the boss's), so every kill goes quicker.
        if (c.Kind == RunKind.Title && p.Floor > 140 && !p.IsBossFloor && Spare(Pomander.Strength) && !Lasts(Pomander.Strength)
            && p.Count(Pomander.Strength) >= 2)
            return (Pomander.Strength, "Faster kills against the set clock");
        if (c.LastStrengthNow)
            return (Pomander.Strength, "Seven minutes left in the set: it lasts to the end");
        // 101-140 too, when the set runs late.
        if (c.Kind == RunKind.Title && p.Floor > 100 && p.Floor <= 140 && c.SetLate && !p.IsBossFloor && Spare(Pomander.Strength)
            && !Lasts(Pomander.Strength) && p.Count(Pomander.Strength) >= 2)
            return (Pomander.Strength, "Catching up on the set clock");

        // ------------------------------------------------------------ the hoard
        // Intuition only where the game says a hoard is buried: none wasted on empty floors. Out of
        // combat, not with a dangerous monster around (the dig is a detour).
        if (c.HoardSensed && !c.InCombat && !p.IsBossFloor && !c.Plan.Caution && Fresh(Pomander.Intuition))
            return (Pomander.Intuition, "The Accursed Hoard is on this floor");

        // ------------------------------------------------------------ floor start
        if (!c.FloorStartDone && !p.IsBossFloor)
        {
            var deep = p.Floor >= 101;
            // From 81 one trap can end the run (a toad trap mid-fight is deadly): nothing is kept. The last floor of
            // a set spends them too, since the boss floor has no traps.
            var lastOfSet = p.Floor % 10 == 9;
            var keepNone = p.Floor >= 81 || lastOfSet;
            // From 51 the traps hurt (toads, big landmines) and Palantir doesn't know every spot: spend the spares,
            // keep one Safety for getting boxed in.
            var mid = p.Floor >= 51;
            if (c.Kind == RunKind.Title)
            {
                // Past 100 traps can end a run: see them, or switch them off.
                // 171-179: Sight, not Safety, so the landmines stay to blow up packs (Maygi; see Runner.Landmine).
                var minesWanted = p.Floor is >= 171 and <= 179 && p.Count(Pomander.Sight) >= 1 && Fresh(Pomander.Sight);
                if (mid && !minesWanted && p.Count(Pomander.Safety) >= (keepNone && !deep ? 1 : 2) && Fresh(Pomander.Safety))
                    return (Pomander.Safety, deep ? "Deep floor: disarm the traps" : "Disarm the traps (a spare Safety)");
                if (mid && p.Count(Pomander.Sight) >= (deep || keepNone ? 1 : 2) && Fresh(Pomander.Sight) && !c.UsedThisFloor.Contains(Pomander.Safety))
                    return (Pomander.Sight, deep ? "Deep floor: show the traps" : "Show the traps (a spare Sight)");
                // 187-189: Rage one-shots everything (Maygi); what's left of it carries to the next floor.
                if (p.Floor is >= 187 and <= 189 && rageWorks && Fresh(Pomander.Rage))
                    return (Pomander.Rage, "187-189: Rage through the floor");
                // A spare Intuition at the start of an ordinary floor (one is kept for a floor the game says has a
                // hoard). Not from 81, not on the last floors of a set.
                if (p.Floor < 81 && p.Floor % 10 is >= 1 and <= 7 && p.Count(Pomander.Intuition) >= 2 && Fresh(Pomander.Intuition))
                    return (Pomander.Intuition, "Look for the Accursed Hoard (a spare Intuition)");
                // Fewer monsters on the next floor is always welcome when every death is final. From 171 they're
                // kept for 187-189 and 197-199, which have little a solo player can fight (Maygi). Past 100 one saves
                // over a minute, before that half as much: two wait for there.
                var flightFloor = p.Floor is 186 or 187 or 188 or 196 or 197 or 198;
                var keepFlight = p.Floor >= 171 && !flightFloor;
                if (p.Floor % 10 != 9 && p.Count(Pomander.Flight) >= 1 && Fresh(Pomander.Flight) && !keepFlight
                    && (deep || p.Count(Pomander.Flight) >= 3 || c.SetLate))
                    return (Pomander.Flight, "Fewer monsters on the next floor");
                if (AlterRule.Worth(p.Floor, p.Count(Pomander.Alteration), Dungeon.Current.AlteredFloors, c.SetLate, c.UsedThisFloor) && Fresh(Pomander.Alteration))
                    return (Pomander.Alteration, "A spare one: a room of mimics or mandragoras on the next floor");
                // Affluence or Fortune, one a floor: more coffers means more pomanders and potions later. Fortune
                // (coffers from kills) on a floor of kills, Affluence (more coffers next floor) where we only open the
                // way, never Affluence before a boss floor (no coffers there). The other one when the pick is missing.
                if (!c.UsedThisFloor.Contains(Pomander.Fortune) && !c.UsedThisFloor.Contains(Pomander.Affluence))
                {
                    var affluenceUseful = p.Floor % 10 != 9;
                    var killsHere = c.Altered || c.Plan.Clear != Learning.ClearMode.Passage || !affluenceUseful;
                    var first = killsHere ? Pomander.Fortune : Pomander.Affluence;
                    var second = killsHere ? Pomander.Affluence : Pomander.Fortune;
                    foreach (var x in new[] { first, second })
                    {
                        if (x == Pomander.Affluence && !affluenceUseful) continue;
                        if (Has(x))
                            return x == Pomander.Fortune
                                ? (Pomander.Fortune, killsHere ? "Better coffers (a floor of kills)" : "Better coffers")
                                : (Pomander.Affluence, "More coffers on the next floor");
                    }
                }
            }
            else
            {
                // Practice wants coffers: aetherpool and pomanders.
                if (p.Floor % 10 != 9 && Fresh(Pomander.Affluence))
                    return (Pomander.Affluence, "More coffers on the next floor");
                if (Fresh(Pomander.Fortune))
                    return (Pomander.Fortune, "Better coffers");
                // Only in the first set of each 50 floors, and not past the 7th floor of a set (Maygi).
                if ((p.Floor - 1) % 50 < 10 && p.Floor % 10 is >= 1 and <= 7 && Fresh(Pomander.Intuition))
                    return (Pomander.Intuition, "Look for the Accursed Hoard");
            }
        }

        // No "make room" at 3: the stack is kept full. When a coffer holds a 4th the game leaves it there, and
        // Runner.Overcap uses one so it can be taken.

        return null;
    }
}
