using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Boss adds that end the run if left alone. The Godmother (floor 90) sends bombs that blow up the
/// whole arena: they die first, then back to the boss. The list is by English name, most urgent first.
/// </summary>
public sealed unsafe partial class Runner
{
    // The Godfather (190) reverses the Godmother: his blue Remedy Bomb dies first (Deep Freeze if it blows).
    private static readonly string[] PriorityAdds = ["Remedy Bomb", "Giddy Bomb", "Lava Bomb", "Grey Bomb", "Greybomb", "Bomb"];

    private readonly HashSet<ulong> addsAnnounced = [];
    /// <summary>The add we're killing: kept until it dies.</summary>
    private ulong heldAddId;
    /// <summary>The Focus preset held for the adds (VBM's own targeting swaps back to whatever is closest).</summary>
    private bool addFocusHeld;

    private void HoldAddFocus(bool on)
    {
        if (!on) heldAddId = 0;
        if (addFocusHeld == on) return;
        addFocusHeld = on;
        if (!focusForced) SetFocus(on);
    }
    private DateTime lastAddFocus = DateTime.MinValue;
    private string lastBossName = string.Empty;

    /// <summary>
    /// Bosses whose adds end the run if left up (Console Games Wiki): Spurge/Kirtimukha's hornets
    /// Final Sting, Ixtab/Ah Puch's adds bring Scream and Tornado, Tisiphone eats her Succubus to heal
    /// and her Zombies pin us. On these floors every add comes before the boss, the named ones first.
    /// </summary>
    private static readonly string[] KillAddsFirstBosses = ["Spurge", "Kirtimukha", "Ixtab", "Ah Puch", "Tisiphone"];

    /// <summary>
    /// Bosses whose adds are left alone. Empty now: on floor 100 (attempt 7) ignoring Nybeth's Corses
    /// meant one was always alive and hitting us, and they wore us down to the killing blow.
    /// </summary>
    private static readonly string[] IgnoreAddsBosses = [];

    private static readonly string[] UrgentAdds = ["Fanatic Succubus", "Fanatic Zombie", "Palace Hornet", "Hornet"];

    private int AddRankFor(IBattleNpc n, string bossName, ulong bossId)
    {
        if (IgnoreAddsBosses.Any(b => bossName.Contains(b, StringComparison.OrdinalIgnoreCase))) return -1;
        // The bomb that gets pushed into the boss isn't killed: PushGiddyBomb handles it.
        if (bossName.Length > 0 && n.En().Contains(PushBombName(bossName), StringComparison.OrdinalIgnoreCase)) return -1;
        var bomb = AddRank(n);
        if (bomb >= 0) return bomb;
        if (n.GameObjectId == bossId) return -1;
        if (KillAddsFirstBosses.Any(b => bossName.Contains(b, StringComparison.OrdinalIgnoreCase)))
        {
            var name = n.En();
            // Tisiphone (150): the Succubus is optional (Maygi): she eats it and gets back only the HP it has left, so
            // every hit on it is a hit on her. Chasing it between dodges took most of the 17 minutes that ran the set's
            // clock out (attempt 33, WAR). The Zombies still die first: one that grabs us roots us in the AoEs.
            if (bossName.Contains("Tisiphone", StringComparison.OrdinalIgnoreCase)
                && name.Contains("Fanatic Succubus", StringComparison.OrdinalIgnoreCase)) return -1;
            // Her Zombies (user: "try ignoring them"): 60-78 kills and 15-20 minutes a fight (community, 0.3.30-0.3.86),
            // about 40 s of every 110 s cycle off the boss, walking to each one as it spawns; Blood Rain kills whatever is
            // left. They walk to us anyway: one dies once it is close (it would pin us in the AoEs), not before.
            if (bossName.Contains("Tisiphone", StringComparison.OrdinalIgnoreCase)
                && name.Contains("Fanatic Zombie", StringComparison.OrdinalIgnoreCase)
                && GameActions.Player is { } me && Vector3.Distance(n.Position, me.Position) > 8f + n.HitboxRadius) return -1;
            // Kirtimukha (120) with a tank (user): one hornet dies, the other is left to its Final Sting, which a tank
            // takes and which kills the hornet itself; every other second goes on the boss.
            // Only while the sting is safe to take (attempt 35, DRK: 70% of max HP a wave, down to 18-30% each time): HP
            // high and a defensive up by the time it lands; otherwise both die.
            if (bossName.Contains("Kirtimukha", StringComparison.OrdinalIgnoreCase) && GameActions.Role == "Tank"
                && name.Contains("Hornet", StringComparison.OrdinalIgnoreCase)
                && n.GameObjectId != KirtimukhaHornetToKill() && SecondHornetSafe(n)) return -1;
            for (var i = 0; i < UrgentAdds.Length; i++)
                if (name.Contains(UrgentAdds[i], StringComparison.OrdinalIgnoreCase))
                    return 10 + i;
            return 20;
        }
        // Every other boss: adds always die before we go back to the boss (the user's rule, after
        // Nybeth's Corses wore us down on floor 100). The ones already on us first, then the rest.
        var player = GameActions.Player;
        // Nybeth with a tank: no walking off after each Corse. Tanks took 635 s on floor 100 against 290 s for the
        // other roles (community, 30 days) and died in 8 of 63 fights; floor 100 (0.3.88, DRK, twice): 10 minutes of
        // "getting on the Corse" and 75-81 kills. The Corses come to the tank anyway: they die once they're in reach,
        // where the job's area attacks hit Nybeth too.
        // User (0.3.94): a tank never targets them, it stays on Nybeth and its area attacks take the Corses down (0.3.93: tanks
        // still 817 s there against 380 s for the other roles, 70 Corse kills against 21, Nybeth raising more all along).
        if (GameActions.Role == "Tank" && bossName.Contains("Nybeth", StringComparison.OrdinalIgnoreCase)) return -1;
        if (player != null && n.TargetObjectId == player.GameObjectId) return 30;
        if (player != null && Vector3.Distance(n.Position, player.Position) < 30f) return 31;
        return -1;
    }

