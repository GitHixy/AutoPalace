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
        LeaveTransformation(now, player, boss);
        BossPomanders(now, player, enemies, boss);
        JudgeCorpses(now, player, enemies, boss);
        if (PushGiddyBomb(now, player, enemies, boss)) return;
        HugNybeth(now, player, boss);
        LeadOutOfDouse(now, player, boss);
        OutFromBehindTornado(now, player, boss);
        if (!tornadoHeld) OutOfMeteorFront(now, player, boss);
    }

    // ------------------------------------------------------------------ Yaquaru 70 / Yulunggu 170

    /// <summary>Boss and walk together: it only starts after us 3 s after the cast.</summary>
    private static readonly TimeSpan DouseWalk = TimeSpan.FromSeconds(11);

    private DateTime douseAt = DateTime.MinValue;
    private Vector2 dousePuddle;
    private Vector2 douseGoal;
    private bool douseHeld;

    /// <summary>
    /// Douse leaves a puddle that hastes the boss (and on 170 makes it hit harder). Far enough away for it to follow all
    /// the way out, and there until it has: let go of before, VBM walks back and the boss stays in it.
    /// </summary>
    private void LeadOutOfDouse(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleNpc boss)
    {
        var name = boss.En();
        Vector2? arena = name.Contains("Yaquaru", StringComparison.OrdinalIgnoreCase) ? new(-300, -220)
            : name.Contains("Yulunggu", StringComparison.OrdinalIgnoreCase) ? new(-300, -300) : null;
        if (arena is not { } centre) return;
        var me = new Vector2(player.Position.X, player.Position.Z);
        var at = new Vector2(boss.Position.X, boss.Position.Z);
        var dousing = boss.IsCasting && ActionName(boss.CastActionId).Equals("Douse", StringComparison.OrdinalIgnoreCase);

        if (douseHeld)
        {
            var led = Vector2.Distance(at, dousePuddle) >= DouseRule.Out(boss.HitboxRadius);
            if (led || now - douseAt > DouseWalk || (boss.IsCasting && !dousing) || dodgeHeld || Halted)
            {
                Plugin.Log.Debug("Floor {Floor}: {Boss} {Far:F1} y from the puddle after {Seconds:F1} s", floor, name,
                    Vector2.Distance(at, dousePuddle), (now - douseAt).TotalSeconds);
                EndDouseWalk();
            }
            else if (!Navmesh.Busy && Vector2.Distance(me, douseGoal) > 1.5f) WalkFromDouse(me, player.Position.Y, boss.HitboxRadius, centre);
            return;
        }
        if (!dousing || now - douseAt < DouseWalk || dodgeHeld || Halted) return;
        dousePuddle = at;
        if (!WalkFromDouse(me, player.Position.Y, boss.HitboxRadius, centre)) return;
        douseAt = now;
        douseHeld = true;
        Vbm.Set("AIConfig", "ForbidMovement", "true");
        Vbm.HoldStill(Config.VbmPreset);
        Note($"Floor {floor}: Douse puddle under {name}, leading it out.");
    }

    private bool WalkFromDouse(Vector2 me, float height, float hitbox, Vector2 centre)
    {
        var way = DouseRule.Way(me, dousePuddle, hitbox, centre, spot => Navmesh.OnMesh(new(spot.X, height, spot.Y)));
        if (way.Count == 0) return false;
        douseGoal = way[^1];
        ownBossMoveUntil = DateTime.UtcNow + DouseWalk;
        return Navmesh.Follow([new(me.X, height, me.Y), .. way.Select(p => new Vector3(p.X, height, p.Y))]);
    }

    private void EndDouseWalk()
    {
        if (!douseHeld) return;
        douseHeld = false;
        ownBossMoveUntil = DateTime.MinValue;
        // A dodge took over: the walk and VBM's hold are its own now.
        if (dodgeHeld) return;
        Vbm.LetWalk();
        if (Halted) return;
        Navmesh.Stop();
        if (!chaseHeld && !hornetHeld && !tornadoHeld) Vbm.Set("AIConfig", "ForbidMovement", "false");
    }

    // ------------------------------------------------------------------ Gudanna 80 / Dendainsonne 180

    private DateTime meteorMoveAt = DateTime.MinValue;

    /// <summary>Under ~17% its autos between Ecliptic Meteors can finish us: not a tank, don't stand in front.</summary>
    private void OutOfMeteorFront(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleNpc boss)
    {
        var name = boss.En();
        if (!name.Contains("Gudanna", StringComparison.OrdinalIgnoreCase) && !name.Contains("Dendainsonne", StringComparison.OrdinalIgnoreCase)) return;
        if (GameActions.Role == "Tank" || boss.MaxHp == 0 || (float)boss.CurrentHp / boss.MaxHp > 0.18f) return;
        if (now - meteorMoveAt < TimeSpan.FromSeconds(2) || Navmesh.Busy) return;
        var facing = new Vector2(MathF.Sin(boss.Rotation), MathF.Cos(boss.Rotation));
        var to = new Vector2(player.Position.X - boss.Position.X, player.Position.Z - boss.Position.Z);
        if (to.LengthSquared() < 0.01f || Vector2.Dot(Vector2.Normalize(to), facing) < 0.4f) return; // already beside or behind
        meteorMoveAt = now;
        var back = new Vector2(boss.Position.X, boss.Position.Z) - facing * (boss.HitboxRadius + 2f);
        BossMoveTo(new Vector3(back.X, player.Position.Y, back.Y));
        Note($"Floor {floor}: out of {name}'s front for the meteor phase.");
    }

    /// <summary>The bomb to push into the boss: the Godmother's blue Giddy Bomb, the Godfather's red Lava Bomb.</summary>
    private static string PushBombName(string bossName)
        => bossName.Contains("Godfather", StringComparison.OrdinalIgnoreCase) ? "Lava Bomb" : "Giddy Bomb";

    // ------------------------------------------------------------------ transformations on bosses

    /// <summary>
    /// Transformed we can't heal: Lust's Void Fire II puts up to 5 stacks on the boss
    /// (+10% damage taken each). Healthy (60%+ HP) we stay for all 5; lower, 3 are enough and we drop
    /// it to heal; below 40% HP it goes at once, stacks or not.
    /// </summary>
    private void LeaveTransformation(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleNpc boss)
    {
        if (!GameActions.Transformed || now - lastTransformOff < TimeSpan.FromSeconds(1)) return;
        // Lust only: the opening Lust's 5 stacks stay on Nybeth, and checking them under Resolution dropped every
        // Resolution 2 s in, before a single Heavenly Judge. Resolution ends itself in JudgeCorpses once the wave is down.
        // (Under 40% HP any transformation still goes: LeaveUselessForm, every tick.)
        if (CurrentTransformation != Pomander.Lust) return;
        // Only Void Fire II's Vulnerability Up counts: other debuffs with stacks (a Reaper's own Death's Design)
        // would read as "10 stacks" and drop Lust at once.
        var stacks = boss.StatusList
            .Where(st => st.SourceId == player.EntityId && IsVulnerabilityUp(st.StatusId))
            .Select(st => (int)st.Param)
            .DefaultIfEmpty(0).Max();
        var low = GameActions.HpRatio < 0.4f;
        // Hornets up (Spurge, Kirtimukha): Lust is what kills them before Final Sting, it stays until they're down.
        var hornets = Plugin.ObjectTable.OfType<IBattleNpc>().Any(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && IsHornet(n));
        if (hornets && !low) return;
        // Not in danger: all five stacks (+50%). Hurting: three will do.
        var wanted = GameActions.HpRatio >= 0.6f ? 5 : 3;
        if (stacks < wanted && !low) return;
        lastTransformOff = now;
        if (FFXIVClientStructs.FFXIV.Client.Game.StatusManager.ExecuteStatusOff(Ids.Transfigured))
            Note(low
                ? $"Floor {floor}: HP {GameActions.HpRatio:P0} while transformed, back to normal form to heal."
                : $"Floor {floor}: {stacks} stacks on {boss.En()}, back to normal form so we can heal.");
    }

    private static readonly System.Collections.Generic.Dictionary<uint, bool> vulnerabilityIds = [];

    private static bool IsVulnerabilityUp(uint statusId)
    {
        if (vulnerabilityIds.TryGetValue(statusId, out var yes)) return yes;
        var name = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Status>(Dalamud.Game.ClientLanguage.English).GetRowOrDefault(statusId)?.Name.ExtractText() ?? string.Empty;
        yes = name.Contains("Vulnerability Up", StringComparison.OrdinalIgnoreCase);
        vulnerabilityIds[statusId] = yes;
        return yes;
    }

    private DateTime lastBossPom = DateTime.MinValue;

    /// <summary>
    /// Lust (+10% damage taken per Void Fire II, up to +50%) and Resolution on the bosses where the
    /// guides use them (Maygi's handbook). VBM plays the transformation itself.
    /// </summary>
    private void BossPomanders(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player,
        System.Collections.Generic.List<IBattleNpc> enemies, IBattleNpc boss)
    {
        if (!Config.AutoPomanders || now - lastBossPom < TimeSpan.FromSeconds(3)) return;
        if (GameActions.Transformed || GameActions.HasStatus(Ids.ItemPenalty)) return;
        var name = boss.En();
        var hp = boss.MaxHp > 0 ? (float)boss.CurrentHp / boss.MaxHp : 1f;
        bool Has(Pomander x) => Snap.Count(x) > 0 && !usedThisFloor.Contains(x);
        bool Named(string s) => name.Contains(s, StringComparison.OrdinalIgnoreCase);
        var adds = enemies.Count(n => n.GameObjectId != boss.GameObjectId && n.IsTargetable && n.CurrentHp > 0);

        (Pomander P, string Why)? pick = null;
        if (Named("Nybeth"))
        {
            // Adds come back unless Resolution's Heavenly Judge hits their corpses.
            var corpses = Plugin.ObjectTable.OfType<IBattleNpc>().Count(n => n.IsDead && n.En().Contains("Corse", StringComparison.OrdinalIgnoreCase)
                                                                             && Vector3.Distance(n.Position, player.Position) < 30f);
            // Guides (moegamer: three Resolution for 100, one per wave at ~90/63/39%; Icy Veins solo MCH: Lust early
            // for the vulnerability stacks on Nybeth). Heavenly Judge kills the wave and, again on the corpses, keeps
            // it down. Every Resolution in the bag can go (one a wave), not the usual "once a floor".
            var resolutions = Snap.Count(Pomander.Resolution);
            var one = resolutions == 1 && !usedThisFloor.Contains(Pomander.Resolution);
            if (adds >= 2 && ResolutionRule.OnTheWave(resolutions, !one, hp, GameActions.HpRatio)) pick = (Pomander.Resolution, $"{adds} Corses up: Resolution on the wave");
            else if (adds == 0 && corpses >= 2 && resolutions >= 2) pick = (Pomander.Resolution, $"Resolution on {corpses} Corse corpses so they stay down");
            // The Lust at the pull, while there's nothing else: its stacks are on Nybeth for the burn, and the
            // Resolutions take the waves.
            else if (adds == 0 && corpses == 0 && hp > 0.9f && resolutions > 0 && !one && Has(Pomander.Lust))
                pick = (Pomander.Lust, "Lust at the pull: the stacks on Nybeth, Resolution for the waves");
            else if (adds >= 2 && Has(Pomander.Lust)) pick = (Pomander.Lust, $"{adds} Corses up{(one ? ", the only Resolution kept for the last wave" : " and no Resolution")}: Lust on the wave");
        }
        else if (Named("Gudanna") || Named("Dendainsonne"))
        {
            // Burn through the Ecliptic Meteor phase (17% / 15%) as fast as possible. At 25%, not 21%: the stacks
            // take a few seconds to build, and they should be up before the Meteor cast starts.
            // Against a boss that goes down slowly they'd run out before it.
            if (hp <= 0.25f && Has(Pomander.Lust) && (BossLastPhase is not { } phase || SecondsToLastPhase(phase) <= 25)) pick = (Pomander.Lust, "Lust for the burn before Ecliptic Meteor");
        }
        else if (Named("Kirtimukha"))
        {
            // Hornets: Final Sting can't be dodged and Witching doesn't take; Lust melts them and the boss.
            if (enemies.Any(n => n.En().Contains("Hornet", StringComparison.OrdinalIgnoreCase) && n.CurrentHp > 0) && Has(Pomander.Lust))
                pick = (Pomander.Lust, "Hornets up: Lust");
        }
        else if (Named("Ah Puch"))
        {
            // Only once Ah Puch himself is in the fight: he can stand still for half a minute while his Followers come,
            // and a Resolution spent on them wears off as he joins, with our HP already down from their hits.
            var bossIn = (boss.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
            if (bossIn && Has(Pomander.Resolution)) pick = (Pomander.Resolution, "Resolution on Ah Puch (with Strength and Steel)");
        }
        else if (Named("Spurge"))
        {
            // No Lust on Spurge (floor 20): transformed, nobody steps out of the hornets' reach or drinks, and Final Sting
            // takes 60-70%. The community data: 8 deaths in 150 fights with the Lust, 1 in 85 without.
        }
        else if (Named("Godfather"))
        {
            // Not at the pull: it cleaves at once (Maygi). Its three Saps in a row (the Remedy Bomb cycle) are the
            // window: Lust then, healthy.
            if (boss.IsCasting && ActionName(boss.CastActionId).Equals("Sap", StringComparison.OrdinalIgnoreCase)
                && GameActions.HpRatio >= 0.6f && Has(Pomander.Lust))
                pick = (Pomander.Lust, "Saps in a row: the Lust window");
        }
        else if ((Snap.Count(Pomander.Lust) >= 2 || floor > 100) && Has(Pomander.Lust))
        {
            // Past 100 the bosses are long and the clock is tight: even the last one.
            pick = (Pomander.Lust, floor > 100 ? "Lust on the boss" : "A spare Lust on the boss");
        }

        if (pick is not { } x) return;
        lastBossPom = now;
        if (UsePomanderTracked(x.P, now))
        {
            Note($"Floor {floor}: Pomander of {x.P} ({x.Why}).");
            if (x.P == Pomander.Resolution && Named("Nybeth")) { nybethJudgeSince = now; corpsesJudged = 0; }
        }
    }

    private DateTime nybethJudgeSince = DateTime.MinValue;
    private DateTime lastCorpseJudge = DateTime.MinValue;
    private int corpsesJudged;

    /// <summary>
    /// Nybeth under Resolution (moegamer solo guide): Heavenly Judge kills the wave, "then use the ability again on
    /// their corpses to remove them permanently from the fight", then off with the transformation and back to the
    /// boss. VBM's own Kuribu play only aims at the living, so the corpses are ours; a second Resolution for them was
    /// one less for the next wave.
    /// </summary>
    private void JudgeCorpses(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player,
        System.Collections.Generic.List<IBattleNpc> enemies, IBattleNpc boss)
    {
        if (nybethJudgeSince == DateTime.MinValue) return;
        if (!GameActions.Transformed)
        {
            if (now - nybethJudgeSince > TimeSpan.FromSeconds(5)) nybethJudgeSince = DateTime.MinValue;
            return;
        }
        if (!boss.En().Contains("Nybeth", StringComparison.OrdinalIgnoreCase)) return;
        var living = enemies.Where(n => n.GameObjectId != boss.GameObjectId && n.IsTargetable && n.CurrentHp > 0
                                         && n.En().Contains("Corse", StringComparison.OrdinalIgnoreCase)
                                         && Vector3.Distance(n.Position, player.Position) < 25f).ToList();
        var addsUp = enemies.Any(n => n.GameObjectId != boss.GameObjectId && n.IsTargetable && n.CurrentHp > 0);
        if (now - lastCorpseJudge < TimeSpan.FromSeconds(2.5)) return;
        // The living wave first, aimed by us: left to VBM, the Resolutions ran out with the Corses still up.
        if (living.Count > 0)
        {
            lastCorpseJudge = now;
            var target = living.OrderByDescending(c => living.Count(o => Vector3.Distance(o.Position, c.Position) < 6f)).First();
            var hit = living.Count(o => Vector3.Distance(o.Position, target.Position) < 6f);
            if (GameActions.UseActionAt("Heavenly Judge", target.Position, out var st))
                Note($"Floor {floor}: Heavenly Judge on {hit} of {living.Count} Corses.");
            else Plugin.Log.Debug("Floor {Floor}: Heavenly Judge on the Corses refused, status {Status}", floor, st);
            return;
        }
        if (addsUp) return;
        var corpses = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => n.IsDead && n.En().Contains("Corse", StringComparison.OrdinalIgnoreCase)
                        && Vector3.Distance(n.Position, player.Position) < 25f)
            .ToList();
        if (corpses.Count > 0 && corpsesJudged < 3)
        {
            lastCorpseJudge = now;
            // Where most of them lie: the corpse with the most others within the 6y blast.
            var at = corpses.OrderByDescending(c => corpses.Count(o => Vector3.Distance(o.Position, c.Position) < 6f)).First().Position;
            if (GameActions.UseActionAt("Heavenly Judge", at, out var status))
            {
                corpsesJudged++;
                Note($"Floor {floor}: Heavenly Judge on {corpses.Count} Corse {(corpses.Count == 1 ? "corpse" : "corpses")} so they stay down.");
            }
            else Plugin.Log.Debug("Floor {Floor}: Heavenly Judge on the corpses refused, status {Status}", floor, status);
            return;
        }
        // Wave and corpses dealt with: back to normal form, potions and the job's damage on the boss.
        if (corpsesJudged > 0 || corpses.Count == 0)
        {
            nybethJudgeSince = DateTime.MinValue;
            lastTransformOff = now;
            if (FFXIVClientStructs.FFXIV.Client.Game.StatusManager.ExecuteStatusOff(Ids.Transfigured))
                Note($"Floor {floor}: the Corse wave is down for good, back to normal form for Nybeth.");
        }
    }

    /// <summary>A big hit on its way: drink up to above it; a tank's invulnerability at the end if that's not enough.</summary>
    private void BraceForBigHits(DateTime now, System.Collections.Generic.List<IBattleNpc> enemies, IBattleNpc boss)
    {
        var hp = GameActions.HpRatio;

        // Gudanna: under ~20% the Meteor is next, top up early (potion cooldown is 15s+).
        // Gudanna: Ecliptic Meteor at 17%; Dendainsonne: again and again from 15%, every 9-10s.
        var bossName = boss.En();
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
        // The Godmother: push the blue Giddy Bomb. The Godfather (190) is the reverse: push the red Lava Bomb.
        var pushName = PushBombName(boss.En());
        var bomb = enemies.FirstOrDefault(n => n.IsTargetable && n.CurrentHp > 0
                                               && n.En().Contains(pushName, StringComparison.OrdinalIgnoreCase));
        if (bomb == null || bomb.GameObjectId == boss.GameObjectId) { EndBombPush(); return false; }

        // Something big on its way (a Self-destruct for 96% of max HP landed while the push had VBM switched off):
        // drop the push, VBM dodges and the last stand gets its chance.
        var big = enemies.FirstOrDefault(n => n.IsCasting && n.CastActionId != 0
                                              && (ActionName(n.CastActionId).Contains("Self-destruct", StringComparison.OrdinalIgnoreCase)
                                                  || Brain.ExpectedHit(ActionName(n.CastActionId)) >= 0.5
                                                  || Learning.Bestiary.ExpectedShare(n.CastActionId) >= 0.5));
        if (big != null)
        {
            if (pushingBomb)
                Note($"Floor {floor}: {big.En()} is casting {ActionName(big.CastActionId)}, leaving the {pushName} to VBM.");
            EndBombPush();
            return false;
        }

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
            Note($"Floor {floor}: can't get behind the {pushName}, killing it instead.");
            EndBombPush();
            return false;
        }

        if (Plugin.TargetManager.Target?.GameObjectId != bomb.GameObjectId)
            Plugin.TargetManager.Target = bomb;
        if (!pushingBomb)
        {
            pushingBomb = true;
            Note($"Floor {floor}: {pushName} up, pushing it into {boss.En()} to stun them.");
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
                BossMoveTo(spot);
            }
        }
        else
        {
            bombWalkSince = DateTime.MinValue;
            if (Navmesh.Busy) Navmesh.Stop();
            // A full release lets VBM walk us off the line and the bomb never reaches her. Rotation back on, feet
            // still held: each hit knocks it toward her.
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
        if (!boss.En().Contains("Nybeth", StringComparison.OrdinalIgnoreCase)) return;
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
            BossMoveTo(boss.Position);
            Note($"Floor {floor}: Doom coming, getting right on {boss.En()}.");
        }
    }
}
