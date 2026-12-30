using System.Numerics;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class DirectWalkTests
{
    private static readonly Vector3 Here = new(399.7f, 0.1f, -207.7f);

    private static bool Works(Vector3 to, bool clear = true, System.Func<Vector3, Vector3?>? ground = null)
        => DirectWalk.Works(Here, to, (_, _) => clear, ground ?? (s => s));

    [Fact]
    public void A_yalm_out_of_an_attack_is_walked_straight() => Assert.True(Works(new(400.6f, 0.1f, -206.7f)));

    [Fact]
    public void A_wall_in_between_needs_a_route() => Assert.False(Works(Here + new Vector3(5, 0, 0), clear: false));

    [Fact]
    public void Far_away_needs_a_route() => Assert.False(Works(Here + new Vector3(16, 0, 0)));

    [Theory]
    [InlineData(22, true)]
    [InlineData(31, false)]
    public void Out_of_an_attack_it_goes_straight_farther(float yalms, bool straight)
        => Assert.Equal(straight, DirectWalk.Works(Here, Here + new Vector3(yalms, 0, 0), (_, _) => true, s => s, hurry: true));

    [Fact]
    public void A_hole_on_the_way_needs_a_route()
        => Assert.False(Works(Here + new Vector3(6, 0, 0), ground: s => s.X - Here.X is > 2.5f and < 3.5f ? null : s));

    [Fact]
    public void A_ledge_needs_a_route()
        => Assert.False(Works(Here + new Vector3(6, 0, 0), ground: s => s with { Y = s.X - Here.X > 3 ? 1.5f : 0.1f }));

    [Fact]
    public void A_ramp_is_walked()
        => Assert.True(Works(Here + new Vector3(6, 3, 0), ground: s => s with { Y = 0.1f + (s.X - Here.X) * 0.5f }));

    [Fact]
    public void Already_there_is_left_to_the_walker() => Assert.False(Works(Here));
}
