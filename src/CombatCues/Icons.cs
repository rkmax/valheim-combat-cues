using System;

namespace CombatCues;

/// <summary>
/// Rasterises the cue icons: a shield (parry) and a curved arrow (roll). Shapes are white so the cue colour
/// tints them, with a dark outline so they read on any background. RGBA bytes, rows bottom to top.
/// </summary>
public static class Icons
{
    private const float Outline = 6f; // Canvas units (100 across).
    private const float Dark = 0.1f;

    public static byte[] Shield(int size) => Draw(size, ShieldDistance);
    public static byte[] RollArrow(int size) => Draw(size, ArrowDistance);

    private static byte[] Draw(int size, Func<float, float, float> distance)
    {
        var px = new byte[size * size * 4];
        float s = size / 100f, c = size * 0.5f, aa = 1f / s;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f - c) / s, v = (y + 0.5f - c) / s;
                float d = distance(u, v);
                float fill = Clamp01(0.5f - d / aa);
                float cover = Clamp01(0.5f - (d - Outline) / aa);
                float shade = cover > 0f ? (fill + Dark * (cover - fill)) / cover : 0f;
                int i = (y * size + x) * 4;
                px[i] = px[i + 1] = px[i + 2] = (byte)(255f * shade);
                px[i + 3] = (byte)(255f * cover);
            }
        }
        return px;
    }

    /// <summary>Heater shield: rounded top, sides curving to a point at the bottom.</summary>
    private static float ShieldDistance(float u, float v)
    {
        const float half = 30f, top = 36f, bottom = -40f;
        // The lower sides are arcs through (±half, 0) and (0, bottom), centred on the y = 0 line.
        float cx = (bottom * bottom - half * half) / (2f * half);
        float r = cx + half;
        float lower = Math.Max(Math.Max(Circle(u, v, cx, 0f, r), Circle(u, v, -cx, 0f, r)), v);
        // Upper part: rounded top corners only; the box runs below y = 0 and is cut there, so it meets the
        // lower arcs, which are vertical at y = 0, without a notch.
        float upper = Math.Max(RoundBox(u, v - (top - 10f) * 0.5f, half, (top + 10f) * 0.5f, 7f), -v);
        return Math.Min(lower, upper);
    }

    /// <summary>"↷": an arc over the top sweeping right, arrowhead pointing down at its end: roll aside.</summary>
    private static float ArrowDistance(float u, float v)
    {
        const float cx = -6f, cy = -8f, r = 26f, w = 7f;
        const float from = 30f * (float)Math.PI / 180f, to = 170f * (float)Math.PI / 180f;
        u -= cx;
        float y = v - cy;
        float a = (float)Math.Atan2(y, u);
        float arc = a >= from && a <= to
            ? Math.Abs((float)Math.Sqrt(u * u + y * y) - r) - w
            : Point(u, y, r * (float)Math.Cos(to), r * (float)Math.Sin(to)) - w; // Rounded tail.
        v = y;

        // Arrowhead at the right end, along the clockwise tangent (down and to the right).
        float ex = r * (float)Math.Cos(from), ey = r * (float)Math.Sin(from);
        float tx = (float)Math.Sin(from), ty = -(float)Math.Cos(from);
        float nx = (float)Math.Cos(from), ny = (float)Math.Sin(from);
        const float len = 30f, wing = 20f, overlap = 4f; // Base sits over the arc's end so they merge.
        float head = Triangle(u, v,
            ex + tx * len, ey + ty * len,
            ex + nx * wing - tx * overlap, ey + ny * wing - ty * overlap,
            ex - nx * wing - tx * overlap, ey - ny * wing - ty * overlap);
        return Math.Min(arc, head);
    }

    private static bool Within(float a, float start, float end)
    {
        float span = end - start, t = a - start;
        while (t < 0f) t += 2f * (float)Math.PI;
        while (t > 2f * Math.PI) t -= 2f * (float)Math.PI;
        return t <= span;
    }

    private static float Circle(float u, float v, float cx, float cy, float r) => Point(u, v, cx, cy) - r;

    private static float Point(float u, float v, float px, float py)
    {
        float dx = u - px, dy = v - py;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    private static float RoundBox(float u, float v, float hw, float hh, float round)
    {
        float qx = Math.Abs(u) - (hw - round), qy = Math.Abs(v) - (hh - round);
        float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
        return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - round;
    }

    /// <summary>Exact signed distance to a triangle (negative inside).</summary>
    private static float Triangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
    {
        float e0x = bx - ax, e0y = by - ay, e1x = cx - bx, e1y = cy - by, e2x = ax - cx, e2y = ay - cy;
        float v0x = px - ax, v0y = py - ay, v1x = px - bx, v1y = py - by, v2x = px - cx, v2y = py - cy;
        float Seg(float vx, float vy, float ex, float ey, out float qx, out float qy)
        {
            float h = Clamp01((vx * ex + vy * ey) / (ex * ex + ey * ey));
            qx = vx - ex * h;
            qy = vy - ey * h;
            return qx * qx + qy * qy;
        }
        float d0 = Seg(v0x, v0y, e0x, e0y, out _, out _);
        float d1 = Seg(v1x, v1y, e1x, e1y, out _, out _);
        float d2 = Seg(v2x, v2y, e2x, e2y, out _, out _);
        float sgn = Math.Sign(e0x * e2y - e0y * e2x);
        float s0 = sgn * (v0x * e0y - v0y * e0x), s1 = sgn * (v1x * e1y - v1y * e1x), s2 = sgn * (v2x * e2y - v2y * e2x);
        float dist = (float)Math.Sqrt(Math.Min(d0, Math.Min(d1, d2)));
        bool inside = s0 <= 0f && s1 <= 0f && s2 <= 0f || s0 >= 0f && s1 >= 0f && s2 >= 0f;
        return inside ? -dist : dist;
    }

    private static float Clamp01(float f) => f < 0f ? 0f : f > 1f ? 1f : f;
}
