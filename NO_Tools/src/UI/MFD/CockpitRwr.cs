using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NO_Tactitools.Core;
using NO_Tactitools.UI.HUD;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Logic = NO_Tactitools.UI.MFD.CockpitRwrLogic;

namespace NO_Tactitools.UI.MFD;

// Radar warning receiver with lights for gear, airbrake and afterburner on the cockpit display, in place of the engine panels.
// Shows only what the game already tells the player elsewhere (radar pings, known missiles, notch line).
public static class CockpitRwr {
    private class Threat {
        public Unit Emitter;
        public Vector3 Direction; // at the last ping, as the game's own warning
        public float Time;
        public bool Tracked;
        public string SamMissile;
    }

    private static Aircraft _aircraft;
    private static CockpitRwrLayout _layout;
    private static Transform _canvas; // null = the display stays original
    private static readonly List<Transform> _panels = [];
    private static Page _page;

    private static bool _gearTooFast;
    private static readonly TraverseCache<GearIndicator, bool> _tooFast = new("raiseGearPlayed");
    private static readonly TraverseCache<GearIndicator, Image> _gearIcon = new("gearIcon");
    private static readonly TraverseCache<PhysicalGearIndicator, bool> _tooFast3D = new("raiseGearPlayed");
    private static readonly TraverseCache<PhysicalGearIndicator, MeshRenderer> _gearIcon3D = new("gearIconRenderer");

    // The fuel text and the gear icon on the HUD are hidden while this is true.
    public static bool IsShown => _page != null && _page.Exists;

    // A text of the cockpit display, for its font. Null without a display.
    internal static TextMeshProUGUI DisplayText =>
        _panels.Count > 0 && _panels[0] != null ? _panels[0].GetComponentInChildren<TextMeshProUGUI>(true) : null;

    // First, so that an exception in another postfix on the display does not take the page with it.
    [HarmonyPatch(typeof(TacScreen), "Initialize"), HarmonyPriority(Priority.First)]
    public static class InitPatch {
        public static void Postfix(TacScreen __instance, Aircraft aircraft) {
            try {
                _page = null; // the old one was destroyed with its TacScreen
                _canvas = null;
                _panels.Clear();
                _gearTooFast = false;
                _aircraft = aircraft;
                string name = aircraft.GetAircraftParameters().aircraftName;
                _layout = CockpitRwrLayout.All.FirstOrDefault(l => l.Aircraft == name);
                if (_layout == null) return;
                Transform canvas = __instance.transform.Find("Canvas");
                foreach (string path in _layout.Panels) {
                    Transform panel = canvas.Find(path);
                    if (panel == null) {
                        Plugin.Logger.LogWarning($"[RWR] {path} not found, the display stays original.");
                        return;
                    }
                    _panels.Add(panel);
                }
                _canvas = canvas;
                FlightHud hud = SceneSingleton<FlightHud>.i;
                if (hud != null) FuelHudComponent.AfterburnerDetector.Init(hud); // Fuel HUD can be off
            }
            catch (Exception ex) { Fail(ex); }
        }
    }

