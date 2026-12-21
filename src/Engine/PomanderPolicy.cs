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
    /// <summary>A tank taking packs on purpose (Runner.TankPacks): three on us is the plan, not an emergency.</summary>
    public bool TankPacks;
    /// <summary>How long since our last Witching (MaxValue if never).</summary>
    public TimeSpan SinceWitching = TimeSpan.MaxValue;
    /// <summary>Enemies on us that the last Witching didn't catch (a new pack).</summary>
    public int FreshAggro;
    public HashSet<Pomander> UsedThisFloor = [];
    /// <summary>The game said "You sense the Accursed Hoard calling you..." on entering this floor.</summary>
    public bool HoardSensed;
    /// <summary>The set clock runs late: behind schedule, or past 100 more than 4.2 minutes a floor so far.</summary>
    public bool SetLate;
    /// <summary>25 minutes or less left in the set with floors still to go, or behind schedule: Rage for the kills.</summary>
    public bool RageForTime;

    // What the character has on it, read from the game by the Runner, so the rules below are pure and testable.
    /// <summary>Transformed by Rage, Lust or Resolution.</summary>
    public bool Transfigured;
    /// <summary>Item Penalty: no pomanders or potions.</summary>
    public bool ItemPenalty;
    /// <summary>Knockback disabled, which leaves Rage doing nothing.</summary>
    public bool KnockbackPenalty;
    public bool Pox;
    public bool Amnesia;
    /// <summary>One of the floor enchantments Serenity is worth spending on.</summary>
    public bool BadEnchantment;
    public bool Gloom;
    /// <summary>Seconds left on Steel and Strength (0 when not up).</summary>
    public float SteelLeft;
    public float StrengthLeft;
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
        if (c.Transfigured) return null;

        bool Has(Pomander x) => p.Count(x) > 0;
        bool Fresh(Pomander x) => Has(x) && !c.UsedThisFloor.Contains(x);
        // No items: Serenity is the one answer (Maygi: "use on any no items floors where you can't sustain
        // without potions"). Floor 95 (attempt 28, SAM) went through the whole floor with no potion and died.
        // If the game refuses it too, the refusal cap leaves it for the floor.
        if (c.ItemPenalty)
            return cfg.PomanderSerenity && !c.InCombat && p.Floor > 30 && Fresh(Pomander.Serenity)
                ? (Pomander.Serenity, "No items on this floor") : null;
        // Rage does nothing with knockback disabled (Maygi).
        var rageWorks = !c.KnockbackPenalty;
        // Steel and Strength last minutes and carry over floors: a new one while the last still has more than two
        // minutes left only throws the rest away (seen on a boss with five minutes of Steel left).
        bool Lasts(Pomander x) => x switch
        {
            Pomander.Steel => c.SteelLeft > 120,
            Pomander.Strength => c.StrengthLeft > 120,
            _ => false,
        };
        // Witching is for each new pack, not once a floor: floor 27 (attempt 14, DRG) took a second
        // pack of three after the first Witching and died with one still in the bag.
        // But never two on the same pack (floor 76: three in 30s on one pack of five): a second one only
        // for two or more enemies the first didn't catch.
        bool WitchingReady() => Has(Pomander.Witching)
                                && (!c.UsedThisFloor.Contains(Pomander.Witching)
                                    || (c.SinceWitching > TimeSpan.FromSeconds(25) && c.FreshAggro >= 2));
        // The last Steel and Strength of a set belong to its boss. Both deaths on Nybeth (floor 100,
        // PLD) came after 91-99 had spent every one on monsters: the boss was fought with none.
        var hardSet = c.Kind == RunKind.Title && !p.IsBossFloor && (p.Floor % 10 >= 6 || p.Floor is >= 91 and <= 99 or >= 181 and <= 189);
        bool Spare(Pomander x) => Fresh(x) && (!hardSet || x is not (Pomander.Steel or Pomander.Strength) || p.Count(x) > 1);

        // ------------------------------------------------------------ big pulls
        // Floor 64 (attempt 9, MCH): six on us twelve seconds into the floor, none down in 21s; Witching
        // waited for the emergency HP, went off at 29% and two seconds too late. Three or more on us is
        // what it's for: frogs and imps right away, whatever the HP.
        // A tank taking packs holds them (user: "the warrior uses too many Witchings this way", "even 4+ needs the HP
        // going, it holds them"; 70/60% was too early): only once the HP is really going, under 50% with four or more,
        // under 40% with three.
        // But five or more is never a pack a tank chose (floor 134, attempt 35, DRK: two became four, then seven, then
        // eight, with nothing pulled in; Witching waited for the HP and went in at seven, too late): at once.
        var bigPull = c.TankPacks ? c.Aggro >= 5 || (c.Aggro >= 4 && c.HpRatio < 0.5f) || (c.Aggro >= 3 && c.HpRatio < 0.4f) : c.Aggro >= 3;
        if (cfg.PomanderEmergency && c.InCombat && bigPull && !p.IsBossFloor && WitchingReady())
            return (Pomander.Witching, $"{c.Aggro} enemies on us");

        // No Witching left for this pack past floor 100: Rage (the manticore kills most things in a couple of hits)
        // while there's still HP to spend, since transformed we can't heal or drink. Floor 138 (attempt 27, VPR):
        // both Witchings gone on 136-137, two packs on one floor, dead with three Rage in the bag. One Rage is
        // kept for 187-189 until the set before them.
        if (cfg.PomanderEmergency && c.InCombat && c.Kind == RunKind.Title && p.Floor > 100 && !p.IsBossFloor
            && !WitchingReady() && (c.Aggro >= 3 || (c.Aggro >= 2 && c.HpRatio < 0.75f)) && c.HpRatio >= 0.5f
            && rageWorks && Fresh(Pomander.Rage) && (p.Count(Pomander.Rage) >= 2 || p.Floor >= 181))
            return (Pomander.Rage, $"{c.Aggro} enemies on us and no Witching: Rage");

        // The set's hour running out (user: from 25 minutes left, any floor): a Rage one-shots the kills the Cairn still wants. Healthy (no healing while
        // transformed), the Cairn still closed, a fight on. One Rage stays in the bag under 100, two past it (187-189
        // want them).
        if (c.InCombat && c.Kind == RunKind.Title && c.RageForTime && !p.IsBossFloor && !p.PassageActive && c.Aggro >= 1
            && c.HpRatio >= 0.6f && rageWorks && Fresh(Pomander.Rage)
            && p.Count(Pomander.Rage) >= (p.Floor >= 181 ? 1 : p.Floor > 100 ? 3 : 2))
            return (Pomander.Rage, "the set's clock is running out: Rage for the kills");

        // ------------------------------------------------------------ emergencies
        if (cfg.PomanderEmergency && c.InCombat && c.HpRatio < c.Plan.EmergencyHp)
        {
            // A second life first, even mid-fight (Maygi: "pop a raising as soon as you can to try to save the
            // run"). Out of combat it goes on anyway; this covers a KO that used it with another in the bag.
            if (c.Kind == RunKind.Title && !c.RaisingArmed && Has(Pomander.Raising))
                return (Pomander.Raising, $"HP {c.HpRatio:P0}: a second life now");
            // Witching does nothing to a boss (floor 80: not even taken).
            if (c.Aggro >= 2 && WitchingReady() && !p.IsBossFloor)
                return (Pomander.Witching, $"HP {c.HpRatio:P0} with {c.Aggro} enemies on us");
            // Any floor: floor 20 (attempt 31, MCH, 0.3.46) took 61% from Spurge, stayed without Steel because of a
            // "not below 31" cap, and died two Leafstorms later. On a boss even the last one goes.
            // Under half, the last one goes on any floor: floor 128 (attempt 32, MCH) kept it "for the end of the set"
            // and died at 25% with it in the bag.
            if ((p.IsBossFloor || c.HpRatio < 0.5f ? Fresh(Pomander.Steel) : Spare(Pomander.Steel)) && c.SteelLeft <= 0)
                return (Pomander.Steel, $"HP {c.HpRatio:P0}: harden up");
            // Rage as the last resort past 100, whatever is kept for 181-189: the manticore ends the fight in a hit or two,
            // and a run that dies here never sees 181. Floor 128 (attempt 32, MCH): a Mimic, a Basilisk and an Urolith,
            // potions on recast, the one Rage "kept", dead at 25%. (Lust stays out: it doesn't end a fight that fast, floor
            // 96, attempt 10, DRG.)
            if (c.Kind == RunKind.Title && p.Floor > 100 && !p.IsBossFloor && rageWorks && Fresh(Pomander.Rage)
                && (c.Aggro >= 2 || c.HpRatio < 0.4f) && c.Aggro >= 1)
                return (Pomander.Rage, $"HP {c.HpRatio:P0} with {c.Aggro} on us: Rage to end it");
        }

        // ------------------------------------------------------------ cures
        // By name too: floor 65 (attempt 28, SAM) bled HP through a whole wait with a Pox the id didn't match,
        // and Purity only went in on the next floor.
        if (cfg.PomanderPurity && c.Pox && Has(Pomander.Purity))
            return (Pomander.Purity, "Pox");
        // Gloom past 170 too (Maygi: double-autoattack monsters under Gloom are the scary part of 171-189).
        // The last Serenity is kept for a no-items floor (user: the Sustaining Potions are what carries us there),
        // except against Amnesia (user: always): no abilities, and VBM's openers stall on it (floor 86, MCH: pre-pull
        // Reassemble refused over and over, nothing attacked).
        if (cfg.PomanderSerenity && !c.InCombat && Fresh(Pomander.Serenity) && c.Amnesia)
            return (Pomander.Serenity, "Amnesia: no abilities");
        if (cfg.PomanderSerenity && !c.InCombat && Fresh(Pomander.Serenity) && p.Count(Pomander.Serenity) >= 2
            && (c.BadEnchantment || (p.Floor > 170 && c.Gloom)))
            return (Pomander.Serenity, "Bad floor enchantment");

        // 91-99 (Maygi: "consider Resolution from 97-99, all mobs are undead and you can one shot any of them, except
        // dragons"). The community report's deadliest set: ranged die on 10% of its floors, to Knights, Corses, Iron
        // Corses and Gourmands. Two or more on us, or one that has us under 60%: Resolution. One is kept for Nybeth
        // (Maygi's solo plan uses one there), unless the HP says this fight is the one that matters.
        if (c.InCombat && c.Kind == RunKind.Title && p.Floor is >= 91 and <= 99 && Fresh(Pomander.Resolution)
            && c.HpRatio >= 0.35f && (c.Aggro >= 2 || (c.Aggro >= 1 && c.HpRatio < 0.6f))
            // Three are Nybeth's (one per Corse wave, so they stay down): floor 100, attempt 30 (GNB), all seven
            // went on 91-98, the Corses kept getting up and a 15-minute fight wore us down. Past three, freely; the
            // fourth-to-last only when the HP says this fight is the one that matters.
            && (p.Count(Pomander.Resolution) > 3 || p.Count(Pomander.Resolution) >= 2 && c.HpRatio < c.Plan.EmergencyHp))
            return (Pomander.Resolution, $"{c.Aggro} on us on 91-99 (undead): Resolution");

        // 191-199 (Maygi): Resolution kills most in ~3 hits; a group on us is what it's for.
        if (c.InCombat && c.Kind == RunKind.Title && p.Floor >= 191 && !p.IsBossFloor && c.Aggro >= 2 && Fresh(Pomander.Resolution))
            return (Pomander.Resolution, $"{c.Aggro} enemies on 191+: Resolution");

        if (c.InCombat) return null;

        // From 71 a death mid-set ends the run as surely as one on the boss (Maygi: Raising at the start
        // of the dangerous sets). Keep one on us all the time; it re-arms on the next floor after a KO.
        // Any floor, in fact: the Raising stays on us until a KO uses it or the set ends (each set is its own
        // instance), so arming it at the start of every set costs nothing.
        // Floor 28 (attempt 13, DRG): a Centaur's Berserk and a Dark Blizzard III, dead in 18s with a
        // Raising in the bag, the run over.
        if (c.Kind == RunKind.Title && !c.RaisingArmed && Fresh(Pomander.Raising))
            return (Pomander.Raising, "A second life ready");

        // ------------------------------------------------------------ boss floor, before the pull
        if (p.IsBossFloor && !c.BossEngaged && !c.BossBuffsDone)
        {
            if (cfg.PomanderRaisingOnBoss && c.Kind == RunKind.Title && Fresh(Pomander.Raising) && !c.RaisingArmed)
                return (Pomander.Raising, "Boss ahead: a second life");
            // Bosses 10-80 go down without them; there the last one stays in the bag for 90 and beyond
            // (attempt 23, DNC: Steel and Strength on every boss and almost every floor from 58 to 100).
            // Not the Godmother (90): attempt 24 (RPR) kept its last Steel there and took an 89% hit.
            // User: Steel and Strength are useless on the low floors' monsters, not on their bosses: floor 20
            // (attempt 31, MCH, 0.3.46) fought Spurge with neither, took Leafstorm for 61%, 55% and 67% of max HP
            // and died to the third; every run past Spurge had Steel up (the one without finished at 8%).
            // Steel on bosses 10-40 even if it's the only one; both from a stack of two on every boss.
            bool ForBoss(Pomander x) => Fresh(x) && !Lasts(x) && (c.Kind != RunKind.Title || p.Floor >= 90
                || x == Pomander.Steel && (p.Floor <= 40 || p.Count(x) >= 2)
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
            // Close to a boss the last Steel/Strength belong to it: floor 98 (attempt 2) spent the
            // last Steel on a monster and Nybeth was fought without one.
            // Before the wall (81+) only from a stack of two or more: the last one is for 81-99.
            // Floors 121-130 (attempt 21, WAR): the last Steel and Strength went on 124-125 for a dangerous
            // monster and Alfard was fought without either, down to 40%. The last one is the boss's, except
            // on the wall (81-99) where every floor is worth it.
            // Below 100 the monsters are handled without them: only a full stack (3) is spent, so a coffer's
            // one isn't wasted; the rest go to 101-200 (they carry over in the save).
            // Not before 51 at all (user: useless on the low floors).
            bool Plenty(Pomander x) => Spare(x) && !Lasts(x) && p.Floor > 50 && (p.Floor < 100 ? p.Count(x) >= 3 : p.Count(x) >= 2);
            if (Plenty(Pomander.Steel))
                return (Pomander.Steel, "Dangerous monster nearby");
            if (Plenty(Pomander.Strength))
                return (Pomander.Strength, "Dangerous monster nearby");
        }

        // ------------------------------------------------------------ the clock past 140
        // Attempt 33 (WAR) ran out of time on Tisiphone: 43 minutes for 141-149, three quarters of it fighting. Maygi:
        // Strength is for catching up on time. Past 140, a Strength on every floor while two or more are left (the last
        // is the boss's), as soon as the floor starts: every kill on it goes quicker.
        if (c.Kind == RunKind.Title && p.Floor > 140 && !p.IsBossFloor && Spare(Pomander.Strength) && !Lasts(Pomander.Strength)
            && p.Count(Pomander.Strength) >= 2)
            return (Pomander.Strength, "Faster kills against the set clock");
        // 101-140 too when the set runs late (Maygi: Strength is "for when you need to catch up on time").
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
            // From 81 one trap ends the run: floor 89 (attempt 12, DRG) stepped on a toad trap Palantir had
            // 54 confirmations of, mid-fight, and died transformed with a Sight still in the bag. The last
            // floor of a set is spent too: the boss floor has no traps to see.
            var lastOfSet = p.Floor % 10 == 9;
            var keepNone = p.Floor >= 81 || lastOfSet;
            // From 51 the traps hurt (toads, big landmines) and Palantir doesn't know every spot:
            // spend the spares, keep one Safety for getting boxed in.
            var mid = p.Floor >= 51;
            if (c.Kind == RunKind.Title)
            {
                // Past 100 traps can end a run: see them, or switch them off.
                // 171-179: Sight, not Safety, so the landmines stay to blow up the packs (Maygi; Runner.Landmine).
                var minesWanted = p.Floor is >= 171 and <= 179 && p.Count(Pomander.Sight) >= 1 && Fresh(Pomander.Sight);
                if (mid && !minesWanted && p.Count(Pomander.Safety) >= (keepNone && !deep ? 1 : 2) && Fresh(Pomander.Safety))
                    return (Pomander.Safety, deep ? "Deep floor: disarm the traps" : "Disarm the traps (a spare Safety)");
                if (mid && p.Count(Pomander.Sight) >= (deep || keepNone ? 1 : 2) && Fresh(Pomander.Sight) && !c.UsedThisFloor.Contains(Pomander.Safety))
                    return (Pomander.Sight, deep ? "Deep floor: show the traps" : "Show the traps (a spare Sight)");
                // 187-189 (Maygi): Rage one-shots everything; the leftover carries to the next floor.
                if (p.Floor is >= 187 and <= 189 && rageWorks && Fresh(Pomander.Rage))
                    return (Pomander.Rage, "187-189: Rage through the floor");
                // The hoard: a spare Intuition at the start of an ordinary floor (one kept for a floor
                // the game says has one). Not at the wall, not on the last floors of a set.
                if (p.Floor < 81 && p.Floor % 10 is >= 1 and <= 7 && p.Count(Pomander.Intuition) >= 2 && Fresh(Pomander.Intuition))
                    return (Pomander.Intuition, "Look for the Accursed Hoard (a spare Intuition)");
                // Fewer monsters on the next floor is always welcome when every death is final.
                // But 187-189 have next to nothing soloable and 197-199 little more (Maygi: a Flight active on each):
                // from 171 they're kept for the floors before those.
                var flightFloor = p.Floor is 186 or 187 or 188 or 196 or 197 or 198;
                var keepFlight = p.Floor >= 171 && !flightFloor;
                if (p.Floor % 10 != 9 && p.Count(Pomander.Flight) >= 1 && Fresh(Pomander.Flight) && !keepFlight
                    && (deep || p.Count(Pomander.Flight) >= 2))
                    return (Pomander.Flight, "Fewer monsters on the next floor");
                // User: Affluence and Fortune freely, one of the two a floor. More coffers means more pomanders and
                // potions for the wall and the bosses. Fortune (coffers from the monsters killed here) where this floor
                // kills a lot (levelling, clearing); Affluence (more coffers on the next floor) where it only opens the
                // way; never Affluence before a boss floor (no coffers there). The other one when the pick is missing.
                if (!c.UsedThisFloor.Contains(Pomander.Fortune) && !c.UsedThisFloor.Contains(Pomander.Affluence))
                {
                    var affluenceUseful = p.Floor % 10 != 9;
                    var killsHere = c.Plan.Clear != Learning.ClearMode.Passage || !affluenceUseful;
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
                // Only early in a bag tier (1/51/101/151) and not past the 7th floor of a set (Maygi).
                if ((p.Floor - 1) % 50 < 10 && p.Floor % 10 is >= 1 and <= 7 && Fresh(Pomander.Intuition))
                    return (Pomander.Intuition, "Look for the Accursed Hoard");
            }
        }

        // No "make room" at 3: the stack is kept full for the wall. When a coffer has a 4th one the
        // game leaves it in the coffer, and Runner.Overcap uses one then so it can be taken.

        return null;
    }
}
