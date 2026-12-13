using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// What VBM's solo play doesn't do on the title bosses that ended runs (sources: Maygi's PotD handbook,
/// the Console Games Wiki):
/// - Gudanna (80): at 17% Ecliptic Meteor hits for 80% of max HP. Be above that when it lands.
/// - The Godmother (90): Massive Burst hits for 99% of max HP, mitigation doesn't help. The Giddy Bomb
///   she summons during it stuns her if it's pushed into her: every hit knocks it away from the hitter,
///   so stand on the far side of the bomb and hit it. A Lava Bomb (80% of max HP) is killed first.
/// - Nybeth Obdilord (100): his adds come back when killed, so the boss is the target; Doom is a
///   room-wide cone: stand right on him.
/// </summary>
public sealed unsafe partial class Runner
{
    /// <summary>Big hits by name, with the share of max HP they take.</summary>
    private static readonly (string Name, float Share)[] BigHits =
    [
        ("Ecliptic Meteor", 0.80f),   // Gudanna 80 (Maygi: 80% max HP), Dendainsonne 180 repeats it from 15%
        ("Massive Burst", 0.99f),     // Godmother 90 / Godfather 190, mitigation doesn't help
        ("Blood Rain", 0.65f),        // Tisiphone 150, after eating her Succubus
        ("Fear Itself", 0.65f),       // Ningishzida 30 / Alfard 130: safe only on the boss
        ("Shadow Flare", 0.55f),      // Ixtab 40 / Ah Puch 140, room-wide
        ("Scream", 0.5f),             // Ixtab 40 / Ah Puch 140, when adds are left up
        ("World of Pain", 0.55f),     // Nybeth 100, room-wide
        ("Black Honeymoon", 0.6f),    // Edda 50, more with every rune lit
        ("Aeroblast", 0.4f),          // Deathgaze 10 / Alicanto 110, room-wide
    ];

    private DateTime lastTactic = DateTime.MinValue;
    private bool pushingBomb;

    /// <summary>In a boss fight, every tick.</summary>
    private void BossTactics(DateTime now)
    {
        if (now - lastTactic < TimeSpan.FromSeconds(0.2)) return;
        lastTactic = now;
        var player = GameActions.Player;
        if (player == null || GameActions.IsDead) { EndBombPush(); return; }

        var enemies = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && Vector3.Distance(n.Position, player.Position) < 50f)
            .ToList();
        var boss = enemies.FirstOrDefault(n => n.GameObjectId == bossActorId)
                   ?? enemies.OrderByDescending(n => n.MaxHp).FirstOrDefault();
        if (boss == null) { EndBombPush(); return; }

