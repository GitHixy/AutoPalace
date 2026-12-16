using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using AutoPalace.Ipc;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// A coffer in a room full of sleeping monsters (user idea): VBM walks straight in for it and wakes the lot.
/// Three or more asleep around the nearest coffer, and:
/// - ranged jobs and healers pull them out one at a time: a spot about 20y from the nearest one, clear of the
///   others' reach, the target set on it, VBM's movement held until it comes over; the fight happens out there;
/// - tanks and melee have no ranged pull the game takes reliably (Runner.CombatStuck): that coffer is left.
/// </summary>
public sealed partial class Runner
{
    private const int PackSize = 3;
    private const float GuardRadius = 14f;
    private const float LureDistance = 20f;

    private readonly HashSet<ulong> packedCoffersLeft = [];
    private bool chestsBlocked;
    private ulong lureTarget;
    private DateTime lureTick = DateTime.MinValue;
    private DateTime lureProgressAt = DateTime.MinValue;
    private DateTime lureWalkAt = DateTime.MinValue;
    private float lureBest = float.MaxValue;
    private DateTime lureSince = DateTime.MinValue;
    private DateTime lureAtSpotSince = DateTime.MinValue;
    private bool lureHeld;
    private int lureFloor;

    private static bool IsCoffer(IGameObject o)
        => o.IsTargetable && (o.ObjectKind == ObjectKind.Treasure
                              || o.ObjectKind == ObjectKind.EventObj && o.BaseId is Ids.SilverCoffer or Ids.GoldCoffer);

