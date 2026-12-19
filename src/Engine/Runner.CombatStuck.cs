using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using AutoPalace.Learning;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Stuck going after a target: VBM walks straight at it, and a mob up on a ledge or behind a
/// corner (floor 2, a Palace Sprite) leaves us running into the wall for minutes, hitting nothing.
/// When the character hasn't moved for 6s (5s out of combat) with its target out of reach,
/// vnavmesh walks the real route up to it, with VBM held for that moment.
/// </summary>
public sealed unsafe partial class Runner
{
    private Vector3 combatWatchPos;
    private DateTime combatWatchSince = DateTime.MinValue;
    private DateTime combatWalkUntil = DateTime.MinValue;
    private DateTime combatWalkStarted = DateTime.MinValue;
    private int combatWalks;
    private DateTime lastFarTargetNote = DateTime.MinValue;
    private ulong rangedPullTarget;
    private int rangedPulls;
    private DateTime rangedHoldSince = DateTime.MinValue;
    private const bool RangedPullsEnabled = false;

    private void EndRangedHold()
    {
        if (rangedHoldSince == DateTime.MinValue) return;
        rangedHoldSince = DateTime.MinValue;
        Halt("ranged pull", false);
    }

    // Fight without progress: the target's HP hasn't moved for a long while.
    private ulong progressTarget;
    private uint progressHp;
    private DateTime progressSince = DateTime.MinValue;
    private int disengages;

    private Vector3 areaAnchor;
    private DateTime areaSince = DateTime.MinValue;
    private DateTime areaWalkAt = DateTime.MinValue;
    private DateTime areaLastCheck = DateTime.MinValue;

    /// <summary>
    /// Back-offs make the character shuffle a few yards, which resets the watchdog every time:
    /// floor 28 spent 3+ minutes like that. Out of combat, 45s within 6 y of the same spot means
    /// stuck, whatever the back-offs say: vnavmesh walks to the Cairn or a coffer (or a point 8 y off).
    /// </summary>
    private bool AreaStuck(DateTime now, Vector3 pos)
    {
        // Not called during a fight (the explore tick returns earlier), so the clock used to keep running
        // from where a pack fight began: floor 49 (DRK), 40s of tanking "was" being stuck, the coffers dropped
        // and a Sight spent on the walk off. Any gap in the checks starts it again.
        var gap = now - areaLastCheck > TimeSpan.FromSeconds(2);
        areaLastCheck = now;
        if (gap) areaSince = DateTime.MinValue;
        if (GameActions.InCombat || holdingForRecovery || pinnedOnCairn || Snap.IsBossFloor)
        {
            areaSince = DateTime.MinValue;
            return false;
        }
        if (areaSince == DateTime.MinValue || Vector3.Distance(pos, areaAnchor) > 6f)
        {
            areaAnchor = pos;
            areaSince = now;
            return false;
        }
        // User (floor 54, WAR): "too slow to recover", 1:40 standing around after the hoard. 20s, not 45.
        if (now - areaSince < TimeSpan.FromSeconds(20) || now - areaWalkAt < TimeSpan.FromSeconds(12)) return false;
        if (SafeNavBusy || now < selfWalkBlockedUntil) return false;

        areaWalkAt = now;
        EndBackOff();
        backOffsInARow = 0;
        // Often it's VBM going for a coffer it can't reach (floor 28): no more coffers on this floor.
        if (Plan is { OpenChests: true })
        {
            Plan = Plan with { OpenChests = false };
            ApplyPlan();
            Note($"Floor {floor}: stuck near the same spot, leaving the coffers alone on this floor.");
        }
        // The same spot again (floor 133, 0.3.88, DRK: seven minutes of walking off and back, VBM steering for a
        // Mummy it couldn't path to, and the set's clock ran out on floor 140): walk to another monster ourselves.
        var again = now - lastStuckAt < TimeSpan.FromSeconds(90) && Vector3.Distance(pos, lastStuckAnchor) < 12f;
        stuckRepeats = again ? stuckRepeats + 1 : 0;
        lastStuckAt = now;
        lastStuckAnchor = pos;
        if (stuckRepeats >= 1 && WalkToAnotherMonster(now, pos))
        {
            areaSince = now;
            areaAnchor = pos;
            return true;
        }
        var goal = PickNudgeTarget(pos);
        if (goal is not { } g) return false;
        Halt("combat-walk", true);
        combatWalkUntil = now + TimeSpan.FromSeconds(8);
        combatWalkStarted = now;
        if (SafeMoveTo(g, "away from where we're stuck", now))
            Note($"Floor {floor}: stuck around the same spot for {(now - areaSince).TotalSeconds:F0}s, walking off with vnavmesh.");
        areaSince = now;
        areaAnchor = pos;
        return true;
    }

