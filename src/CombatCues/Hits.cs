using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CombatCues;

/// <summary>
/// Timing log for melee cues: when an enemy near the player starts an attack, and when a hit lands on the
/// player, with the hit's cause and the player's block and roll state at that moment.
/// </summary>
internal static class Hits
{
    private const float NearEnemy = 20f;

    /// <summary>
    /// A hit later than this after the attacker's last attack start is not that swing (the longest wind-up
    /// logged is 1.5 s); it is lingering damage such as a burning ground or poison.
    /// </summary>
    private const float MaxWindUp = 3f;

    private static readonly AccessTools.FieldRef<Humanoid, float> BlockTimer = AccessTools.FieldRefAccess<Humanoid, float>("m_blockTimer");
    private static readonly AccessTools.FieldRef<Player, bool> Invincible = AccessTools.FieldRefAccess<Player, bool>("m_dodgeInvincible");
    private static readonly Dictionary<Character, (float Time, string Anim)> _attackStart = new();

    [HarmonyPatch(typeof(Attack), nameof(Attack.Start))]
    private static class AttackStart
    {
        private static void Postfix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon, bool __result)
        {
            Player p = Player.m_localPlayer;
            if (!__result || p == null || character == null || character == p || character.IsPlayer())
                return;
            float dist = Vector3.Distance(character.transform.position, p.transform.position);
            if (dist > NearEnemy || !BaseAI.IsEnemy(character, p))
                return;
            _attackStart[character] = (Time.time, __instance.m_attackAnimation);
            CombatLog.Write("enemy_attack", Utils.GetPrefabName(character.gameObject),
                $"{__instance.m_attackAnimation} {__instance.m_attackType}", dist);
            Melee.Started(character, __instance, weapon, p);
        }
    }

    [HarmonyPatch(typeof(Character), "RPC_Damage")]
    private static class PlayerHit
    {
        private static void Prefix(Character __instance, HitData hit)
        {
            if (__instance != Player.m_localPlayer || hit == null)
                return;
            var p = (Player)__instance;
            Character attacker = hit.GetAttacker();
            string who = attacker != null ? Utils.GetPrefabName(attacker.gameObject) : "?";
            float windup = float.NaN;
            string anim = "";
            if (attacker != null && _attackStart.TryGetValue(attacker, out var start) && Time.time - start.Time <= MaxWindUp)
                (windup, anim) = (Time.time - start.Time, start.Anim);
            string proj = "";
            float predError = float.NaN;
            if (hit.m_ranged && Threats.TakePrediction(attacker, Time.time, out string prefab, out float predicted))
                (proj, predError) = ($" proj={prefab}", Time.time - predicted);

            string state = $"{hit.m_hitType} {hit.m_damage.GetMajorityDamageType()} " +
                (hit.m_ranged ? "ranged" : "melee") + (hit.m_blockable ? " blockable" : "") +
                (hit.m_dodgeable ? " dodgeable" : "") + (p.IsBlocking() ? " BLOCKING" : "") +
                (p.InDodge() ? " IN_DODGE" : "") + (Invincible(p) ? " INVINCIBLE" : "") + proj;
            float sinceCue = Cue.FlashTime >= 0f ? Time.time - Cue.FlashTime : float.NaN;
            CombatLog.Write("player_hit", who, $"{anim} {state}", windup, p.IsBlocking() ? BlockTimer(p) : float.NaN,
                hit.m_ranged ? predError : sinceCue);
        }
    }
}
