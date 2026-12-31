// A salvo of laser rockets goes only to the selected targets that are lased when it starts. The game
// fires one at every selected target, although an aircraft lases only the first few of them.
// An empty list is safe: the game's loop ends at once and clears SalvoInProgress.
using System;
using System.Collections.Generic;
using HarmonyLib;
using NO_Tactitools.Core;

namespace NO_Tactitools.Controls;

[HarmonyPatch(typeof(WeaponManager), "SalvoFire")]
public static class LaserSalvo {
    static void Prefix(WeaponManager __instance, Aircraft ___aircraft, ref List<Unit> targets) {
        try {
            if (!Plugin.laserSalvoEnabled.Value || !__instance.currentWeaponStation.WeaponInfo.laserGuided) return;
            if (!GameManager.GetLocalAircraft(out Aircraft local) || local != ___aircraft) return;
            FactionHQ hq = local.NetworkHQ;
            if (hq == null) return;
            // A new list: the argument is the live target list of the aircraft.
            targets = targets.FindAll(unit => unit != null && hq.IsTargetLased(unit));
        }
        catch (Exception ex) {
            Plugin.Logger.LogError($"[LaserSalvo] The salvo goes to all targets, as in the game: {ex}");
        }
    }
}
