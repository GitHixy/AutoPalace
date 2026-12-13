using System;
using System.Collections.Generic;
using System.Linq;
using AutoPalace.Game;

namespace AutoPalace.Engine;

/// <summary>
/// The Palace's trimmed sacks (Bronze-, Iron-, Silver-trimmed...): opened at Quarrymill between sets,
/// while there's room in the bags for what comes out.
/// </summary>
public sealed unsafe partial class Runner
{
    private static List<(uint Id, string Name)>? sackItems;

    private readonly HashSet<uint> sacksGivenUp = [];
    private readonly Dictionary<uint, int> sackRefusals = [];
    private uint sackTrying;
    private int sackCountBefore;
    private int sackTries;
    private DateTime lastSack = DateTime.MinValue;
    private DateTime sackBagsFullNoted = DateTime.MinValue;
    private System.Numerics.Vector3 sackStandPos;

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

    /// <summary>Outside, at Quarrymill: true while opening sacks.</summary>
    private bool UpdateSacks(DateTime now)
    {
        if (!Config.OpenSacks || GameActions.InCombat || GameActions.Occupied || !GameActions.Ready) return false;
        if (now - lastSack < TimeSpan.FromSeconds(2.5)) return sackTrying != 0;

        // The last one we used: did it go?
        if (sackTrying != 0)
        {
            var left = GameActions.ItemCount(sackTrying);
            if (left < sackCountBefore)
            {
                sackTries = 0;
            }
            else if (++sackTries >= 3)
            {
                sacksGivenUp.Add(sackTrying);
                Plugin.Log.Warning("Couldn't open {Id}; leaving those sacks alone", sackTrying);
                sackTries = 0;
            }
            sackTrying = 0;
        }

        var sack = SackItems().FirstOrDefault(s => !sacksGivenUp.Contains(s.Id) && GameActions.ItemCount(s.Id) > 0);
        if (sack.Id == 0) return false;

        if (GameActions.FreeBagSlots() < 2)
        {
            // Say it once per visit: silently skipping looked like the feature didn't exist (12:47).
            if (now - sackBagsFullNoted > TimeSpan.FromMinutes(10))
            {
                sackBagsFullNoted = now;
                Note($"Bags full ({GameActions.FreeBagSlots()} free): leaving the {sack.Name}s closed. Free 2+ slots to open them.");
            }
            return false;
        }

        // Opening a sack takes a short cast: walking cancels it. At 03:08 (attempt 2) vnavmesh was
        // still walking us to the captain and every sack "opened" without opening. Stand still first.
        if (Navmesh.Busy)
        {
            Navmesh.Stop();
            lastSack = now;
            SetStep(Phase.Travelling, $"Stopping to open a {sack.Name}");
            return true;
        }
        var pos = GameActions.Player?.Position ?? default;
        var moving = System.Numerics.Vector3.Distance(pos, sackStandPos) > 0.05f;
        sackStandPos = pos;
        if (moving)
        {
            lastSack = now - TimeSpan.FromSeconds(2);
            return true;
        }

        if (!GameActions.FreeToUseItem()) return true;
        sackCountBefore = GameActions.ItemCount(sack.Id);
        Plugin.Log.Debug("Sack {Id}: status {Status} before use", sack.Id, GameActions.ItemStatus(sack.Id));
        lastSack = now;
        // The action manager may say yes and still not open it: from the second try on, go the
        // right-click > Use way first.
        var used = sackTries == 0
            ? GameActions.UseItem(sack.Id) || GameActions.UseInventoryItem(sack.Id)
            : GameActions.UseInventoryItem(sack.Id);
        if (used)
        {
            sackTrying = sack.Id;
            SetStep(Phase.Travelling, $"Opening a {sack.Name} ({sackCountBefore} left)");
            Plugin.Log.Info("Opening a {Name} ({Count} left)", sack.Name, sackCountBefore);
            return true;
        }
        // Right after a zone change the game refuses items for a moment: retry a few times first.
        var refused = sackRefusals[sack.Id] = sackRefusals.GetValueOrDefault(sack.Id) + 1;
        Plugin.Log.Debug("The game won't use {Name} right now (status {Status}, try {Try})", sack.Name, GameActions.ItemStatus(sack.Id), refused);
        if (refused >= 5)
        {
            sacksGivenUp.Add(sack.Id);
            Plugin.Log.Warning("The game won't use {Name}; leaving those sacks alone", sack.Name);
        }
        return false;
    }
}
