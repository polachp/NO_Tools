using System;

namespace NO_Tactitools.UI.MFD;

// Where the Cockpit RWR page is in every aircraft and where its parts are on the page.
// No Unity or game types here: tests/CockpitRwrCheck checks every entry against the data of the installed game.
public class CockpitRwrLayout {
    public enum Kind {
        Large, // circle in the middle, the rest in the corners
        Tall, // circle on top, the rest below it
        Wide, // fuel, circle, missiles, lights from left to right
        Narrow // circle, fuel above the missile, lights; no bingo text
    }

    // One entry per aircraft. An aircraft without an entry keeps its original display.
    // Left, bottom, width and height in canvas units from the middle of the 1024x512 display.
    // Text: not smaller than the smallest text of the hidden panels (the number in the comment).
    public static readonly CockpitRwrLayout[] All = {
        new("T/A-30 Compass", Kind.Large, 123, -98, 380, 246, 18, "MainRight/EngPanel"), // 15.7
        new("A-19 Brawler", Kind.Large, 123, -98, 380, 241, 17.6f, "MainRight/engPanel1", "MainRight/engPanel2"), // 15.7
        new("UH-90 Ibis", Kind.Large, 76, -42, 430, 291, 20, "TelemetryPanel_L", "TelemetryPanel_R"), // 11.1
        new("CI-22 Cricket", Kind.Tall, 12, -241, 270, 296, 19, "MainPanel/EngPanel"), // 18.6
        new("SAH-46 Chicane", Kind.Tall, 276, -30, 214, 281, 14, "TelemetryPanel"), // 11.1
        new("SFB-81", Kind.Tall, 94, -106, 188, 340, 15, "Engine Panel"), // 13.9
        new("FastBomber1", Kind.Tall, 84, -254, 208, 253, 16, "EngPanel/Engine Panel2"), // 15.4, Alkyon AB-4
        new("FS-12 Revoker", Kind.Wide, 86, -97, 415, 131, 18, "MainRight/engPanel1"), // 17.9
        new("FS-20 Vortex", Kind.Wide, 85, -97, 418, 122, 18, "MainRight/engPanel1"), // 17.9
        new("VT-7 Vagrant", Kind.Wide, 123, -98, 380, 123, 16, "MainRight/engPanel2"), // 15.7
        new("EW-1 Medusa", Kind.Wide, 123, -250, 378, 120, 16, "EngPanel1", "EngPanel2"), // 12.3, EW-25
        new("VL-49 Tarantula", Kind.Wide, 3, -250, 505, 125, 16,
            "TelemetryPanel/TelemetryTurbine_RL", "TelemetryPanel/TelemetryTurbine_RR"), // 12.5
        new("C-75 Mercator", Kind.Wide, 3, -256, 505, 146, 16,
            "TelemetryPanel/TelemetryTurbine_FL (2)", "TelemetryPanel/TelemetryTurbine_FL (3)"), // 12.5
        new("KR-67 Ifrit", Kind.Narrow, 257, 135, 254, 118, 14, "EnginePanel") // 11.7
    };

    public readonly string Aircraft; // AircraftParameters.aircraftName, not always the name the player sees
    public readonly Kind Shape;
    public readonly string[] Panels; // hidden panels, paths under the Canvas of the TacScreen
    public readonly float Left, Bottom, Width, Height, Text;

    // Positions on the page from its middle, y up; texts by the middle of their line.
    public readonly float CircleX, CircleY, Radius; // of the outer ring
    public readonly float FuelX, FuelY, ValueY, CaptionY, LimitY; // LimitY: second line of the caption in Wide
    public readonly bool FuelOnRight; // FuelX is the right end of the text
    public readonly float ValueText;
    public readonly int Missiles; // number of missiles in the list
    public readonly float MissileX, MissileY, MissileLine, MissileStep, MissileText; // MissileX: right end
    public readonly bool MissileOnOneLine;
    public readonly float LightX, LightY, LightStepX, LightStepY, LightWidth, LightHeight; // LightX: left edge

    private CockpitRwrLayout(string aircraft, Kind shape, float left, float bottom, float width, float height,
        float text, params string[] panels) {
        Aircraft = aircraft;
        Shape = shape;
        Panels = panels;
        (Left, Bottom, Width, Height, Text) = (left, bottom, width, height, text);
        float right = width / 2f, top = height / 2f;
        ValueText = MissileText = text;

        if (shape == Kind.Large) {
            float s = text / 18f; // everything in proportion to the page of the Compass
            Radius = CockpitRwrLogic.OuterRing * s;
            (FuelX, FuelY, ValueY, CaptionY, ValueText) = (-184 * s, -58 * s, -81 * s, -105 * s, 24 * s);
            (Missiles, MissileX, MissileY, MissileLine, MissileStep, MissileText) =
                (3, 184 * s, 108 * s, 19 * s, 42 * s, 20 * s);
            (LightX, LightY, LightStepY, LightWidth, LightHeight) = (132 * s, -41 * s, -32 * s, 52 * s, 26 * s);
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
            CircleX = -0.05f * width;
            (FuelX, FuelY, ValueY, CaptionY, LimitY) =
                (-right + 8f, 2.25f * text, 0.75f * text, -0.85f * text, -2f * text);
            (Missiles, MissileY, MissileStep) = (2, 1.7f * text, 2.7f * text);
        }
        else {
            CircleX = -right + 5f + whole;
            (FuelOnRight, FuelX, FuelY, ValueY) = (true, MissileX, 2f * text, 0.55f * text);
            (Missiles, MissileY) = (1, -1.2f * text);
        }
    }
}
