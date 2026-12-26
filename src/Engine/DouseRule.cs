using System;
using System.Collections.Generic;
using System.Numerics;

namespace AutoPalace.Engine;

/// <summary>
/// Yaquaru's and Yulunggu's Douse: standing in the puddle they attack every 2.1 s instead of every 3, and Yulunggu hits
/// harder too. In recordings that ends once the whole boss is out of it, not only its middle.
/// </summary>
public static class DouseRule
{
    public const float Puddle = 8f;

    /// <summary>As far from the middle as we go in an arena of 25 y.</summary>
    private const float Arena = 23.5f;

    /// <summary>We walk round the puddle at this distance from its middle.</summary>
    private const float Round = Puddle + 1.5f;

    private const int RingSteps = 16;

    /// <summary>How far the boss's middle has to be from the puddle's.</summary>
    public static float Out(float hitbox) => Puddle + hitbox + 0.3f;

    /// <summary>How far we have to be: a boss follows until we're about 3 y past its hitbox.</summary>
    public static float Lead(float hitbox) => Out(hitbox) + hitbox + 3.5f;

    /// <summary>
    /// The shortest way to a spot far enough from the puddle, round it when it's between us and there. With no such spot,
    /// the way to the farthest one. Empty when there's nowhere to go.
    /// </summary>
    public static List<Vector2> Way(Vector2 me, Vector2 puddle, float hitbox, Vector2 centre, Func<Vector2, bool> walkable)
    {
        for (var far = Lead(hitbox); far > Out(hitbox); far -= 1f)
        {
            List<Vector2>? best = null;
            var shortest = float.MaxValue;
            for (var i = 0; i < 36; i++)
            {
                var goal = puddle + Toward(i * MathF.PI / 18f) * far;
                if (Vector2.Distance(goal, centre) > Arena || !walkable(goal)) continue;
                foreach (var turn in (int[])[1, -1])
                {
                    if (Route(me, puddle, goal, turn, centre) is not { } way) continue;
                    var length = Length(me, way);
                    if (length >= shortest) continue;
                    shortest = length;
                    best = way;
                }
            }
            if (best != null) return best;
        }
        return [];
    }

    private static List<Vector2>? Route(Vector2 me, Vector2 puddle, Vector2 goal, int turn, Vector2 centre)
    {
        var way = new List<Vector2>();
        var at = me;
        var from = me - puddle;
        var angle = from.LengthSquared() < 0.01f ? 0f : MathF.Atan2(from.X, from.Y);
        for (var step = 0; step <= RingSteps / 2; step++)
        {
            if (Clear(at, goal, puddle)) { way.Add(goal); return way; }
            at = puddle + Toward(angle + turn * step * MathF.Tau / RingSteps) * Round;
            if (Vector2.Distance(at, centre) > Arena) return null;
            way.Add(at);
        }
        return null;
    }

    /// <summary>The walk doesn't go into the puddle, or no deeper when we're in it.</summary>
    private static bool Clear(Vector2 a, Vector2 b, Vector2 puddle)
    {
        var ab = b - a;
        var t = ab.LengthSquared() < 0.0001f ? 0f : Math.Clamp(Vector2.Dot(puddle - a, ab) / ab.LengthSquared(), 0f, 1f);
        return Vector2.Distance(puddle, a + ab * t) >= MathF.Min(Puddle + 1f, Vector2.Distance(puddle, a) - 0.01f);
    }

    private static float Length(Vector2 from, List<Vector2> way)
    {
        var length = 0f;
        foreach (var p in way) { length += Vector2.Distance(from, p); from = p; }
        return length;
    }

    private static Vector2 Toward(float angle) => new(MathF.Sin(angle), MathF.Cos(angle));
}
