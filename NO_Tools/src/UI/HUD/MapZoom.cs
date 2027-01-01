// The game resets the map zoom to 2 every time the full-screen map closes (DynamicMap.Minimize).
// Remember the last zoom the player set (until the game exits) and apply it when the map opens.
using System;
using HarmonyLib;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

public static class MapZoom {
    static float _zoom; // 0 = the player has not zoomed yet

    // The game calls SetZoomLevel only for player zoom input on the full-screen map. Saving here instead of in Minimize
    // skips the Maximize + Minimize pair the game runs on every aircraft spawn. Saved with the option off too, so that it can be turned on later.
    [HarmonyPatch(typeof(DynamicMap), nameof(DynamicMap.SetZoomLevel))]
    public static class SavePatch {
        static void Postfix(float zoomLevel) => _zoom = zoomLevel;
    }

    [HarmonyPatch(typeof(DynamicMap), nameof(DynamicMap.Maximize))]
    public static class RestorePatch {
        // Runs during aircraft initialization too, so it must not throw.
        static void Postfix(DynamicMap __instance) {
            if (!Plugin.mapZoomEnabled.Value) return;
            try {
                float current = __instance.GetZoomLevel();
                if (_zoom <= 0f || !DynamicMap.mapMaximized || Mathf.Approximately(current, _zoom)) return;
                // SetZoomLevel zooms around the mouse cursor: put the map back so that its center stays in place.
                Transform map = __instance.mapImage.transform;
                Vector3 position = map.localPosition * (_zoom / current);
                __instance.SetZoomLevel(_zoom);
                map.localPosition = position;
            } catch (Exception e) { Plugin.Logger.LogError("[MapZoom] " + e); }
        }
    }
}
