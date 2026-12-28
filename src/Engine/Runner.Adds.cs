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
    /// Final Sting, Ixtab/Ah Puch's adds bring Scream and Tornado, Tisiphone eats her Succubus to heal (SuccubusRule)
    /// and her Zombies pin us. On these floors every add comes before the boss, the named ones first.
    /// </summary>
    private static readonly string[] KillAddsFirstBosses = ["Spurge", "Kirtimukha", "Ixtab", "Ah Puch", "Tisiphone"];

    /// <summary>
    /// Bosses whose adds are left alone. Empty now: ignoring Nybeth's Corses meant one was always alive and
    /// hitting us, and they wore us down.
    /// </summary>
    private static readonly string[] IgnoreAddsBosses = [];

    private static readonly string[] UrgentAdds = ["Fanatic Zombie", "Fanatic Succubus", "Palace Hornet", "Hornet"];

    private int AddRankFor(IBattleNpc n, string bossName, ulong bossId, uint bossHp)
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
            if (bossName.Contains("Tisiphone", StringComparison.OrdinalIgnoreCase)
                && name.Contains("Fanatic Succubus", StringComparison.OrdinalIgnoreCase)
                && !SuccubusRule.Kill(GameActions.Role, bossHp, n.CurrentHp)) return -1;
            // Her Zombies: killing each as it spawns took 60-78 kills and 15-20 minutes a fight (about 40 s of every
            // 110 s cycle off the boss), and Blood Rain kills whatever is left. They walk to us anyway: one dies once it
            // is close (it would grab us and root us in the AoEs), not before.
            if (bossName.Contains("Tisiphone", StringComparison.OrdinalIgnoreCase)
                && name.Contains("Fanatic Zombie", StringComparison.OrdinalIgnoreCase)
                && GameActions.Player is { } me && Vector3.Distance(n.Position, me.Position) > 8f + n.HitboxRadius) return -1;
            // Kirtimukha (120) with a tank: one hornet dies, the other is left to its Final Sting, which a tank takes
            // and which kills the hornet itself; every other second goes on the boss. Only while the sting (70% of max
            // HP a wave) is safe to take: HP high and a defensive up by the time it lands; otherwise both die.
            if (bossName.Contains("Kirtimukha", StringComparison.OrdinalIgnoreCase) && GameActions.Role == "Tank"
                && name.Contains("Hornet", StringComparison.OrdinalIgnoreCase)
                && n.GameObjectId != KirtimukhaHornetToKill() && SecondHornetSafe(n)) return -1;
            for (var i = 0; i < UrgentAdds.Length; i++)
                if (name.Contains(UrgentAdds[i], StringComparison.OrdinalIgnoreCase))
                    return 10 + i;
            return 20;
        }
        // Every other boss: adds always die before we go back to the boss. The ones already on us first, then the rest.
        var player = GameActions.Player;
        // Nybeth with a tank: no walking off after each Corse. Chasing them took tanks twice as long as other roles
        // on floor 100, with three times the Corse kills while Nybeth kept raising more. The Corses come to the tank
        // anyway: it never targets them, stays on Nybeth, and its area attacks take them down.
        if (GameActions.Role == "Tank" && bossName.Contains("Nybeth", StringComparison.OrdinalIgnoreCase)) return -1;
        if (player != null && n.TargetObjectId == player.GameObjectId) return 30;
        if (player != null && Vector3.Distance(n.Position, player.Position) < 30f) return 31;
        return -1;
    }

    private DateTime lastHornetCall = DateTime.MinValue;
    private bool lastHornetSafe = true;

    /// <summary>
    /// Whether a tank leaves this hornet to its Final Sting: one hornet a wave dies, the other is always left (going
    /// after it doesn't stop the sting, it only takes time off the boss). Only HP too low to take the sting (70% of
    /// max HP past 100) puts it on the kill list, and then it stays there. The defensives still go up on the sting's
    /// clock (TankMitigation).
    /// </summary>
    private readonly System.Collections.Generic.HashSet<ulong> hornetsToKill = [];
    private const float HornetStingShare = 0.7f;

    private bool SecondHornetSafe(IBattleNpc hornet)
    {
        if (hornetsToKill.Contains(hornet.GameObjectId)) return false;
        var now = DateTime.UtcNow;
        // The sting all but ignores defensives: 70% even with Rampart, Reprisal and Vengeance up. 90% leaves a fifth
        // of the bar after it.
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
            .Select(n => (Npc: n, Rank: AddRankFor(n, bossName, bossId, boss?.CurrentHp ?? 0)))
            .Where(x => x.Rank >= 0 && !(boss is { MaxHp: > 0 } && BossFinish.First((float)boss.CurrentHp / boss.MaxHp, x.Npc.En())))
            .OrderBy(x => x.Rank)
            .ThenBy(x => x.Npc.CurrentHp)
            .ToList();
        var add = ranked.Select(x => x.Npc).FirstOrDefault();
        // Kirtimukha's last hornet is left to sting itself to death: the target stays on the boss, not VBM's nearest.
        // Nybeth with a tank: the same, Nybeth stays the target with Corses around, except under Resolution (VBM aims
        // Heavenly Judge at the wave).
        var nybethTank = bossName.Contains("Nybeth", StringComparison.OrdinalIgnoreCase) && GameActions.Role == "Tank"
                         && !GameActions.Transformed
                         && near.Any(n => n.GameObjectId != boss!.GameObjectId);
        if (add == null && boss != null && (nybethTank || (bossName.Contains("Kirtimukha", StringComparison.OrdinalIgnoreCase) && GameActions.Role == "Tank"
            && near.Any(n => n.En().Contains("Hornet", StringComparison.OrdinalIgnoreCase)))))
        {
            EndAddChase();
            HoldAddFocus(true);
            if (Plugin.TargetManager.Target?.GameObjectId != boss.GameObjectId) Plugin.TargetManager.Target = boss;
            return;
        }
        if (add == null)
        {
            EndAddChase();
            // Nearly dead with adds around: the target is held on the boss. Left to VBM it went to an add again every time we
            // put it back, and tanks took twice as long as they should over Tisiphone's last HP.
            var finishing = boss is { MaxHp: > 0 } && boss.GameObjectId == bossActorId && near.Any(n => n.GameObjectId != boss.GameObjectId
                && BossFinish.First((float)boss.CurrentHp / boss.MaxHp, n.En()));
            HoldAddFocus(finishing);
            if (finishing && Plugin.TargetManager.Target?.GameObjectId != boss!.GameObjectId) Plugin.TargetManager.Target = boss;
            return;
        }
        // One at a time: the add we're on stays the target until it dies, unless a more urgent kind turns up (a bomb, a hornet: ranks under 30). Ordinary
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
    /// Targeting a bomb isn't enough: VBM pokes it from range and it lives to Burst for 72%. Tanks and melee get
    /// on the add they must kill first and stay there.
    /// Only VBM's movement is held (ForbidMovement): the rotation keeps hitting the whole time. A full
    /// Halt clears the preset, and toggling it every second made the "micro-steps" with no damage.
    /// </summary>
    private void ChaseAdd(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleNpc add)
    {
        if (GameActions.Role is not ("Tank" or "Melee")) { EndAddChase(); return; }
        // The Succubus comes to us: VBM keeps its feet, to dodge Tisiphone's attacks.
        if (add.En().Contains("Fanatic Succubus", StringComparison.OrdinalIgnoreCase)) { EndAddChase(); return; }
        // The Giddy Bomb has its own spot (behind it, to knock it into the Godmother): don't fight PushGiddyBomb.
        if (add.En().Contains("Giddy Bomb", StringComparison.OrdinalIgnoreCase)
            || lastBossName.Contains("Godfather", StringComparison.OrdinalIgnoreCase) && add.En().Contains("Lava Bomb", StringComparison.OrdinalIgnoreCase))
        { EndAddChase(); return; }

        // A cast we know hits hard gives VBM its feet back until it's over: held on an add, a line VBM would have
        // dodged (Ah Puch's Entropic Flame, Kirtimukha's Rotten Stench) takes most of our HP. Any cast from the boss
        // itself counts too.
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
        // No time cap: the add stays focused even standing in an AoE (VBM's dodging walked us off the bomb every
        // time). The hold ends when the add dies or another takes priority.

        if (!chaseHeld)
        {
            chaseHeld = true;
            Vbm.Set("AIConfig", "ForbidMovement", "true");
            Note($"Floor {floor}: getting on the {add.En()}.");
        }

        var reach = AddReach(add);
        var puddles = BurningPuddles();
        var burning = puddles.Any(p => !p.Safe(player.Position));
        var dist = Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), new Vector2(add.Position.X, add.Position.Z));
        if (!burning && (dist <= reach || stuckNearAdd))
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
        if (addWalkAt != DateTime.MinValue && Vector3.Distance(addWalkGoal, add.Position) < 1.5f && dist > lastChaseDist - 0.3f && dist < reach + 3f
            && puddles.Count == 0)
        {
            stuckNearAdd = true;
            return;
        }
        lastChaseDist = dist;
        addWalkAt = now;
        addWalkGoal = add.Position;
        if (puddles.Count > 0 && DodgeSpot.WayTo(player.Position, add.Position, reach, 60f,
                s => GameActions.FlatDistance(s, add.Position) <= reach && puddles.All(p => p.Safe(s)), puddles) is { } way)
        {
            ownBossMoveUntil = now + TimeSpan.FromSeconds(4);
            Navmesh.Follow(way);
        }
        else BossMoveTo(add.Position);
    }

    /// <summary>Melee range is 3y from the edge of the target's hitbox; a bit inside it.</summary>
    private static float AddReach(IBattleNpc add) => add.HitboxRadius + 2.5f;

    private const uint AncientEruptionPuddle = 0x1E8EA9;

    /// <summary>Ah Puch's Ancient Eruption leaves a 4y puddle for over 20 s: a second in it is Bleeding for 70% of max HP.</summary>
    private static System.Collections.Generic.List<DodgeSpot.Zone> BurningPuddles()
        => Plugin.ObjectTable.Where(o => o.BaseId == AncientEruptionPuddle && !Spent(o))
            .Select(o => new DodgeSpot.Zone(o.Position, 4.2f, StayIn: false)).ToList();

    /// <summary>The puddle's object stays a while after it has burned out.</summary>
    private static bool Spent(IGameObject o) => ((FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)o.Address)->EventState == 7;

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