    /// <summary>Out of combat on an ordinary floor: true while pulling a monster out of a coffer's room.</summary>
    private bool PackedCoffer(DateTime now)
    {
        var player = GameActions.Player;
        if (lureFloor != floor)
        {
            lureFloor = floor;
            packedCoffersLeft.Clear();
            EndLure();
            BlockChests(false);
        }
        // The Cairn's coffer walk has its own way there (and skips guarded coffers): not both at once.
        if (player == null || Snap.IsBossFloor || behindSchedule || !(Plan?.OpenChests ?? false)
            || GameActions.HasStatus(Ids.Transfigured) || GameActions.InCombat || cairnCoffer != 0)
        {
            EndLure();
            return false;
        }

        var coffer = Plugin.ObjectTable
            .Where(o => IsCoffer(o) && Vector3.Distance(o.Position, player.Position) < 40f)
            .OrderBy(o => Vector3.Distance(o.Position, player.Position))
            .FirstOrDefault();
        if (coffer == null) { EndLure(); BlockChests(false); return false; }

        var guards = SleepersAround(coffer.Position, GuardRadius);
        if (guards.Count < PackSize)
        {
            EndLure();
            BlockChests(packedCoffersLeft.Contains(coffer.GameObjectId));
            return false;
        }

        // Tanks and melee, or a pack we couldn't pull from: leave the coffer.
        var canLure = player.ClassJob.Value.Role is 3 or 4 && Vbm.HasFocusPreset;
        if (!canLure || packedCoffersLeft.Contains(coffer.GameObjectId))
        {
            if (packedCoffersLeft.Add(coffer.GameObjectId))
                Note($"Floor {floor}: a coffer with {guards.Count} monsters asleep around it, leaving it.");
            EndLure();
            BlockChests(true);
            return false;
        }

        // Keep VBM away from the coffer while we pull: it would walk straight in.
        BlockChests(true);
        // The one we're after stays the one (walking round, another may get closer for a moment).
        var guard = guards.FirstOrDefault(n => n.GameObjectId == lureTarget)
                    ?? guards.OrderBy(n => Vector3.Distance(n.Position, player.Position)).First();
        // Time spent recovering HP in between doesn't count against the pull.
        if (lureTick != DateTime.MinValue && now - lureTick > TimeSpan.FromSeconds(2))
        {
            lureSince += now - lureTick;
            lureProgressAt = now;
        }
        lureTick = now;
        if (lureTarget != guard.GameObjectId)
        {
            lureTarget = guard.GameObjectId;
            lureSince = now;
            lureAtSpotSince = DateTime.MinValue;
            lureBest = float.MaxValue;
            lureProgressAt = now;
            Note($"Floor {floor}: {guards.Count} monsters asleep around a coffer, pulling {guard.Name.TextValue} out on its own first.");
        }

        SetStep(Phase.Exploring, $"Floor {floor}: pulling {guard.Name.TextValue} out of the pack");
        watchSince = DateTime.MinValue;
        areaSince = DateTime.MinValue;

        // Close enough to hit it, and clear of the others' reach: pull from right here. Floor 86 (attempt 29): a spot
        // worked out 20y away in a straight line sat behind a wall, and we stood there halted for 37s.
        var reachToGuard = Vector3.Distance(player.Position, guard.Position) - guard.HitboxRadius;
        var clearHere = !SleepersAround(player.Position, AggroReach + 3f).Any(n => n.GameObjectId != guard.GameObjectId);
        if (lureAtSpotSince == DateTime.MinValue && (reachToGuard > LureDistance + 2f || !clearHere))
        {
            if (!clearHere && reachToGuard <= LureDistance + 2f)
            {
                packedCoffersLeft.Add(coffer.GameObjectId);
                Note($"Floor {floor}: no spot to pull {guard.Name.TextValue} from without waking the others, leaving the coffer.");
                EndLure();
                return false;
            }
            // Walk toward it along the real path (round walls and traps) until it's in reach.
            if (reachToGuard < lureBest - 1f) { lureBest = reachToGuard; lureProgressAt = now; }
            if (now - lureProgressAt > TimeSpan.FromSeconds(5) || now - lureSince > TimeSpan.FromSeconds(30))
            {
                packedCoffersLeft.Add(coffer.GameObjectId);
                Note($"Floor {floor}: no way to get {guard.Name.TextValue} in reach, leaving the coffer.");
                EndLure();
                return false;
            }
            Halt("lure", true);
            if (!Navmesh.Busy && safeTask == null && safeWaitFor == null && now - lureWalkAt > TimeSpan.FromSeconds(1))
            {
                lureWalkAt = now;
                SafeMoveTo(guard.Position, "the pack's nearest monster", now, optional: true);
            }
            return true;
        }

        // In reach: stop, VBM back on with its feet held and a target that sticks; its rotation opens on the monster.
        if (lureAtSpotSince == DateTime.MinValue)
        {
            lureAtSpotSince = now;
            Navmesh.Stop();
            safeTask = null;
            bestPath = null;
        }
        Halt("lure", false);
        if (!lureHeld)
        {
            lureHeld = true;
            SetFocus(true);
            Vbm.Set("AIConfig", "ForbidMovement", "true");
        }
        if (Plugin.TargetManager.Target?.GameObjectId != guard.GameObjectId)
            Plugin.TargetManager.Target = guard;
        // Nothing landed in 8s (no line of sight from here): leave the coffer.
        if (now - lureAtSpotSince > TimeSpan.FromSeconds(8))
        {
            packedCoffersLeft.Add(coffer.GameObjectId);
            Note($"Floor {floor}: {guard.Name.TextValue} couldn't be hit from out here, leaving the coffer.");
            EndLure();
            return false;
        }
        return true;
    }

    private List<IBattleNpc> SleepersAround(Vector3 at, float radius)
        => Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.IsTargetable && n.CurrentHp > 0 && !InFight(n)
                        && Vector3.Distance(n.Position, at) < radius + n.HitboxRadius)
            .ToList();

    private void BlockChests(bool on)
    {
        // Sent every time (Vbm.Set skips repeats): a new plan mid-floor puts the coffers back on.
        Vbm.SetChests(!on && (Plan?.OpenChests ?? false));
        if (chestsBlocked == on) return;
        chestsBlocked = on;
        Plugin.Log.Debug("Floor {Floor}: coffers {State}", floor, on ? "off (a pack guards the nearest)" : "back on");
    }

    private void EndLure()
    {
        lureTarget = 0;
        lureTick = DateTime.MinValue;
        lureAtSpotSince = DateTime.MinValue;
        Halt("lure", false);
        if (!lureHeld) return;
        lureHeld = false;
        if (!Halted && !chaseHeld && !dragHeld && !dodgeHeld && !hornetHeld) Vbm.Set("AIConfig", "ForbidMovement", "false");
        if (!GameActions.InCombat) SetFocus(false);
    }
}
