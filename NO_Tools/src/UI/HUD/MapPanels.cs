// Opens the panels beside the full-screen map (VirtualMFD) that were open last time, also after a restart of the game.
// The game itself remembers them only within a mission.
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

public static class MapPanels {
    public const string Faction = "Faction";
    const string Closed = "Closed";

    // Not opened yet in this mission, and the player has not used the side either.
    static bool _leftPending, _rightPending;

    // The label of a faction panel is the faction, which changes sides with the player's faction.
    static string Id(MFDScreen screen) {
        foreach (InfoPanel_Faction panel in UnityEngine.Object.FindObjectsByType<InfoPanel_Faction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (panel.screen == screen) return Faction;
        return screen.shortName;
    }

    static void Restore(ref bool pending, string saved, List<MFDScreen> screens, ref MFDScreen active, Vector3 position) {
        if (!pending) return;
        MFDScreen screen = saved == Closed ? null : screens.Find(s => s != null && Id(s) == saved);
        // The game does not allow this panel without an aircraft: try again when the map opens next time.
        if (screen != null && screen.aircraftOnly && SceneSingleton<CombatHUD>.i.aircraft == null) return;
        pending = false;
        if (screen == null) return;
        screen.ShowScreen(position);
        active = screen;
    }

    // A click the game ignores (panel needs an aircraft) changes nothing, so it is not saved.
    // Saved with the option off too: turned on later, it must not open a panel over the one in use.
    static void Save(ref bool pending, ConfigEntry<string> saved, MFDScreen before, MFDScreen active) {
        if (before == active) return;
        pending = false;
        saved.Value = active == null ? Closed : Id(active);
    }

    [HarmonyPatch(typeof(VirtualMFD), "Start")]
    public static class MissionStartPatch {
        static void Postfix() => _leftPending = _rightPending = true;
    }

    [HarmonyPatch(typeof(VirtualMFD), nameof(VirtualMFD.VirtualMFD_onMapMaximized))]
    public static class RestorePatch {
        // Runs during aircraft initialization too, so it must not throw.
        static void Postfix(List<MFDScreen> ___leftScreens, List<MFDScreen> ___rightScreens, ref MFDScreen ___activeLeft, ref MFDScreen ___activeRight, Vector3 ___showPos) {
            if (!Plugin.mapPanelsEnabled.Value) return;
            try {
                Restore(ref _leftPending, Plugin.mapPanelsLeft.Value, ___leftScreens, ref ___activeLeft, -___showPos);
                Restore(ref _rightPending, Plugin.mapPanelsRight.Value, ___rightScreens, ref ___activeRight, ___showPos);
            } catch (Exception e) { Plugin.Logger.LogError("[MapPanels] " + e); }
        }
    }

    [HarmonyPatch(typeof(VirtualMFD), nameof(VirtualMFD.PressLeftButton))]
    public static class SaveLeftPatch {
        static void Prefix(MFDScreen ___activeLeft, out MFDScreen __state) => __state = ___activeLeft;
        static void Postfix(MFDScreen ___activeLeft, MFDScreen __state) => Save(ref _leftPending, Plugin.mapPanelsLeft, __state, ___activeLeft);
    }

    [HarmonyPatch(typeof(VirtualMFD), nameof(VirtualMFD.PressRightButton))]
    public static class SaveRightPatch {
        static void Prefix(MFDScreen ___activeRight, out MFDScreen __state) => __state = ___activeRight;
        static void Postfix(MFDScreen ___activeRight, MFDScreen __state) => Save(ref _rightPending, Plugin.mapPanelsRight, __state, ___activeRight);
    }
}
