using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using AutoPalace.Learning;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AutoPalace.Engine;

/// <summary>
/// Stopping a monster's cast, with whatever this role has: an interrupt (tanks' Interject, ranged
/// Head Graze) on anything the game lets us interrupt, a stun (tanks' Low Blow, melee Leg Sweep) on
/// a dangerous cast of a monster the bestiary says can be stunned. Casters and healers have neither:
/// for them the bestiary still feeds the potion and invulnerability timing.
/// </summary>
public sealed unsafe partial class Runner
{
    private const uint Interject = 7538, LowBlow = 7540, LegSweep = 7863, HeadGraze = 7551;
    private DateTime lastControl = DateTime.MinValue;
    private DateTime lastControlScan = DateTime.MinValue;
    /// <summary>The monster we last interrupted or stunned: its cast still shows for a moment after.</summary>
    private ulong lastControlledId;

    private void ControlCasts(DateTime now)
    {
        if (!GameActions.InCombat || GameActions.IsDead) return;
        if (now - lastControlScan < TimeSpan.FromMilliseconds(150)) return;
        lastControlScan = now;
        if (now - lastControl < TimeSpan.FromSeconds(1)) return;
        // Transformed, the action bar isn't ours.
        if (GameActions.HasStatus(Ids.Transfigured)) return;
        var player = GameActions.Player;
        if (player == null) return;

        var role = GameActions.Role;
        uint interrupt = role switch { "Tank" => Interject, "Ranged" => HeadGraze, _ => 0 };
        uint stun = role switch { "Tank" => LowBlow, "Melee" => LegSweep, _ => 0 };
        if (interrupt == 0 && stun == 0) return;

        foreach (var n in Plugin.ObjectTable.OfType<IBattleNpc>()
                     .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.IsCasting && n.CastActionId != 0)
                     .OrderBy(n => Vector3.Distance(n.Position, player.Position)))
        {
            if (Vector3.Distance(n.Position, player.Position) > 30f) break;
            // Nearly done: too late to stop it, the invulnerability/potion logic takes it from here.
            if (n.TotalCastTime - n.CurrentCastTime < 0.3f) continue;

            var name = ActionName(n.CastActionId);
            var book = Bestiary.Ability(n.CastActionId);
            var beast = Bestiary.Get(n.NameId, floor);
            var hurts = Math.Max(Brain.ExpectedHit(name), book?.MaxHpShare ?? 0);
            var dangerous = hurts >= 0.2 || KnownDeadly(name) || Config.DeadlyCasts.ContainsKey(n.CastActionId)
                            || (book?.Note.Contains("inflicts", StringComparison.OrdinalIgnoreCase) ?? false);

            // Anything interruptible: the cast is lost for them, the 30s cooldown is all it costs us.
            // Floor 142 (attempt 21): Charybdis (90% of max HP) can be interrupted, but Interject had gone on
            // something harmless. With such a monster in the fight, only dangerous casts get the interrupt.
            if (interrupt != 0 && (n.IsCastInterruptible || (book?.Interruptible ?? false))
                && (dangerous || !InterruptReserved(n)) && TryControl(interrupt, n, name, "interrupt", now))
                return;

            // A dangerous cast of a monster that can be stunned: a stun ends it.
            if (stun != 0 && dangerous && (beast?.Stun ?? false) && TryControl(stun, n, name, "stun", now))
                return;
        }
    }

    private bool TryControl(uint action, IBattleNpc target, string castName, string what, DateTime now)
    {
        if (!GameActions.Unlocked(action)) return false;
        var am = ActionManager.Instance();
        if (am == null) return false;
        // 0 = ready, in range, in sight. Cooldown, range or level: not this time.
        if (am->GetActionStatus(ActionType.Action, action, target.GameObjectId) != 0) return false;
        if (!am->UseAction(ActionType.Action, action, target.GameObjectId)) return false;
        lastControl = now;
        lastControlledId = target.GameObjectId;
        Note($"Floor {floor}: {ActionName(action)} on {target.Name.TextValue} ({what} {castName}).");
        return true;
    }
}
