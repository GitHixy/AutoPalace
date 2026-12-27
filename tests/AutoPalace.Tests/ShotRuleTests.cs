using System;
using System.Numerics;
using AutoPalace.Cinema;
using Xunit;

namespace AutoPalace.Tests;

public class ShotRuleTests
{
    [Fact]
    public void Following_stands_behind_and_passing_by_ahead()
    {
        // Facing 0 looks towards +Z.
        Assert.True(ShotRule.Spot(Shot.Follow, Vector3.Zero, 0).Z < -3);
        Assert.True(ShotRule.Spot(Shot.PassBy, Vector3.Zero, 0).Z > 6);
        Assert.True(ShotRule.Spot(Shot.Follow, Vector3.Zero, MathF.PI / 2).X < -3);
        var (one, other) = (ShotRule.Spot(Shot.Side, Vector3.Zero, 0), ShotRule.Spot(Shot.Side, Vector3.Zero, 0, mirrored: true));
        Assert.Equal(one.X, -other.X, 3);
    }

    [Fact]
    public void A_wall_brings_the_camera_in_front_of_it()
    {
        var look = new Vector3(0, 1, 0);
        var spot = new Vector3(0, 1, 10);
        Assert.Equal(spot, ShotRule.BeforeTheWall(look, spot, 10));
        Assert.Equal(3.6f, ShotRule.BeforeTheWall(look, spot, 4).Z, 3);
        Assert.True(ShotRule.BeforeTheWall(look, spot, 0.1f).Z > 0); // never on top of what it looks at
    }

    [Theory]
    [InlineData(Shot.Follow, 3, 5, false)]
    [InlineData(Shot.Follow, 7, 5, true)]
    [InlineData(Shot.Follow, 3, 0.5, false)] // a wall behind us: close, but it moves with us
    [InlineData(Shot.Ground, 3, 0.5, true)]  // we'd walk through it
    [InlineData(Shot.PassBy, 3, 17, true)] // left behind
    [InlineData(Shot.PassBy, 3, 9, false)]
    public void When_a_shot_ends(Shot shot, float seconds, float distance, bool over)
        => Assert.Equal(over, ShotRule.Over(shot, seconds, 7, distance));

    [Fact]
    public void The_next_shot_fits_the_moment_and_isnt_one_of_the_last_two()
    {
        var random = new Random(1);
        for (var i = 0; i < 200; i++)
        {
            var next = ShotRule.Next(fighting: true, Shot.Orbit, Shot.High, random.NextDouble, _ => true);
            Assert.True(next is Shot.Ground or Shot.Side or Shot.Follow or Shot.PullOut or Shot.Overhead);
        }
        Assert.Null(ShotRule.Next(false, Shot.Follow, Shot.Side, random.NextDouble, _ => false)); // no room for any
        Assert.Equal(Shot.Front, ShotRule.Next(false, Shot.Follow, Shot.Side, random.NextDouble, s => s == Shot.Front));
    }

    /// <summary>A boss 10 yalms ahead of us, at the origin.</summary>
    private static readonly Foe Boss = new(new(0, 0, 10), 4);

    private static Vector3 At(Shot shot, float seconds, Foe foe) => ShotRule.Spot(shot, Vector3.Zero, 0, false, seconds, 8, foe);

    [Fact]
    public void Monster_shots_only_with_a_monster_and_boss_shots_only_on_a_boss()
    {
        var random = new Random(1);
        bool Seen(Shot shot, bool fighting, Foe? foe, bool boss)
        {
            for (var i = 0; i < 400; i++)
                if (ShotRule.Next(fighting, Shot.Orbit, Shot.High, random.NextDouble, _ => true, foe, boss) == shot) return true;
            return false;
        }
        Assert.True(Seen(Shot.Eyes, true, new(Vector3.One, 1), false));
        Assert.False(Seen(Shot.Eyes, true, null, false));
        Assert.False(Seen(Shot.Eyes, false, Boss, true));
        Assert.True(Seen(Shot.Arena, true, Boss, true));
        Assert.False(Seen(Shot.Arena, true, Boss, false));
        Assert.True(Seen(Shot.Giant, true, Boss, false));
        Assert.False(Seen(Shot.Giant, true, new(Vector3.One, 1), false));
        Assert.False(Seen(Shot.Reveal, true, Boss, true)); // only as the fight begins
    }

    [Fact]
    public void Zooming_out_ends_farther_and_higher()
    {
        var (start, end) = (At(Shot.PullOut, 0, default), At(Shot.PullOut, 8, default));
        Assert.True(end.Length() > start.Length() + 6 && end.Y > start.Y + 4);
        Assert.True(At(Shot.PushIn, 8, default).Length() < At(Shot.PushIn, 0, default).Length() - 5);
    }

    [Fact]
    public void The_monsters_eyes_are_at_its_head_and_never_on_top_of_us()
    {
        var eyes = At(Shot.Eyes, 0, Boss);
        Assert.InRange(eyes.Z, 6, 10);
        Assert.True(eyes.Y > 4);
        var close = At(Shot.Eyes, 0, new(new(0, 0, 1.5f), 0.8f));
        Assert.True(close.Z > 2.9f);
    }

