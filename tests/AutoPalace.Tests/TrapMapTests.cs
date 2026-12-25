using System.Numerics;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class TrapMapTests
{
    [Fact]
    public void SpotsUnderAYalmApartAreOne()
    {
        var spots = TrapMap.Merge([[10f, 10f], [20f, 10f]], [[10.4f, 10.2f], [30f, 10f]]);
        Assert.Equal([new Vector2(10, 10), new Vector2(20, 10), new Vector2(30, 10)], spots);
    }

    [Fact]
    public void AMissingMapOrAHalfSpotIsSkipped()
        => Assert.Equal([new Vector2(1, 2)], TrapMap.Merge(null, [[1f, 2f], [5f]]));

    [Theory]
    [InlineData("<!DOCTYPE html>")]
    [InlineData("[1, 2]")]
    public void SomethingElseThanAMapIsRefused(string json) => Assert.Null(TrapMap.Parse(json));
}
