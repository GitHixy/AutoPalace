using AutoPalace.UI;

namespace AutoPalace.Windows;

/// <summary>The Palace of the Dead's own settings.</summary>
public sealed partial class MainWindow
{
    partial void DrawDungeonSettings()
    {
        var sacks = Config.OpenSacks;
        if (Theme.ToggleRow("Have the hoard sacks appraised", ref sacks,
                "Between runs, at Quarrymill, the Expedition Bishop next to the captain appraises the Bronze/Iron/Silver/Gold-trimmed Sacks from the Accursed Hoard (they can't be opened any other way). Needs at least 2 free inventory slots."))
        { Config.OpenSacks = sacks; Changed(); }
    }
}
