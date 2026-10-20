using System;
using System.Collections.Generic;

namespace CombatCues;

/// <summary>
/// Projectile flight as Projectile.FixedUpdate steps it: per fixed step, v += down * g * dt;
/// v -= v̂ * |v|² * drag * dt; p += v * dt.
/// </summary>
public static class Flight
{
    /// <summary>
    /// Seconds until the flight passes within <paramref name="radius"/> of <paramref name="point"/>, or -1 if it
    /// never does within <paramref name="maxSteps"/> steps.
    /// </summary>
    public static float TimeToReach(V3 pos, V3 vel, float gravity, float drag, float dt, int maxSteps,
        V3 point, float radius)
    {
        for (int i = 0; i < maxSteps; i++)
        {
            V3 next = Step(pos, ref vel, gravity, drag, dt);
            float f = ClosestOnSegment(pos, next, point, out float dist);
            if (dist <= radius)
                return (i + f) * dt;
            pos = next;
        }
        return -1f;
    }

    /// <summary>Points along the flight with their times, about <paramref name="spacing"/> metres apart.</summary>
    public static void Path(V3 pos, V3 vel, float gravity, float drag, float dt, int maxSteps, float spacing,
        List<(V3 P, float T)> points)
    {
        points.Clear();
        points.Add((pos, 0f));
        V3 last = pos;
        for (int i = 0; i < maxSteps; i++)
        {
            pos = Step(pos, ref vel, gravity, drag, dt);
            if ((pos - last).Length >= spacing || i == maxSteps - 1)
            {
                points.Add((pos, (i + 1) * dt));
                last = pos;
            }
        }
    }

    private static V3 Step(V3 pos, ref V3 vel, float gravity, float drag, float dt)
    {
        vel = new V3(vel.X, vel.Y - gravity * dt, vel.Z);
        float mag = vel.Length;
        if (mag > 0f)
            vel = vel - vel * (mag * drag * dt);
        return pos + vel * dt;
    }

    /// <summary>Fraction along segment a-b closest to p, and the distance there.</summary>
    private static float ClosestOnSegment(V3 a, V3 b, V3 p, out float dist)
    {
        V3 ab = b - a;
        float len2 = V3.Dot(ab, ab);
        float f = len2 > 0f ? Math.Max(0f, Math.Min(1f, V3.Dot(p - a, ab) / len2)) : 0f;
        dist = (a + ab * f - p).Length;
        return f;
    }
}
