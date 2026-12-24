using System;

namespace AutoPalace.Engine;

/// <summary>A boss about to die comes before its adds: they take longer to kill than it does, and go with it.</summary>
public static class BossFinish
{
    /// <summary>About 20 seconds of a tank's damage at the bosses past 100.</summary>
    private const float Nearly = 0.06f;

    /// <summary>Bombs and hornets hit for most of our HP within that time: those still die first.</summary>
    private static readonly string[] CantWait = ["Bomb", "Hornet"];

    public static bool First(float bossHp, string add)
        => bossHp is > 0f and < Nearly && !Array.Exists(CantWait, w => add.Contains(w, StringComparison.OrdinalIgnoreCase));
}