    private Vector3 lastStuckAnchor;
    private DateTime lastStuckAt = DateTime.MinValue;
    private int stuckRepeats;
    private int stuckSkipFloor;
    private readonly System.Collections.Generic.HashSet<ulong> stuckSkip = [];

    /// <summary>
    /// Stuck at the same spot twice: VBM's monster (the closest one, as far as we can tell) is out of its reach. That one
    /// is skipped from now on and the next closest that is safe to wake gets walked to on the real route, with VBM held
    /// until something wakes. With the Cairn open, the Cairn instead.
    /// </summary>
    private bool WalkToAnotherMonster(DateTime now, Vector3 pos)
    {
        if (stuckSkipFloor != floor) { stuckSkipFloor = floor; stuckSkip.Clear(); }
        Vector3 goal;
        string what;
        var cairn = Snap.PassageActive ? GameActions.Nearest(Ids.CairnOfPassage, targetableOnly: false) : null;
        if (cairn != null)
        {
            goal = cairn.Position;
            what = "the Cairn";
        }
        else
        {
            var all = Plugin.ObjectTable.OfType<IBattleNpc>()
                .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && n.IsTargetable
                            && Vector3.Distance(n.Position, pos) < 80f && !stuckSkip.Contains(n.GameObjectId))
                .OrderBy(n => Vector3.Distance(n.Position, pos))
                .ToList();
            if (all.Count == 0) return false;
            stuckSkip.Add(all[0].GameObjectId);
            var next = all.Skip(1).FirstOrDefault(n => !Brain.IsDangerous(n.BaseId) && !Bestiary.IsDangerous(n.NameId, floor)
                                                       && !n.Name.TextValue.Contains("Mimic", StringComparison.OrdinalIgnoreCase)
                                                       && !n.Name.TextValue.EndsWith("Wraith", StringComparison.OrdinalIgnoreCase));
            if (next == null) return false;
            goal = next.Position;
            what = $"{next.Name.TextValue} ({Vector3.Distance(next.Position, pos):F0} y; {all[0].Name.TextValue} looks out of reach)";
        }
        Halt("combat-walk", true);
        combatWalkUntil = now + TimeSpan.FromSeconds(25);
        combatWalkStarted = now;
        escapeWalk = true;
        if (!SafeMoveTo(goal, what, now, optional: true))
        {
            combatWalkUntil = DateTime.MinValue;
            escapeWalk = false;
            Halt("combat-walk", false);
            return false;
        }
        Note($"Floor {floor}: stuck at the same spot again, walking to {what} myself.");
        return true;
    }

    private bool escapeWalk;

    private void ResetCombatStuck()
    {
        areaSince = DateTime.MinValue;
        if (combatWalkUntil != DateTime.MinValue) Halt("combat-walk", false);
        escapeWalk = false;
        combatWatchSince = DateTime.MinValue;
        combatWalkUntil = DateTime.MinValue;
        combatWalks = 0;
        progressSince = DateTime.MinValue;
        progressTarget = 0;
        disengages = 0;
    }

    /// <summary>Each explore tick, in or out of combat. True while walking the way round.</summary>
    private bool UpdateCombatStuck(DateTime now)
    {
        var player = GameActions.Player;
        if (player == null || lookingAway) { EndRangedHold(); return false; }
        // Never leave VBM quiet: the pull takes half a second, anything longer means it went elsewhere.
        if (rangedHoldSince != DateTime.MinValue && now - rangedHoldSince > TimeSpan.FromSeconds(2)) EndRangedHold();
        var inCombat = GameActions.InCombat;

        // Walking the route to the target: give it a few seconds, then VBM again.
        if (combatWalkUntil != DateTime.MinValue)
        {
            // Walking to another monster: once something is on us, the fight is VBM's.
            if (escapeWalk && inCombat) combatWalkUntil = now;
            if (now < combatWalkUntil && (Navmesh.Busy || SafeNavBusy || now - combatWalkStarted < TimeSpan.FromSeconds(2)))
            {
                watchSince = DateTime.MinValue;
                return true;
            }
            combatWalkUntil = DateTime.MinValue;
            escapeWalk = false;
            if (Navmesh.Busy) Navmesh.Stop();
            Halt("combat-walk", false);
            combatWatchSince = now;
            combatWatchPos = player.Position;
            return false;
        }

        // Backing off on purpose (Runner.Dodge): waiting for the monster to come isn't being stuck. Floors 14-18
        // (attempt 30, GNB): right after each pull-away it walked us straight back next to the sleepers.
        if (dragHeld)
        {
            combatWatchSince = now;
            combatWatchPos = player.Position;
            return false;
        }

        if (inCombat && NoProgress(now, player)) return true;

        if (combatWatchSince == DateTime.MinValue || Vector3.Distance(player.Position, combatWatchPos) > 1.5f)
        {
            combatWatchSince = now;
            combatWatchPos = player.Position;
            return false;
        }
        if (now - combatWatchSince < TimeSpan.FromSeconds(inCombat ? 6 : 5) || combatWalks >= 6) return false;
        // Out of combat the passage walk and the Cairn have their own helpers.
        if (!inCombat && (Snap.PassageActive || SafeNavBusy || Navmesh.Busy || backingOff || holdingForRecovery)) return false;

        // Only when the target is out of reach: standing still next to it is just fighting.
        if (Plugin.TargetManager.Target is not IBattleNpc target || target.IsDead || !GameActions.IsEnemy(target)) return false;
        // In a fight, never walk over to one still asleep (floor 21, attempt 30, GNB: Puk dead, VBM picked the sleeping
        // Adamantoise 27y off and we walked into its group with a Dullahan still on us): the ones awake first.
        if (inCombat && !InFight(target))
        {
            var awake = Plugin.ObjectTable.OfType<IBattleNpc>()
                .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.IsTargetable && InFight(n))
                .OrderBy(n => Vector3.Distance(n.Position, player.Position))
                .FirstOrDefault();
            if (awake != null)
            {
                Plugin.TargetManager.Target = awake;
                Plugin.Log.Debug("Floor {Floor}: target {Old} is asleep, on {New} instead", floor, target.Name.TextValue, awake.Name.TextValue);
                combatWatchSince = now;
                combatWatchPos = player.Position;
                return false;
            }
        }
        var melee = GameActions.Role is "Tank" or "Melee";
        var reach = target.HitboxRadius + player.HitboxRadius + (!inCombat ? 6f : melee ? 3.5f : 24f);
        var dist = Vector3.Distance(player.Position, target.Position);
        if (dist <= reach) return false;

        // Floor 108 (attempt 35, DRK): mid-fight, VBM's target was a Ladybug 38 y off, the walk took us into its group
        // (two Gaelicats, a Dung Beetle still asleep) and five were on us, HP 49%. In a fight: one awake close by first,
        // and never a walk up to a far one with sleepers around it (it's awake, it comes to us).
        if (inCombat && dist > 15f)
        {
            var enemies = Plugin.ObjectTable.OfType<IBattleNpc>().Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0).ToList();
            var closer = enemies.Where(n => n.GameObjectId != target.GameObjectId && n.IsTargetable && InFight(n)
                                            && Vector3.Distance(n.Position, player.Position) < dist - 8f)
                .OrderBy(n => Vector3.Distance(n.Position, player.Position)).FirstOrDefault();
            if (closer != null)
            {
                Plugin.TargetManager.Target = closer;
                Plugin.Log.Debug("Floor {Floor}: target {Old} is {Dist:F0} y off, on {New} instead (closer, in the fight)",
                    floor, target.Name.TextValue, dist, closer.Name.TextValue);
                combatWatchSince = now;
                combatWatchPos = player.Position;
                return false;
            }
            var sleepers = enemies.Count(n => n.GameObjectId != target.GameObjectId && !InFight(n)
                                              && (n.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) == 0
                                              && Vector3.Distance(n.Position, target.Position) < 15f);
            if (sleepers > 0)
            {
                if (now - lastFarTargetNote > TimeSpan.FromSeconds(20))
                {
                    lastFarTargetNote = now;
                    Note($"Floor {floor}: {target.Name.TextValue} is {dist:F0} y off with {sleepers} asleep around it: waiting for it to come, not walking into them.");
                }
                combatWatchSince = now;
                combatWatchPos = player.Position;
                return false;
            }
        }

        // Floors 3-21 (attempt 10, DRG): the target sat past a field of known traps, VBM wouldn't cross them
        // and the walk round found no trap-free way: four stops a floor. Players pull with the ranged
        // attack and let the monster come over the traps instead. Twice per target, then the walk.
        // Floors 63-68: the game turned the attack down every time while VBM's AI was on (its action hook
        // keeps anything but its own rotation out). So VBM goes quiet for half a second, then the attack.
        // OFF: on DRG the game answered 582 "Not yet ready" to every call (floors 51-92), at any range, with
        // VBM paused and the action unlocked. Kept for when the cause is known; the walk round does the job meanwhile.
        if (RangedPullsEnabled && melee && GameActions.CanRangedPull(target) && (target.GameObjectId != rangedPullTarget || rangedPulls < 2))
        {
            if (target.GameObjectId != rangedPullTarget) { rangedPullTarget = target.GameObjectId; rangedPulls = 0; }
            if (rangedHoldSince == DateTime.MinValue)
            {
                rangedHoldSince = now;
                Halt("ranged pull", true);
                return true;
            }
            if (now - rangedHoldSince < TimeSpan.FromSeconds(0.5)) return true;
            var pulled = GameActions.RangedPull(target, out var pullStatus);
            EndRangedHold();
            rangedPulls++; // a refused one counts too: twice, then the walk
            if (!pulled)
                Plugin.Log.Debug("Floor {Floor}: ranged pull on {Name} at {Dist:F0} y refused, status {Status} (job {Job}, role {Role})",
                    floor, target.Name.TextValue, dist, pullStatus, GameActions.JobAbbreviation, GameActions.Role);
            if (pulled)
            {
                combatWatchSince = now;
                combatWatchPos = player.Position;
                watchSince = DateTime.MinValue;
                Note($"Floor {floor}: {target.Name.TextValue} is {dist:F0} y away, pulling it with a ranged attack instead of walking over the traps.");
                return true;
            }
        }

        // Floors 6/12/14/15 (attempts 13-14): VBM stops at its possible-trap circles short of a mob, the
        // walks round fail, and ~50s later the stuck-spot helper pops a Sight, after which VBM walks
        // straight there (the circles go once the real traps show). Two failed walks are enough to know.
        if (combatWalks >= 2 && TrapsMatter && !usedThisFloor.Contains(Pomander.Sight) && !usedThisFloor.Contains(Pomander.Safety)
            // Before the wall only from a stack of two: the last Sight is for 81-99.
            && Snap.Count(Pomander.Sight) >= (floor >= 81 ? 1 : 2) && UsePomanderTracked(Pomander.Sight, now))
        {
            combatWalks++;
            combatWatchSince = now;
            combatWatchPos = player.Position;
            Note($"Floor {floor}: {target.Name.TextValue} is past the possible-trap circles, using a Pomander of Sight so VBM can see the real ones.");
            return true;
        }

        // Never a blind walk while traps can be anywhere: floor 21 (13:22) walked a straight
        // vnavmesh line to a Palace Puk onto a landmine, HP 45% -> 11%. Around the trap spots or not at all.
        combatWalks++;
        if (TrapsMatter)
        {
            if (!SafeMoveTo(target.Position, target.Name.TextValue, now, optional: true)) return false;
            combatWalkUntil = now + TimeSpan.FromSeconds(6);
            combatWalkStarted = now;
            Halt("combat-walk", true);
        }
        else
        {
            combatWalkUntil = now + TimeSpan.FromSeconds(5);
            combatWalkStarted = now;
            Halt("combat-walk", true);
            Navmesh.MoveTo(target.Position);
        }
        watchSince = DateTime.MinValue;
        Note($"Floor {floor}: stuck {dist:F0} y from {target.Name.TextValue}{(inCombat ? " in a fight" : string.Empty)}, walking the way round ({combatWalks}).");
        return true;
    }

    /// <summary>
    /// Floor 48 (14:44): sixteen minutes "fighting" a Nightmare Dragon on the other side of a
    /// wall, close enough that it never counted as out of reach, its HP never moving, potions
    /// going down. If the target's HP hasn't dropped in 45s, walk off (VBM held) to the Cairn or
    /// somewhere else so it leashes, and let VBM pick a fight it can actually have.
    /// </summary>
    private bool NoProgress(DateTime now, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player)
    {
        if (Plugin.TargetManager.Target is not IBattleNpc target || target.IsDead || !GameActions.IsEnemy(target))
        {
            progressSince = DateTime.MinValue;
            return false;
        }
        if (progressSince == DateTime.MinValue || target.GameObjectId != progressTarget || target.CurrentHp < progressHp)
        {
            progressTarget = target.GameObjectId;
            progressHp = target.CurrentHp;
            progressSince = now;
            return false;
        }
        if (now - progressSince < TimeSpan.FromSeconds(45) || disengages >= 8 || SafeNavBusy) return false;

        disengages++;
        progressSince = now;
        // Floor 71 (attempt 34, WAR): 23 minutes in one spot, no weaponskill at all, only our own defensives; every walk-off
        // kicked a path and nothing moved. Cause unknown: write down everything that could explain it.
        Plugin.Log.Info("Floor {Floor}: no progress on {Name}: {Dist:F1} y (hitbox {Hb:F1}, height {Dy:F1}), our statuses [{Statuses}], " +
                        "VBM ai {Ai} preset {Preset}, navmesh busy {Busy}, halted {Halted}, dodge {Dodge}, gaze {Gaze}",
            floor, target.Name.TextValue, Vector3.Distance(target.Position, player.Position), target.HitboxRadius,
            target.Position.Y - player.Position.Y,
            string.Join(", ", player.StatusList.Where(st => st.StatusId != 0).Select(st => $"{st.GameData.Value.Name.ExtractText()}#{st.StatusId}")),
            Vbm.AiEnabled, Vbm.ActivePreset ?? "?", Navmesh.Busy, Halted, dodgeHeld, lookingAway);

        // Floor 72 (04:03, DRG): a Palace Wolf standing among possible-trap circles. VBM won't step into
        // them, stays out of melee range and never swings; walking off didn't shake it. Every other try,
        // switch the circles off for a few seconds so VBM can close in and land hits.
        var tp = new Vector2(target.Position.X, target.Position.Z);
        if (TrapsMatter && disengages % 2 == 1 && TrapSpots().Any(sp => Vector2.Distance(new Vector2(sp.X, sp.Z), tp) < 6f))
        {
            trapHintsOffUntil = now + TimeSpan.FromSeconds(10);
            UpdateTrapAvoidance(now);
            Note($"Floor {floor}: {target.Name.TextValue}'s HP hasn't moved in 45s and it stands among trap circles: ignoring them for 10s to get to it ({disengages}).");
            return false;
        }

        var goal = PickNudgeTarget(player.Position) ?? player.Position;
        Halt("combat-walk", true);
        combatWalkUntil = now + TimeSpan.FromSeconds(12);
        combatWalkStarted = now;
        var started = TrapsMatter ? SafeMoveTo(goal, "away from a fight going nowhere", now, optional: true) : Navmesh.MoveTo(goal) || true;
        Note($"Floor {floor}: {target.Name.TextValue}'s HP hasn't moved in 45s, walking off so it gives up ({disengages}){(started ? string.Empty : ", no clean way")}.");
        if (!started)
        {
            combatWalkUntil = DateTime.MinValue;
            Halt("combat-walk", false);
            return false;
        }
        return true;
    }
}
