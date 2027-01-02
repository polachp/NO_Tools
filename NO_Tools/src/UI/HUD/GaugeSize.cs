using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

// Smaller nozzle and wing angle gauge on the HUD (legacy canvas HUD and 3D HUD).
// Only scales and places of their parts change: the game fades them, sets the font size and glides the whole 3D gauge to the visor.
public static class GaugeSize {
    private class Gauge {
        public Transform Root, Label;
        public GaugeSizeLayout Layout;
        public Vector3 Scale, LabelScale; // as in the game
        public List<(Transform part, Vector3 place)> Parts; // as in the game
    }

    private static readonly List<Gauge> _gauges = [];

    [HarmonyPatch]
    public static class InitPatch {
        private static IEnumerable<MethodBase> TargetMethods() => new[] {
            typeof(NozzleGauge), typeof(WingAngleGauge), typeof(PhysicalNozzleGauge), typeof(PhysicalWingAngleGauge)
        }.Select(type => AccessTools.DeclaredMethod(type, "Initialize"));

        public static void Postfix(MonoBehaviour __instance) {
            try {
                // The cockpit displays have the same flat gauges.
                if (__instance.GetComponentInParent<TacScreen>(true) != null) return;
                _gauges.RemoveAll(g => g.Root == null);
                Transform root = __instance.transform;
                if (_gauges.Any(g => g.Root == root)) return;
                GaugeSizeLayout layout = GaugeSizeLayout.Of(root.name);
                if (layout == null) {
                    Plugin.Logger.LogWarning($"[Gauge Size] Unknown gauge {root.name}, it stays as in the game.");
                    return;
                }
                Transform label = __instance.GetComponentInChildren<TMP_Text>(true).transform;
                _gauges.Add(new Gauge {
                    Root = root, Label = label, Layout = layout, Scale = root.localScale, LabelScale = label.localScale,
                    Parts = root.Cast<Transform>().Select(part => (part, part.localPosition)).ToList()
                });
                Apply();
            }
            catch (Exception ex) { Plugin.Logger.LogError($"[Gauge Size] {ex}"); }
        }
    }

    public static void Apply() {
        float size = Plugin.gaugeSize.Value / 100f;
        foreach (Gauge gauge in _gauges) {
            if (gauge.Root == null) continue;
            // The root has the drawing of the flat nozzle gauge on itself, so it is scaled and the parts are placed in its new units.
            gauge.Root.localScale = Scaled(gauge.Scale, size);
            gauge.Label.localScale = Scaled(gauge.LabelScale, GaugeSizeLayout.TextSize(size) / size);
            foreach ((Transform part, Vector3 place) in gauge.Parts) {
                (float x, float y) = part == gauge.Label
                    ? gauge.Layout.Label(size, place.x, place.y)
                    : gauge.Layout.Drawing(size, place.x, place.y);
                part.localPosition = new Vector3(x / size, y / size, place.z);
            }
        }
    }

    private static Vector3 Scaled(Vector3 scale, float by) => new(scale.x * by, scale.y * by, scale.z);
}
