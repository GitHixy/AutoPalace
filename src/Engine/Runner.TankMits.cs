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
/// - Before a hit we know is big (measured here or by other installations, 25%+ of max HP): the short one,
///   and from 40% a big one too (Rampart, then the job's own), never two big ones at once.
/// - Three or more on us past floor 50: the short one whenever it's ready, a big one too under 70%.
/// - Any fight under 80% with something hitting us: the short one, if VBM hasn't put it up yet.
/// The game says whether an action is learned and ready (level, job, cooldown, gauge), so base classes and
/// low levels simply skip what they don't have.
/// </summary>
public sealed unsafe partial class Runner
{
    private DateTime lastTankMitTry = DateTime.MinValue;

    private const uint Rampart = 7531;
    private const uint RampartStatus = 1191;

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
        var biggest = 0.0;
        string? biggestName = null;
        foreach (var n in Plugin.ObjectTable.OfType<IBattleNpc>())
        {
            if (!GameActions.IsEnemy(n) || n.IsDead || n.CurrentHp == 0) continue;
            var dist = Vector3.Distance(n.Position, player.Position);
            if (n.TargetObjectId == player.GameObjectId && dist < 8f + n.HitboxRadius) onUs++;
            if (!n.IsCasting || n.CastActionId == 0 || dist > 40f) continue;
            var name = ActionName(n.CastActionId);
            var expect = Math.Max(Brain.ExpectedHit(name), Learning.Bestiary.ExpectedShare(n.CastActionId));
            if (expect > biggest) { biggest = expect; biggestName = name; }
        }

        var bigUp = GameActions.HasStatus(RampartStatus) || GameActions.HasStatus(bigStatus);
        string? why = null;
        bool wantShort = false, wantBig = false;
        if (biggest >= 0.25)
        {
            wantShort = true;
            wantBig = biggest >= 0.4 && !bigUp;
            why = $"{biggestName} hits for about {biggest:P0}";
        }
        else if (onUs >= 3 && floor > 50)
        {
            wantShort = true;
            wantBig = hp < 0.7f && !bigUp;
            why = $"{onUs} enemies on us";
        }
        else if (onUs >= 1 && hp < 0.8f)
        {
            wantShort = true;
            why = $"HP {hp:P0}";
        }
        if (why == null) return;

        var am = ActionManager.Instance();
        if (am == null) return;
        if (wantShort && TryTankAction(am, shortMit, player.GameObjectId))
            Plugin.Log.Debug("Floor {Floor}: {Action} ({Why})", floor, ActionName(shortMit), why);
        if (wantBig)
        {
            var big = am->GetActionStatus(ActionType.Action, Rampart, player.GameObjectId) == 0 ? Rampart : bigMit;
            if (TryTankAction(am, big, player.GameObjectId))
                Note($"Floor {floor}: {ActionName(big)} ({why}).");
        }
    }

    private static bool TryTankAction(ActionManager* am, uint action, ulong target)
        => am->GetActionStatus(ActionType.Action, action, target) == 0 && am->UseAction(ActionType.Action, action, target);
}
