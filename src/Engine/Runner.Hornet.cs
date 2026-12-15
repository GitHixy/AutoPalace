using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using AutoPalace.Ipc;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Hornets' Final Sting: no cast bar, most of our HP (99% on a Dancer, floor 109, attempt 23). The bestiary:
/// it can be outranged, and the hornet keeps trying until it lands or dies. So a hornet in the fight is the
/// target until it's dead, and jobs that can fight from range (ranged, casters, healers) stay out of its reach.
/// </summary>
public sealed partial class Runner
{
    private bool hornetHeld;
    private DateTime lastHornetMove = DateTime.MinValue;
    private DateTime lastHornetTarget = DateTime.MinValue;
    private readonly System.Collections.Generic.HashSet<ulong> hornetsAnnounced = [];

    private static bool IsHornet(IBattleNpc n) => n.Name.TextValue.Contains("Hornet", StringComparison.OrdinalIgnoreCase);

    private void KeepFromHornets(DateTime now)
    {
        var player = GameActions.Player;
        if (player == null || GameActions.IsDead || Snap.IsBossFloor || !GameActions.InCombat
            || GameActions.HasStatus(Ids.Transfigured) || dodgeHeld)
        { EndHornet(); return; }

        var hornets = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && n.IsTargetable && IsHornet(n)
                        && (n.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0
                        && Vector3.Distance(n.Position, player.Position) < 35f)
            .OrderBy(n => Vector3.Distance(n.Position, player.Position))
            .ToList();
        if (hornets.Count == 0) { EndHornet(); return; }
        var hornet = hornets[0];

        // Dead first.
        if (now - lastHornetTarget > TimeSpan.FromSeconds(0.5))
        {
            lastHornetTarget = now;
            if (Plugin.TargetManager.Target is not IBattleNpc t || !IsHornet(t) || t.IsDead)
                Plugin.TargetManager.Target = hornet;
        }

        var role = player.ClassJob.Value.Role;
        var ranged = role is 3 or 4;
        if (hornetsAnnounced.Add(hornet.GameObjectId))
            Note($"Floor {floor}: {hornet.Name.TextValue} in the fight (Final Sting): killing it first{(ranged ? ", from out of its reach" : string.Empty)}.");
        if (!ranged) { EndHornet(); return; }

        var to = player.Position - hornet.Position;
        to.Y = 0;
        var dist = to.Length();
        var reach = hornet.HitboxRadius + 7f;
        if (dist >= reach)
        {
            // Out of reach: stay put and shoot. Too far for the rotation: come back in a bit.
            if (dist > hornet.HitboxRadius + 22f) { EndHornet(); return; }
            if (hornetHeld && Navmesh.Busy) Navmesh.Stop();
            HoldHornet();
            return;
        }

        HoldHornet();
        if (now - lastHornetMove < TimeSpan.FromSeconds(0.4)) return;
        lastHornetMove = now;
        var dir = dist > 0.5f ? to / dist : new Vector3(MathF.Sin(player.Rotation), 0, MathF.Cos(player.Rotation));
        var goal = hornet.Position + dir * (hornet.HitboxRadius + 12f);
        // Straight back blocked by a wall or a sleeping pack: try sideways.
        var zones = SleepingZones(player.Position, goal);
        if (zones.Any(z => InZone(z, goal)))
        {
            var side = new Vector3(-dir.Z, 0, dir.X);
            goal = hornet.Position + Vector3.Normalize(dir + side) * (hornet.HitboxRadius + 12f);
        }
        BossMoveTo(goal, 1.5f);
    }

    private void HoldHornet()
    {
        if (hornetHeld) return;
        hornetHeld = true;
        Vbm.Set("AIConfig", "ForbidMovement", "true");
    }

    private void EndHornet()
    {
        if (!hornetHeld) return;
        hornetHeld = false;
        Navmesh.Stop();
        if (!Halted && !chaseHeld && !dragHeld && !dodgeHeld) Vbm.Set("AIConfig", "ForbidMovement", "false");
    }
}
