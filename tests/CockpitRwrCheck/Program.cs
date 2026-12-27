// Checks what the Cockpit RWR shows and its place in every aircraft, without Unity. Exit code 1 = failed.
// The first argument can be the NuclearOption_Data folder of the installed game (only read).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using NO_Tactitools.UI.MFD;
using L = NO_Tactitools.UI.MFD.CockpitRwrLogic;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
int failed = 0;
void Eq<T>(T actual, T expected, string what) {
    if (Equals(actual, expected)) return;
    failed++;
    Console.WriteLine($"FAILED {what}: {actual}, expected {expected}");
}

// bands
float detected = L.SymbolRadius(false), tracked = L.SymbolRadius(true);
Eq(detected > L.MiddleRing && detected < L.OuterRing, true, "detected in the outer band");
Eq(tracked > L.InnerRing && tracked < L.MiddleRing, true, "tracked in the middle band");
Eq(new[] { 0f, 500f, 5000f, 9999f, 50000f }.All(d => L.MissileRadius(d) is > 0 and <= L.InnerRing), true, "missile inside the inner ring");
Eq(L.MissileRadius(1800) < L.MissileRadius(9200), true, "closer missile closer to the center");

// symbols, names from the game data
Eq(L.Symbol(false, true, "KR-67 Ifrit", "KR-67", null), "U", "unknown aircraft");
Eq(L.Symbol(false, false, "T9K41 Boltstrike", "SAM R", "RAM-45"), "U", "unknown SAM");
Eq(L.Symbol(true, true, "KR-67 Ifrit", "KR-67", null), "67", "KR-67");
Eq(L.Symbol(true, true, "T/A-30 Compass", "T/A-30", null), "30", "T/A-30");
Eq(L.Symbol(true, true, "Alkyon AB-4", "AB-4", null), "4", "AB-4");
Eq(L.Symbol(true, true, "???", "UFO", null), "UFO", "aircraft without a number");
Eq(L.Symbol(true, false, "T9K41 Boltstrike", "SAM R", "RAM-45"), "45", "RAM-45");
Eq(L.Symbol(true, false, "StratoLance R9 Launcher", "SAM R", "StratoLance R9"), "R9", "R9");
Eq(L.Symbol(true, false, "T9K41 Boltstrike", "SAM R", null), "SAM R", "SAM without a missile");
Eq(L.Symbol(true, false, "HLT Radar Truck", "RDR", null), "RDR", "radar");
Eq(L.Symbol(true, false, "Shard Class Corvette", "SHP", null), "SHP", "ship");

foreach ((string seeker, string symbol) in new[] { ("IR", "IR"), ("ARH", "RH"), ("SARH", "RH"), ("Optical", "OP"), ("ARAD", "M"), ("INS / Opt.", "M"), ("Laser", "M"), ("", "M") })
    Eq(L.MissileSymbol(seeker), symbol, "missile " + seeker);

// who has you locked, names from the game data
Eq(L.ShortName(true, "T9K41 Boltstrike", "SAM R"), "BOLTSTRIKE", "name of a SAM");
Eq(L.ShortName(true, "Shard Class Corvette", "SHP"), "SHARD", "name of a ship");
Eq(L.ShortName(true, "HLT Radar Truck", "RDR"), "RADAR", "name of a radar");
Eq(L.ShortName(true, "MMR-S3", "MSL"), "MMR-S3", "name without a word");
Eq(L.ShortName(true, "StratoLance R9 Launcher", "SAM R"), "SAM R", "code for a long name");
Eq(L.ShortName(false, "T9K41 Boltstrike", "SAM R"), "UNKNOWN", "name of an unknown unit");
Eq(L.NearestLock(new[] { "far", "unknown", "near" }, l => l == "far" ? 18000f : l == "near" ? 9000f : null), "near", "nearest lock");
Eq(L.NearestLock(new[] { "unknown", "far" }, l => l == "far" ? 18000f : null), "far", "known lock before an unknown one");
Eq(L.NearestLock(new[] { "unknown" }, l => null), "unknown", "only an unknown lock");
Eq(L.NearestLock(Array.Empty<string>(), l => 0f), null, "no lock");

// missile list
Eq(string.Join(",", L.Nearest(new[] { 9f, 3f, 7f, 1f }, 3, d => d)), "1,3,7", "nearest three");
Eq(L.Nearest(Array.Empty<float>(), 3, d => d).Count, 0, "no missile");
Eq(L.HasEvasionLine("ARH") && L.HasEvasionLine("SARH"), true, "evasion line for radar missiles");
Eq(L.HasEvasionLine("IR") || L.HasEvasionLine("ARAD"), false, "no evasion line for others");

