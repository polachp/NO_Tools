// Game bug fix: the 3D HUD loading screen ("[VeryLongAndVeryCoolAppName" placeholder + bar) stays visible forever
// when the aircraft spawns landed but BootHandler skips the boot (e.g. not in cockpit camera at spawn), because
// PhysicalLoadingScreen.Initialize only checks IsLanded() and PlayStartupAnimation is then never called.
// If it is not animating and the aircraft is airborne, hide it the same way the end of the animation does.
using System;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;

namespace NO_Tactitools.UI.HUD;

[HarmonyPatch(typeof(PhysicalLoadingScreen), nameof(PhysicalLoadingScreen.Refresh))]
public static class LoadingScreenFix {
    static void Postfix(PhysicalLoadingScreen __instance) {
        try {
            if (__instance.IsPlaying || !GameManager.GetLocalAircraft(out Aircraft aircraft) || aircraft.IsLanded()) return;
            __instance.gameObject.SetActive(false);
            Plugin.Log("[LoadingScreenFix] Stuck 3D HUD loading screen hidden");
        } catch (Exception e) { Plugin.Logger.LogError("[LoadingScreenFix] " + e); }
    }
}
