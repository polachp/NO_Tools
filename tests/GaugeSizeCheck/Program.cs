// Checks the places of the smaller nozzle and wing angle gauge, without Unity and the game. Exit code 1 = failed.
using System;
using System.Globalization;
using NO_Tactitools.UI.HUD;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
int failed = 0;
void Check(bool ok, string what) {
    if (ok) return;
    failed++;
    Console.WriteLine("FAILED " + what);
}
bool Same(float a, float b) => MathF.Abs(a - b) < 0.001f * (1f + MathF.Abs(b));

// Places of the labels in the game (asset values).
foreach ((string name, float x, float y) in new[] {
    ("nozzleGauge", -49.8f, 57.5f), ("nozzleGauge", -45.2f, 63.3f), ("wingAngleGauge", -35.1f, 95.3f), ("swingWingGauge", -84.5f, 36.7f),
    ("PhysicalNozzleGauge", 0f, 5.5f), ("PhysicalSwivelDuctGauge", 0f, 0.55f), ("PhysicalWingAngle", -2f, 5f), ("PhysicalSwingWingAngle", -0.95f, 2.07f)
}) {
    GaugeSizeLayout g = GaugeSizeLayout.Of(name);
    (float fullX, float fullY) = g.Label(1f, x, y);
    Check(Same(fullX, x) && Same(fullY, y), $"{name}: label as in the game at 100 %");
    Check(g.Baseline > g.Top, $"{name}: text above the drawing");
    for (int percent = 30; percent <= 100; percent += 5) {
        float size = percent / 100f;
        string what = $"{name} at {percent} %: ";
        Check(g.Drawing(size, g.MiddleX, g.MiddleY) == (g.MiddleX, g.MiddleY), what + "the middle stays");
        float top = g.Drawing(size, 0f, g.Top).y, baseline = g.Label(size, x, y).y - GaugeSizeLayout.TextSize(size) * (y - g.Baseline);
        Check(Same(baseline - top, g.Baseline - g.Top), what + "the gap above the drawing stays");
        float textX = g.Label(size, x, y).x - GaugeSizeLayout.TextSize(size) * (x - g.TextX);
        Check(Same(textX, g.Drawing(size, g.TextX, 0f).x), what + "the text stays at its place on the drawing");
    }
}
Check(MathF.Round(100f * GaugeSizeLayout.TextSize(0.5f)) == 71f, "text at 50 %");
Check(GaugeSizeLayout.Of("other") == null, "unknown gauge");

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
