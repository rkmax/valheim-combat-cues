using CombatCues;
using Xunit;

public class BearingTests
{
    [Theory]
    [InlineData(0, 5, 0)]     // Ahead of the camera.
    [InlineData(5, 0, 90)]    // To the right.
    [InlineData(0, -5, 180)]  // Behind: the pointer goes down.
    [InlineData(-5, 0, -90)]  // To the left.
    public void Threat_is_pointed_at_relative_to_a_camera_looking_along_z(float dx, float dz, float expected)
    {
        Assert.Equal(expected, Bearing.Degrees(dx, dz, 0, 1), 1);
    }

    [Fact]
    public void Turning_the_camera_turns_the_pointer()
    {
        // Camera looks along +x: a threat along +z is on its left.
        Assert.Equal(-90f, Bearing.Degrees(0, 5, 1, 0), 1);
    }

    [Fact]
    public void Threat_overhead_has_no_direction()
    {
        Assert.True(float.IsNaN(Bearing.Degrees(0.1f, 0.1f, 0, 1)));
    }
}
