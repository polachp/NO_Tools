// Shows the incoming missiles above the small map as the Cockpit RWR does, in place of the game's "MSL [ARH] 3.2km",
// in the 3D HUD and the legacy canvas HUD. Only the missiles the game lists there itself.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NO_Tactitools.Core;
using NO_Tactitools.UI.MFD;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using Layout = NO_Tactitools.UI.HUD.HudMissilesLayout;
using Logic = NO_Tactitools.UI.MFD.CockpitRwrLogic;

namespace NO_Tactitools.UI.HUD;

public static class HudMissiles {
    private const float Font3D = 0.1f; // units of a TextMeshPro object / its font size
    private const float BoldGrowth = 7.4f; // about as bold as on the Cockpit RWR; 27.75 = the game's material, unreadable
    private const float LegacyGap = 16f; // from the map to the game's list, in canvas units

    private static readonly TraverseCache<PhysicalThreatDisplayOverlay, List<PhysicalThreatItem>> _threats = new("activeThreats");
    private static readonly TraverseCache<PhysicalThreatDisplayOverlay, GameObject> _prefab = new("threatItemPrefab");
    private static readonly TraverseCache<PhysicalThreatDisplayOverlay, Transform> _stack = new("threatStackRoot");
    private static readonly TraverseCache<PhysicalThreatDisplayOverlay, float> _mapFraction = new("mapAnchorFractionX");
    private static readonly TraverseCache<PhysicalThreatItem, TextMeshPro> _threatText = new("threatText");
    private static readonly TraverseCache<GIndicators, TextMeshProUGUI> _legacyText = new("gForceLabel");
    private static readonly List<Renderer> _renderers = [];
    private static Display _physical, _legacy;
    private static bool _failed; // the game's own list stays until the game is closed

    private static bool IsOn => Plugin.hudMissilesEnabled.Value && !_failed;

    // --- 3D HUD ---
    [HarmonyPatch(typeof(PhysicalThreatDisplayOverlay), "LateUpdate")]
    public static class PhysicalPatch {
        public static void Postfix(PhysicalThreatDisplayOverlay __instance) {
            try {
                List<PhysicalThreatItem> threats = _threats.GetValue(__instance, true);
                foreach (PhysicalThreatItem threat in threats) {
                    threat.GetComponentsInChildren(true, _renderers);
                    foreach (Renderer renderer in _renderers) renderer.forceRenderingOff = IsOn;
                }
                CameraStateManager camera = SceneSingleton<CameraStateManager>.i;
                if (!IsOn || threats.Count == 0 || camera == null || camera.mainCamera == null) {
                    _physical?.Hide();
                    return;
                }
                if (_physical is not { Exists: true }) _physical = CreatePhysical(__instance);
                if (_physical.IsShown && !PhysicalHUDRoot.CanUpdateText) return;
                PlacePhysical(__instance);
                _physical.Show(threats.Where(t => t.IsActive && t.CachedDistance < float.MaxValue) // MaxValue = not measured yet
                    .Select(t => (t.TrackedMissile, t.CachedDistance)));
            }
            catch (Exception ex) { Fail(ex); }
        }
    }

    private static float _authoredSize; // of the game's text at 100 % text scaling

    private static Display CreatePhysical(PhysicalThreatDisplayOverlay overlay) {
        TextMeshPro text = _threatText.GetValue(_prefab.GetValue(overlay).GetComponent<PhysicalThreatItem>());
        _authoredSize = text.fontSize;
        Display display = new(_stack.GetValue(overlay), text);
        Canvas canvas = display.Root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal
            | AdditionalCanvasShaderChannels.Tangent; // for TextMeshPro
        return display;
    }

    // The game keeps its list at the map in every FOV, but starts it a part of the map's width from the left edge.
    private static void PlacePhysical(PhysicalThreatDisplayOverlay overlay) {
        DynamicMap map = SceneSingleton<DynamicMap>.i;
        float pixels = _mapFraction.GetValue(overlay, true) * map.mapScaleMinimized * map.hudMapAnchor.lossyScale.x;
        float unitsPerPixel = 2f * SceneSingleton<PhysicalHUDRoot>.i.CollimatedHalfHeight
            / SceneSingleton<CameraStateManager>.i.mainCamera.pixelHeight;
        _physical.Root.transform.localPosition = new Vector3(-pixels * unitsPerPixel, 0f, 0f);
        _physical.Root.transform.localScale = Vector3.one * (Font3D * PhysicalHUDScaling.TextFactor * _authoredSize / Layout.Text);
    }

