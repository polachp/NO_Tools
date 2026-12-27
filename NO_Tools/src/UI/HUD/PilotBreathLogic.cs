using System;

namespace NO_Tactitools.UI.HUD;

public enum BreathKind { InhaleFast, InhaleSlow, ExhaleFast, ExhaleSlow }

// One sound. Volume is 0-1, before the volume setting.
public readonly struct Breath(BreathKind kind, int clip, float volume, float pitch) {
    public readonly BreathKind Kind = kind;
    public readonly int Clip = clip;
    public readonly float Volume = volume, Pitch = pitch;
}

// The rhythm of the pilot's breathing under G, without Unity. It knows only the G the game shows and its recent course.
// clipSeconds: the real lengths of the decoded clips, by BreathKind; every kind needs at least one.
public sealed class PilotBreathLogic(Random random, float[][] clipSeconds) {
    const float Smoothing = 0.25f; // seconds; hides jolts such as a touchdown
    const float Hysteresis = 0.5f; // G
    const float LongPull = 15f; // seconds

    readonly int[] _last = [-1, -1, -1, -1];
    float _g = 1f;
    bool _straining;
    float _pull; // seconds of the current pull
    float _effort; // seconds of recent pulls, more at higher G, falls at half the speed
    float _sound, _pause; // seconds left of the playing clip and of the silence after it
    bool _inhaled, _doubled;
    int _recovery; // breaths left after the pull
    float _fade, _slowFrom;

    // Call every frame; returns the breath to start now.
    public Breath? Step(float dt, float g, float limit) {
        _g += (g - _g) * (1f - (float)Math.Exp(-dt / Smoothing));
        bool straining = _g >= (_straining ? limit - Hysteresis : limit);
        if (straining != _straining) {
            _straining = straining;
            _pause = Between(0f, 0.3f); // the hold or the rest ends early
            if (straining) _pull = 0f;
            else {
                _fade = 1f;
                _slowFrom = Between(0.5f, 0.8f);
                // A shorter peak is one breath, it adds no recovery.
                if (_pull >= 1f) _recovery = Math.Min(5, 1 + (int)(_effort / 5f + Between(0f, 1f)));
            }
        }
        if (straining) {
            _pull += dt;
            _effort = Math.Min(LongPull, _effort + dt * (1f + Math.Max(0f, _g - limit) / 4f));
        }
        else _effort = Math.Max(0f, _effort - dt / 2f);

        if (_sound > 0f) { _sound -= dt; return null; }
        if (_pause > 0f) { _pause -= dt; return null; }
        if (straining) return Strain(limit);
        if (_inhaled || _recovery > 0) return Recover();
        return null;
    }

    Breath Strain(float limit) {
        float hurry = 0.5f * Clamp01((_g - limit) / 4f) + 0.5f * _effort / LongPull;
        float volume = Lerp(0.65f, 1f, hurry) * Between(0.85f, 1f);
        if (!_inhaled) {
            _inhaled = true;
            float way = Between(0f, 1f);
            _pause = _effort > 3f && way < 0.12f ? Between(0.05f, 0.2f) // extra short breath
                : Lerp(2.6f, 1.1f, hurry) * Between(0.7f, 1.3f); // hold
            return Play(BreathKind.InhaleFast, volume);
        }
        if (!_doubled && _effort > 3f && Between(0f, 1f) < 0.12f) { // one more gulp of air, then out
            _doubled = true;
            _pause = Between(0.1f, 0.6f);
            return Play(BreathKind.InhaleFast, volume * 0.8f);
        }
        _inhaled = _doubled = false;
        _pause = Between(0f, 1f) < 0.1f ? Between(0.5f, 0.9f) : Lerp(0.4f, 0.1f, hurry) * Between(0.6f, 1.4f);
        return Play(BreathKind.ExhaleFast, volume);
    }

    // Each breath is quieter than the last one, with a longer rest after it.
    Breath Recover() {
        if (!_inhaled) {
            _inhaled = true;
            _recovery--;
            _fade *= Between(0.72f, 0.85f);
            _pause = Between(0.03f, 0.2f);
            return Play(_fade < _slowFrom ? BreathKind.InhaleSlow : BreathKind.InhaleFast, 0.8f * _fade);
        }
        _inhaled = _doubled = false;
        _pause = 0.15f + 1.5f * (1f - _fade) * Between(0.85f, 1.15f);
        return Play(_fade < _slowFrom ? BreathKind.ExhaleSlow : BreathKind.ExhaleFast, 0.8f * _fade);
    }

    Breath Play(BreathKind kind, float volume) {
        float[] seconds = clipSeconds[(int)kind];
        ref int last = ref _last[(int)kind];
        last = last < 0 ? random.Next(seconds.Length) : (last + 1 + random.Next(Math.Max(1, seconds.Length - 1))) % seconds.Length;
        float pitch = Between(0.94f, 1.06f);
        _sound = seconds[last] / pitch;
        return new Breath(kind, last, volume, pitch);
    }

    float Between(float from, float to) => Lerp(from, to, (float)random.NextDouble());
    static float Lerp(float from, float to, float t) => from + (to - from) * t;
    static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
}
