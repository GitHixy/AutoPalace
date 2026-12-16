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
    private Vector3 lureSpot;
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
        if (player == null || Snap.IsBossFloor || behindSchedule || !(Plan?.OpenChests ?? false)
            || GameActions.HasStatus(Ids.Transfigured) || GameActions.InCombat)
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
        var guard = guards.OrderBy(n => Vector3.Distance(n.Position, player.Position)).First();
        if (lureTarget != guard.GameObjectId)
        {
            lureTarget = guard.GameObjectId;
            lureSince = now;
            lureAtSpotSince = DateTime.MinValue;
            if (LureSpot(player.Position, guard, guards) is not { } spot)
            {
                packedCoffersLeft.Add(coffer.GameObjectId);
                Note($"Floor {floor}: {guards.Count} monsters asleep around a coffer and no clear spot to pull one from, leaving it.");
                EndLure();
                return false;
            }
            lureSpot = spot;
            Note($"Floor {floor}: {guards.Count} monsters asleep around a coffer, pulling {guard.Name.TextValue} out on its own first.");
        }

        // Too long on one: something's in the way (a wall, no line of sight). Leave the coffer.
        if (now - lureSince > TimeSpan.FromSeconds(25))
        {
            packedCoffersLeft.Add(coffer.GameObjectId);
            Note($"Floor {floor}: couldn't pull {guard.Name.TextValue} out, leaving the coffer.");
            EndLure();
            return false;
        }

        SetStep(Phase.Exploring, $"Floor {floor}: pulling {guard.Name.TextValue} out of the pack");
        watchSince = DateTime.MinValue;
        areaSince = DateTime.MinValue;

        if (Vector3.Distance(player.Position, lureSpot) > 2.5f)
        {
            // Walking there: VBM off, vnavmesh round traps and sleepers.
            Halt("lure", true);
            if (!Navmesh.Busy && safeTask == null && ActionReady(1.5))
                SafeMoveTo(lureSpot, "the pulling spot", now, optional: true);
            return true;
        }

        // There: VBM back on with its feet held and a target that sticks; its rotation opens on the monster.
        if (lureAtSpotSince == DateTime.MinValue) lureAtSpotSince = now;
        if (Navmesh.Busy) Navmesh.Stop();
        Halt("lure", false);
        if (!lureHeld)
        {
            lureHeld = true;
            SetFocus(true);
            Vbm.Set("AIConfig", "ForbidMovement", "true");
        }
        if (Plugin.TargetManager.Target?.GameObjectId != guard.GameObjectId)
            Plugin.TargetManager.Target = guard;
        // Nothing landed in 10s at the spot (out of sight from here): leave the coffer.
        if (now - lureAtSpotSince > TimeSpan.FromSeconds(10))
        {
            packedCoffersLeft.Add(coffer.GameObjectId);
            Note($"Floor {floor}: {guard.Name.TextValue} couldn't be hit from outside the pack, leaving the coffer.");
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

    /// <summary>About 20y from the guard, on our side of it, clear of every other sleeper's reach, on the mesh.</summary>
    private Vector3? LureSpot(Vector3 from, IBattleNpc guard, List<IBattleNpc> guards)
    {
        var to = from - guard.Position;
        to.Y = 0;
        if (to.LengthSquared() < 0.01f) return null;
        to = Vector3.Normalize(to);
        var others = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => n.GameObjectId != guard.GameObjectId && GameActions.IsEnemy(n) && !n.IsDead && n.IsTargetable
                        && n.CurrentHp > 0 && !InFight(n) && Vector3.Distance(n.Position, guard.Position) < 50f)
            .ToList();
        foreach (var length in new[] { LureDistance, LureDistance - 3f, LureDistance + 3f })
            foreach (var degrees in new[] { 0f, 25f, -25f, 50f, -50f })
            {
                var rad = degrees * MathF.PI / 180f;
                var dir = new Vector3(to.X * MathF.Cos(rad) - to.Z * MathF.Sin(rad), 0, to.X * MathF.Sin(rad) + to.Z * MathF.Cos(rad));
                var spot = guard.Position + dir * (guard.HitboxRadius + length);
                spot.Y = from.Y;
                if (others.Any(n => Vector3.Distance(spot, n.Position) < n.HitboxRadius + AggroReach + 4f)) continue;
                if (!Navmesh.OnMesh(spot)) continue;
                return spot;
            }
        return null;
    }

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
        lureAtSpotSince = DateTime.MinValue;
        Halt("lure", false);
        if (!lureHeld) return;
        lureHeld = false;
        if (!Halted && !chaseHeld && !dragHeld && !dodgeHeld && !hornetHeld) Vbm.Set("AIConfig", "ForbidMovement", "false");
        if (!GameActions.InCombat) SetFocus(false);
    }
}
