using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using NO_Tactitools.Core;
using TMPro;
using UnityEngine;
using Logic = NO_Tactitools.UI.MFD.DeliveryCounterLogic;

namespace NO_Tactitools.UI.MFD;

// Counts the player's missiles (left) and bombs (right) in the target camera: in flight, hit, missed,
// with the time of the one that hits first.
public static class DeliveryCounter {
    private const float ResultTime = 3f;
    private static readonly Color _dark = new(0f, 0f, 0f, 0.8f), _flying = new(1f, 1f, 0f, 0.8f),
        _hit = new(0f, 1f, 0f, 0.8f), _missed = new(1f, 0f, 0f, 0.8f);

    private class Delivery {
        public Aircraft Owner;
        public bool Bomb, FreeFall, KeepsTarget;
        public float? FuseError; // of the proximity fuse, null = it has none
        public Unit Target;
        public Logic Time;
        public bool? Hit; // null = in flight
        public float Ended;
    }

    private static readonly TraverseCache<ARHSeeker, float> _activeRange = new("terminalRange");
    private static readonly Dictionary<Missile, Delivery> _deliveries = [];
    private static readonly Logic[] _first = new Logic[2]; // whose time is shown, missiles and bombs
    private static TargetScreenUI _screen;
    private static CockpitRwr.Layer _layer;
    private static (string missiles, string bombs) _drawn;

    // Recorded with the option off too, so that turning it on counts the weapons already in flight.
    [HarmonyPatch(typeof(Missile), "StartMissile")]
    public static class LaunchPatch {
        public static void Postfix(Missile __instance) {
            try {
                Aircraft aircraft = GameBindings.Player.Aircraft.GetAircraft(silent: true);
                if (aircraft == null || __instance.owner != aircraft) return;
                WeaponInfo info = __instance.GetWeaponInfo();
                bool bomb = info.bomb || info.glideBomb;
                MissileSeeker seeker = __instance.GetComponent<MissileSeeker>();
                __instance.targetID.TryGetUnit(out Unit target);
                _deliveries[__instance] = new Delivery {
                    Owner = aircraft,
                    Bomb = bomb,
                    FreeFall = info.bomb,
                    // Optical seekers clear the target whenever they do not see it, but still fly to it.
                    KeepsTarget = seeker != null && seeker.GetSeekerType() == "Optical",
                    // The seeker says it also to a multiplayer client, where the game never turns the fuse on.
                    FuseError = seeker != null && seeker.proximityFuse
                        ? Traverse.Create(__instance).Field("proxyFuse").Field("maxError").GetValue<float>() : null,
                    Target = target,
                    Time = new Logic(bomb, seeker is ARHSeeker radar ? _activeRange.GetValue(radar, silent: true) : 0f, Time.time)
                };
            }
            catch (Exception e) {
                Plugin.Logger.LogError("[DC] " + e); // the game still has to finish the launch
            }
        }
    }

    [HarmonyPatch(typeof(Missile), "UserCode_RpcDetonate_897349600")]
    public static class DetonationPatch {
        // relativeUnit: the missile's target within 200 m, pos: the place of the explosion from it.
        public static void Postfix(Missile __instance, Unit relativeUnit, Vector3 pos, bool armed, bool hitArmor, Vector3 normal) {
            if (!_deliveries.TryGetValue(__instance, out Delivery delivery)) return;
            bool atTarget = relativeUnit != null && delivery.FuseError != null;
            End(delivery, Logic.IsHit(armed, hitArmor,
                normal.sqrMagnitude < 2f, // a direction after a touch, the velocity of the missile otherwise
                atTarget ? pos.magnitude : null,
                atTarget ? relativeUnit.maxRadius : 0f,
                delivery.FuseError ?? 0f,
                atTarget && relativeUnit.rb != null ? relativeUnit.rb.velocity.magnitude : 0f));
        }
    }

    // Runs while the texts of the target camera are on.
    [HarmonyPatch(typeof(TargetScreenUI), "LateUpdate")]
    public static class ScreenPatch {
        public static void Postfix(TargetScreenUI __instance) {
            Aircraft aircraft = GameBindings.Player.Aircraft.GetAircraft(silent: true);
            foreach ((Missile missile, Delivery delivery) in _deliveries.ToList()) {
                if (delivery.Hit == null && missile == null) End(delivery, false); // gone without an explosion
                if (delivery.Owner != aircraft || delivery.Hit != null && Time.time - delivery.Ended > ResultTime)
                    _deliveries.Remove(missile);
                else if (delivery.Hit == null) UpdateTime(missile, delivery);
            }
            Draw(__instance);
        }
    }

