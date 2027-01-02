// While the Configuration Manager window (F1) is open, the game gets no mouse input,
// and no keyboard input while a text field of that window is being typed in.
// The game reads both in three ways: Rewired, the Input System (menus, map dragging) and UnityEngine.Input.
// The first two are switched off per device. The third one is also read by Configuration Manager,
// so only the calls made by the game are redirected.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.MissionEditorScripts;
using NuclearOption.NodeGraph;
using NuclearOption.UI;
using Rewired;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NO_Tactitools.Controls;

public static class F1Input {
    static bool _mouseBlocked;
    static float _blockedUntil;
    static bool _textField; // a text field of the window had the keyboard when the window was last drawn

    // What the mod switched off, so that it never switches on anything else.
    static bool _rewiredMouse, _rewiredKeyboard;
    static InputDevice _mouse, _keyboard;

    static bool MouseBlocked => _mouseBlocked || EscMenus.ConfigurationManagerOpen();
    static bool Typing => _textField && EscMenus.ConfigurationManagerOpen();

    // A text field of any mod window (IMGUI) has the keyboard.
    public static bool TextField => Typing || TextFieldPatch.GetInput();

    // Called at the end of every frame, whatever opened or closed the window.
    public static void Apply() {
        // After closing, wait until the mouse buttons are up and the last turn of the wheel is over.
        if (EscMenus.ConfigurationManagerOpen() || _mouseBlocked && MouseButtonHeld()) _blockedUntil = Time.unscaledTime + 0.1f;
        _mouseBlocked = Time.unscaledTime < _blockedUntil;
        if (ReInput.isReady) {
            // Without focus the game keeps the mouse off itself (CursorManager).
            Switch(ReInput.controllers.Mouse, _mouseBlocked, ref _rewiredMouse, Application.isFocused);
            Switch(ReInput.controllers.Keyboard, Typing, ref _rewiredKeyboard, true);
        }
        Switch(UnityEngine.InputSystem.Mouse.current, _mouseBlocked, ref _mouse);
        Switch(UnityEngine.InputSystem.Keyboard.current, Typing, ref _keyboard);
    }

    static void Switch(Controller controller, bool block, ref bool off, bool restore) {
        if (block && controller.enabled) {
            controller.enabled = false;
            InputCatcher.Release(controller);
            off = true;
        }
        else if (!block && off) {
            controller.enabled = restore;
            off = false;
        }
    }

    static void Switch(InputDevice device, bool block, ref InputDevice off) {
        if (block && device != null && device.enabled) {
            InputSystem.DisableDevice(device);
            off = device;
        }
        else if (!block && off != null) {
            if (off.added) InputSystem.EnableDevice(off);
            off = null;
        }
    }

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

    // Left, right, middle and the two side buttons. Asks Windows: Unity's own state is reset by Configuration Manager.
    static bool MouseButtonHeld() => new[] { 1, 2, 4, 5, 6 }.Any(key => GetAsyncKeyState(key) < 0);

    // The game switches the Rewired mouse on when it gets focus back.
    [HarmonyPatch(typeof(CursorManager), "Application_focusChanged")]
    public static class FocusPatch {
        static void Postfix() => Apply();
    }

    // The window is the only place where Unity tells which of its fields has the keyboard.
    [HarmonyPatch]
    public static class TextFieldPatch {
        static readonly MethodInfo _get = AccessTools.PropertyGetter(typeof(GUIUtility), "textFieldInput");
        static readonly MethodInfo _set = AccessTools.PropertySetter(typeof(GUIUtility), "textFieldInput");
        internal static readonly Func<bool> GetInput = (Func<bool>)_get.CreateDelegate(typeof(Func<bool>));
        static readonly Action<bool> _setInput = (Action<bool>)_set.CreateDelegate(typeof(Action<bool>));

        static bool Prepare() => TargetMethod() != null;
        static MethodBase TargetMethod() => EscMenus.ConfigurationManager is { } manager
            ? AccessTools.DeclaredMethod(manager.GetType(), "SettingsWindow") : null;

        static void Prefix(out bool __state) {
            __state = GetInput();
            _setInput(false);
        }

        static void Postfix(bool __state) {
            _textField = GetInput();
            if (__state) _setInput(true);
        }
    }

    // A focused text field of the game takes the typed characters from the same queue as the window.
    [HarmonyPatch]
    public static class GameTextFieldPatch {
        static IEnumerable<MethodBase> TargetMethods() => [
            AccessTools.DeclaredMethod(typeof(TMP_InputField), nameof(TMP_InputField.OnUpdateSelected)),
            AccessTools.DeclaredMethod(typeof(InputField), nameof(InputField.OnUpdateSelected))
        ];
        static bool Prefix() => !Typing;
    }

    // Redirects UnityEngine.Input in the classes of the game that read it.
    [HarmonyPatch]
    public static class DirectReadsPatch {
        static readonly Type[] _readers = [
            typeof(CameraChaseState), typeof(CameraControlUI), typeof(CameraControlledState), typeof(CameraFreeState),
            typeof(CameraOrbitState), typeof(CameraRelativeState), typeof(GameplayUI), typeof(AircraftSelectionMenu),
            typeof(ChatBox), typeof(DynamicMap), typeof(UnitMapIcon),
            // Mission editor
            typeof(EditorCameraNavigator), typeof(MissionEditorInput), typeof(RoadEditor), typeof(GraphBackground),
            typeof(GraphEditor), typeof(RightClickDropdownMenuBase)
        ];

        static IEnumerable<MethodBase> TargetMethods() => _readers
            .SelectMany(AccessTools.GetDeclaredMethods)
            .Where(method => !method.IsGenericMethod && method.GetMethodBody() != null
                && PatchProcessor.ReadMethodBody(method).Any(code => Replacement(code.Value) != null));

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            foreach (CodeInstruction code in instructions) {
                code.operand = Replacement(code.operand) ?? code.operand;
                yield return code;
            }
        }

        static MethodInfo Replacement(object operand) =>
            operand is MethodInfo method && method.DeclaringType == typeof(Input)
                ? typeof(GameReads).GetMethod(method.Name, method.GetParameters().Select(p => p.ParameterType).ToArray()) : null;
    }

    // Same names and parameters as in UnityEngine.Input.
    static class GameReads {
        public static bool GetKey(KeyCode key) => !Typing && Input.GetKey(key);
        public static bool GetKey(string name) => !Typing && Input.GetKey(name);
        public static bool GetKeyDown(KeyCode key) => !Typing && Input.GetKeyDown(key);
        public static bool GetMouseButton(int button) => !MouseBlocked && Input.GetMouseButton(button);
        public static bool GetMouseButtonDown(int button) => !MouseBlocked && Input.GetMouseButtonDown(button);
        public static float GetAxis(string name) => MouseBlocked ? 0f : Input.GetAxis(name); // the game asks only for the wheel
        public static Vector2 mouseScrollDelta => MouseBlocked ? Vector2.zero : Input.mouseScrollDelta;
    }
}
