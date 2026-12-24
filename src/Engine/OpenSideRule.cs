using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AutoPalace.Engine;

/// <summary>
/// Gudanna's and Dendainsonne's tornado, dropped next to them by the wall: whoever stands on the wall side is shut in between
/// wall, tornado and boss, and the Thunderbolt 10 seconds later leaves no way out but through it.
/// </summary>
public static class OpenSideRule
{
    /// <summary>The Maelstrom around it reaches 10 y.</summary>
    public const float Reach = 11f;

    /// <summary>The tornado's own hits, and the walk past it.</summary>
    private const float Core = 6.5f;

    /// <summary>Further out than this, the wall is what closes the way (the arena is 25 y).</summary>
    private const float ByTheWall = 12f;

    /// <summary>Where to stand on the boss's open side, or null when we're not shut in.</summary>
    public static Vector2? Spot(Vector2 me, Vector2 boss, float hitbox, Vector2 centre, IReadOnlyList<Vector2> tornadoes)
    {
        var inward = centre - boss;
        if (inward.Length() < ByTheWall || !tornadoes.Any(t => Vector2.Distance(t, boss) < hitbox)) return null;
        inward = Vector2.Normalize(inward);
        if (Vector2.Dot(me - boss, inward) > hitbox * 0.5f && tornadoes.All(t => Vector2.Distance(t, me) >= Reach)) return null;

        Vector2? best = null;
        var most = float.MinValue;
        foreach (var degrees in (int[])[0, 30, -30, 60, -60])
        {
            var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180f);
            var spot = boss + new Vector2(inward.X * cos - inward.Y * sin, inward.X * sin + inward.Y * cos) * (hitbox + 2f);
            if (tornadoes.Any(t => Vector2.Distance(t, spot) < Reach)) continue;
            // Clear of the tornado on the way first, then the shortest.
            var score = tornadoes.Min(t => MathF.Min(Past(t, me, spot), Core)) * 10f - Vector2.Distance(me, spot);
            if (score <= most) continue;
            most = score;
            best = spot;
        }
        return best;
    }

    private static float Past(Vector2 p, Vector2 from, Vector2 to)
    {
        var way = to - from;
        var along = way.LengthSquared() < 0.01f ? 0f : Math.Clamp(Vector2.Dot(p - from, way) / way.LengthSquared(), 0f, 1f);
        return Vector2.Distance(p, from + way * along);
    }
}
