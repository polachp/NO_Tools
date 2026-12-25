// Widens the game's "HMD/HUD Text Scaling" and "Unit Icon Scaling" settings from 75-150 % to 25-200 %.
// The limits are constants in the settings menu and in the 3D HUD getters, plus the sliders' own min/max from the prefab.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;
using UnityEngine.UI;

namespace NO_Tactitools.UI.HUD;

public static class HudScalingRange {
    const float GameMin = 75f, GameMax = 150f;
    const float Min = 25f, Max = 200f;

    static readonly TraverseCache<HUDSettings, Slider> _textSlider = new("UITextSizeSlider");
    static readonly TraverseCache<HUDSettings, Slider> _iconSlider = new("UnitIconScalingSlider");

    [HarmonyPatch]
    public static class LimitsPatch {
        static IEnumerable<MethodBase> TargetMethods() {
            yield return AccessTools.Method(typeof(HUDSettings), nameof(HUDSettings.ApplySettings));
            yield return AccessTools.PropertyGetter(typeof(PhysicalHUDScaling), nameof(PhysicalHUDScaling.TextFactor));
            yield return AccessTools.PropertyGetter(typeof(PhysicalHUDScaling), nameof(PhysicalHUDScaling.UnitIconFactor));
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) {
            int min = 0, max = 0;
            foreach (CodeInstruction ins in instructions) {
                if (ins.opcode == OpCodes.Ldc_R4 && ins.operand is GameMin) { ins.operand = Min; min++; }
                else if (ins.opcode == OpCodes.Ldc_R4 && ins.operand is GameMax) { ins.operand = Max; max++; }
                yield return ins;
            }
            int expected = original.Name == nameof(HUDSettings.ApplySettings) ? 2 : 1; // two sliders, one factor
            if (min != expected || max != expected)
                Plugin.Logger.LogError($"[HudScaling] {original.Name}: replaced {min}/{max} limits, expected {expected}. Game update?");
        }
    }

    // Before Start, which writes the saved values into the sliders (they clamp to their min/max).
    [HarmonyPatch(typeof(HUDSettings), "Start")]
    public static class SliderPatch {
        static void Prefix(HUDSettings __instance) {
            try {
                Widen(_textSlider.GetValue(__instance));
                Widen(_iconSlider.GetValue(__instance));
            } catch (Exception e) { Plugin.Logger.LogError("[HudScaling] Slider range failed: " + e); }
        }

        static void Widen(Slider slider) {
            slider.minValue = Min;
            slider.maxValue = Max;
        }
    }
}
