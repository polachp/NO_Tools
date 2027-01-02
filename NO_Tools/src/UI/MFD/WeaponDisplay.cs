using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using NO_Tactitools.Core;
using NuclearOption.UIStyleSystem;
using TMPro;

namespace NO_Tactitools.UI.MFD;

[HarmonyPatch(typeof(MainMenu), "Start")]
class WeaponDisplayPlugin {
    private static bool initialized = false;

    static void Postfix() {
        if (!initialized) {
            Plugin.Log($"[WD] Weapon Display plugin starting !");
            Plugin.harmony.PatchAll(typeof(WeaponDisplayComponent.OnPlatformStart));
            Plugin.harmony.PatchAll(typeof(WeaponDisplayComponent.GamePanelPatch));
            Plugin.harmony.PatchAll(typeof(WeaponDisplayComponent.OnPlatformUpdate));
            // Register the new button for toggling the weapon display
            InputCatcher.RegisterNewInput(
                Plugin.MFDNavToggle,
                onLongPress: HandleDisplayToggle,
                enabled: Plugin.weaponDisplayEnabled
            );
            initialized = true;
            Plugin.Log("[WD] Weapon Display plugin successfully started !");
        }
    }

    private static void HandleDisplayToggle() {
        if (WeaponDisplayComponent.InternalState.weaponDisplay != null) {
            if (WeaponDisplayComponent.InternalState.weaponDisplay.removeOriginalMFDContent) {
                WeaponDisplayComponent.InternalState.weaponDisplay.ToggleChildrenActiveState();

                UIBindings.Sound.PlaySound("beep_scroll");
                Plugin.Log("[WD] Weapon Display toggled.");
            }
        }
        else {
            Plugin.Log("[WD] Weapon Display not initialized, cannot toggle.");
        }
    }
}

public class WeaponDisplayComponent {
    private static readonly DisplayRate _rate = new();

    // With a new aircraft and when the option changes, in flight too.
    public static void Apply() {
        _rate.Reset();
        try {
            if (InternalState.weaponDisplay != null) { // can be of the previous aircraft
                InternalState.weaponDisplay.Remove();
                InternalState.weaponDisplay = null;
                ShowGamePanel();
            }
            if (!Plugin.weaponDisplayEnabled.Value
                || GameBindings.Player.Aircraft.GetAircraft(silent: true) == null
                || UIBindings.Game.GetTacScreenTransform(silent: true) == null) return;
            LogicEngine.Init();
            DisplayEngine.Init();
        }
        catch (Exception ex) {
            // Called during aircraft initialization, which an exception would abort.
            Plugin.Logger.LogError($"[WD] No weapon display in this aircraft: {ex}");
        }
    }

    // The game's weapon panel on the HUD: the game's own setting, and beside the weapon display the option too.
    public static void ShowGamePanel() {
        GameObject panel = UIBindings.Game.GetWeaponPanel();
        if (panel == null) return;
        WeaponDisplay display = InternalState.weaponDisplay;
        bool replaced = display != null && display.weaponDisplay_transform != null; // can be of the previous aircraft
        panel.SetActive(PlayerSettings.hudWeapons == 1 && (!replaced || Plugin.weaponDisplayVanillaUIEnabled.Value));
    }

    // LOGIC ENGINE, INTERNAL STATE, DISPLAY ENGINE
    static class LogicEngine {
        static public void Init() {
            string name = GameBindings.Player.Aircraft.GetPlatformName();
            Plugin.Log("[WD] Initializing Logic Engine for platform " + name);
            InternalState.isAircraftRecognized = AircraftRecognition.IsAircraftRecognized(name);
            InternalState.hasJammer = GameBindings.Player.Aircraft.Countermeasures.HasJammer();
            InternalState.hasIRFlare = GameBindings.Player.Aircraft.Countermeasures.HasIRFlare();
            InternalState.hasStations = GameBindings.Player.Aircraft.Weapons.GetStationCount() > 0;
            Plugin.Log("[WD] Logic Engine initialized for platform " + name);
        }

