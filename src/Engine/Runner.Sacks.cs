using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// The Accursed Hoard's trimmed sacks (Bronze-, Iron-, Silver-, Gold-trimmed): sealed, they can't be
/// used from the bags ("Only following an appraisal at the hands of a bishop ... can the seal be
/// broken"). Between runs, at Quarrymill, the Expedition Bishop next to the captain appraises them.
/// </summary>
public sealed unsafe partial class Runner
{
    /// <summary>Expedition Bishop (ENpcBase), Quarrymill, a few yards from the captain.</summary>
    private const uint BishopId = 1017659;
    private static readonly Vector3 BishopPosition = new(181.28f, 8.93f, -39.13f);

    private static List<(uint Id, string Name)>? sackItems;

    private bool sacksDone;
    private DateTime sacksSince = DateTime.MinValue;
    private DateTime sackBagsFullNoted = DateTime.MinValue;
    private int sacksAtStart = -1;
    private int bishopTalks;
    private int sacksLastHeld = -1;
    private uint sackAppraising;
    private readonly HashSet<string> sackMenusSeen = [];

    private void ResetSackState()
    {
        sacksDone = false;
        sacksSince = DateTime.MinValue;
        sacksAtStart = -1;
        bishopTalks = 0;
        sacksLastHeld = -1;
        sackAppraising = 0;
        sackMenusSeen.Clear();
    }

    private static List<(uint Id, string Name)> SackItems()
    {
        if (sackItems != null) return sackItems;
        try
        {
            sackItems = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Item>(Dalamud.Game.ClientLanguage.English)
                .Where(i => i.Name.ExtractText().EndsWith("-trimmed Sack", StringComparison.OrdinalIgnoreCase))
                .Select(i => (i.RowId, i.Name.ExtractText()))
                .ToList();
            Plugin.Log.Debug("Palace sacks: {Sacks}", string.Join(", ", sackItems.Select(s => $"{s.Name}#{s.Id}")));
        }
        catch (Exception ex)
        {
            Plugin.Log.Debug(ex, "Couldn't read the sack items");
            sackItems = [];
        }
        return sackItems;
    }

    private static int SacksHeld() => SackItems().Sum(s => GameActions.ItemCount(s.Id));

    private static IGameObject? FindBishop()
    {
        var player = GameActions.Player;
        if (player == null) return null;
        return Plugin.ObjectTable
            .Where(o => o.ObjectKind == ObjectKind.EventNpc && o.BaseId == BishopId)
            .OrderBy(o => Vector3.Distance(o.Position, player.Position))
            .FirstOrDefault();
    }

