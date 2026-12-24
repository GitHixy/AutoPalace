using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Out from behind Gudanna's (80) and Dendainsonne's (180) tornado before it starts to hit. The recorded fights: first hit 7.6 s
/// after the cast begins, Thunderbolt at 10 s, 22-24% of max HP a hit on everyone but tanks.
/// </summary>
public sealed unsafe partial class Runner
{
    private const uint TornadoObject = 0x18F0;
    private const double TornadoHitsAfter = 7.5;

    private DateTime tornadoCastAt = DateTime.MinValue;
    private Vector2 tornadoCastTo;
    private DateTime tornadoWalkAt = DateTime.MinValue;
    private Vector2 tornadoWalkTo;
    private bool tornadoHeld;

    private void OutFromBehindTornado(DateTime now, IPlayerCharacter player, IBattleNpc boss)
    {
        Vector2? arena = boss.En() switch
        {
            var n when n.Contains("Gudanna", StringComparison.OrdinalIgnoreCase) => new(-300, -220),
            var n when n.Contains("Dendainsonne", StringComparison.OrdinalIgnoreCase) => new(-300, -300),
            _ => null,
        };
        if (arena is not { } centre || GameActions.Role == "Tank") return;

        if (boss.IsCasting)
        {
            // Whatever it casts, the dodge is VBM's.
            EndTornadoWalk();
            if (!ActionName(boss.CastActionId).Equals("Charybdis", StringComparison.OrdinalIgnoreCase)) return;
            var cast = ((FFXIVClientStructs.FFXIV.Client.Game.Character.BattleChara*)boss.Address)->GetCastInfo();
            if (cast == null) return;
            if (now - tornadoCastAt > TimeSpan.FromSeconds(5)) tornadoCastAt = now;
            tornadoCastTo = new(cast->TargetLocation.X, cast->TargetLocation.Z);
            return;
        }

        var me = new Vector2(player.Position.X, player.Position.Z);
        if (tornadoHeld)
        {
            if (Vector2.Distance(me, tornadoWalkTo) < 1.5f || now - tornadoWalkAt > TimeSpan.FromSeconds(4)) EndTornadoWalk();
            return;
        }
        var since = (now - tornadoCastAt).TotalSeconds;
        if (since > TornadoHitsAfter - 2 || tornadoWalkAt > tornadoCastAt || dodgeHeld || Halted) return;

        List<Vector2> tornadoes = [tornadoCastTo];
        tornadoes.AddRange(Plugin.ObjectTable.Where(o => o.BaseId == TornadoObject).Select(o => new Vector2(o.Position.X, o.Position.Z)));
        if (OpenSideRule.Spot(me, new(boss.Position.X, boss.Position.Z), boss.HitboxRadius, centre, tornadoes) is not { } open) return;
        tornadoWalkAt = now;
        tornadoWalkTo = open;
        tornadoHeld = true;
        Vbm.Set("AIConfig", "ForbidMovement", "true");
        BossMoveTo(new(open.X, player.Position.Y, open.Y));
        Note($"Floor {floor}: the tornado shuts us in against the wall, round to {boss.En()}'s open side before it starts.");
    }

    private void EndTornadoWalk()
    {
        if (!tornadoHeld) return;
        tornadoHeld = false;
        Navmesh.Stop();
        if (!Halted && !chaseHeld && !hornetHeld && !dodgeHeld) Vbm.Set("AIConfig", "ForbidMovement", "false");
    }
}