    private static void End(Delivery delivery, bool hit) {
        delivery.Hit = hit;
        delivery.Ended = Time.time;
    }

    private static void UpdateTime(Missile missile, Delivery delivery) {
        if (missile.targetID.TryGetUnit(out Unit target)) delivery.Target = target;
        else if (!delivery.KeepsTarget) delivery.Target = null;
        target = delivery.Target;
        float? distance = null;
        float closing = 0f, fall = 0f;
        FactionHQ hq = missile.NetworkHQ;
        if (target != null && hq != null && hq.TryGetKnownPosition(target, out GlobalPosition known)) {
            Vector3 way = known - missile.GlobalPosition(), direction = way.normalized;
            // The speed of the target is known only while the side tracks it.
            Vector3 speed = target.rb != null && hq.IsTargetBeingTracked(target) ? target.rb.velocity : Vector3.zero;
            distance = way.magnitude;
            closing = Vector3.Dot(missile.rb.velocity - speed, direction); // linearVelocity in Unity 6, the build references 2022
            if (delivery.FreeFall) fall = -9.81f * direction.y;
        }
        delivery.Time.Step(Time.time, distance, closing, fall, missile.seekerMode != Missile.SeekerMode.passive);
    }

    private static void Draw(TargetScreenUI screen) {
        if (_screen != screen) { // the game creates a new one with every aircraft
            _screen = screen;
            GameObject page = new("NO_DeliveryCounter") { layer = screen.gameObject.layer };
            page.AddComponent<RectTransform>().SetParent(screen.transform, false); // anchored to the center by default
            _layer = new CockpitRwr.Layer(page, screen.GetComponentInChildren<TextMeshProUGUI>(true));
            _drawn = default;
        }
        (string, string) state = (State(false), State(true));
        if (state == _drawn) return;
        _drawn = state;
        _layer.Clear();
        DrawSide(-1f, "M", _drawn.missiles);
        DrawSide(1f, "B", _drawn.bombs);
        _layer.Show(true);
    }

    // What one side shows: in flight|time|hit|missed, empty when there is nothing or the option is off.
    private static string State(bool bomb) {
        if (!Plugin.deliveryCounterEnabled.Value) return "";
        List<Delivery> all = _deliveries.Values.Where(d => d.Bomb == bomb).ToList();
        if (all.Count == 0) return "";
        ref Logic first = ref _first[bomb ? 1 : 0];
        first = Logic.First(all.Where(d => d.Hit == null).Select(d => d.Time), first);
        string Count(bool? hit) => all.Count(d => d.Hit == hit).ToString(CultureInfo.InvariantCulture);
        return string.Join("|", Count(null), first?.Text, Count(true), Count(false));
    }

    private static void DrawSide(float side, string name, string state) {
        if (state == "") return;
        string[] fields = state.Split('|');
        float y = Logic.FirstRow;
        Field(side * Logic.Side, y, Logic.HalfWidth, name, Color.white, _dark);
        if (fields[1] != "")
            Field(side * Logic.TimeSide, y + Logic.RowHeight, Logic.TimeWidth / 2f, fields[1], Color.white, _dark);
        foreach ((string count, Color color) in new[] { (fields[0], _flying), (fields[2], _hit), (fields[3], _missed) })
            if (count != "0") Field(side * Logic.Side, y += Logic.RowHeight, Logic.HalfWidth, count, Color.black, color);
    }

    private static void Field(float x, float y, float halfWidth, string text, Color color, Color fill) {
        const float halfHeight = Logic.RowHeight / 2f;
        _layer.Lines.Fill([
            new(x - halfWidth, y - halfHeight), new(x - halfWidth, y + halfHeight),
            new(x + halfWidth, y + halfHeight), new(x + halfWidth, y - halfHeight)
        ], fill);
        _layer.Label(text, new Vector2(x, y), 18f, color, TextAlignmentOptions.Midline, bold: true);
    }
}
