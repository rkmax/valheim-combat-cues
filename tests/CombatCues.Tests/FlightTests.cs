using System.Collections.Generic;
using CombatCues;
using Xunit;

public class FlightTests
{
    private const float Dt = 0.0199999929f;

    [Fact]
    public void Straight_shot_arrives_after_distance_over_speed()
    {
        // No gravity: 20 m/s at a player 10 m away, hit radius 0.5 m, arrives after 9.5 m.
        float t = Flight.TimeToReach(new V3(0, 1, 0), new V3(0, 0, 20), 0f, 0f, Dt, 500, new V3(0, 1, 10), 0.5f);

        Assert.InRange(t, 9.5f / 20f - Dt, 9.5f / 20f + Dt);
    }

    [Fact]
    public void Rock_that_drops_short_of_the_player_is_no_threat()
    {
        // Thrown flat at 10 m/s with gravity 10: lands about 4.5 m out, the player stands 20 m away.
        float t = Flight.TimeToReach(new V3(0, 1, 0), new V3(0, 0, 10), 10f, 0f, Dt, 300, new V3(0, 1, 20), 0.6f);

        Assert.Equal(-1f, t);
    }

    [Fact]
    public void Arcing_rock_reaches_a_player_downrange()
    {
        // 45 degrees at 14 m/s, gravity 9.8: range about 20 m at launch height.
        float v = 14f * 0.7071f;
        float t = Flight.TimeToReach(new V3(0, 0, 0), new V3(0, v, v), 9.8f, 0f, Dt, 300, new V3(0, 0.3f, 19.6f), 0.8f);

        Assert.InRange(t, 1.8f, 2.1f);
    }

    [Fact]
    public void Path_carries_increasing_times_from_the_start()
    {
        var pts = new List<(V3 P, float T)>();
        Flight.Path(new V3(0, 10, 0), new V3(5, 0, 0), 10f, 0f, Dt, 100, 1f, pts);

        Assert.Equal(0f, pts[0].T);
        for (int i = 1; i < pts.Count; i++)
            Assert.True(pts[i].T > pts[i - 1].T);
        Assert.True(pts[^1].P.Y < 10f);
    }
}
