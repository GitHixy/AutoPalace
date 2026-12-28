namespace AutoPalace.Engine;

/// <summary>
/// Tisiphone (150): when to kill her Fanatic Succubus. Tisiphone eats it after about 30 s and gets back the HP it has
/// left, so damage on it is never lost.
/// </summary>
public static class SuccubusRule
{
    /// <summary>
    /// Tanks rarely kill it in time and survive it: they stay on the boss. For the others its hits on top of the boss's
    /// are what kills. With the boss lower than the Succubus, the boss dies sooner.
    /// </summary>
    public static bool Kill(string role, uint bossHp, uint succubusHp) => role != "Tank" && bossHp > succubusHp;
}
