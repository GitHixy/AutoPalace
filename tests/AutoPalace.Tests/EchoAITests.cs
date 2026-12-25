using AutoPalace.Learning;
using Xunit;
using static AutoPalace.Learning.EchoModel;

namespace AutoPalace.Tests;

public class EchoAITests
{
    /// <summary>One tree on HP (low HP is risky), one on the monsters on us.</summary>
    private static EchoModel Small()
    {
        var zeros = string.Join(",", Enumerable.Repeat("0", 16));
        var names = string.Join(",", Enumerable.Repeat("\"f\"", 16));
        return Parse($$"""
            {"features":[{{names}}],"threshold":0.5,"base":0,"average":0.01,"usual":[1,{{string.Join(",", Enumerable.Repeat("0", 15))}}],
             "monsters":{"7346":0.2},"trees":[[[0,0.5,1,2],[2],[-2]],[[3,2,1,2],[-1],[1]]],"checks":[[[{{zeros}}],0.73106]]}
            """);
    }

    private static double[] At(double hp, int onUs)
    {
        var s = new double[16];
        s[(int)Feature.Hp] = hp;
        s[(int)Feature.OnUs] = onUs;
        return s;
    }

    [Fact]
    public void ASplitGoesLeftUpToItsThreshold()
    {
        var m = Small();
        Assert.Equal(1 / (1 + Math.Exp(-1)), m.Risk(At(0.5, 2)), 6);
        Assert.Equal(1 / (1 + Math.Exp(1)), m.Risk(At(0.51, 3)), 6);
    }

    [Fact]
    public void TheStrongestReasonComesFirst()
        => Assert.Equal([1, 0], Small().Reasons(At(0.3, 4), [[Feature.OnUs], [Feature.Hp], [Feature.Boss]]));

    [Fact]
    public void AMonsterItNeverMetIsAverage()
    {
        Assert.Equal(0.2, Small().Rate(7346));
        Assert.Equal(0.01, Small().Rate(1));
    }

    [Fact]
    public void TheBuiltInModelGivesTheTrainingCodesNumbers()
    {
        // A build without the model has nothing to compare.
        if (Current is not { } model) return;
        Assert.NotEmpty(model.Checks);
        Assert.All(model.Checks, c => Assert.Equal(c.Risk, model.Risk(c.Situation), 4));
    }

    private static readonly DateTime T = new(2026, 1, 1);

    [Fact]
    public void AWarningIsRightWhenHpFallsWithinTenSeconds()
    {
        var s = new EchoScore();
        Assert.Equal(EchoScore.Event.Warned, s.Look(T, 0.6, true, true));
        Assert.Equal(EchoScore.Event.None, s.Look(T.AddSeconds(1), 0.5, true, true));
        Assert.Equal(EchoScore.Event.Right, s.Look(T.AddSeconds(9), 0.2, true, false));
        Assert.Equal((1, 1, 0), (s.Warnings, s.Right, s.Missed));
    }

    [Fact]
    public void AWarningNothingCameOfIsWrong()
    {
        var s = new EchoScore();
        s.Look(T, 0.6, true, true);
        Assert.Equal(EchoScore.Event.Wrong, s.Look(T.AddSeconds(11), 0.8, true, false));
        Assert.Equal((1, 0, 0), (s.Warnings, s.Right, s.Missed));
    }

    [Fact]
    public void AFallWithNoWarningIsMissedOnce()
    {
        var s = new EchoScore();
        Assert.Equal(EchoScore.Event.Missed, s.Look(T, 0.25, true, false));
        Assert.Equal(EchoScore.Event.None, s.Look(T.AddSeconds(1), 0.2, true, false));
        Assert.Equal(1, s.Missed);
    }

    [Fact]
    public void ATrapOutsideAFightIsNotMissed()
        => Assert.Equal(EchoScore.Event.None, new EchoScore().Look(T, 0.2, false, false));
}
