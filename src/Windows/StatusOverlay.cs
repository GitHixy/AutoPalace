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

    private static readonly (Pomander P, string Name, FontAwesomeIcon Icon, Func<Vector4> Color, string What)[] Pomanders =
    [
        // Two rows of eight, by theme: what keeps us alive, what hits harder, the floor, the loot and the next floor.
        (Pomander.Steel, "Steel", FontAwesomeIcon.ShieldAlt, () => Theme.Crystal, "less damage taken"),
        (Pomander.Raising, "Raising", FontAwesomeIcon.Ankh, () => Theme.Good, "back up after a KO"),
        (Pomander.Witching, "Witching", FontAwesomeIcon.HatWizard, () => Theme.Crystal, "turns monsters into frogs and imps"),
        (Pomander.Purity, "Purity", FontAwesomeIcon.Tint, () => Theme.Crystal, "cures Pox"),
        (Pomander.Strength, "Strength", FontAwesomeIcon.FistRaised, () => Theme.Gold, "more damage dealt"),
        (Pomander.Rage, "Rage", FontAwesomeIcon.Dragon, () => Theme.Bad, "manticore form"),
        (Pomander.Lust, "Lust", FontAwesomeIcon.Heart, () => Theme.Bad, "succubus form"),
        (Pomander.Resolution, "Resolution", FontAwesomeIcon.Crown, () => Theme.Bad, "kuribu form"),
        (Pomander.Safety, "Safety", FontAwesomeIcon.Broom, () => Theme.Good, "disarms the floor's traps"),
        (Pomander.Sight, "Sight", FontAwesomeIcon.Eye, () => Theme.Good, "shows the traps and the map"),
        (Pomander.Serenity, "Serenity", FontAwesomeIcon.Dove, () => Theme.Good, "removes enchantments"),
        (Pomander.Intuition, "Intuition", FontAwesomeIcon.Search, () => Theme.Good, "shows an Accursed Hoard"),
        (Pomander.Affluence, "Affluence", FontAwesomeIcon.Coins, () => Theme.GoldBright, "more coffers next floor"),
        (Pomander.Fortune, "Fortune", FontAwesomeIcon.Gift, () => Theme.GoldBright, "coffers from kills"),
        (Pomander.Flight, "Flight", FontAwesomeIcon.Feather, () => Theme.CrystalBright, "fewer monsters next floor"),
        (Pomander.Alteration, "Alteration", FontAwesomeIcon.ExchangeAlt, () => Theme.CrystalBright, "turns monsters into mimics or worse"),
    ];

    private static readonly System.Collections.Generic.Dictionary<Pomander, (int Count, DateTime At, bool Gained)> pomSeen = [];
    private const double PomFlashSeconds = 2.5;

    /// <summary>How bright a card's flash is (1 when the count just changed, fading to 0), and whether it went up.</summary>
    private static (float Flash, bool Gained) PomFlash(Pomander pom, int count, bool inPalace)
    {
        var now = DateTime.UtcNow;
        // Outside the Palace the counts read 0: forget them, so going in doesn't light every card.
        if (!inPalace) { pomSeen.Remove(pom); return (0f, false); }
        if (!pomSeen.TryGetValue(pom, out var seen)) { pomSeen[pom] = (count, DateTime.MinValue, false); return (0f, false); }
        if (count != seen.Count) pomSeen[pom] = seen = (count, now, count > seen.Count);
        var age = (now - seen.At).TotalSeconds;
        if (age >= PomFlashSeconds) return (0f, seen.Gained);
        // A quick double pulse, then the fade.
        var fade = (float)(1 - age / PomFlashSeconds);
        var pulse = 0.75f + 0.25f * MathF.Cos((float)age * 9f);
        return (fade * pulse, seen.Gained);
    }

    /// <summary>Names that fit a card an eighth of the overlay wide.</summary>
    private static readonly System.Collections.Generic.Dictionary<Pomander, string> Short = new()
    {
        [Pomander.Raising] = "Raise", [Pomander.Witching] = "Witch", [Pomander.Strength] = "Str",
        [Pomander.Resolution] = "Resol", [Pomander.Serenity] = "Seren", [Pomander.Intuition] = "Intuit",
        [Pomander.Affluence] = "Afflu", [Pomander.Fortune] = "Fortn", [Pomander.Alteration] = "Alter",
    };

    private readonly Plugin plugin;
    private float contentHeight = 320f;
    /// <summary>
    /// Room kept above the buttons (user: the overlay went up and down as badges and the hornets' timers came and went):
    /// it grows at once, and shrinks only after the content has stayed shorter for a while.
    /// </summary>
    private float bodyHeight;
    private DateTime shorterSince = DateTime.MinValue;
    private const double ShrinkAfterSeconds = 6;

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
            var body = ImGui.GetCursorPosY();
            var now = DateTime.UtcNow;
            if (body >= bodyHeight - 0.5f) { bodyHeight = body; shorterSince = DateTime.MinValue; }
            else if (shorterSince == DateTime.MinValue) shorterSince = now;
            else if ((now - shorterSince).TotalSeconds >= ShrinkAfterSeconds) { bodyHeight = body; shorterSince = DateTime.MinValue; }
            var gap = bodyHeight - body - ImGui.GetStyle().ItemSpacing.Y;
            if (gap > 0.5f) ImGui.Dummy(new Vector2(0, gap));
            else if (bodyHeight > body) ImGui.SetCursorPosY(bodyHeight);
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

        // Floor and phase as two badges on the right (user: the floor as a badge like the phase).
        var floor = runner.Snap.InPalace ? $"Floor {runner.Floor}" : null;
        // Do we know this floor? (user: a fixed spot, left of the floor): always the same width so nothing moves.
        var atlas = floor != null ? runner.AtlasBadge : null;
        var atlasW = ImGui.CalcTextSize("Known x0000").X + 14;
        var right = ImGui.CalcTextSize(badge).X + 14 + (floor != null ? ImGui.CalcTextSize(floor).X + 14 + 6 : 0)
                    + (atlas != null ? atlasW + 6 : 0);
        ImGui.SameLine(w - right + 12);
        if (atlas is { } a)
        {
            Theme.Badge(a.Label, a.Level switch { 2 => Theme.Good, 1 => Theme.Crystal, 0 => Theme.Warn, _ => Theme.TextMuted },
                a.Level == 2, atlasW);
            if (ImGui.IsItemHovered()) Theme.Tooltip(a.Tip);
            ImGui.SameLine(0, 6);
        }
        if (floor != null)
        {
            Theme.Badge(floor, Theme.Gold, filled: true);
            ImGui.SameLine(0, 6);
        }
        Theme.Badge(badge, color, filled: true);

        Badges(runner);
        // What's working for us on this floor (more coffers, fewer monsters, the hoard...).
        // User: "compact but cool": a chip per effect, wrapping, the full story on hover.
        EffectChips(runner);

        // How close the Cairn is to opening.
        if (runner.PassageLine != null)
        {
            // A notch per kill up to the most a Cairn can need (8), lit kill by kill; the stretch from the third kill,
            // where it can open (the quota is random, 3-8), is marked. Full and glowing once it's open.
            var open = runner.Snap.PassageActive;
            var quota = Math.Max(runner.CairnQuota, runner.CairnKills + 1);
            var kills = runner.CairnKills;
            Theme.Gauge(FontAwesomeIcon.Dungeon, "Cairn", open ? "open" : $"{kills} kill{(kills == 1 ? "" : "s")}",
                open ? 1f : Math.Min(kills / (float)quota, 0.97f), W, open ? Theme.Good : Theme.Crystal, notches: quota, pulse: open,
                zoneFrom: open ? -1f : (Runner.CairnQuotaMin - 1) / (float)quota);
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
            // Raising has no clock (it lasts until a KO): a full ring, next to the timed ones (user).
            if (runner.RaisingReady)
            {
                if (first) ImGui.Dummy(new Vector2(0, 1)); else ImGui.SameLine(0, 6);
                Theme.TimerChip("Raising ready", 1f, 1f, Theme.Good);
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("A Pomander of Raising is armed: one KO gets us back up.");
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
    private static readonly System.Collections.Generic.Dictionary<string, (FontAwesomeIcon Icon, string Label, Func<Vector4> Color)> EffectLook = new()
    {
        ["Affluence"] = (FontAwesomeIcon.Coins, "Affluence", () => Theme.Gold),
        ["Flight"] = (FontAwesomeIcon.Feather, "Flight", () => Theme.Crystal),
        ["Fortune"] = (FontAwesomeIcon.Gift, "Fortune", () => Theme.Gold),
        ["Safety"] = (FontAwesomeIcon.ShieldAlt, "No traps", () => Theme.Good),
        ["Sight"] = (FontAwesomeIcon.Eye, "Traps seen", () => Theme.Good),
        ["Map"] = (FontAwesomeIcon.Map, "Map", () => Theme.Crystal),
        ["Serenity"] = (FontAwesomeIcon.Dove, "Serenity", () => Theme.Good),
        ["Hoard"] = (FontAwesomeIcon.Gem, "Hoard dug", () => Theme.GoldBright),
        ["HoardShown"] = (FontAwesomeIcon.Gem, "Hoard here", () => Theme.GoldBright),
        ["HoardHere"] = (FontAwesomeIcon.Gem, "Hoard here", () => Theme.GoldBright),
        ["HoardSearch"] = (FontAwesomeIcon.Search, "No hoard", () => Theme.TextMuted),
    };

    private static void EffectChips(Runner runner)
    {
        var effects = runner.FloorEffectList();
        if (effects.Count == 0) return;
        var avail = W;
        var used = 0f;
        foreach (var (key, text) in effects)
        {
            var (icon, label, color) = EffectLook.TryGetValue(key, out var look) ? look : (FontAwesomeIcon.Star, key, () => Theme.Crystal);
            var w = Theme.EffectChipWidth(label);
            if (used > 0 && used + 5 + w <= avail) { ImGui.SameLine(0, 5); used += 5 + w; }
            else used = w;
            Theme.EffectChip(icon, label, color(), char.ToUpper(text[0]) + text[1..] + ".");
        }
    }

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
        // AntiStuck first, always there and always the same width (user: "first, like VBM's, so it never moves"): the
        // nearest wall live from the game's collision, filled while stepping away from one.
        var wall = runner.NearestWall;
        {
            var stepping = DateTime.UtcNow - runner.LastWallEscape < TimeSpan.FromSeconds(3);
            var near = wall < 0 ? Theme.TextMuted : wall < 1f ? Theme.Bad : wall < 3f ? Theme.Warn : Theme.Good;
            var value = wall < 0 ? " -- " : wall >= 10f ? " 10+ " : $" {wall:0.0} ";
            var count = runner.WallEscapesThisFloor + runner.StuckThisFloor;
            list.Add(($"AntiStuck{value}y", stepping ? Theme.Warn : near, stepping,
                "The nearest wall around the character, from the game's collision (16 directions, up to 10 y). Pressed against a wall "
                + "for 1.5 s, AutoPalace steps a few yards to the most open side (the badge fills while it does)."
                + (count > 0 ? $" This floor: {count} time{(count == 1 ? "" : "s")} out of a wall or a stuck spot." : string.Empty)));
        }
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
        if (runner.HeldTarget is { } held)
            list.Add(($"Target: {held}", Theme.Crystal, true, "Two or more on us: AutoPalace picked who dies first and every action goes on it."));
        if (runner.DangerName is { } danger)
            list.Add(($"Danger: {danger}", Theme.Bad, true, "A monster the brain, the bestiary or the community flags as a killer is close."));
        if (runner.Snap.InPalace)
        {
            // The Cairn's own gauge says when it's open (user: the badge said it twice); boss floors have none.
            if (wall < 0 && runner.StuckThisFloor > 0)
                list.Add(($"Stuck x{runner.StuckThisFloor}", Theme.Warn, false, "Times the character got stuck on this floor and had to work its way out."));
            if (runner.Snap.RoomsTotal > 0)
                list.Add(($"Map {runner.Snap.RoomsRevealed}/{runner.Snap.RoomsTotal}", Theme.TextMuted, false,
                    "Rooms revealed out of this floor's rooms. The layout, the route and what stood where go to the community atlas."));
        }

        var avail = W;
        var first = true;
        // The AntiStuck badge (first) is as wide as its widest value, so nothing after it moves.
        var pinned = ImGui.CalcTextSize("AntiStuck 00.0 y").X + 14;
        foreach (var (label, color, filled, tip) in list)
        {
            var min = label.StartsWith("AntiStuck", StringComparison.Ordinal) ? pinned : 0f;
            var width = Math.Max(ImGui.CalcTextSize(label).X + 14, min);
            if (!first)
            {
                if (avail - width - 6 > 0) ImGui.SameLine(0, 6);
                else avail = W;
            }
            Theme.Badge(label, color, filled, min);
            if (ImGui.IsItemHovered()) Theme.Tooltip(tip);
            avail -= width + 6;
            first = false;
        }
    }

    private void Now(Runner runner)
    {
        Section("NOW");
        NowCard(runner);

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

        // Pomanders: mini cards by theme, a pip per one held (user: "nice themed mini cards").
        ImGui.Dummy(new Vector2(0, 3));
        {
            const int perRow = 8;
            const float gap = 4f;
            var cw = (W - gap * (perRow - 1)) / perRow;
            for (var i = 0; i < Pomanders.Length; i++)
            {
                var (pom, name, icon, color, what) = Pomanders[i];
                if (i % perRow != 0) ImGui.SameLine(0, gap);
                else if (i > 0) ImGui.Dummy(new Vector2(0, 1));
                var n = runner.Snap.Count(pom);
                var key = pom is Pomander.Raising or Pomander.Steel or Pomander.Strength;
                var (flash, gained) = PomFlash(pom, n, runner.Snap.InPalace);
                Theme.PomCard(icon, Short.TryGetValue(pom, out var sh) ? sh : name, n, 3, color(), cw, key, $"Pomander of {name}: {n} of 3.\n{char.ToUpper(what[0]) + what[1..]}.",
                    flash, gained ? Theme.Good : color());
            }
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

    /// <summary>
    /// What's happening, as a card: an icon for what we're doing, the step without its "Floor N:" (the badge has it),
    /// and under it the plan as a small pill (amber when playing it safe) with the reason in muted text.
    /// </summary>
    private static void NowCard(Runner runner)
    {
        var step = System.Text.RegularExpressions.Regex.Replace(runner.Step ?? string.Empty, @"^Floor \d+:\s*", string.Empty);
        if (step.Length > 0) step = char.ToUpperInvariant(step[0]) + step[1..];
        var fighting = GameActions.InCombat;
        var (icon, accent) = runner.Phase == Phase.Boss ? (FontAwesomeIcon.Skull, Theme.Warn)
            : fighting ? (FontAwesomeIcon.FistRaised, Theme.Bad)
            : runner.Snap.PassageActive ? (FontAwesomeIcon.DoorOpen, Theme.Good)
            : (FontAwesomeIcon.Compass, Theme.Crystal);

        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var width = W;
        var line = ImGui.GetTextLineHeight();
        var plan = runner.Plan;
        var h = line * (plan != null ? 2f : 1f) + 9f;
        var max = new Vector2(p.X + width, p.Y + h);
        dl.AddRectFilled(p, max, Theme.U32(Theme.Surface, 0.85f), Theme.Radius);
        dl.AddRectFilledMultiColor(p + new Vector2(3, 0), new Vector2(p.X + width * 0.5f, max.Y),
            Theme.U32(accent, 0.12f), Theme.U32(accent, 0f), Theme.U32(accent, 0f), Theme.U32(accent, 0.12f));
        dl.AddRectFilled(p, new Vector2(p.X + 3, max.Y), Theme.U32(accent, 0.9f), Theme.Radius, ImDrawFlags.RoundCornersLeft);

        ImGui.PushFont(UiBuilder.IconFont);
        var iconText = icon.ToIconString();
        var isz = ImGui.CalcTextSize(iconText);
        dl.AddText(new Vector2(p.X + 10, p.Y + (h - isz.Y) * 0.5f), Theme.U32(accent), iconText);
        ImGui.PopFont();

        var x = p.X + 10 + isz.X + 8;
        Theme.ClipText(dl, new Vector2(x, p.Y + 4), max.X - x - 6, step, Theme.U32(Theme.Text));
        if (plan != null)
        {
            var careful = plan.Caution || runner.Caution;
            var name = plan.Arm.Label.Split(':')[0];
            var pc = careful ? Theme.Warn : Theme.Crystal;
            ImGui.SetWindowFontScale(0.85f);
            var ns = ImGui.CalcTextSize(name);
            var y = p.Y + 5 + line;
            var pill = new Vector2(x, y);
            var pillMax = new Vector2(x + ns.X + 10, y + ns.Y + 2);
            dl.AddRectFilled(pill, pillMax, Theme.U32(pc, 0.18f), (pillMax.Y - pill.Y) * 0.5f);
            dl.AddRect(pill, pillMax, Theme.U32(pc, 0.55f), (pillMax.Y - pill.Y) * 0.5f, ImDrawFlags.None, 1f);
            dl.AddText(new Vector2(x + 5, y + 1), Theme.U32(Theme.Lighten(pc, 0.3f)), name);
            Theme.ClipText(dl, new Vector2(pillMax.X + 6, y + 1), max.X - pillMax.X - 12, plan.Why, Theme.U32(Theme.TextMuted));
            ImGui.SetWindowFontScale(1f);
        }
        ImGui.Dummy(new Vector2(width, h));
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
        Section("LEARNING");

        // How the current way of playing has gone in this set, and the emergency line (user: the counts of what the
        // brain knows and the last floor's score said little; they're in the main window).
        if (runner.Snap.InPalace && runner.Plan is { } plan)
        {
            var s = brain.Stats(Brain.Context(GameActions.Role, runner.Snap.Bracket), plan.Arm.Id);
            var name = plan.Arm.Label.Split(':')[0];
            var tune = brain.Tuning(runner.Snap.Bracket);
            var set = $"{runner.Snap.Bracket * 10 + 1}-{runner.Snap.Bracket * 10 + 10}";
            TileRow(
                w => Theme.Tile(FontAwesomeIcon.Brain, name, s.N < 0.5 ? $"{set} · first try" : $"{set} · {s.N:F0} fl · {s.Deaths:F0} KO",
                    s.Deaths >= 0.5 ? Theme.Bad : Theme.Crystal, w, meter: s.N < 0.5 ? null : (float)s.AvgMinHp,
                    tip: s.N < 0.5 ? $"{name}: not played on {set} yet." : $"{name} on {set}: {s.N:F0} floors, lowest HP {s.AvgMinHp:P0} on average (the bar), {s.Deaths:F0} KO."),
                w => Theme.Tile(FontAwesomeIcon.Heartbeat, $"{brain.EmergencyHp(runner.Snap.Bracket):P0}", "emergency HP", Theme.Warn, w, meter: (float)brain.EmergencyHp(runner.Snap.Bracket),
                    tip: "Emergency pomanders go up below this HP: learned per set on your runs, blended with what other players learned."));
        }

        ImGui.Dummy(new Vector2(0, 1));
        if (!string.IsNullOrEmpty(brain.LastLesson))
            Line("› " + brain.LastLesson, Theme.Crystal);
    }

    private void Footer(Runner runner, Models.Configuration cfg)
    {
        if (runner.StopPending)
            Theme.Badge(runner.StopAtFloor > 0 ? $"Stops after floor {runner.StopAtFloor}" : "Stops after this set", Theme.Warn, filled: true);
        // The run plan (user): where it stands, and what comes at its end.
        if (runner.PlanProgress is { } plan)
        {
            if (runner.StopPending) ImGui.SameLine(0, 6);
            var end = cfg.PlanEnd switch
            {
                Models.AfterDeathAction.ShutDownPc => "then PC off",
                Models.AfterDeathAction.CloseGame => "then game closed",
                _ => "then wait",
            };
            Theme.Badge($"Plan: {plan} · {end}", Theme.Crystal);
            if (ImGui.IsItemHovered())
                Theme.Tooltip("Your run plan (Settings > After a lost title run): each lost run counts one, the next job's gear set "
                              + "goes on when a line is done, and the last step comes after the last run.");
        }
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
        if (Theme.GhostButton("Settings")) plugin.MainWindow.IsOpen = true;
        // Bottom right (user): each job's three best runs (plugin only, not on the site).
        const string lb = "Leaderboards";
        var lbWidth = ImGui.CalcTextSize(lb).X + ImGui.GetStyle().FramePadding.X * 2f;
        ImGui.SameLine();
        var right = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - lbWidth;
        if (right > ImGui.GetCursorPosX()) ImGui.SetCursorPosX(right);
        if (Theme.GhostButton(lb, tint: Theme.Gold)) plugin.LeaderboardWindow.Show();
    }
}
