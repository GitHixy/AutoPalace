using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using AutoPalace.Ipc;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AutoPalace.Engine;

/// <summary>
/// Hornets' Final Sting: no cast bar, most of our HP (99% on a Dancer, floor 109, attempt 23). The bestiary:
/// it can be outranged, and it comes every 22 seconds. So a hornet in the fight is the target until it's dead,
/// and every job steps out of its reach around each 22-second mark and comes back to fight (casters kiting
/// the whole time made every hornet fight crawl). The community report found Palace Hornets (floors 6-9) killing
/// tanks of three different installations.
///
/// The Palace Centaur (floors 26-29, four installations dead): Berserk is +50% physical damage for 20 seconds.
/// While it lasts, ranged jobs keep away from it, tanks put up Rampart, melee Feint it, and anyone under
/// two thirds of their HP drinks.
/// </summary>
public sealed partial class Runner
{
    private bool hornetHeld;
    private DateTime lastHornetMove = DateTime.MinValue;
    private DateTime lastHornetTarget = DateTime.MinValue;
    private readonly HashSet<ulong> hornetsAnnounced = [];
    /// <summary>When each hornet joined the fight: Final Sting comes every 22 seconds from there.</summary>
    private readonly Dictionary<ulong, DateTime> hornetSince = [];

    private const double StingEvery = 22;

    private static bool IsHornet(IBattleNpc n) => n.Name.TextValue.Contains("Hornet", StringComparison.OrdinalIgnoreCase);
    private static bool IsCentaur(IBattleNpc n) => n.Name.TextValue.Contains("Centaur", StringComparison.OrdinalIgnoreCase);