        static public void Update() {
            if (GameBindings.Player.Aircraft.GetAircraft() == null || !InternalState.isAircraftRecognized) return;
            if (GameBindings.Player.Aircraft.Countermeasures.HasIRFlare()) {
                InternalState.isFlareSelected = GameBindings.Player.Aircraft.Countermeasures.IsFlareSelected();
                InternalState.flareAmmo01 = Mathf.Clamp01(
                    (float)GameBindings.Player.Aircraft.Countermeasures.GetIRFlareAmmo() /
                    GameBindings.Player.Aircraft.Countermeasures.GetIRFlareMaxAmmo());
            }

            if (GameBindings.Player.Aircraft.Countermeasures.HasJammer()) {
                InternalState.isJammerSelected = !InternalState.isFlareSelected;
                InternalState.jammerAmmo01 = Mathf.Clamp01(
                    (float)GameBindings.Player.Aircraft.Countermeasures.GetJammerAmmo() / 100f);
            }

            if (InternalState.hasStations) {
                // WRITE WEAPON STATE ONLY IF THE PLAYER HAS WEAPON STATIONS
                InternalState.isOutOfAmmo = GameBindings.Player.Aircraft.Weapons.GetActiveStationAmmo() == 0;
                InternalState.reduceWeaponFontSize =
                    GameBindings.Player.Aircraft.Weapons.GetActiveStationAmmoString().Contains("/");
                if (GameBindings.Player.Aircraft.Weapons.GetActiveStationReloadProgress() > 0f)
                    InternalState.isReloading = true;
                else
                    InternalState.isReloading = false;
            }
        }
    }

    public static class InternalState {
        static public WeaponDisplay weaponDisplay;
        static public bool hasJammer;
        static public bool hasIRFlare;
        static public bool hasStations;
        static public bool isOutOfAmmo;
        static public bool isFlareSelected;
        static public bool isJammerSelected;
        static public float flareAmmo01;
        static public float jammerAmmo01;
        static public bool reduceWeaponFontSize = false;
        static public bool isReloading = false;
        static public bool isAircraftRecognized = true;
    }

    static class AircraftRecognition {
        static public bool IsAircraftRecognized(string platformName) {
            return platformName switch {
                "CI-22 Cricket" or
                "SAH-46 Chicane" or
                "T/A-30 Compass" or
                "FS-3 Ternion" or
                "FS-12 Revoker" or
                "FS-20 Vortex" or
                "KR-67 Ifrit" or
                "VL-49 Tarantula" or
                "EW-1 Medusa" or
                "SFB-81" or
                "UH-80 Ibis" or
                "A-19 Brawler" or
                "Alkyon AB-4" or
                "AB-4 Alkyon" or
                "FastBomber1" or
                "FQ-106 Kestrel" or
                "MiG-15" or
                "F-16M King Viper" => true,
                _ => false
            };
        }
    }

    static class DisplayEngine {
        static public void Init() {
            if (InternalState.hasIRFlare && InternalState.isAircraftRecognized) {
                // In reality, this checks if the player's plane has spawned
                InternalState.weaponDisplay = new WeaponDisplay();
                ShowGamePanel();
            }

            Plugin.Log("[WD] Display Engine initialized for platform " +
                       GameBindings.Player.Aircraft.GetPlatformName());
        }

