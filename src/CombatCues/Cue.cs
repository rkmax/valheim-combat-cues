using UnityEngine;

namespace CombatCues;

/// <summary>
/// Decides what the icon shows for the soonest threat, projectile or melee swing: a dim warning, then the
/// "now" pulse early enough for the player's reaction time. Learns that reaction time from how fast they
/// block or roll after a pulse.
/// </summary>
internal static class Cue
{
    private const float AnswerWindow = 1f;

    private static ReactionTracker _reaction;
    private static bool _wasBlocking;
    private static float _answeredPress = -1f;

    internal static CuePhase Phase { get; private set; }
    internal static CueAction Action { get; private set; }
    /// <summary>The threat the icon is currently for.</summary>
    internal static Threat? Current { get; private set; }
    internal static float FlashTime { get; private set; } = -1f;
    private static CueAction _flashAction;
    private static object _flashSource;

    internal static float Reaction => (_reaction ??= new ReactionTracker(Plugin.ReactionMs.Value / 1000f)).Value;

    internal static void Tick(Player p)
    {
        Threat? threat = Threats.Soonest;
        if (Melee.Soonest is Threat swing && (threat == null || swing.HitTime < threat.Value.HitTime))
            threat = swing;
        CuePhase phase = CuePhase.None;
        if (threat != null && p != null)
        {
            Threat t = threat.Value;
            float lead = CueClock.Lead(t.Action, Reaction, Dodges.InvulnDelay);
            phase = CueClock.Phase(t.HitTime - Time.time, lead, Plugin.WarnSeconds.Value);
            Action = t.Action;
            if (phase == CuePhase.Now && (FlashTime < 0f || _flashSource != t.Source))
            {
                FlashTime = Time.time;
                _flashAction = t.Action;
                _flashSource = t.Source;
                CombatLog.Write("cue_now", t.Prefab, t.Action.ToString(), t.HitTime - Time.time, lead, Reaction);
            }
        }
        Phase = phase;
        Current = phase == CuePhase.None ? null : threat;
        WatchAnswer(p);
    }

    /// <summary>A block or roll shortly after the pulse is the player's reaction to it.</summary>
    private static void WatchAnswer(Player p)
    {
        if (p == null)
            return;
        bool blocking = p.IsBlocking();
        float press = -1f;
        if (blocking && !_wasBlocking && _flashAction == CueAction.Parry)
            press = Time.time;
        else if (_flashAction == CueAction.Roll && Dodges.LastPress > FlashTime)
            press = Dodges.LastPress;
        _wasBlocking = blocking;

        if (press < 0f || FlashTime < 0f || press == _answeredPress)
            return;
        float reaction = press - FlashTime;
        if (reaction < 0f || reaction > AnswerWindow)
            return;
        _answeredPress = press;
        if (Plugin.AdaptReaction.Value)
            (_reaction ??= new ReactionTracker(Plugin.ReactionMs.Value / 1000f)).Add(reaction);
        CombatLog.Write("reaction", "", _flashAction.ToString(), reaction, Reaction);
    }
}
