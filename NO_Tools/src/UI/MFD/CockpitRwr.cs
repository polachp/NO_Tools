using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NO_Tactitools.Core;
using NO_Tactitools.UI.HUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Logic = NO_Tactitools.UI.MFD.CockpitRwrLogic;

namespace NO_Tactitools.UI.MFD;

// Radar warning receiver and fuel panel on the cockpit display, in place of the engine panels.
// Shows only what the game already tells the player elsewhere (radar pings, known missiles, notch line).
public static class CockpitRwr {
    // Everything placed for one aircraft. An aircraft without an entry keeps its original display.
    private class Layout {
        public string Aircraft; // AircraftParameters.aircraftName
        public string Panel; // hidden panel, path under the Canvas of the TacScreen; the page goes next to it
        public Vector2 Position; // center of the page from the center of the panel's parent
        public float Scale; // 1 = 380x246 canvas units
    }

    private static readonly Layout[] layouts = {
        new() { Aircraft = "T/A-30 Compass", Panel = "MainRight/EngPanel", Position = new Vector2(0, -49), Scale = 1f }
    };

    private class Threat {
        public Unit Emitter;
        public Vector3 Direction; // at the last ping, as the game's own warning
        public float Time;
        public bool Tracked;
        public string SamMissile;
    }

    private static Aircraft _aircraft;
    private static Layout _layout;
    private static CanvasGroup _panel; // hidden by alpha, so the engine telemetry keeps running behind the page
    private static Page _page;

    // The fuel text on the HUD is hidden while this is true.
    public static bool IsShown => _page != null && _page.Exists;

    [HarmonyPatch(typeof(TacScreen), "Initialize")]
    public static class InitPatch {
        public static void Postfix(TacScreen __instance, Aircraft aircraft) {
            try {
                _page = null; // the old one was destroyed with its TacScreen
                _panel = null;
                _aircraft = aircraft;
                _layout = layouts.FirstOrDefault(l => l.Aircraft == aircraft.GetAircraftParameters().aircraftName);
                if (_layout == null) return;
                Transform panel = __instance.transform.Find("Canvas/" + _layout.Panel);
                if (panel == null) {
                    Plugin.Logger.LogWarning($"[RWR] {_layout.Panel} not found, the display stays original.");
                    return;
                }
                if (!panel.TryGetComponent(out _panel)) _panel = panel.gameObject.AddComponent<CanvasGroup>();
                FlightHud hud = SceneSingleton<FlightHud>.i;
                if (hud != null) FuelHudComponent.AfterburnerDetector.Init(hud); // Fuel HUD can be off
            }
            catch (Exception ex) { Fail(ex); }
        }
    }

    [HarmonyPatch(typeof(TacScreen), "Update")]
    public static class UpdatePatch {
        public static void Postfix() {
            if (_panel == null || _aircraft == null) return;
            try {
                if (Plugin.cockpitRwrEnabled.Value != IsShown) {
                    if (IsShown) Remove();
                    else {
                        _page = new Page(_panel.transform, _layout);
                        _panel.alpha = 0f;
                    }
                }
                if (IsShown) _page.Update();
            }
            catch (Exception ex) { Fail(ex); }
        }
    }

    // Called by the game only for the player's own aircraft, while its display exists.
    [HarmonyPatch(typeof(TacScreen), "TacScreen_OnRadarWarning")]
    public static class RadarWarningPatch {
        public static void Postfix(Aircraft.OnRadarWarning source) {
            if (!source.detected || !IsShown) return;
            try { _page.Ping(source); }
            catch (Exception ex) { Fail(ex); }
        }
    }

    private static void Remove() {
        _page?.Destroy();
        _page = null;
        if (_panel != null) _panel.alpha = 1f;
    }

    // Back to the original display until the next aircraft.
    private static void Fail(Exception ex) {
        Plugin.Logger.LogError($"[RWR] Page turned off: {ex}");
        Remove();
        _panel = null;
    }

    private class Page {
        private const float TextSize = 18f; // the smallest text of the engine panels is about 16
        private const float Edge = 184f;

        private readonly GameObject _root;
        private readonly LineGraphic _lines;
        private readonly TextMeshProUGUI _reference;
        private readonly List<TextMeshProUGUI> _labels = [];
        private readonly List<Threat> _threats = [];
        private int _usedLabels;
        private float _lastUpdate;
        private Color _main;

