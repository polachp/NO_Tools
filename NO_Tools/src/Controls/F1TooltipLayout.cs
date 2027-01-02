using System;

namespace NO_Tactitools.Controls;

// Where the description of a setting is beside the F1 window, in pixels of the screen from its top left corner.
// No Unity or game types here: tests/F1TooltipCheck compiles this file on its own.
public static class F1TooltipLayout {
    public const float Width = 320f, Gap = 10f;

    // To the right of the window, else to the left; null = no room on either side.
    public static float? X(float windowLeft, float windowRight, float screenWidth) =>
        windowRight + Gap + Width <= screenWidth ? windowRight + Gap
        : windowLeft - Gap - Width >= 0f ? windowLeft - Gap - Width : null;

    // The first line is level with the clicked name, higher when the text would not end on the screen.
    public static float Y(float row, float height, float screenHeight) =>
        Math.Max(0f, Math.Min(row - 5f, screenHeight - height));

    // Without room beside the window: in the window under the clicked name, or above it when there is no room below.
    public static float YInside(float row, float height, float windowHeight) =>
        row + 25f + height <= windowHeight ? row + 25f : Math.Max(0f, row - height);
}
