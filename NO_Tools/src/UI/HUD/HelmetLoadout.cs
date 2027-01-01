// The loadout preview on the helmet sight: one line with the active weapon and its count in the top right corner of the screen,
// and for a moment after a weapon change the list of all weapons in its place.
// On the flat canvas of the HUD, which the game turns off with its HUD, in external views and under the full-screen map.
using System;
using System.Collections.Generic;
using HarmonyLib;
using NO_Tactitools.Core;
using NO_Tactitools.UI.MFD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using Logic = NO_Tactitools.UI.MFD.CockpitRwrLogic;
using Weapons = NO_Tactitools.Core.GameBindings.Player.Aircraft.Weapons;

namespace NO_Tactitools.UI.HUD;

public static class HelmetLoadout {
    // canvas units: the screen is 1080 high and as wide as its aspect ratio makes it
    private const float Text = 14f, Row = 17f, Gap = 14f, Arrow = 8f;
    private const float Edge = 1f; // dark, around the letters and the arrow
    private const float Dimmed = 0.55f; // of the color, for the weapons that are not active
    private static readonly Vector2 _margin = new(10f, 7f); // the letters start 3 units below the top of their row

    private static GameObject _root; // its place is the top right corner of the first row
    private static CockpitRwr.Layer _edge, _text; // the same letters, black and thicker below the colored ones
    private static Material _edgeMaterial;
    private static bool _hasJammer;

    private static WeaponStation _active;
    private static bool _showAtStart;
    private static float _changed = float.NegativeInfinity; // time of the last weapon change

    // What is drawn now, to draw only changes.
    private static readonly List<(string name, int ammo)> _rows = [], _drawn = [];
    private static (WeaponStation active, bool list, Color main, Color empty) _drawnAs;