        BraceForBigHits(now, enemies, boss);
        if (PushGiddyBomb(now, player, enemies, boss)) return;
        HugNybeth(now, player, boss);
    }

    /// <summary>A big hit on its way: drink up to above it; a tank's invulnerability at the end if that's not enough.</summary>
    private void BraceForBigHits(DateTime now, System.Collections.Generic.List<IBattleNpc> enemies, IBattleNpc boss)
    {
        var hp = GameActions.HpRatio;

        // Gudanna: under ~20% the Meteor is next, top up early (potion cooldown is 15s+).
        // Gudanna: Ecliptic Meteor at 17%; Dendainsonne: again and again from 15%, every 9-10s.
        var bossName = boss.Name.TextValue;
        var meteorBoss = bossName.Contains("Gudanna", StringComparison.OrdinalIgnoreCase)
                         || bossName.Contains("Dendainsonne", StringComparison.OrdinalIgnoreCase);
        if (meteorBoss && boss.MaxHp > 0 && (float)boss.CurrentHp / boss.MaxHp < 0.22f && hp < 0.88f)
            TryPotion(now, "Ecliptic Meteor comes at 15-17%");

        foreach (var n in enemies)
        {
            if (!n.IsCasting || n.CastActionId == 0) continue;
            var name = ActionName(n.CastActionId);
            var hit = BigHits.FirstOrDefault(b => name.Equals(b.Name, StringComparison.OrdinalIgnoreCase));
            // What the guides say, or what we measured ourselves, whichever is worse.
            var share = Math.Max(hit.Name == null ? 0f : hit.Share, (float)Brain.ExpectedHit(name));
            if (share < 0.15f) continue;
            if (hp < share + 0.08f)
                TryPotion(now, $"{name} incoming, {share:P0} of max HP");
        }
    }

    /// <summary>The Godmother's Giddy Bomb: stand behind it (bomb between us and her) and let VBM hit it.</summary>
    private bool PushGiddyBomb(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player,
        System.Collections.Generic.List<IBattleNpc> enemies, IBattleNpc boss)
    {
        var bomb = enemies.FirstOrDefault(n => n.IsTargetable && n.CurrentHp > 0
                                               && n.Name.TextValue.Contains("Giddy Bomb", StringComparison.OrdinalIgnoreCase));
        if (bomb == null || bomb.GameObjectId == boss.GameObjectId) { EndBombPush(); return false; }

        var b = new Vector2(bomb.Position.X, bomb.Position.Z);
        var o = new Vector2(boss.Position.X, boss.Position.Z);
        var gap = Vector2.Distance(b, o) - boss.HitboxRadius;
        if (gap < 0.5f) { EndBombPush(); return false; } // in her hitbox already

        // Where to stand: on the line boss -> bomb, past the bomb.
        var dir = Vector2.Normalize(b - o);
        var spot2 = b + dir * (bomb.HitboxRadius + 2f);
        var spot = new Vector3(spot2.X, player.Position.Y, spot2.Y);
        var me = new Vector2(player.Position.X, player.Position.Z);
        var fromBomb = me - b;
        var behind = fromBomb.LengthSquared() > 0.01f && Vector2.Dot(Vector2.Normalize(fromBomb), dir) > 0.6f
                     && fromBomb.Length() < bomb.HitboxRadius + 4f;

        // A spot we can't reach (off the floor, past the lava): after 6s of walking, just kill it.
        if (bombGaveUp == bomb.GameObjectId) { EndBombPush(); return false; }
        if (bombId != bomb.GameObjectId) { bombId = bomb.GameObjectId; bombWalkSince = DateTime.MinValue; }
        if (!behind && bombWalkSince != DateTime.MinValue && now - bombWalkSince > TimeSpan.FromSeconds(6))
        {
            bombGaveUp = bomb.GameObjectId;
            Note($"Floor {floor}: can't get behind the Giddy Bomb, killing it instead.");
            EndBombPush();
            return false;
        }

        if (Plugin.TargetManager.Target?.GameObjectId != bomb.GameObjectId)
            Plugin.TargetManager.Target = bomb;
        if (!pushingBomb)
        {
            pushingBomb = true;
            Note($"Floor {floor}: Giddy Bomb up, pushing it into {boss.Name.TextValue} to stun her.");
        }

        if (!behind)
        {
            if (bombWalkSince == DateTime.MinValue) bombWalkSince = now;
            // Walk round it: VBM held (no hits from the wrong side, no walking us back to the front).
            Halt("giddy bomb", true);
            // Floor 90: re-sent every 0.2s while vnavmesh was idle short of the spot, a stutter on
            // the spot. A new path only when the spot moved or the last one had time to run.
            if (now - bombWalkAt > TimeSpan.FromSeconds(1.5) || Vector3.Distance(bombWalkGoal, spot) > 1.5f)
            {
                bombWalkAt = now;
                bombWalkGoal = spot;
                Navmesh.MoveTo(spot);
            }
        }
        else
        {
            bombWalkSince = DateTime.MinValue;
            if (Navmesh.Busy) Navmesh.Stop();
            // Floor 90 (attempt 7): a full release let VBM walk us off the line and the bomb never
            // reached her. Rotation back on, feet still held: each hit knocks it toward her.
            Halt("giddy bomb", false);
            if (!Halted) Vbm.Set("AIConfig", "ForbidMovement", "true");
        }
        return true;
    }

    private ulong bombId;
    private ulong bombGaveUp;
    private DateTime bombWalkSince = DateTime.MinValue;

    private Vector3 bombWalkGoal;
    private DateTime bombWalkAt = DateTime.MinValue;

    private void EndBombPush()
    {
        if (!pushingBomb) return;
        pushingBomb = false;
        Halt("giddy bomb", false);
        if (!Halted) Vbm.Set("AIConfig", "ForbidMovement", "false");
    }

    private DateTime lastHug = DateTime.MinValue;

    private static bool AddsUp(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleNpc boss)
        => Plugin.ObjectTable.OfType<IBattleNpc>().Any(n => n.GameObjectId != boss.GameObjectId && !n.IsDead && n.CurrentHp > 0
                                                           && n.IsTargetable && GameActions.IsEnemy(n)
                                                           && Vector3.Distance(n.Position, player.Position) < 30f);

    /// <summary>Nybeth: the boss is the target (adds come back), and right on him when Doom is cast.</summary>
    private void HugNybeth(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleNpc boss)
    {
        if (!boss.Name.TextValue.Contains("Nybeth", StringComparison.OrdinalIgnoreCase)) return;
        var doom = boss.IsCasting && ActionName(boss.CastActionId).Equals("Doom", StringComparison.OrdinalIgnoreCase);
        // The boss is the target only when no add is up (FocusPriorityAdds picks those) or Doom is coming.
        if ((doom || chaseId == 0 && !AddsUp(player, boss))
            && Plugin.TargetManager.Target?.GameObjectId != boss.GameObjectId && now - lastHug > TimeSpan.FromSeconds(1))
        {
            lastHug = now;
            Plugin.TargetManager.Target = boss;
        }
        if (doom && Vector3.Distance(player.Position, boss.Position) > boss.HitboxRadius + 1.5f && !Navmesh.Busy)
        {
            Navmesh.MoveTo(boss.Position);
            Note($"Floor {floor}: Doom coming, getting right on {boss.Name.TextValue}.");
        }
    }
}
