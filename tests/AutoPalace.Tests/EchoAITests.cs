using AutoPalace.Learning;
using Xunit;
using static AutoPalace.Learning.EchoModel;

namespace AutoPalace.Tests;

public class EchoAITests
{
    private static readonly int Count = Enum.GetValues<Feature>().Length;

    /// <summary>One tree on HP (low HP is risky), one on the monsters on us.</summary>
    private static EchoModel Small()
    {
        var zeros = string.Join(",", Enumerable.Repeat("0", Count));
        var names = string.Join(",", Enumerable.Repeat("\"f\"", Count));
        return Parse($$"""
            {"features":[{{names}}],"seconds":1,"threshold":0.5,"base":0,"average":0.01,"usual":[1,{{string.Join(",", Enumerable.Repeat("0", Count - 1))}}],
             "monsters":{"7346":0.2},"trees":[[[0,0.5,1,2],[2],[-2]],[[3,2,1,2],[-1],[1]]],"checks":[[[{{zeros}}],0.73106]]}
            """);
    }

    private static double[] At(double hp, int onUs)
    {
        var s = new double[Count];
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
        // A build without the model has nothing to compare; one with a model it can't read is wrong.
        if (!typeof(EchoModel).Assembly.GetManifestResourceNames().Contains("echo-ai.json")) return;
        var model = Assert.IsType<EchoModel>(Current);
        Assert.NotEmpty(model.Checks);
        Assert.All(model.Checks, c => Assert.Equal(c.Risk, model.Risk(c.Situation), tolerance: 1e-4));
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

    [Fact]
    public void TheScoreGoesOnAfterARestart()
    {
        var s = new EchoScore(5, 2, 1);
        s.Look(T, 0.25, true, false);
        Assert.Equal((5, 2, 2, 4), (s.Warnings, s.Right, s.Missed, s.Dangers));
    }
}
