// Limits how far the cockpit view zooms out. The game clamps both the zoom input and the field of view
// with the private field maxFOV (120) every frame, so setting the field before that is enough.
using HarmonyLib;
using NO_Tactitools.Core;

namespace NO_Tactitools.Controls;

[HarmonyPatch(typeof(CameraCockpitState), nameof(CameraCockpitState.UpdateState))]
public static class CockpitMaxFov {
    static void Prefix(ref float ___maxFOV) => ___maxFOV = Plugin.cameraMaxCockpitFov.Value;
}
