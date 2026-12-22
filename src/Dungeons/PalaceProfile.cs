using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;

namespace AutoPalace.Dungeons;

/// <summary>The Palace of the Dead: Quarrymill, floors 1-200, Cairn of Passage, Sustaining Potions.</summary>
public sealed class PalaceProfile : IDungeonProfile
{
    public string PluginName => "AutoPalace";
    public string Tagline => "Palace of the Dead, solo, on autopilot";
    public string SiteApi => "autopalace";
    public string RepoUrl => "https://github.com/GitHixy/AutoPalace";

    public string Name => "Palace of the Dead";
    public uint DeepDungeonId => 1;
    public int LastFloor => 200;
    public int ShortcutFloor => 51;

    public bool IsBossFloor(int floor) => floor > 0 && floor % 10 == 0;
    public int Bracket(int floor) => floor <= 0 ? 0 : Math.Clamp((floor - 1) / 10, 0, 19);

    public ushort EntryTerritory => 153;   // South Shroud
    public uint EntryAetheryte => 5;       // Quarrymill
    public uint EntryNpc => 1017323;
    public Vector3 EntryNpcPosition => new(187.5486f, 7.238432f, -39.26154f);

    public uint PassageObject => 2007188;  // Cairn of Passage
    public uint BossExitObject => 2005809;
    public uint LobbyExitObject => 2006016;
    public uint SilverCoffer => 2007357;
    public uint GoldCoffer => 2007358;
    public uint HoardObject => 2007542;
    public uint[] TrapObjects { get; } = [2007182, 2007183, 2007184, 2007185, 2007186];

    public uint PotionItem => 20309;       // Sustaining Potion

    // DeepDungeonItem rows 1-16 are the Palace's pomanders, numbered as the Pomander enum.
    public Pomander[] Items { get; } = Enumerable.Range(1, 16).Select(i => (Pomander)i).ToArray();
    public Pomander ItemOfRow(uint row) => row is >= 1 and <= 16 ? (Pomander)row : Pomander.None;
    public string ItemName(Pomander item) => item == Pomander.None ? "none" : $"Pomander of {item}";

    public (int Floor, string Name)[] Bosses { get; } =
    [
        (10, "Palace Deathgaze"), (20, "Spurge"), (30, "Ningishzida"), (40, "Ixtab"),
        (50, "Edda Blackbosom"), (60, "The Black Rider"), (70, "Yaquaru"), (80, "Gudanna"),
        (90, "The Godmother"), (100, "Nybeth Obdilord"), (110, "Alicanto"), (120, "Kirtimukha"),
        (130, "Alfard"), (140, "Ah Puch"), (150, "Tisiphone"), (160, "Todesritter"),
        (170, "Yulunggu"), (180, "Dendainsonne"), (190, "The Godfather"), (200, "Final boss"),
    ];
}
