using System.Numerics;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class PathAheadTests
{
    private static readonly Vector3[] Path = [new(20, 0, 0), new(20, 0, 20), new(60, 0, 20)];

    [Theory]
    [InlineData(0, 0, 10, 5, true)]
    [InlineData(0, 0, 45, 25, true)]     // two corners on
    [InlineData(0, 0, 0, 30, false)]
    [InlineData(20, 15, 10, 0, false)]   // passed already
    [InlineData(20, 15, 45, 25, true)]
    [InlineData(50, 20, 22, 10, false)]
    public void OnlyWhatIsStillToCome(float x, float z, float mobX, float mobZ, bool passes)
        => Assert.Equal(passes, PathAhead.Passes(Path, new(x, 0, z), new(mobX, 0, mobZ), 10));

    [Theory]
    [InlineData(2f, true)]
    [InlineData(100f, false)]
    [InlineData(float.MaxValue, false)]
    public void OutOfSightIsNotTaken(float last, bool taken) => Assert.Equal(taken, PathAhead.GoneMeansTaken(last));

    [Fact]
    public void NothingWithoutAWalk() => Assert.False(PathAhead.Passes([], Vector3.Zero, Vector3.Zero, 10));
}
