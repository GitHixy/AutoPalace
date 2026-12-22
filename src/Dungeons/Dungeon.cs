namespace AutoPalace.Dungeons;

/// <summary>The deep dungeon this plugin plays.</summary>
public static class Dungeon
{
    public static IDungeonProfile Current { get; } = new PalaceProfile();
}
