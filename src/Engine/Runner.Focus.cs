using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using AutoPalace.Learning;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// Two or more monsters on us: who dies first is ours to decide, not VBM's. Its targeting picks the closest enemy
/// every frame (its own source), which made ranged jobs flip and zigzag, and left a Slime alive until it blew up
/// (floor 115, attempt 29). Here the Focus preset (VBM only picks a target when there's none) goes on and the target
/// is chosen by what the handbook and the bestiary say makes a monster dangerous:
/// - a timed killer close to its mark (the blow-ups are KillBlowUpsInTime's; enrages, draw-ins, Charybdis);
/// - a healer of other monsters (Wamoura, 181-190: "kill the Wamoura first");
/// - what hurt us before, or what NecroLens and the community flag;
/// - the closest to dying (one fewer attacker soonest).
/// Witched monsters (frogs hit for next to nothing) and an Imp under Ice Spikes come last. A new pick needs a clear
/// lead over the current one, so the target doesn't flip.
/// </summary>
public sealed partial class Runner
{
    private bool focusPreset;
    private DateTime focusFewSince = DateTime.MinValue;
    private DateTime lastFocusTick = DateTime.MinValue;
    private ulong focusPick;

    /// <summary>The preset VBM should be running now.</summary>
    private string WantedPreset => focusPreset && Vbm.HasFocusPreset ? Ipc.Vbm.FocusName(Config.VbmPreset) : Config.VbmPreset;

    private void FocusOneTarget(DateTime now)
    {
        if (now - lastFocusTick < TimeSpan.FromSeconds(0.25)) return;
        lastFocusTick = now;
        // Pulling one out of a group, or a blow-up to kill: those hold the Focus preset themselves.
        if (lureHeld || focusForced) return;
        var player = GameActions.Player;
        var on = player != null && !GameActions.IsDead && GameActions.InCombat && !Snap.IsBossFloor
                 && !GameActions.HasStatus(Ids.Transfigured) && Vbm.HasFocusPreset;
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
        var scored = fight.Select(n => (Npc: n, Score: TargetScore(n, player!, now))).OrderByDescending(x => x.Score).ToList();
        var best = scored[0];
        var current = Plugin.TargetManager.Target as IBattleNpc;
        var currentValid = current != null && !current.IsDead && current.CurrentHp > 0 && GameActions.IsEnemy(current) && InFight(current);
        if (currentValid)
        {
            if (current!.GameObjectId == best.Npc.GameObjectId) return;
            var currentScore = scored.FirstOrDefault(x => x.Npc.GameObjectId == current.GameObjectId).Score;
            // Hornets and blow-ups are set elsewhere; anything else needs a clear lead to take over.
            if (scored.Any(x => x.Npc.GameObjectId == current.GameObjectId) && best.Score < currentScore + 15) return;
        }
        Plugin.TargetManager.Target = best.Npc;
        if (focusPick != best.Npc.GameObjectId)
        {
            focusPick = best.Npc.GameObjectId;
            Plugin.Log.Debug("Floor {Floor}: {Count} on us, target {Name} ({Score:F0}; {Others})", floor, fight.Count, best.Npc.Name.TextValue,
                best.Score, string.Join(", ", scored.Skip(1).Select(x => $"{x.Npc.Name.TextValue} {x.Score:F0}")));
        }
    }

    /// <summary>How urgently this monster should die.</summary>
    private float TargetScore(IBattleNpc n, Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, DateTime now)
    {
        var s = 0f;
        if (n.StatusList.Any(st => Ids.Disabling.Contains(st.StatusId))) s -= 100;   // witched: next to no damage
        if (HasIceSpikes(n) && PhysicalAttacker(player)) s -= 80;
        if (IsHornet(n)) s += 90;                                                      // Final Sting

        var beast = Bestiary.Get(n.NameId, floor);
        if (beast != null)
        {
            if (beast.Abilities.Any(a => a.Note.Contains("heals another", StringComparison.OrdinalIgnoreCase))) s += 70;
            // On a timer: the closer to the mark, the sooner it must die.
            var timed = beast.Abilities.Where(a => a.AfterPullSeconds > 0).Select(a => a.AfterPullSeconds - SecondsInFight(n, now))
                .Where(l => l > -5).DefaultIfEmpty(double.MaxValue).Min();
            if (timed < 25) s += 60 - (float)Math.Max(0, timed);
            if (beast.Abilities.Any(DeadlyInterruptible)) s += 15;
            s += beast.Danger * 12;
            if (beast.Dangerous) s += 10;
        }
        if (Brain.IsDangerous(n.BaseId)) s += 25;

        var hp = n.MaxHp > 0 ? (float)n.CurrentHp / n.MaxHp : 1f;
        s += 30 * (1 - hp);
        // A little for the one already in reach.
        s -= 0.4f * Math.Max(0, Vector3.Distance(n.Position, player.Position) - n.HitboxRadius - 5f);
        return s;
    }

    private void SetFocus(bool want)
    {
        if (focusPreset == want) return;
        focusPreset = want;
        if (!want) focusPick = 0;
        if (!Halted) Vbm.ActivatePreset(WantedPreset);
        Plugin.Log.Debug("Floor {Floor}: VBM targeting {Mode}", floor, want ? "held on one target" : "back to its own");
    }
}
