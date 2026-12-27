using System.Reflection;
using HarmonyLib;
using NO_Tactitools.Core;

namespace NO_Tactitools.UI.MFD;

// A button that switches between the target camera and the radar it covers on the cockpit display.
// Only the picture on the display is hidden: the camera, its Target Screen and what the mod draws there keep running.
public static class TargetCamRadar {
    private static readonly MethodInfo _onCamToggle = AccessTools.Method(typeof(TacScreen), "TacScreen_OnCamToggle");
    private static bool _radar; // the player's choice, for the current aircraft
    private static TacScreen _screen; // the display while its target camera is on, otherwise null
    private static bool _initialized;

    [HarmonyPatch(typeof(MainMenu), "Start")]
    public static class InputPatch {
        public static void Postfix() {
            if (_initialized) return;
            InputCatcher.RegisterNewInput(Plugin.targetCamToggleRadar, onRelease: Toggle);
            _initialized = true;
        }
    }

    // The game creates the display with every new aircraft of the player, and only for the player.
    [HarmonyPatch(typeof(TacScreen), "Initialize")]
    public static class ResetPatch {
        public static void Prefix() {
            _radar = false;
            _screen = null;
        }
    }

    // With the radar chosen the display is told that the target camera is off, so it looks as without a target.
    [HarmonyPatch(typeof(TacScreen), "TacScreen_OnCamToggle")]
    public static class CamTogglePatch {
        public static void Prefix(TacScreen __instance, ref TargetCam.OnCamToggle e) {
            if (e.camMode == TargetCam.CamMode.landingMode) return;
            _screen = e.enabled ? __instance : null;
            if (_radar) e.enabled = false;
        }
    }

    private static void Toggle() {
        _radar = !_radar;
        if (_screen == null) return;
        // Through the patch above, which applies the new choice.
        _onCamToggle.Invoke(_screen, [new TargetCam.OnCamToggle { enabled = true, camMode = TargetCam.CamMode.targetForward }]);
    }
}
