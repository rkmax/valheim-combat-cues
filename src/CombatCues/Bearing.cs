using System;

namespace CombatCues;

/// <summary>Unity-free maths for which way a threat lies on screen.</summary>
public static class Bearing
{
    private const float MinDistance = 0.5f;

    /// <summary>
    /// Angle in degrees, clockwise from screen-up, of the ground offset (dx, dz) to a threat, seen from a
    /// camera whose forward direction on the ground is (fx, fz): 0 ahead, 90 right, 180 behind, -90 left.
    /// NaN when the threat is nearly overhead or the camera looks straight down, so no direction is shown.
    /// </summary>
    public static float Degrees(float dx, float dz, float fx, float fz)
    {
        float fl = (float)Math.Sqrt(fx * fx + fz * fz);
        if (fl < 0.01f || dx * dx + dz * dz < MinDistance * MinDistance)
            return float.NaN;
        fx /= fl;
        fz /= fl;
        float ahead = dx * fx + dz * fz, right = dx * fz - dz * fx; // Right of (fx, fz) is (fz, -fx).
        return (float)(Math.Atan2(right, ahead) * 180.0 / Math.PI);
    }
}
