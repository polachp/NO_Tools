// Widens the game's "HMD/HUD Text Scaling" and "Unit Icon Scaling" settings from 75-150 % to 25-200 %.
// The limits are constants in the settings menu and in the 3D HUD getters, plus the sliders' own min/max from the prefab.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;
using UnityEngine;
using UnityEngine.UI;

namespace NO_Tactitools.UI.HUD;

public static class HudScalingRange {
    const float GameMin = 75f, GameMax = 150f;
    // Called by the patched code of the game in place of its constants.
    static float Min() => Plugin.hudScalingRangeEnabled.Value ? 25f : GameMin;
    static float Max() => Plugin.hudScalingRangeEnabled.Value ? 200f : GameMax;

    static readonly MethodInfo _min = AccessTools.Method(typeof(HudScalingRange), nameof(Min));
    static readonly MethodInfo _max = AccessTools.Method(typeof(HudScalingRange), nameof(Max));
    static readonly MethodInfo _updateLabels = AccessTools.Method(typeof(HUDSettings), "UpdateLabels");
    static readonly TraverseCache<HUDSettings, Slider> _textSlider = new("UITextSizeSlider");
    static readonly TraverseCache<HUDSettings, Slider> _iconSlider = new("UnitIconScalingSlider");

    // The option has changed: an open settings menu and the HUD follow.
    public static void Apply() {
        foreach (HUDSettings menu in UnityEngine.Object.FindObjectsByType<HUDSettings>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            SetRange(menu);
            _updateLabels.Invoke(menu, null); // the saved values into the sliders, without saving
        }
        GameObject panel = UIBindings.Game.GetWeaponPanel();
        bool shown = panel != null && panel.activeSelf;
        PlayerSettings.OnApplyOptions.Invoke(); // the HUD reads the factors only then
        if (panel != null) panel.SetActive(shown); // the game shows it there, the weapon display may have hidden it
    }

    static void SetRange(HUDSettings menu) {
        foreach (Slider slider in new[] { _textSlider.GetValue(menu), _iconSlider.GetValue(menu) }) {
            slider.minValue = Min();
            slider.maxValue = Max();
        }
    }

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
                if (ins.opcode == OpCodes.Ldc_R4 && ins.operand is GameMin) { ins.opcode = OpCodes.Call; ins.operand = _min; min++; }
                else if (ins.opcode == OpCodes.Ldc_R4 && ins.operand is GameMax) { ins.opcode = OpCodes.Call; ins.operand = _max; max++; }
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
            try { SetRange(__instance); }
            catch (Exception e) { Plugin.Logger.LogError("[HudScaling] Slider range failed: " + e); }
        }
    }

    // The game saves all its HUD settings when one of them changes. With the option off that would replace a saved size
    // outside the game's range by the limit, so a size the player did not move from the limit keeps its saved value.
    [HarmonyPatch(typeof(HUDSettings), nameof(HUDSettings.ApplySettings))]
    public static class KeepSavedPatch {
        static void Prefix(out (float text, float icon) __state) => __state = (PlayerSettings.uiTextScaling, PlayerSettings.unitIconScaling);

        static void Postfix((float text, float icon) __state) {
            if (Plugin.hudScalingRangeEnabled.Value) return;
            Keep("UITextScaling", __state.text, ref PlayerSettings.uiTextScaling);
            Keep("UnitIconScaling", __state.icon, ref PlayerSettings.unitIconScaling);
        }

        static void Keep(string key, float saved, ref float current) {
            if (current == saved || current != Mathf.Clamp(saved, GameMin, GameMax)) return;
            PlayerPrefs.SetFloat(key, saved);
            current = saved;
        }
    }
}
