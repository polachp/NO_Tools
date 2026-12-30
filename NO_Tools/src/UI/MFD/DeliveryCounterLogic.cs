using System;
using System.Collections.Generic;
using System.Linq;

namespace NO_Tactitools.UI.MFD;

// The time of one weapon in flight for the Delivery Counter, and the places of its fields.
// No Unity or game types here: tests/DeliveryCounterCheck runs it without the game.
// activeRange: the distance at which the missile's own radar turns on, 0 = it has none.
public class DeliveryCounterLogic(bool bomb, float activeRange, float launched) {
    private const float BoostTime = 3f; // a missile still gains speed, so distance / speed says nothing yet

    // Places in units of the target camera's canvas, 360 x 240 with the middle at 0. The game's texts leave the edges
    // free from -55 to 35: the bearing and the grid are below, the speeds above.
    public const float Side = 162f, HalfWidth = 18f, FirstRow = -45f, RowHeight = 20f, TimeWidth = 76f;
    public const float TimeSide = Side - HalfWidth - TimeWidth / 2f; // middle of the time, beside the yellow field

    private readonly Countdown _impact = new(), _active = new();
    private bool _seekerActive = activeRange <= 0f;

    public float? Impact => _impact.Value;

    public string Text =>
        _seekerActive ? _impact.Shown is { } t ? t + (bomb ? " TTI" : " TTG") : ""
        : _active.Shown is { } a ? a + " ACT" : "";

    // distance: to the position of the target that the player's side knows, null without one.
    // closing: speed toward it. fall: the part of gravity in that direction, for a bomb in free fall.
    public void Step(float now, float? distance, float closing, float fall, bool seekerActive) {
        if (!bomb && now - launched < BoostTime) distance = null;
        _seekerActive |= seekerActive || distance <= activeRange;
        _impact.Step(now, Seconds(distance, closing, fall));
        _active.Step(now, Seconds(distance - activeRange, closing, fall));
    }

    // The weapon that hits first. The current one stays until another is ahead by a second.
    public static DeliveryCounterLogic First(IEnumerable<DeliveryCounterLogic> flying, DeliveryCounterLogic current) {
        List<DeliveryCounterLogic> known = flying.Where(d => d.Impact != null).OrderBy(d => d.Impact).ToList();
        return known.Contains(current) && current.Impact - known[0].Impact < 1f ? current : known.FirstOrDefault();
    }

    // Solves distance = closing * t + fall / 2 * t^2. Null when the weapon does not get there at a sensible speed.
    public static float? Seconds(float? distance, float closing, float fall) {
        if (distance is not { } d || d < 0f) return null;
        float root = closing * closing + 2f * fall * d;
        if (root < 0f) return null;
        float speed = (closing + (float)Math.Sqrt(root)) / 2f; // average on the way
        return speed >= 20f && d / speed < 999f ? d / speed : null;
    }

    // Whether the weapon went off at its target, not whether it destroyed it.
    // direct: hit something else than terrain or water. surface: went off by touching something, not by its proximity fuse.
    // distance: from the middle of its target, null without a proximity fuse or a target.
    // The fuse goes off where the missile passes a part of the target, so within the target's radius, moved along
    // the target's way by at most fuseError seconds of its flight.
    public static bool IsHit(bool armed, bool direct, bool surface, float? distance, float radius, float fuseError, float targetSpeed) =>
        armed && (direct || !surface && distance <= radius + fuseError * targetSpeed);

    // Counts down by itself and moves to the new estimates slowly, so the shown number is steady.
    private class Countdown {
        private float _last, _estimated, _changed;
        public float? Value { get; private set; }
        public int? Shown { get; private set; }

        public void Step(float now, float? estimate) {
            float left = Math.Max((Value ?? 0f) - (now - _last), 0f);
            if (estimate is { } e) {
                Value = Value == null ? e : e + (left - e) * (float)Math.Exp(_last - now);
                _estimated = now;
            }
            else Value = Value == null || now - _estimated > 1f ? null : left; // a short gap is no reason to blink
            _last = now;

            if (Value is not { } v) Shown = null;
            else if (Shown is not { } s || (v < s - 0.5f || v > s + 1.5f) && now - _changed >= 0.5f) {
                Shown = (int)Math.Round(v);
                _changed = now;
            }
        }
    }
}
