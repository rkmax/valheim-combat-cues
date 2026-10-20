using System;

namespace CombatCues;

/// <summary>Minimal vector for the Unity-free flight maths (tests run without Unity).</summary>
public readonly struct V3
{
    public readonly float X, Y, Z;

    public V3(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public static V3 operator +(V3 a, V3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static V3 operator -(V3 a, V3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static V3 operator *(V3 a, float k) => new(a.X * k, a.Y * k, a.Z * k);
    public static float Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public float Length => (float)Math.Sqrt(Dot(this, this));
}