    [HarmonyPatch(typeof(TacScreen), "Update"), HarmonyPriority(Priority.First)]
    public static class UpdatePatch {
        public static void Postfix() {
            if (_canvas == null || _aircraft == null || _canvas.lossyScale.x == 0f) return; // 0 = canvas not set up yet
            try {
                if (Plugin.cockpitRwrEnabled.Value != IsShown) {
                    if (IsShown) Remove();
                    else _page = new Page();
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

    // The game's icon of the landing gear. Its raiseGearPlayed is true exactly while the icon warns of the speed.
    // Refresh sets the icon every frame, so it comes back by itself without the page.
    [HarmonyPatch(typeof(GearIndicator), "Refresh")]
    public static class GearIconPatch {
        public static void Postfix(GearIndicator __instance) {
            if (!IsShown) return;
            _gearTooFast = _tooFast.GetValue(__instance, true);
            _gearIcon.GetValue(__instance, true).color = Color.clear; // the brake icon depends on its enabled
            __instance.enabled = true; // the game turns it off with the blinking icon, then no voice or light would follow
        }
    }

    [HarmonyPatch(typeof(PhysicalGearIndicator), "Refresh")]
    public static class PhysicalGearIconPatch {
        public static void Postfix(PhysicalGearIndicator __instance) {
            if (!IsShown) return;
            _gearTooFast = _tooFast3D.GetValue(__instance, true);
            _gearIcon3D.GetValue(__instance, true).enabled = false;
        }
    }

    private static void Remove() {
        _page?.Destroy();
        _page = null;
    }

    // Back to the original display until the next aircraft.
    private static void Fail(Exception ex) {
        Plugin.Logger.LogError($"[RWR] Page turned off: {ex}");
        Remove();
        _canvas = null;
    }

    private class Page {
        private readonly CockpitRwrLayout _at = _layout;
        private readonly float _scope = _layout.Radius / Logic.OuterRing; // scale of the circle
        private readonly float _symbol = _layout.Text / 18f; // scale of the symbols, follows the text
        private readonly GameObject _root;
        // The hidden panels, by the alpha of their renderers: the engine telemetry keeps running behind the page,
        // and neither the layout groups nor the boot sequence (alpha of the CanvasGroup) notice.
        private readonly HashSet<CanvasRenderer> _hidden = [];
        private readonly List<CanvasRenderer> _found = [];
        private readonly TextMeshProUGUI _reference;
        private readonly Layer _scopeLayer; // below the others, drawn only when its color changes
        private Color? _scopeColor;
        private readonly List<Layer> _layers = [];
        private readonly List<Threat> _threats = [];
        private int _usedLayers;
        private Layer _layer; // the one being drawn
        private float _lastUpdate, _lastHide;
        private int _objects; // in the whole aircraft, at the last HidePanels
        private Color _main;

        public bool Exists => _root != null;

        public Page() {
            _reference = DisplayText;
            _root = new GameObject("NO_CockpitRwr") { layer = _canvas.gameObject.layer };
            RectTransform rect = _root.AddComponent<RectTransform>(); // anchored to the center by default
            _root.AddComponent<LayoutElement>().ignoreLayout = true;
            rect.SetParent(_canvas, false);
            rect.sizeDelta = new Vector2(_at.Width, _at.Height);
            rect.anchoredPosition = new Vector2(_at.CenterX, _at.CenterY);
            rect.localScale = new Vector3(1f / _at.Stretch, 1f, 1f); // the glass stretches the picture
            // Into the part of the display with the panels, which the boot sequence turns on.
            rect.SetParent(_canvas.Find(_at.Panels[0].Split('/')[0]), true);
            _scopeLayer = new Layer(_root, _reference);
            HidePanels();
        }

        // Repeated, because a text creates another object for a character missing in its font (the degree sign) when it first shows it.
        private void HidePanels() {
            foreach (Transform panel in _panels) {
                panel.GetComponentsInChildren(true, _found);
                foreach (CanvasRenderer renderer in _found) // the page can be inside a panel
                    if (!_hidden.Contains(renderer) && !renderer.transform.IsChildOf(_root.transform)) {
                        renderer.SetAlpha(0f);
                        _hidden.Add(renderer);
                    }
            }
        }

        public void Destroy() {
            foreach (CanvasRenderer renderer in _hidden)
                if (renderer != null) renderer.SetAlpha(1f);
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
            // Only after something was created in the aircraft, and once a second in case as much was destroyed.
            if (_canvas.hierarchyCount != _objects || now - _lastHide >= 1f) {
                _objects = _canvas.hierarchyCount;
                _lastHide = now;
                HidePanels();
            }
            bool blinkOn = Logic.BlinkOn(now);
            ColorTheme theme = ThemeManager.Active.ColorTheme;
            _main = theme.AllClear;
            if (_scopeColor != _main) {
                _scopeColor = _main;
                DrawScope();
            }
            _usedLayers = 0;
            NextLayer();

            List<Missile> known = _aircraft.GetMissileWarningSystem().knownMissiles;
            Vector3 position = _aircraft.transform.position;
            float Distance(Missile m) => Vector3.Distance(position, m.transform.position);
            List<Missile> missiles = known.Where(m => m != null).OrderByDescending(Distance).ToList(); // nearest on top

            DrawEvasionLine(missiles.LastOrDefault(m => Logic.HasEvasionLine(m.GetSeekerType())));
            DrawMissileList(Logic.Nearest(missiles, 1 + CockpitRwrLayout.Others, Distance), Distance, theme);
            DrawLights(theme, blinkOn);
            // Symbols from the least dangerous, each in its own layer above the previous one.
            DrawThreats(known, now, theme);
            foreach (Missile missile in missiles)
                DrawMissile(missile, Distance(missile), missile == missiles.Last(), theme, blinkOn);

            for (int i = 0; i < _layers.Count; i++) _layers[i].Show(i < _usedLayers);
        }

        private void NextLayer() {
            if (_usedLayers == _layers.Count) _layers.Add(new Layer(_root, _reference));
            _layer = _layers[_usedLayers++];
            _layer.Clear();
        }

        // The size and the places are those of the aircraft, which has a page of its own.
        private void DrawScope() {
            _layer = _scopeLayer;
            _layer.Clear();
            Vector2 center = new(_at.CircleX, _at.CircleY);
            Circle(center, Logic.OuterRing * _scope, 1.8f, _main);
            Circle(center, Logic.MiddleRing * _scope, 1.8f, _main);
            Circle(center, Logic.InnerRing * _scope, 1.8f, _main);
            int ticks = _scope < 0.65f ? 12 : 36; // small circles
            for (int i = 0; i < ticks; i++) {
                float angle = i * 2f * Mathf.PI / ticks;
                Line(OnScope(angle, Logic.OuterRing), OnScope(angle, Logic.OuterRing * Logic.WithTicks), 1.6f, _main);
            }
            // own aircraft
            Line(center + new Vector2(0, 10) * _scope, center + new Vector2(0, -10) * _scope, 2f, _main);
            Line(center + new Vector2(-8, 2) * _scope, center + new Vector2(8, 2) * _scope, 2f, _main);
            Line(center + new Vector2(-5, -8) * _scope, center + new Vector2(5, -8) * _scope, 2f, _main);
            _layer.Show(true);
        }

        private void DrawEvasionLine(Missile missile) {
            if (missile == null) return;
            Vector3 e = missile.GetEvasionPoint() - _aircraft.GlobalPosition();
            Vector3 v = _aircraft.rb.velocity; // linearVelocity in Unity 6, the build references 2022
            (float x, float z) = Logic.Notch(e.x, e.y, e.z, v.x, v.y, v.z);
            float angle = Bearing(new Vector3(x, 0, z));
            for (float r = 16f; r < Logic.OuterRing; r += 13f) {
                Line(OnScope(angle, r), OnScope(angle, r + 8f), 2f, _main);
                Line(OnScope(angle, -r), OnScope(angle, -r - 8f), 2f, _main);
            }
        }

        private void DrawMissile(Missile missile, float distance, bool nearest, ColorTheme theme, bool blinkOn) {
            NextLayer();
            Color color = Color.Lerp(Color.black, MissileColor(theme, distance), blinkOn ? 1f : 0.35f); // covers the rings
            Vector2 at = OnScope(Bearing(missile.transform.position - _aircraft.transform.position),
                Logic.MissileRadius(distance));
            string seeker = missile.GetSeekerType();
            float size = Logic.SymbolSize(seeker, nearest) * _symbol;
            _layer.MissileShape(seeker, Logic.MissileSymbol(seeker), at, size, size, 2.6f * _symbol, (nearest ? 16f : 12f) * _symbol, color);
        }

        private void DrawMissileList(List<Missile> missiles, Func<Missile, float> distanceOf, ColorTheme theme) {
            for (int i = 0; i < missiles.Count; i++) {
                float distance = distanceOf(missiles[i]);
                Color color = MissileColor(theme, distance);
                string seeker = missiles[i].GetSeekerType(), reading = UnitConverter.DistanceReading(distance);
                if (i == 0) {
                    (float size, float y) = _at.DistanceAt(reading);
                    _layer.NearestMissile(seeker, reading, new Vector2(_at.MissileX, y), size,
                        new Vector2(_at.TagX, _at.TagY), _at.TagText, _at.TagHeight, color);
                }
                else {
                    string text = Logic.OtherMissile(seeker, reading);
                    Label(text, new Vector2(_at.MissileX, _at.OtherY - (i - 1) * _at.OtherLine), _at.OtherText(i - 1, text),
                        color, TextAlignmentOptions.MidlineLeft);
                }
            }
        }

        private void DrawThreats(List<Missile> missiles, float now, ColorTheme theme) {
            _threats.RemoveAll(t => t.Emitter == null || t.Emitter.disabled || now - t.Time >= Logic.SymbolLife);
            // Known missiles have their own symbol.
            List<Threat> shown = _threats.Where(t => !(t.Emitter is Missile m && missiles.Contains(m))).ToList();
            foreach (Threat threat in shown.OrderBy(t => t.Tracked)) {
                UnitDefinition definition = threat.Emitter.definition;
                bool known = IsKnown(threat.Emitter);
                Color color = threat.Tracked ? theme.Alert : theme.Warning;
                bool isAircraft = threat.Emitter is Aircraft;
                string symbol = Logic.Symbol(known, isAircraft, definition.unitName, definition.code, threat.SamMissile);
                Vector2 at = OnScope(Bearing(threat.Direction), Logic.SymbolRadius(threat.Tracked));
                NextLayer();
                Backing(at, 11f * symbol.Length + 2f, 18f);
                Label(symbol, at, _at.Text, color, TextAlignmentOptions.Midline);
                Vector2 Part(float x, float y) => at + new Vector2(x, y) * _symbol;
                if (threat.Tracked) Line(Part(-13, -11), Part(13, -11), 2.4f, color);
                if (known && isAircraft) {
                    Line(Part(-11, 10), Part(0, 17), 2f, color);
                    Line(Part(0, 17), Part(11, 10), 2f, color);
                }
            }
            DrawLock(Logic.NearestLock(shown.Where(t => t.Tracked), t => KnownDistance(t.Emitter))?.Emitter, theme);
        }

        private static bool IsKnown(Unit unit) =>
            _aircraft.NetworkHQ.trackingDatabase.ContainsKey(unit.persistentID);

        // To the position your side knows, null when it knows none.
        private static float? KnownDistance(Unit unit) =>
            IsKnown(unit) && _aircraft.NetworkHQ.TryGetKnownPosition(unit, out GlobalPosition position)
                ? (position - _aircraft.GlobalPosition()).magnitude : null;

        private void DrawLock(Unit unit, ColorTheme theme) {
            if (unit == null) return;
            void Row(int row, string text) => Label(text, new Vector2(_at.LockX, _at.LockY - row * _at.LockLine),
                _at.LockText, theme.Alert, TextAlignmentOptions.MidlineRight);
            Row(0, "LOCK");
            Row(1, Logic.ShortName(IsKnown(unit), unit.definition.unitName, unit.definition.code));
            if (KnownDistance(unit) is { } distance) Row(2, UnitConverter.DistanceReading(distance));
        }

        private void DrawLights(ColorTheme theme, bool blinkOn) {
            LandingGear.GearState gear = _aircraft.gearState;
            int index = 0;
            DrawLight(index++, "GEAR", Logic.Gear(gear == LandingGear.GearState.LockedExtended,
                gear is LandingGear.GearState.Extending or LandingGear.GearState.Retracting, _gearTooFast), theme, blinkOn);
            if (FuelHudComponent.AfterburnerDetector.HasAirbrake)
                DrawLight(index++, "BRK",
                    FuelHudComponent.AfterburnerDetector.IsAirbrakeOn() ? Logic.Light.On : Logic.Light.Off, theme, blinkOn);
            if (FuelHudComponent.AfterburnerDetector.HasAfterburner)
                DrawLight(index, "AFT",
                    FuelHudComponent.AfterburnerDetector.IsAfterburnerOn() ? Logic.Light.On : Logic.Light.Off, theme, blinkOn);
        }

        private void DrawLight(int index, string text, Logic.Light light, ColorTheme theme, bool blinkOn) {
            float left = _at.LightX + index * _at.LightStepX, right = left + _at.LightWidth;
            float y = _at.LightY + index * _at.LightStepY, half = _at.LightHeight / 2f;
            bool on = light is Logic.Light.On or Logic.Light.Warning || light == Logic.Light.Blink && blinkOn;
            Color dark = Color.Lerp(Color.black, _main, 0.4f);
            if (on) Line(new Vector2(left, y), new Vector2(right, y), half * 2f,
                light == Logic.Light.Warning ? theme.Warning : _main);
            else {
                Line(new Vector2(left, y + half), new Vector2(right, y + half), 1.6f, dark);
                Line(new Vector2(left, y - half), new Vector2(right, y - half), 1.6f, dark);
                Line(new Vector2(left, y - half), new Vector2(left, y + half), 1.6f, dark);
                Line(new Vector2(right, y - half), new Vector2(right, y + half), 1.6f, dark);
            }
            Label(text, new Vector2((left + right) / 2f, y), _at.Text, on ? Color.black : dark,
                TextAlignmentOptions.Midline);
        }

        private static float Bearing(Vector3 direction) {
            Vector3 nose = _aircraft.transform.forward;
            return Logic.Bearing(direction.x, direction.z, nose.x, nose.z);
        }

        private static Vector2 Polar(float angle, float radius) =>
            new(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius);

        // radius in the units of CockpitRwrLogic
        private Vector2 OnScope(float angle, float radius) =>
            new Vector2(_at.CircleX, _at.CircleY) + Polar(angle, radius * _scope);

        private void Circle(Vector2 center, float radius, float width, Color color) {
            int steps = radius > 20f ? 72 : 24;
            for (int i = 0; i < steps; i++)
                Line(center + Polar(i * 2f * Mathf.PI / steps, radius),
                    center + Polar((i + 1) * 2f * Mathf.PI / steps, radius), width, color);
        }

        private void Line(Vector2 a, Vector2 b, float width, Color color) => _layer.Lines.Add(a, b, width, color);

        // Black area under a symbol, covers the rings and less dangerous symbols.
        private void Backing(Vector2 at, float width, float height) {
            Vector2 half = new(width / 2f * _symbol, 0f);
            Line(at - half, at + half, height * _symbol, Color.black);
        }

        private void Label(string text, Vector2 at, float size, Color color, TextAlignmentOptions alignment) =>
            _layer.Label(text, at, size, color, alignment);
    }

    internal static Color MissileColor(ColorTheme theme, float distance) =>
        distance <= Logic.CloseMissile ? theme.Alert : theme.Warning;

    // Lines with labels above them. A later layer covers the earlier ones.
    internal class Layer {
        public readonly LineGraphic Lines;
        private readonly TMP_Text _reference;
        private readonly Material _material;
        private readonly List<TextMeshProUGUI> _labels = [];
        private int _usedLabels;

        public Layer(GameObject page, TMP_Text reference, Material material = null) {
            _reference = reference;
            _material = material != null ? material : reference.fontSharedMaterial;
            GameObject obj = new("Layer") { layer = page.layer };
            obj.AddComponent<RectTransform>().SetParent(page.transform, false);
            Lines = obj.AddComponent<LineGraphic>();
            Lines.raycastTarget = false;
        }

        public void Clear() {
            Lines.Clear();
            _usedLabels = 0;
        }

        public void Show(bool used) {
            if (Lines.gameObject.activeSelf != used) Lines.gameObject.SetActive(used);
            if (!used) return;
            for (int i = _usedLabels; i < _labels.Count; i++) _labels[i].enabled = false;
            Lines.SetVerticesDirty();
        }

        public void Label(string text, Vector2 at, float size, Color color, TextAlignmentOptions alignment, bool bold = false) {
            if (_usedLabels == _labels.Count) _labels.Add(CreateLabel());
            TextMeshProUGUI label = _labels[_usedLabels++];
            label.enabled = true;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.color = color;
            label.alignment = alignment;
            label.rectTransform.pivot = new Vector2(alignment switch {
                TextAlignmentOptions.MidlineLeft => 0f,
                TextAlignmentOptions.MidlineRight => 1f,
                _ => 0.5f
            }, 0.5f);
            label.rectTransform.anchoredPosition = at;
        }

        // Filled shape with dark letters or hollow shape with colored letters.
        public void MissileShape(string seeker, string text, Vector2 at, float width, float height, float line,
            float textSize, Color color) {
            void Fill(float inset, Color fill) => Lines.Fill(
                Logic.MissileShape(seeker, width, height, inset).Select(c => at + new Vector2(c.x, c.y)).ToArray(), fill);
            bool hollow = Logic.IsHollow(seeker);
            Fill(0f, color);
            if (hollow) Fill(line, Color.black);
            Label(text, at, textSize, hollow ? color : Color.black, TextAlignmentOptions.Midline, true);
        }

        // Large distance and the tag with the type. at, tagAt: left edge (at: right edge with MidlineRight) and middle of the line.
        public void NearestMissile(string seeker, string reading, Vector2 at, float size, Vector2 tagAt, float tagText,
            float tagHeight, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft) {
            (string number, string unit) = Logic.SplitReading(reading);
            Label($"{number}<size={Logic.UnitSize * 100f:F0}%>{unit}</size>", at, size, color, alignment, true);
            float width = Logic.TagWidth(seeker, tagText, tagHeight);
            MissileShape(seeker, Logic.MissileTag(seeker), tagAt + new Vector2(width / 2f, 0f), width, tagHeight,
                0.085f * tagHeight, tagText, color);
        }

        private TextMeshProUGUI CreateLabel() {
            GameObject obj = new("Label") { layer = Lines.gameObject.layer };
            obj.AddComponent<RectTransform>().SetParent(Lines.transform, false);
            TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();
            label.font = _reference.font;
            label.fontSharedMaterial = _material;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(200, 30);
            return label;
        }
    }

    // All lines and filled shapes of one layer in one mesh, with soft edges. The shapes are below the lines.
    internal class LineGraphic : MaskableGraphic {
        private readonly List<(Vector2 a, Vector2 b, float width, Color color)> _segments = [];
        private readonly List<(Vector2[] corners, Color color)> _fills = [];

        public void Clear() {
            _segments.Clear();
            _fills.Clear();
        }

        public void Fill(Vector2[] corners, Color color) => _fills.Add((corners, color)); // convex

        public void Add(Vector2 a, Vector2 b, float width, Color color) => _segments.Add((a, b, width, color));

        protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear();
            foreach ((Vector2[] corners, Color color) in _fills) {
                int first = vh.currentVertCount, count = corners.Length;
                Vector2 middle = corners.Aggregate((a, b) => a + b) / count;
                foreach (Vector2 corner in corners) {
                    Vector2 edge = new(Mathf.Clamp(corner.x - middle.x, -0.5f, 0.5f), Mathf.Clamp(corner.y - middle.y, -0.5f, 0.5f));
                    vh.AddVert(corner - edge, (Color32)color, Vector4.zero);
                    vh.AddVert(corner + edge, (Color32)color.WithAlpha(0f), Vector4.zero);
                }
                for (int i = 0; i < count; i++) {
                    int a = first + 2 * i, b = first + 2 * ((i + 1) % count);
                    vh.AddTriangle(first, a, b);
                    vh.AddTriangle(a, a + 1, b + 1);
                    vh.AddTriangle(a, b + 1, b);
                }
            }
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
