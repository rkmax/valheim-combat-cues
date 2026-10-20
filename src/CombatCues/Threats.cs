using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CombatCues;

/// <summary>An incoming projectile and when it lands on the player.</summary>
internal struct Threat
{
    public Projectile Source;
    public string Prefab;
    public float HitTime;   // Time.time at which it reaches the player (or explodes around them).
    public CueAction Action;
    public bool Area;
}

/// <summary>
/// Tracks live projectiles and predicts which one reaches the local player first, stepping each one the
/// way Projectile.FixedUpdate does. Area projectiles (bombs, Yagluth's meteors) count when they will land
/// within their blast radius of the player; they call for a roll.
/// </summary>
[HarmonyPatch(typeof(Projectile), "Awake")]
internal static class Threats
{
    private const float PlayerRadius = 0.6f;
    private const float AreaMargin = 0.5f;
    private const float MaxLookAhead = 6f;
    private const float PathSpacing = 1f;

    private static readonly AccessTools.FieldRef<Projectile, Vector3> Vel = AccessTools.FieldRefAccess<Projectile, Vector3>("m_vel");
    private static readonly AccessTools.FieldRef<Projectile, Character> Owner = AccessTools.FieldRefAccess<Projectile, Character>("m_owner");
    private static readonly Func<Humanoid, ItemDrop.ItemData> CurrentBlocker =
        AccessTools.MethodDelegate<Func<Humanoid, ItemDrop.ItemData>>(AccessTools.Method(typeof(Humanoid), "GetCurrentBlocker"));

    private static readonly HashSet<Projectile> _live = new();
    private static readonly List<Projectile> _dead = new();
    private static readonly Dictionary<Projectile, (Vector3 Pos, float Time)> _last = new();
    private static readonly HashSet<Projectile> _logged = new();
    private static readonly Dictionary<string, float> _blast = new();
    private static readonly List<(V3 P, float T)> _path = new();
    private static int _groundMask;

    internal static Threat? Soonest { get; private set; }

    /// <summary>Predicted hit time of the last projectile flagged as a threat, for comparing with real hits.</summary>
    internal static float LastPredictedHit { get; private set; } = -1f;

    private static void Postfix(Projectile __instance) => _live.Add(__instance);

    internal static void Tick(Player p)
    {
        Soonest = null;
        Prune();
        if (!Plugin.Enabled.Value || p == null || p.IsDead())
            return;

        float now = Time.time;
        foreach (Projectile proj in _live)
        {
            if (Owner(proj) == p)
                continue;
            Vector3 pos = proj.transform.position;
            Vector3 vel = Velocity(proj, pos, now);
            if (vel.sqrMagnitude < 1f)
                continue;

            float t = TimeToHit(p, proj, pos, vel, out bool area);
            if (t < 0f)
                continue;
            CueAction action = Choose(p, proj, area);
            if (action == CueAction.None)
                continue;

            float hitTime = now + t;
            if (Soonest == null || hitTime < Soonest.Value.HitTime)
                Soonest = new Threat { Source = proj, Prefab = Utils.GetPrefabName(proj.gameObject), HitTime = hitTime, Action = action, Area = area };
            if (_logged.Add(proj))
            {
                LastPredictedHit = hitTime;
                CombatLog.Write("threat", Utils.GetPrefabName(proj.gameObject), action + (area ? " area" : ""), t, vel.magnitude,
                    Vector3.Distance(pos, p.GetCenterPoint()));
            }
        }
    }

    /// <summary>The projectile's own velocity where this client simulates it; else measured from movement.</summary>
    private static Vector3 Velocity(Projectile proj, Vector3 pos, float now)
    {
        Vector3 vel = Vel(proj);
        if (_last.TryGetValue(proj, out var last) && vel == Vector3.zero && now > last.Time)
            vel = (pos - last.Pos) / (now - last.Time);
        _last[proj] = (pos, now);
        return vel;
    }

