// Shows the incoming missiles above the small map as the Cockpit RWR does, on a dark plate, in place of the game's "MSL [ARH] 3.2km",
// in the 3D HUD and the legacy canvas HUD. Only the missiles the game lists there itself.
// Both draw on the flat canvas of the map: the game blurs the whole picture of the 3D HUD into its glow, no text in it can be without.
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
    private const float PlateRadius = 4f; // of its corners
    private const float LegacyGap = 16f; // from the map to the game's list, in canvas units

    private static readonly TraverseCache<PhysicalThreatDisplayOverlay, List<PhysicalThreatItem>> _threats = new("activeThreats");
    private static readonly TraverseCache<PhysicalThreatDisplayOverlay, GameObject> _prefab = new("threatItemPrefab");
    private static readonly TraverseCache<PhysicalThreatItem, TextMeshPro> _threatText = new("threatText");
    private static readonly TraverseCache<GIndicators, TextMeshProUGUI> _legacyText = new("gForceLabel");
    private static readonly Color _plate = new(0f, 0f, 0f, 1f - Mathf.GammaToLinearSpace(0.25f)); // looks 75 % black, the game blends in linear space
    private static readonly List<Renderer> _renderers = [];
    private static GameObject _root; // destroyed with the mission
    private static CockpitRwr.Layer _layer;
    private static bool _failed; // the game's own list stays until the game is closed

    private static bool IsOn => Plugin.hudMissilesEnabled.Value && !_failed;

    // --- 3D HUD ---
    [HarmonyPatch(typeof(PhysicalThreatDisplayOverlay), "LateUpdate")]
    public static class PhysicalPatch {
        public static void Postfix(PhysicalThreatDisplayOverlay __instance) {
            try {
                Transform map = SceneSingleton<DynamicMap>.i?.hudMapAnchor;
                bool on = IsOn && map != null && map.gameObject.activeInHierarchy; // no map while watching somebody else
                List<PhysicalThreatItem> threats = _threats.GetValue(__instance, true);
                foreach (PhysicalThreatItem threat in threats) {
                    threat.GetComponentsInChildren(true, _renderers);
                    foreach (Renderer renderer in _renderers) renderer.forceRenderingOff = on;
                }
                PhysicalHUDRoot hud = SceneSingleton<PhysicalHUDRoot>.i;
                if (!on || threats.Count == 0 || !hud.HUDOverlayCamera.enabled) { // the camera is off while the 3D HUD is hidden
                    Hide();
                    return;
                }
                if (_root != null && _root.activeSelf && !PhysicalHUDRoot.CanUpdateText) return;
                TextMeshPro text = _threatText.GetValue(_prefab.GetValue(__instance, true).GetComponent<PhysicalThreatItem>(), true);
                // The 3D HUD keeps its size on the screen in every FOV: canvas units in one of its units.
                float unit = hud.HUDOverlayCamera.pixelHeight / (2f * hud.CollimatedHalfHeight) / map.lossyScale.y;
                Show(text, Font3D * unit * PhysicalHUDScaling.TextFactor * text.fontSize / Layout.Text, Layout.MapGap3D * unit,
                    threats.Where(t => t.IsActive && t.CachedDistance < float.MaxValue) // MaxValue = not measured yet
                        .Select(t => (t.TrackedMissile, t.CachedDistance)));
            }
            catch (Exception ex) { Fail(ex); }
        }
    }

    // --- legacy canvas HUD ---
    // The list runs in both modes (alarms, lines on the map) and turns itself off without missiles.
    [HarmonyPatch(typeof(ThreatList), "Update")]
    public static class LegacyPatch {
        public static void Postfix(ThreatList __instance) {
            try {
                HUDModeManager mode = SceneSingleton<HUDModeManager>.i;
                Aircraft aircraft = SceneSingleton<CombatHUD>.i.aircraft;
                if (mode == null || mode.IsPhysical3D || aircraft == null) return; // the game hides its text itself
                foreach (CanvasRenderer renderer in __instance.GetComponentsInChildren<CanvasRenderer>(true))
                    renderer.SetAlpha(IsOn ? 0f : 1f);
                if (!IsOn) {
                    Hide();
                    return;
                }
                Show(_legacyText.GetValue(SceneSingleton<FlightHud>.i.GetComponentInChildren<GIndicators>(true), true), 1f, LegacyGap,
                    aircraft.GetMissileWarningSystem().knownMissiles.Where(m => m != null)
                        .Select(m => (m, Vector3.Distance(aircraft.transform.position, m.transform.position))));
            }
            catch (Exception ex) { Fail(ex); }
        }
    }

    // Without an aircraft the list has no more updates.
    [HarmonyPatch(typeof(ThreatList), nameof(ThreatList.Clear))]
    public static class LegacyClearPatch {
        public static void Postfix() => Hide();
    }

    private static void Fail(Exception ex) {
        if (_failed) return;
        _failed = true;
        Hide();
        Plugin.Logger.LogError($"[HudMissiles] Turned off, the game's own list stays: {ex}");
    }

    private static void Hide() {
        if (_root != null) _root.SetActive(false);
    }

    private static void Create(Transform parent, TMP_Text reference) {
        _root = new GameObject("NO_HudMissiles") { layer = parent.gameObject.layer };
        _root.AddComponent<RectTransform>().SetParent(parent, false);
        Material material = ReadableMaterial(ref reference);
        _layer = new CockpitRwr.Layer(_root, reference, material);
    }

    // For text on the flat canvas, without glow and in the full color. Changes the reference to a text with the right font.
    internal static Material ReadableMaterial(ref TMP_Text reference) {
        TMP_Text display = CockpitRwr.DisplayText;
        if (display != null) {
            reference = display;
            return display.font.material;
        }
        // Without a cockpit display the HUD font.
        // The font's own material: those of the game's HUD texts only add light, so the dark letters in the tag would not show.
        // It has a glow, thin, soft letters and only 56 % of the color.
        Material material = new(reference.font.material);
        material.SetColor("_FaceColor", Color.white);
        material.DisableKeyword("GLOW_ON");
        material.SetFloat("_FaceDilate", 0f);
        material.SetFloat("_OutlineSoftness", 0f);
        material.SetFloat("_Sharpness", 0f);
        // Bold text grows by a part of the font's distance field, which is much wider in the HUD font than in the cockpit one.
        material.SetFloat("_WeightBold", BoldGrowth / material.GetFloat("_GradientScale"));
        return material;
    }

    private static void DrawPlate(string seeker, string reading, float y) {
        float width = Layout.PlateWidth(seeker, reading);
        Vector2 middle = new(-width / 2f, y), side = new(width / 2f - PlateRadius, Layout.PlateHeight / 2f - PlateRadius);
        // A circle with its quarters moved to the corners.
        _layer.Lines.Fill(Logic.MissileShape("IR", 2f * PlateRadius, 2f * PlateRadius)
            .Select(c => middle + new Vector2(c.x + Mathf.Sign(c.x) * side.x, c.y + Mathf.Sign(c.y) * side.y)).ToArray(), _plate);
    }

    // scale: canvas units in a unit of the layout, gap: from the map to the game's list in canvas units.
    private static void Show(TMP_Text reference, float scale, float gap, IEnumerable<(Missile missile, float distance)> known) {
        DynamicMap map = SceneSingleton<DynamicMap>.i;
        if (_root == null) Create(map.hudMapAnchor, reference);
        List<(Missile missile, float distance)> missiles = Logic.Nearest(known, 1 + CockpitRwrLayout.Others, m => m.distance);
        _root.SetActive(missiles.Count > 0);
        if (missiles.Count == 0) return;
        ColorTheme theme = ThemeManager.Active.ColorTheme;
        int others = missiles.Count - 1;
        _layer.Clear();
        for (int i = 0; i < missiles.Count; i++) {
            (Missile missile, float distance) = missiles[i];
            string seeker = missile.GetSeekerType(), reading = UnitConverter.DistanceReading(distance);
            Color color = CockpitRwr.MissileColor(theme, distance);
            float y = i == 0 ? Layout.NearestY(others) : Layout.OtherY(i - 1, others);
            if (i == 0) {
                DrawPlate(seeker, reading, y);
                _layer.NearestMissile(seeker, reading, new Vector2(Layout.DistanceX(seeker), y), Layout.Distance,
                    new Vector2(Layout.TagX(seeker), y), Layout.TagText, Layout.TagHeight, color, TextAlignmentOptions.MidlineRight);
                _root.transform.localScale = Vector3.one * Layout.Fit(scale, seeker, reading, map.mapScaleMinimized);
            }
            else _layer.Label(Logic.OtherMissile(seeker, reading), new Vector2(0f, y), Layout.Text, color,
                TextAlignmentOptions.MidlineRight);
        }
        float half = map.mapScaleMinimized / 2f; // the anchor is the middle of the map
        _root.transform.localPosition = new Vector3(half, half + gap, 0f);
        _layer.Show(true);
    }
}
