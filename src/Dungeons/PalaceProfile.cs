using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Engine;
using AutoPalace.Game;

namespace AutoPalace.Dungeons;

/// <summary>The Palace of the Dead: Quarrymill, floors 1-200, Cairn of Passage, Sustaining Potions.</summary>
public sealed class PalaceProfile : IDungeonProfile
{
    public string PluginName => "AutoPalace";
    public string ShortCommand => "/apal";
    public string Tagline => "Palace of the Dead, solo, on autopilot";
    public string SiteApi => "autopalace";
    public string RepoUrl => "https://github.com/GitHixy/AutoPalace";

    public string Name => "Palace of the Dead";
    public string Inside => "the Palace";
    public uint DeepDungeonId => 1;
    public int LastFloor => 200;
    public int ShortcutFloor => 51;
    public int DeepFloor => 101;
    public int TankThreeFrom => 141;
    public int GuardedGoldUpTo => 200;
    public (int From, int To) AlteredFloors => (21, 98);
    public string ShortcutWords => "fifty-one";
    public (int Floor, string Title)[] Goals { get; } = [(100, "Lonely Explorer"), (200, "The Necromancer")];
    public string DataKey => "PalaceOfTheDead";

    public int LevelCap => 60;
    public int WantedLevel(int floor) => Math.Min(60, floor + 5);

    public bool IsBossFloor(int floor) => floor > 0 && floor % 10 == 0;
    public int Bracket(int floor) => floor <= 0 ? 0 : Math.Clamp((floor - 1) / 10, 0, 19);

    public string EntryPlace => "Quarrymill";
    public ushort EntryTerritory => 153;   // South Shroud
    public uint EntryAetheryte => 5;       // Quarrymill
    public uint EntryNpc => 1017323;
    public string EntryNpcName => "the captain";
    public Vector3 EntryNpcPosition => new(187.5486f, 7.238432f, -39.26154f);

    public uint AppraiserNpc => 1017659;
    public string AppraiserName => "the Expedition Bishop";
    public Vector3 AppraiserPosition => new(181.28f, 8.93f, -39.13f);
    public string SackSuffix => "-trimmed Sack";

    public uint PassageObject => 2007188;
    public string PassageName => "Cairn";
    public Vector2 RoomPitch => new(39.5f, 39.8f); // fitted on 4,486 rooms with a known Cairn
    public uint BossExitObject => 2005809;
    // The dungeon's last floor is one way down to the exit.
    public Vector3 LastFloorEnd => new(400.5f, 0.4f, 199.8f);
    public uint LobbyExitObject => 2006016;
    public uint SilverCoffer => 2007357;
    public uint GoldCoffer => 2007358;
    // Without Steel these bosses hit for half again as much: damage dealers died 4 times in 9, against 3 in 88 with it.
    public (int From, int To) SteelHunt => (101, 179);
    public uint HoardObject => 2007542;
    public uint[] TrapObjects { get; } = [2007182, 2007183, 2007184, 2007185, 2007186];
    public IReadOnlyDictionary<uint, BossPush> BossPushes { get; } = new Dictionary<uint, BossPush>();

    public uint PotionItem => 20309;
    public string PotionName => "Sustaining Potion";
    public string PotionMenuEntry => "Gelmorran Potsherd Exchange";
    public (int WarnBelow, int Required, int BuyUpTo) PotionDefaults => (20, 5, 60);

    public IReadOnlyList<(uint Id, string Name)> EmergencyPotions { get; } = [(38956, "Hyper-Potion"), (23167, "Super-Potion"), (13637, "Max-Potion")];

    // Anzu: a stun, a bleed and more damage taken on top of heavy plain attacks. The only monster that killed tanks on 171-179.
    public uint[] FoughtAlone { get; } = [5459];

    public LastPhase? LastPhaseOf(int floor) => floor switch
    {
        80 => new("Ecliptic Meteor", 0.17f, Repeats: false),
        180 => new("Ecliptic Meteor", 0.15f, Repeats: true),
        _ => null,
    };

    // DeepDungeonItem rows 1-16 are the Palace's pomanders, numbered as the Pomander enum.
    public Pomander[] Items { get; } = Enumerable.Range(1, 16).Select(i => (Pomander)i).ToArray();
    public Pomander[] Transformations { get; } = [Pomander.Rage, Pomander.Lust, Pomander.Resolution];
    public Pomander? KillTransformation => Pomander.Rage;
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