    private static float TimeToHit(Player p, Projectile proj, Vector3 pos, Vector3 vel, out bool area)
    {
        area = false;
        float dt = Time.fixedDeltaTime;
        int steps = Mathf.CeilToInt(Mathf.Min(proj.m_ttl > 0f ? proj.m_ttl : MaxLookAhead, MaxLookAhead) / dt);
        V3 start = ToV3(pos), v = ToV3(vel);

        float direct = Flight.TimeToReach(start, v, proj.m_gravity, proj.m_drag, dt, steps,
            ToV3(p.GetCenterPoint()), PlayerRadius + proj.m_rayRadius);

        float radius = BlastRadius(proj);
        if (radius <= 0f)
            return direct;

        // Where it lands, and whether the player stands inside the blast there.
        Flight.Path(start, v, proj.m_gravity, proj.m_drag, dt, steps, PathSpacing, _path);
        for (int i = 1; i < _path.Count; i++)
        {
            Vector3 a = ToVector(_path[i - 1].P), b = ToVector(_path[i].P);
            if (!Physics.Linecast(a, b, out RaycastHit hit, GroundMask, QueryTriggerInteraction.Ignore))
                continue;
            if (Vector3.Distance(hit.point, p.transform.position) > radius + AreaMargin)
                break;
            float f = (hit.point - a).magnitude / Mathf.Max((b - a).magnitude, 0.0001f);
            float landing = Mathf.Lerp(_path[i - 1].T, _path[i].T, f);
            area = direct < 0f || landing < direct;
            return area ? landing : direct;
        }
        return direct;
    }

    /// <summary>Roll out of a blast; parry what a parrying shield can block; roll from the rest.</summary>
    private static CueAction Choose(Player p, Projectile proj, bool area)
    {
        if (area)
            return CueAction.Roll; // Blast damage comes from the explosion, not the projectile: get out of it.
        ItemDrop.ItemData shield = CurrentBlocker(p);
        if (proj.m_blockable && shield != null && shield.m_shared.m_timedBlockBonus > 1f)
            return CueAction.Parry;
        return proj.m_dodgeable ? CueAction.Roll : CueAction.None;
    }

    private static float BlastRadius(Projectile proj)
    {
        string key = Utils.GetPrefabName(proj.gameObject);
        if (_blast.TryGetValue(key, out float r))
            return r;
        r = Mathf.Max(proj.m_aoe, AoeRadius(proj.m_spawnOnHit));
        if (proj.m_randomSpawnOnHit != null)
            foreach (GameObject go in proj.m_randomSpawnOnHit)
                r = Mathf.Max(r, AoeRadius(go));
        _blast[key] = r;
        return r;
    }

    private static float AoeRadius(GameObject go)
    {
        if (go == null)
            return 0f;
        float r = 0f;
        foreach (Aoe aoe in go.GetComponentsInChildren<Aoe>(true))
        {
            if (aoe.m_useCollider != null)
            {
                Vector3 size = Vector3.Scale(aoe.m_useCollider.size, aoe.m_useCollider.transform.lossyScale);
                r = Mathf.Max(r, Mathf.Max(size.x, size.z) * 0.5f);
            }
            else
                r = Mathf.Max(r, aoe.m_radius);
        }
        return r;
    }

    private static void Prune()
    {
        foreach (Projectile proj in _live)
            if (proj == null)
                _dead.Add(proj);
        foreach (Projectile proj in _dead)
        {
            _live.Remove(proj);
            _last.Remove(proj);
            _logged.Remove(proj);
        }
        _dead.Clear();
    }

    private static int GroundMask => _groundMask != 0 ? _groundMask
        : _groundMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

    private static V3 ToV3(Vector3 v) => new(v.x, v.y, v.z);
    private static Vector3 ToVector(V3 v) => new(v.X, v.Y, v.Z);
}
