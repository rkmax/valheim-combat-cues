using System;
using System.Globalization;
using System.IO;
using BepInEx;
using UnityEngine;

namespace CombatCues;

/// <summary>
/// Appends combat timing events to BepInEx/CombatCues/timings.csv, one row per event, for measuring
/// melee wind-ups, roll invincibility and how cues line up with real hits.
/// Columns: time (s since start), event, actor, detail, a, b, c.
/// </summary>
internal static class CombatLog
{
    private static StreamWriter _out;
    private static bool _failed;

    internal static void Write(string evt, string actor, string detail, float a = float.NaN, float b = float.NaN,
        float c = float.NaN)
    {
        if (!Plugin.TimingLog.Value || !Open())
            return;
        _out.WriteLine(string.Join(",", Time.time.ToString("0.000", CultureInfo.InvariantCulture), evt,
            Clean(actor), Clean(detail), Num(a), Num(b), Num(c)));
    }

    private static bool Open()
    {
        if (_out != null)
            return true;
        if (_failed)
            return false;
        try
        {
            string dir = Path.Combine(Paths.BepInExRootPath, "CombatCues");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "timings.csv");
            bool fresh = !File.Exists(path);
            _out = new StreamWriter(path, append: true) { AutoFlush = true };
            if (fresh)
                _out.WriteLine("time,event,actor,detail,a,b,c");
            _out.WriteLine($"{Time.time.ToString("0.000", CultureInfo.InvariantCulture)},session,,{DateTime.Now:s},,,");
            return true;
        }
        catch (Exception e)
        {
            _failed = true;
            Plugin.Log.LogWarning($"Timing log disabled: {e.Message}");
            return false;
        }
    }

    private static string Clean(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace(',', ';');

    private static string Num(float v) => float.IsNaN(v) ? "" : v.ToString("0.000", CultureInfo.InvariantCulture);
}
