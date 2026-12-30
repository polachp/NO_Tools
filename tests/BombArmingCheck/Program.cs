using System;
using System.Globalization;
using System.Linq;
using Logic = NO_Tactitools.UI.HUD.BombArmingLogic;

// Drops bombs with drag, in the game's physics steps, and checks that BombArmingLogic never promises an armed bomb that is not armed.
// Without Unity and the game. Exit code 1 = failed. Prints the calculated and the simulated time at the lowest height without red.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const float G = 9.81f, Step = 0.02f, Frame = 1 / 30f;
int failed = 0;
void Check(bool ok, string what) {
    if (ok) return;
    if (failed++ < 20) Console.WriteLine("FAILED " + what);
}

// Asset values of game build 0.35.4: arming time, fin area, mass, drag at 0.5 degrees, supersonic drag, and the racks (length, speed down).
(string name, float arm, float fin, float mass, float drag, float sonic, (float length, float speed)[] racks)[] bombs = [
    ("PAB-125HD", 1f, 0.1f, 125f, 0.5f, 1f, [(0.2f, 2f)]),
    ("PAB-125", 3f, 0.1f, 125f, 0.041f, 1f, [(0.1f, 1f), (0.2f, 2f)]),
    ("PAB-250", 3.5f, 0.2f, 250f, 0.041f, 1f, [(0.1f, 1f), (0.3f, 5f), (0.5f, 1f), (0.5f, 2f), (1f, 4f), (1.5f, 2f)]),
    ("CBO-400", 4f, 0.3f, 400f, 0.041f, 1f, [(0.5f, 1f)]),
    ("GPO-500", 4f, 0.5f, 500f, 0.041f, 1f, [(0.1f, 1f), (0.3f, 5f), (0.5f, 1f), (1.5f, 2f), (2f, 3f), (3f, 4f)]),
    ("GPO-2P Auger", 4f, 1f, 1000f, 0.041f, 0.5f, [(0.5f, 1f), (1.5f, 2f), (2f, 3f), (3f, 4f)]),
    ("Demolition Bomb", 4f, 4f, 10000f, 0.041f, 1f, [(1.5f, 2f), (3f, 4f)]), // also 10 m backward, see below
    ("GPO-N (1.5kt)", 8f, 0.3f, 400f, 0.041f, 1f, [(0.5f, 1f), (1.5f, 2f)]),
    ("GPO-N (250kt)", 16f, 0.3f, 400f, 0.041f, 1f, [(0.5f, 1f), (1.5f, 2f)]),
];

// Seconds from the start of the fuse to the hit. The rack moves in frames and starts one frame late.
// sonic: extra drag, here for the whole fall, which is more than in the game.
float Fall(float height, float speed, float angle, float k, float sonic, float rackTime, float rackClimb) {
    float x = speed * MathF.Cos(angle), y = speed * MathF.Sin(angle);
    height += y * Frame + (y + rackClimb) * MathF.Ceiling(rackTime / Frame - 0.001f) * Frame;
    y += rackClimb;
    if (speed > 300f) k *= 1f + sonic;
    int steps = 0;
    for (; height > -0.1f * Step * y; steps++) { // the game looks 1.1 steps ahead
        float v = MathF.Sqrt(x * x + y * y);
        (x, y) = (x - k * v * x * Step, y - (G + k * v * y) * Step);
        height += y * Step;
    }
    return steps * Step;
}

Console.WriteLine("bomb, rack       flight       height  calculated  simulated");
foreach (var b in bombs) {
    float k = 0.5f * b.drag * 1.225f * b.fin / b.mass;
    var racks = b.racks.Select(r => (time: r.length / r.speed, climb: -r.speed)).ToList();
    if (b.name == "Demolition Bomb") racks.Add((10f / 6f, 0f));
    foreach (var rack in racks)
        foreach (float speed in new[] { 120f, 200f, 300f, 450f })
            foreach (int degrees in new[] { -60, -30, -10, 0, 5, 10, 15, 20, 30, 45 }) {
                float angle = degrees * MathF.PI / 180f, climb = speed * MathF.Sin(angle);
                bool Red(float h) => Logic.TooLow(Logic.FallTime(h, climb, rack.time, rack.climb), b.arm);
                float low = 0.5f, high = 20000f; // the lowest height without red
                if (!Red(low)) high = low;
                while (high - low > 0.05f) if (Red((low + high) / 2f)) low = (low + high) / 2f; else high = (low + high) / 2f;
                foreach (float height in new[] { high, high * 1.05f, high * 1.5f }) {
                    if (Red(height)) { Check(false, $"{b.name} {degrees} deg {speed} m/s: red again at {height:F0} m"); continue; }
                    float real = Fall(height, speed, angle, k, b.sonic, rack.time, rack.climb);
                    Check(real > b.arm, $"{b.name} {degrees} deg {speed} m/s from {height:F0} m: not armed after {real:F2} s");
                }
                if (speed == 200f && degrees is -30 or 0 or 10 && rack == racks.MaxBy(r => r.time * 100f - r.climb) && speed == 200f)
                    Console.WriteLine($"{b.name,-16} {degrees,4} deg {high,10:F0} m {Logic.FallTime(high, climb, rack.time, rack.climb),9:F2} s "
                        + $"{Fall(high, speed, angle, k, b.sonic, rack.time, rack.climb),8:F2} s");
            }
}

Check(Logic.Text(6.29f, 8f) == "ToF 6.2/8.0", "text " + Logic.Text(6.29f, 8f));
Check(Logic.Text(7.99f, 8f) == "ToF 7.9/8.0" && Logic.TooLow(7.99f, 8f) && !Logic.TooLow(8f, 8f), "the text and the color agree at the limit");
Check(!Logic.TooLow(3.5f, 3.5f) && Logic.FallTime(-5f, 50f, 0f, 0f) == 0f, "limits");
Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
