using System;
using Logic = NO_Tactitools.UI.MFD.CockpitRwrLogic;

namespace NO_Tactitools.UI.HUD;

// Places of the missiles above the small map, in units where the game's own text has the size Text.
// The origin is the right edge of the map, where every row and the plate end, and the middle of the lowest line of the game's text, y goes up.
// No Unity or game types here: tests/HudMissilesCheck compiles this file on its own.
public static class HudMissilesLayout {
    public const float Text = 18f; // also of the lines with the other missiles
    public const float Distance = 36f, TagText = 18f, TagHeight = 25f; // of the nearest missile
    public const float Line = 22f; // between two lines, as in the game
    public const float Bottom = -Logic.TextHeight / 2f * Text; // of the game's text, so it is as far from the map
    public const float MapGap3D = 2f; // from the map to the origin in the 3D HUD, in its units, as the game
    public const float Padding = 6f; // of the dark plate around the nearest missile
    public const float PlateHeight = TagHeight + 2f * Padding;
    private const float Gap = 12f;

    // Middle of the plate with the nearest missile above the lines with the others.
    public static float NearestY(int others) => Bottom + PlateHeight / 2f + others * Line;

    // Middle of a line, the first one is the second nearest missile.
    public static float OtherY(int line, int others) => (others - 1 - line) * Line;

    public static float TagX(string seeker) => -Padding - Logic.TagWidth(seeker, TagText, TagHeight); // left edge

    public static float DistanceX(string seeker) => TagX(seeker) - Gap; // right edge

    public static float PlateWidth(string seeker, string reading) =>
        Logic.DistanceWidth(reading) * Distance - DistanceX(seeker) + Padding;

    // Smaller only where the plate would be wider than the map and leave the screen: long readings from about 125 % text scaling.
    public static float Fit(float scale, string seeker, string reading, float mapWidth) =>
        Math.Min(scale, mapWidth / PlateWidth(seeker, reading));
}
