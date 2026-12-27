using System.IO.Compression;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class FightRecordingTests
{
    private static BinaryReader Open(byte[] file)
    {
        Assert.Equal("DDF"u8.ToArray(), file[..3]);
        Assert.Equal(FightRecording.Format, file[3]);
        var plain = new MemoryStream();
        using (var brotli = new BrotliStream(new MemoryStream(file, 4, file.Length - 4), CompressionMode.Decompress)) brotli.CopyTo(plain);
        plain.Position = 0;
        return new BinaryReader(plain);
    }

    private static (int Kind, int Tenths, int Who) Header(BinaryReader r) => (r.ReadByte(), r.Read7BitEncodedInt(), r.Read7BitEncodedInt());

    [Fact]
    public void Events_come_back_with_the_time_since_the_one_before()
    {
        using var rec = new FightRecording(1100, 98765);
        rec.Move(1.0, 0, -300.04f, 299.96f, MathF.PI);
        rec.CastStart(3.5, 7, 31234, 4.7f, -MathF.PI / 2, 1f, -2f);
        using var r = Open(rec.Finish(10, died: true));

        Assert.Equal(1100, r.Read7BitEncodedInt64());
        Assert.Equal(98765, r.Read7BitEncodedInt64());
        Assert.Equal((2, 10, 0), Header(r));
        Assert.Equal((-3000, 3000, 128), (r.ReadInt16(), r.ReadInt16(), r.ReadByte()));
        Assert.Equal((3, 25, 7), Header(r));
        Assert.Equal((31234L, 47, 192), (r.Read7BitEncodedInt64(), r.Read7BitEncodedInt(), r.ReadByte()));
        Assert.Equal((10, -20), (r.ReadInt16(), r.ReadInt16()));
        Assert.Equal((11, 65, 0), Header(r));
        Assert.True(r.ReadBoolean());
        Assert.Equal(r.BaseStream.Length, r.BaseStream.Position);
    }

    [Fact]
    public void Hits_and_what_we_use_come_back()
    {
        using var rec = new FightRecording(1, 1);
        rec.Hit(2, 3, 31234, 70_000);
        rec.Act(2.5, 1, 7548);
        using var r = Open(rec.Finish(3, died: false));
        r.Read7BitEncodedInt64();
        r.Read7BitEncodedInt64();
        Assert.Equal((12, 20, 3), Header(r));
        Assert.Equal((31234L, 70_000L), (r.Read7BitEncodedInt64(), r.Read7BitEncodedInt64()));
        Assert.Equal((13, 5, 0), Header(r));
        Assert.Equal((1, 7548L), (r.ReadByte(), r.Read7BitEncodedInt64()));
        Assert.Equal((11, 5, 0), Header(r));
    }

    [Fact]
    public void A_choice_and_what_it_was_taken_on_come_back()
    {
        var state = new DecisionState
        {
            Level = 70, Weapon = 40, Armor = 41, InstantPotions = 200, RegenPotions = 20, PotionIn = 12, SetSeconds = 1800, Passage = 11,
            Flags = StateFlags.Rampart | StateFlags.HeadingOut, Pomanders = DecisionState.Pack([0, 3, 0, 1]), Stones = (1, 0, 3),
        };
        using var rec = new FightRecording(1, 1);
        rec.State(1, state);
        rec.Choice(1, ChoiceTopic.Pull, 4);
        using var r = Open(rec.Finish(1, died: false));
        r.Read7BitEncodedInt64();
        r.Read7BitEncodedInt64();
        Assert.Equal((14, 10, 0), Header(r));
        Assert.Equal([70, 40, 41, 200, 20, 12, 1800, 11], Enumerable.Range(0, 8).Select(_ => r.Read7BitEncodedInt()).ToArray());
        Assert.Equal((17, 0b01_00_11_00L), (r.ReadByte(), r.Read7BitEncodedInt64()));
        Assert.Equal([1, 0, 3], r.ReadBytes(3));
        Assert.Equal((15, 0, 0), Header(r));
        Assert.Equal((1, 4), (r.ReadByte(), r.Read7BitEncodedInt()));
        Assert.Equal((11, 0, 0), Header(r));
    }

    [Fact]
    public void The_clocks_alone_are_no_new_state()
    {
        var state = new DecisionState { InstantPotions = 5, PotionIn = 60, SetSeconds = 100 };
        Assert.True(state.SameAs(state with { PotionIn = 0, SetSeconds = 200 }));
        Assert.False(state.SameAs(state with { InstantPotions = 4 }));
    }

    [Fact]
    public void Every_kind_of_pomander_fits()
    {
        var all = new int[AutoPalace.Game.PalaceSnapshot.ItemKinds];
        Array.Fill(all, 9);
        Assert.Equal((1ul << (2 * all.Length)) - 1, DecisionState.Pack(all));
    }

    [Theory]
    [InlineData(3, 500, 0, 0, 500u)]
    [InlineData(5, 500, 0, 0, 500u)]
    [InlineData(3, 500, 1, 0x40, 66_036u)]
    [InlineData(3, 500, 1, 0, 500u)]
    [InlineData(4, 500, 0, 0, 0u)] // a heal
    [InlineData(3, 500, 0, 0x80, 0u)] // given back to the attacker
    [InlineData(3, 500, 1, 0xC0, 0u)]
    public void Damage_past_two_bytes_counts_whole(byte type, ushort value, byte high, byte flags, uint damage)
        => Assert.Equal(damage, AutoPalace.Game.ActionDamage.Of(type, value, high, flags));

    [Fact]
    public void A_monsters_status_carries_its_number()
    {
        using var rec = new FightRecording(1, 1);
        rec.StatusOn(1, 2, 5f, who: 7);
        using var r = Open(rec.Finish(2, died: false));
        r.Read7BitEncodedInt64();
        r.Read7BitEncodedInt64();
        Assert.Equal((6, 10, 7), Header(r));
        Assert.Equal((2, 50), (r.Read7BitEncodedInt64(), r.Read7BitEncodedInt()));
    }

    [Fact]
    public void A_clock_going_back_never_gives_a_negative_time()
    {
        using var rec = new FightRecording(1, 1);
        rec.Dead(5, 1);
        rec.Dead(4, 2);
        using var r = Open(rec.Finish(4, died: false));
        r.Read7BitEncodedInt64();
        r.Read7BitEncodedInt64();
        Assert.Equal((8, 50, 1), Header(r));
        Assert.Equal((8, 0, 2), Header(r));
    }

    [Fact]
    public void Past_the_limit_only_the_end_is_written()
    {
        using var rec = new FightRecording(1, 1);
        for (var i = 0; i < FightRecording.MaxBytes; i++) rec.Hp(i / 10.0, 1, 5);
        using var r = Open(rec.Finish(9e4, died: true));
        Assert.InRange(r.BaseStream.Length, FightRecording.MaxBytes, FightRecording.MaxBytes + 32);
        r.BaseStream.Position = r.BaseStream.Length - 1;
        Assert.True(r.ReadBoolean());
    }

    [Theory]
    [InlineData(0u, 100u, 0)]
    [InlineData(1u, 1_000_000u, 1)]
    [InlineData(100u, 100u, 255)]
    [InlineData(5u, 0u, 0)]
    public void Hp_is_zero_only_when_dead(uint hp, uint max, int share) => Assert.Equal(share, FightRecording.Share(hp, max));
}
