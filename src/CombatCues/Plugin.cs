using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CombatCues;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "rkmax.combatcues";
    public const string Name = "CombatCues";
    public const string Version = "1.0.1";

    internal static ManualLogSource Log;

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<float> ReactionMs;
    internal static ConfigEntry<bool> AdaptReaction;
    internal static ConfigEntry<float> DodgeInvulnDelayMs;
    internal static ConfigEntry<float> WarnSeconds;
    internal static ConfigEntry<float> PulseMs;
    internal static ConfigEntry<float> IconSize;
    internal static ConfigEntry<bool> ShowDirection;
    internal static ConfigEntry<Color> ParryColor;
    internal static ConfigEntry<Color> RollColor;
    internal static ConfigEntry<bool> TimingLog;

    private void Awake()
    {
        Log = Logger;
        Enabled = Config.Bind("General", "Enabled", true, "Shows parry and roll cues for incoming projectiles and melee swings.");

        ReactionMs = Config.Bind("Timing", "ReactionMs", 300f,
            new ConfigDescription("Your reaction time to the cue, in ms. The cue fires this much earlier so your " +
                "press lands in the game's window.", new AcceptableValueRange<float>(100f, 800f)));
        AdaptReaction = Config.Bind("Timing", "AdaptReaction", true,
            "Learns your real reaction time from how long you take to block or roll after each cue.");
        DodgeInvulnDelayMs = Config.Bind("Timing", "DodgeInvulnDelayMs", 100f,
            new ConfigDescription("Time from pressing roll to becoming invincible. A first guess: the timing log " +
                "measures it (dodge_invuln rows).", new AcceptableValueRange<float>(0f, 500f)));
        WarnSeconds = Config.Bind("Timing", "WarnSeconds", 1f,
            new ConfigDescription("How long before the cue a dim warning shows.", new AcceptableValueRange<float>(0f, 3f)));

        PulseMs = Config.Bind("Icon", "PulseMs", 120f,
            new ConfigDescription("Length of the pulse when it is time to press.", new AcceptableValueRange<float>(50f, 400f)));
        IconSize = Config.Bind("Icon", "IconSize", 30f,
            new ConfigDescription("Icon size in pixels at 1080p; follows the game's GUI scale.",
                new AcceptableValueRange<float>(12f, 80f)));
        ShowDirection = Config.Bind("Icon", "ShowDirection", true,
            "Shows a small pointer on the icon's edge toward where the threat comes from, relative to the camera.");
        ParryColor = Config.Bind("Icon", "ParryColor", new Color(0.27f, 0.86f, 0.94f, 1f), "Colour of the parry cue.");
        RollColor = Config.Bind("Icon", "RollColor", new Color(0.72f, 0.47f, 1f, 1f), "Colour of the roll cue.");

        TimingLog = Config.Bind("Debug", "TimingLog", false,
            "Writes combat timing events to BepInEx/CombatCues/timings.csv: enemy attacks, hits on you, cues, " +
            "your blocks and rolls, roll invincibility.");

        new Harmony(Guid).PatchAll();
    }

    private void Update()
    {
        Player p = Player.m_localPlayer;
        Threats.Tick(p);
        Melee.Tick(p);
        Cue.Tick(p);
        Dodges.Tick(p);
    }
}