        public bool Exists => _root != null;

        public Page(Transform panel, Layout layout) {
            _reference = panel.GetComponentInChildren<TextMeshProUGUI>(true); // font of the display
            _root = new GameObject("NO_CockpitRwr") { layer = panel.gameObject.layer };
            RectTransform rect = _root.AddComponent<RectTransform>(); // anchored to the center by default
            rect.SetParent(panel.parent, false);
            rect.SetSiblingIndex(panel.GetSiblingIndex() + 1);
            rect.anchoredPosition = layout.Position;
            rect.sizeDelta = new Vector2(380, 246);
            rect.localScale = Vector3.one * layout.Scale;
            _lines = _root.AddComponent<LineGraphic>();
            _lines.raycastTarget = false;
        }

        public void Destroy() {
            if (_root != null) UnityEngine.Object.Destroy(_root);
        }

        public void Ping(Aircraft.OnRadarWarning source) {
            Threat threat = _threats.Find(t => t.Emitter == source.emitter);
            if (threat == null) {
                threat = new Threat { Emitter = source.emitter, SamMissile = SamMissile(source.emitter) };
                _threats.Add(threat);
            }
            threat.Direction = source.emitter.transform.position - _aircraft.transform.position;
            threat.Time = Time.timeSinceLevelLoad;
            threat.Tracked = source.isTarget;
        }

        private static string SamMissile(Unit unit) {
            if (unit.definition is not VehicleDefinition { vehicleType: VehicleType.R_SAM or VehicleType.IR_SAM })
                return null;
            foreach (WeaponStation station in unit.weaponStations) {
                GameObject prefab = station.WeaponInfo != null ? station.WeaponInfo.weaponPrefab : null;
                if (prefab != null && prefab.TryGetComponent(out Missile missile) && missile.definition != null)
                    return missile.definition.unitName;
            }
            return null;
        }

        public void Update() {
            float now = Time.timeSinceLevelLoad;
            if (now - _lastUpdate < 0.05f) return; // the rate of the game's own display
            _lastUpdate = now;
            bool blinkOn = Logic.BlinkOn(now);
            ColorTheme theme = ThemeManager.Active.ColorTheme;
            _main = theme.AllClear;
            _lines.Clear();
            _usedLabels = 0;

            DrawScope();
            List<Missile> missiles = _aircraft.GetMissileWarningSystem().knownMissiles;
            DrawMissiles(missiles, theme, blinkOn);
            DrawThreats(missiles, now);
            DrawFuel(theme, blinkOn);
            DrawLights(blinkOn);

            for (int i = _usedLabels; i < _labels.Count; i++) _labels[i].enabled = false;
            _lines.SetVerticesDirty();
        }

        private void DrawScope() {
            Circle(Vector2.zero, Logic.OuterRing, 1.8f, _main);
            Circle(Vector2.zero, Logic.MiddleRing, 1.8f, _main);
            Circle(Vector2.zero, Logic.InnerRing, 1.8f, _main);
            for (int i = 0; i < 36; i++) {
                float angle = i * Mathf.PI / 18f;
                _lines.Add(Polar(angle, Logic.OuterRing), Polar(angle, Logic.OuterRing + 7f), 1.6f, _main);
            }
            // own aircraft
            _lines.Add(new Vector2(0, 10), new Vector2(0, -10), 2f, _main);
            _lines.Add(new Vector2(-8, 2), new Vector2(8, 2), 2f, _main);
            _lines.Add(new Vector2(-5, -8), new Vector2(5, -8), 2f, _main);
            Label("RWR", new Vector2(-Edge, 108), TextSize, _main, TextAlignmentOptions.MidlineLeft);
        }

