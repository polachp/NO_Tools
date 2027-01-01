// Checks the places of the missiles above the small map, without Unity and the game. Exit code 1 = failed.
using System;
using System.Collections.Generic;
using System.Globalization;
using L = NO_Tactitools.UI.MFD.CockpitRwrLogic;
using P = NO_Tactitools.UI.HUD.HudMissilesLayout;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
int failed = 0;
void Check(bool ok, string what) {
    if (ok) return;
    failed++;
    Console.WriteLine("FAILED " + what);
}

// Asset values of the game: the middle of its lowest line is 2 HUD units above the map, a font size of 18 is 1.8 units
// at 100 % text scaling, and the mod allows up to 200 %.
Check(P.MapGap3D + P.Bottom * 0.1f * 2f > 0f, "nothing over the map at the largest text");
Check(L.OtherMissile("IR", "4.8km") == "IR 4.8km" && L.OtherMissile("Optical", "950m") == "OPT 950m", "line of another missile");

Check(P.PlateHeight >= Math.Max(P.TagHeight, L.TextHeight * P.Distance) + 2f * P.Padding - 0.01f, "distance and tag inside the plate");

for (int others = 0; others <= 2; others++) {
    // bottom and top of every row, from the lowest
    float nearest = P.PlateHeight / 2f, small = L.TextHeight * P.Text / 2f;
    List<(float bottom, float top)> rows = [];
    for (int i = others - 1; i >= 0; i--) rows.Add((P.OtherY(i, others) - small, P.OtherY(i, others) + small));
    rows.Add((P.NearestY(others) - nearest, P.NearestY(others) + nearest));
    Check(MathF.Abs(rows[0].bottom - P.Bottom) < 0.01f, $"{others} others: directly above the map");
    for (int i = 1; i < rows.Count; i++) Check(rows[i].bottom > rows[i - 1].top + 3f, $"{others} others: row {i} above the one below");
}

// The plate of the nearest missile ends at the right edge of the map (0) and stays over the map, for every reading, tag and text scaling.
const float map = 300f, unit = 540f / 46.63f; // canvas units: the map, one unit of the 3D HUD (asset values)
foreach (string seeker in new[] { "IR", "ARH", "SARH", "Optical", "ARAD", "INS / Opt.", "Laser", null })
    foreach (string reading in new[] { "5m", "950m", "1000m", "9.9km", "12km", "1000yd", "12.3nm" }) {
        string what = $"{seeker} {reading}";
        Check(MathF.Abs(P.TagX(seeker) + L.TagWidth(seeker, P.TagText, P.TagHeight) + P.Padding) < 0.01f, "tag ends at the padding of the plate: " + what);
        Check(P.TagX(seeker) - P.DistanceX(seeker) is > 6f and < 15f, "tag beside the distance: " + what);
        float left = P.DistanceX(seeker) - L.DistanceWidth(reading) * P.Distance - P.Padding;
        Check(MathF.Abs(P.PlateWidth(seeker, reading) + left) < 0.01f, "plate around the distance and the tag: " + what);
        for (float percent = 25; percent <= 200; percent += 25) {
            float wanted = 0.1f * unit * percent / 100f, scale = P.Fit(wanted, seeker, reading, map);
            Check(left * scale >= -map - 0.01f, $"not wider than the map at {percent} %: {what}");
            Check(percent > 125 || scale == wanted, $"full size at {percent} %: {what}");
        }
    }

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
