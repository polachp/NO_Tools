// Merged from NO-FuelHud (c:\Development\NuclearOption\NO-FuelHud). Shows FUEL % and AFT/ABK under the G readout
// in both the legacy canvas HUD and the 3D physical HUD.
using System;
using System.Collections.Generic;
using HarmonyLib;
using NO_Tactitools.Core;
using TMPro;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

[HarmonyPatch(typeof(MainMenu), "Start")]
class FuelHudPlugin {
    private static bool initialized = false;
    static void Postfix() {
        if (!initialized) {
            Plugin.Log("[Fuel] Fuel HUD plugin starting !");
            Plugin.harmony.PatchAll(typeof(FuelHudComponent.HudPatch));
            Plugin.harmony.PatchAll(typeof(FuelHudComponent.SetAircraftPatch));
            Plugin.harmony.PatchAll(typeof(FuelHudComponent.FuelWidgetInitPatch));
            Plugin.harmony.PatchAll(typeof(FuelHudComponent.FuelWidgetUpdatePatch));
            Plugin.harmony.PatchAll(typeof(FuelHudComponent.PhysicalGIndicatorInitPatch));
            initialized = true;
            Plugin.Log("[Fuel] Fuel HUD plugin successfully started !");
        }
    }
}

public class FuelHudComponent {
    static int FuelPercent;
    static bool HasFuelData;
    static bool LoggedFirstRead;
    static bool AfterburnerOn;
    static bool AirbrakeOn;
    static readonly TraverseCache<FlightHud, Aircraft> _aircraftCache = new("aircraft");
    static readonly TraverseCache<GIndicators, TextMeshProUGUI> _gForceLabelCache = new("gForceLabel");
    static readonly TraverseCache<NuclearOption.PhysicalHUD.PhysicalGIndicator, TextMeshPro> _physicalGForceLabelCache = new("gForceLabel");

    [HarmonyPatch(typeof(FlightHud), "Update")]
    public static class HudPatch {
        public static void Postfix(FlightHud __instance) {
            try {
                if (__instance == null) return;
                if (!Plugin.fuelHudEnabled.Value) {
                    HasFuelData = false;
                    FuelWidget.Update(); // here, not only with the cockpit display, which some aircraft do not have
                    return;
                }

                Aircraft aircraft = _aircraftCache.GetValue(__instance, silent: true);
                if (aircraft == null) {
                    HasFuelData = false;
                    AfterburnerOn = false;
                    AirbrakeOn = false;
                    return;
                }

                int percent = Mathf.Clamp(Mathf.RoundToInt(aircraft.GetFuelLevel() * 100f), 0, 100);
                FuelPercent = percent;
                HasFuelData = true;
                AfterburnerOn = AfterburnerDetector.IsAfterburnerOn();
                AirbrakeOn = AfterburnerDetector.IsAirbrakeOn();

                if (!LoggedFirstRead) {
                    LoggedFirstRead = true;
                    Plugin.Log($"[Fuel] První čtení: aircraft={aircraft.name}, fuel={percent}%");
                }
            }
            catch (Exception ex) {
                if (!LoggedFirstRead) {
                    LoggedFirstRead = true;
                    Plugin.Logger.LogError($"[Fuel] Chyba při čtení paliva: {ex}");
                }
            }
        }
    }

    [HarmonyPatch(typeof(FlightHud), "SetAircraft")]
    public static class SetAircraftPatch {
        public static void Postfix(Aircraft aircraft) {
            Plugin.Log($"[Fuel] SetAircraft volán: {(aircraft == null ? "NULL" : aircraft.name)}");
            AfterburnerDetector.Reset();
        }
    }

