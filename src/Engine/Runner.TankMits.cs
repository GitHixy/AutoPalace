using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AutoPalace.Engine;

/// <summary>
/// Tank mitigation that doesn't wait for VBM. Its tank AI puts the short cooldown (Raw Intuition, Sheltron,
/// Dark Mind, Camouflage) up only once HP is already under 80%, at the lowest priority, late in the GCD:
/// players saw their Warrior "never" use Raw Intuition, and on the deep floors one hit takes 40% before it would.
///
/// - The short one: before a big hit (25%+ of max HP, measured here or by other installations), on two or more, or
///   under 80%.
/// - Rampart, then the job's big one (never both at once): a 30%+ hit, any pack (two or more on us), one under 60%.
/// - Reprisal with two or more in its 5y, or a big hit from something in reach; Thrill of Battle under 50%.
/// The game says whether an action is learned and ready (level, job, cooldown, gauge), so base classes and
/// low levels simply skip what they don't have.
/// </summary>
public sealed unsafe partial class Runner
{
    private DateTime lastTankMitTry = DateTime.MinValue;

    private const uint Rampart = 7531;
    private const uint RampartStatus = 1191;
    private const uint Reprisal = 7535;
    private const uint ThrillOfBattle = 40;

    /// <summary>Short cooldown, then the job's big one, with the big one's status, by job or base class.</summary>
    private static (uint Short, uint Big, uint BigStatus) TankKit(uint job) => job switch
    {
        3 or 21 => (3551, 44, 89),          // Marauder/Warrior: Raw Intuition, Vengeance
        1 or 19 => (3542, 17, 74),          // Gladiator/Paladin: Sheltron, Sentinel
        32 => (3634, 3636, 747),            // Dark Knight: Dark Mind, Shadow Wall
        37 => (16140, 16148, 1834),         // Gunbreaker: Camouflage, Nebula
        _ => (0, 0, 0),
    };

    private void TankMitigation(DateTime now)
    {
        if (!GameActions.InCombat || GameActions.IsDead || now - lastTankMitTry < TimeSpan.FromSeconds(0.5)) return;
        var player = GameActions.Player;
        if (player == null || player.ClassJob.Value.Role != 1 || GameActions.HasStatus(Ids.Transfigured)) return;
        var (shortMit, bigMit, bigStatus) = TankKit(player.ClassJob.RowId);
        if (shortMit == 0) return;
        lastTankMitTry = now;

        var hp = GameActions.HpRatio;
        var onUs = 0;
        var close = 0;   // within Reprisal's 5y (plus their size)
        var biggest = 0.0;
        var biggestClose = false;
        string? biggestName = null;
        foreach (var n in Plugin.ObjectTable.OfType<IBattleNpc>())
        {
            if (!GameActions.IsEnemy(n) || n.IsDead || n.CurrentHp == 0) continue;
            var dist = Vector3.Distance(n.Position, player.Position);
            if (n.TargetObjectId == player.GameObjectId && dist < 8f + n.HitboxRadius) onUs++;
            if (InFight(n) && dist < 5f + n.HitboxRadius) close++;
            if (!n.IsCasting || n.CastActionId == 0 || dist > 40f) continue;
            var name = ActionName(n.CastActionId);
            var expect = Math.Max(Brain.ExpectedHit(name), Learning.Bestiary.ExpectedShare(n.CastActionId));
            if (expect > biggest) { biggest = expect; biggestName = name; biggestClose = dist < 5f + n.HitboxRadius; }
        }
        if (onUs == 0 && biggest < 0.25) return;

        var am = ActionManager.Instance();
        if (am == null) return;
        var bigUp = GameActions.HasStatus(RampartStatus) || GameActions.HasStatus(bigStatus);
        var big = biggest >= 0.25 ? $"{biggestName} hits for about {biggest:P0}" : null;

        // The short one (Raw Intuition, Sheltron...: from level 56 and on): any big hit, a pack, or HP going.
        if ((big != null || onUs >= 2 || hp < 0.8f) && TryTankAction(am, shortMit, player.GameObjectId))
            Plugin.Log.Debug("Floor {Floor}: {Action} ({Why})", floor, ActionName(shortMit), big ?? $"{onUs} on us, HP {hp:P0}");

        // Rampart and the job's big one, never both at once (user: "Rampart is used too little"; the Warrior used two in
        // 230 fights): a big hit, a pack of three, two on us with HP under 85%, one with HP under 60%. Rampart first,
        // the big one when Rampart is down or on cooldown and it's getting worse.
        if (!bigUp)
        {
            // Any pack (user: "in the packs too"): two or more on us is enough, whatever the HP.
            string? why = big != null && biggest >= 0.3 ? big
                : onUs >= 2 ? $"{onUs} enemies on us"
                : onUs >= 1 && hp < 0.6f ? $"HP {hp:P0}"
                : null;
            if (why != null)
            {
                if (TryTankAction(am, Rampart, player.GameObjectId))
                    Note($"Floor {floor}: Rampart ({why}).");
                else if ((biggest >= 0.4 || onUs >= 3 || (onUs >= 2 && hp < 0.75f) || hp < 0.5f) && TryTankAction(am, bigMit, player.GameObjectId))
                    Note($"Floor {floor}: {ActionName(bigMit)} ({why}).");
            }
        }

        // Reprisal: 10% off what everything within 5y deals, 60s cooldown (user: "Reprisal is used too little"): two or
        // more in reach, or a big hit from something in reach.
        if ((close >= 2 || (big != null && biggestClose)) && TryTankAction(am, Reprisal, player.GameObjectId))
            Note($"Floor {floor}: Reprisal ({(close >= 2 ? $"{close} in reach" : big)}).");

        // The job's self-heal under half (Thrill of Battle, the Warrior's).
        if (hp < 0.5f && player.ClassJob.RowId is 3 or 21 && TryTankAction(am, ThrillOfBattle, player.GameObjectId))
            Note($"Floor {floor}: Thrill of Battle (HP {hp:P0}).");
    }

