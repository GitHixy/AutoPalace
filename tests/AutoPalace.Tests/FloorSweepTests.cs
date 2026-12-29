using System.Collections.Generic;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class FloorSweepTests
{
    // 0 - 1 - 2 in a row, 6 south of 1. N 1, S 2, W 4, E 8, shown 128.
    private static int[] Rooms(bool twoShown)
    {
        var r = new int[25];
        r[0] = 8 | 128;
        r[1] = 4 | 8 | 2 | 128;
        r[2] = 4 | (twoShown ? 128 : 0);
        r[6] = 1 | 128;
        return r;
    }

    private static int? Next(bool twoShown, bool silver, HashSet<int> done, params (int, int)[] coffers)
        => FloorSweep.Next(Rooms(twoShown), coffers, 0, done, silver);

    [Fact]
    public void OnlyRoomsWithSomethingForUs()
    {
        Assert.Null(Next(true, true, []));
        Assert.Equal(6, Next(true, false, [], (3, 6)));
        Assert.Null(Next(true, false, [], (2, 6), (1, 1)));
        Assert.Equal(6, Next(true, true, [], (2, 6)));
    }

    [Fact]
    public void AndThoseTheMapDoesntShowYet() => Assert.Equal(2, Next(false, false, []));

    [Fact]
    public void TheNearestFirstAndEachOnce()
    {
        Assert.Equal(1, Next(false, false, [], (3, 6), (3, 1)));
        Assert.Equal(6, Next(false, false, [1, 2], (3, 6), (3, 1)));
    }
}
