using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NO_Tactitools.UI.HUD;

// Simulates courses of G with many seeds and checks the rhythm of PilotBreathLogic. Prints the timeline of one 20 s pull.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const float Frame = 1 / 60f, Limit = 5f;
// Lengths of the clips in assets/sounds/breath by BreathKind, with 0.05 s that the mp3 decoder may add.
float[][] clips = new float[][] {
    [0.31f, 0.32f, 0.34f, 0.36f, 0.36f, 0.38f, 0.39f, 0.39f, 0.40f, 0.41f, 0.45f],
    [0.77f, 0.84f, 0.85f],
    [0.41f, 0.50f, 0.51f, 0.53f, 0.58f, 0.59f, 0.60f, 0.61f, 0.61f, 0.62f, 0.63f, 0.64f, 0.66f, 0.75f, 0.75f],
    [1.07f, 1.07f, 1.17f]
}.Select(kind => kind.Select(s => s + 0.05f).ToArray()).ToArray();
bool failed = false;

List<Sound> Run(int seed, float seconds, Func<float, float> g) {
    PilotBreathLogic logic = new(new Random(seed), clips);
    List<Sound> sounds = [];
    for (int i = 0; i * Frame < seconds; i++)
        if (logic.Step(Frame, g(i * Frame), Limit) is { } b)
            sounds.Add(new(i * Frame, i * Frame + clips[(int)b.Kind][b.Clip] / b.Pitch, b));
    return sounds;
}

void Check(bool ok, string what) {
    if (ok) return;
    Console.WriteLine("FAILED: " + what);
    failed = true;
}

static bool Inhale(Sound s) => s.Breath.Kind is BreathKind.InhaleFast or BreathKind.InhaleSlow;
static Func<float, float> Pull(float from, float to, float g) => t => t >= from && t < to ? g : 1f;

(string name, float seconds, float quietFrom, Func<float, float> g)[] courses = [
    ("short peak", 30, 10, Pull(5, 5.5f, 7)),
    ("short pull", 40, 20, Pull(5, 8, 7)),
    ("long pull", 60, 45, Pull(5, 25, 8)),
    ("repeated pulls", 90, 75, t => t < 55 && t % 6 is > 2 and < 5 ? 7.5f : 1.5f),
    ("around the limit", 70, 55, t => t is > 2 and < 35 ? 5f + 0.8f * MathF.Sin(t * 3f) : 1f),
    ("jitter at the limit", 60, 45, t => t is > 2 and < 25 ? 5f + ((int)(t * 60) % 2 == 0 ? 0.4f : -0.4f) : 1f)
];
foreach (var (name, seconds, quietFrom, g) in courses)
    for (int seed = 0; seed < 500; seed++) {
        List<Sound> sounds = Run(seed, seconds, g);
        string at = $"{name}, seed {seed}: ";
        Check(sounds.Count > 0 || name == "short peak", at + "no breath");
        Check(sounds.Zip(sounds.Skip(1)).All(p => p.Second.Start >= p.First.End), at + "overlap");
        Check(sounds.GroupBy(s => s.Breath.Kind).All(k => k.Zip(k.Skip(1)).All(p => p.First.Breath.Clip != p.Second.Breath.Clip)), at + "clip repeated");
        Check(sounds.All(s => s.Breath.Volume is > 0 and <= 1 && s.Breath.Pitch is > 0.9f and < 1.1f), at + "volume or pitch");
        Check(sounds.All(s => s.End < quietFrom), at + "not silent after recovery");
        Check(sounds.Count == 0 || !Inhale(sounds[^1]), at + "ends with an inhale");
        if (name == "short peak") Check(sounds.Count is 0 or 2, at + "more than one breath");
        if (name is "short pull" or "long pull") {
            float end = name == "short pull" ? 8.12f : 25.16f; // when the smoothed G falls under the hysteresis
            List<Sound> recovery = sounds.Where(s => s.Start > end).SkipWhile(s => !Inhale(s)).Where(Inhale).ToList();
            Check(name == "short pull" ? recovery.Count is 1 or 2 : recovery.Count is >= 3 and <= 5, at + $"{recovery.Count} recovery breaths");
            Check(recovery.Zip(recovery.Skip(1)).All(p => p.Second.Breath.Volume < p.First.Breath.Volume), at + "recovery gets louder");
            for (int i = 2; i < recovery.Count; i++)
                Check(recovery[i].Start - recovery[i - 1].Start > 0.8f * (recovery[i - 1].Start - recovery[i - 2].Start), at + "recovery gets faster");
        }
        if (name == "long pull") {
            float[] starts = sounds.Where(s => s.Start < 25 && Inhale(s)).Select(s => s.Start).ToArray();
            Check(starts.Zip(starts.Skip(1), (a, b) => MathF.Round(b - a, 2)).Distinct().Count() > starts.Length / 2, at + "same rhythm");
        }
    }

for (int seed = 0; seed < 100; seed++) {
    Check(Run(seed, 120, _ => 1f).Count == 0, "breath in level flight");
    Check(Run(seed, 120, _ => 4.9f).Count == 0, "breath under the limit");
    Check(Run(seed, 60, Pull(5, 30, -6)).Count == 0, "breath at negative G");
    Check(Run(seed, 60, t => t % 5 < Frame ? 12f : 1f).Count == 0, "breath after a jolt of one frame");
}
double Rate(float g) => Enumerable.Range(0, 100).Average(seed => Run(seed, 25, Pull(5, 25, g)).Count);
Check(Rate(9) > Rate(5.5f) * 1.1, "not more hurried at higher G");

Console.WriteLine("20 s pull at 7 G, from 5 s to 25 s (volume before the volume setting)");
foreach (Sound s in Run(1, 60, Pull(5, 25, 7)))
    Console.WriteLine($"{s.Start,6:F2} s  {s.Breath.Kind,-10} clip {s.Breath.Clip + 1,2}  volume {s.Breath.Volume:F2}  pitch {s.Breath.Pitch:F2}");
Console.WriteLine(failed ? "FAILED" : "OK");
return failed ? 1 : 0;

record Sound(float Start, float End, Breath Breath);