    private static bool InFight(IBattleNpc n)
        => (n.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;

    private void KeepFromHornets(DateTime now)
    {
        var player = GameActions.Player;
        // Spurge (floor 20) too, for everyone but a tank: its hornets' Final Sting killed 9 in 30 days (community),
        // 60-70% of max HP each time, about 36 s after they joined, with nobody stepping out (boss floors were skipped).
        var spurge = Snap.IsBossFloor && floor == 20 && GameActions.Role != "Tank";
        if (player == null || GameActions.IsDead || (Snap.IsBossFloor && !spurge) || !GameActions.InCombat
            || GameActions.HasStatus(Ids.Transfigured) || dodgeHeld)
        { EndHornet(); return; }

        var hornets = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && n.IsTargetable && IsHornet(n) && InFight(n)
                        && Vector3.Distance(n.Position, player.Position) < 35f)
            .OrderBy(n => Vector3.Distance(n.Position, player.Position))
            .ToList();
        foreach (var h in hornets)
            if (!hornetSince.ContainsKey(h.GameObjectId)) hornetSince[h.GameObjectId] = now;

        var ranged = player.ClassJob.Value.Role is 3 or 4;
        var centaur = ranged ? BerserkCentaur(player) : null;
        // Slimes and Bombs blowing themselves up on a timer (Maygi): out of reach around the mark.
        var sacrifice = hornets.Count == 0 ? DueSacrifice(now, player) : null;
        if (hornets.Count == 0 && centaur == null && sacrifice == null) { EndHornet(); return; }

        IBattleNpc threat;
        bool keepAway;
        if (hornets.Count > 0)
        {
            var hornet = hornets[0];
            threat = hornet;
            // Dead first.
            if (now - lastHornetTarget > TimeSpan.FromSeconds(0.5))
            {
                lastHornetTarget = now;
                if (Plugin.TargetManager.Target is not IBattleNpc t || !IsHornet(t) || t.IsDead)
                    Plugin.TargetManager.Target = hornet;
            }
            if (hornetsAnnounced.Add(hornet.GameObjectId))
                Note($"Floor {floor}: {hornet.Name.TextValue} in the fight (Final Sting every {StingEvery:0}s): killing it first, "
                     + "stepping out around each sting.");
            // Every job: out of reach from 3s before each 22s mark to 2s after, fighting normally in between.
            var into = (now - hornetSince[hornet.GameObjectId]).TotalSeconds % StingEvery;
            keepAway = into >= StingEvery - 3 || into <= 2;
            // A sting lands for 60-70% of max HP if it reaches us: above that before each mark.
            if (into >= StingEvery - 6 && GameActions.HpRatio < 0.75f) TryPotion(now, "Final Sting due");
        }
        else if (sacrifice != null)
        {
            threat = sacrifice;
            keepAway = true;
        }
        else
        {
            threat = centaur!;
            keepAway = true;
        }

        if (!keepAway) { EndHornet(); return; }

        var to = player.Position - threat.Position;
        to.Y = 0;
        var dist = to.Length();
        // A blow-up reaches further than a sting ("kills anybody within a large radius").
        var big = threat == sacrifice;
        var reach = threat.HitboxRadius + (big ? 13f : 7f);
        if (dist >= reach)
        {
            // Out of reach: stay put and shoot. Ranged too far for the rotation: let VBM close in a bit.
            if (ranged && !big && dist > threat.HitboxRadius + 22f) { EndHornet(); return; }
            if (hornetHeld && Navmesh.Busy) Navmesh.Stop();
            HoldHornet();
            return;
        }

        HoldHornet();
        if (now - lastHornetMove < TimeSpan.FromSeconds(0.4)) return;
        lastHornetMove = now;
        var dir = dist > 0.5f ? to / dist : new Vector3(MathF.Sin(player.Rotation), 0, MathF.Cos(player.Rotation));
        var away = threat.HitboxRadius + (big ? 17f : 12f);
        var goal = threat.Position + dir * away;
        // Straight back into a sleeping pack: try sideways.
        var zones = SleepingZones(player.Position, goal);
        if (zones.Any(z => InZone(z, goal)))
        {
            var side = new Vector3(-dir.Z, 0, dir.X);
            goal = threat.Position + Vector3.Normalize(dir + side) * away;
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

    // ------------------------------------------------------------------ the Centaur's Berserk

    private DateTime lastBerserkTry = DateTime.MinValue;
    private readonly HashSet<ulong> berserkAnnounced = [];
    private static readonly Dictionary<uint, bool> berserkIds = [];

    private static bool IsBerserkStatus(uint statusId)
    {
        if (berserkIds.TryGetValue(statusId, out var yes)) return yes;
        var name = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Status>().GetRowOrDefault(statusId)?.Name.ExtractText() ?? string.Empty;
        yes = name.Contains("Berserk", StringComparison.OrdinalIgnoreCase) || name.Contains("Physical Damage Up", StringComparison.OrdinalIgnoreCase);
        berserkIds[statusId] = yes;
        return yes;
    }

    private IBattleNpc? BerserkCentaur(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player)
        => Plugin.ObjectTable.OfType<IBattleNpc>().FirstOrDefault(n =>
            GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && IsCentaur(n) && InFight(n)
            && Vector3.Distance(n.Position, player.Position) < 30f
            && n.StatusList.Any(st => st.StatusId != 0 && IsBerserkStatus(st.StatusId)));

    /// <summary>Tanks and melee can't keep away from a berserk Centaur: they soften it instead.</summary>
    private unsafe void BraceForBerserk(DateTime now)
    {
        if (!GameActions.InCombat || GameActions.IsDead || Snap.IsBossFloor || now - lastBerserkTry < TimeSpan.FromSeconds(0.8)) return;
        var player = GameActions.Player;
        if (player == null || GameActions.HasStatus(Ids.Transfigured)) return;
        var centaur = BerserkCentaur(player);
        if (centaur == null) return;
        lastBerserkTry = now;
        if (berserkAnnounced.Add(centaur.GameObjectId))
            Note($"Floor {floor}: {centaur.Name.TextValue} went berserk (+50% physical damage, 20s): bracing.");

        var am = ActionManager.Instance();
        if (am == null) return;
        var role = player.ClassJob.Value.Role;
        if (role == 1 && am->GetActionStatus(ActionType.Action, 7531, player.GameObjectId) == 0)
            am->UseAction(ActionType.Action, 7531, player.GameObjectId);                    // Rampart
        else if (role == 2 && am->GetActionStatus(ActionType.Action, 7549, centaur.GameObjectId) == 0)
            am->UseAction(ActionType.Action, 7549, centaur.GameObjectId);                   // Feint
        if (GameActions.HpRatio < 0.67f && centaur.TargetObjectId == player.GameObjectId)
            TryPotion(now, $"{centaur.Name.TextValue} is berserk");
    }
}
