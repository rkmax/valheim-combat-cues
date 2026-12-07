using System.Collections.Generic;
using UnityEngine;

namespace CombatCues;

/// <summary>
/// Melee swings aimed at the local player, as threats: the hit lands a fixed wind-up after Attack.Start,
/// measured per creature and attack animation from the timing log.
/// </summary>
internal static class Melee
{
    /// <summary>
    /// Seconds from Attack.Start to the hit on the player, keyed "prefab animation": the median of the
    /// player_hit wind-up column in timings.csv, for swings with at least two consistent samples.
    /// </summary>
    private static readonly Dictionary<string, float> WindUp = new()
    {
        ["Seeker attack_claw_left"] = 0.728f,
        ["Seeker attack_claw_right"] = 0.727f,
        ["Seeker attack_slam"] = 1.074f,
        ["Seeker attack_flyingslam"] = 0.660f,
        ["SeekerBrood attack_pincers"] = 0.730f,
        ["Goblin swing_longsword"] = 0.661f,
        ["Deathsquito attack"] = 0.157f,
        ["Greydwarf attack"] = 0.907f,
        ["Blob attack"] = 1.060f,
        ["Skeleton attack"] = 0.804f,
        ["Bjorn attack_swipe_l"] = 0.788f,
    };

    private static readonly Dictionary<Character, (Attack Attack, Threat Threat)> _swings = new();
    private static readonly List<Character> _done = new();

    internal static Threat? Soonest { get; private set; }

    /// <summary>Called on every enemy attack start near the player.</summary>
    internal static void Started(Humanoid character, Attack attack, ItemDrop.ItemData weapon, Player p)
    {
        string prefab = Utils.GetPrefabName(character.gameObject);
        if (weapon == null || !WindUp.TryGetValue($"{prefab} {attack.m_attackAnimation}", out float windUp))
            return;
        if (character.GetBaseAI()?.GetTargetCreature() != p)
            return;
        CueAction action = Threats.Choose(p, weapon.m_shared.m_blockable, weapon.m_shared.m_dodgeable);
        if (action == CueAction.None)
            return;
        _swings[character] = (attack, new Threat
        {
            Source = attack,
            Attacker = character,
            Prefab = $"{prefab} {attack.m_attackAnimation}",
            HitTime = Time.time + windUp,
            Action = action,
        });
    }

    internal static void Tick(Player p)
    {
        Soonest = null;
        float now = Time.time;
        foreach (var kv in _swings)
        {
            // Over once it has landed, or when the swing stops early (stagger, death).
            if (kv.Key == null || kv.Key.IsDead() || kv.Value.Attack.IsDone() || now > kv.Value.Threat.HitTime)
            {
                _done.Add(kv.Key);
                continue;
            }
            if (!Plugin.Enabled.Value || p == null || p.IsDead())
                continue;
            if (Soonest == null || kv.Value.Threat.HitTime < Soonest.Value.HitTime)
                Soonest = kv.Value.Threat;
        }
        foreach (Character c in _done)
            _swings.Remove(c);
        _done.Clear();
    }
}
