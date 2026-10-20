using HarmonyLib;
using UnityEngine;

namespace CombatCues;

/// <summary>
/// Measures the roll: time from the roll input (Player.Dodge) to invincibility (m_dodgeInvincible), and how
/// long invincibility lasts. The measured delay replaces DodgeInvulnDelayMs once there is one.
/// </summary>
[HarmonyPatch(typeof(Player), "Dodge")]
internal static class Dodges
{
    private static readonly AccessTools.FieldRef<Player, bool> Invincible = AccessTools.FieldRefAccess<Player, bool>("m_dodgeInvincible");

    private static float _pressTime = -1f, _invulnStart = -1f;
    private static bool _wasInvincible;
    private static float _delay = -1f;

    internal static float LastPress { get; private set; } = -1f;

    /// <summary>Measured roll-to-invincibility delay in seconds, or the configured guess before any roll.</summary>
    internal static float InvulnDelay => _delay >= 0f ? _delay : Plugin.DodgeInvulnDelayMs.Value / 1000f;

    private static void Prefix(Player __instance)
    {
        if (__instance != Player.m_localPlayer)
            return;
        _pressTime = LastPress = Time.time;
        CombatLog.Write("dodge_press", "", "");
    }

    internal static void Tick(Player p)
    {
        if (p == null)
            return;
        bool inv = Invincible(p);
        if (inv && !_wasInvincible)
        {
            _invulnStart = Time.time;
            if (_pressTime >= 0f && Time.time - _pressTime < 1f)
            {
                float delay = Time.time - _pressTime;
                _delay = _delay < 0f ? delay : Mathf.Lerp(_delay, delay, 0.3f);
                CombatLog.Write("dodge_invuln_start", "", "", delay, _delay);
            }
            _pressTime = -1f;
        }
        else if (!inv && _wasInvincible && _invulnStart >= 0f)
        {
            CombatLog.Write("dodge_invuln_end", "", "", Time.time - _invulnStart);
            _invulnStart = -1f;
        }
        _wasInvincible = inv;
    }
}
