// Esc presses the Back, Close or Cancel button of the menu on top, one step per press.
// Where the game handles Esc itself (pause, aircraft selection, chat, camera panel, map), it still does.
using System;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using NO_Tactitools.Core;
using Rewired;
using Rewired.UI.ControlMapper;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NO_Tactitools.Controls;

public static class EscMenus {
    static bool _held; // this press has been handled already
    static bool _taken; // and the mod took it, so the game must not act on it

    // State at the end of the last frame: the game may react to the same press before the mod does.
    static GameObject _textField;
    public static bool TextField => _textField != null;
    static Window _keyWindow;
    static bool _cameraPanel;

    public const string ConfigurationManagerGuid = "com.bepis.bepinex.configurationmanager";
    static Func<bool> _displayingWindow;

    static readonly TraverseCache<ControlMapper, object> _windowManager = new("windowManager");

    // Called every frame, also before the parts of the game that react to Esc. True = the press belongs to the mod.
    public static bool Handle() {
        // Rewired can see the key in another frame than Unity.
        if (!Input.GetKey(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.Escape)
            && !(ReInput.isReady && ReInput.controllers.Keyboard.GetKey(KeyCode.Escape)))
            return _held = _taken = false;
        if (_held) return _taken;
        _held = true;
        if (!Plugin.escMenusEnabled.Value) return false;
        try {
            _taken = StepBack(out string what);
            Plugin.Log("[EscMenus] " + GameManager.gameState + ", " + (_taken ? "taken: " : "left to the game: ") + what);
        } catch (Exception e) { Plugin.Logger.LogError("[EscMenus] " + e); }
        return _taken;
    }

    public static void Remember() {
        EventSystem events = EventSystem.current;
        GameObject selected = events != null ? events.currentSelectedGameObject : null;
        _textField = selected != null && (selected.TryGetComponent(out TMP_InputField tmp) && tmp.isFocused
            || selected.TryGetComponent(out InputField legacy) && legacy.isFocused) ? selected : null;
        _keyWindow = TopKeyWindow();
        _cameraPanel = (CursorManager.GetFlags() & CursorFlags.CameraControlUI) != 0;
    }

    // what = the reason or the clicked button, for the log.
    static bool StepBack(out string what) {
        what = GameManager.gameState == GameState.Editor ? "mission editor"
            : EscMenuPaths.HandsOff.FirstOrDefault(path => Find(path) != null)
            ?? (_cameraPanel ? "camera panel"
            : SceneSingleton<DynamicMap>.i != null && DynamicMap.mapMaximized ? "map"
            : ConfigurationManagerOpen() ? "Configuration Manager"
            : _textField != null && _textField.GetComponentInParent<ChatBox>(true) != null ? "chat" : null);
        if (what != null) return false;

        string top = Top(out Button back);
        what = top ?? "no known menu";
        if (top == null && Find(EscMenuPaths.AircraftSelection) == null) return false;
        // The text field ends its input itself.
        if (_textField != null) { what = "text field over " + what; return true; }
        if (CloseDropdown()) { what = "dropdown over " + what; return true; }
        if (top == null) return false;
        // "is not null": also a window the game has destroyed since the last frame.
        if (top == EscMenuPaths.ControlMapper && _keyWindow is not null) { what = "window over " + what; CancelKeyWindow(); }
        // As a click, so that everything on the button reacts.
        else if (back != null) { what = "click on " + what; ExecuteEvents.Execute(back.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler); }
        else what = "stays open: " + what;
        return true;
    }

    // GameObject.Find checks only the first two levels of a path: deeper it also returns what is not active.
    static GameObject Find(string path) {
        GameObject found = GameObject.Find(path);
        return found != null && found.activeInHierarchy ? found : null;
    }

    // Path of the open menu on top; back is null when it has no button for Esc.
    static string Top(out Button back) {
        bool mainCanvas = Find(EscMenuPaths.MainCanvas) != null;
        foreach (string path in EscMenuPaths.TopDown) {
            if (!mainCanvas && path.StartsWith(EscMenuPaths.MainCanvas)) continue;
            GameObject found = Find(path);
            if (found == null) continue;
            back = found.GetComponent<Button>();
            // The button under an open window of the key bindings is disabled too.
            if (back != null && !back.IsInteractable() && path != EscMenuPaths.ControlMapper) continue;
            return path;
        }
        back = null;
        return null;
    }

    static bool CloseDropdown() {
        // A closing list still exists while it fades out, so it counts even if the game closed it with this press.
        foreach (TMP_Dropdown dropdown in UnityEngine.Object.FindObjectsByType<TMP_Dropdown>(FindObjectsSortMode.None))
            if (dropdown.IsExpanded) { dropdown.Hide(); return true; }
        foreach (Dropdown dropdown in UnityEngine.Object.FindObjectsByType<Dropdown>(FindObjectsSortMode.None))
            if (dropdown.transform.Find("Dropdown List") != null) { dropdown.Hide(); return true; }
        return false;
    }

    static Window TopKeyWindow() {
        ControlMapper mapper = GameManager.controlMapper;
        if (mapper == null || !mapper.isOpen) return null;
        object manager = _windowManager.GetValue(mapper, true);
        return manager == null ? null : Traverse.Create(manager).Property("topWindow").GetValue<Window>();
    }

    // A window over the key bindings: waiting for a key, a question or the calibration.
    static void CancelKeyWindow() {
        Window window = _keyWindow;
        if (window == null || TopKeyWindow() != window) return; // the game has just closed it
        window.Cancel();
        // A window that waits for a key has nothing to cancel it: close it as the game does when the time is up.
        Traverse mapper = Traverse.Create(GameManager.controlMapper);
        mapper.Method("InputPollingStopped").GetValue();
        if (TopKeyWindow() == window) mapper.Method("CloseWindow", new[] { typeof(int) }, new object[] { window.id }).GetValue();
    }

    public static BaseUnityPlugin ConfigurationManager =>
        Chainloader.PluginInfos.TryGetValue(ConfigurationManagerGuid, out var info) && info.Instance != null ? info.Instance : null;

    // Asked several times per frame, so the reflection is done only once.
    public static bool ConfigurationManagerOpen() {
        BaseUnityPlugin manager = ConfigurationManager;
        if (manager == null || !manager.isActiveAndEnabled) return false;
        _displayingWindow ??= AccessTools.PropertyGetter(manager.GetType(), "DisplayingWindow") is { } getter
            ? (Func<bool>)getter.CreateDelegate(typeof(Func<bool>), manager) : () => false;
        return _displayingWindow();
    }

    [HarmonyPatch(typeof(GameplayUI), nameof(GameplayUI.Update))]
    public static class PausePatch {
        static bool Prefix() => !Handle();
    }

    [HarmonyPatch(typeof(AircraftSelectionMenu), "Update")]
    public static class AircraftSelectionPatch {
        static bool Prefix() => !Handle();
    }

    // Without this the game binds Esc to the action.
    [HarmonyPatch(typeof(ControlMapper), "OnKeyboardElementAssignmentPollingWindowUpdate")]
    public static class KeyBindingPatch {
        static bool Prefix() => !Handle();
    }
}