        static public void Update() {
            if (GameBindings.GameState.IsGamePaused() ||
                GameBindings.Player.Aircraft.GetAircraft() == null ||
                UIBindings.Game.GetCombatHUDTransform() == null ||
                !InternalState.isAircraftRecognized)
                return; // do not refresh anything if the game is paused or the player aircraft is not available
            // REFRESH WEAPON
            if (InternalState.hasStations) {
                // do not refresh weapon info if the player has no weapon stations
                InternalState.weaponDisplay.weaponNameLabel.SetText(GameBindings.Player.Aircraft.Weapons
                    .GetActiveStationName());
                if (InternalState.isReloading)
                    InternalState.weaponDisplay.weaponAmmoLabel.SetText(
                        ((int)(100f - GameBindings.Player.Aircraft.Weapons.GetActiveStationReloadProgress() * 100f))
                        .ToString() + "%");
                else
                    InternalState.weaponDisplay.weaponAmmoLabel.SetText(GameBindings.Player.Aircraft.Weapons
                        .GetActiveStationAmmoString().Replace(" ", ""));
                InternalState.weaponDisplay.weaponAmmoLabel.SetFontSize(
                    InternalState.weaponDisplay.originalWeaponAmmoFontSize +
                    (InternalState.reduceWeaponFontSize ? -15 : 0));
                InternalState.weaponDisplay.weaponAmmoLabel.SetColor(InternalState.isOutOfAmmo
                    ? InternalState.weaponDisplay.colorGradient.Evaluate(0)
                    : InternalState.weaponDisplay.colorGradient.Evaluate(1));

                Image cloneImg = InternalState.weaponDisplay.weaponImageClone.GetComponent<Image>();
                Image srcImg = GameBindings.Player.Aircraft.Weapons.GetActiveStationImage();
                cloneImg.enabled = srcImg.enabled; // off for cargo
                cloneImg.sprite = srcImg.sprite;
                cloneImg.color = InternalState.isOutOfAmmo ? InternalState.weaponDisplay.colorGradient.Evaluate(0) : InternalState.weaponDisplay.colorGradient.Evaluate(1);
                // TODO : ENCAPSULATE IMAGES IN MY OWN CODE
            }

            // REFRESH FLARE (ALWAYS, BECAUSE EVERYONE HAS FLARES   )
            InternalState.weaponDisplay.flareLabel.SetText("IR:" + GameBindings.Player.Aircraft.Countermeasures
                .GetIRFlareAmmo().ToString());
            InternalState.weaponDisplay.flareLabel.SetFontStyle(InternalState.isFlareSelected
                ? FontStyles.Bold
                : FontStyles.Normal);
            InternalState.weaponDisplay.flareLabel.SetFontSize(InternalState.weaponDisplay.originalFlareFontSize +
                                                               (InternalState.isFlareSelected ? 10 : 0));
            InternalState.weaponDisplay.flareLabel.SetColor(InternalState.weaponDisplay.colorGradient.Evaluate(InternalState.flareAmmo01));
            // REFRESH JAMMER
            if (InternalState.hasJammer) {
                InternalState.weaponDisplay.jammerLabel.SetText("EW:" +
                                                                GameBindings.Player.Aircraft.Countermeasures
                                                                    .GetJammerAmmo().ToString() + "%");
                InternalState.weaponDisplay.jammerLabel.SetFontStyle(InternalState.isJammerSelected
                    ? FontStyles.Bold
                    : FontStyles.Normal);
                InternalState.weaponDisplay.jammerLabel.SetFontSize(InternalState.weaponDisplay.originalJammerFontSize +
                                                                    (InternalState.isJammerSelected ? 10 : 0));
                ;
                InternalState.weaponDisplay.jammerLabel.SetColor(InternalState.weaponDisplay.colorGradient.Evaluate(InternalState.jammerAmmo01));
            }
        }
    }

    public class WeaponDisplay {
        public Transform weaponDisplay_transform;
        public UIBindings.Draw.UILabel flareLabel;
        public UIBindings.Draw.UILabel jammerLabel;
        public UIBindings.Draw.UILine MFD_systemsLine;
        public UIBindings.Draw.UILabel weaponNameLabel;
        public UIBindings.Draw.UILabel weaponAmmoLabel;
        public Gradient colorGradient;

        public GameObject weaponImageClone;

        // What the display changes, to put it back.
        private readonly List<(GameObject child, bool active)> _children = [];
        private readonly List<Behaviour> _layout;
        private readonly Quaternion _rotation;
        private readonly Image _background; // only where it is hidden
        private static readonly (string part, Vector3 by)[] _chicaneParts = [
            ("Heading", new(-40, 40, 0)), ("Airspeed", new(40, 60, 0)), ("RadarAlt", new(-40, 80, 0)), ("Horizon", new(0, 60, 0)),
            ("ClimbRate", new(40, 60, 0)), ("VerticalLadder", new(0, 55, 0)), ("AoAlLadder", new(0, 55, 0))
        ];

        // Store original font sizes
        public int originalFlareFontSize;
        public int originalJammerFontSize;

        public int originalWeaponAmmoFontSize;

        //Store the main color for the MFD, can be set by the MFDColorPlugin
        public bool removeOriginalMFDContent = true; // by default, we remove the original MFD content