    private int lastTankPull = -1;

    /// <summary>
    /// A tank's pack size, pull by pull (user: "3, 4 at most, adapting pull by pull"): one at a time under 60% HP or with
    /// Rampart and the big one both on cooldown; four on 1-50 when HP is near full and both are ready; three otherwise.
    /// </summary>
    private int TankPullNow()
    {
        var pull = TankPackPull;
        var player = GameActions.Player;
        var am = ActionManager.Instance();
        if (pull == 0 || player == null || am == null) return pull;
        var (_, bigMit, bigStatus) = TankKit(player.ClassJob.RowId);
        bool Ready(uint action, uint status) => action != 0 && GameActions.Unlocked(action)
            // The cooldown itself, not GetActionStatus: that one says "no" during every GCD and animation lock, and the
            // pull flapped between three and one every few seconds (floor 55).
            && (GameActions.HasStatus(status) || !am->IsRecastTimerActive(ActionType.Action, action));
        var rampart = Ready(Rampart, RampartStatus);
        var bigOne = Ready(bigMit, bigStatus);
        var hp = GameActions.HpRatio;
        var why = "";
        if (hp < 0.6f) { pull = 0; why = $"HP {hp:P0}"; }
        else if (!rampart && !bigOne && GameActions.Unlocked(Rampart)) { pull = 0; why = "defensives on cooldown"; }
        else if (rampart && bigOne && hp >= 0.9f && Snap.Floor <= 50) { pull = 4; why = "HP high, defensives ready"; }
        if (pull != lastTankPull)
        {
            lastTankPull = pull;
            Plugin.Log.Info("Floor {Floor}: tank pull {Pull}{Why}", floor, pull == 0 ? "one at a time" : pull.ToString(),
                why.Length > 0 ? $" ({why})" : "");
        }
        return pull;
    }

    private static bool TryTankAction(ActionManager* am, uint action, ulong target)
        => am->GetActionStatus(ActionType.Action, action, target) == 0 && am->UseAction(ActionType.Action, action, target);
}
