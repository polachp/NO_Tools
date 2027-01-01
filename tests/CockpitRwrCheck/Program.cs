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

// missile types: all seekers of the game and one it does not have
(string seeker, string symbol, string tag, int corners)[] missileTypes = [("IR", "IR", "IR", 26), ("ARH", "A", "ARH", 6), ("SARH", "S", "SARH", 6), ("Optical", "O", "OPT", 4),
    ("ARAD", "M", "ARAD", 4), ("INS", "M", "INS", 4), ("INS / Opt.", "M", "INS", 4), ("Laser", "M", "LSR", 4), ("", "M", "MSL", 4), (null, "M", "MSL", 4), ("New seeker", "M", "NEW", 4)];
foreach ((string seeker, string symbol, string tag, int corners) in missileTypes) {
    Eq(L.MissileSymbol(seeker), symbol, "missile " + seeker);
    Eq(L.MissileTag(seeker), tag, "tag of " + seeker);
    Eq(L.IsHollow(seeker), seeker == "SARH", "hollow " + seeker);
    Eq(L.SymbolSize(seeker, true) > L.SymbolSize(seeker, false), true, "nearest missile larger " + seeker);
    foreach ((float width, float height) in new[] { (60f, 24f), (30f, 30f) }) {
        var shape = L.MissileShape(seeker, width, height);
        Eq(shape.Length, corners, "corners of " + seeker);
        Eq((MathF.Round(shape.Max(c => c.x), 3), MathF.Round(shape.Min(c => c.x), 3), MathF.Round(shape.Max(c => c.y), 3), MathF.Round(shape.Min(c => c.y), 3)),
            (width / 2, -width / 2, height / 2, -height / 2), "size of the shape " + seeker);
        // The inside of a hollow shape is the same distance from every side.
        var inside = L.MissileShape(seeker, width, height, 2f);
        for (int i = 0; seeker == "SARH" && i < corners; i++) {
            (var a, var b) = (shape[i], shape[(i + 1) % corners]);
            (float dx, float dy) = (b.x - a.x, b.y - a.y);
            float side = MathF.Sqrt(dx * dx + dy * dy);
            if (side > 0.01f) Eq(MathF.Round((dy * (inside[i].x - a.x) - dx * (inside[i].y - a.y)) / side, 2), 2f, $"side {i} of a hollow shape");
        }
    }
}
Eq(L.SplitReading("9.9km"), ("9.9", "km"), "number and unit");
Eq(L.SplitReading("950m"), ("950", "m"), "number and unit");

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

// bingo voice: how often it speaks for these readings of one aircraft
int Bingo(int limit, params int[] percents) {
    int? previous = null;
    int count = 0;
    foreach (int percent in percents) {
        if (L.BingoNow(previous, percent, limit)) count++;
        previous = percent;
    }
    return count;
}
Eq(Bingo(25, 27, 26, 25, 24, 10, 0), 1, "bingo once");
Eq(Bingo(25, 30, 20), 1, "bingo when the limit is skipped");
Eq(Bingo(25, 26, 25, 24, 100, 26, 25, 24), 2, "bingo again after a refuel");
Eq(Bingo(25, 26, 25, 20, 25, 24), 1, "no bingo after a refuel to the limit only");
Eq(Bingo(25, 25, 24, 10), 0, "silent start at the limit");
Eq(Bingo(25, 20, 19), 0, "silent start below the limit");
Eq(Bingo(0, 2, 1, 0), 0, "limit 0 is off");
Eq(L.BingoNow(50, 50, 60), false, "silent when the limit moves above the fuel");

// SA button
Eq(L.NextHold(false, false), false, "press without a camera and a hold does nothing");
Eq(L.NextHold(false, true), true, "press with the camera holds SA");
Eq(L.NextHold(true, true), false, "press ends the hold with a target");
Eq(L.NextHold(true, false), false, "press ends the hold without a target");

// gear
Eq(L.Gear(true, false, false), L.Light.On, "gear down");
Eq(L.Gear(true, false, true), L.Light.Warning, "gear down, too fast");
Eq(L.Gear(false, true, true), L.Light.Blink, "gear moving");
Eq(L.Gear(false, false, true), L.Light.Off, "gear up");