        public WeaponDisplay() {
            static Transform Get(string path) {
                return UIBindings.Game.GetTacScreenTransform().Find(path).transform;
            }

            string platformName = GameBindings.Player.Aircraft.GetPlatformName();
            Plugin.Log($"Platform name: {platformName.ToString()}");
            Transform destination = platformName switch {
                "EW-1 Medusa" => Get("engPanel1"),
                "CI-22 Cricket" => Get("EngPanel"),
                "SAH-46 Chicane" => Get("BasicFlightInstrument"),
                "VL-49 Tarantula" => Get("RightScreenBorder/WeaponPanel"),
                "SFB-81" => Get("weaponPanel"),
                "FastBomber1" or "AB-4 Alkyon" or "Alkyon AB-4" => Get("weaponPanel/frontProfile"),
                "T/A-30 Compass" => Get("StatusPanel"),
                "MiG-15" => Get("StatusGauges/FrontView"),
                "F-16M King Viper" => Get("SystemsPanel"),
                _ => Get("SystemStatus") // all the others
            };
            weaponDisplay_transform = destination;
            // Default settings for the weapon display
            bool rotateWeaponImage = false;
            float imageScaleFactor = 0.6f;
            
            // register theme change
            WeaponDisplay_OnThemeGroupChanged();
            ThemeManager.ThemeGroupChanged.AddListener(this, WeaponDisplay_OnThemeGroupChanged);
            
            // Layout settings for each supported platform
            Vector2 flarePos, jammerPos, lineStart, lineEnd, weaponNamePos, weaponAmmoPos, weaponImagePos;
            int flareFont, jammerFont, weaponNameFont, weaponAmmoFont;
            switch (platformName) {
                case "CI-22 Cricket":
                    flarePos = new Vector2(0, -40);
                    jammerPos = new Vector2(0, -80);
                    lineStart = new Vector2(-60, 0);
                    lineEnd = new Vector2(60, 0);
                    weaponNamePos = new Vector2(0, 60);
                    weaponAmmoPos = new Vector2(0, 30);
                    weaponImagePos = new Vector2(0, 80);
                    flareFont = 30;
                    jammerFont = 30;
                    weaponNameFont = 18;
                    weaponAmmoFont = 40;
                    break;
                case "SAH-46 Chicane":
                    flarePos = new Vector2(-40, -105);
                    jammerPos = new Vector2(40, -105);
                    lineStart = new Vector2(-80, -10);
                    lineEnd = new Vector2(80, -10);
                    weaponNamePos = new Vector2(0, -45);
                    weaponAmmoPos = new Vector2(0, -70);
                    weaponImagePos = new Vector2(0, -25);
                    flareFont = 18;
                    jammerFont = 18;
                    weaponNameFont = 20;
                    weaponAmmoFont = 35;
                    imageScaleFactor = 0.4f; // Scale the image for SAH-46 Chicane
                    removeOriginalMFDContent = false; // Do not remove original MFD content for SAH-46 Chicane
                    rotateWeaponImage = false;
                    break;
                case "T/A-30 Compass":
                    flarePos = new Vector2(0, -40);
                    jammerPos = new Vector2(0, -80);
                    lineStart = new Vector2(-60, 0);
                    lineEnd = new Vector2(60, 0);
                    weaponNamePos = new Vector2(0, 60);
                    weaponAmmoPos = new Vector2(0, 30);
                    weaponImagePos = new Vector2(0, 80);
                    flareFont = 30;
                    jammerFont = 30;
                    weaponNameFont = 18;
                    weaponAmmoFont = 40;
                    break;
                case "FS-12 Revoker":
                    flarePos = new Vector2(0, -40);
                    jammerPos = new Vector2(0, -80);
                    lineStart = new Vector2(-100, -10);
                    lineEnd = new Vector2(100, -10);
                    weaponNamePos = new Vector2(0, 50);
                    weaponAmmoPos = new Vector2(0, 20);
                    weaponImagePos = new Vector2(0, 80);
                    flareFont = 30;
                    jammerFont = 30;
                    weaponNameFont = 25;
                    weaponAmmoFont = 35;
                    imageScaleFactor = 0.8f; // Scale the image for FS-12 Revoker
                    break;
                case "FS-20 Vortex":
                    flarePos = new Vector2(-60, -70);
                    jammerPos = new Vector2(60, -70);
                    lineStart = new Vector2(-120, -20);
                    lineEnd = new Vector2(120, -20);
                    weaponNamePos = new Vector2(0, 70);
                    weaponAmmoPos = new Vector2(60, 20);
                    weaponImagePos = new Vector2(-60, 20);
                    flareFont = 35;
                    jammerFont = 35;
                    weaponNameFont = 30;
                    weaponAmmoFont = 55;
                    imageScaleFactor = 0.7f; // Scale the image for FS-20 Vortex
                    break;
                case "KR-67 Ifrit":
                    flarePos = new Vector2(-80, -70);
                    jammerPos = new Vector2(70, -70);
                    lineStart = new Vector2(-100, -20);
                    lineEnd = new Vector2(100, -20);
                    weaponNamePos = new Vector2(0, 70);
                    weaponAmmoPos = new Vector2(80, 20);
                    weaponImagePos = new Vector2(-70, 20);
                    flareFont = 45;
                    jammerFont = 45;
                    weaponNameFont = 45;
                    weaponAmmoFont = 55;
                    imageScaleFactor = 0.8f; // Scale the image for KR-67 Ifrit
                    break;
                case "VL-49 Tarantula":
                    flarePos = new Vector2(105, 40);
                    jammerPos = new Vector2(105, -40);
                    lineStart = new Vector2(30, -60);
                    lineEnd = new Vector2(30, 60);
                    weaponNamePos = new Vector2(-60, -10);
                    weaponAmmoPos = new Vector2(-60, -50);
                    weaponImagePos = new Vector2(-60, 40);
                    flareFont = 25;
                    jammerFont = 25;
                    weaponNameFont = 18;
                    weaponAmmoFont = 40;
                    imageScaleFactor = 0.6f;
                    break;
                case "EW-1 Medusa":
                    flarePos = new Vector2(-60, -70);
                    jammerPos = new Vector2(60, -70);
                    lineStart = new Vector2(-100, -20);
                    lineEnd = new Vector2(100, -20);
                    weaponNamePos = new Vector2(0, 70);
                    weaponAmmoPos = new Vector2(80, 20);
                    weaponImagePos = new Vector2(-60, 20);
                    flareFont = 35;
                    jammerFont = 35;
                    weaponNameFont = 30;
                    weaponAmmoFont = 50;
                    imageScaleFactor = 0.6f; // Scale the image for EW-1 Medusa
                    break;
                case "SFB-81":
                    flarePos = new Vector2(60, -40);
                    jammerPos = new Vector2(60, -80);
                    lineStart = new Vector2(20, 0);
                    lineEnd = new Vector2(100, 0);
                    weaponNamePos = new Vector2(60, 80);
                    weaponAmmoPos = new Vector2(60, 40);
                    weaponImagePos = new Vector2(-60, 0);
                    flareFont = 30;
                    jammerFont = 30;
                    weaponNameFont = 25;
                    weaponAmmoFont = 40;
                    rotateWeaponImage = true; // Rotate the weapon image for SFB-81
                    imageScaleFactor = 0.8f; // Scale the image for SFB-81
                    break;
                case "UH-80 Ibis":
                    flarePos = new Vector2(-60, -70);
                    jammerPos = new Vector2(60, -70);
                    lineStart = new Vector2(-100, -20);
                    lineEnd = new Vector2(100, -20);
                    weaponNamePos = new Vector2(0, 70);
                    weaponAmmoPos = new Vector2(80, 20);
                    weaponImagePos = new Vector2(-60, 20);
                    flareFont = 35;
                    jammerFont = 35;
                    weaponNameFont = 35;
                    weaponAmmoFont = 50;
                    imageScaleFactor = 0.6f; // Scale the image for EW-1 Medusa
                    break;
                case "A-19 Brawler":
                    flarePos = new Vector2(0, -40);
                    jammerPos = new Vector2(0, -75);
                    lineStart = new Vector2(-80, -10);
                    lineEnd = new Vector2(80, -10);
                    weaponNamePos = new Vector2(0, 45);
                    weaponAmmoPos = new Vector2(0, 15);
                    weaponImagePos = new Vector2(0, 75);
                    flareFont = 30;
                    jammerFont = 30;
                    weaponNameFont = 25;
                    weaponAmmoFont = 40;
                    break;
                case "Alkyon AB-4":
                case "AB-4 Alkyon":
                case "FastBomber1":
                    flarePos = new Vector2(0, -160);
                    jammerPos = new Vector2(0, -300);
                    lineStart = new Vector2(-320, -40);
                    lineEnd = new Vector2(320, -40);
                    weaponNamePos = new Vector2(0, 180);
                    weaponAmmoPos = new Vector2(0, 60);
                    weaponImagePos = new Vector2(0, 300);
                    flareFont = 120;
                    jammerFont = 120;
                    weaponNameFont = 100;
                    weaponAmmoFont = 160;
                    imageScaleFactor = 2.0f;
                    break;
                default:
                    flarePos = new Vector2(0, -40);
                    jammerPos = new Vector2(0, -80);
                    lineStart = new Vector2(-60, -7);
                    lineEnd = new Vector2(60, -7);
                    weaponNamePos = new Vector2(0, 60);
                    weaponAmmoPos = new Vector2(0, 22);
                    weaponImagePos = new Vector2(0, 87);
                    flareFont = 35;
                    jammerFont = 35;
                    weaponNameFont = 25;
                    weaponAmmoFont = 45;
                    break;
            }

            // Store original font sizes
            originalFlareFontSize = flareFont;
            originalJammerFontSize = jammerFont;
            originalWeaponAmmoFontSize = weaponAmmoFont;

            // Hide the existing MFD content and kill the layout
            if (removeOriginalMFDContent) {
                foreach (Transform child in destination) _children.Add((child.gameObject, child.gameObject.activeSelf));
                UIBindings.Generic.HideChildren(destination);
            }

            _layout = new Behaviour[] { destination.GetComponent<LayoutGroup>(), destination.GetComponent<ContentSizeFitter>() }
                .Where(b => b != null && b.enabled).ToList();
            _rotation = destination.localRotation;
            UIBindings.Generic.KillLayout(destination);
            // rotate the destination canvas 90 degrees clockwise if Darkreach
            if (platformName == "SFB-81") {
                destination.localRotation = Quaternion.Euler(0, 0, -90);
            }

            if (platformName is "SFB-81" or "MiG-15" or "FastBomber1") {
                _background = destination.GetComponent<Image>();
                _background.enabled = false;
            }

            // move the BasicFlightInstruments higher on Chicane screen
            if (platformName == "SAH-46 Chicane") {
                MoveChicaneParts(back: false);
            }

            // Create the labels and line for the systems MFD
            flareLabel = new(
                "flareLabel",
                flarePos,
                destination,
                FontStyles.Normal,
                Color.white,
                flareFont
            );
            flareLabel.SetText("⇌");
            jammerLabel = new(
                "radarLabel",
                jammerPos,
                destination,
                FontStyles.Normal,
                Color.white,
                jammerFont,
                0f
            );
            jammerLabel.SetText("⇌");
            MFD_systemsLine = new(
                "MFD_systemsLine",
                lineStart,
                lineEnd,
                destination,
                Color.white,
                1f,
                context: ThemeManager.ThemeContext.TacScreen,
                styleLabel:UIBindings.Draw.StyleLabels[ThemeManager.ThemeContext.TacScreen]["TacScreen_ImageMainColor"]
            );
            weaponNameLabel = new(
                "weaponNameLabel",
                weaponNamePos,
                destination,
                FontStyles.Normal,
                Color.white,
                weaponNameFont,
                0f,
                context: ThemeManager.ThemeContext.TacScreen,
                styleLabel:UIBindings.Draw.StyleLabels[ThemeManager.ThemeContext.TacScreen]["TacScreen_TextMainColor"]
            );
            weaponNameLabel.SetText("");
            weaponAmmoLabel = new(
                "weaponAmmoLabel",
                weaponAmmoPos,
                destination,
                FontStyles.Normal,
                Color.white,
                weaponAmmoFont,
                0f
            );
            weaponAmmoLabel.SetText("");
            // Clone the weapon image and set it as a child of the systems MFD
            if (GameBindings.Player.Aircraft.Weapons.GetStationCount() != 0)
                weaponImageClone =
                    GameObject.Instantiate(GameBindings.Player.Aircraft.Weapons.GetActiveStationImage().gameObject,
                        destination);
            else
                weaponImageClone = new UIBindings.Draw.UIRectangle(
                    "empty_texture",
                    new Vector2(0, 0),
                    new Vector2(1, 1),
                    destination,
                    Color.black
                ).GetGameObject();
            var cloneImg = weaponImageClone.GetComponent<Image>();
            cloneImg.rectTransform.sizeDelta = new Vector2(
                cloneImg.rectTransform.sizeDelta.x * imageScaleFactor,
                cloneImg.rectTransform.sizeDelta.y * imageScaleFactor);
            cloneImg.rectTransform.anchoredPosition = weaponImagePos;
            //rotate the image 90 degrees clockwise
            if (rotateWeaponImage) cloneImg.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
        }

