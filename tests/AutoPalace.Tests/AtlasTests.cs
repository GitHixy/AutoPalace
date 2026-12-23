using System.Collections.Generic;
using System.Numerics;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

/// <summary>The community atlas as the plugin reads it, and the room grid behind the Cairn guess.</summary>
public class AtlasTests
{
    // ------------------------------------------------------------ the grid

    [Fact]
    public void SameRoomIsHere() => Assert.Equal(new Vector2(10, 20), CairnGrid.Estimate(new Vector2(10, 20), 12, 12));

    [Fact]
    public void TwoRoomsSouthOneEast()
    {
        // Room 7 is row 1, column 2; room 18 is row 3, column 3.
        var at = CairnGrid.Estimate(new Vector2(0, 0), 18, 7);
        Assert.Equal(CairnGrid.PitchX, at.X, 3);
        Assert.Equal(2 * CairnGrid.PitchZ, at.Y, 3);
    }

    // 12:S 16:SE 17:NWE(home, seen) 18:WE(seen) 19:WP(seen) 21:N, we're in the dead end with the passage.
    private static int[] Floor()
    {
        var rooms = new int[25];
        rooms[12] = 2; rooms[16] = 2 | 8; rooms[17] = 1 | 4 | 8 | 64 | 128; rooms[18] = 4 | 8 | 128; rooms[19] = 4 | 32 | 128; rooms[21] = 1;
        return rooms;
    }

    [Fact]
    public void NextRoomIsTheNearestNeverSeen()
    {
        Assert.Equal(12, CairnGrid.NextRoom(Floor(), 19, new HashSet<int>()));
        Assert.Equal(16, CairnGrid.NextRoom(Floor(), 19, new HashSet<int> { 12 }));
        Assert.Equal(21, CairnGrid.NextRoom(Floor(), 19, new HashSet<int> { 12, 16 }));
    }

    [Fact]
    public void WithEveryRoomSeenTheFarthestOne()
    {
        var rooms = Floor();
        for (var i = 0; i < rooms.Length; i++) if (rooms[i] != 0) rooms[i] |= 128;
        Assert.Equal(21, CairnGrid.NextRoom(rooms, 19, new HashSet<int>()));
    }

    [Fact]
    public void NoRoomLeftToTry()
        => Assert.Null(CairnGrid.NextRoom(Floor(), 19, new HashSet<int> { 12, 16, 17, 18, 21 }));

    [Fact]
    public void TheWayGoesThroughOpenDoorsOnly()
    {
        Assert.Equal([18, 17, 16, 21], CairnGrid.Way(Doors((16, 2 | 8), (17, 4 | 8), (18, 4 | 8), (19, 4), (21, 1), (22, 0x20)), 19, 21));
        // 17 has a door south to 22, 16 none to 21.
        Assert.Equal([17, 22], CairnGrid.Way(Doors((16, 8), (17, 2 | 4 | 8), (18, 4), (21, 8), (22, 1 | 4)), 18, 22));
        Assert.Empty(CairnGrid.Way(Doors((17, 8), (18, 4), (22, 0x20)), 18, 22));
        Assert.Empty(CairnGrid.Way(Doors((18, 4)), 18, 18));

        static int[] Doors(params (int Room, int Flags)[] open)
        {
            var rooms = new int[25];
            foreach (var (room, flags) in open) rooms[room] = flags;
            return rooms;
        }
    }

    [Fact]
    public void NorthWestIsNegative()
    {
        var at = CairnGrid.Estimate(new Vector2(0, 0), 0, 24);
        Assert.Equal(-4 * CairnGrid.PitchX, at.X, 3);
        Assert.Equal(-4 * CairnGrid.PitchZ, at.Y, 3);
    }

    [Theory]
    [InlineData(18, 7, "2 rooms south and 1 room east")]
    [InlineData(2, 12, "2 rooms north")]
    [InlineData(10, 11, "1 room west")]
    [InlineData(6, 6, "this room")]
    public void DescribesTheWay(int to, int from, string text) => Assert.Equal(text, CairnGrid.Describe(to, from));

    // ------------------------------------------------------------ snapping to an atlas Cairn spot

    [Fact]
    public void SnapsToTheOnlyCloseSpot()
    {
        var (at, snapped) = CairnGrid.Snap(new Vector2(0, 0), [new Vector2(10, 0), new Vector2(60, 0)]);
        Assert.True(snapped);
        Assert.Equal(new Vector2(10, 0), at);
    }

    [Fact]
    public void NoSnapWhenTwoSpotsAreAlike()
    {
        // 10 y and 15 y: the second isn't 12 y farther, so neither is sure.
        var (at, snapped) = CairnGrid.Snap(new Vector2(0, 0), [new Vector2(10, 0), new Vector2(0, 15)]);
        Assert.False(snapped);
        Assert.Equal(Vector2.Zero, at);
    }

    [Fact]
    public void NoSnapPast20Yards()
    {
        var (_, snapped) = CairnGrid.Snap(new Vector2(0, 0), [new Vector2(25, 0)]);
        Assert.False(snapped);
    }

    [Fact]
    public void NoSnapWithoutSpots() => Assert.False(CairnGrid.Snap(new Vector2(0, 0), []).Snapped);

    // ------------------------------------------------------------ reading the site's answer

    private const string Json = """
        {
          "t": 561, "maps": 300,
          "layouts": { "0-1": 250, "1-2": 50 },
          "spots": [
            [100, 100, 10, 1.5, [[5000, 8], [5001, 2]]],
            [102, 100, 5, 0.5, [[5001, 5]]],
            [150, 100, 4, 2.0, [[5002, 4]]]
          ],
          "cairns": [[-300, 280, 40]]
        }
        """;

    [Fact]
    public void ParsesTheTerritory()
    {
        var t = Atlas.Parse(Json, DateTime.UnixEpoch)!;
        Assert.Equal(561u, t.Id);
        Assert.Equal(300, t.Maps);
        Assert.Equal(250, Atlas.LayoutMaps(t, 0, 1));
        Assert.Equal(0, Atlas.LayoutMaps(t, 2, 2));
        Assert.Single(t.Cairns);
        Assert.Equal(40, t.Cairns[0].Floors);
    }

    [Fact]
    public void MergesSpotsWithin3Yards()
    {
        var t = Atlas.Parse(Json, DateTime.UnixEpoch)!;
        Assert.Equal(2, t.Spots.Count);
        var merged = t.Spots.Single(s => s.Floors == 15);
        // Weighted by floors: (100*10 + 102*5) / 15.
        Assert.Equal(100.667f, merged.Pos.X, 2);
        Assert.Equal((1.5f * 10 + 0.5f * 5) / 15, merged.Wander, 3);
        // 5000 seen 8 times, 5001 2 + 5 = 7: in that order.
        Assert.Equal([5000u, 5001u], merged.Names);
    }

    [Fact]
    public void NoTerritoryNoAtlas() => Assert.Null(Atlas.Parse("{}", DateTime.UnixEpoch));
}
