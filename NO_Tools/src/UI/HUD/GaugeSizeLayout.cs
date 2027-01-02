using System;

namespace NO_Tactitools.UI.HUD;

// Where the parts of a smaller nozzle or wing angle gauge are, in the units and axes of its own object at full size.
// No Unity or game types here: tests/GaugeSizeCheck compiles this file on its own.
public class GaugeSizeLayout {
    // By the name of the object in the game's HUD prefabs, first the flat HUD, then the 3D one. Measured from the pictures in the asset files.
    // Top: highest point of the drawing under the text. Baseline: of the text. TextX: the point of the text that keeps its place on the drawing.
    public static GaugeSizeLayout Of(string gauge) => gauge switch {
        "nozzleGauge" => new(0f, 0f, 40.4f, 51.2f, 0f), // VT-7, EW-25, FS-20
        "wingAngleGauge" => new(5.5f, 9.5f, 67.9f, 89f, 5.5f), // VL-49
        "swingWingGauge" => new(-73f, -14f, 8.8f, 30.4f, -14f), // AB-4, the text ends at the fuselage
        "PhysicalNozzleGauge" => new(0f, 0f, 4.39f, 4.86f, 0f), // VT-7, EW-25
        "PhysicalSwivelDuctGauge" => new(0f, 0f, 0.43f, 0.486f, 0f), // FS-20
        "PhysicalWingAngle" => new(1.5f, -1.5f, 3.9f, 5.04f, 1.5f), // VL-49
        "PhysicalSwingWingAngle" => new(-6f, -2.7f, 0.33f, 1.43f, 0.1f), // AB-4
        _ => null
    };

    public readonly float MiddleX, MiddleY; // of the drawing, over all its angles
    public readonly float Top, Baseline, TextX;

    private GaugeSizeLayout(float middleX, float middleY, float top, float baseline, float textX) =>
        (MiddleX, MiddleY, Top, Baseline, TextX) = (middleX, middleY, top, baseline, textX);

    // Shrinks less than the drawing, so it stays readable.
    public static float TextSize(float size) => (float)Math.Sqrt(size);

    // size: 1 = as in the game.
    public (float x, float y) Drawing(float size, float x, float y) =>
        (MiddleX + size * (x - MiddleX), MiddleY + size * (y - MiddleY));

    // The label, its gap above the drawing does not change.
    public (float x, float y) Label(float size, float x, float y) {
        (float textX, float top) = Drawing(size, TextX, Top);
        return (textX + TextSize(size) * (x - TextX), top + Baseline - Top + TextSize(size) * (y - Baseline));
    }
}
