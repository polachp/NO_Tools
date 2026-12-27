using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace NO_Tactitools.UI.MFD;

// What the Cockpit RWR shows, when the SA hold changes and when the bingo voice speaks. No Unity or game types here: tests/CockpitRwrCheck compiles this file on its own.
public static class CockpitRwrLogic {
    public const float OuterRing = 105f, MiddleRing = 72f, InnerRing = 40f; // canvas units on the page of the Compass
    public const float WithTicks = 1.067f; // radius with the ticks / OuterRing
    public const float SymbolLife = 4f; // seconds, as RadarWarning.RadarWarningIcon of the game
    public const float CloseMissile = 5000f; // m

    public enum Light { Off, On, Blink, Warning }

    // Middle of the band between two rings: the distance from the center is the danger, not a range.
    public static float SymbolRadius(bool tracked) =>
        tracked ? (InnerRing + MiddleRing) / 2f : (MiddleRing + OuterRing) / 2f;

    // samMissile: name of the missile of a SAM, null for any other unit.
    public static string Symbol(bool known, bool isAircraft, string unitName, string code, string samMissile) {
        if (!known) return "U";
        Match m = isAircraft ? Regex.Match(unitName ?? "", @"\d+") // KR-67 Ifrit -> 67
            : Regex.Match(samMissile ?? "", @"[A-Z]*\d+"); // StratoLance R9 -> R9, RAM-45 -> 45
        if (m.Success) return m.Value;
        return string.IsNullOrEmpty(code) ? "U" : code;
    }

    // Letters in the symbol of a missile, by MissileSeeker.GetSeekerType of the game.
    public static string MissileSymbol(string seeker) => seeker switch {
        "IR" => "IR",
        "ARH" or "SARH" => "RH",
        "Optical" => "OP",
        _ => "M"
    };

    public const int LongestName = 10; // characters, the room CockpitRwrLayout keeps: BOLTSTRIKE

    // First word written as a name: T9K41 Boltstrike -> BOLTSTRIKE, Shard Class Corvette -> SHARD.
    public static string ShortName(bool known, string unitName, string code) {
        if (!known) return "UNKNOWN";
        Match m = Regex.Match(unitName ?? "", @"\b[A-Z][a-z]\w*");
        string name = m.Success ? m.Value : unitName;
        if (string.IsNullOrEmpty(name) || name.Length > LongestName) name = code;
        return string.IsNullOrEmpty(name) ? "UNKNOWN" : name.ToUpperInvariant();
    }

    // The distance is null for units your side does not know, they come after all others.
    public static T NearestLock<T>(IEnumerable<T> locks, Func<T, float?> distance) =>
        locks.OrderBy(l => distance(l) ?? float.MaxValue).FirstOrDefault();

    // Closer to the center the closer it is, never outside the inner ring.
    public static float MissileRadius(float distance) =>
        16f + (InnerRing - 16f) * Math.Min(distance / 10000f, 1f);

    public static List<T> Nearest<T>(IEnumerable<T> missiles, int count, Func<T, float> distance) =>
        missiles.OrderBy(distance).Take(count).ToList();

    public static bool HasEvasionLine(string seeker) => seeker is "ARH" or "SARH"; // as ThreatItem.FoundIcon

    // Horizontal angle from the nose in radians, clockwise.
    public static float Bearing(float x, float z, float noseX, float noseZ) =>
        (float)(Math.Atan2(x, z) - Math.Atan2(noseX, noseZ));

    // Horizontal direction of the game's notch line (ThreatItem.AlignNotchLine): e x (e x v), written out.
    // e = from the aircraft to the evasion point, v = velocity of the aircraft.
    public static (float x, float z) Notch(float ex, float ey, float ez, float vx, float vy, float vz) {
        float ev = ex * vx + ey * vy + ez * vz, ee = ex * ex + ey * ey + ez * ez;
        return (ex * ev - vx * ee, ez * ev - vz * ee);
    }

    public static Light Gear(bool down, bool moving, bool tooFast) =>
        moving ? Light.Blink : !down ? Light.Off : tooFast ? Light.Warning : Light.On;

    // After a press of the button: only a target camera on the display can start a hold.
    public static bool NextHold(bool held, bool cameraOn) => !held && cameraOn;

    // Fuel in percent. previous: null = first reading of the aircraft. A limit moved above the fuel is not a fall.
    public static bool BingoNow(int? previous, int percent, int limit) =>
        limit > 0 && previous > limit && percent <= limit;

    public static bool BlinkOn(float time) => time % 0.6f < 0.3f;
}