        private void DrawMissiles(List<Missile> known, ColorTheme theme, bool blinkOn) {
            Vector3 position = _aircraft.transform.position;
            float Distance(Missile m) => Vector3.Distance(position, m.transform.position);
            List<Missile> missiles = known.Where(m => m != null).OrderByDescending(Distance).ToList(); // nearest on top

            Missile notched = missiles.LastOrDefault(m => Logic.HasEvasionLine(m.GetSeekerType()));
            if (notched != null) {
                Vector3 e = notched.GetEvasionPoint() - _aircraft.GlobalPosition();
                Vector3 v = _aircraft.rb.velocity; // linearVelocity in Unity 6, the build references 2022
                (float x, float z) = Logic.Notch(e.x, e.y, e.z, v.x, v.y, v.z);
                float angle = Bearing(new Vector3(x, 0, z));
                for (float r = 16f; r < Logic.OuterRing; r += 13f) {
                    _lines.Add(Polar(angle, r), Polar(angle, r + 8f), 2f, _main);
                    _lines.Add(Polar(angle, -r), Polar(angle, -r - 8f), 2f, _main);
                }
            }

            foreach (Missile missile in missiles) {
                float distance = Distance(missile);
                Color color = MissileColor(theme, distance).WithAlpha(blinkOn ? 1f : 0.35f);
                Vector2 at = Polar(Bearing(missile.transform.position - position), Logic.MissileRadius(distance));
                _lines.Add(at + new Vector2(-9, 0), at + new Vector2(9, 0), 18f, Color.black);
                Circle(at, 13f, 2.4f, color);
                Label("M", at, TextSize, color, TextAlignmentOptions.Midline);
            }

            float y = 108f;
            foreach (Missile missile in Logic.NearestThree(missiles, Distance)) {
                float distance = Distance(missile);
                Color color = MissileColor(theme, distance);
                Label(missile.GetSeekerType(), new Vector2(Edge, y), 20f, color, TextAlignmentOptions.MidlineRight);
                Label(UnitConverter.DistanceReading(distance), new Vector2(Edge, y - 19f), 20f, color,
                    TextAlignmentOptions.MidlineRight);
                y -= 42f;
            }
        }

        private static Color MissileColor(ColorTheme theme, float distance) =>
            distance <= Logic.CloseMissile ? theme.Alert : theme.Warning;

        private void DrawThreats(List<Missile> missiles, float now) {
            _threats.RemoveAll(t => t.Emitter == null || t.Emitter.disabled || now - t.Time >= Logic.SymbolLife);
            foreach (Threat threat in _threats) {
                if (threat.Emitter is Missile missile && missiles.Contains(missile)) continue; // drawn as M
                UnitDefinition definition = threat.Emitter.definition;
                bool known = _aircraft.NetworkHQ.trackingDatabase.ContainsKey(threat.Emitter.persistentID);
                bool isAircraft = threat.Emitter is Aircraft;
                Vector2 at = Polar(Bearing(threat.Direction), Logic.SymbolRadius(threat.Tracked));
                Label(Logic.Symbol(known, isAircraft, definition.unitName, definition.code, threat.SamMissile),
                    at, TextSize, _main, TextAlignmentOptions.Midline);
                if (threat.Tracked) _lines.Add(at + new Vector2(-13, -11), at + new Vector2(13, -11), 2.4f, _main);
                if (known && isAircraft) {
                    _lines.Add(at + new Vector2(-11, 10), at + new Vector2(0, 17), 2f, _main);
                    _lines.Add(at + new Vector2(0, 17), at + new Vector2(11, 10), 2f, _main);
                }
            }
        }

        private void DrawFuel(ColorTheme theme, bool blinkOn) {
            int percent = Mathf.Clamp(Mathf.RoundToInt(_aircraft.GetFuelLevel() * 100f), 0, 100); // as Fuel HUD
            int bingo = Plugin.cockpitRwrBingo.Value;
            Logic.FuelState state = Logic.Fuel(percent, bingo);
            Color color = state switch {
                Logic.FuelState.Low => theme.Alert,
                Logic.FuelState.Bingo => theme.Warning,
                _ => _main
            };
            Color value = state == Logic.FuelState.Bingo && !blinkOn ? color.WithAlpha(0.35f) : color;
            Label("FUEL", new Vector2(-Edge, -58), TextSize, _main, TextAlignmentOptions.MidlineLeft);
            Label(percent + "%", new Vector2(-Edge, -81), 24f, value, TextAlignmentOptions.MidlineLeft);
            Label(Logic.FuelCaption(state, bingo), new Vector2(-Edge, -105), TextSize, color,
                TextAlignmentOptions.MidlineLeft);
        }

