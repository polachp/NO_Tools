using System;

namespace NO_Tactitools.UI.MFD;

// Where the Cockpit RWR page is in every aircraft and where its parts are on the page.
// No Unity or game types here: tests/CockpitRwrCheck checks every entry against the data of the installed game.
public class CockpitRwrLayout {
    public enum Kind {
        Large, // circle in the middle, the rest in the corners
        Tall, // circle on top, the rest below it
        Split, // two glasses side by side: circle above fuel, missiles above lights
        Wide, // fuel, circle, missiles, lights from left to right
        Narrow // circle, fuel above the missile, lights; no bingo text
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
        new("UH-90 Ibis", Kind.Split, 1f, 76, -41, 431, 290, 20, (290, 293), "TelemetryPanel_L", "TelemetryPanel_R"), // 11.1
        new("CI-22 Cricket", Kind.Tall, 1.026f, 12, -241, 270, 296, 19, null, "MainPanel/EngPanel"), // 18.6
        new("SAH-46 Chicane", Kind.Tall, 0.807f, 276, -30, 214, 281, 14, null, "TelemetryPanel"), // 11.1
        new("SFB-81", Kind.Tall, 0.998f, 94, -106, 188, 340, 15, null, "Engine Panel"), // 13.9
        new("FastBomber1", Kind.Split, 1.001f, 84, -254, 207, 251, 16, (187, 188), "EngPanel/Engine Panel2"), // 15.4, Alkyon AB-4
        new("FS-12 Revoker", Kind.Wide, 0.957f, 86, -97, 415, 131, 18, null, "MainRight/engPanel1"), // 17.9
        new("FS-20 Vortex", Kind.Wide, 1f, 85, -97, 418, 122, 18, null, "MainRight/engPanel1"), // 17.9
        new("VT-7 Vagrant", Kind.Wide, 1.001f, 123, -98, 380, 123, 16, null, "MainRight/engPanel2"), // 15.7
        new("EW-1 Medusa", Kind.Wide, 0.993f, 118, -251, 386, 120, 16, (296, 326), "EngPanel1", "EngPanel2"), // 12.3, EW-25
        new("VL-49 Tarantula", Kind.Wide, 1.041f, 3, -247, 505, 125, 16, (254, 258),
            "TelemetryPanel/TelemetryTurbine_RL", "TelemetryPanel/TelemetryTurbine_RR"), // 12.5
        new("C-75 Mercator", Kind.Wide, 0.98f, 3, -256, 505, 146, 16, (256, 256), // the second glass is below the first
            "TelemetryPanel/TelemetryTurbine_FL (2)", "TelemetryPanel/TelemetryTurbine_FL (3)"), // 12.5
        new("KR-67 Ifrit", Kind.Narrow, 0.942f, 258, 133, 251, 117, 14, null, "EnginePanel") // 11.7
    };

    public readonly string Aircraft; // AircraftParameters.aircraftName, not always the name the player sees
    public readonly Kind Shape;
    public readonly string[] Panels; // hidden panels, paths under the Canvas of the TacScreen
    public readonly float Stretch;
    public readonly float CenterX, CenterY; // of the page in canvas units

    // Page units have the same size in both directions on the glass: canvas units, the horizontal ones times Stretch.
    // Positions on the page are from its middle, y up; texts by the middle of their line.
    public readonly float Width, Height, Text;
    public readonly float CircleX, CircleY, Radius; // of the outer ring
    public readonly float FuelX, FuelY, ValueY, CaptionY, LimitY; // LimitY: second line of the caption in Wide
    public readonly bool FuelOnRight; // FuelX is the right end of the text
    public readonly float ValueText;
    public readonly int Missiles; // number of missiles in the list
    public readonly float MissileX, MissileY, MissileLine, MissileStep, MissileText; // MissileX: right end
    public readonly bool MissileOnOneLine;
    // LOCK, the name and the distance under each other. LockX: left edge, LockY: LOCK, LockText: 0 = no free place.
    public readonly float LockX, LockY, LockLine, LockText;
    public readonly float LightX, LightY, LightStepX, LightStepY, LightWidth, LightHeight; // LightX: left edge

