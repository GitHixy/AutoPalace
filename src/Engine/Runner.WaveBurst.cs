using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AutoPalace.Engine;

/// <summary>
/// A tank's strong hits on Ah Puch (140) go to his Followers (<see cref="WaveClock"/>). With the gauge already spent on
/// him, a tank needs 20 seconds and more for each, and the second is still alive at the Scream.
/// </summary>
public sealed unsafe partial class Runner
{
    private const string WarModule = "BossMod.Autorotation.VeynWAR";

    /// <summary>The buff to keep for the wave, by job, as VBM's rotation names it.</summary>
    private static readonly Dictionary<string, (string Module, string Track)> WaveBuffs = new()
    {
        ["WAR"] = (WarModule, "IR"), // Berserk at level 60
        ["PLD"] = ("BossMod.Autorotation.xan.PLD", "Buffs"),
        ["DRK"] = ("BossMod.Autorotation.xan.DRK", "Delirium"),
        ["GNB"] = ("BossMod.Autorotation.xan.GNB", "Buffs"),
    };

    private readonly Dictionary<(string Module, string Track), string> waveTracks = [];
    private DateTime waveFightSince = DateTime.MinValue;
    private DateTime lastWaveTick = DateTime.MinValue;
    private BurstMode? waveMode;

    private void BurstOnWaves(DateTime now)
    {
        if (now - lastWaveTick < TimeSpan.FromSeconds(0.25)) return;
        lastWaveTick = now;
        var player = GameActions.Player;
        if (player == null || GameActions.IsDead || !WaveBuffs.TryGetValue(GameActions.JobAbbreviation, out var buff)
            || GameActions.HasStatus(Ids.Transfigured)) { ClearWaveTracks(); return; }
        var foes = Plugin.ObjectTable.OfType<IBattleNpc>()
            .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && Vector3.Distance(n.Position, player.Position) < 60f)
            .ToList();
        var boss = foes.FirstOrDefault(n => n.En().Contains("Ah Puch", StringComparison.OrdinalIgnoreCase));
        if (boss == null) { ClearWaveTracks(); return; }
        if (waveFightSince == DateTime.MinValue)
        {
            if ((boss.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) == 0) return;
            waveFightSince = now;
        }

        var add = foes.FirstOrDefault(n => n.GameObjectId == heldAddId);
        var mode = WaveClock.Mode((now - waveFightSince).TotalSeconds, foes.Count > 1,
            add != null && GameActions.FlatDistance(player.Position, add.Position) <= AddReach(add) + 1f,
            boss.MaxHp > 0 && BossFinish.First((float)boss.CurrentHp / boss.MaxHp, "Follower"));
        if (mode != waveMode)
        {
            waveMode = mode;
            Plugin.Log.Info("Floor {Floor}: strong hits: {Mode} (next Followers in {Left:F0}s, {Foes} up)", floor, mode,
                WaveClock.ToNext((now - waveFightSince).TotalSeconds), foes.Count - 1);
        }

        SetWaveTrack(buff.Module, buff.Track, mode == BurstMode.Spend ? "Force" : "Delay");
        if (buff.Module != WarModule) return;
        // Infuriate gives 50: with more than that in the gauge it would be lost.
        var gauge = JobGaugeManager.Instance()->Warrior.BeastGauge;
        SetWaveTrack(WarModule, "Infuriate", mode == BurstMode.Spend && gauge <= 50 ? "ForceIfNoNC" : "Delay");
        SetWaveTrack(WarModule, "FC", mode == BurstMode.Save ? "Delay" : "Automatic");
        SetWaveTrack(WarModule, "Burst", mode == BurstMode.Spend ? "Spend" : "Automatic");
    }

    private void SetWaveTrack(string module, string track, string value)
    {
        if (waveTracks.TryGetValue((module, track), out var had) && had == value) return;
        waveTracks[(module, track)] = value;
        var ok = false;
        foreach (var preset in new[] { Config.VbmPreset, Ipc.Vbm.FocusName(Config.VbmPreset) })
            ok |= Vbm.SetTransient(preset, module, track, value);
        if (!ok) Plugin.Log.Debug("Floor {Floor}: VBM wouldn't take {Value} on {Track}", floor, value, track);
    }

    private void ClearWaveTracks()
    {
        waveMode = null;
        foreach (var (module, track) in waveTracks.Keys)
            foreach (var preset in new[] { Config.VbmPreset, Ipc.Vbm.FocusName(Config.VbmPreset) })
                Vbm.ClearTransient(preset, module, track);
        waveTracks.Clear();
    }

    private void EndWaveBurst()
    {
        waveFightSince = DateTime.MinValue;
        ClearWaveTracks();
    }
}