// directions
Eq(MathF.Round(L.Bearing(1, 0, 0, 1) * 180 / MathF.PI), 90f, "east with the nose north is right");
Eq(MathF.Round(L.Bearing(0, 1, 1, 0) * 180 / MathF.PI), -90f, "north with the nose east is left");
Random random = new(1);
float R() => random.NextSingle() * 2 - 1;
for (int i = 0; i < 1000; i++) {
    Vector3 e = new(R(), R(), R()), v = new(R(), R(), R());
    Vector3 game = Vector3.Cross(e, Vector3.Cross(e, v)); // as ThreatItem.AlignNotchLine
    (float x, float z) = L.Notch(e.X, e.Y, e.Z, v.X, v.Y, v.Z);
    if (MathF.Abs(x - game.X) > 1e-4f || MathF.Abs(z - game.Z) > 1e-4f) { Eq(x, game.X, "notch line"); break; }
}

// fuel
Eq(L.Fuel(26, 25), L.FuelState.Normal, "26 %");
Eq(L.Fuel(25, 25), L.FuelState.Bingo, "25 %");
Eq(L.Fuel(10, 25), L.FuelState.Bingo, "10 %");
Eq(L.Fuel(9, 25), L.FuelState.Low, "9 %");
Eq(L.Fuel(9, 5), L.FuelState.Low, "9 % with bingo 5");
Eq(L.Fuel(10, 5), L.FuelState.Normal, "10 % with bingo 5");
Eq(L.FuelCaption(L.FuelState.Bingo, 30), "BINGO 30%", "bingo caption");
Eq(L.FuelCaption(L.FuelState.Low, 30), "FUEL LO", "low caption");

// gear
Eq(L.Gear(true, false), L.Light.On, "gear down");
Eq(L.Gear(false, true), L.Light.Blink, "gear moving");
Eq(L.Gear(false, false), L.Light.Off, "gear up");

Dictionary<string, List<(string what, float x, float y, float width, float height)>> parts = []; // x = left edge, y = middle
// places: every part inside the page, nothing over the circle; 0.6 = width of a character / text size
foreach (CockpitRwrLayout p in CockpitRwrLayout.All) {
    float right = p.Width / 2, top = p.Height / 2, circle = p.Radius * L.WithTicks;
    parts[p.Aircraft] = [("circle", p.CircleX - circle, p.CircleY, 2 * circle, 2 * circle)];
    Eq(MathF.Abs(p.CircleX) + circle <= right && MathF.Abs(p.CircleY) + circle <= top, true, p.Aircraft + " circle inside the page");
    void Part(string what, float x, float y, float width, float height, bool rightEnd = false) {
        if (rightEnd) x -= width;
        parts[p.Aircraft].Add((what, x, y, width, height));
        Eq(x >= -right && x + width <= right && MathF.Abs(y) + height / 2 <= top, true, $"{p.Aircraft} {what} inside the page");
        float dx = Math.Clamp(p.CircleX, x, x + width) - p.CircleX, dy = Math.Clamp(p.CircleY, y - height / 2, y + height / 2) - p.CircleY;
        Eq(MathF.Sqrt(dx * dx + dy * dy) >= circle, true, $"{p.Aircraft} {what} beside the circle");
    }
    void Text(string text, float x, float y, float size, bool rightEnd = false) => Part(text, x, y, text.Length * 0.6f * size, 0.75f * size, rightEnd);
    Text("FUEL", p.FuelX, p.FuelY, p.Text, p.FuelOnRight);
    Text("100%", p.FuelX, p.ValueY, p.ValueText, p.FuelOnRight);
    bool narrow = p.Shape == CockpitRwrLayout.Kind.Narrow, wide = p.Shape == CockpitRwrLayout.Kind.Wide;
    if (!narrow) Text(wide ? "BINGO" : "BINGO 25%", p.FuelX, p.CaptionY, p.Text);
    if (wide) Text("100%", p.FuelX, p.LimitY, p.Text);
    for (int i = 0; i < p.Missiles; i++) {
        float y = p.MissileY - i * p.MissileStep;
        Text(p.MissileOnOneLine ? "SARH 9.2km" : "SARH", p.MissileX, y, p.MissileText, true);
        if (!p.MissileOnOneLine) Text("9.2km", p.MissileX, y - p.MissileLine, p.MissileText, true);
    }
    if (p.Shape == CockpitRwrLayout.Kind.Large) Text("RWR", p.FuelX, p.MissileY, p.Text);
    Eq(p.LightWidth >= 4 * 0.6f * p.Text, true, p.Aircraft + " GEAR inside its frame");
    for (int i = 0; i < 3; i++) Part("light " + i, p.LightX + i * p.LightStepX, p.LightY + i * p.LightStepY, p.LightWidth, p.LightHeight);
    if (p.LockText > 0) {
        var others = parts[p.Aircraft].Skip(1).ToList(); // without the circle, Part checks it
        string[] rows = ["LOCK", new string('W', L.LongestName), "99.9km"];
        for (int i = 0; i < 3; i++) {
            Text(rows[i], p.LockX, p.LockY - i * p.LockLine, p.LockText);
            var row = parts[p.Aircraft][^1];
            foreach (var o in others)
                Eq(row.x >= o.x + o.width || o.x >= row.x + row.width || MathF.Abs(row.y - o.y) >= (row.height + o.height) / 2, true, $"{p.Aircraft} {row.what} beside {o.what}");
        }
    }
    else Console.WriteLine(p.Aircraft + ": no place for LOCK");
    if (p.MissileOnOneLine) Eq((9 + 10) * 0.6f * p.Text <= p.Width - 12, true, p.Aircraft + " fuel and missiles side by side");
    else Eq(p.MissileX <= p.LightX || p.MissileY - (p.Missiles - 1) * p.MissileStep - p.MissileLine - p.MissileText / 2 > p.LightY + p.LightHeight / 2, true, p.Aircraft + " missiles beside the lights");
}
Eq(CockpitRwrLayout.All.Select(p => p.Aircraft).Distinct().Count(), CockpitRwrLayout.All.Length, "one entry per aircraft");

