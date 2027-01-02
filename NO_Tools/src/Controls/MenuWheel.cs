// While a menu with the cursor is open, the mouse wheel scrolls only the menu and does not zoom the cameras.
// The cameras read the wheel through Rewired, together with every other input bound to the same action,
// so only their own reads are redirected and only a value that comes from the wheel is dropped.
// The map reads the same action in DynamicMap and keeps it. With the F1 window open the mouse is off already (F1Input).
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NO_Tactitools.Core;
using Rewired;
using UnityEngine;

namespace NO_Tactitools.Controls;

public static class MenuWheel {
    static float _blockedUntil;

    // Visible: the pause can hide its menu to show only the scene. NotInGame alone: the mission editor without a window.
    static bool MenuOpen => CursorManager.Visible && (CursorManager.GetFlags() & ~CursorFlags.NotInGame) != 0;

    // Every frame: after closing, wait until the last turn of the wheel is over, as F1Input does.
    public static void Update() {
        if (MenuOpen) _blockedUntil = Time.unscaledTime + 0.1f;
    }

    // shortcut: Rewired returns only the wheel while it turns, so a zoom held on a stick pauses for those frames; read the stick itself if that matters.
    static float GetAxis(Player player, string action) =>
        Plugin.menuWheelEnabled.Value && (MenuOpen || Time.unscaledTime < _blockedUntil) && player.GetCurrentInputSources(action).Any(IsWheel)
            ? 0f : player.GetAxis(action);

    // Rewired's fixed ids of the mouse: 2 = wheel, 10 = horizontal wheel.
    static bool IsWheel(InputActionSourceData source) =>
        source.controllerType == ControllerType.Mouse && source.actionElementMap.elementIdentifierId is 2 or 10;

    [HarmonyPatch]
    public static class CameraPatch {
        static readonly MethodInfo _getAxis = AccessTools.Method(typeof(Player), nameof(Player.GetAxis), new[] { typeof(string) });

        // Every camera that zooms; tests/GameReferencesCheck looks for the same pairs.
        static IEnumerable<MethodBase> TargetMethods() => AccessTools.GetTypesFromAssembly(typeof(CameraBaseState).Assembly)
            .Where(type => type.IsSubclassOf(typeof(CameraBaseState)))
            .SelectMany(AccessTools.GetDeclaredMethods)
            .Where(method => method.GetMethodBody() != null && PatchProcessor.ReadMethodBody(method).Any(code => IsZoom(code.Value)));

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            bool zoom = false;
            foreach (CodeInstruction code in instructions) {
                if (zoom && code.Calls(_getAxis)) {
                    code.opcode = OpCodes.Call;
                    code.operand = AccessTools.Method(typeof(MenuWheel), nameof(GetAxis));
                }
                zoom = IsZoom(code.operand);
                yield return code;
            }
        }

        static bool IsZoom(object operand) => operand is "Zoom View" or "FOV";
    }
}