    // --- legacy canvas HUD ---
    // The list runs in both modes (alarms, lines on the map) and turns itself off without missiles.
    [HarmonyPatch(typeof(ThreatList), "Update")]
    public static class LegacyPatch {
        public static void Postfix(ThreatList __instance) {
            try {
                HUDModeManager mode = SceneSingleton<HUDModeManager>.i;
                Aircraft aircraft = SceneSingleton<CombatHUD>.i.aircraft;
                if (mode == null || mode.IsPhysical3D || aircraft == null) { // the game hides its text itself
                    _legacy?.Hide();
                    return;
                }
                foreach (CanvasRenderer renderer in __instance.GetComponentsInChildren<CanvasRenderer>(true))
                    renderer.SetAlpha(IsOn ? 0f : 1f);
                if (!IsOn) {
                    _legacy?.Hide();
                    return;
                }
                if (_legacy is not { Exists: true }) _legacy = new Display(__instance.transform.parent,
                    _legacyText.GetValue(SceneSingleton<FlightHud>.i.GetComponentInChildren<GIndicators>(true)));
                DynamicMap map = SceneSingleton<DynamicMap>.i;
                float half = map.mapScaleMinimized / 2f;
                _legacy.Root.transform.position = map.hudMapAnchor.TransformPoint(new Vector3(-half, half + LegacyGap, 0f));
                _legacy.Show(aircraft.GetMissileWarningSystem().knownMissiles.Where(m => m != null)
                    .Select(m => (m, Vector3.Distance(aircraft.transform.position, m.transform.position))));
            }
            catch (Exception ex) { Fail(ex); }
        }
    }

    // Without an aircraft the list has no more updates.
    [HarmonyPatch(typeof(ThreatList), nameof(ThreatList.Clear))]
    public static class LegacyClearPatch {
        public static void Postfix() => _legacy?.Hide();
    }

    private static void Fail(Exception ex) {
        if (_failed) return;
        _failed = true;
        _physical?.Hide();
        _legacy?.Hide();
        Plugin.Logger.LogError($"[HudMissiles] Turned off, the game's own list stays: {ex}");
    }

    private class Display {
        public readonly GameObject Root;
        private readonly CockpitRwr.Layer _layer;

        public bool Exists => Root != null; // the HUD is destroyed with the mission
        public bool IsShown => Exists && Root.activeSelf;

        public Display(Transform parent, TMP_Text reference) {
            Root = new GameObject("NO_HudMissiles") { layer = parent.gameObject.layer };
            Root.AddComponent<RectTransform>().SetParent(parent, false);
            // Bold text grows by a part of the font's distance field, which is much wider in the HUD font than in the cockpit one.
            Material material = new(reference.fontSharedMaterial);
            material.SetFloat("_WeightBold", BoldGrowth / material.GetFloat("_GradientScale"));
            _layer = new CockpitRwr.Layer(Root, reference, material);
        }

        public void Hide() {
            if (IsShown) Root.SetActive(false);
        }

        public void Show(IEnumerable<(Missile missile, float distance)> known) {
            List<(Missile missile, float distance)> missiles = Logic.Nearest(known, 1 + CockpitRwrLayout.Others, m => m.distance);
            Root.SetActive(missiles.Count > 0);
            ColorTheme theme = ThemeManager.Active.ColorTheme;
            int others = missiles.Count - 1;
            _layer.Clear();
            for (int i = 0; i < missiles.Count; i++) {
                (Missile missile, float distance) = missiles[i];
                string seeker = missile.GetSeekerType(), reading = UnitConverter.DistanceReading(distance);
                Color color = CockpitRwr.MissileColor(theme, distance);
                float y = i == 0 ? Layout.NearestY(others) : Layout.OtherY(i - 1, others);
                if (i == 0) _layer.NearestMissile(seeker, reading, new Vector2(0f, y), Layout.Distance,
                    new Vector2(Layout.TagX(reading), y), Layout.TagText, Layout.TagHeight, color);
                else _layer.Label(Logic.OtherMissile(seeker, reading), new Vector2(0f, y), Layout.Text, color,
                    TextAlignmentOptions.MidlineLeft);
            }
            _layer.Show(true);
        }
    }
}