// places against the installed game
string data = args.Length > 0 ? args[0] : "C:/Program Files (x86)/Steam/steamapps/common/Nuclear Option/NuclearOption_Data";
if (Directory.Exists(data)) {
    GameData game = new(data);
    foreach (CockpitRwrLayout p in CockpitRwrLayout.All) {
        if (!game.Displays.TryGetValue(p.Aircraft, out var panels)) { Eq("no such aircraft with a display", p.Aircraft, "aircraft"); continue; }
        foreach (string panel in p.Panels) {
            Eq(panels.ContainsKey(panel), true, $"{p.Aircraft} has {panel}");
            Eq(MathF.Abs(panels.GetValueOrDefault(panel)) < 0.5f, true, $"{p.Aircraft} {panel} is not rotated");
        }

        // Every part of the page on one glass, not stretched, right side up. Triangles with the same map are one glass.
        List<(GameData.Triangle triangle, int glass)> triangles = [];
        List<(Vector3 right, Vector3 up, Vector3 middle)> glasses = [];
        foreach (GameData.Triangle t in game.Glasses[p.Aircraft]) {
            var map = t.Map;
            if (!float.IsFinite(map.right.Length() + map.up.Length())) continue; // edge that shows one point of the picture
            int glass = glasses.FindIndex(g => Vector3.Distance(g.right, map.right) < 0.01f * g.right.Length()
                && Vector3.Distance(g.up, map.up) < 0.01f * g.up.Length() && Vector3.Distance(g.middle, map.middle) < 0.003f);
            if (glass < 0) { glass = glasses.Count; glasses.Add(map); }
            triangles.Add((t, glass));
        }
        SortedSet<string> ratios = [];
        foreach (var part in parts[p.Aircraft]) {
            HashSet<int> on = null;
            bool whole = true;
            for (int i = 0; i <= 8; i++)
                for (int j = 0; j <= 8; j++) {
                    (float x, float y) = (part.x + part.width * i / 8, part.y + part.height * (j / 8f - 0.5f));
                    if (part.what == "circle") {
                        float radius = part.width / 2 * j / 8, angle = i * MathF.PI / 4;
                        (x, y) = (p.CircleX + radius * MathF.Sin(angle), p.CircleY + radius * MathF.Cos(angle));
                    }
                    Vector2 point = new(p.CenterX + x / p.Stretch, p.CenterY + y);
                    HashSet<int> here = triangles.Where(t => t.triangle.Contains(point)).Select(t => t.glass).ToHashSet();
                    on ??= here;
                    whole &= here.Count > 0 && here.SetEquals(on);
                }
            Eq(whole, true, $"{p.Aircraft} {part.what} whole on one glass");
            foreach (int glass in on) {
                float ratio = glasses[glass].right.Length() / glasses[glass].up.Length();
                ratios.Add(ratio.ToString("0.000"));
                Eq(MathF.Abs(ratio / p.Stretch - 1) < 0.02f, true, $"{p.Aircraft} {part.what} not stretched, the glass has {ratio:0.000}");
                Eq(Vector3.Normalize(glasses[glass].right).X > 0.99f && glasses[glass].up.Y > 0, true, $"{p.Aircraft} {part.what} right side up");
            }
        }
        Console.WriteLine($"{p.Aircraft}: width/height on the glass {string.Join(" and ", ratios)}, in the layout {p.Stretch}");
    }
    Console.WriteLine("Without the page: " + string.Join(", ", game.Displays.Keys.Except(CockpitRwrLayout.All.Select(p => p.Aircraft))));
}
else Console.WriteLine("SKIPPED the check against the game, not found: " + data);

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
