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
Check(2f + P.Bottom * 0.1f * 2f > 0f, "nothing over the map at the largest text");
Check(L.OtherMissile("IR", "4.8km") == "IR 4.8km" && L.OtherMissile("Optical", "950m") == "OPT 950m", "line of another missile");

for (int others = 0; others <= 2; others++) {
    // bottom and top of every row, from the lowest
    float nearest = Math.Max(P.TagHeight, L.TextHeight * P.Distance) / 2f, small = L.TextHeight * P.Text / 2f;
    List<(float bottom, float top)> rows = [];
    for (int i = others - 1; i >= 0; i--) rows.Add((P.OtherY(i, others) - small, P.OtherY(i, others) + small));
    rows.Add((P.NearestY(others) - nearest, P.NearestY(others) + nearest));
    Check(MathF.Abs(rows[0].bottom - P.Bottom) < 0.01f, $"{others} others: directly above the map");
    for (int i = 1; i < rows.Count; i++) Check(rows[i].bottom > rows[i - 1].top + 3f, $"{others} others: row {i} above the one below");
}

// The tag beside the distance: the longest readings and the shortest one.
foreach (string reading in new[] { "5m", "950m", "1000m", "9.9km", "16km", "1000yd", "12.3nm" }) {
    float gap = P.TagX(reading) - L.DistanceWidth(reading) * P.Distance;
    Check(gap is > 3f and < 15f, $"tag beside {reading}: {gap}");
}

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
