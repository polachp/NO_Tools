using System;
using Logic = NO_Tactitools.UI.MFD.CockpitRwrLogic;

namespace NO_Tactitools.UI.MFD;

// Where the Cockpit RWR page is in every aircraft and where its parts are on the page.
// No Unity or game types here: tests/CockpitRwrCheck checks every entry against the data of the installed game.
public class CockpitRwrLayout {
    public enum Kind {
        Large, // circle in the middle, the rest in the corners
        Tall, // circle on top, the rest below it
        Split, // two glasses side by side: circle above missiles, lock above lights
        Wide, // missiles, circle, lock, lights from left to right
        Narrow // missiles, circle, lock above lights
    }

    // One entry per aircraft. An aircraft without an entry keeps its original display.
    // Stretch: width / height of one canvas unit on the glass, from the texture coordinates of the display's mesh.
    // Left, bottom, width and height in canvas units from the middle of the 1024x512 picture.
    // Text: not smaller than the smallest text of the hidden panels (the number in the comment).
    // Seam: where the picture goes from one glass to the next, no part of the page may cross it.
    public static readonly CockpitRwrLayout[] All = {
        new("T/A-30 Compass", Kind.Large, 1f, 123, -98, 380, 246, 18, null, "MainRight/EngPanel"), // 15.7
        new("A-19 Brawler", Kind.Large, 1.005f, 123, -98, 380, 241, 17.6f, null,
            "MainRight/engPanel1", "MainRight/engPanel2"), // 15.7
        new("VT-7 Vagrant", Kind.Large, 1.001f, 123, -98, 380, 241, 17.6f, null,
            "MainRight/engPanel2", "MainRight/nozzleGauge"), // 15.7
        new("UH-90 Ibis", Kind.Split, 1f, 76, -41, 431, 290, 20, (290, 293), "TelemetryPanel_L", "TelemetryPanel_R"), // 11.1
        new("CI-22 Cricket", Kind.Tall, 1.026f, 12, -241, 270, 296, 19, null, "MainPanel/EngPanel"), // 18.6
        new("SAH-46 Chicane", Kind.Tall, 0.807f, 276, -30, 214, 281, 14, null, "TelemetryPanel"), // 11.1
        new("SFB-81", Kind.Tall, 0.998f, 94, -106, 188, 340, 15, null, "Engine Panel"), // 13.9
        new("FastBomber1", Kind.Split, 1.001f, 84, -254, 207, 251, 16, (187, 188), "EngPanel/Engine Panel2"), // 15.4, Alkyon AB-4
        new("FS-12 Revoker", Kind.Wide, 0.957f, 86, -97, 415, 131, 18, null, "MainRight/engPanel1"), // 17.9
        new("FS-20 Vortex", Kind.Wide, 1f, 85, -97, 418, 122, 18, null, "MainRight/engPanel1"), // 17.9
        new("EW-1 Medusa", Kind.Wide, 0.993f, 118, -251, 386, 120, 16, (296, 326), "EngPanel1", "EngPanel2"), // 12.3, EW-25
        new("VL-49 Tarantula", Kind.Wide, 1.041f, 3, -247, 505, 125, 16, (254, 258),
            "TelemetryPanel/TelemetryTurbine_RL", "TelemetryPanel/TelemetryTurbine_RR"), // 12.5
        new("C-75 Mercator", Kind.Wide, 0.98f, 3, -256, 505, 146, 16, (256, 256), // the second glass is below the first
            "TelemetryPanel/TelemetryTurbine_FL (2)", "TelemetryPanel/TelemetryTurbine_FL (3)"), // 12.5
        new("KR-67 Ifrit", Kind.Narrow, 0.942f, 258, 133, 251, 117, 14, null, "EnginePanel") // 11.7
    };

    public readonly string Aircraft; // AircraftParameters.aircraftName, not always the name the player sees
    public readonly string[] Panels; // hidden panels, paths under the Canvas of the TacScreen
    public readonly float Stretch;
    public readonly float CenterX, CenterY; // of the page in canvas units