    private DateTime lastHornetCall = DateTime.MinValue;
    private bool lastHornetSafe = true;

    /// <summary>
    /// Whether a tank leaves this hornet to its Final Sting. User: one hornet a wave dies, the other is always left. Floor
    /// 120 (0.3.87, DRK): "no defensive ready" sent us after the second one too, the sting landed anyway (70%) and the
    /// time went off the boss. Only HP too low to take the sting (70% of max HP past 100) puts it on the kill list, and
    /// then it stays there. The defensives still go up on the sting's clock (TankMitigation).
    /// </summary>
    private readonly System.Collections.Generic.HashSet<ulong> hornetsToKill = [];
    private const float HornetStingShare = 0.7f;

    private bool SecondHornetSafe(IBattleNpc hornet)
    {
        if (hornetsToKill.Contains(hornet.GameObjectId)) return false;
        var now = DateTime.UtcNow;
        // The sting ignores defensives: 70% with Rampart, Reprisal and Vengeance up (floor 120, 0.3.93, WAR: 98% -> 27%, then
        // 17% with Holmgang). 90% leaves a fifth of the bar after it.
        var safe = GameActions.HpRatio >= HornetStingShare + 0.2f;
        if (!safe) hornetsToKill.Add(hornet.GameObjectId);
        if (safe != lastHornetSafe && now - lastHornetCall > TimeSpan.FromSeconds(5))
        {
            lastHornetCall = now;
            lastHornetSafe = safe;
            Note(safe ? $"Floor {floor}: leaving the second hornet to its Final Sting (HP {GameActions.HpRatio:P0})."
                      : $"Floor {floor}: killing both hornets (HP {GameActions.HpRatio:P0}: the sting would take the rest).");
        }
        return safe;
    }

