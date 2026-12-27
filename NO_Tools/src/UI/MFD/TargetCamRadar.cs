using System.Reflection;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NO_Tactitools.UI.MFD;

// A button that holds the SA picture (the game's contacts, radar pings and missiles) on the cockpit display,
// which the target camera covers otherwise.
// Only the picture on the display is hidden: the camera, its Target Screen and what the mod draws there keep running.
public static class TargetCamRadar {
    private static readonly MethodInfo _onCamToggle = AccessTools.Method(typeof(TacScreen), "TacScreen_OnCamToggle");
    private static readonly TraverseCache<TacScreen, TextMeshProUGUI> _clock = new("timeDisplay");
    private static TacScreen _screen; // the display of the current aircraft
    private static Aircraft _aircraft;
    private static bool _held; // the player's choice, for the current aircraft
    private static bool _targetCam, _landingCam; // which camera the game has on
    private static GameObject _label;
    private static bool _initialized;

    [HarmonyPatch(typeof(MainMenu), "Start")]
    public static class InputPatch {
        public static void Postfix() {
            if (_initialized) return;
            InputCatcher.RegisterNewInput(Plugin.targetCamHoldSa, onRelease: Toggle);
            _initialized = true;
        }
    }

    // The game creates the display with every new aircraft of the player, and only for the player.
    [HarmonyPatch(typeof(TacScreen), "Initialize")]
    public static class ResetPatch {
        public static void Prefix(TacScreen __instance, Aircraft aircraft) {
            _screen = __instance;
            _aircraft = aircraft;
            _held = _targetCam = _landingCam = false;
        }
    }

    // With the hold the display is told that the target camera is off, so it looks as without a target.
    [HarmonyPatch(typeof(TacScreen), "TacScreen_OnCamToggle")]
    public static class CamTogglePatch {
        public static void Prefix(ref TargetCam.OnCamToggle e) {
            if (e.camMode == TargetCam.CamMode.landingMode) {
                _landingCam = e.enabled;
                ShowLabel();
                return;
            }
            _targetCam = e.enabled;
            if (_held) e.enabled = false;
        }
    }

    private static void Toggle() {
        if (_screen == null) return; // no aircraft, or one without a display
        _held = CockpitRwrLogic.NextHold(_held, _targetCam);
        ShowLabel();
        // Through the patch above, which applies the new choice.
        if (_targetCam) _onCamToggle.Invoke(_screen, [new TargetCam.OnCamToggle { enabled = true, camMode = TargetCam.CamMode.targetForward }]);
    }

    // The landing camera covers the SA picture, so there is no label with it.
    private static void ShowLabel() {
        if (_label != null) Object.Destroy(_label);
        if (!_held || _landingCam) return;
        (float x, float y, float text) = CockpitRwrLayout.SaHold(_aircraft.GetAircraftParameters().aircraftName);
        Transform canvas = _screen.transform.Find("Canvas");
        _label = new GameObject("NO_SaHold") { layer = canvas.gameObject.layer };
        RectTransform rect = _label.AddComponent<RectTransform>(); // anchored to the center by default
        rect.SetParent(canvas, false);
        rect.anchoredPosition = new Vector2(x, y);
        CockpitRwr.Layer layer = new(_label, _clock.GetValue(_screen));
        Vector2 half = new(2.5f * text, 0f);
        layer.Lines.Add(-half, half, 1.4f * text, ThemeManager.Active.ColorTheme.Warning);
        layer.Label("SA HOLD", Vector2.zero, text, Color.black, TextAlignmentOptions.Midline);
        layer.Show(true);
    }
}