    private CockpitRwrLayout(string aircraft, Kind shape, float stretch, float left, float bottom, float width,
        float height, float text, (float from, float to)? seam, params string[] panels) {
        Aircraft = aircraft;
        Shape = shape;
        Panels = panels;
        Stretch = stretch;
        (CenterX, CenterY) = (left + width / 2f, bottom + height / 2f);
        width *= stretch;
        (Width, Height, Text) = (width, height, text);
        float right = width / 2f, top = height / 2f;
        (float firstEnd, float secondStart) = seam is { } s1 ? ((s1.from - CenterX) * stretch, (s1.to - CenterX) * stretch) : (0f, 0f);
        ValueText = MissileText = text;

        if (shape == Kind.Large) {
            float s = text / 18f; // everything in proportion to the page of the Compass
            Radius = CockpitRwrLogic.OuterRing * s;
            (FuelX, FuelY, ValueY, CaptionY, ValueText) = (-184 * s, -58 * s, -81 * s, -105 * s, 24 * s);
            (Missiles, MissileX, MissileY, MissileLine, MissileStep, MissileText) =
                (3, 184 * s, 108 * s, 19 * s, 42 * s, 20 * s);
            (LightX, LightY, LightStepY, LightWidth, LightHeight) = (132 * s, -41 * s, -32 * s, 52 * s, 26 * s);
            (LockX, LockY, LockLine, LockText) = (FuelX, 93 * s, 15 * s, 16.1f * s); // below RWR
            return;
        }

        LightWidth = 2.4f * text + 6f;
        LightHeight = 1.4f * text;
        ValueText = 1.35f * text;

        if (shape == Kind.Tall) {
            const float margin = 6f;
            float line = 1.25f * text;
            LightX = -right + margin;
            LightY = -top + margin + LightHeight / 2f;
            LightStepX = (width - 2f * margin) / 3f;
            FuelX = -right + margin;
            CaptionY = LightY + LightHeight / 2f + 3f + line / 2f;
            ValueY = CaptionY + line;
            FuelY = ValueY + line;
            (Missiles, MissileX, MissileY, MissileStep, MissileOnOneLine) = (3, right - margin, FuelY, line, true);
            float bottomOfCircle = FuelY + line / 2f;
            float full = Math.Min((top - margin - bottomOfCircle) / 2f, right - margin);
            CircleY = top - margin - full;
            Radius = full / CockpitRwrLogic.WithTicks;
            // Above the fuel, LOCK beside the circle and the name below it; no place in the Cricket.
            if (CircleY - full > FuelY + 2.7f * text)
                (LockX, LockY, LockLine, LockText) = (FuelX, FuelY + 3.45f * text, 1.15f * text, text);
            return;
        }

        if (shape == Kind.Split) {
            float first = (firstEnd - right) / 2f, second = (secondStart + right) / 2f; // middles of the glasses
            float line = 1.25f * text;
            float full = Math.Min((firstEnd + right) / 2f - 4f, (height - 3f * line - 15f) / 2f);
            Radius = full / CockpitRwrLogic.WithTicks;
            (CircleX, CircleY) = (first, top - 5f - full);
            FuelX = first - 2.7f * text; // the caption in the middle
            ValueY = (CircleY - full - top) / 2f; // middle of the rest of the glass
            (FuelY, CaptionY) = (ValueY + line, ValueY - line);
            float end = firstEnd - 5f; // of the first glass
            LockText = 0.7f * text;
            if (FuelX + 2.4f * ValueText + 6f * LockText + 5f <= end) // right of the fuel
                (LockX, LockY, LockLine) = (end - 6f * LockText, FuelY + 0.45f * text, 0.8f * text);
            else // between the circle and the fuel
                (LockX, LockY, LockLine, LockText) = (first - 2.9f * text, (CircleY - full + FuelY) / 2f + 1.16f * text, 0.97f * text, 0.97f * text);
            MissileText = 1.2f * text;
            (Missiles, MissileX, MissileY) = (3, second + 1.8f * MissileText, top - 5f - MissileText / 2f);
            (MissileLine, MissileStep) = (MissileText, 2.3f * MissileText);
            LightX = second - LightWidth / 2f;
            LightStepY = -1.75f * text;
            LightY = -top + 5f + LightHeight / 2f - 2f * LightStepY;
            return;
        }

        float whole = top - 5f;
        Radius = whole / CockpitRwrLogic.WithTicks;
        LightX = right - 6f - LightWidth;
        LightStepY = -1.75f * text;
        LightY = -LightStepY;
        MissileX = LightX - 8f;
        MissileLine = 1.1f * text;
        if (shape == Kind.Wide) {
            // On its own glass between the fuel ("100%") and the seam, otherwise a little left of the middle.
            CircleX = seam == null ? -0.05f * width : (-right + 8f + 2.4f * ValueText + firstEnd) / 2f;
            (FuelX, FuelY, ValueY, CaptionY, LimitY) =
                (-right + 8f, 2.25f * text, 0.75f * text, -0.85f * text, -2f * text);
            (Missiles, MissileY, MissileStep) = (2, 1.7f * text, 2.7f * text);
            // On the second glass, the distance left of the first missile. No place on a single glass.
            if (seam != null)
                (LockX, LockY, LockLine, LockText) = (secondStart + 12f, MissileY + 1.64f * text, 0.82f * text, 0.82f * text);
        }
        else {
            CircleX = -right + 5f + whole;
            (FuelOnRight, FuelX, FuelY, ValueY) = (true, MissileX, 2f * text, 0.55f * text);
            (Missiles, MissileY) = (1, -1.2f * text);
        }
    }
}