// afterburner, 0.9 = start in the game data
Eq(L.AfterburnerOn(0.89f, 0.9f), false, "below the afterburner");
Eq(L.AfterburnerOn(0.9f, 0.9f), false, "at the start of the afterburner");
Eq(L.AfterburnerOn(0.91f, 0.9f), true, "in the afterburner");
Eq(L.AfterburnerOn(1f, 0.9f), true, "full afterburner");
Eq(L.AfterburnerOn(0.99f, 1f), false, "gauge without regions, below full throttle");
Eq(L.AfterburnerOn(1f, 1f), true, "gauge without regions, full throttle");

Dictionary<string, List<(string what, float x, float y, float width, float height)>> parts = []; // x = left edge, y = middle
// Width of a character / text size in the font of the displays (Brass Mono Comfortable: 35.7 / 63); bold text adds 0.07 of the size, also after a smaller unit.
const float charWidth = 0.567f, boldSpacing = 0.07f;
string[] readings = ["950m", "1000m", "9.9km", "16km", "999yd", "1000yd", "12.3nm"]; // the longest ones of UnitConverter.DistanceReading
// places: every part inside the page, nothing over the circle; 0.6 = width of a character / text size, with a reserve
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
    float before = p.LockText / 0.8f; // text size of the distance before the large one
    foreach (string reading in readings) {
        (float size, float y) = p.DistanceAt(reading);
        int unit = L.SplitReading(reading).unit.Length;
        Part("distance", p.MissileX, y, size * ((reading.Length - unit + unit * L.UnitSize) * charWidth + reading.Length * boldSpacing), L.TextHeight * size);
        Eq(size >= 1.4f * before && size <= 2.5f * before, true, $"{p.Aircraft} {reading} clearly larger than before: {size / before:0.00}");
        for (int i = 0; i < CockpitRwrLayout.Others; i++)
            foreach (var type in missileTypes) {
                string text = type.tag + " " + reading;
                float other = p.OtherText(i, text);
                Part("other missile " + i, p.MissileX, p.OtherY - i * p.OtherLine, text.Length * charWidth * other, L.TextHeight * other);
                Eq(other > 9f && other < size / 1.7f, true, $"{p.Aircraft} {text} readable and much smaller than the nearest: {other}");
            }
    }
    foreach (var type in missileTypes) {
        float width = L.TagWidth(type.seeker, p.TagText, p.TagHeight);
        Part("tag", p.TagX, p.TagY, width, p.TagHeight);
        Eq(type.tag.Length * (charWidth + boldSpacing) * p.TagText < width - 0.4f * p.TagHeight, true, $"{p.Aircraft} {type.tag} inside its tag");
    }
    Eq(p.LightWidth >= 4 * 0.6f * p.Text, true, p.Aircraft + " GEAR inside its frame");
    for (int i = 0; i < 3; i++) Part("light " + i, p.LightX + i * p.LightStepX, p.LightY + i * p.LightStepY, p.LightWidth, p.LightHeight);
    string[] rows = ["LOCK", new string('W', L.LongestName), "99.9nm"];
    for (int i = 0; i < 3; i++) Text(rows[i], p.LockX, p.LockY - i * p.LockLine, p.LockText, true);
    var all = parts[p.Aircraft].Skip(1).ToList(); // without the circle, Part checks it
    for (int i = 0; i < all.Count; i++)
        for (int j = 0; j < i; j++) {
            var (a, b) = (all[i], all[j]);
            if (a.what == b.what) continue; // the same place with another text
            Eq(a.x >= b.x + b.width || b.x >= a.x + a.width || MathF.Abs(a.y - b.y) >= (a.height + b.height) / 2, true, $"{p.Aircraft} {a.what} beside {b.what}");
        }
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
        // The label of the SA hold: whole on one glass, beside the page.
        (float labelX, float labelY, float labelText) = CockpitRwrLayout.SaHold(p.Aircraft);
        (float halfX, float halfY) = (2.5f * labelText, 0.7f * labelText); // as TargetCamRadar
        List<HashSet<int>> under = [];
        for (int i = -4; i <= 4; i++)
            for (int j = -4; j <= 4; j++) {
                Vector2 point = new(labelX + halfX * i / 4, labelY + halfY * j / 4);
                under.Add(triangles.Where(t => t.triangle.Contains(point)).Select(t => t.glass).ToHashSet());
            }
        Eq(under.All(u => u.Count > 0 && u.SetEquals(under[0])), true, p.Aircraft + " SA HOLD whole on one glass");
        Eq(MathF.Abs(labelX - p.CenterX) >= halfX + p.Width / p.Stretch / 2 || MathF.Abs(labelY - p.CenterY) >= halfY + p.Height / 2, true, p.Aircraft + " SA HOLD beside the page");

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