    // Page units have the same size in both directions on the glass: canvas units, the horizontal ones times Stretch.
    // Positions on the page are from its middle, y up; texts by the middle of their line.
    public readonly float Width, Height, Text;
    public readonly float CircleX, CircleY, Radius; // of the outer ring
    // The nearest missile: a large distance, its type tag below or beside it, and lines with the other missiles below.
    // Texts are the largest sizes, DistanceAt and OtherText make them smaller where the reading does not fit.
    public readonly float MissileX, DistanceTop, DistanceText; // MissileX: left edge
    public readonly float TagX, TagY, TagHeight, TagText; // TagX: left edge
    public const int Others = 2; // number of lines
    public readonly float OtherY, OtherLine;
    private readonly float _otherText, _distanceEnd, _otherEnd; // right ends
    // LOCK, the name and the distance under each other. LockX: right end, LockY: LOCK.
    public readonly float LockX, LockY, LockLine, LockText;
    public readonly float LightX, LightY, LightStepX, LightStepY, LightWidth, LightHeight; // LightX: left edge

    // Middle of the SA HOLD label in canvas units and its text: the free column under the labels of the game's four
    // buttons, left of the radar. In the Cricket the radar is at the edge: between the clock and the engine panel.
    public static (float x, float y, float text) SaHold(string aircraft) =>
        aircraft == "CI-22 Cricket" ? (146f, 94f, 19f) : (-468f, -80f, 14f);

    private CockpitRwrLayout(string aircraft, Kind shape, float stretch, float left, float bottom, float width,
        float height, float text, (float from, float to)? seam, params string[] panels) {
        Aircraft = aircraft;
        Panels = panels;
        Stretch = stretch;
        (CenterX, CenterY) = (left + width / 2f, bottom + height / 2f);
        width *= stretch;
        (Width, Height, Text) = (width, height, text);
        float right = width / 2f, top = height / 2f;
        (float firstEnd, float secondStart) = seam is { } s1 ? ((s1.from - CenterX) * stretch, (s1.to - CenterX) * stretch) : (0f, 0f);
        LockText = 0.8f * text;
        TagText = 0.9f * text;
        TagHeight = 1.3f * text;

        if (shape == Kind.Large) {
            float s = text / 18f; // everything in proportion to the page of the Compass
            Radius = Logic.OuterRing * s;
            (MissileX, DistanceTop, DistanceText) = (-186 * s, 118 * s, 46 * s);
            (TagX, TagY, TagHeight, TagText) = (MissileX, 62 * s, 27 * s, 19 * s);
            (OtherY, OtherLine, _otherText) = (29 * s, 18 * s, 15 * s);
            (LightX, LightY, LightStepY, LightWidth, LightHeight) = (132 * s, -41 * s, -32 * s, 52 * s, 26 * s);
            (LockX, LockY, LockLine, LockText) = (184 * s, 108 * s, 18 * s, 16 * s);
            return;
        }

        LightWidth = 2.4f * text + 6f;
        LightHeight = 1.4f * text;

        if (shape == Kind.Tall) {
            const float margin = 6f;
            float line = 1.25f * text;
            LightX = -right + margin;
            LightY = -top + margin + LightHeight / 2f;
            LightStepX = (width - 2f * margin) / 3f;
            float first = LightY + LightHeight / 2f + 3f + 2.5f * line; // first of three lines
            (LockX, LockY, LockLine) = (right - margin, first, line);
            float bottomOfCircle = first + line / 2f;
            float full = Math.Min((top - margin - bottomOfCircle) / 2f, right - margin);
            CircleY = top - margin - full;
            Radius = full / Logic.WithTicks;
            bool beside = width > 250f; // room for the tag between the distance and the lock
            (MissileX, DistanceText, _otherText, OtherLine) = (-right + margin, 2f * text, 0.8f * text, text);
            _otherEnd = LockX - 6f * LockText - 4f;
            OtherY = bottomOfCircle - 3f * line + 1f + Logic.TextHeight / 2f * _otherText + OtherLine;
            // Up to the circle at most: the narrow displays have free room below it.
            float needed = Logic.TextHeight * (DistanceText + _otherText / 2f) + (beside ? 0f : TagHeight + 5f) + 7f;
            DistanceTop = Math.Min(CircleY - full - 2f, OtherY + needed);
            (TagX, TagY, _distanceEnd) = PlaceTag(beside, _otherEnd, DistanceTop);
            return;
        }

        if (shape == Kind.Split) {
            float first = (firstEnd - right) / 2f, second = (secondStart + right) / 2f; // middles of the glasses
            float full = Math.Min((firstEnd + right) / 2f - 4f, (height - 3.75f * text - 15f) / 2f);
            Radius = full / Logic.WithTicks;
            (CircleX, CircleY) = (first, top - 5f - full);
            // The missiles in the middle of the rest of the glass, the tag beside the distance only where it fits.
            bool beside = firstEnd + right > 180f;
            (MissileX, DistanceText, _otherText, OtherLine) = (5f - right, (beside ? 2.2f : 2.4f) * text, 0.8f * text, 0.95f * text);
            float block = Logic.TextHeight * (DistanceText + _otherText) + 2f * OtherLine + (beside ? 0f : TagHeight + 5f);
            DistanceTop = (CircleY - full - top + block) / 2f;
            _otherEnd = firstEnd - 5f;
            (TagX, TagY, _distanceEnd) = PlaceTag(beside, _otherEnd, DistanceTop);
            OtherY = DistanceTop - block + Logic.TextHeight / 2f * _otherText + OtherLine;
            LockText = 0.96f * text;
            (LockX, LockY, LockLine) = (second + 3f * LockText, top - 5f - LockText / 2f, 1.15f * LockText);
            LightX = second - LightWidth / 2f;
            LightStepY = -1.75f * text;
            LightY = -top + 5f + LightHeight / 2f - 2f * LightStepY;
            return;
        }

        float whole = top - 5f;
        Radius = whole / Logic.WithTicks;
        LightX = right - 6f - LightWidth;
        LightStepY = -1.75f * text;
        bool narrow = shape == Kind.Narrow;
        LightY = narrow ? -top + 5f + LightHeight / 2f - 2f * LightStepY : -LightStepY;
        (LockX, LockLine) = (narrow ? right - 6f : LightX - 8f, 1.15f * LockText);
        LockY = narrow ? top - 4f - LockText / 2f : 1.7f * text;
        // Between the missiles and the end of the glass, or the lock on the same glass.
        MissileX = -right + 4f;
        CircleX = (MissileX + 3.6f * text + (seam == null ? LockX - 6f * LockText : firstEnd)) / 2f;
        // The other missiles in the corner, where the circle leaves the most room. 6 = the glass of the EW-1 has cut corners.
        (DistanceTop, DistanceText, _otherText, OtherLine) = (top - 6f, 2f * text, 0.8f * text, text);
        (TagX, TagY, _) = PlaceTag(false, 0f, DistanceTop);
        OtherY = 6f - top + Logic.TextHeight / 2f * _otherText + OtherLine;
    }

