using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Boss adds that end the run if left alone. The Godmother (floor 90) sends bombs that blow up the
/// whole arena: they die first, then back to the boss. The list is by English name, most urgent first.
/// </summary>
public sealed unsafe partial class Runner
{
    private static readonly string[] PriorityAdds = ["Giddy Bomb", "Lava Bomb", "Grey Bomb", "Greybomb", "Bomb"];

    private readonly HashSet<ulong> addsAnnounced = [];
    private DateTime lastAddFocus = DateTime.MinValue;

    /// <summary>
    /// Bosses whose adds end the run if left up (Console Games Wiki): Spurge/Kirtimukha's hornets
    /// Final Sting, Ixtab/Ah Puch's adds bring Scream and Tornado, Tisiphone eats her Succubus to heal
    /// and her Zombies pin us. On these floors every add comes before the boss, the named ones first.
    /// </summary>
    private static readonly string[] KillAddsFirstBosses = ["Spurge", "Kirtimukha", "Ixtab", "Ah Puch", "Tisiphone"];

    /// <summary>Nybeth's adds come back when killed: the boss is the target, not them.</summary>
    private static readonly string[] IgnoreAddsBosses = ["Nybeth"];

    private static readonly string[] UrgentAdds = ["Fanatic Succubus", "Fanatic Zombie", "Palace Hornet", "Hornet"];

    private int AddRankFor(IBattleNpc n, string bossName, ulong bossId)
    {
        if (IgnoreAddsBosses.Any(b => bossName.Contains(b, StringComparison.OrdinalIgnoreCase))) return -1;
        var bomb = AddRank(n);
        if (bomb >= 0) return bomb;
        if (n.GameObjectId == bossId || !KillAddsFirstBosses.Any(b => bossName.Contains(b, StringComparison.OrdinalIgnoreCase)))
            return -1;
        var name = n.Name.TextValue;
        for (var i = 0; i < UrgentAdds.Length; i++)
            if (name.Contains(UrgentAdds[i], StringComparison.OrdinalIgnoreCase))
                return 10 + i;
        return 20;
    }

    private static int AddRank(IBattleNpc n)
    {
        var name = n.Name.TextValue;
        for (var i = 0; i < PriorityAdds.Length; i++)
            if (name.Contains(PriorityAdds[i], StringComparison.OrdinalIgnoreCase))
                return i;
        return -1;
    }

    /// <summary>In a boss fight: a priority add alive means it's the target until it dies.</summary>
    private void FocusPriorityAdds()
    {
        var now = DateTime.UtcNow;
        if (now - lastAddFocus < TimeSpan.FromSeconds(0.3)) return;
        lastAddFocus = now;

        var player = GameActions.Player;
        if (player == null) return;

        var near = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.IsTargetable && n.CurrentHp > 0
                        && Vector3.Distance(n.Position, player.Position) < 45f)
            .ToList();
        var boss = near.FirstOrDefault(n => n.GameObjectId == bossActorId) ?? near.OrderByDescending(n => n.MaxHp).FirstOrDefault();
        var bossName = boss?.Name.TextValue ?? string.Empty;
        var bossId = boss?.GameObjectId ?? 0;
        var add = near
            .Select(n => (Npc: n, Rank: AddRankFor(n, bossName, bossId)))
            .Where(x => x.Rank >= 0)
            .OrderBy(x => x.Rank)
            .ThenBy(x => x.Npc.CurrentHp)
            .Select(x => x.Npc)
            .FirstOrDefault();
        if (add == null) return;

        if (Plugin.TargetManager.Target?.GameObjectId != add.GameObjectId)
            Plugin.TargetManager.Target = add;
        if (addsAnnounced.Add(add.GameObjectId))
            Note($"Floor {floor}: {add.Name.TextValue} up, killing it first.");
    }
}