    // With a new aircraft and when an option changes. All other options are read while it runs.
    public static void Apply(bool newAircraft, bool on) {
        if (newAircraft || !on) {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_edgeMaterial != null) UnityEngine.Object.Destroy(_edgeMaterial);
            _root = null;
            _active = null;
            _changed = float.NegativeInfinity;
        }
        _showAtStart = newAircraft && Plugin.loadoutPreviewOnlyShowOnBoot.Value;
        if (!on || _root != null) return;
        _hasJammer = GameBindings.Player.Aircraft.Countermeasures.HasJammer();
        Create();
    }

    private static void Create() {
        Transform canvas = UIBindings.Game.GetCombatHUDTransform();
        TMP_Text reference = UIBindings.Game.GetWeaponStatus().GetComponentInChildren<TMP_Text>(true);
        Material material = HudMissiles.ReadableMaterial(ref reference);
        _root = new GameObject("NO_HelmetLoadout") { layer = canvas.gameObject.layer };
        _root.AddComponent<RectTransform>().SetParent(canvas, false);
        _root.SetActive(false);
        // Not the outline of the material: the game's build may lack the shader variant for it.
        _edgeMaterial = new Material(material);
        _edgeMaterial.SetFloat("_FaceDilate", Edge * reference.font.faceInfo.pointSize / (Text * material.GetFloat("_GradientScale")));
        _edge = new CockpitRwr.Layer(_root, reference, _edgeMaterial);
        _text = new CockpitRwr.Layer(_root, reference, material);
        _drawn.Clear();
    }

    public static void Update() {
        if (_root == null) return;
        try { Refresh(); }
        catch (Exception ex) {
            Plugin.Logger.LogError($"[LP] No loadout preview on the helmet sight in this aircraft: {ex}");
            Apply(newAircraft: false, on: false);
        }
    }

    private static void Refresh() {
        Aircraft aircraft = GameBindings.Player.Aircraft.GetAircraft(silent: true);
        WeaponStation active = aircraft != null && aircraft.weaponManager != null ? aircraft.weaponManager.currentWeaponStation : null;
        if (active == null || !aircraft.weaponStations.Contains(active)) {
            _root.SetActive(false);
            return;
        }
        if (active != _active) {
            if (_active == null ? _showAtStart : !Plugin.loadoutPreviewOnlyShowOnBoot.Value) _changed = Time.time;
            _showAtStart = false;
            _active = active;
        }
        int count = Weapons.GetStationCount();
        GameObject panel = UIBindings.Game.GetWeaponPanel();
        bool list = count > 1 && Time.time - _changed < Plugin.loadoutPreviewDuration.Value;
        bool shown = list || Plugin.loadoutPreviewKeepActive.Value && !panel.activeInHierarchy; // the panel shows the active weapon itself
        if (_root.activeSelf != shown) _root.SetActive(shown);
        if (!shown) return;

        _rows.Clear();
        int digits = 1, letters = 0; // of the whole list, full, so that nothing moves while firing
        for (int i = 0; i < count; i++) {
            WeaponStation station = aircraft.weaponStations[i];
            string name = Weapons.GetStationNameByIndex(i);
            letters = Math.Max(letters, name.Length);
            if (list || station == active) digits = Math.Max(digits, Digits(Math.Max(station.Ammo, station.FullAmmo)));
            _rows.Add((name, station.Ammo));
        }
        float names = -digits * Logic.CharWidth * Text - Gap; // right edge of the names
        float left = names - letters * Logic.BoldCharWidth * Text;
        Place(panel, count, left);

        ColorTheme theme = ThemeManager.Active.ColorTheme;
        (WeaponStation, bool, Color, Color) now = (active, list, theme.AllClear, theme.Alert);
        if (now.Equals(_drawnAs) && Same(_rows, _drawn)) return;
        _drawnAs = now;
        _drawn.Clear();
        _drawn.AddRange(_rows);
        _edge.Clear();
        _text.Clear();
        float y = -Row / 2f;
        for (int i = 0; i < count; i++) {
            bool isActive = aircraft.weaponStations[i] == active;
            if (!list && !isActive) continue;
            (string name, int ammo) = _rows[i];
            Color color = ammo > 0 ? theme.AllClear : theme.Alert;
            if (!isActive) color = new Color(color.r * Dimmed, color.g * Dimmed, color.b * Dimmed, color.a);
            Label(ammo.ToString(), new Vector2(0f, y), color, list && isActive);
            Label(name, new Vector2(names, y), color, list && isActive);
            if (list && isActive) {
                Vector2 tip = new(left - Gap, y);
                _edge.Lines.Fill(Triangle(tip + new Vector2(1.5f * Edge, 0f), Arrow + 3f * Edge), Color.black);
                _text.Lines.Fill(Triangle(tip, Arrow), color);
            }
            y -= Row;
        }
        _edge.Show(true);
        _text.Show(true);
    }

    private static void Place(GameObject panel, int count, float left) {
        RectTransform canvas = (RectTransform)_root.transform.parent;
        Vector2 at;
        if (Plugin.loadoutPreviewManualPlacement.Value) // the middle of the whole list
            at = new Vector2(Plugin.loadoutPreviewPositionX.Value - left / 2f, Plugin.loadoutPreviewPositionY.Value + count * Row / 2f);
        else if (panel.activeInHierarchy) {
            bool power = _hasJammer || panel.transform.Find("PowerPanel").gameObject.activeSelf;
            at = (Vector2)canvas.InverseTransformPoint(panel.transform.position) - new Vector2(2f, power ? 210f : 170f);
        }
        else at = canvas.rect.max - _margin;
        if ((Vector2)_root.transform.localPosition != at) _root.transform.localPosition = at;
    }

    private static void Label(string text, Vector2 at, Color color, bool bold) {
        _edge.Label(text, at, Text, Color.black, TextAlignmentOptions.MidlineRight, bold);
        _text.Label(text, at, Text, color, TextAlignmentOptions.MidlineRight, bold);
    }

    private static Vector2[] Triangle(Vector2 tip, float size) =>
        [tip, tip + new Vector2(-size, -size / 2f), tip + new Vector2(-size, size / 2f)];

    private static int Digits(int number) {
        int digits = 1;
        for (; number > 9; number /= 10) digits++;
        return digits;
    }

    private static bool Same(List<(string name, int ammo)> a, List<(string name, int ammo)> b) {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i].ammo != b[i].ammo || a[i].name != b[i].name) return false;
        return true;
    }

    // The display is destroyed with the aircraft and nothing updates the preview any more.
    [HarmonyPatch(typeof(TacScreen), "OnDestroy")]
    public static class ScreenGonePatch {
        public static void Postfix() {
            if (_root != null) _root.SetActive(false); // the display of a newer aircraft shows it again
        }
    }
}
