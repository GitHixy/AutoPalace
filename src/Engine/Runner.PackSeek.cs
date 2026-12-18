using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// A tank taking packs walks to the next group of sleeping monsters instead of the next monster (user: "go toward
/// the groups"). Out of combat VBM heads for the closest monster, so a lone one in front of a group of three made a
/// one-at-a-time fight, then another for the group. Most of the floor is in the object table within seconds of
/// arriving (82% of monsters in the first 5 s, 593 recorded maps), so the groups are picked from what's in sight.
/// Only when the closest monster is on its own and a group is not much farther; never dangerous monsters, Wraiths
/// or Mimics (nor groups with one), and only with HP and both defensives ready. VBM is held while we walk there and
/// gets the fight back as soon as something wakes.
/// </summary>
public sealed partial class Runner
{
    private const float PackRadius = 10f;
    private ulong seekTarget;
    private DateTime seekSince = DateTime.MinValue;
    private DateTime seekProgressAt = DateTime.MinValue;
    private DateTime seekWalkAt = DateTime.MinValue;
    private DateTime seekNextLook = DateTime.MinValue;
    private float seekBest = float.MaxValue;
    private int seekFloor;
    private readonly HashSet<ulong> seekSkip = [];

    /// <summary>True while walking to a group (the rest of the exploring waits).</summary>
    private bool SeekPack(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player)
    {
        if (seekFloor != floor) { seekFloor = floor; seekSkip.Clear(); EndSeek(); }
        if (Plan is not { MaxPull: > 0 } || Snap.PassageActive || floorOverdue || behindSchedule
            || GameActions.HpRatio < 0.9f || dodgeHeld || lookingAway)
        {
            EndSeek();
            return false;
        }

        var target = seekTarget == 0 ? null : Plugin.ObjectTable.OfType<IBattleNpc>()
            .FirstOrDefault(n => n.GameObjectId == seekTarget && !n.IsDead && n.CurrentHp > 0 && !InFight(n));
        if (target == null)
        {
            if (seekTarget != 0) EndSeek();
            if (now < seekNextLook) return false;
            seekNextLook = now.AddSeconds(2);
            if (TankPullNow() < 2) return false;
            target = PickPack(player, out var size, out var nearest);
            if (target == null) return false;
            seekTarget = target.GameObjectId;
            seekSince = seekProgressAt = now;
            seekBest = float.MaxValue;
            Note($"Floor {floor}: a group of {size} asleep {Vector3.Distance(target.Position, player.Position):F0} y away "
                 + $"(the closest monster, {nearest:F0} y, is on its own): going there first.");
        }

        var d = Vector3.Distance(target.Position, player.Position) - target.HitboxRadius;
        // Close enough to wake them: VBM takes it from here.
        if (d < AggroReach - 1f)
        {
            EndSeek();
            return false;
        }
        if (d < seekBest - 1f) { seekBest = d; seekProgressAt = now; }
        if (now - seekProgressAt > TimeSpan.FromSeconds(4) || now - seekSince > TimeSpan.FromSeconds(25))
        {
            Note($"Floor {floor}: no way to the group around {target.Name.TextValue}, back to the closest monster.");
            seekSkip.Add(seekTarget);
            EndSeek();
            return false;
        }
        SetStep(Phase.Exploring, $"Floor {floor}: to the group around {target.Name.TextValue}");
        watchSince = DateTime.MinValue;
        areaSince = DateTime.MinValue;
        Halt("pack", true);
        if (!Navmesh.Busy && !SafeNavBusy && safeWaitFor == null && now - seekWalkAt > TimeSpan.FromSeconds(1))
        {
            seekWalkAt = now;
            SafeMoveTo(target.Position, "the group to pull", now, optional: true);
        }
        return true;
    }

    /// <summary>
    /// The group worth walking to: two or more safe sleepers within 10 y of each other, scored by distance less
    /// 12 y for every monster beyond the first. Null when the closest monster already has company (VBM walks into
    /// that group anyway) or no group is within 25 y more than the closest monster.
    /// </summary>
    private IBattleNpc? PickPack(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, out int size, out float nearest)
    {
        size = 0;
        nearest = 0;
        var all = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && n.IsTargetable
                        && Math.Abs(n.Position.Y - player.Position.Y) < 6f && Vector3.Distance(n.Position, player.Position) < 70f)
            .ToList();
        if (all.Count < 2) return null;
        bool Risky(IBattleNpc n) => Brain.IsDangerous(n.BaseId)
                                    || n.Name.TextValue.EndsWith("Wraith", StringComparison.OrdinalIgnoreCase)
                                    || n.Name.TextValue.Contains("Mimic", StringComparison.OrdinalIgnoreCase);
        var closest = all.OrderBy(n => Vector3.Distance(n.Position, player.Position)).First();
        nearest = Vector3.Distance(closest.Position, player.Position);
        if (InFight(closest)) return null;
        if (all.Count(o => o.GameObjectId != closest.GameObjectId && Vector3.Distance(o.Position, closest.Position) < PackRadius) > 0)
            return null;

        IBattleNpc? best = null;
        var bestScore = float.MaxValue;
        foreach (var n in all)
        {
            if (seekSkip.Contains(n.GameObjectId) || InFight(n) || Risky(n) || n.GameObjectId == closest.GameObjectId) continue;
            var group = all.Where(o => Vector3.Distance(o.Position, n.Position) < PackRadius).ToList();
            if (group.Count < 2 || group.Count > Math.Max(2, TankPullNow()) || group.Any(o => o.GameObjectId != n.GameObjectId && (Risky(o) || InFight(o)))) continue;
            if (all.Any(o => Brain.IsDangerous(o.BaseId) && Vector3.Distance(o.Position, n.Position) < 12f + PackRadius / 2)) continue;
            var dist = Vector3.Distance(n.Position, player.Position);
            if (dist > nearest + 25f) continue;
            var score = dist - 12f * (group.Count - 1);
            if (score < bestScore) { bestScore = score; best = n; size = group.Count; }
        }
        return best;
    }

    private void EndSeek()
    {
        if (seekTarget != 0 && Navmesh.Busy && !GameActions.InCombat) Navmesh.Stop();
        seekTarget = 0;
        Halt("pack", false);
    }
}
