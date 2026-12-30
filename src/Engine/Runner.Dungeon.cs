using System;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>The Palace of the Dead's part of the runner (the contract is the core's Runner.Contract).</summary>
public sealed unsafe partial class Runner
{
    private partial void FightBoss(DateTime now)
    {
        FocusPriorityAdds();
        BossTactics(now);
        BurstOnWaves(now);
    }

    private partial void EndBossTactics()
    {
        EndBombPush();
        EndTornadoWalk();
        EndDouseWalk();
        EndAddChase();
        HoldAddFocus(false);
        EndWaveBurst();
    }

    private partial void DungeonMobsFirst(DateTime now) => KeepFromHornets(now);

    private partial void DungeonMobsLate(DateTime now) => BraceForBerserk(now);

    private static partial bool IsRepeatingStinger(IBattleNpc n) => IsHornet(n);

    private partial (Pomander Pomander, string Why)? DecidePomander(PomanderContext c) => PomanderPolicy.Decide(c);

    /// <summary>Seconds from a boss hornet's spawn to its Final Sting cast (measured on floor 120 at 25-29).</summary>
    private const double BossStingAt = 26;

    /// <summary>
    /// Hornets' Final Sting comes every 22 s, not once (Runner.Hornet), and the bestiary times it only for some of them
    /// (none for Kirtimukha's): every hornet gets the repeating countdown, from when it joined the fight. A boss's
    /// hornets (Spurge, Kirtimukha) keep another clock: a pair comes every 58 s and Final Sting starts 25-29 s after
    /// the pair spawns, once (it dies of it).
    /// </summary>
    private partial SkillTimer? DungeonSkillTimer(IBattleNpc n, double secondsInFight, bool witched)
    {
        if (!IsHornet(n)) return null;
        var left = Snap.IsBossFloor ? BossStingAt - secondsInFight : StingEvery - secondsInFight % StingEvery;
        return new SkillTimer(n.En(), "Final Sting", left, witched, Snap.IsBossFloor ? BossStingAt : StingEvery);
    }

    private static partial bool NeverWake(IBattleNpc n) => false;

    private partial bool NeverWakeHandled => true;

    private partial string? DungeonMovementHold() => hornetHeld ? "Final Sting" : chaseHeld ? "on the add" : tornadoHeld ? "round the tornado" : douseHeld ? "leading the boss out of the puddle" : null;

    private partial bool DungeonHoldsFocus() => addFocusHeld;

    // The Palace has no stones.
    private partial (int Slot, string Why)? DecideStone(StoneMoment m) => null;

    private partial string? StoneKept(StoneMoment m) => null;

    private partial void ResetDungeonFloor()
    {
        hornetSince.Clear();
        berserkAnnounced.Clear();
    }
}
