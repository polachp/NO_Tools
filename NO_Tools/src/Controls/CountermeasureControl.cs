using System;
using HarmonyLib;
using NO_Tactitools.Core;

namespace NO_Tactitools.Controls;

[HarmonyPatch(typeof(MainMenu), "Start")]
class CountermeasureControlsPlugin {
    private static bool initialized = false;

    static void Postfix() {
        if (!initialized) {
            Plugin.Log($"[CC] Countermeasure Controls plugin starting !");
            InputCatcher.RegisterNewInput(
                Plugin.countermeasureControlsFlare,
                0.0001f, 
                onLongPress: HandleOnHoldFlare,
                enabled: Plugin.countermeasureControlsEnabled
                );
            InputCatcher.RegisterNewInput(
                Plugin.countermeasureControlsJammer,
                0.0001f,
                onLongPress: HandleOnHoldJammer,
                enabled: Plugin.countermeasureControlsEnabled
                );
            initialized = true;
            Plugin.Log("[CC] Countermeasure Controls plugin succesfully started !");
        }
    }

    private static void HandleOnHoldFlare() {
        GameBindings.Player.Aircraft.Countermeasures.SetIRFlare();
    }

    private static void HandleOnHoldJammer() {
        if (GameBindings.Player.Aircraft.Countermeasures.HasJammer())
            GameBindings.Player.Aircraft.Countermeasures.SetJammer();
    }
}


// Makes the game see its own "Countermeasures" button as held while the Flares/Jammer binding is held,
// so the game's normal deploy logic (altitude check, multiplayer sync, fire rate) fires the selected station.
[HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButton), typeof(string))]
class CountermeasureHoldToDeployPatch {
    static void Postfix(string actionName, ref bool __result) {
        if (__result || actionName != "Countermeasures" || !Plugin.countermeasureControlsEnabled.Value) return;
        bool flare = InputCatcher.IsPressed(Plugin.countermeasureControlsFlare);
        bool jammer = InputCatcher.IsPressed(Plugin.countermeasureControlsJammer);
        if (!flare && !jammer) return;
        // fire only once the held button's station is selected, so a jammer press never pops a flare
        bool flareSelected = GameBindings.Player.Aircraft.Countermeasures.IsFlareSelected();
        __result = flare ? flareSelected : !flareSelected;
    }
}
