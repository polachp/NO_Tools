// The tooltips of the Configuration Manager window (F1) appear only after the mouse has rested on the same name for a moment.
using System.Reflection;
using HarmonyLib;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.Controls;

[HarmonyPatch]
public static class F1Tooltip {
    static readonly F1TooltipLogic _logic = new();
    static bool _show;

    // Without Configuration Manager, or with a version that draws tooltips in another way, nothing is patched.
    static bool Prepare() => TargetMethod() != null;
    static MethodBase TargetMethod() => EscMenus.ConfigurationManager is { } manager
        ? AccessTools.DeclaredMethod(manager.GetType(), "DrawTooltip", new[] { typeof(Rect) }) : null;

    // Called for several events per frame, GUI.tooltip is right only in the repaint. Unscaled time runs in the pause too.
    static bool Prefix() {
        if (Event.current.type == EventType.Repaint)
            _show = _logic.Show(GUI.tooltip, Plugin.f1TooltipDelay.Value, Time.unscaledTime, Time.frameCount);
        return _show;
    }
}
