using System;

namespace CombatCues;

public enum CueAction { None, Parry, Roll }

public enum CuePhase { None, Warn, Now }

/// <summary>When to show a cue so that a player who reacts late still lands inside the game's window.</summary>
public static class CueClock
{
    /// <summary>A block counts as a parry if it started less than this before the hit (Humanoid.BlockAttack).</summary>
    public const float ParryWindow = 0.25f;

    /// <summary>
    /// Seconds before the hit at which the "now" cue must fire: the player's reaction time plus, for a parry,
    /// half the parry window (aiming at its middle), or for a roll, the delay before the roll turns invincible.
    /// </summary>
    public static float Lead(CueAction action, float reaction, float dodgeInvulnDelay) => action switch
    {
        CueAction.Parry => reaction + ParryWindow * 0.5f,
        CueAction.Roll => reaction + dodgeInvulnDelay,
        _ => 0f,
    };

    /// <summary>Dim warning before the lead, the "now" cue within it, nothing otherwise.</summary>
    public static CuePhase Phase(float timeToHit, float lead, float warnSeconds)
    {
        if (timeToHit < 0f)
            return CuePhase.None;
        if (timeToHit <= lead)
            return CuePhase.Now;
        return timeToHit <= lead + warnSeconds ? CuePhase.Warn : CuePhase.None;
    }
}

/// <summary>The player's reaction time, learnt from how long they take to answer the "now" cue.</summary>
public sealed class ReactionTracker
{
    public const float Min = 0.1f, Max = 0.8f;
    private const float Blend = 0.3f;

    public ReactionTracker(float initial) => Value = Clamp(initial);

    public float Value { get; private set; }
    public int Samples { get; private set; }

    /// <summary>Adds one measured reaction; answers outside Min..Max are ignored as noise.</summary>
    public void Add(float seconds)
    {
        if (seconds < Min || seconds > Max)
            return;
        Value += (seconds - Value) * Blend;
        Samples++;
    }

    private static float Clamp(float v) => Math.Max(Min, Math.Min(Max, v));
}
