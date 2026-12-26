namespace AutoPalace.Engine;

/// <summary>Nybeth Obdilord's waves of Corses (at about 90, 63 and 39% of its HP) and the Resolutions held for them.</summary>
public static class ResolutionRule
{
    public const float LastWave = 0.45f;

    /// <summary>
    /// One for each wave. The only one there is waits for the last, the biggest: spent on the first, five to seven Corses
    /// were up at the end. Not when we're the one about to fall.
    /// </summary>
    public static bool OnTheWave(int held, bool usedOne, float bossHp, float hp)
        => held > 1 || (held == 1 && (usedOne || bossHp <= LastWave || hp < 0.5f));
}
