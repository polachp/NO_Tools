using System;
using System.Globalization;

namespace NO_Tactitools.UI.HUD;

// The time of fall of a bomb from its release, never longer than the real one, and its text beside the arming time.
// No Unity or game types here: tests/BombArmingCheck compares it with simulated falls.
public static class BombArmingLogic {
    private const float Gravity = 9.81f;
    private const float Margin = 0.1f; // frames until the release and the steps of the game's physics
    private const float ClimbLoss = 0.1f; // drag shortens a fall that starts with a climb by up to 8 % of the time of the climb

    // height: of the bomb above the hit. climb: speed of the aircraft upward.
    // The bomb first moves along its rack for rackTime with rackClimb (upward, relative to the aircraft). Its fuse starts after that.
    public static float FallTime(float height, float climb, float rackTime, float rackClimb) {
        climb += rackClimb;
        height += climb * rackTime;
        if (height <= 0f) return 0f;
        float time = (climb + (float)Math.Sqrt(climb * climb + 2f * Gravity * height)) / Gravity;
        return Math.Max(0f, time - Math.Max(0f, climb) / Gravity * ClimbLoss - Margin);
    }

    // Rounded down, so the text never shows the arming time before it is reached.
    private static float Shown(float fall) => (float)Math.Floor(fall * 10f) / 10f;

    public static string Text(float fall, float arm) => string.Format(CultureInfo.InvariantCulture, "ToF {0:F1}/{1:F1}", Shown(fall), arm);

    public static bool TooLow(float fall, float arm) => Shown(fall) < arm;
}
