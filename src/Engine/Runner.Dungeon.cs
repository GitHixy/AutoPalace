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
    }

    private partial void EndBossTactics()
    {
        EndBombPush();
        EndAddChase();
        HoldAddFocus(false);
    }

    private partial void DungeonMobsFirst(DateTime now) => KeepFromHornets(now);

    private partial void DungeonMobsLate(DateTime now) => BraceForBerserk(now);

    private static partial bool IsRepeatingStinger(IBattleNpc n) => IsHornet(n);

    private partial (Pomander Pomander, string Why)? DecidePomander(PomanderContext c) => PomanderPolicy.Decide(c);

    private partial void ResetOutsideErrands() => ResetSackState();

    private partial bool UpdateOutsideErrands(DateTime now) => UpdateSacks(now);
}