    [Theory]
    [InlineData(2f, 1f)]
    [InlineData(10f, 4f)]
    [InlineData(20f, 3f)]
    public void A_duel_has_both_in_the_picture(float apart, float radius)
    {
        var foe = new Foe(new(0, 0, apart), radius);
        var us = ShotRule.Look(Vector3.Zero);
        foreach (var seconds in new[] { 0f, 4f, 8f })
        {
            var camera = At(Shot.Duel, seconds, foe);
            var look = ShotRule.Centred(camera, us, ShotRule.Aim(Shot.Duel, us, foe, 0.5f), ShotRule.Off(Shot.Duel, true, 0.5f));
            foreach (var one in new[] { us, foe.Feet + new Vector3(0, 1, 0) })
                Assert.True(Vector3.Dot(Vector3.Normalize(one - camera), Vector3.Normalize(look - camera)) > MathF.Cos(0.62f));
        }
    }

    [Fact]
    public void A_boss_is_shown_from_its_face_back_to_us()
    {
        var us = ShotRule.Look(Vector3.Zero);
        Assert.InRange(At(Shot.Reveal, 0, Boss).Z, 2, 6);
        Assert.True(At(Shot.Reveal, 8, Boss).Z < -4);
        Assert.True(ShotRule.Aim(Shot.Reveal, us, Boss, 0).Z > 9);
        Assert.Equal(us, ShotRule.Aim(Shot.Reveal, us, Boss, 1));
        for (var s = 0f; s <= 8; s += 0.25f)
            Assert.True(Vector3.Distance(At(Shot.Reveal, s, Boss), us) > ShotRule.Squeezed); // round us, not through
    }

    [Fact]
    public void The_look_leans_to_the_enemy_but_keeps_us_in_the_picture()
    {
        Assert.Equal(0.7f, ShotRule.Lean(Vector3.Zero, new(2, 0, 0)).X, 3);
        Assert.Equal(3f, ShotRule.Lean(Vector3.Zero, new(25, 0, 0)).X, 3);
    }

    [Theory]
    [InlineData(0f, 4f, 3f, true)]    // right on the line
    [InlineData(5f, 4f, 3f, false)]   // beside it
    [InlineData(0f, 12f, 3f, false)]  // beyond us
    [InlineData(0f, 4f, 0.6f, false)] // small, and the camera looks over it
    public void A_big_monster_in_between_hides_us(float x, float z, float radius, bool covers)
        => Assert.Equal(covers, ShotRule.Covers(new(x, 0, z), radius, new(0, 2.5f, 0), new(0, 2.2f, 8)));

    [Fact]
    public void We_stay_near_the_middle_of_the_picture()
    {
        Vector3 camera = new(0, 1, 0), us = new(0, 1, 4);
        Assert.Equal(new Vector3(0.1f, 1, 4), ShotRule.Centred(camera, us, new(0.1f, 1, 4), 0.2f));
        var held = ShotRule.Centred(camera, us, new(3, 1, 4), 0.2f) - camera;   // three yalms behind a run
        Assert.Equal(0.2f, MathF.Atan2(held.X, held.Z), 3);
        Assert.Equal(us, ShotRule.Centred(camera, us, new(0, 1, -4), 0.2f));
    }

    [Theory]
    [InlineData("ScreenLog", true)]
    [InlineData("_FlyText", true)]
    [InlineData("_WideText", true)]
    [InlineData("_ActionBar", false)]
    [InlineData("NamePlate", false)]
    [InlineData("_TextError", false)]
    public void Only_the_texts_of_a_fight_stay(string window, bool stays) => Assert.Equal(stays, CinemaHud.Stays(window));

    [Fact]
    public void Small_turns_are_ignored()
    {
        Assert.Equal(1f, ShotRule.Heading(1f, 1.3f));
        Assert.Equal(1.6f, ShotRule.Heading(1f, 1.6f));
        Assert.Equal(3.1f, ShotRule.Heading(3.1f, -3.1f)); // next to each other across the half turn
    }

    [Theory]
    [InlineData(0f, 1.5f)]
    [InlineData(0f, 3f)]
    [InlineData(3f, -2f)] // the short way round
    public void A_pan_arrives_gently_and_never_overshoots(float from, float to)
    {
        var way = MathF.IEEERemainder(to - from, MathF.Tau);
        var (at, speed, before) = (from, 0f, 0f);
        for (var i = 0; i < 900; i++)
        {
            var next = ShotRule.Pan(at, to, ref speed, 1 / 60f);
            Assert.True(MathF.Abs(next - at) * 60f <= ShotRule.FastestPan * 1.05f);
            at = next;
            var done = (at - from) / way;
            Assert.InRange(done, before - 1e-3f, 1.001f);
            before = done;
            if (i == 0) Assert.True(done < 0.01f); // no jerk at the start
        }
        Assert.InRange((at - from) / way, 0.99f, 1.001f);
    }

    [Fact]
    public void A_wall_pulls_the_camera_in_at_once_and_lets_it_out_slowly()
    {
        Assert.Equal(1f, ShotRule.Reach(4f, 1f, 0.02f));
        Assert.Equal(1.04f, ShotRule.Reach(1f, 4f, 0.02f), 3);
    }
}