    /// <summary>The hornet a tank kills on Kirtimukha: the one we're on, else the weakest; none with one left.</summary>
    private ulong KirtimukhaHornetToKill()
    {
        var hornets = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(h => GameActions.IsEnemy(h) && !h.IsDead && h.CurrentHp > 0 && h.En().Contains("Hornet", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (hornets.Count < 2) return 0;
        var held = hornets.FirstOrDefault(h => h.GameObjectId == heldAddId);
        return (held ?? hornets.OrderBy(h => h.CurrentHp).First()).GameObjectId;
    }

    private static int AddRank(IBattleNpc n)
    {
        var name = n.En();
        for (var i = 0; i < PriorityAdds.Length; i++)
            if (name.Contains(PriorityAdds[i], StringComparison.OrdinalIgnoreCase))
                return i;
        return -1;
    }

    /// <summary>In a boss fight: a priority add alive means it's the target until it dies.</summary>
    private void FocusPriorityAdds()
    {
        var now = DateTime.UtcNow;
        if (now - lastAddFocus < TimeSpan.FromSeconds(0.3)) return;
        lastAddFocus = now;

        var player = GameActions.Player;
        if (player == null) return;

        var near = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.IsTargetable && n.CurrentHp > 0
                        && Vector3.Distance(n.Position, player.Position) < 45f)
            .ToList();
        var boss = near.FirstOrDefault(n => n.GameObjectId == bossActorId) ?? near.OrderByDescending(n => n.MaxHp).FirstOrDefault();
        var bossName = boss?.En() ?? string.Empty;
        lastBossName = bossName;
        // Doom: the only safe place is on Nybeth, adds wait (HugNybeth walks us there).
        if (boss != null && boss.IsCasting && ActionName(boss.CastActionId).Equals("Doom", StringComparison.OrdinalIgnoreCase))
        {
            EndAddChase();
            return;
        }
        var bossId = boss?.GameObjectId ?? 0;
        var ranked = near
            .Select(n => (Npc: n, Rank: AddRankFor(n, bossName, bossId)))
            .Where(x => x.Rank >= 0)
            .OrderBy(x => x.Rank)
            .ThenBy(x => x.Npc.CurrentHp)
            .ToList();
        var add = ranked.Select(x => x.Npc).FirstOrDefault();
        // Kirtimukha's last hornet is left to sting itself to death: the target stays on the boss, not VBM's nearest.
        // Nybeth with a tank (user): the same, Nybeth stays the target with Corses around, except under Resolution (VBM aims
        // Heavenly Judge at the wave).
        var nybethTank = bossName.Contains("Nybeth", StringComparison.OrdinalIgnoreCase) && GameActions.Role == "Tank"
                         && !GameActions.HasStatus(Ids.Transfigured)
                         && near.Any(n => n.GameObjectId != boss!.GameObjectId);
        if (add == null && boss != null && (nybethTank || (bossName.Contains("Kirtimukha", StringComparison.OrdinalIgnoreCase) && GameActions.Role == "Tank"
            && near.Any(n => n.En().Contains("Hornet", StringComparison.OrdinalIgnoreCase)))))
        {
            EndAddChase();
            HoldAddFocus(true);
            if (Plugin.TargetManager.Target?.GameObjectId != boss.GameObjectId) Plugin.TargetManager.Target = boss;
            return;
        }
        if (add == null) { EndAddChase(); HoldAddFocus(false); return; }
        // One at a time (user, floor 100 MCH: "every so often it changed target"): the add we're on stays the
        // target until it dies, unless a more urgent kind turns up (a bomb, a hornet: ranks under 30). Ordinary
        // adds swap between "on us" (30) and "near" (31) as their aggro moves; that's no reason to switch.
        var current = ranked.FirstOrDefault(x => x.Npc.GameObjectId == heldAddId);
        if (current.Npc != null && ranked[0].Rank >= Math.Min(current.Rank, 30)) add = current.Npc;
        heldAddId = add.GameObjectId;
        HoldAddFocus(true);

        if (Plugin.TargetManager.Target?.GameObjectId != add.GameObjectId)
            Plugin.TargetManager.Target = add;
        if (addsAnnounced.Add(add.GameObjectId))
            Note($"Floor {floor}: {add.En()} up, killing it first.");
        ChaseAdd(now, player, add);
    }

    // ------------------------------------------------------------------ get on the add

    private ulong chaseId;
    private DateTime chaseSince = DateTime.MinValue;
    private DateTime addWalkAt = DateTime.MinValue;
    private Vector3 addWalkGoal;
    private bool chaseHeld;
    private bool stuckNearAdd;
    private float lastChaseDist = float.MaxValue;

    /// <summary>
    /// Floor 90 (attempt 7): the Grey Bomb was targeted but VBM poked it from range and it lived to
    /// Burst for 72%. Tanks and melee get on the add they must kill first and stay there.
    /// Only VBM's movement is held (ForbidMovement): the rotation keeps hitting the whole time. A full
    /// Halt clears the preset, and toggling it every second made the "micro-steps" with no damage.
    /// </summary>
    private void ChaseAdd(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleNpc add)
    {
        if (GameActions.Role is not ("Tank" or "Melee")) { EndAddChase(); return; }
        // The Giddy Bomb has its own spot (behind it, to knock it into the Godmother): don't fight PushGiddyBomb.
        if (add.En().Contains("Giddy Bomb", StringComparison.OrdinalIgnoreCase)
            || lastBossName.Contains("Godfather", StringComparison.OrdinalIgnoreCase) && add.En().Contains("Lava Bomb", StringComparison.OrdinalIgnoreCase))
        { EndAddChase(); return; }

        // Floor 140 (attempt 21, WAR): held on a Follower, Entropic Flame (a 3s line VBM would have
        // dodged) took 68%. A cast we know hits hard gives VBM its feet back until it's over.
        // Floor 120 (attempt 24, RPR): on a hornet, Kirtimukha's Rotten Stench (a line that one-shots DPS without
        // Steel) wasn't known as heavy and wasn't dodged. Any cast from the boss itself counts too.
        var heavy = Plugin.ObjectTable.OfType<IBattleNpc>().FirstOrDefault(n =>
            GameActions.IsEnemy(n) && !n.IsDead && n.IsCasting && n.CastActionId != 0
            && (n.GameObjectId == bossActorId
                || Brain.ExpectedHit(ActionName(n.CastActionId)) >= 0.4 || Learning.Bestiary.ExpectedShare(n.CastActionId) >= 0.4));
        if (heavy != null)
        {
            if (chaseHeld)
            {
                chaseHeld = false;
                Navmesh.Stop();
                if (!Halted) Vbm.Set("AIConfig", "ForbidMovement", "false");
                Note($"Floor {floor}: {ActionName(heavy.CastActionId)} coming, letting VBM dodge before going back to the {add.En()}.");
            }
            return;
        }

        if (chaseId != add.GameObjectId)
        {
            chaseId = add.GameObjectId;
            chaseSince = now;
            stuckNearAdd = false;
            lastChaseDist = float.MaxValue;
            addWalkAt = DateTime.MinValue;
        }
        // No time cap: the user wants the add focused even standing in an AoE (VBM's dodging walked
        // us off the bomb every time). The hold ends when the add dies or another takes priority.

        if (!chaseHeld)
        {
            chaseHeld = true;
            Vbm.Set("AIConfig", "ForbidMovement", "true");
            Note($"Floor {floor}: getting on the {add.En()}.");
        }

        // Melee range is 3y from the edge of the target's hitbox; aim a bit inside it.
        var reach = add.HitboxRadius + 2.5f;
        var dist = Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), new Vector2(add.Position.X, add.Position.Z));
        if (dist <= reach || stuckNearAdd)
        {
            // There (or as close as the floor lets us): stand still and hit. Stop walking once.
            if (Navmesh.Busy) Navmesh.Stop();
            // Only start walking again if the add really moves away.
            if (stuckNearAdd && Vector3.Distance(addWalkGoal, add.Position) > 3f) stuckNearAdd = false;
            return;
        }
        // Floor 90: vnavmesh stopped short of the bomb's centre and we re-sent the path every 0.3s,
        // a stutter on the spot. Give a path time to run; if it didn't bring us closer, stay put.
        if (now - addWalkAt < TimeSpan.FromSeconds(1.2) && Vector3.Distance(addWalkGoal, add.Position) < 1.5f) return;
        if (addWalkAt != DateTime.MinValue && Vector3.Distance(addWalkGoal, add.Position) < 1.5f && dist > lastChaseDist - 0.3f && dist < reach + 3f)
        {
            stuckNearAdd = true;
            return;
        }
        lastChaseDist = dist;
        addWalkAt = now;
        addWalkGoal = add.Position;
        BossMoveTo(add.Position);
    }

    private void EndAddChase(bool keepId = false)
    {
        if (!keepId) chaseId = 0;
        if (!chaseHeld) return;
        chaseHeld = false;
        Navmesh.Stop();
        // Give VBM its feet back, unless something else is holding it.
        if (!Halted) Vbm.Set("AIConfig", "ForbidMovement", "false");
    }
}