    [HarmonyPatch(typeof(TacScreen), "Initialize")]
    public static class FuelWidgetInitPatch {
        public static void Postfix() {
            // Výjimka z postfixu by přerušila Aircraft.OnStartClient → letadlo se neinicializuje a točí se.
            try {
                FlightHud hud = SceneSingleton<FlightHud>.i;
                if (hud != null) AfterburnerDetector.Init(hud);
                FuelWidget.Init();
            }
            catch (Exception ex) {
                Plugin.Logger.LogError($"[Fuel] Chyba při inicializaci widgetu: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(TacScreen), "Update")]
    public static class FuelWidgetUpdatePatch {
        private static bool _loggedError;

        public static void Postfix() {
            try { FuelWidget.Update(); }
            catch (Exception ex) {
                if (_loggedError) return;
                _loggedError = true;
                Plugin.Logger.LogError($"[Fuel] Chyba při aktualizaci widgetu: {ex}");
            }
        }
    }

    // Nový 3D HUD (výchozí od Unity 6 verze hry) má vlastní G-indikátor; legacy HUD je skrytý (F8).
    [HarmonyPatch(typeof(NuclearOption.PhysicalHUD.PhysicalGIndicator), "Initialize")]
    public static class PhysicalGIndicatorInitPatch {
        public static void Postfix(NuclearOption.PhysicalHUD.PhysicalGIndicator __instance) {
            try { FuelWidget.AttachPhysical(__instance); }
            catch (Exception ex) { Plugin.Logger.LogError($"[Fuel] Chyba při vytváření 3D widgetu: {ex}"); }
        }
    }

    static class FuelWidget {
        // Jeden text pro legacy HUD (canvas) a jeden pro 3D HUD; aktualizují se oba.
        class Entry {
            public TMP_Text Text;
            public TMP_Text Reference;
            public Color Normal;
            public Renderer SrcRenderer, DstRenderer; // jen 3D: kopie MaterialPropertyBlock (barvy tématu)
        }

        private static readonly List<Entry> _entries = new List<Entry>();
        private static Entry _legacy;
        private static bool _shown;
        private static MaterialPropertyBlock _mpb;
        private static readonly Color _colorWarning = new Color(1f, 0.5f, 0f);
        private static readonly Color _colorCritical = Color.red;

        public static void Init() {
            if (_legacy != null) {
                if (_legacy.Text != null) UnityEngine.Object.Destroy(_legacy.Text.gameObject);
                _entries.Remove(_legacy);
                _legacy = null;
            }

            FlightHud hud = SceneSingleton<FlightHud>.i;
            if (hud == null) return;

            GIndicators gIndicatorsComp = hud.GetComponentInChildren<GIndicators>(true);
            if (gIndicatorsComp == null) {
                Plugin.Logger.LogWarning("[Fuel] GIndicators nenalezen — legacy widget nevytvořen.");
                return;
            }
            Transform gIndicators = gIndicatorsComp.transform;

            // Od Unity 6 verze hry je HUD v TextMeshPro (GIndicators.gForceLabel).
            TextMeshProUGUI referenceText = _gForceLabelCache.GetValue(gIndicatorsComp);
            if (referenceText == null) {
                Plugin.Logger.LogWarning("[Fuel] gForceLabel nenalezen — legacy widget nevytvořen.");
                return;
            }
            float hudFontSize = referenceText.fontSize;

            RectTransform gRect = gIndicators.GetComponent<RectTransform>();
            float lineHeight = hudFontSize * 1.2f;
            float yOffset = gRect != null ? -(gRect.sizeDelta.y / 2f + lineHeight) : -50f;
            float gWidth = gRect != null ? gRect.sizeDelta.x : 200f;

            GameObject fuelObj = new GameObject("NO_FuelText");
            fuelObj.layer = referenceText.gameObject.layer;
            fuelObj.transform.SetParent(gIndicators, false);
            RectTransform fuelRect = fuelObj.AddComponent<RectTransform>();
            fuelRect.anchoredPosition = new Vector2(-gWidth / 2f, yOffset);
            fuelRect.sizeDelta = new Vector2(gWidth, hudFontSize * 1.5f);

            var text = fuelObj.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            Setup(text, referenceText, hudFontSize * 0.55f, TextAlignmentOptions.MidlineLeft);

            _legacy = new Entry { Text = text, Reference = referenceText, Normal = referenceText.color };
            _entries.Add(_legacy);
            Plugin.Log($"[Fuel] Legacy widget vytvořen. yOffset={yOffset}");
        }

        public static void AttachPhysical(NuclearOption.PhysicalHUD.PhysicalGIndicator g) {
            TextMeshPro label = _physicalGForceLabelCache.GetValue(g);
            if (label == null) {
                Plugin.Logger.LogWarning("[Fuel] 3D gForceLabel nenalezen — 3D widget nevytvořen.");
                return;
            }
            _entries.RemoveAll(e => e.Text == null);
            if (label.transform.Find("NO_FuelText") != null) return; // Initialize se volá opakovaně

            // Dítě G-labelu: zdědí pozici, natočení i měřítko 3D HUD; svislý posun z configu (lokální jednotky labelu).
            GameObject fuelObj = new GameObject("NO_FuelText");
            fuelObj.layer = label.gameObject.layer;
            fuelObj.transform.SetParent(label.transform, false);
            var text = fuelObj.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = label.rectTransform.sizeDelta;
            text.rectTransform.pivot = label.rectTransform.pivot;
            text.rectTransform.anchoredPosition = new Vector2(0f, Plugin.fuelHudOffset3D.Value);
            Setup(text, label, label.fontSize * 0.6f, label.alignment);

            _entries.Add(new Entry {
                Text = text, Reference = label, Normal = label.color,
                SrcRenderer = label.GetComponent<Renderer>(), DstRenderer = text.GetComponent<Renderer>()
            });
            Plugin.Log($"[Fuel] 3D widget vytvořen. labelRect={label.rectTransform.rect}, fontSize={label.fontSize}");
        }

        private static void Setup(TMP_Text text, TMP_Text reference, float fontSize, TextAlignmentOptions alignment) {
            text.font = reference.font;
            text.fontSharedMaterial = reference.fontSharedMaterial;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Normal;
            text.richText = true;
            text.color = reference.color;
            text.alignment = alignment;
            text.verticalAlignment = VerticalAlignmentOptions.Top; // druhý řádek přibývá dolů, první zůstane na místě
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.text = "";
        }

        public static void Update() {
            if (_entries.Count == 0) return;

            string content = "";
            bool shown = HasFuelData && !MFD.CockpitRwr.IsShown; // the cockpit page shows the same
            if (!shown && !_shown) return; // the texts are empty already
            _shown = shown;
            if (shown) {
                // AFT/ABK na vlastním řádku, aby neposouvaly řádek FUEL (vzájemně se vylučují: forsáž vs. nulový plyn).
                string state = AfterburnerOn ? "\n<color=#ff3300><b>AFT</b></color>"
                             : AirbrakeOn ? "\n<color=white>ABK</color>" : "";
                content = $"FUEL: {FuelPercent}%{state}";
            }

            foreach (var e in _entries) {
                if (e.Text == null) continue;
                if (e.Text.text != content) e.Text.text = content;
                if (e.DstRenderer != null) e.Text.rectTransform.anchoredPosition = new Vector2(0f, Plugin.fuelHudOffset3D.Value);
                e.Text.color = FuelPercent < 10 ? _colorCritical
                             : FuelPercent <= 25 ? _colorWarning
                             : e.Normal;
                // 3D HUD může nastavovat barvy/ořez přes MaterialPropertyBlock na rendereru labelu.
                if (e.SrcRenderer != null && e.DstRenderer != null && e.SrcRenderer.HasPropertyBlock()) {
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    e.SrcRenderer.GetPropertyBlock(_mpb);
                    e.DstRenderer.SetPropertyBlock(_mpb);
                }
            }
        }
    }

    internal static class AfterburnerDetector {
        private static MonoBehaviour _throttleGauge;
        private static System.Reflection.FieldInfo _fieldAftFlag;
        private static System.Reflection.FieldInfo _fieldAbkFlag;
        private static System.Reflection.FieldInfo _fieldInputs;
        private static System.Reflection.FieldInfo _fieldThrottle;
        private static float _afterburnerStart = 1f;

        private static readonly System.Reflection.BindingFlags BF =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public;

        public static void Init(FlightHud hud) {
            Reset();

            foreach (var comp in hud.GetComponentsInChildren<MonoBehaviour>(true)) {
                if (comp == null) continue;
                var t = comp.GetType();
                if (t.Name != "ThrottleGauge") continue;

                var fAft = t.GetField("afterburner", BF);
                var fAbk = t.GetField("airbrake", BF);
                var fInputs = t.GetField("inputs", BF);
                if (fAft == null || fInputs == null) continue;

                var fThrottle = fInputs.FieldType.GetField("throttle", BF);
                if (fThrottle == null) continue;

                _throttleGauge = comp;
                _fieldAftFlag = fAft;
                _fieldAbkFlag = fAbk;
                _fieldInputs = fInputs;
                _fieldThrottle = fThrottle;
                // Read once per aircraft: the last region of the gauge is the afterburner. Without regions the limit stays 100 %.
                var regions = t.GetField("throttleRegions", BF)?.GetValue(comp) as Array;
                if (regions is { Length: > 0 }) {
                    object last = regions.GetValue(regions.Length - 1);
                    if (last?.GetType().GetField("start", BF)?.GetValue(last) is float start) _afterburnerStart = start;
                }
                if (regions == null || (regions.Length > 0 && _afterburnerStart >= 1f))
                    Plugin.Logger.LogWarning("[Fuel] Afterburner: start not found in ThrottleGauge, using 100 %.");
                Plugin.Log("[Fuel] Afterburner init: ThrottleGauge nalezen.");
                return;
            }

            Plugin.Logger.LogWarning("[Fuel] Afterburner: ThrottleGauge nenalezen.");
        }

        // What the throttle gauge of the aircraft knows; without a gauge neither.
        public static bool HasAfterburner => _throttleGauge != null && (bool)_fieldAftFlag.GetValue(_throttleGauge);
        public static bool HasAirbrake =>
            _throttleGauge != null && _fieldAbkFlag != null && (bool)_fieldAbkFlag.GetValue(_throttleGauge);

        public static bool IsAfterburnerOn() {
            if (_throttleGauge == null) return false;
            if (!(bool)_fieldAftFlag.GetValue(_throttleGauge)) return false;
            var inputs = _fieldInputs.GetValue(_throttleGauge);
            if (inputs == null) return false;
            return MFD.CockpitRwrLogic.AfterburnerOn((float)_fieldThrottle.GetValue(inputs), _afterburnerStart);
        }

        public static bool IsAirbrakeOn() {
            if (_throttleGauge == null || _fieldAbkFlag == null) return false;
            if (!(bool)_fieldAbkFlag.GetValue(_throttleGauge)) return false;
            var inputs = _fieldInputs.GetValue(_throttleGauge);
            if (inputs == null) return false;
            return (float)_fieldThrottle.GetValue(inputs) <= 0f;
        }

        public static void Reset() {
            _throttleGauge = null;
            _fieldAftFlag = null;
            _fieldAbkFlag = null;
            _fieldInputs = null;
            _fieldThrottle = null;
            _afterburnerStart = 1f;
        }
    }
}
