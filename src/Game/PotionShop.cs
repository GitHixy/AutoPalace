using AutoPalace.Dungeons;
using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;

namespace AutoPalace.Game;

/// <summary>One exchange that hands out Sustaining Potions, read from the game's data.</summary>
public sealed record PotionOffer(uint ShopId, string ShopName, uint CostItemId, string CostItemName, uint CostPerPotion);

/// <summary>
/// Where Sustaining Potions come from: an exchange (Gelmorran Potsherds, in Quarrymill) found
/// in the game's own sheets, so the vendor and the menu entry are right in every client language.
/// </summary>
public static class PotionShop
{
    private static List<PotionOffer>? offers;
    private static readonly Dictionary<uint, bool> vendorCache = new();

    /// <summary>Every special shop that gives Sustaining Potions.</summary>
    public static IReadOnlyList<PotionOffer> Offers
    {
        get
        {
            if (offers != null) return offers;
            offers = [];
            try
            {
                var items = Plugin.DataManager.GetExcelSheet<Item>();
                foreach (var shop in Plugin.DataManager.GetExcelSheet<SpecialShop>())
                {
                    foreach (var entry in shop.Item)
                    {
                        if (!entry.ReceiveItems.Any(r => r.Item.RowId == Dungeon.Current.PotionItem)) continue;
                        var cost = entry.ItemCosts.FirstOrDefault(c => c.ItemCost.RowId != 0);
                        var costId = cost.ItemCost.RowId;
                        var costName = items.GetRowOrDefault(costId)?.Name.ExtractText() ?? $"item {costId}";
                        offers.Add(new PotionOffer(shop.RowId, shop.Name.ExtractText(), costId, costName, Math.Max(1u, cost.CurrencyCost)));
                        break;
                    }
                }
                Plugin.Log.Info("Sustaining Potion exchanges: {Offers}", string.Join(", ", offers.Select(o => $"{o.ShopName} ({o.ShopId}) for {o.CostPerPotion} {o.CostItemName}")));
            }
            catch (Exception ex)
            {
                Plugin.Log.Warning(ex, "Couldn't read the potion exchanges from the game data");
            }
            return offers;
        }
    }

    public static PotionOffer? Offer => Offers.FirstOrDefault();

    /// <summary>The currency (potsherds) held for the offer.</summary>
    public static unsafe int Currency(PotionOffer offer)
    {
        var inv = InventoryManager.Instance();
        var fromBags = inv == null ? 0 : inv->GetInventoryItemCount(offer.CostItemId);
        var cm = CurrencyManager.Instance();
        var fromCurrency = cm == null ? 0 : (int)cm->GetItemCount(offer.CostItemId);
        return Math.Max(fromBags, fromCurrency);
    }

    /// <summary>The vendor standing nearby that runs one of the exchanges, if any.</summary>
    public static IGameObject? FindVendor()
    {
        var offer = Offer;
        if (offer == null) return null;
        var shopIds = Offers.Select(o => o.ShopId).ToHashSet();
        var player = GameActions.Player;
        if (player == null) return null;

        IGameObject? best = null;
        var bestDist = float.MaxValue;
        foreach (var o in Plugin.ObjectTable)
        {
            if (o.ObjectKind != ObjectKind.EventNpc) continue;
            if (!IsVendor(o.BaseId, shopIds)) continue;
            var d = System.Numerics.Vector3.Distance(o.Position, player.Position);
            if (d < bestDist)
            {
                best = o;
                bestDist = d;
            }
        }
        return best;
    }

    private static bool IsVendor(uint baseId, HashSet<uint> shopIds)
    {
        if (vendorCache.TryGetValue(baseId, out var known)) return known;
        var result = false;
        try
        {
            if (Plugin.DataManager.GetExcelSheet<ENpcBase>().GetRowOrDefault(baseId) is { } npc)
                result = npc.ENpcData.Any(d => shopIds.Contains(d.RowId));
        }
        catch
        {
            // Not an ENpc we can read: not our vendor.
        }
        vendorCache[baseId] = result;
        return result;
    }
}
