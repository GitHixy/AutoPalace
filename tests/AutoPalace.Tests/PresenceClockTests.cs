using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class PresenceClockTests
{
    private static readonly DateTime T = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static PresenceClock Running()
    {
        var clock = new PresenceClock();
        clock.Tried(T);
        clock.Told(true);
        return clock;
    }

    [Fact]
    public void Idle_plugin_says_nothing() => Assert.False(new PresenceClock().Due(false, T));

    [Fact]
    public void Start_is_told_at_once() => Assert.True(new PresenceClock().Due(true, T));

    [Fact]
    public void Running_is_told_every_2_minutes()
    {
        Assert.False(Running().Due(true, T.AddSeconds(119)));
        Assert.True(Running().Due(true, T.AddSeconds(120)));
    }

    [Fact]
    public void Stop_is_told_at_once_then_nothing_more()
    {
        var clock = Running();
        Assert.True(clock.Due(false, T.AddSeconds(2)));
        clock.Tried(T.AddSeconds(2));
        clock.Told(false);
        Assert.False(clock.Due(false, T.AddHours(1)));
    }

    [Fact]
    public void A_start_that_failed_is_tried_again_after_10_seconds()
    {
        var clock = new PresenceClock();
        clock.Tried(T);
        Assert.False(clock.Due(true, T.AddSeconds(8)));
        Assert.True(clock.Due(true, T.AddSeconds(10)));
    }
}
