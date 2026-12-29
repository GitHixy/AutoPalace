using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class RunClockTests
{
    [Fact]
    public void Every_set_adds_up()
    {
        var clock = new RunClock();
        Assert.True(clock.Update(1, 0));
        Assert.False(clock.Update(10, 1800));
        Assert.True(clock.Update(11, 5));
        clock.Update(14, 600);
        Assert.Equal(TimeSpan.FromMinutes(40), clock.Total);
    }

    [Fact]
    public void A_reload_takes_no_time_back()
    {
        var clock = new RunClock { Banked = 3600, Set = 3, InSet = 900 };
        clock.Update(25, 2);
        Assert.Equal(4500, clock.Total.TotalSeconds);
        clock.Update(25, 960);
        Assert.Equal(4560, clock.Total.TotalSeconds);
    }

    [Theory]
    [InlineData(12, "12m")]
    [InlineData(151, "2h 31m")]
    [InlineData(605, "10h 05m")]
    public void Shown_in_hours_and_minutes(int minutes, string text) => Assert.Equal(text, RunClock.Text(TimeSpan.FromMinutes(minutes)));
}
