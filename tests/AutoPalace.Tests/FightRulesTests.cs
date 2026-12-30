using System;
using System.Numerics;
using AutoPalace.Engine;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class FightRulesTests
{
    [Theory]
    [InlineData(0.9, false, false, true)]
    [InlineData(0.9, true, false, false)]
    [InlineData(0.9, false, true, false)]
    [InlineData(0.4, false, false, false)]
    public void Walks_past_ears_in_a_fight_only_while_nothing_calls_for_running(double hp, bool moving, bool casting, bool walks)
        => Assert.Equal(walks, WalkRule.InAFight(hp, moving, casting));

    // Heaven-on-High, floor 15: rooms 8 and 13 both marked, 13 the fake.
    [Theory]
    [InlineData(13, 39, 7, true)]   // stepped on it: its mark is gone, the other one's is there
    [InlineData(13, 39, 39, false)] // still marked: give it its time
    [InlineData(8, 7, 7, false)]    // a room that was never marked
    [InlineData(-1, 39, 7, false)]
    public void A_fake_exit_loses_its_mark(int room, int seen, int now, bool fake)
    {
        int[] before = new int[25], after = new int[25];
        before[13] = seen;
        after[13] = now;
        before[5] = after[5] = 38;
        Assert.Equal(fake, FakeExitRule.IsFake(before, after, room));
        Assert.Equal(seen == 39, FakeExitRule.OneIsFake(before));
    }

    [Theory]
    [InlineData(99, 99, false, 3, true)]  // the Palace's: aetherpool only
    [InlineData(99, 99, true, 1, false)]
    [InlineData(99, 99, true, 0, true)]
    [InlineData(99, 98, false, 0, false)]
    public void Silver_is_useless_only_with_nothing_left_to_gain(int arm, int armor, bool stones, int free, bool useless)
        => Assert.Equal(useless, SilverRule.Useless(arm, armor, stones, free));

    [Theory]
    [InlineData(61, false, 71, 60, 60)]
    [InlineData(71, false, 71, 60, 80)]
    [InlineData(81, false, 71, 100, 100)]
    [InlineData(151, true, 71, 60, 60)]
    [InlineData(91, false, int.MaxValue, 20, 20)]
    public void More_potions_are_bought_for_the_hard_sets(int next, bool drop, int from, int setting, int upTo)
        => Assert.Equal(upTo, PotionRule.BuyUpTo(next, drop, from, setting));

    [Theory]
    [InlineData(5, 20)]
    [InlineData(20, 20)]
    [InlineData(50, 50)]
    public void Under_a_stack_more_are_bought(int setting, int under)
        => Assert.Equal(under, PotionRule.BuyUnder(setting));

    [Theory]
    [InlineData(29, false, true)]
    [InlineData(31, false, false)]
    [InlineData(31, true, true)]    // out for them, and a sack held two
    [InlineData(60, true, false)]
    public void A_trip_for_potions_brings_potions(int have, bool cameForThem, bool buys)
        => Assert.Equal(buys, PotionRule.Buys(have, 30, 60, cameForThem));

    [Theory]
    [InlineData(80, 9, 0.75f)]   // however many: never at full HP
    [InlineData(27, 9, 0.75f)]
    [InlineData(20, 9, 0.5f)]
    [InlineData(20, 2, 0.75f)]
    [InlineData(5, 0, 0.5f)]
    public void Potions_are_made_to_last_to_the_boss(int have, int floorsLeft, float line)
        => Assert.Equal(line, PotionRule.Line(1f, 0.5f, have, floorsLeft), 3);

    [Theory]
    [InlineData(3, 8, false)]    // floor 71, three minutes in
    [InlineData(30, 4, false)]
    [InlineData(46, 0, false)]
    [InlineData(40, 4, true)]    // four floors and the boss in 19 minutes
    [InlineData(52, 0, true)]
    public void A_votive_is_left_only_when_the_hour_is_short(int minutes, int floorsAfter, bool late)
        => Assert.Equal(late, VotiveRule.Late(System.TimeSpan.FromMinutes(minutes), floorsAfter));

    [Theory]
    [InlineData(0.35f, 4.65f, 6f, true)] // Mighty Spin about to land, Trounce just begun
    [InlineData(0.35f, 4.65f, null, true)]
    [InlineData(2.5f, 3f, 4f, false)] // no time left for the second
    [InlineData(4f, 1f, 4f, false)] // the second lands first
    public void Waits_for_the_first_of_two_attacks(float first, float second, float? exit, bool waits)
        => Assert.Equal(waits, DodgeSpot.FirstLandsFirst(first, second, exit, 6f));

    [Theory]
    [InlineData(0.9f, true, true, true, true)]
    [InlineData(0.9f, true, true, false, false)] // VBM may still be walking out
    [InlineData(0.5f, true, true, false, true)]
    [InlineData(0.9f, true, false, true, false)] // out by then
    [InlineData(0.5f, false, false, false, false)]
    public void Caught_in_an_area(float left, bool inside, bool stillIn, bool ownWalk, bool caught)
        => Assert.Equal(caught, LastStandRule.Caught(left, inside, stillIn, ownWalk));

    [Theory]
    [InlineData(0f, 2f, true)]     // Bloody Puddle: 8 yalms to go, two seconds left
    [InlineData(0f, 1.7f, false)]
    [InlineData(5f, 1.1f, true)]   // round the corner, 3 to go
    [InlineData(5f, 0.9f, false)]  // held up there
    public void No_invulnerability_on_a_walk_to_cover_that_gets_there(float walked, float left, bool inTime)
    {
        Vector3[] path = [new(0, 0, 0), new(5, 0, 0), new(5, 0, 3)];
        Assert.Equal(inTime, LastStandRule.ThereInTime(new(walked, 0, 0), path, 6f, left));
    }

    [Fact]
    public void Rocking_against_a_wall_is_no_headway()
    {
        // Out of Dark II (Pilgrim 83), from the recording: to and fro for over three seconds on the way to -295.6.
        var rule = new HeadwayRule();
        var t = new System.DateTime(2026, 12, 26, 20, 1, 44, System.DateTimeKind.Utc);
        var goal = new System.Numerics.Vector2(321.6f, -295.6f);
        Assert.False(rule.Stopped(new(337.4f, -281.5f), goal, t));
        Assert.False(rule.Stopped(new(336.8f, -282.1f), goal, t.AddSeconds(0.9)));
        Assert.True(rule.Stopped(new(337.6f, -281.8f), goal, t.AddSeconds(1.2)));
        rule.Reset();
        // A walk that gets on.
        for (var i = 0; i < 20; i++)
            Assert.False(rule.Stopped(new(337.4f - i * 0.6f, -281.5f), goal, t.AddSeconds(i * 0.1)));
    }

    [Fact]
    public void A_knockback_counts_once_on_landing()
    {
        var rule = new ThrownRule();
        var t = new System.DateTime(2026, 12, 26, 19, 22, 28, System.DateTimeKind.Utc);
        var landed = new System.Collections.Generic.List<int>();
        // Ten steps at a run, ten yalms thrown in half a second, then at a run again: a tick every 0.05 s.
        var x = 0f;
        for (var i = 0; i < 50; i++)
        {
            x += i is >= 20 and < 30 ? 1f : 0.4f;
            if (rule.Landed(new(x, 0), t.AddSeconds(i * 0.05))) landed.Add(i);
        }
        Assert.InRange(Assert.Single(landed), 30, 36);
    }

    [Fact]
    public void Back_and_forth_in_a_doorway_goes_on_into_the_first_room()
    {
        var t = new System.DateTime(2026, 12, 26, 18, 28, 21, System.DateTimeKind.Utc);
        var door = new DoorwayRule();
        Assert.Null(door.Onward(new(-388, 420)));
        door.Crossed(21, new(-388, 420), t);
        door.Crossed(16, new(-388, 419), t.AddSeconds(5));
        Assert.Null(door.Onward(new(-388, 450))); // well inside the room
        Assert.Equal(21, door.Onward(new(-390, 421)));
        Assert.Null(door.Onward(new(-390, 421))); // once
        door.Crossed(21, new(-388, 420), t.AddSeconds(10));
        Assert.Null(door.Onward(new(-388, 420)));
        // Much later it's a crossing of its own.
        door.Crossed(16, new(-388, 420), t.AddSeconds(120));
        Assert.Equal(16, door.Onward(new(-388, 420)));
    }

    [Theory]
    [InlineData(true, false, false, false, false, true)]
    [InlineData(false, false, false, false, false, false)]
    [InlineData(true, true, false, false, false, false)] // the boss
    [InlineData(true, false, true, false, false, false)] // the exit is free
    [InlineData(true, false, true, true, false, true)] // the one that killed us is back on the way there
    [InlineData(true, false, false, false, true, false)] // late
    public void Weakness_is_waited_out_before_the_next_fight(bool weak, bool boss, bool open, bool guarded, bool late, bool wait)
        => Assert.Equal(wait, RecoveryRule.WaitOutWeakness(weak, boss, open, guarded, late));

    [Fact]
    public void What_the_game_calls_hidden_stays_hidden_from_there()
    {
        var t = new System.DateTime(2026, 12, 30, 12, 0, 0, System.DateTimeKind.Utc);
        var rule = new HiddenRule();
        Assert.False(rule.From(7, default, t));
        rule.Told(7, default, t);
        Assert.True(rule.From(7, new(1, 1), t.AddSeconds(5)));
        Assert.False(rule.From(8, default, t.AddSeconds(5)));
        Assert.False(rule.From(7, new(4, 0), t.AddSeconds(5)));
        Assert.False(rule.From(7, default, t.AddSeconds(16)));
    }

    [Theory]
    [InlineData(0f, 4.6f, true)]
    [InlineData(0.1f, 3f, true)]
    [InlineData(0f, 2.3f, false)] // the defensives' turn
    public void The_interrupt_has_the_first_half_of_the_cast(float gap, float left, bool first) => Assert.Equal(first, InterruptRule.WorthAStep(gap, left, 6f));

    [Fact]
    public void The_latest_decisions_come_newest_first_and_go_faint()
    {
        var t = new System.DateTime(2026, 12, 30, 12, 0, 0, System.DateTimeKind.Utc);
        var why = new Explanations();
        why.Say("rest", "HP 40%", t);
        why.Say("coffer", "Leaving it", t.AddSeconds(1));
        why.Say("rest", "HP 60%", t.AddSeconds(1.5)); // still resting: it stays where it is
        Assert.Equal(["Leaving it", "HP 60%"], why.Latest.Select(e => e.Text));
        Assert.All(why.Latest, e => Assert.True(e.Live(t.AddSeconds(3))));
        Assert.All(why.Latest, e => Assert.False(e.Live(t.AddSeconds(20))));
        why.Say("rest", "HP 50%", t.AddSeconds(30)); // another rest takes the last one's place, on top
        Assert.Equal(["HP 50%", "Leaving it"], why.Latest.Select(e => e.Text));
        why.Say("rest", "HP 30%", t.AddSeconds(100));
        Assert.Equal(["HP 30%", "HP 50%", "Leaving it"], why.Latest.Select(e => e.Text));
    }

    [Fact]
    public void A_decision_that_goes_on_stays_lit()
    {
        var t = new System.DateTime(2026, 12, 30, 12, 0, 0, System.DateTimeKind.Utc);
        var why = new Explanations();
        for (var i = 0; i <= 30; i++) why.Say("wait", "Waiting", t.AddSeconds(i));
        Assert.True(Assert.Single(why.Latest).Live(t.AddSeconds(31)));
        Assert.False(why.Latest[0].Live(t.AddSeconds(33)));
    }

    [Fact]
    public void Only_so_many_decisions_are_kept()
    {
        var t = new System.DateTime(2026, 12, 30, 12, 0, 0, System.DateTimeKind.Utc);
        var why = new Explanations();
        for (var i = 0; i < 9; i++) why.Say($"{i}", $"{i}", t.AddSeconds(i));
        Assert.Equal(Explanations.Kept, why.Latest.Count);
        Assert.Equal("8", why.Latest[0].Text);
    }

    [Theory]
    [InlineData("short", "short", "")]
    [InlineData("one two three", "one two", "three")]
    [InlineData("unbreakable-word", "unbreakable-word", "")]
    public void A_text_breaks_over_two_lines_at_a_space(string text, string first, string second)
        => Assert.Equal((first, second), AutoPalace.Windows.TwoLines.Split(text, s => s.Length <= 8));

    [Theory]
    [InlineData(0f, 700f, 700f)] // never dragged
    [InlineData(400f, 700f, 400f)]
    [InlineData(400f, 300f, 300f)] // less to show than that
    [InlineData(50f, 700f, 220f)]
    [InlineData(50f, 150f, 150f)]
    public void The_overlay_is_as_tall_as_dragged_and_never_taller_than_it_shows(float chosen, float content, float height)
        => Assert.Equal(height, AutoPalace.Windows.OverlaySize.Height(chosen, content, 220f));

    [Theory]
    [InlineData(400f, 700f, 400f)]
    [InlineData(697f, 700f, 0f)]
    public void Dragged_back_to_the_whole_the_overlay_follows_what_it_shows(float height, float content, float kept)
        => Assert.Equal(kept, AutoPalace.Windows.OverlaySize.Dragged(height, content));

    [Theory]
    [InlineData(30f, null, true)] // the way out closed or unknown
    [InlineData(30f, 80f, true)]
    [InlineData(30f, 30f, true)] // it is in that room
    [InlineData(30f, -80f, false)]
    [InlineData(30f, 5f, false)] // right here, that room is farther
    public void With_the_way_out_open_a_doorway_is_only_gone_through_toward_it(float middle, float? exit, bool on)
        => Assert.Equal(on, DoorwayRule.TowardExit(default, new(middle, 0), exit is { } x ? new System.Numerics.Vector2(x, 0) : null));

    [Theory]
    [InlineData(true, false, false, true, true)]
    [InlineData(false, false, false, true, false)] // the way out still closed: the form kills
    [InlineData(true, true, false, true, false)]
    [InlineData(true, false, true, true, false)]
    [InlineData(true, false, false, false, false)]
    public void A_votives_form_ends_for_a_coffer(bool open, bool combat, bool late, bool coffer, bool done)
        => Assert.Equal(done, VotiveRule.FormDone(open, combat, late, coffer));

    [Theory]
    [InlineData(true, true, false, false, true)]
    [InlineData(false, true, false, false, false)] // ourselves: VBM may light it
    [InlineData(true, false, false, false, false)]
    [InlineData(true, true, true, false, false)] // the way out open: the form is dropped for it
    [InlineData(true, true, false, true, false)]
    public void A_form_walks_on_from_a_votive(bool form, bool seen, bool open, bool combat, bool walks)
        => Assert.Equal(walks, VotiveRule.DrawsTheForm(form, seen, open, combat));

    [Theory]
    [InlineData(true, true, 5f, true)]
    [InlineData(true, false, 5f, false)] // not started: closer still
    [InlineData(true, true, 20f, false)] // busy with something else
    [InlineData(false, true, 5f, false)]
    public void Stands_still_while_a_votive_is_lit(bool votive, bool busy, float distance, bool still)
        => Assert.Equal(still, VotiveRule.Lighting(votive, busy, distance));

    [Theory]
    [InlineData(2, 15f, 15.5f)]
    [InlineData(5, 6f, 8.5f)]    // from the edge of its hitbox
    [InlineData(2, 80f, 25.5f)]
    public void A_dead_monsters_blast_is_left_by_its_reach(int type, float range, float radius)
        => Assert.Equal(radius, DeadBlastRule.Radius(type, range, 2f), 3);

    [Theory]
    [InlineData(-217f, 307f, 1)]
    [InlineData(-285f, 293f, 0)]
    [InlineData(-300f, 150f, null)]   // no such room on this floor
    public void With_the_map_hidden_the_room_is_the_nearest_middle(float x, float z, int? room)
    {
        System.Numerics.Vector2?[] middles = [new(-300, 300), new(-220, 300), new(-300, 140)];
        Assert.Equal(room, Learning.ClosedCorridors.RoomAt(new System.Numerics.Vector2(x, z), middles, [8, 4, 0]));
    }

    [Theory]
    [InlineData(true, 1, false)]
    [InlineData(true, 2, true)]
    [InlineData(false, 2, false)]
    public void Weaponskills_that_heal_go_wide_from_two(bool healing, int inReach, bool aoe)
        => Assert.Equal(aoe, HealingAoERule.Wanted(healing, inReach));

    [Theory]
    [InlineData(2, 1, 0, true, true)] // heading out, two on us, a Vinegaroon asleep next to them
    [InlineData(2, 1, 4, true, true)] // room for a pack, but the exit is open: nobody more is needed
    [InlineData(1, 1, 0, false, true)]
    [InlineData(2, 1, 3, false, false)] // the pack still wants it
    [InlineData(2, 2, 3, false, true)]
    [InlineData(3, 1, 0, true, false)] // three on us: AoE ends it sooner
    [InlineData(4, 4, 3, false, true)] // eight would be too many
    [InlineData(4, 0, 3, false, false)]
    [InlineData(2, 0, 0, true, false)]
    public void Area_attacks_let_the_neighbours_sleep(int onUs, int asleep, int allowed, bool exitOpen, bool quiet)
        => Assert.Equal(quiet, HealingAoERule.LetSleep(onUs, asleep, allowed, exitOpen));

    [Theory]
    [InlineData("WAR", true, true, 3, 0.9f, true)]
    [InlineData("GNB", true, true, 4, 0.5f, true)]
    [InlineData("WAR", true, true, 2, 0.9f, false)]
    [InlineData("WAR", false, true, 3, 0.9f, false)] // the first floors
    [InlineData("WAR", true, false, 3, 0.9f, false)] // one of them still itself
    [InlineData("WAR", true, true, 3, 0.4f, false)]  // the area attacks heal
    [InlineData("PLD", true, true, 3, 0.9f, false)]
    [InlineData("GNB", false, false, 1, 0.2f, false)]
    public void Witched_ones_die_one_at_a_time(string job, bool deep, bool allWitched, int inReach, float hp, bool one)
        => Assert.Equal(one, HealingAoERule.OneOfTheWitched(job, deep, allWitched, inReach, hp));

    [Theory]
    [InlineData(0, true, false)]
    [InlineData(1, true, true)]
    [InlineData(1, false, false)]
    [InlineData(2, false, true)]
    public void The_same_wall_again_is_left(int again, bool exitThere, bool leave)
        => Assert.Equal(leave, TrapRule.SameWall(again, exitThere));

    [Theory]
    [InlineData(0f, 12f, true)]   // through its front
    [InlineData(0f, -12f, false)] // away behind its back
    [InlineData(-12f, -3f, false)] // off its flank
    public void The_way_out_goes_round_what_lands_again(float x, float z, bool through)
        => Assert.Equal(through, DodgeSpot.Through(new(0, 0, -0.3f), new(x, 0, z), [DodgeSpot.Zone.Cone(default, 0f, 12f, 180, 0f)]));

    [Theory]
    [InlineData(39f, true)]
    [InlineData(43f, true)]  // chosen from 40 y, still ours a little past it
    [InlineData(53f, false)]
    public void The_sleeper_chosen_on_the_way_out_stays_chosen(float distance, bool held)
        => Assert.Equal(held, GuardRule.Holds(distance, 40f));

    [Theory]
    [InlineData(2, false, true)]
    [InlineData(1, true, true)]   // no way round it
    [InlineData(1, false, false)] // walked past asleep
    public void A_sleeper_on_the_way_out_is_pulled_when_the_walk_wakes_it(int group, bool wakes, bool pull)
        => Assert.Equal(pull, GuardRule.Pull(group, wakes));

    [Theory]
    [InlineData(2.7f, 14f, true)]  // in the doorway we'd walk through
    [InlineData(-8.4f, 16f, true)] // off to the side, but in reach
    [InlineData(14f, 15f, false)]
    [InlineData(0f, -12f, false)]  // behind us
    [InlineData(0f, 45f, false)]   // well past the exit
    public void Sleepers_across_the_straight_way_out_count_as_guards(float aside, float ahead, bool across)
        => Assert.Equal(across, GuardRule.Across(default, new(0, 0, 30f), new(aside, 0, ahead), 11f));

    [Theory]
    [InlineData("instant; inflicts frostbite (physical DoT potency 50, 12s); absorbs 95.5% of damage dealt", true)]
    [InlineData("instant conal AoE; absorbs 100% of damage dealt; inflicts frostbite (physical DoT potency 50, 12s)", true)]
    [InlineData("telegraphed pointblank AoE; inflicts frostbite (magic DoT potency 100, 21s)", false)]
    [InlineData("instant circle AoE on random player; inflicts frostbite (magic DoT potency 100, 21s)", false)]
    public void The_wolves_bite_is_known_from_its_note(string note, bool bite)
        => Assert.Equal(bite, new BeastAbility { Note = note }.InstantFrostbite);

    [Theory]
    [InlineData(3.2f, 3.2f, false, true)]    // an ordinary cast: from its start
    [InlineData(5.2f, 5.2f, false, true)]    // the longest of them too
    [InlineData(10.2f, 10.2f, false, false)] // the same 3.2 s one under Lethargy: go on hitting
    [InlineData(10.2f, 3.4f, false, true)]
    [InlineData(14.7f, 4.9f, false, false)]
    [InlineData(14.7f, 4.9f, true, true)]    // a wide one needs a longer walk
    public void A_slowed_cast_is_answered_near_its_end(float total, float left, bool wide, bool due)
        => Assert.Equal(due, SlowCastRule.Due(total, left, wide));

    [Theory]
    [InlineData(12f, 5f, true)]    // out of the circle, the monster's side in it
    [InlineData(8f, 5f, false)]    // still in it: getting out is the dodge's
    [InlineData(14f, 11f, false)]  // the spot to hit from is out of it as well
    public void Outside_an_area_being_cast_isnt_stuck(float at, float nextToIt, bool standingOff)
        => Assert.Equal(standingOff, SlowCastRule.StandingOff([new(Vector3.Zero, 10f, StayIn: false)], new(at, 0, 0), new(nextToIt, 0, 0)));

    [Fact]
    public void Nothing_being_cast_is_no_reason_to_stand_off()
        => Assert.False(SlowCastRule.StandingOff([], new(12, 0, 0), new(5, 0, 0)));

    [Theory]
    [InlineData("instant AoE sacrificial enrage; used 37 seconds after pull", 37)]
    [InlineData("instant sacrificial enrage; pointblank AoE after gap-closing to current target. Used after 55 seconds", 55)]
    [InlineData("huge pointblank AoE enrage used after 25s; inflicts knockback; can be interrupted", 25)]
    [InlineData("untelegraphed enrage; used about 1 minute after pull; can be interrupted", 60)]
    [InlineData("used immediately after Scream, and also used out of combat; inflicts disease (30s)", 0)]
    public void The_time_of_a_timed_move_is_read_from_its_note(string note, int seconds)
        => Assert.Equal(seconds, Learning.MoveTimer.AfterPull(note));

    [Theory]
    [InlineData("targeted sacrificial enrage; used at 15% HP. Cannot be outranged", 0.15f)]
    [InlineData("AoE enrage; used repeatedly when below 30% HP (12s interval)", 0.3f)]
    [InlineData("grants permanent haste to self; used below 50% HP", 0f)]
    [InlineData("instant AoE enrage; used 37 seconds after pull", 0f)]
    public void AnEnrageAtLowHpIsReadFromItsNote(string note, float at) => Assert.Equal(at, Learning.MoveTimer.EnrageAt(note));

    [Theory]
    [InlineData(0.8f, 0.15f, false)]
    [InlineData(0.4f, 0.15f, true)]
    [InlineData(0.1f, 0f, false)]
    public void TheStunWaitsForAnEnrageThatIsNear(float hp, float at, bool waits) => Assert.Equal(waits, InterruptRule.StunWaits(hp, at));

    [Theory]
    [InlineData(0.45f, false)]
    [InlineData(0.35f, true)]
    [InlineData(0.1f, true)]
    public void OneThatCantBeEscapedIsKilledBeforeItsEnrage(float hp, bool first) => Assert.Equal(first, InterruptRule.KillFirst(hp, 0.15f, true));

    [Fact]
    public void TwoMonstersWithTheSameMoveKeepTheirOwnNotes()
    {
        var queen = new Learning.Beast
        {
            Abilities =
            [
                new Learning.BeastAbility { ActionId = 4526, Note = "short line AoE with late telegraph" },
                new Learning.BeastAbility { ActionId = 919, EnrageAt = 0.15f, Note = "targeted sacrificial enrage; used at 15% HP. Cannot be outranged" },
            ],
        };
        Assert.Equal("short line AoE with late telegraph", Learning.Bestiary.Ability(queen, 4526)!.Note);
        Assert.True(Learning.Bestiary.Ability(queen, 919)!.Inescapable);
        Assert.False(Learning.Bestiary.Ability(queen, 4526)!.Inescapable);
    }

    [Theory]
    [InlineData("Melee", false, false, 0.7f, 0.8f)]
    [InlineData("Melee", false, true, 0.8f, 0.8f)]
    [InlineData("Melee", true, false, 0.85f, 0.95f)]
    [InlineData("Ranged", false, false, 0.7f, 0.95f)]
    [InlineData("Caster", false, true, 0.85f, 0.95f)]
    [InlineData("Tank", false, false, 0.6f, 0.85f)]
    [InlineData("Healer", true, true, 0.75f, 0.95f)]
    public void Rest_starts_and_ends_by_role(string role, bool deep, bool careful, float from, float to)
    {
        Assert.Equal(from, RecoveryRule.StartUnder(role, deep, careful), 3);
        Assert.Equal(to, RecoveryRule.RestTo(role, deep, careful), 3);
    }

    [Theory]
    [InlineData(false, false, false, false, 100, 2)]
    [InlineData(false, false, false, false, 101, 1)]
    [InlineData(false, false, true, false, 150, 2)]  // a tank takes the pair
    [InlineData(false, false, false, true, 150, 2)]  // no time for it
    [InlineData(false, true, false, false, 20, 1)]   // HP doesn't come back by itself
    [InlineData(false, true, true, false, 20, 2)]
    [InlineData(true, false, true, true, 20, 1)]
    public void Pairs_are_pulled_apart_where_two_are_too_much(bool noItems, bool noRegen, bool tank, bool late, int floor, int company)
        => Assert.Equal(company, LureRule.Company(noItems, noRegen, tank, late, floor, 101));

    [Theory]
    [InlineData("Melee", 12, true)]
    [InlineData("Tank", 12, false)]
    [InlineData("Healer", 50, false)]
    [InlineData("Tank", 51, true)]
    public void Without_items_who_starts_from_full(string role, int floor, bool full)
        => Assert.Equal(full, RecoveryRule.FullWithoutItems(role, floor));

    [Theory]
    [InlineData(0f, false)]   // one is ready
    [InlineData(10f, true)]
    [InlineData(30f, false)]  // too long to stand there for
    public void ATankWaitsForADefensiveOnlyWhenItsClose(float readyIn, bool wait)
        => Assert.Equal(wait, RecoveryRule.WaitForDefensive(readyIn));

    [Theory]
    [InlineData(false, false, true, false)]
    [InlineData(false, true, true, true)]    // two Nagas: one's blast doesn't wait for the other's
    [InlineData(true, false, true, true)]
    [InlineData(false, false, false, true)]
    public void TheInterruptIsntKeptFromTheBlastItIsFor(bool worthIt, bool keptForThis, bool keptForAnother, bool spend)
        => Assert.Equal(spend, InterruptRule.MaySpend(worthIt, keptForThis, keptForAnother));

    [Fact]
    public void WithADeadlyOneToComeNothingElseGetsTheInterrupt()
    {
        Assert.False(InterruptRule.MaySpend(worthIt: true, keptForThis: false, keptForAnother: true, orWeDie: true));
        Assert.True(InterruptRule.MaySpend(worthIt: true, keptForThis: true, keptForAnother: true, orWeDie: true));
        Assert.True(InterruptRule.BackInTime(readyIn: 8f, castLeft: 11.7f));
        Assert.False(InterruptRule.BackInTime(readyIn: 24f, castLeft: 11.7f));
    }

    [Theory]
    [InlineData("single-target ranged enrage with long cast; Can be interrupted or LoSed", true)]
    [InlineData("huge pointblank AoE; can be interrupted or LoSed", false)]
    [InlineData("single-target attack", false)]
    public void AWallDoesNothingAgainstOneAimedAtUs(string note, bool through)
        => Assert.Equal(through, new AutoPalace.Learning.BeastAbility { Note = note }.KillsThroughWalls);

    [Theory]
    [InlineData("out of combat only, can be LoSed, ends when pulled", true, true)]
    [InlineData("roomwide, can be LoSed", true, false)]
    [InlineData("get out", false, false)]
    public void ABlastFromSomeoneNobodyFightsIsHiddenFrom(string note, bool hide, bool pull)
    {
        var move = new BeastAbility { Warning = "pointblank", Note = note };
        Assert.Equal(hide, move.HideFrom);
        Assert.Equal(pull, move.EndsWhenPulled);
    }

    [Theory]
    [InlineData(12f, false)]   // the floor goes on meanwhile
    [InlineData(4f, true)]
    public void BehindAWallAlreadyOnlyItsLastSecondsAreWaitedOut(float left, bool stay)
        => Assert.Equal(stay, LastStandRule.StayHidden(left));

    [Theory]
    [InlineData(7, 0, true)]
    [InlineData(7, 2, false)]
    [InlineData(2, 0, false)]
    public void AnotherOfACrowdIsPulledWhenOneCantBe(int around, int failed, bool another)
        => Assert.Equal(another, LureRule.TryAnother(around, failed));

    [Theory]
    [InlineData(true, true, 1, false, true)]
    [InlineData(true, false, 1, true, true)]
    [InlineData(true, true, 0, false, false)]
    [InlineData(true, false, 3, false, false)]
    [InlineData(false, true, 1, false, false)]   // the others split pairs by floor already
    public void OneFoughtAloneIsNeverTakenWithAnother(bool tank, bool alone, int company, bool among, bool apart)
        => Assert.Equal(apart, LureRule.NeverTogether(tank, alone, company, among));

    [Theory]
    [InlineData(false, 5, 0, true, true)]
    [InlineData(false, 0, 5, true, true)]
    [InlineData(false, 0, 12, true, false)]
    [InlineData(false, 5, 0, false, false)]
    [InlineData(true, 0, 0, true, false)]
    public void MovesOffAPatrolAreCountedApart(bool late, int sleepers, int patrols, bool patrol, bool may)
        => Assert.Equal(may, LureRule.MayPullAway(late, sleepers, patrols, patrol));

    [Fact]
    public void OneFoughtAloneCountsFromFartherByTheWayOut()
        => Assert.True(LureRule.ByTheWayOut(10.5f, true) > 14.7f && LureRule.ByTheWayOut(10.5f, false) == 10.5f);

    [Theory]
    [InlineData(true, 0, true)]
    [InlineData(true, 1, false)]
    [InlineData(false, 0, false)]
    public void ADangerousOneOnTheWayOnlyInsteadOfAnother(bool closestDangerous, int company, bool may)
        => Assert.Equal(may, LureRule.DangerousInstead(closestDangerous, company));

    [Theory]
    [InlineData(1.3, false, false)]   // VBM mostly opens by then
    [InlineData(3, false, true)]
    [InlineData(3, true, false)]
    [InlineData(4, false, false)]
    public void APullVbmDoesntOpenIsOursAfterAWhile(double waited, bool casting, bool own)
        => Assert.Equal(own, LureRule.OwnShot(waited, casting));

    [Theory]
    [InlineData(12f, true, true, false)]
    [InlineData(12f, false, false, true)]   // a wall in between
    [InlineData(17f, true, false, false)]   // no reason to leave, but no spot to walk to either
    [InlineData(19f, true, false, true)]
    [InlineData(9f, false, false, false)]
    public void ARestIsTakenAwayFromMonsters(float far, bool inSight, bool leave, bool quiet)
    {
        const float notices = 10.5f;
        Assert.Equal(leave, RecoveryRule.TooNearToRest(far, notices, inSight));
        Assert.Equal(quiet, RecoveryRule.QuietToRest(far, notices, inSight));
    }

    [Theory]
    [InlineData(0.12f, true, true)]
    [InlineData(0.12f, false, false)]   // resting is enough
    [InlineData(0.7f, true, false)]
    public void APotionGoesInAgainstPoisonAfterTheFight(float hp, bool damageOverTime, bool drink)
        => Assert.Equal(drink, RecoveryRule.DrinkAgainstDamageOverTime(hp, damageOverTime));

    [Theory]
    [InlineData(1f, 3.5f, true)]
    [InlineData(6f, 3.5f, true)]
    [InlineData(6.5f, 5f, false)]   // too far
    [InlineData(3f, 2.6f, false)]   // no time left for the invulnerability
    [InlineData(-1f, 2.5f, true)]   // there already
    public void ATankStepsUpToInterrupt(float gap, float left, bool step)
        => Assert.Equal(step, InterruptRule.WorthAStep(gap, left, 6f));

    [Theory]
    [InlineData(0.73f, 1, 0.10f, false, false)] // the last monster is as good as dead
    [InlineData(0.73f, 1, 0.95f, false, true)]
    [InlineData(1.00f, 3, 3.00f, false, false)] // nothing to heal yet
    [InlineData(0.80f, 2, 1.50f, false, true)]
    [InlineData(0.80f, 1, 1.00f, false, false)]
    [InlineData(0.30f, 1, 0.10f, false, true)]  // too low to be picky
    [InlineData(0.85f, 1, 0.90f, true, true)]
    public void Bloodbath_needs_hp_to_heal_and_a_fight_to_heal_from(float hp, int onUs, float enemyHp, bool boss, bool worth)
        => Assert.Equal(worth, BloodbathRule.Worth(hp, onUs, enemyHp, boss));

    [Theory]
    [InlineData(1.0f, 2, 2.0f, false, true)]
    [InlineData(0.8f, 1, 0.9f, false, true)]
    [InlineData(1.0f, 1, 1.0f, false, false)] // one monster, nothing lost yet
    [InlineData(0.7f, 2, 0.4f, false, false)] // nearly over
    [InlineData(0.9f, 1, 0.2f, true, true)]
    public void Softening_hits_needs_a_fight_that_lasts(float hp, int onUs, float enemyHp, bool boss, bool worth)
        => Assert.Equal(worth, SoftenRule.Worth(hp, onUs, enemyHp, boss));

    [Theory]
    [InlineData(0.03f, "Deep Palace Follower", true)]
    [InlineData(0.09f, "Deep Palace Follower", false)]
    [InlineData(0.03f, "Lava Bomb", false)]
    [InlineData(0.03f, "Deep Palace Hornet", false)]
    [InlineData(0f, "Deep Palace Follower", false)] // already dead: it isn't in the way
    public void A_boss_about_to_die_comes_before_its_adds(float bossHp, string add, bool first)
        => Assert.Equal(first, BossFinish.First(bossHp, add));

    [Fact]
    public void Goes_to_the_nearest_place_with_a_clear_way()
    {
        Vector3[] beasts = [new(0, 0, 16)];
        Vector3[] places = [new(0, 0, 45), new(0, 0, 30), new(-50, 0, 0), new(0, 0, -60)];
        // Behind the monster, next to it, then two clear ones: the nearer.
        Assert.Equal(2, KeepClearRule.Pick(Vector3.Zero, beasts, places));
    }

    [Fact]
    public void Nowhere_clear_is_nowhere()
        => Assert.Equal(-1, KeepClearRule.Pick(Vector3.Zero, [new(0, 0, 16)], [new(3, 0, 50)]));

    [Theory]
    [InlineData(40f, KeepClearRule.WayClear)]
    [InlineData(12f, 11f)]  // inside the usual distance: still not past it
    [InlineData(0.5f, 0f)]
    public void A_walk_never_gets_closer_to_a_monster_it_starts_near(float far, float clearance)
        => Assert.Equal(clearance, KeepClearRule.Clearance(Vector3.Zero, new Vector3(0, 5, far)));

    [Theory]
    [InlineData(20f, 0f, false)]   // where we stand
    [InlineData(20f, -6f, true)]   // out to the usual distance
    [InlineData(8f, -7f, false)]
    [InlineData(8f, -8f, true)]    // right next to it: clearly farther will do
    [InlineData(20f, 10f, false)]
    public void A_fight_goes_on_away_from_a_monster_that_must_not_notice_us(float beast, float spot, bool good)
        => Assert.Equal(good, KeepClearRule.FightOn(Vector3.Zero, new(0, 0, spot), new(0, 0, beast)));

    [Theory]
    [InlineData(0.3f, 1f, 0.5f, false)]  // it may be about to move
    [InlineData(2f, 2.2f, 0.5f, false)]  // time for another hit
    [InlineData(1.5f, 1.4f, 0.5f, true)]
    [InlineData(0.7f, 2.2f, 1.3f, true)] // far to walk: earlier
    public void Steps_out_of_an_area_only_when_VBM_leaves_it_late(float stood, float left, float walk, bool due)
        => Assert.Equal(due, StepOutRule.Due(stood, left, walk, 1));

    [Theory]
    [InlineData(true, true, 78, 51, true)]
    [InlineData(true, true, 50, 51, false)]
    [InlineData(true, false, 50, 51, true)]
    [InlineData(false, true, 5, 51, true)]
    [InlineData(true, true, 150, int.MaxValue, false)]
    public void ATankStepsOutWhereAreasKill(bool tank, bool fighting, int floor, int from, bool ours)
        => Assert.Equal(ours, StepOutRule.Ours(tank, fighting, floor, from));

    [Theory]
    [InlineData(1f, 2f, 6f, true)]
    [InlineData(1f, 2f, 4f, true)]
    [InlineData(2.5f, 2f, 5f, false)] // no time left for the walk after it
    public void AnAreaAcrossTheWayToCoverLandsFirst(float area, float walk, float blast, bool waits)
        => Assert.Equal(waits, StepOutRule.LetItLand(area, walk, blast));

    [Fact]
    public void Between_two_areas_the_walk_out_doesnt_wait_for_us_to_stand_still()
    {
        Assert.False(StepOutRule.GotAway(0.7f));
        Assert.True(StepOutRule.Due(0.5f, 3f, 0.5f, 1, kills: true));
        Assert.False(StepOutRule.Due(0.3f, 3f, 0.5f, 1, kills: true));
        Assert.False(StepOutRule.Due(0.7f, 3f, 0.5f, 1));
        Assert.True(StepOutRule.GotAway(1.8f));
        Assert.True(StepOutRule.Due(0f, 1.4f, 0.5f, 2));
        Assert.False(StepOutRule.Due(0f, 1.4f, 0.5f, 1));
        Assert.False(StepOutRule.Due(0f, 2.5f, 0.5f, 2));
        Assert.True(StepOutRule.Due(0f, 1.4f, 0.5f, 1, unmarked: true));
        Assert.Equal(120, UnmarkedCones.Width(44293));
        Assert.Null(UnmarkedCones.Width(43326));
    }

    [Fact]
    public void The_way_out_of_a_sneeze_from_its_tip_leads_away_from_it()
    {
        var cone = DodgeSpot.Zone.Cone(Vector3.Zero, 0f, 7f, UnmarkedCones.Width(32473)!.Value, 0.5f);
        Vector3 us = new(0, 0, 7.2f);
        var spot = DodgeSpot.Among(us, [cone], [], 1f, _ => true);
        Assert.NotNull(spot);
        Assert.True(spot.Value.Z >= 7f);
        Assert.True(Vector3.Distance(us, spot.Value) < 2f);
    }

    [Fact]
    public void AQuietWayOutGoesFirstOnlyWhenTheNearestWakesSomeoneAndThereIsTime()
    {
        DodgeSpot.Sleeper[] sleepers = [new(new(16, 0, 0), 11)];
        Vector3 noisy = new(7, 0, 0), quiet = new(0, 0, 8);
        Assert.True(StepOutRule.Quieter(Vector3.Zero, quiet, noisy, sleepers, 3f, 1.3f));
        Assert.False(StepOutRule.Quieter(Vector3.Zero, quiet, noisy, sleepers, 2f, 1.3f));
        Assert.False(StepOutRule.Quieter(Vector3.Zero, quiet, quiet, sleepers, 3f, 1.3f));
        Assert.False(StepOutRule.Quieter(Vector3.Zero, noisy, noisy, sleepers, 3f, 1.3f));
        Assert.False(StepOutRule.Quieter(Vector3.Zero, quiet, null, sleepers, 3f, 1.3f));
    }

    [Theory]
    [InlineData(0, 33)]
    [InlineData(33, 81.5)]     // the pair just came
    [InlineData(100, 14.5)]
    [InlineData(196.5, 81)]    // half a second into the third
    public void Followers_come_on_a_clock(double fought, double left)
        => Assert.Equal(left, WaveClock.ToNext(fought), 3);

    [Theory]
    [InlineData(2, false, false, false, BurstMode.Hold)]
    [InlineData(10, false, false, false, BurstMode.Save)]
    [InlineData(35, true, false, false, BurstMode.Save)]   // on the way to it
    [InlineData(38, true, true, false, BurstMode.Spend)]
    [InlineData(60, false, false, false, BurstMode.Hold)]
    [InlineData(95, false, false, true, BurstMode.Spend)]  // he dies before they matter
    public void Strong_hits_wait_for_the_Followers(double fought, bool up, bool on, bool finish, BurstMode mode)
        => Assert.Equal(mode, WaveClock.Mode(fought, up, on, finish));

    [Theory]
    [InlineData(-1.9, false)] // it would be over before the Shadow Flare
    [InlineData(-0.1, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]    // Terror
    public void The_invulnerability_covers_the_Tornado_and_the_Shadow_Flare(double sinceScream, bool now)
        => Assert.Equal(now, TornadoRule.Now(sinceScream));

    [Theory]
    [InlineData(-246f, 230.5f, 205, true)]     // about 8 y behind its back
    [InlineData(-246f, 230.5f, 77, false)]     // the same spot, looking our way
    [InlineData(-237.6f, 225.7f, 85, false)]   // next to the way out
    [InlineData(-262f, 230.5f, 77, true)]      // looking, but too far off to notice
    public void Past_a_Dread_Beast_only_out_of_its_notice(float x, float z, int turn256, bool unseen)
        => Assert.Equal(unseen, KeepClearRule.Unseen(new(-235, 0, 249), new(-240.3f, 0, 218.3f), new(x, 0, z), turn256 / 256f * MathF.Tau));

    [Theory]
    [InlineData(4, true)]     // found off at every check
    [InlineData(30, false)]   // now and then
    public void Switched_off_again_and_again_is_another_plugin(int every, bool habit)
    {
        var watch = new RepeatWatch(3, TimeSpan.FromSeconds(20));
        var start = new DateTime(2026, 1, 1);
        Assert.False(watch.Again(start));
        Assert.False(watch.Again(start.AddSeconds(every)));
        Assert.Equal(habit, watch.Again(start.AddSeconds(2 * every)));
    }

    [Theory]
    [InlineData(false, 0.85f, false, 3)]
    [InlineData(true, 1f, false, 1)]
    [InlineData(true, 1f, true, 6)]     // floors 101 and 112: the only ways on passed 3 or 4
    [InlineData(true, 0.7f, true, 1)]   // a landmine on top of that could be the end
    public void More_possible_traps_only_with_nothing_else_to_do(bool deep, float hp, bool nothingElse, int spots)
        => Assert.Equal(spots, TrapRule.Bearable(deep, hp, nothingElse));

    [Theory]
    [InlineData(0.30f, 0.30f, true)]
    [InlineData(0.31f, 0.30f, false)]
    [InlineData(0.05f, 0f, false)]   // no enrage
    public void An_enrage_has_begun_at_its_hp(float hp, float enrageAt, bool begun)
        => Assert.Equal(begun, InterruptRule.KillFirst(hp, enrageAt, false));

    [Theory]
    [InlineData(1f, true, int.MaxValue)]
    [InlineData(0.8f, true, 1)]
    [InlineData(1f, false, 1)]
    public void With_another_room_refused_any_way_on_will_do(float hp, bool nothingElse, int spots)
        => Assert.Equal(spots, TrapRule.Bearable(true, hp, nothingElse, refusedBefore: true));

    [Theory]
    [InlineData(0.9, 0.05, 0.98, 4, true)]    // floor 141: Charybdis through Rampart, four on us, 8% left
    [InlineData(0.9, 0.05, 1.0, 4, true)]
    [InlineData(0, 0.5, 0.9, 1, false)]
    [InlineData(0, 0, 0.6, 1, true)]          // never measured and hurt
    public void Invulnerability_for_what_would_leave_us_nothing(double ofMax, double measured, double hp, int onUs, bool worth)
        => Assert.Equal(worth, LastStandRule.Worth(ofMax, measured, hp, onUs));

    [Theory]
    [InlineData(0.95f, 23, 240, false)]   // back long before the meteors
    [InlineData(0.55f, 286, 240, false)]
    [InlineData(0.45f, 286, 240, true)]
    [InlineData(0.55f, 286, 420, true)]   // Hallowed Ground takes longer
    [InlineData(0.14f, 445, 240, true)]
    [InlineData(1f, 5, 240, false)]
    public void Invulnerability_kept_when_it_would_not_be_back_for_the_last_phase(float bossHp, double seconds, double recast, bool kept)
        => Assert.Equal(kept, LastPhaseRule.KeepInvuln(LastPhaseRule.SecondsTo(bossHp, seconds, 0.15f), recast));

    [Theory]
    [InlineData(5f, 0.3f, false)]   // time for a heal
    [InlineData(1.4f, 0.3f, true)]
    [InlineData(1.4f, 0.95f, false)]
    public void Meteor_braced_for_at_the_end_of_its_cast(float left, float hp, bool braces)
        => Assert.Equal(braces, LastPhaseRule.Braces(left, hp));

    [Theory]
    [InlineData(3, false, 0.86f, 0.9f, true)]
    [InlineData(1, false, 0.86f, 0.9f, false)]   // the only one: not on the first wave
    [InlineData(1, false, 0.38f, 0.9f, true)]
    [InlineData(1, false, 0.62f, 0.4f, true)]
    [InlineData(1, true, 0.62f, 0.9f, true)]     // the second of two
    [InlineData(0, true, 0.38f, 0.9f, false)]
    public void The_only_resolution_waits_for_the_last_corses(int held, bool usedOne, float bossHp, float hp, bool now)
        => Assert.Equal(now, ResolutionRule.OnTheWave(held, usedOne, bossHp, hp));

    [Theory]
    [InlineData(4.7f, null, false, false)]   // time to fight on, or to stun it
    [InlineData(2.3f, null, false, false)]
    [InlineData(1.9f, null, false, true)]    // a skill queued now would still go off
    [InlineData(0.7f, null, false, true)]
    [InlineData(null, 0.4f, false, true)]    // landed, the debuff not showing yet
    [InlineData(null, 1.5f, false, false)]   // it never came
    [InlineData(null, 2.5f, true, true)]
    [InlineData(null, null, true, true)]
    [InlineData(null, null, false, false)]
    public void Stands_still_from_just_before_it_lands_until_the_debuff_is_gone(float? castLeft, float? sinceHeld, bool debuffed, bool still)
        => Assert.Equal(still, PyreticRule.StandStill(castLeft, sinceHeld, debuffed));

    [Theory]
    [InlineData(0.9f, false, 0.1f, true)]
    [InlineData(0.9f, true, 0.1f, false)]  // the stun first
    [InlineData(0.9f, true, 2f, true)]     // it never went out
    [InlineData(0.05f, false, 0.1f, false)] // dead before it lands
    public void Behind_a_wall_when_nothing_else_stops_the_cast(float casterHp, bool stunReady, float castFor, bool hides)
        => Assert.Equal(hides, PyreticRule.WorthHiding(casterHp, stunReady, castFor));

    [Theory]
    [InlineData(4.7f, 22.8f)]
    [InlineData(2f, 6.6f)]
    [InlineData(0.8f, 0f)]
    public void The_wall_is_reached_before_the_last_moment_to_stop(float left, float walk)
        => Assert.Equal(walk, PyreticRule.WalkBehindWall(left, 6f), 1);

    [Theory]
    [InlineData(0.7f, 0f, false, false)]
    [InlineData(0.3f, 0f, false, true)]
    [InlineData(0f, 0f, false, true)]
    [InlineData(null, 0.1f, false, true)]
    [InlineData(null, 0.6f, true, true)]
    public void Out_of_an_area_first_while_the_cast_lasts(float? castLeft, float? sinceDue, bool debuffed, bool still)
        => Assert.Equal(still, PyreticRule.StandStill(castLeft, sinceDue, debuffed, leavingArea: true));

    [Theory]
    [InlineData(false, 43326u, 0f, true)]
    [InlineData(false, 0u, 2.6f, true)]      // between two blows
    [InlineData(false, 44293u, 1.4f, false)] // Bellows itself: behind it
    [InlineData(false, 0u, 6f, false)]
    [InlineData(false, 43322u, 1f, false)]
    [InlineData(true, 43326u, 0f, false)]    // there already
    public void Ranged_jobs_come_in_for_the_blows_before_Bellows(bool melee, uint casting, float sinceBlow, bool comes)
        => Assert.Equal(comes, BlowsRule.ComeIn(melee, casting, sinceBlow));

    [Theory]
    [InlineData(0.4f, false, true, null)]
    [InlineData(0.24f, false, true, true)]
    [InlineData(0.14f, true, true, false)]
    [InlineData(0.24f, false, false, null)]
    public void Burst_waits_for_meteors_that_repeat(float bossHp, bool begun, bool repeats, bool? held)
        => Assert.Equal(held, LastPhaseRule.HoldBurst(new("Ecliptic Meteor", 0.15f, repeats), bossHp, begun));

    // The fourth tornado of the recorded Gudanna fights: boss at (-20, 0) from the middle, tornado at (-22, 1).
    [Theory]
    [InlineData(-22f, 7f)]
    [InlineData(-22f, -6f)]
    public void Out_from_between_wall_and_tornado(float x, float z)
    {
        Vector2 tornado = new(-22, 1);
        var open = OpenSideRule.Spot(new(x, z), new(-20, 0), 11.6f, Vector2.Zero, [tornado]);
        Assert.NotNull(open);
        Assert.True(open.Value.X > -14);
        Assert.True(Vector2.Distance(open.Value, tornado) >= OpenSideRule.Reach);
        for (var i = 0; i <= 10; i++)
            Assert.True(Vector2.Distance(Vector2.Lerp(new(x, z), open.Value, i / 10f), tornado) >= 5.5f);
    }

    [Theory]
    [InlineData(-5f, 0f, -20f, 0f)]   // on the open side already
    [InlineData(-5f, -19f, 0f, -9f)]  // the boss away from the wall
    public void No_walk_when_not_shut_in(float x, float z, float bossX, float bossZ)
        => Assert.Null(OpenSideRule.Spot(new(x, z), new(bossX, bossZ), 11.6f, Vector2.Zero, [new(-22, 1)]));

    [Theory]
    [InlineData(0, 0, 1, 3)]
    [InlineData(34.5, 2.45, 0.57, 3)]  // Orthos 1-10: two deaths over dozens of floors
    [InlineData(14.9, 5.8, 0.27, 0)]   // Orthos 41-50: more than one floor in three
    [InlineData(5, 1, 0.6, 2)]
    [InlineData(30, 0, 0.4, 2)]
    public void Tank_packs_by_the_share_of_floors_lost(double floors, double deaths, double low, int pull)
        => Assert.Equal(pull, AutoPalace.Learning.PackRule.Pull(floors, deaths, low));

    [Theory]
    [InlineData(0.054, 2)]  // Palace 141-150, one at a time 0.018
    [InlineData(0.014, 3)]  // Palace 131-140
    public void Deep_packs_stay_careful_where_others_lose_theirs(double others, int pull)
        => Assert.Equal(pull, AutoPalace.Learning.PackRule.Pull(27, 0.5, 0.63, others));

    [Theory]
    [InlineData(3, true, 2)]
    [InlineData(0, true, 0)]
    [InlineData(3, false, 3)]
    public void Packs_are_never_full_where_one_monster_is_hard(int pull, bool hard, int expected)
        => Assert.Equal(expected, AutoPalace.Learning.PackRule.WhereOneIsHard(pull, hard));

    [Theory]
    [InlineData(70, 71, false, false)]
    [InlineData(71, 71, false, true)]
    [InlineData(71, 71, true, false)]
    [InlineData(171, int.MaxValue, false, false)] // Palace, Orthos
    public void A_tank_fights_alone_from_a_floor_on(int floor, int from, bool anointed, bool alone)
        => Assert.Equal(alone, AutoPalace.Learning.PackRule.Alone(floor, from, anointed));

    [Theory]
    [InlineData(3, 0, 0, 0)]     // a set never seen after one where packs went badly
    [InlineData(2, 1, 0, 0)]     // one floor of its own says little
    [InlineData(3, 0, 3, 3)]
    [InlineData(2, 1, 3, 2)]     // it can only be more careful
    [InlineData(3, 10, 0, 3)]    // its own floors, or everyone's, decide
    public void AnUnknownSetTakesNoMoreThanTheOneBefore(int pull, double floors, int before, int expected)
        => Assert.Equal(expected, AutoPalace.Learning.PackRule.AfterSetBefore(pull, floors, before));

    // The room on floor 13 a lamia queen kept closed for a quarter of an hour, at two of the spots she stood on.
    [Theory]
    [InlineData(200, false)]  // looking at the way
    [InlineData(60, false)]   // sideways
    [InlineData(0, true)]     // her back to it
    public void Round_a_Dread_Beast_only_behind_its_back(int degrees, bool unseen)
        => Assert.Equal(unseen, KeepClearRule.UnseenAlong([new(262, 0, -298), new(240, 0, -299), new(222, 0, -296)], 0, new(241, 0, -290), degrees * MathF.PI / 180f));

    [Theory]
    [InlineData(1, 0.05f, 40, 0.41f, false, true)]   // two seconds left in it
    [InlineData(1, 0.5f, 20, 0.41f, false, false)]
    [InlineData(2, 0.05f, 40, 0.41f, false, false)]  // another one on us
    [InlineData(1, 0.05f, 40, 0.2f, false, false)]   // too low to wait
    [InlineData(1, 0.01f, 90, 0.41f, true, false)]   // a boss
    [InlineData(1, 1f, 5, 0.41f, false, false)]
    public void No_Steel_for_a_fight_that_is_over(int onUs, float share, double fought, float hp, bool boss, bool kept)
        => Assert.Equal(kept, FightEnd.KeepsSteel(onUs, share, fought, hp, boss));

    [Fact]
    public void The_nearest_sleeper_that_can_be_pulled_off_the_way_out_goes_first()
    {
        Assert.Equal(2, KeepClearRule.PullFirst([(20f, true), (9f, false), (15f, true)]));
        Assert.Equal(-1, KeepClearRule.PullFirst([(9f, false)]));
        Assert.Equal(-1, KeepClearRule.PullFirst([]));
    }

    [Fact]
    public void Watching_a_Dread_Beast_is_done_out_of_its_notice_and_within_what_stops_us()
    {
        foreach (var open in new[] { true, false })
            Assert.InRange(KeepClearRule.WatchFrom(open), KeepClearRule.Noticed, KeepClearRule.TurnAt - 2f);
        Assert.True(KeepClearRule.WatchFrom(true) > KeepClearRule.WatchFrom(false));
    }

    [Theory]
    [InlineData(200f, -296f, true)]
    [InlineData(292f, -296f, false)]  // our side
    [InlineData(230f, -296f, false)]  // next to it
    public void The_far_side_of_a_Dread_Beast(float x, float z, bool beyond)
        => Assert.Equal(beyond, KeepClearRule.Beyond(new(262, 0, -298), new(x, 0, z), new(241, 0, -290)));

    [Fact]
    public void Shared_trap_spots_only_add_what_is_not_known()
        => Assert.Equal([new(10, 1, 10), new(30, 0, 5)], TrapMap.Fill([new(10, 1, 10)], [new(10.4f, 10.2f), new(30, 5)], 0f));

    [Fact]
    public void Trap_spots_are_there_for_both_dungeons()
    {
        Assert.NotEmpty(TrapMap.Of(561));
        Assert.NotEmpty(TrapMap.Of(1099));
        Assert.Empty(TrapMap.Of(1));
    }

    [Fact]
    public void Too_close_already_only_leads_away()
    {
        Vector3[] beasts = [new(0, 0, 8)];
        Assert.Equal(1, KeepClearRule.Pick(Vector3.Zero, beasts, [new(0, 0, 60), new(0, 0, -40)]));
    }

    [Theory]
    [InlineData("pointblank", "untelegraphed pointblank AoE, followed by untelegraphed huge donut AoE - get out, then get in", true, false)]
    [InlineData("donut", "untelegraphed huge donut AoE, followed by untelegraphed pointblank AoE - get in, then get out", false, true)]
    [InlineData("pointblank", "pointblank AoE with late telegraph", false, false)]
    [InlineData("donut", "donut AoE with late telegraph - get in; followed by arc or conal AoEs", false, false)]
    public void A_blast_and_donut_pair_is_told_from_its_note(string warning, string note, bool thenDonut, bool thenBlast)
    {
        var move = new AutoPalace.Learning.BeastAbility { Warning = warning, Note = note };
        Assert.Equal((thenDonut, thenBlast), (move.ThenDonut, move.ThenBlast));
    }

    [Theory]
    [InlineData("telegraphed circle AoE, followed by an untelegraphed, larger circle AoE on the same location - get far away from the telegraph!", true)]
    [InlineData("large circle AoE with late telegraph", false)]
    [InlineData("pointblank AoE; followed by an instant donut AoE", false)]
    public void AWiderCircleOnTheSameSpot(string note, bool wider)
        => Assert.Equal(wider, new BeastAbility { Warning = "pointblank", Note = note }.ThenWider);

    [Theory]
    [InlineData("telegraphed conal AoE in front, followed by an untelegraphed conal AoE behind", true)]
    [InlineData("telegraphed large frontal 180 degree AoE, immediately followed by an untelegraphed large backward 180 degree AoE - get behind, then quickly in front", true)]
    [InlineData("short line AoE with late telegraph on random player, followed by an untelegraphed backward conal", false)]
    [InlineData("telegraphed conal AoE in front - get behind", false)]
    public void A_front_cone_with_one_behind_right_after(string note, bool behind)
        => Assert.Equal(behind, new BeastAbility { Warning = "directional", Note = note }.ThenBehind);

    [Fact]
    public void The_cone_behind_leaves_the_flanks_and_the_front()
    {
        // The caster faces +z, the second cone goes to -z: 90 degrees wide, 10 y long.
        var behind = DodgeSpot.Zone.Cone(default, MathF.PI, 10, 90, 1f);
        Assert.False(behind.Safe(new(0, 0, -1)));
        Assert.False(behind.Safe(new(2, 0, -8)));
        Assert.True(behind.Safe(new(3, 0, 0)));
        Assert.True(behind.Safe(new(0, 0, 3)));
        Assert.True(behind.Safe(new(0, 0, -13)));
    }

    [Fact]
    public void Between_a_blast_and_a_ring_there_is_a_spot_out_of_both()
    {
        // The Spite's ring leaves 10 y around it, the Worm next to it blasts 10 y: only the far side of the Spite is safe.
        DodgeSpot.Zone[] zones = [new(new(0, 0, 0), 9.5f, StayIn: true), new(new(4, 0, 0), 10.5f, StayIn: false)];
        var spot = DodgeSpot.Among(new(3, 0, 1), zones, [], 1f, _ => true);
        Assert.NotNull(spot);
        Assert.All(zones, z => Assert.True(z.Safe(spot.Value)));
        Assert.True(spot.Value.X < -5f);
    }

    [Theory]
    [InlineData(true, "Tank", true)]
    [InlineData(true, "Melee", true)]
    [InlineData(true, "Healer", false)]
    [InlineData(false, "Tank", false)]
    [InlineData(false, "Melee", false)]
    public void In_reach_of_a_boss_only_when_its_adds_enrage(bool addsEnrage, string role, bool stays)
        => Assert.Equal(stays, BossRule.StaysInReach(addsEnrage, role));

    [Theory]
    [InlineData(21u, true)]
    [InlineData(31u, true)]
    [InlineData(41u, true)]
    [InlineData(24u, false)] // White Mage: VBM doesn't read its option
    [InlineData(28u, false)]
    public void Only_jobs_VBM_can_hold_keep_their_burst_for_adds(uint job, bool keeps)
        => Assert.Equal(keeps, BossRule.KeepsBurstForAdds(job));

    [Theory]
    [InlineData(0, 0f, true)]
    [InlineData(0, 10.5f, true)]    // the fourth wave of a Paladin
    [InlineData(0, 14.5f, false)]   // the fifth: the sixth gets it whole
    [InlineData(1.5, 11f, false)]
    [InlineData(40, 0f, false)]     // ready again long after they fell
    public void The_burst_waits_for_the_next_adds_when_its_late(double fallen, float readyIn, bool now)
        => Assert.Equal(now, BossRule.BurstInTime(fallen, readyIn));

    [Theory]
    [InlineData(1.2f, 2, true)]
    [InlineData(1.2f, 0, false)]
    [InlineData(6f, 3, false)]
    public void Braced_for_the_adds_just_before_the_boss_lands(float left, int adds, bool braces)
    {
        Assert.Equal(braces, BossRule.Brace(left, adds));
        Assert.False(BossRule.Brace(null, adds));
    }

    [Theory]
    [InlineData(true, false, true, true)]   // Rage with knockbacks disabled
    [InlineData(true, true, false, true)]
    [InlineData(true, false, false, false)]
    [InlineData(false, false, true, false)] // Lust and Resolution don't need them
    public void The_form_for_kills_is_left_where_it_kills_nothing(bool forKills, bool boss, bool noKnockback, bool useless)
        => Assert.Equal(useless, TransformationRule.Useless(forKills, boss, noKnockback));

    [Theory]
    [InlineData(1, null, true)]    // never asked for
    [InlineData(-1, null, true)]   // the count can fall after the form shows
    [InlineData(1, 1, false)]      // ours
    [InlineData(1, 300, true)]     // ours was another one, minutes ago
    [InlineData(20, null, false)]  // thrown away long before
    public void Knows_a_transformation_it_didnt_start(int leftBagBefore, int? askedBefore, bool notOurs)
    {
        var now = new System.DateTime(2026, 1, 1, 12, 0, 0);
        System.DateTime? asked = askedBefore is { } s ? now.AddSeconds(-s) : null;
        Assert.Equal(notOurs, TransformationRule.NotOurs(now.AddSeconds(-leftBagBefore), now, asked));
    }

    [Theory]
    [InlineData(true, true, 0.1, 8, true)]
    [InlineData(true, true, 6, 8, false)]
    [InlineData(true, true, 0.1, 2, false)] // a potion makes up for two
    [InlineData(true, false, 0.1, 3, false)]
    [InlineData(false, true, 0.1, 8, false)]
    public void The_form_for_kills_gets_to_hit_a_pack(bool forKills, bool inCombat, double seconds, int onUs, bool stays)
        => Assert.Equal(stays, TransformationRule.TooSoonToLeave(forKills, inCombat, seconds, onUs));

    [Theory]
    [InlineData(true, true, 0.25f)]
    [InlineData(true, false, 0.4f)] // the fight is over: time to heal
    [InlineData(false, true, 0.4f)]
    public void The_form_for_kills_stays_longer_in_a_fight(bool forKills, bool inCombat, float under)
        => Assert.Equal(under, TransformationRule.LeaveUnder(forKills, inCombat));

    [Theory]
    [InlineData(32380u, 3f, 14f)] // thrown 11 y further off
    [InlineData(6372u, 12f, 2f)]  // drawn in, up to its edge
    [InlineData(6372u, 1f, 1f)]   // there already
    public void Knows_where_a_throw_ends(uint action, float from, float to)
        => Assert.Equal(to, ThrowRule.Ends(action, new(from, 0, 0), default, 2f)!.Value.X, 3);

    [Fact]
    public void An_attack_that_throws_nobody() => Assert.Null(ThrowRule.Ends(1, new(3, 0, 0), default, 2f));

    [Fact]
    public void Cards_of_the_sibling_plugins_stack_up()
    {
        var cards = new System.Collections.Generic.Dictionary<string, long[]> { ["A"] = [100, 1000], ["B"] = [90, 1000], ["C"] = [80, 500], ["D"] = [100, 1000] };
        Assert.Equal(0, AutoPalace.Windows.CardStack.Below(cards, "A", 1000, 10));
        Assert.Equal(210, AutoPalace.Windows.CardStack.Below(cards, "D", 1000, 10)); // C's is gone
    }

    [Theory]
    [InlineData(true, false, true, false, 3, 14f, false, RendRule.Leap.Now)]
    [InlineData(true, false, true, false, 3, 10f, false, RendRule.Leap.Vbm)]  // the free cleaves would run out
    [InlineData(true, false, true, false, 0, 0f, true, RendRule.Leap.Vbm)]    // rooted under an attack
    [InlineData(true, false, false, false, 0, 0f, false, RendRule.Leap.Vbm)]  // no leap from afar
    [InlineData(true, false, false, true, 0, 0f, false, RendRule.Leap.Never)] // a trap on the way
    [InlineData(false, true, true, true, 0, 0f, true, RendRule.Leap.Now)]     // Ruination neither leaps nor roots
    [InlineData(false, false, true, false, 0, 0f, false, RendRule.Leap.Vbm)]
    public void Primal_Rend_goes_early_but_never_over_a_trap(bool rend, bool ruination, bool melee, bool trap, int cleaves, float left, bool hit, RendRule.Leap leap)
        => Assert.Equal(leap, RendRule.Choose(rend, ruination, melee, trap, cleaves, left, hit));

    [Theory]
    [InlineData(2.7f, 1.5f, true)]  // the Claw and Tail that killed us
    [InlineData(4.7f, 0.5f, false)] // time to walk out of it afterwards
    [InlineData(0f, 0.5f, false)]
    public void An_area_that_lands_while_we_must_stand_still(float otherLeft, float castLeft, bool meanwhile)
        => Assert.Equal(meanwhile, PyreticRule.LandsMeanwhile(otherLeft, castLeft));

    [Theory]
    [InlineData(7f, 2f, true)]
    [InlineData(9f, 2f, false)]
    public void A_splash_wakes_who_sleeps_next_to_the_target(float away, float hitbox, bool wakes)
        => Assert.Equal(wakes, SplashRule.Wakes(default, new(away, 3, 0), hitbox));

    [Theory]
    [InlineData("xan.MCH", false, "Manual")]
    [InlineData("xan.BRD", false, "Manual")]
    [InlineData("xan.GNB", false, "Auto")]    // a tank's pulls stay as they are
    [InlineData("xan.GNB", true, "Manual")]
    [InlineData("xan.HealerAI", true, null)]  // no such track
    public void Skills_go_at_our_own_target(string module, bool tanks, string? option)
    {
        var tracks = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject { ["Track"] = "AOE", ["Option"] = "AOE" });
        if (module == "xan.GNB") tracks.Add(new System.Text.Json.Nodes.JsonObject { ["Track"] = "Targeting", ["Option"] = "Auto" });
        AutoPalace.Ipc.TargetingTrack.OurTargetOnly(new System.Text.Json.Nodes.JsonObject { ["BossMod.Autorotation." + module] = tracks }, tanks);
        Assert.Equal(option, tracks.SingleOrDefault(t => (string?)t!["Track"] == "Targeting")?["Option"]?.GetValue<string>());
    }
    [Fact]
    public void Out_of_sight_in_reach_is_walked_round_after_standing_there()
    {
        var rule = new UnseenRule();
        var start = new DateTime(2026, 12, 29);
        Assert.False(rule.Due(1, new(0, 0), true, start));
        Assert.False(rule.Due(1, new(0.5f, 0), true, start.AddSeconds(1)));
        Assert.True(rule.Due(1, new(0.5f, 0), true, start.AddSeconds(2.1)));
        // Moving, or back in sight: the wait starts over.
        Assert.False(rule.Due(1, new(0, 0), true, start.AddSeconds(3)));
        Assert.False(rule.Due(1, new(3, 0), true, start.AddSeconds(6)));
        rule.Seen();
        Assert.False(rule.Due(1, new(3, 0), true, start.AddSeconds(9)));
    }

    [Fact]
    public void Four_walks_to_an_unseen_monster_at_most()
    {
        var rule = new UnseenRule();
        var at = new DateTime(2026, 12, 29);
        var walks = 0;
        for (var i = 0; i < 100; i++) if (rule.Due(1, default, true, at.AddSeconds(i))) walks++;
        Assert.Equal(4, walks);
    }
}
