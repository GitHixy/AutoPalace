using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Engine;
using AutoPalace.Game;
using AutoPalace.Learning;
using AutoPalace.UI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace AutoPalace.Windows;

/// <summary>
/// A compact card shown while a run is going, in three blocks: NOW (what it's doing and why, the set
/// clock, pomanders, warnings), LEARNING (how this way of playing has gone here, what the brain knows,
/// the latest thing it picked up) and the footer (stats, last event, buttons). Every line is clipped
/// to the card's width, so nothing spills.
/// </summary>
public sealed class StatusOverlay
{
    private const float Width = 380f;

    private static readonly (Pomander P, string Label)[] Pomanders =
    [
        // Two rows of eight: all sixteen, the ones the bot leans on first.
        (Pomander.Steel, "Steel"), (Pomander.Strength, "Str"), (Pomander.Raising, "Raise"), (Pomander.Witching, "Witch"),
        (Pomander.Safety, "Safety"), (Pomander.Sight, "Sight"), (Pomander.Serenity, "Seren"), (Pomander.Purity, "Purity"),
        (Pomander.Resolution, "Resol"), (Pomander.Lust, "Lust"), (Pomander.Rage, "Rage"), (Pomander.Intuition, "Intuit"),
        (Pomander.Affluence, "Afflu"), (Pomander.Flight, "Flight"), (Pomander.Alteration, "Alter"), (Pomander.Fortune, "Fortune"),
    ];

    private readonly Plugin plugin;
    private float contentHeight = 320f;

    public StatusOverlay(Plugin plugin)
    {
        this.plugin = plugin;
    }