        private void DrawLights(bool blinkOn) {
            LandingGear.GearState gear = _aircraft.gearState;
            DrawLight("GEAR", -41, Logic.Gear(gear == LandingGear.GearState.LockedExtended,
                gear is LandingGear.GearState.Extending or LandingGear.GearState.Retracting), blinkOn);
            DrawLight("BRK", -73,
                FuelHudComponent.AfterburnerDetector.IsAirbrakeOn() ? Logic.Light.On : Logic.Light.Off, blinkOn);
            DrawLight("AFT", -105,
                FuelHudComponent.AfterburnerDetector.IsAfterburnerOn() ? Logic.Light.On : Logic.Light.Off, blinkOn);
        }

        private void DrawLight(string text, float y, Logic.Light light, bool blinkOn) {
            const float left = Edge - 52f, half = 13f;
            bool on = light == Logic.Light.On || light == Logic.Light.Blink && blinkOn;
            Color dark = Color.Lerp(Color.black, _main, 0.4f);
            if (on) _lines.Add(new Vector2(left, y), new Vector2(Edge, y), half * 2f, _main);
            else {
                _lines.Add(new Vector2(left, y + half), new Vector2(Edge, y + half), 1.6f, dark);
                _lines.Add(new Vector2(left, y - half), new Vector2(Edge, y - half), 1.6f, dark);
                _lines.Add(new Vector2(left, y - half), new Vector2(left, y + half), 1.6f, dark);
                _lines.Add(new Vector2(Edge, y - half), new Vector2(Edge, y + half), 1.6f, dark);
            }
            Label(text, new Vector2(Edge - 26f, y), TextSize, on ? Color.black : dark, TextAlignmentOptions.Midline);
        }

        private static float Bearing(Vector3 direction) {
            Vector3 nose = _aircraft.transform.forward;
            return Logic.Bearing(direction.x, direction.z, nose.x, nose.z);
        }

        private static Vector2 Polar(float angle, float radius) =>
            new(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius);

        private void Circle(Vector2 center, float radius, float width, Color color) {
            int steps = radius > 20f ? 72 : 24;
            for (int i = 0; i < steps; i++)
                _lines.Add(center + Polar(i * 2f * Mathf.PI / steps, radius),
                    center + Polar((i + 1) * 2f * Mathf.PI / steps, radius), width, color);
        }

        private void Label(string text, Vector2 at, float size, Color color, TextAlignmentOptions alignment) {
            if (_usedLabels == _labels.Count) _labels.Add(CreateLabel());
            TextMeshProUGUI label = _labels[_usedLabels++];
            label.enabled = true;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.rectTransform.pivot = new Vector2(alignment switch {
                TextAlignmentOptions.MidlineLeft => 0f,
                TextAlignmentOptions.MidlineRight => 1f,
                _ => 0.5f
            }, 0.5f);
            label.rectTransform.anchoredPosition = at;
        }

        private TextMeshProUGUI CreateLabel() {
            GameObject obj = new("Label") { layer = _root.layer };
            obj.AddComponent<RectTransform>().SetParent(_root.transform, false);
            TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();
            label.font = _reference.font;
            label.fontSharedMaterial = _reference.fontSharedMaterial;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(200, 30);
            return label;
        }
    }

    // All lines of the page in one mesh, with soft edges.
    private class LineGraphic : MaskableGraphic {
        private readonly List<(Vector2 a, Vector2 b, float width, Color color)> _segments = [];

        public void Clear() => _segments.Clear();

        public void Add(Vector2 a, Vector2 b, float width, Color color) => _segments.Add((a, b, width, color));

        protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear();
            foreach ((Vector2 a, Vector2 b, float width, Color color) in _segments) {
                Vector2 along = (b - a).normalized;
                Vector2 side = new(-along.y, along.x);
                int first = vh.currentVertCount;
                for (int i = 0; i < 4; i++) { // soft edge, line, line, soft edge
                    Vector2 offset = side * (i switch { 0 => -width / 2f - 0.5f, 1 => -width / 2f + 0.5f,
                        2 => width / 2f - 0.5f, _ => width / 2f + 0.5f });
                    Color32 c = i is 0 or 3 ? color.WithAlpha(0f) : color;
                    vh.AddVert(a + offset, c, Vector4.zero);
                    vh.AddVert(b + offset, c, Vector4.zero);
                }
                for (int i = first; i < first + 6; i += 2) {
                    vh.AddTriangle(i, i + 1, i + 3);
                    vh.AddTriangle(i, i + 3, i + 2);
                }
            }
        }
    }
}