        private void MoveChicaneParts(bool back) {
            foreach ((string part, Vector3 by) in _chicaneParts) {
                Transform toMove = weaponDisplay_transform.Find(part);
                toMove.localPosition += back ? -by : by;
                toMove.localScale *= back ? 1f / 0.8f : 0.8f;
            }
        }

        // Back to the game's content, also after the player switched to it with the button.
        public void Remove() {
            ThemeManager.ThemeGroupChanged.RemoveListener(this);
            if (weaponDisplay_transform == null) return; // gone with its aircraft
            foreach (UIBindings.Draw.UIElement element in new UIBindings.Draw.UIElement[] { flareLabel, jammerLabel, MFD_systemsLine, weaponNameLabel, weaponAmmoLabel })
                element.Destroy();
            UnityEngine.Object.Destroy(weaponImageClone);
            foreach ((GameObject child, bool active) in _children)
                if (child != null) child.SetActive(active);
            foreach (Behaviour layout in _layout) layout.enabled = true;
            weaponDisplay_transform.localRotation = _rotation;
            if (_background != null) _background.enabled = true;
            if (!removeOriginalMFDContent) MoveChicaneParts(back: true); // only the Chicane keeps its content
        }

        public void ToggleChildrenActiveState() {
            if (weaponDisplay_transform == null) return;
            if (GameBindings.Player.Aircraft.GetPlatformName() == "SFB-81") {
                if (weaponDisplay_transform.localRotation.eulerAngles.z == 0) {
                    weaponDisplay_transform.localRotation = Quaternion.Euler(0, 0, -90);
                    weaponDisplay_transform.GetComponent<Image>().enabled = false;
                }
                else {
                    weaponDisplay_transform.localRotation = Quaternion.Euler(0, 0, 0);
                    weaponDisplay_transform.GetComponent<Image>().enabled = true;
                }
            }
            if (GameBindings.Player.Aircraft.GetPlatformName() == "MiG-15") {
                    weaponDisplay_transform.GetComponent<Image>().enabled = !weaponDisplay_transform.GetComponent<Image>().enabled;
            }
            
            if (GameBindings.Player.Aircraft.GetPlatformName() == "FastBomber1") {
                weaponDisplay_transform.GetComponent<Image>().enabled = !weaponDisplay_transform.GetComponent<Image>().enabled;
            }

            LayoutGroup lg = weaponDisplay_transform.GetComponent<LayoutGroup>();
            if (lg != null)
                lg.enabled = !lg.enabled;
            foreach (Transform childTransform in weaponDisplay_transform) {
                GameObject child = childTransform.gameObject;
                //Specific fix for the Medusa, ThrottleGauge1 was initially hidden
                if (child.name != "ThrottleGauge1") {
                    child.SetActive(!child.activeSelf);
                }
            }
        }

        private void WeaponDisplay_OnThemeGroupChanged() {
            colorGradient = ThemeManager.Active.ColorTheme.Gradient();
        }
    }

    // INIT AND REFRESH LOOP
    [HarmonyPatch(typeof(TacScreen), "Initialize")]
    public static class OnPlatformStart {
        static void Postfix() => Apply();
    }

    // The game sets the panel again when the map or the pause menu closes, with the cockpit view and with new settings.
    [HarmonyPatch(typeof(CombatHUD), nameof(CombatHUD.RefreshSettings))]
    public static class GamePanelPatch {
        // Runs during aircraft initialization too, so it must not throw.
        static void Postfix() {
            try { ShowGamePanel(); }
            catch (Exception ex) { Plugin.Logger.LogError($"[WD] The game's weapon panel stays as the game set it: {ex}"); }
        }
    }

    [HarmonyPatch(typeof(TacScreen), "Update")]
    public static class OnPlatformUpdate {
        static void Postfix(float ___lastUpdate) {
            if (InternalState.weaponDisplay == null || !_rate.IsDue(___lastUpdate, withFlares: true)) return;
            LogicEngine.Update();
            DisplayEngine.Update();
        }
    }
}