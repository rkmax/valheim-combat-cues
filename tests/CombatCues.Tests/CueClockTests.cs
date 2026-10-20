using CombatCues;
using Xunit;

public class CueClockTests
{
    [Fact]
    public void Parry_cue_leads_by_reaction_plus_half_the_parry_window()
    {
        // 0.3 s reaction lands the block 0.125 s before the hit, mid-window.
        Assert.Equal(0.425f, CueClock.Lead(CueAction.Parry, 0.3f, 0.1f), 3);
    }

    [Fact]
    public void Roll_cue_leads_by_reaction_plus_the_invincibility_delay()
    {
        Assert.Equal(0.4f, CueClock.Lead(CueAction.Roll, 0.3f, 0.1f), 3);
    }

    [Theory]
    [InlineData(2.0f, CuePhase.None)]
    [InlineData(1.0f, CuePhase.Warn)]
    [InlineData(0.4f, CuePhase.Now)]
    [InlineData(-1f, CuePhase.None)]
    public void Warns_first_then_fires_inside_the_lead(float timeToHit, CuePhase expected)
    {
        Assert.Equal(expected, CueClock.Phase(timeToHit, lead: 0.425f, warnSeconds: 1f));
    }

    [Fact]
    public void Reaction_follows_measured_answers_and_ignores_outliers()
    {
        var r = new ReactionTracker(0.3f);

        r.Add(0.2f);
        Assert.Equal(0.27f, r.Value, 3);

        r.Add(2.5f); // Pressed long after the cue: not a reaction to it.
        Assert.Equal(0.27f, r.Value, 3);
        Assert.Equal(1, r.Samples);
    }
}
