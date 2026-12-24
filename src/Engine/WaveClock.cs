using System;

namespace AutoPalace.Engine;

/// <summary>What a tank does with its strong hits while a boss keeps calling adds.</summary>
public enum BurstMode
{
    /// <summary>Buffs wait, the gauge is spent as usual.</summary>
    Hold,
    /// <summary>A wave is close, or up and out of reach: the gauge waits too.</summary>
    Save,
    /// <summary>Everything, now.</summary>
    Spend,
}

/// <summary>
/// Ah Puch (140) calls two Followers 33 s into the fight and every 81.5 s after that, and casts Scream 35 s after each
/// pair. A Follower still alive then uses Tornado: 99,999 damage, which only an invulnerability survives.
/// </summary>
public static class WaveClock
{
    public const double First = 33;
    public const double Every = 81.5;

    /// <summary>Fills the gauge without wasting much of it.</summary>
    public const double SaveFrom = 25;

    /// <summary>Seconds to the next pair, this far into the fight.</summary>
    public static double ToNext(double fought) => fought < First ? First - fought : Every - (fought - First) % Every;

    public static BurstMode Mode(double fought, bool addsUp, bool onAdd, bool bossFinish)
        => bossFinish || onAdd ? BurstMode.Spend
            : addsUp || ToNext(fought) <= SaveFrom ? BurstMode.Save
            : BurstMode.Hold;
}
