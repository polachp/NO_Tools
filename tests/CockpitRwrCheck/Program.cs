// Checks what the Cockpit RWR shows, without Unity and the game. Exit code 1 = failed.
using System;
using System.Linq;
using System.Numerics;
using NO_Tactitools.UI.MFD;
using L = NO_Tactitools.UI.MFD.CockpitRwrLogic;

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

// missile list
Eq(string.Join(",", L.NearestThree(new[] { 9f, 3f, 7f, 1f }, d => d)), "1,3,7", "nearest three");
Eq(L.NearestThree(Array.Empty<float>(), d => d).Count, 0, "no missile");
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

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
