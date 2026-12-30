using System;
using System.Collections.Generic;
using System.Linq;
using Logic = NO_Tactitools.UI.MFD.DeliveryCounterLogic;

// Simulates flights of missiles and bombs and checks the time that DeliveryCounterLogic shows, and the places of its fields.
const float Frame = 1 / 60f;
bool failed = false;

void Check(bool ok, string what) {
    if (ok) return;
    Console.WriteLine("FAILED: " + what);
    failed = true;
}

// Shown texts with the time from which each is shown. The state gives distance, closing speed and fall at a time.
List<(float at, string text)> Run(Logic logic, float seconds, Func<float, (float? d, float v, float g)> state, float from = 0f) {
    List<(float, string)> shown = [];
    for (int i = (int)(from / Frame); i * Frame < seconds; i++) {
        (float? d, float v, float g) = state(i * Frame);
        logic.Step(i * Frame, d, v, g, false);
        if (shown.Count == 0 || shown[^1].Item2 != logic.Text) shown.Add((i * Frame, logic.Text));
    }
    return shown;
}

static int Number(string text) => int.Parse(text.Split(' ')[0]);

// Every shown number of the given kind only falls, is right within a second and stays long enough to read.
void Steady(string name, List<(float at, string text)> shown, string unit, float end) {
    var part = shown.Where(s => s.text.EndsWith(unit)).ToList();
    Check(part.Count > 3, name + ": no " + unit);
    Check(part.All(s => MathF.Abs(end - s.at - Number(s.text)) <= 1f), name + ": wrong " + unit);
    Check(part.Zip(part.Skip(1)).All(p => Number(p.Second.text) < Number(p.First.text) && p.Second.at - p.First.at > 0.45f), name + ": flicker");
}

// A missile without a radar, 20 km at 800 m/s, with a noisy speed: no time during the boost, then TTG.
Random random = new(1);
var ttg = Run(new Logic(false, 0f, 0f), 24.5f, t => (20000 - 800 * t, 800 + random.Next(-40, 40), 0f));
Check(ttg[0].text == "" && ttg[1].at is > 2.9f and < 3.1f, "time during the boost");
Steady("missile", ttg, "TTG", 25f);

// ARH, 30 km at 1000 m/s: active at 12 km, after 18 s.
var arh = Run(new Logic(false, 12000f, 0f), 29.5f, t => (30000 - 1000 * t, 1000f, 0f));
Steady("ARH before", arh, "ACT", 18f);
Steady("ARH after", arh, "TTG", 30f);
Check(arh.FindLastIndex(s => s.text.EndsWith("ACT")) < arh.FindIndex(s => s.text.EndsWith("TTG")), "ACT after TTG");
Logic early = new(false, 12000f, 0f);
early.Step(5f, 20000f, 1000f, 0f, true);
Check(early.Text == "20 TTG", "the seeker is active, but no TTG");

// A bomb in level flight at 250 m/s from 3000 m: the time from the first frame is the time of the fall.
float fallTime = MathF.Sqrt(2 * 3000 / 9.81f);
var bomb = Run(new Logic(true, 0f, 0f), fallTime - 0.5f, t => {
    float x = 250 * (fallTime - t), y = 3000 - 9.81f / 2 * t * t, d = MathF.Sqrt(x * x + y * y);
    return (d, (250 * x + 9.81f * t * y) / d, 9.81f * y / d);
});
Check(bomb[0].text == "25 TTI", "bomb starts with " + bomb[0].text);
Steady("bomb", bomb, "TTI", fallTime);

// No made-up numbers.
Check(Logic.Seconds(null, 800f, 0f) == null, "time without a position");
Check(Logic.Seconds(5000f, -100f, 0f) == null && Logic.Seconds(5000f, 5f, 0f) == null, "time without closing");
Check(Logic.Seconds(900000f, 300f, 0f) == null, "more than three digits");
Logic lost = new(false, 0f, 0f);
var gap = Run(lost, 20f, t => (t is > 8f and < 8.5f or > 12f ? null : 20000 - 800 * t, 800f, 0f));
Check(gap.Count(s => s.text == "") == 2 && gap[^1].text == "" && gap[^1].at is > 12.9f and < 13.1f, "gap or lost target");

// The one that hits first, without jumping between two that hit together.
Logic Flying(float d) {
    Logic logic = new(true, 0f, 0f);
    logic.Step(5f, d, 1000f, 0f, false);
    return logic;
}
Logic near = Flying(9500f), current = Flying(10000f), far = Flying(20000f), none = new(false, 0f, 0f);
Check(Logic.First([far, none, near], null) == near, "not the first one");
Check(Logic.First([near, current], current) == current && Logic.First([near, far], far) == near, "wrong change of the first one");
Check(Logic.First([none], current) == null, "a weapon without a time");

// Hit or miss. A fighter of 16 m at 250 m/s, an infrared missile with a fuse error of 0.1 s: up to 8 + 25 m.
bool Hit(float? distance, bool armed = true, bool direct = false, bool surface = false, float error = 0.1f) =>
    Logic.IsHit(armed, direct, surface, distance, 8f, error, 250f);
Check(Hit(null, direct: true, surface: true), "direct hit is red");
Check(Hit(5f) && Hit(32f) && Hit(7f, error: 0f), "explosion at the target is red");
Check(!Hit(34f) && !Hit(9f, error: 0f) && !Hit(150f), "explosion far from the target is green");
Check(!Hit(null), "explosion without a target (flares) or a proximity fuse is green");
Check(!Hit(5f, surface: true), "terrain or water beside the target is green");
Check(!Hit(5f, armed: false) && !Hit(null, armed: false, direct: true, surface: true), "unarmed is green");

// Places against the game's texts on the target camera (TargetScreenCanvas, game build 0.35.4).
const float textsBelow = -55.5f, textsAbove = 35f, edge = 180f;
Check(Logic.FirstRow - Logic.RowHeight / 2 >= textsBelow, "covers the bearing or the grid");
Check(Logic.FirstRow + 3.5f * Logic.RowHeight <= textsAbove, "covers the speed");
Check(Logic.Side + Logic.HalfWidth <= edge && Logic.TimeSide - Logic.TimeWidth / 2 > 60f, "outside or in the middle of the picture");

Console.WriteLine("ARH: " + string.Join(", ", arh.Select(s => s.text)));
Console.WriteLine(failed ? "FAILED" : "OK");
return failed ? 1 : 0;
