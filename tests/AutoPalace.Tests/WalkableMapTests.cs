using System;
using System.Linq;
using System.Numerics;
using AutoPalace.Ipc;
using Xunit;
using Door = AutoPalace.Ipc.WalkableMap.Door;

namespace AutoPalace.Tests;

public class WalkableMapTests
{
    /// <summary>Floor heights from rows of characters: a digit is ground at that height, anything else none.</summary>
    private static WalkableMap? Map(Vector3 start, params string[] rows)
    {
        var size = rows.Length;
        var floors = rows.SelectMany(r => r.Select(c => char.IsDigit(c) ? c - '0' : float.NaN)).ToArray();
        return WalkableMap.Around(floors, size, new Vector2(100, -50), 0.5f, start);
    }

    [Fact]
    public void Keeps_the_ground_on_our_side_of_a_wall()
    {
        var map = Map(new(100.2f, 0, -49.8f), "00#00", "00#00", "00#00", "#####", "00000")!;
        Assert.Equal((2, 3), (map.Width, map.Height));
        Assert.Equal(new Vector3(100, 0, -50), map.Min);
        Assert.Equal(new Vector3(101, 0, -48.5f), map.Max);
    }

    [Fact]
    public void Climbs_steps_and_not_ledges()
    {
        var map = Map(new(100.2f, 0, -49.8f), "01239", "#####", "#####", "#####", "#####")!;
        Assert.Equal(4, map.Width);
        Assert.Equal(3f, map.Max.Y);
    }

    [Fact]
    public void No_ground_where_we_stand_gives_no_map()
        => Assert.Null(Map(new(100.2f, 20, -49.8f), "00000", "00000", "00000", "00000", "00000"));

    [Fact]
    public void Holds_a_spot_right_against_the_edge()
    {
        var map = Map(new(100.2f, 0, -49.8f), "00###", "00###", "#####", "#####", "#####")!;
        Assert.True(map.Holds(new(101.4f, 0, -49.8f)));
        Assert.False(map.Holds(new(104, 0, -49.8f)));
        Assert.False(map.Holds(new(100.2f, 30, -49.8f)));
    }