    private (float x, float y, float distanceEnd) PlaceTag(bool beside, float end, float distanceTop) {
        float x = end - Logic.TagWidth("SARH", TagText, TagHeight), height = Logic.TextHeight * DistanceText;
        return beside ? (x, distanceTop - height / 2f, x - 5f) : (MissileX, distanceTop - height - 5f - TagHeight / 2f, end);
    }

    // Size and middle of the line for the distance of the nearest missile.
    public (float size, float y) DistanceAt(string reading) {
        float size = DistanceText;
        while (Logic.DistanceWidth(reading) * size > Room(DistanceTop, Logic.TextHeight * size, _distanceEnd)) size -= 0.5f;
        return (size, DistanceTop - Logic.TextHeight / 2f * size);
    }

    // Text size for one of the other missiles.
    public float OtherText(int line, string text) {
        float height = Logic.TextHeight * _otherText;
        float room = Room(OtherY - line * OtherLine + height / 2f, height, _otherEnd);
        return Math.Min(_otherText, room / (Logic.CharWidth * text.Length));
    }

    // Width from MissileX to the circle, or to end beside which there is no circle.
    private float Room(float top, float height, float end) {
        float y = Math.Max(0f, Math.Max(CircleY - top, top - height - CircleY));
        float circle = Radius * Logic.WithTicks, gap = circle + 3f;
        return (y >= circle ? end : CircleX - (float)Math.Sqrt(gap * gap - y * y)) - MissileX;
    }
}