    /// <summary>Outside, at Quarrymill between runs: true while the bishop is appraising our sacks.</summary>
    private bool UpdateSacks(DateTime now)
    {
        if (sacksDone || !Config.OpenSacks || GameActions.InCombat) return false;

        var held = SacksHeld();
        var talkOpen = Addons.IsReady(Addons.Talk) || Addons.IsReady(Addons.SelectString)
                       || Addons.IsReady(Addons.SelectIconString) || Addons.IsReady(Addons.SelectYesno)
                       || Addons.IsReady(Addons.ItemInspectionList) || Addons.IsReady(Addons.ItemInspectionResult);
        if (held == 0 && (!talkOpen || sacksAtStart <= 0))
        {
            foreach (var name in new[] { Addons.ItemInspectionResult, Addons.ItemInspectionList })
                if (Addons.TryGetReady(name, out var w)) Addons.Close(w);
            if (sacksAtStart > 0) Note($"The Expedition Bishop appraised {sacksAtStart} sack{(sacksAtStart == 1 ? "" : "s")}.");
            sacksDone = true;
            return false;
        }

        // What comes out goes into the bags.
        if (!talkOpen && GameActions.FreeBagSlots() < 2)
        {
            if (now - sackBagsFullNoted > TimeSpan.FromMinutes(10))
            {
                sackBagsFullNoted = now;
                Note($"Bags full ({GameActions.FreeBagSlots()} free): {held} Palace sack{(held == 1 ? "" : "s")} left for the bishop. Free 2+ slots.");
            }
            sacksDone = true;
            return false;
        }

        if (sacksSince == DateTime.MinValue) { sacksSince = now; sacksAtStart = held; }
        // Each sack taken gives him another two minutes: a hundred take a while.
        if (sacksLastHeld >= 0 && held < sacksLastHeld) sacksSince = now;
        sacksLastHeld = held;
        if (now - sacksSince > TimeSpan.FromSeconds(120) || bishopTalks > 8)
        {
            foreach (var name in new[] { Addons.SelectYesno, Addons.SelectString, Addons.SelectIconString,
                                         Addons.ItemInspectionResult, Addons.ItemInspectionList })
                if (Addons.TryGetReady(name, out var a)) Addons.Close(a);
            Note($"Sacks: the bishop didn't take them ({held} left, {sacksAtStart - held} appraised); menus seen: {string.Join(" / ", sackMenusSeen)}.");
            sacksDone = true;
            return false;
        }

        // His lines, the results ("You obtain ...") included.
        if (Addons.TryGetReady(Addons.Talk, out var talk))
        {
            SetStep(Phase.Travelling, $"Expedition Bishop: appraising ({held} sacks left)");
            if (ActionReady(0.4)) Addons.AdvanceTalk(talk);
            return true;
        }

        // One appraisal's outcome: on to the next sack.
        if (Addons.TryGetReady(Addons.ItemInspectionResult, out var result))
        {
            SetStep(Phase.Travelling, $"Expedition Bishop: appraised, {held} sacks left");
            if (ActionReady(0.8))
            {
                sackMenusSeen.Add("result");
                // 0 = Next (another of the same kind), 1 = Close (back to the list): Next with none of
                // that kind left only gets "Unable to complete exchange".
                var more = sackAppraising != 0 && GameActions.ItemCount(sackAppraising) > 0;
                Addons.Callback(result, true, more ? 0 : 1);
            }
            return true;
        }

        // "Have your sacks appraised?" and the like: yes.
        if (Addons.TryGetReady(Addons.SelectYesno, out var yesno))
        {
            SetStep(Phase.Travelling, "Expedition Bishop: confirming the appraisal");
            if (ActionReady(0.8))
            {
                var text = Addons.YesnoText(yesno);
                if (sackMenusSeen.Add($"yes/no: {text}")) Note($"Yes to \"{text}\"");
                Addons.ClickYes(yesno);
            }
            return true;
        }

        // His list of our sealed sacks ("Lockbox"): the first row we hold. It stays open under the
        // yes/no, so that is answered first.
        if (Addons.TryGetReady(Addons.ItemInspectionList, out var list))
        {
            SetStep(Phase.Travelling, $"Expedition Bishop: handing over a sack ({held} left)");
            if (ActionReady(0.8))
            {
                if (sackMenusSeen.Add("lockbox list"))
                    Plugin.Log.Info("Bishop's list: {Strings}", string.Join(" | ", Addons.Strings(list).Take(12)));
                // It lists only the kinds we hold, in Bronze-Iron-Silver-Gold order: the first row is
                // the first kind we still have.
                sackAppraising = SackItems().Select(k => k.Id).FirstOrDefault(id => GameActions.ItemCount(id) > 0);
                if (!Addons.ClickInspectionRow(list, 0))
                    Plugin.Log.Debug("Bishop's list: first row not found");
            }
            return true;
        }

        // His menu: the appraisal entry (or the sack's name), never "Nothing"/"Leave".
        foreach (var menuName in new[] { Addons.SelectIconString, Addons.SelectString })
        {
            if (!Addons.TryGetReady(menuName, out var menu)) continue;
            SetStep(Phase.Travelling, "Expedition Bishop: choosing the appraisal");
            if (!ActionReady(1)) return true;
            var entries = Addons.MenuEntries(menu, menuName == Addons.SelectIconString);
            sackMenusSeen.Add(string.Join(" | ", entries));
            var pick = Addons.FindOption(entries, e => e.Contains("apprais", StringComparison.OrdinalIgnoreCase)
                                                       || e.Contains("Sack", StringComparison.OrdinalIgnoreCase)
                                                       || e.Contains("hoard", StringComparison.OrdinalIgnoreCase));
            if (pick < 0)
            {
                Addons.Close(menu);
                Note($"Sacks: no appraisal in the bishop's menu [{string.Join(" | ", entries)}].");
                sacksDone = true;
                return true;
            }
            Plugin.Log.Info("Bishop menu [{Entries}]: picking \"{Pick}\"", string.Join(" | ", entries), entries[pick]);
            Addons.SelectOption(menu, pick);
            return true;
        }

        // Walk up to him and talk.
        var bishop = FindBishop();
        var target = bishop?.Position ?? BishopPosition;
        var dist = GameActions.DistanceTo(target);
        if (bishop == null && dist < 8)
        {
            Note("Sacks: couldn't find the Expedition Bishop next to the captain.");
            sacksDone = true;
            return false;
        }
        if (dist > 4f)
        {
            SetStep(Phase.Travelling, $"Walking to the Expedition Bishop ({dist:F0} y, {held} sacks)");
            if (Navmesh.IsReady && !Navmesh.Busy && now - lastMove > TimeSpan.FromSeconds(3))
            {
                lastMove = now;
                Navmesh.MoveTo(target);
            }
            return true;
        }

        if (Navmesh.Busy) Navmesh.Stop();
        SetStep(Phase.Travelling, $"Handing {held} sacks to the Expedition Bishop");
        if (!GameActions.Occupied && GameActions.Ready && ActionReady(2.5))
        {
            bishopTalks++;
            GameActions.Interact(bishop!);
            Plugin.Log.Info("Talking to the Expedition Bishop ({Held} sacks, try {Try})", held, bishopTalks);
        }
        return true;
    }
}
