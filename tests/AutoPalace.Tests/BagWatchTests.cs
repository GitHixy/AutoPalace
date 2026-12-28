using System;
using AutoPalace.Engine;
using AutoPalace.Game;
using Xunit;

namespace AutoPalace.Tests;

public class BagWatchTests
{
    private static readonly DateTime T0 = new(2027, 1, 1);

    private static int[] Bag(int intuition)
    {
        var bag = new int[PalaceSnapshot.ItemKinds];
        bag[(int)Pomander.Intuition] = intuition;
        return bag;
    }

    [Theory]
    [InlineData(3, 2, 11, 0.1, false, true)]
    [InlineData(3, 2, 11, 0.1, true, false)]  // we asked for it
    [InlineData(2, 3, 11, 0.1, false, false)] // picked up
    [InlineData(3, 2, 12, 0.1, false, false)] // another floor
    [InlineData(3, 2, 11, 30, false, false)]  // another run, for all we know
    [InlineData(3, 0, 11, 0.1, false, false)]
    public void Notices_one_spent_by_someone_else(int before, int after, int floor, double seconds, bool ours, bool noticed)
    {
        var watch = new BagWatch(PalaceSnapshot.ItemKinds);
        Assert.Empty(watch.SpentByOthers(Bag(before), 11, T0, _ => false));
        var gone = watch.SpentByOthers(Bag(after), floor, T0.AddSeconds(seconds), _ => ours);
        Assert.Equal(noticed ? [Pomander.Intuition] : [], gone);
    }
}
