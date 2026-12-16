using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Ranged jobs and healers with two or more monsters on them: one target until it's dead. VBM's targeting picks
/// the closest enemy every frame, and its Deep Dungeon kiting keeps 9-25y from that target, so two monsters
/// coming from different sides made the target flip and the character run back and forth (user report).
/// Here the Focus preset (VBM only picks a target when there's none) goes on, and we keep the target valid:
/// the one with the least HP left, so the fight gets smaller as fast as possible.
/// </summary>
public sealed partial class Runner
{
    private bool focusPreset;
    private DateTime focusFewSince = DateTime.MinValue;
    private DateTime lastFocusTick = DateTime.MinValue;

    /// <summary>The preset VBM should be running now.</summary>
    private string WantedPreset => focusPreset && Vbm.HasFocusPreset ? Ipc.Vbm.FocusName(Config.VbmPreset) : Config.VbmPreset;

    private void FocusOneTarget(DateTime now)
    {
        if (now - lastFocusTick < TimeSpan.FromSeconds(0.25)) return;
        lastFocusTick = now;
        // Pulling one out of a coffer's pack: that holds the Focus preset itself.
        if (lureHeld || focusForced) return;
        var player = GameActions.Player;
        var on = player != null && !GameActions.IsDead && GameActions.InCombat && !Snap.IsBossFloor
                 && !GameActions.HasStatus(Ids.Transfigured) && player.ClassJob.Value.Role is 3 or 4 && Vbm.HasFocusPreset;
        var fight = on
            ? Plugin.ObjectTable.OfType<IBattleNpc>()
                .Where(n => GameActions.IsEnemy(n) && !n.IsDead && n.CurrentHp > 0 && n.IsTargetable && InFight(n)
                            && n.TargetObjectId == player!.GameObjectId && Vector3.Distance(n.Position, player.Position) < 35f)
                .ToList()
            : [];

        if (!focusPreset)
        {
            if (fight.Count < 2) return;
            SetFocus(true);
            focusFewSince = DateTime.MinValue;
        }
        else if (fight.Count < 2)
        {
            // Down to one (or none): back to VBM's own targeting after a moment, so a third one pulled
            // on the way doesn't flip us straight back.
            if (focusFewSince == DateTime.MinValue) focusFewSince = now;
            if (fight.Count == 0 || now - focusFewSince > TimeSpan.FromSeconds(2)) { SetFocus(false); return; }
        }
        else focusFewSince = DateTime.MinValue;

        if (fight.Count == 0) return;
        // VBM won't pick a new one while something is targeted: a dead or idle target is replaced here.
        if (Plugin.TargetManager.Target is IBattleNpc t && !t.IsDead && t.CurrentHp > 0 && GameActions.IsEnemy(t) && InFight(t)) return;
        var pick = fight
            .OrderBy(n => n.MaxHp > 0 ? (float)n.CurrentHp / n.MaxHp : 1f)
            .ThenBy(n => Vector3.Distance(n.Position, player!.Position))
            .First();
        Plugin.TargetManager.Target = pick;
        Plugin.Log.Debug("Floor {Floor}: {Count} on us, sticking to {Name}", floor, fight.Count, pick.Name.TextValue);
    }

    private void SetFocus(bool want)
    {
        if (focusPreset == want) return;
        focusPreset = want;
        if (!Halted) Vbm.ActivatePreset(WantedPreset);
        Plugin.Log.Debug("Floor {Floor}: VBM targeting {Mode}", floor, want ? "held on one target" : "back to its own");
    }
}