    public void Draw()
    {
        var cfg = plugin.Configuration;
        var runner = plugin.Runner;
        if (!cfg.ShowOverlay || !runner.Running) return;
        if (Plugin.ClientState.IsGPosing) return;

        var flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoFocusOnAppearing
                    | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoCollapse;
        if (cfg.OverlayLocked) flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;

        using var theme = Theme.Push();
        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(new Vector2(vp.Pos.X + vp.Size.X * 0.5f, vp.Pos.Y + 70), ImGuiCond.FirstUseEver, new Vector2(0.5f, 0));
        // Width: drag the edge (kept between 300 and 1000). Height follows the content (last frame's).
        ImGui.SetNextWindowSize(new Vector2(Width, contentHeight), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSizeConstraints(new Vector2(300, contentHeight), new Vector2(1000, contentHeight));
        ImGui.SetNextWindowBgAlpha(0.9f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6, 3));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12, 10));
        if (ImGui.Begin("AutoPalace status###AutoPalaceOverlayV4", flags))
        {
            Header(runner);
            Theme.UpdateBanner(plugin.Updates.NewerVersion, compact: true);
            if (runner.Snap.InPalace) Now(runner);
            else Line(runner.Step, Theme.Text);
            Learning(runner);
            Footer(runner, cfg);
            contentHeight = ImGui.GetCursorPosY() + ImGui.GetStyle().WindowPadding.Y;
        }
        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    // ------------------------------------------------------------------ helpers

    private static float W => ImGui.GetContentRegionAvail().X;

    /// <summary>One line of text, cut with an ellipsis at the card's edge.</summary>
    private static void Line(string text, Vector4 color, float indent = 0)
    {
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        Theme.ClipText(dl, new Vector2(p.X + indent, p.Y), W - indent, text, Theme.U32(color));
        ImGui.Dummy(new Vector2(W, ImGui.GetTextLineHeight()));
    }

    /// <summary>A caption on the left and a value on the right of the same line.</summary>
    private static void Pair(string caption, string value, Vector4 valueColor)
    {
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var vw = Math.Min(ImGui.CalcTextSize(value).X, W * 0.62f);
        Theme.ClipText(dl, p, W - vw - 8, caption, Theme.U32(Theme.TextMuted));
        Theme.ClipText(dl, new Vector2(p.X + W - vw, p.Y), vw, value, Theme.U32(valueColor));
        ImGui.Dummy(new Vector2(W, ImGui.GetTextLineHeight()));
    }

    private static void Section(string title)
    {
        ImGui.Dummy(new Vector2(0, 3));
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var ts = ImGui.CalcTextSize(title);
        dl.AddText(p, Theme.U32(Theme.GoldDim), title);
        var y = p.Y + ts.Y * 0.55f;
        dl.AddLine(new Vector2(p.X + ts.X + 6, y), new Vector2(p.X + W, y), Theme.U32(Theme.LineSoft), 1f);
        ImGui.Dummy(new Vector2(W, ts.Y));
    }

    // ------------------------------------------------------------------ blocks

    private static void Header(Runner runner)
    {
        var (badge, color) = runner.Phase switch
        {
            Phase.Dead => ("KO", Theme.Bad),
            Phase.Error => ("Error", Theme.Bad),
            Phase.Boss => ("Boss", Theme.Warn),
            _ => (runner.Phase.ToString(), Theme.Crystal),
        };
        var w = W;
        Theme.Icon(FontAwesomeIcon.Dungeon, Theme.Gold);
        ImGui.SameLine();
        ImGui.TextColored(Theme.Gold, "AutoPalace");
        ImGui.SameLine();
        ImGui.TextColored(Theme.TextFaint, runner.Run?.Kind == RunKind.Title ? "title run" : runner.Run != null ? "practice" : string.Empty);

        var floor = runner.Snap.InPalace ? $"Floor {runner.Floor}" : string.Empty;
        var right = ImGui.CalcTextSize(badge).X + 14 + ImGui.CalcTextSize(floor).X + 8;
        ImGui.SameLine(w - right + 12);
        ImGui.TextColored(Theme.GoldBright, floor);
        ImGui.SameLine();
        Theme.Badge(badge, color, filled: true);

        Badges(runner);
        // What's working for us on this floor (more coffers, fewer monsters, the hoard...).
        var effects = runner.FloorEffects();
        if (effects.Count > 0)
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + W);
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Crystal);
            ImGui.TextWrapped("Active: " + string.Join(" · ", effects));
            ImGui.PopStyleColor();
            ImGui.PopTextWrapPos();
        }

        // How close the Cairn is to opening.
        if (runner.PassageLine != null)
        {
            // A notch per kill the Cairn needs (the quota the last floor opened at), lit as the kills come in; full
            // and glowing once it's open. The game gives stages, not a share (user: the % looked random).
            var open = runner.Snap.PassageActive;
            var quota = Math.Max(runner.CairnQuota, runner.CairnKills + 1);
            var kills = open ? quota : runner.CairnKills;
            Theme.Gauge(FontAwesomeIcon.Dungeon, "Cairn", open ? "open" : $"{kills} kill{(kills == 1 ? "" : "s")}",
                open ? 1f : Math.Min(kills / (float)quota, 0.95f), W, open ? Theme.Good : Theme.Crystal, notches: quota, pulse: open);
            ImGui.Dummy(new Vector2(0, 1));
        }

        // Countdowns on the monsters we pulled: blow-ups, enrages, draw-ins the bestiary times from the pull.
        foreach (var timer in runner.SkillTimers.Take(4))
        {
            var col = timer.Witched ? Theme.Good : timer.Left <= 5 ? Theme.Bad : timer.Left <= 10 ? Theme.Warn : Theme.Crystal;
            var when = timer.Witched ? "witched" : timer.Left > 0 ? $"in {timer.Left:0}s" : "now";
            ImGui.TextColored(col, $"{timer.Monster}: {timer.Skill} {when}");
        }

        // Job, aetherpool, buffs, potions, the hoard, the pace: compact tiles, three to a row.
        if (runner.Snap.InPalace)
        {
            ImGui.Dummy(new Vector2(0, 1));
            var arm = runner.Snap.WeaponLevel;
            var armor = runner.Snap.ArmorLevel;
            var lvl = AutoPalace.Game.GameActions.Player?.Level ?? 0;
            TileRow(
                w => Theme.Tile(FontAwesomeIcon.UserShield, AutoPalace.Game.GameActions.JobAbbreviation, $"level {lvl}",
                    lvl >= 60 ? Theme.Good : Theme.Crystal, w, valueColor: Theme.GoldBright,
                    tip: "The job, and the level the Palace has taken it to (60 is the cap down here)."),
                w => Theme.Tile(FontAwesomeIcon.Khanda, $"+{arm}", "arm", arm >= 99 ? Theme.Good : Theme.Crystal, w, meter: arm / 99f,
                    tip: "Aetherpool arm: the weapon's strength down here (99 is the cap)."),
                w => Theme.Tile(FontAwesomeIcon.ShieldAlt, $"+{armor}", "armor", armor >= 99 ? Theme.Good : Theme.Crystal, w, meter: armor / 99f,
                    tip: "Aetherpool armor: the gear's defence down here (99 is the cap)."));

            // Pomander buffs up, each with a ring that empties as it runs down.
            var first = true;
            foreach (var (id, name) in new[] { (AutoPalace.Game.Ids.Steel, "Steel"), (AutoPalace.Game.Ids.Strength, "Strength") })
            {
                var left = AutoPalace.Game.GameActions.BuffLeft(id, name);
                if (left <= 0) continue;
                if (first) ImGui.Dummy(new Vector2(0, 1)); else ImGui.SameLine(0, 6);
                Theme.TimerChip($"{name} {TimeSpan.FromSeconds(left):m\\:ss}", left, 480f, name == "Steel" ? Theme.Crystal : Theme.Gold);
                first = false;
            }
        }

        var t = runner.TitleState;
        if (runner.Snap.InPalace && t.Active)
        {
            var bag = AutoPalace.Game.GameActions.ItemCount(AutoPalace.Game.Ids.SustainingPotion);
            var net = t.PotionsFound - t.PotionsUsed;
            var pace = runner.RunPace();
            var good = pace.Floors > 0 && pace.Stuck == 0 && pace.AvgSeconds < 120;
            TileRow(
                w => Theme.Tile(FontAwesomeIcon.Flask, $"{bag} in bag", $"+{t.PotionsFound} / -{t.PotionsUsed} ({(net >= 0 ? "+" : "")}{net})",
                    net >= 0 ? Theme.Good : Theme.Warn, w,
                    tip: "Sustaining Potions this attempt: found in coffers, drunk, and what's in the bag."),
                w => Theme.Tile(FontAwesomeIcon.Gem, $"{t.HoardFound}", "accursed hoard", t.HoardFound > 0 ? Theme.Gold : Theme.TextMuted, w,
                    valueColor: t.HoardFound > 0 ? Theme.GoldBright : Theme.Text, tip: "Pieces of the Accursed Hoard dug up this attempt."),
                w => Theme.Tile(FontAwesomeIcon.Stopwatch, $"{runner.FloorTime:m\\:ss}",
                    pace.Floors > 0 ? $"avg {TimeSpan.FromSeconds(pace.AvgSeconds):m\\:ss} · stuck {pace.Stuck}" : "this floor",
                    good ? Theme.Good : Theme.Crystal, w,
                    tip: pace.Floors > 0
                        ? $"This floor's time. The attempt: {TimeSpan.FromSeconds(pace.AvgSeconds):m\\:ss} a floor on average, slowest floor {pace.SlowestFloor} ({TimeSpan.FromSeconds(pace.Slowest):m\\:ss}), stuck {pace.Stuck} times."
                        : "This floor's time."));
        }
    }

    /// <summary>Tiles side by side, sharing the width.</summary>
    private static void TileRow(params Action<float>[] tiles)
    {
        const float gap = 5f;
        var w = (W - gap * (tiles.Length - 1)) / tiles.Length;
        ImGui.Dummy(new Vector2(0, 1));
        for (var i = 0; i < tiles.Length; i++)
        {
            if (i > 0) ImGui.SameLine(0, gap);
            tiles[i](w);
        }
    }

    /// <summary>Who's in charge right now: VBM fighting, AutoPalace holding it for something, vnavmesh walking.</summary>
    private static void Badges(Runner runner)
    {
        var list = new List<(string Label, Vector4 Color, bool Filled, string Tip)>();
        var halts = runner.HaltReasons;
        if (halts.Count > 0)
        {
            list.Add(("VBM paused", Theme.Warn, false, "AutoPalace has switched VBM's AI off for a moment."));
            list.Add(($"AutoPalace: {string.Join(", ", halts)}", Theme.Gold, true, "What AutoPalace is doing itself while VBM is paused."));
        }
        else if (runner.VbmAiOn)
        {
            list.Add(("VBM in control", Theme.Good, false, "VBM fights, dodges and explores the floor."));
            if (runner.MovementHold is { } hold)
                list.Add(($"AutoPalace: {hold}", Theme.Gold, true, "VBM still fights, but AutoPalace decides where the character stands."));
        }
        else
        {
            list.Add(("VBM off", Theme.Bad, false, "VBM's AI isn't running."));
        }
        if (runner.Navmesh.Busy)
            list.Add(("vnavmesh walking", Theme.Crystal, false, "vnavmesh is walking a route AutoPalace planned (around traps and sleeping monsters)."));
        if (runner.Transformed)
            list.Add(("Transformed", Theme.Warn, false, "A transformation pomander is active: no healing or potions until it ends."));
        if (runner.RaisingReady)
            list.Add(("Raising ready", Theme.Good, false, "A Pomander of Raising is armed: one KO gets us back up."));
        if (runner.HeldTarget is { } held)
            list.Add(($"Target: {held}", Theme.Crystal, true, "Two or more on us: AutoPalace picked who dies first and every action goes on it."));
        if (runner.DangerName is { } danger)
            list.Add(($"Danger: {danger}", Theme.Bad, true, "A monster the brain, the bestiary or the community flags as a killer is close."));
        if (runner.Snap.InPalace)
        {
            // The Cairn's own gauge says when it's open (user: the badge said it twice); boss floors have none.
            if (runner.StuckThisFloor > 0)
                list.Add(($"Stuck x{runner.StuckThisFloor}", Theme.Warn, false, "Times the character got stuck on this floor and had to work its way out."));
            if (runner.Snap.RoomsTotal > 0)
                list.Add(($"Map {runner.Snap.RoomsRevealed}/{runner.Snap.RoomsTotal}", Theme.TextMuted, false,
                    "Rooms revealed out of this floor's rooms. The layout, the route and what stood where go to the community atlas."));
        }

        var avail = W;
        var first = true;
        foreach (var (label, color, filled, tip) in list)
        {
            var width = ImGui.CalcTextSize(label).X + 14;
            if (!first)
            {
                if (avail - width - 6 > 0) ImGui.SameLine(0, 6);
                else avail = W;
            }
            Theme.Badge(label, color, filled);
            if (ImGui.IsItemHovered()) Theme.Tooltip(tip);
            avail -= width + 6;
            first = false;
        }
    }

    private void Now(Runner runner)
    {
        Section("NOW");
        Line(runner.Step, Theme.Text);
        if (runner.Plan is { } plan)
        {
            // The plan and why it was chosen, e.g. "Steady · best known, level 60 is enough".
            var name = plan.Arm.Label.Split(':')[0];
            Line($"{name} · {plan.Why}", plan.Caution || runner.Caution ? Theme.Warn : Theme.TextMuted);
        }

        // Set clock: time left in the set; green while the pace would finish it in time, amber/red when it wouldn't.
        var done = (runner.Floor - 1) % 10;
        var projected = done >= 1 ? TimeSpan.FromSeconds(runner.SetTime.TotalSeconds / done * 10) : (TimeSpan?)null;
        var pace = projected is { } p ? p.TotalMinutes > 55 ? Theme.Bad : p.TotalMinutes > 45 ? Theme.Warn : Theme.Good : Theme.Crystal;
        ImGui.Dummy(new Vector2(0, 2));
        var left = TimeSpan.FromMinutes(60) - runner.SetTime;
        if (left < TimeSpan.Zero) left = TimeSpan.Zero;
        // Drains as the hour goes; a notch per floor; breathes once under ten minutes.
        Theme.Gauge(FontAwesomeIcon.Hourglass, $"Set · floor {done + 1}/10", $"{left:mm\\:ss} left",
            Math.Clamp((float)(left.TotalMinutes / 60.0), 0f, 1f), W, pace, notches: 10, pulse: left.TotalMinutes < 10);

        // Pomanders: a grid, count on top, name under it, empty ones dimmed.
        ImGui.Dummy(new Vector2(0, 2));
        if (ImGui.BeginTable("##poms", 8, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.NoPadOuterX))
        {
            foreach (var (pom, text) in Pomanders)
            {
                ImGui.TableNextColumn();
                var n = runner.Snap.Count(pom);
                var key = pom is Pomander.Raising or Pomander.Steel or Pomander.Strength;
                Centered(n.ToString(), n == 0 ? Theme.TextFaint : key ? Theme.GoldBright : Theme.CrystalBright);
                Centered(text, n == 0 ? Theme.TextFaint : Theme.TextMuted);
            }
            ImGui.EndTable();
        }

        // What's against us right now, only when there is something.
        var against = new[]
        {
            GameActions.HasStatus(Ids.ItemPenalty) || GameActions.ItemsBlocked ? "Item Penalty: no items" : null,
            GameActions.HasStatus(Ids.Pox) ? "Pox" : null,
            GameActions.NoNaturalRegen ? "No natural regen" : null,
        }.Where(s => s != null);
        var warn = string.Join("  ·  ", against);
        if (warn.Length > 0) Line(warn, Theme.Bad);
    }

    private static void Centered(string text, Vector4 color)
    {
        var cw = ImGui.GetContentRegionAvail().X;
        var tw = ImGui.CalcTextSize(text).X;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (cw - tw) * 0.5f));
        ImGui.TextColored(color, text);
    }

    private static void Learning(Runner runner)
    {
        var brain = runner.Brain;
        var data = brain.Data;
        Section("LEARNING");

        // How the current way of playing has gone in this set, the emergency line, the last floor's verdict.
        if (runner.Snap.InPalace && runner.Plan is { } plan)
        {
            var s = brain.Stats(Brain.Context(GameActions.Role, runner.Snap.Bracket), plan.Arm.Id);
            var name = plan.Arm.Label.Split(':')[0];
            var tune = brain.Tuning(runner.Snap.Bracket);
            var set = $"{runner.Snap.Bracket * 10 + 1}-{runner.Snap.Bracket * 10 + 10}";
            var r = runner.Telemetry.Recent.Count > 0 ? runner.Telemetry.Recent[^1] : null;
            TileRow(
                w => Theme.Tile(FontAwesomeIcon.Brain, name, s.N < 0.5 ? $"{set} · first try" : $"{set} · {s.N:F0} fl · {s.Deaths:F0} KO",
                    s.Deaths >= 0.5 ? Theme.Bad : Theme.Crystal, w, meter: s.N < 0.5 ? null : (float)s.AvgMinHp,
                    tip: s.N < 0.5 ? $"{name}: not played on {set} yet." : $"{name} on {set}: {s.N:F0} floors, lowest HP {s.AvgMinHp:P0} on average (the bar), {s.Deaths:F0} KO."),
                w => Theme.Tile(FontAwesomeIcon.Heartbeat, $"{tune.EmergencyHp:P0}", "emergency HP", Theme.Warn, w, meter: (float)tune.EmergencyHp,
                    tip: "Emergency pomanders go up below this HP (learned per set)."),
                w => Theme.Tile(FontAwesomeIcon.FlagCheckered,
                    r != null ? $"{TimeSpan.FromSeconds(r.Seconds):m\\:ss}" : "–",
                    r == null ? "last floor" : r.TimedOut ? $"{r.Floor}: out of time" : r.Died ? $"{r.Floor}: KO" : $"{r.Floor}: low {r.MinHp:P0} · {Brain.Reward(r):+0.0;-0.0}",
                    r == null ? Theme.TextMuted : r.Died || r.TimedOut ? Theme.Bad : r.MinHp < 0.4 ? Theme.Warn : Theme.Good, w,
                    tip: "The last floor: its time, the lowest HP and the score the brain gave it."));
        }

        var dangerous = data.Mobs.Values.Count(m => m.IsDangerous);
        ImGui.Dummy(new Vector2(0, 1));
        Line($"Knows {data.Floors} floors · {data.Mobs.Count} mobs ({dangerous} risky) · {data.Hits.Count} hits · {AutoPalace.Learning.Bestiary.Status}", Theme.TextFaint);
        if (!string.IsNullOrEmpty(brain.LastLesson))
            Line("› " + brain.LastLesson, Theme.Crystal);
    }

    private void Footer(Runner runner, Models.Configuration cfg)
    {
        if (runner.StopPending)
            Theme.Badge(runner.StopAtFloor > 0 ? $"Stops after floor {runner.StopAtFloor}" : "Stops after this set", Theme.Warn, filled: true);
        Theme.HairLine();
        ImGui.Dummy(new Vector2(0, 2));
        if (Theme.DangerButton("Stop")) runner.Stop("you pressed Stop");
        ImGui.SameLine();
        if (runner.StopPending)
        {
            if (Theme.GhostButton("Keep going")) runner.CancelStopAfterSet();
        }
        else if (Theme.GhostButton("After this set")) runner.StopAfterSet();
        ImGui.SameLine();
        if (Theme.GhostButton("Window")) plugin.MainWindow.IsOpen = true;
    }
}
