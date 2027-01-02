// The game's action Map opens the full-screen map also over the aircraft selection. The same action or Esc returns to it.
// The selection is only hidden and its script paused, so nothing in it changes.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NO_Tactitools.Controls;
using NO_Tactitools.Core;
using NuclearOption.Networking;
using TMPro;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

public static class SelectionMap {
    static AircraftSelectionMenu _menu;
    static Player _player;
    static bool _over; // the option was on when the map opened
    static bool _hidden;
    static bool _resuming;
    static bool _keepCamera;
    static Vector3 _position;
    static Quaternion _rotation;

    static readonly TraverseCache<AircraftSelectionMenu, Airbase> _airbase = new("airbase");
    static readonly TraverseCache<AircraftSelectionMenu, Aircraft> _preview = new("previewAircraft");

    static bool Over => _over && _menu != null;
    static bool Open => Over && DynamicMap.mapMaximized;
    static bool Typing => EscMenus.TextField || F1Input.TextField;

    // Every frame, after EscMenus.Handle, which has to see the map still open.
    public static void Update() {
        if (_menu == null) return;
        if (!_hidden) {
            // The script reads the held action Pause as BACK, so it waits until the press that closed the map is over.
            if (!_menu.enabled && !Input.GetKey(KeyCode.Escape) && !GameManager.playerInput.GetButton("Pause")) Resume();
            return;
        }
        // What the paused script does every frame.
        Airbase airbase = _airbase.GetValue(_menu, true);
        if (airbase.UnitDestroyed() || _player.HQ != airbase.CurrentHQ) { _menu.ReturnToMap(); return; }
        Aircraft preview = _preview.GetValue(_menu, true);
        if (preview != null) preview.GetInputs().brake = 1f;

        GameplayUI.AllowPauseKeybind = false; // the chat allows it when it closes
        if ((Input.GetKeyDown(KeyCode.Escape) || GameManager.playerInput.GetButtonDown("Pause")) && !Typing)
            SceneSingleton<DynamicMap>.i.Minimize();
    }

    static void Hide() {
        _hidden = true;
        // The open list of a dropdown has a canvas of its own.
        foreach (TMP_Dropdown dropdown in _menu.GetComponentsInChildren<TMP_Dropdown>())
            if (dropdown.IsExpanded) dropdown.Hide();
        SetVisible(false);
        // Not the whole object: that would stop what runs in it. NO_BetterWeaponPresets hides its window by this too.
        _menu.enabled = false;
    }

    static void SetVisible(bool visible) {
        if (!_menu.TryGetComponent(out CanvasGroup group)) group = _menu.gameObject.AddComponent<CanvasGroup>();
        group.alpha = visible ? 1f : 0f;
        group.interactable = group.blocksRaycasts = visible;
    }

    static void Resume() {
        _resuming = true;
        try { _menu.enabled = true; } finally { _resuming = false; }
    }

    [HarmonyPatch(typeof(AircraftSelectionMenu), nameof(AircraftSelectionMenu.Initialize))]
    public static class MenuPatch {
        static void Postfix(AircraftSelectionMenu __instance, Player localPlayer) {
            _menu = __instance;
            _player = localPlayer;
            _over = _hidden = false;
        }
    }

    // OnEnable switches the camera away from the preview aircraft.
    [HarmonyPatch(typeof(AircraftSelectionMenu), "OnEnable")]
    public static class ResumePatch {
        static bool Prefix() => !_resuming;
    }

    // The end of the selection: FLY, BACK, a lost airbase or another side. After the last three the game opens its own map.
    [HarmonyPatch(typeof(AircraftSelectionMenu), "HideSelection")]
    public static class EndPatch {
        static void Prefix(AircraftSelectionMenu __instance) {
            if (!ReferenceEquals(__instance, _menu)) return;
            if (Open) SceneSingleton<DynamicMap>.i.Minimize();
            _menu = null;
        }
    }

    // Allowed only for the key: the game opens the map by itself too, for example some time after a death.
    [HarmonyPatch(typeof(ExtraUiInput), "Update")]
    public static class KeyPatch {
        static void Prefix(out bool __state) {
            __state = Plugin.selectionMapEnabled.Value && _menu != null && !DynamicMap.AllowedToOpen && !DynamicMap.mapMaximized && !Typing;
            if (__state) DynamicMap.AllowedToOpen = true;
        }
        static void Finalizer(bool __state) {
            if (__state) DynamicMap.AllowedToOpen = false;
        }
    }

    // Both run during aircraft initialization too, so they must not throw.
    [HarmonyPatch(typeof(DynamicMap), nameof(DynamicMap.Maximize))]
    public static class OpenPatch {
        static void Prefix() {
            if (!DynamicMap.mapMaximized) _over = Plugin.selectionMapEnabled.Value && _menu != null;
        }
        static void Postfix() {
            if (!Open || _hidden) return;
            try { Hide(); } catch (Exception e) { Plugin.Logger.LogError("[SelectionMap] " + e); }
        }
    }

    [HarmonyPatch(typeof(DynamicMap), nameof(DynamicMap.Minimize))]
    public static class ClosePatch {
        static void Postfix(DynamicMap __instance) {
            if (!_hidden) return;
            _hidden = false;
            if (_menu == null) return;
            try {
                SetVisible(true);
                __instance.UnselectAll();
            } catch (Exception e) { Plugin.Logger.LogError("[SelectionMap] " + e); }
        }
    }

    // No second aircraft selection: neither the panel with the airbase and the button, nor a click on an airbase.
    // And no jump of the camera away from the preview aircraft.
    [HarmonyPatch]
    public static class BlockPatch {
        static IEnumerable<MethodBase> TargetMethods() => [
            AccessTools.DeclaredMethod(typeof(GameplayUI), nameof(GameplayUI.ShowSelectAirbase)),
            AccessTools.DeclaredMethod(typeof(AirbaseMapIcon), nameof(AirbaseMapIcon.ClickIcon)),
            AccessTools.DeclaredMethod(typeof(DynamicMap), "JumpCameraTo")
        ];
        static bool Prefix() => !Open;
    }

    // A click on a unit or a player selects it, but the camera stays at the preview aircraft.
    [HarmonyPatch]
    public static class SelectPatch {
        static IEnumerable<MethodBase> TargetMethods() => [
            AccessTools.DeclaredMethod(typeof(UnitMapIcon), nameof(UnitMapIcon.ClickIcon)),
            AccessTools.DeclaredMethod(typeof(InfoPanel_PlayerEntry), nameof(InfoPanel_PlayerEntry.Select)),
            AccessTools.DeclaredMethod(typeof(InfoPanel_PlayerEntry), nameof(InfoPanel_PlayerEntry.Deselect))
        ];
        static void Prefix() {
            if (!Over) return;
            _keepCamera = true;
            SceneSingleton<CameraStateManager>.i.transform.GetPositionAndRotation(out _position, out _rotation);
        }
        static void Finalizer() {
            if (!_keepCamera) return;
            _keepCamera = false;
            SceneSingleton<CameraStateManager>.i.transform.SetPositionAndRotation(_position, _rotation);
        }
    }

    [HarmonyPatch(typeof(CameraStateManager), nameof(CameraStateManager.SetFollowingUnit))]
    public static class CameraPatch {
        static bool Prefix() => !_keepCamera;
    }
}
