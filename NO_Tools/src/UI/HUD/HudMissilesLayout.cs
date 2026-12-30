using Logic = NO_Tactitools.UI.MFD.CockpitRwrLogic;

namespace NO_Tactitools.UI.HUD;

// Places of the missiles above the small map, in units where the game's own text has the size Text.
// The origin is the left edge of the map and the middle of the lowest line of the game's text, y goes up.
// No Unity or game types here: tests/HudMissilesCheck compiles this file on its own.
public static class HudMissilesLayout {
    public const float Text = 18f; // also of the lines with the other missiles
    public const float Distance = 36f, TagText = 18f, TagHeight = 25f; // of the nearest missile
    public const float Line = 22f; // between two lines, as in the game
    public const float Bottom = -Logic.TextHeight / 2f * Text; // of the game's text, so it is as far from the map
    private const float Gap = 6f;

    // Middle of the row with the nearest missile above the lines with the others.
    public static float NearestY(int others) => Bottom + TagHeight / 2f + others * Line;

    // Middle of a line, the first one is the second nearest missile.
    public static float OtherY(int line, int others) => (others - 1 - line) * Line;

    public static float TagX(string reading) => Logic.DistanceWidth(reading) * Distance + Gap; // left edge
}