    /// <summary>Two rooms west and east with a door between them at x 110, cut by <paramref name="cut"/> cells, and ground beyond a wall to the south.</summary>
    private static WalkableMap? TwoRooms(int cut, bool eastRoom = true)
    {
        const int size = 40;
        var floors = new float[size * size];
        for (var at = 0; at < floors.Length; at++)
        {
            var (x, z) = (at % size, at / size);
            var room = z is >= 4 and < 16 && (x is >= 2 and < 38);
            var gate = x >= 20 - cut / 2 && x < 20 + (cut + 1) / 2;
            floors[at] = room && !gate && (eastRoom || x < 20) || z >= 20 ? 0 : float.NaN;
        }
        return WalkableMap.Rooms([floors], size, new Vector2(100, -50), 0.5f, [new(new Vector2(110, -45), 0.5f, true)]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Rooms_on_both_sides_of_a_door_are_one_map(int cut)
    {
        var map = TwoRooms(cut)!;
        Assert.Equal((36, 12), (map.Width, map.Height));   // the ground beyond the wall stays out
        Assert.True(map[18, 5]);
    }

    /// <summary>Two rooms 2.5 y apart, joined by an opening of nine cells: the ground of both runs along the whole wall.</summary>
    private static (WalkableMap Map, Door Door) ThinFrame()
    {
        const int size = 60;
        var floors = Enumerable.Range(0, size * size).Select(at => (at % size, at / size) is var (x, z)
            && x is >= 5 and < 55 && z is >= 10 and < 50 && (x is < 28 or >= 33 || z is >= 26 and <= 34) ? 0f : float.NaN).ToArray();
        var door = new Door(new Vector2(15.25f, 15.25f), 0.5f, true);
        return (WalkableMap.Rooms([floors], size, Vector2.Zero, 0.5f, [door])!, door);
    }

    [Theory]
    [InlineData(0.39f)]
    [InlineData(1.21f)]
    [InlineData(2f)]
    [InlineData(2.2f)]
    [InlineData(2.74f)] // floors 81 to 110 of the Palace
    public void Rooms_join_across_the_deepest_doors(float depth)
    {
        const int size = 60;
        // The ground stops half a yalm before the wall that closes the door, on both sides.
        var floors = Enumerable.Range(0, size * size).Select(at => (at % size, at / size) is var (x, z)
            && x is >= 5 and < 55 && z is >= 10 and < 50 && MathF.Abs((x + 0.5f) * 0.5f - 15f) > depth + 0.5f ? 0f : float.NaN).ToArray();
        var map = WalkableMap.Rooms([floors], size, Vector2.Zero, 0.5f, [new Door(new Vector2(15f, 15f), depth, true)]);
        Assert.Equal(50, map?.Width);
    }

    [Fact]
    public void The_frame_of_a_door_stays_a_wall()
    {
        var (map, _) = ThinFrame();
        Assert.True(map[25, 20]);
        Assert.False(map[25, 9]);    // 5.5 y beside the middle of the door
        Assert.False(map[25, 31]);
    }

    [Fact]
    public void Only_our_old_maps_with_open_frames_are_drawn_again()
    {
        var (map, door) = ThinFrame();
        var same = map.ToBitmap();
        Assert.False(map.MendsDoorsOf(same, [door]));
        var row = (map.Width + 31) / 32 * 4;
        var old = (byte[])same.Clone();
        for (var z = 5; z < 15; z++) old[62 + z * row + 25 / 8] &= 0b10111111;
        Assert.True(map.MendsDoorsOf(old, [door]));
        for (var x = 0; x < map.Width; x++) old[62 + x / 8] |= (byte)(0x80 >> x % 8);   // another's: half a yalm less along a wall
        Assert.False(map.MendsDoorsOf(old, [door]));
        Assert.False(map.MendsDoorsOf(new byte[100], [door]));
    }

    [Fact]
    public void A_room_that_cannot_be_joined_gives_no_map() => Assert.Null(TwoRooms(18));

    [Fact]
    public void Ground_under_a_room_does_not_hide_it()
    {
        const int size = 40;
        // The far half of the east room, seen from our level, shows the ground 6 y below it; seen from above, its own floor.
        float[] Seen(float farHalf) => Enumerable.Range(0, size * size)
            .Select(at => at / size is < 4 or >= 16 || at % size is < 2 or >= 38 or 20 ? float.NaN : at % size >= 28 ? farHalf : 0f).ToArray();
        Door[] door = [new(new Vector2(110.25f, -45), 0.5f, true)];
        Assert.Equal(26, WalkableMap.Rooms([Seen(-6)], size, new Vector2(100, -50), 0.5f, door)!.Width);
        Assert.Equal(36, WalkableMap.Rooms([Seen(-6), Seen(0.5f)], size, new Vector2(100, -50), 0.5f, door)!.Width);
    }

    [Fact]
    public void No_doors_known_gives_no_map() => Assert.Null(WalkableMap.Rooms([new float[4]], 2, default, 0.5f, []));

    [Fact]
    public void Written_as_a_one_bit_picture_with_walls_set()
    {
        var file = Map(new(100.2f, 0, -49.8f), "000##", "0#0##", "000##", "#####", "#####")!.ToBitmap();
        Assert.Equal(62 + 3 * 4, file.Length);
        Assert.Equal("BM", $"{(char)file[0]}{(char)file[1]}");
        Assert.Equal(3, BitConverter.ToInt32(file, 18));
        Assert.Equal(-3, BitConverter.ToInt32(file, 22));
        Assert.Equal(2048, BitConverter.ToInt32(file, 38));
        // Three open cells are three cleared bits from the left; the wall in the middle stays set.
        Assert.Equal([0b00011111, 0b01011111, 0b00011111], new[] { file[62], file[66], file[70] });
    }
}
