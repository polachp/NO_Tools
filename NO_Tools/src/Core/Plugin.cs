using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Rewired;
using NO_Tactitools.Controls;
using NO_Tactitools.UI.MFD;
using NO_Tactitools.UI.HUD;
using BepInEx.Bootstrap;

namespace NO_Tactitools.Core {
    [BepInPlugin("NO_TOOLS", "NO_TOOLS", MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(EscMenus.ConfigurationManagerGuid, BepInDependency.DependencyFlags.SoftDependency)] // F1Input patches it
    public class Plugin : BaseUnityPlugin {
        public static Harmony harmony;
        public static RewiredInputConfig MFDNavEnter;
        public static RewiredInputConfig MFDNavUp;
        public static RewiredInputConfig MFDNavDown;
        public static RewiredInputConfig MFDNavLeft;
        public static RewiredInputConfig MFDNavRight;
        public static RewiredInputConfig MFDNavToggle;
        public static ConfigEntry<bool> targetListControllerEnabled;
        public static ConfigEntry<bool> countermeasureControlsEnabled;
        public static RewiredInputConfig countermeasureControlsFlare;
        public static RewiredInputConfig countermeasureControlsJammer;
        public static ConfigEntry<bool> weaponSwitcherEnabled;
        public static ConfigEntry<bool> ammoConIndicatorEnabled;
        public static RewiredInputConfig targetCamHoldSa;
        public static RewiredInputConfig weaponSwitcher0;
        public static RewiredInputConfig weaponSwitcher1;
        public static RewiredInputConfig weaponSwitcher2;
        public static RewiredInputConfig weaponSwitcher3;
        public static RewiredInputConfig weaponSwitcher4;
        public static RewiredInputConfig weaponSwitcher5;
        public static ConfigEntry<bool> weaponDisplayEnabled;
        public static ConfigEntry<bool> weaponDisplayVanillaUIEnabled;
        public static ConfigEntry<int> cameraMaxCockpitFov;
        public static ConfigEntry<int> chatSize;
        public static ConfigEntry<bool> loadoutPreviewEnabled;
        public static ConfigEntry<bool> loadoutPreviewOnlyShowOnBoot;
        public static ConfigEntry<float> loadoutPreviewDuration;
        public static ConfigEntry<bool> loadoutPreviewSendToHMD;
        public static ConfigEntry<bool> loadoutPreviewHMDShowBorders;
        public static ConfigEntry<bool> loadoutPreviewManualPlacement;
        public static ConfigEntry<int> loadoutPreviewPositionX;
        public static ConfigEntry<int> loadoutPreviewPositionY;
        public static ConfigEntry<float> loadoutPreviewBackgroundTransparency;
        public static ConfigEntry<float> loadoutPreviewTextAndBorderTransparency;
        public static ConfigEntry<bool> cockpitRwrEnabled;
        public static ConfigEntry<int> bingoFuel;
        public static ConfigEntry<bool> fuelHudEnabled;
        public static ConfigEntry<float> fuelHudOffset3D;
        public static ConfigEntry<GunCross> gunDotSightCross;
        public static ConfigEntry<int> gunDotSightSize;
        public static ConfigEntry<NoseMark> gunDotSightNoseMark;
        public static ConfigEntry<bool> mapZoomEnabled;
        public static ConfigEntry<bool> mapPanelsEnabled;
        public static ConfigEntry<string> mapPanelsLeft;
        public static ConfigEntry<string> mapPanelsRight;
        public static ConfigEntry<bool> hudScalingRangeEnabled;
        public static ConfigEntry<bool> customCursorEnabled;
        public static ConfigEntry<bool> escMenusEnabled;
        public static ConfigEntry<bool> pilotBreathEnabled;
        public static ConfigEntry<int> pilotBreathVolume;
        public static ConfigEntry<int> pilotBreathMinG;
        public static ConfigEntry<int> helmetVolume;
        public static ConfigEntry<bool> helmetMuffled;
        public static ConfigEntry<bool> debugModeEnabled;
        internal static new ManualLogSource Logger;
        public static Plugin Instance;

        private void Update() {
            RewiredConfigManager.Update();
            EscMenus.Handle();
            BingoVoice.Update();
            PilotBreath.Update();
        }

        private void LateUpdate() {
            F1Input.Apply(); // first, so that nothing can keep the input blocked
            EscMenus.Remember();
            Helmet.Update();
        }

        private void Awake() {
            Instance = this;
            // MFD Nav
            MFDNavEnter = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Enter", "Target List: short press = keep ONLY current target, long press = deselect current target", 0);
            MFDNavUp = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Up", "Target List: short press = recall saved target group, long press = save target group", -1);
            MFDNavDown = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Down", "Target List: short press = keep only data-linked targets, long press = keep closest targets based on available ammo count", -2);
            MFDNavLeft = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Left", "Target List: short press = make the previous target the current one, long press = sort targets by name", -3);
            MFDNavRight = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Right", "Target List: short press = make the next target the current one, long press = sort targets by distance", -4);
            MFDNavToggle = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Toggle Screens", "CM & Weapon Display: long press = toggle between the mod display and the original MFD content", 1);

            // Target Recall settings
            targetListControllerEnabled = Config.Bind("Target List Controller", //Category
                "Target List Controller - Enabled", // Setting name
                true, // Default value
                new ConfigDescription(
                    "Enable or disable the Target Recall feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    })); // Description of the setting
            // Countermeasure Controls settings
            countermeasureControlsEnabled = Config.Bind("Countermeasures",
                "Countermeasure Controls - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the Countermeasure Controls feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 4
                    }));
            countermeasureControlsFlare = new RewiredInputConfig(Config, "Countermeasures", "Countermeasure Controls - Flares", "Input you want to assign for selecting Flares", 2);
            countermeasureControlsJammer = new RewiredInputConfig(Config, "Countermeasures", "Countermeasure Controls - Jammer", "Input you want to assign for selecting Jammer", 0);
            // Weapon Switcher settings
            weaponSwitcherEnabled = Config.Bind("Advanced Slot Selection",
                "Advanced Slot Selection - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the Advanced Slot Selection feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 7
                    }));
            weaponSwitcher0 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 0", "Input for slot 0 (Long press to toggle Turret Auto Control)", 5);
            weaponSwitcher1 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 1", "Input for slot 1", 4);
            weaponSwitcher2 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 2", "Input for slot 2", 3);
            weaponSwitcher3 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 3", "Input for slot 3", 2);
            weaponSwitcher4 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 4", "Input for slot 4", 1);
            weaponSwitcher5 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 5", "Input for slot 5", 0);
            // Ammo Conservation Indicator settings
            ammoConIndicatorEnabled = Config.Bind("Ammo Conservation Indicator",
                "Ammo Conservation Indicator - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the Ammo Conservation Indicator feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Target Camera settings
            foreach (string part in new[] { "Controller Name", "Button Index", "Input" })
                RenameSetting(Config, "Target Camera", "Target Camera - Toggle Radar - " + part, "Target Camera", "Target Camera - Hold SA - " + part);
            targetCamHoldSa = new RewiredInputConfig(Config, "Target Camera", "Target Camera - Hold SA", "Hold the SA picture (contacts, radar pings, missiles) on the cockpit display instead of the target camera; press again to end the hold", 0);
            // Weapon Display settings
            weaponDisplayEnabled = Config.Bind("CM & Weapon Display",
                "CM & Weapon Display - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the CM & Weapon Display feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 3
                    }));
            weaponDisplayVanillaUIEnabled = Config.Bind("CM & Weapon Display",
                "CM & Weapon Display - Vanilla UI - Enabled",
                false,
                new ConfigDescription(
                    "Enable or disable the vanilla weapon display UI when using the weapon display feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    }));
            // Camera settings
            cameraMaxCockpitFov = Config.Bind("Camera",
                "Camera - Max Cockpit FOV",
                120,
                new ConfigDescription(
                    "How far the cockpit view zooms out: the largest field of view in degrees (120 = game default). Applies immediately.",
                    new AcceptableValueRange<int>(20, 120),
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Chat settings
            chatSize = Config.Bind("Chat",
                "Chat - Size",
                100,
                new ConfigDescription(
                    "Size of the message window (chat, kill feed, background and chat input) in percent (100 = game default). Applies immediately.",
                    new AcceptableValueRange<int>(30, 100),
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Loadout Preview settings
            loadoutPreviewEnabled = Config.Bind("Loadout Preview",
                "Loadout Preview - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the Loadout Preview feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 3
                    }));
            loadoutPreviewOnlyShowOnBoot = Config.Bind("Loadout Preview",
                "Loadout Preview - Only Show On Boot",
                false,
                new ConfigDescription(
                    "If enabled, the loadout preview will only be shown on aircraft startup.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            loadoutPreviewDuration = Config.Bind("Loadout Preview",
                "Loadout Preview - Duration",
                1f,
                new ConfigDescription(
                    "Duration (in seconds) for which the loadout preview is displayed.",
                    new AcceptableValueRange<float>(0.5f, 3f),
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            loadoutPreviewSendToHMD = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD",
                false,
                new ConfigDescription(
                    "If enabled, the loadout preview will also be sent to the HMD display.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    }));
            loadoutPreviewHMDShowBorders = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Show Borders",
                true,
                new ConfigDescription(
                    "If enabled, shows the borders for the loadout preview when sent to the HMD.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            loadoutPreviewManualPlacement = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Manual Placement",
                false,
                new ConfigDescription(
                    "If enabled, allows manual placement of the loadout preview on the MFD.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = -1
                    }));
            loadoutPreviewPositionX = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Position X",
                0,
                new ConfigDescription(
                    "X position offset for the loadout preview when manual placement is enabled.",
                    new AcceptableValueRange<int>(-1920 / 2, +1920 / 2),
                    new ConfigurationManagerAttributes {
                        Order = -2
                    }));
            loadoutPreviewPositionY = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Position Y",
                0,
                new ConfigDescription(
                    "Y position offset for the loadout preview when manual placement is enabled.",
                    new AcceptableValueRange<int>(-(int)1080 / 2, +(int)1080 / 2),
                    new ConfigurationManagerAttributes {
                        Order = -3
                    }));
            loadoutPreviewBackgroundTransparency = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Background Transparency",
                0.6f,
                new ConfigDescription(
                    "Transparency level for the Loadout Preview display's background when sent to the HMD (0 = transparent, 0.8 = vanilla opaque).",
                    new AcceptableValueRange<float>(0.0f, 0.8f),
                    new ConfigurationManagerAttributes {
                        Order = -4
                    }));
            loadoutPreviewTextAndBorderTransparency = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Text and Border Transparency",
                0.8f,
                new ConfigDescription(
                    "Transparency level for the Loadout Preview text and border when sent to the HMD (0 = transparent, 0.8 = vanilla opaque).",
                    new AcceptableValueRange<float>(0.0f, 0.8f),
                    new ConfigurationManagerAttributes {
                        Order = -5
                    }));
            // Cockpit RWR settings
            cockpitRwrEnabled = Config.Bind("Cockpit RWR",
                "Cockpit RWR - Enabled",
                true,
                new ConfigDescription(
                    "Radar warning receiver on the cockpit display in place of the engine panels; the fuel text and the gear icon on the HUD are hidden in aircraft with this page. Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Fuel HUD settings
            fuelHudEnabled = Config.Bind("Fuel HUD",
                "Fuel HUD - Enabled",
                true,
                new ConfigDescription(
                    "Show FUEL % and AFT/ABK under the G readout (legacy and 3D HUD). Requires restart.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            fuelHudOffset3D = Config.Bind("Fuel HUD",
                "Fuel HUD - 3D HUD Vertical Offset",
                -5f,
                new ConfigDescription(
                    "Vertical offset of the FUEL text under the G value in the 3D HUD (negative = lower). Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            RenameSetting(Config, "Cockpit RWR", "Cockpit RWR - Bingo Fuel", "Fuel HUD", "Fuel HUD - Bingo Fuel");
            bingoFuel = Config.Bind("Fuel HUD",
                "Fuel HUD - Bingo Fuel",
                25,
                new ConfigDescription(
                    "Fuel in percent at which a voice says \"Bingo, Bingo\" once, in every aircraft (0 = off). Works with Fuel HUD - Enabled off too. Applies immediately.",
                    new AcceptableValueRange<int>(0, 100),
                    new ConfigurationManagerAttributes {
                        Order = -1
                    }));
            // Pilot Breathing settings
            pilotBreathEnabled = Config.Bind("Pilot Breathing",
                "Pilot Breathing - Enabled",
                true,
                new ConfigDescription(
                    "The pilot is heard breathing under high G in the cockpit view, and catching their breath after it. Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    }));
            pilotBreathVolume = Config.Bind("Pilot Breathing",
                "Pilot Breathing - Volume",
                40,
                new ConfigDescription(
                    "Volume of the breathing in percent. Applies immediately, also to a breath that is playing.",
                    new AcceptableValueRange<int>(0, 100),
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            pilotBreathMinG = Config.Bind("Pilot Breathing",
                "Pilot Breathing - Min G",
                5,
                new ConfigDescription(
                    "The G, as shown on the HUD, at which the breathing starts. Applies immediately.",
                    new AcceptableValueRange<int>(2, 10),
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Helmet settings
            RenameSetting(Config, "Helmet", "Helmet - Engine Volume", "Helmet", "Helmet - Volume");
            helmetVolume = Config.Bind("Helmet",
                "Helmet - Volume",
                50,
                new ConfigDescription(
                    "Volume of the engines and the airflow of your own aircraft in the cockpit view in percent, 100 = game default. Applies immediately.",
                    new AcceptableValueRange<int>(0, 100),
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            helmetMuffled = Config.Bind("Helmet",
                "Helmet - Muffled",
                false,
                new ConfigDescription(
                    "Also damps the high tones of the engines and the airflow in the cockpit view, as through a helmet. Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Gun Dot Sight settings
            gunDotSightCross = BindGunCross(Config);
            gunDotSightSize = Config.Bind("Gun Dot Sight",
                "Gun Dot Sight - Size",
                100,
                new ConfigDescription(
                    "Size of the circle and the thin cross in percent (legacy and 3D HUD). Applies immediately.",
                    new AcceptableValueRange<int>(50, 400),
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            gunDotSightNoseMark = Config.Bind("Gun Dot Sight",
                "Gun Dot Sight - Nose Mark",
                NoseMark.W,
                new ConfigDescription(
                    "Mark of the aircraft's nose in the middle of the HUD. W = a W like the waterline symbol of the F/A-18, Game Default = the game's small cross. Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Map Zoom settings
            mapZoomEnabled = Config.Bind("Map Zoom",
                "Map Zoom - Enabled",
                true,
                new ConfigDescription(
                    "Open the full-screen map with the last used zoom instead of the default one. Requires restart.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Map Panels settings
            mapPanelsEnabled = Config.Bind("Map Panels",
                "Map Panels - Enabled",
                true,
                new ConfigDescription(
                    "Open the panels beside the full-screen map that were open last time, also after a restart of the game. Requires restart.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            mapPanelsLeft = Config.Bind("Map Panels", "Map Panels - Left", MapPanels.Faction, new ConfigDescription("Last open panel on the left, saved by the mod: Faction, the label of its button, or Closed", null, new ConfigurationManagerAttributes { Browsable = false }));
            mapPanelsRight = Config.Bind("Map Panels", "Map Panels - Right", "TGT", new ConfigDescription("Last open panel on the right, saved by the mod: Faction, the label of its button, or Closed", null, new ConfigurationManagerAttributes { Browsable = false }));
            // HUD Scaling Range settings
            hudScalingRangeEnabled = Config.Bind("HUD Scaling Range",
                "HUD Scaling Range - Enabled",
                true,
                new ConfigDescription(
                    "Widen the game settings HMD/HUD Text Scaling and Unit Icon Scaling from 75-150 % to 25-200 %. Requires restart.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Custom Cursor settings
            customCursorEnabled = Config.Bind("Custom Cursor",
                "Custom Cursor - Enabled",
                true,
                new ConfigDescription(
                    "Replace the mouse cursor with assets/cursor/cursor.png from the mod folder (by default a thin green 19x19 cross with a faint black outline, hotspot = image center). Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Esc Closes Menus settings
            escMenusEnabled = Config.Bind("Esc Closes Menus",
                "Esc Closes Menus - Enabled",
                true,
                new ConfigDescription(
                    "Esc does the same as the Back, Close or Cancel button of the menu on top, one step per press. Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Debug Mode settings
            debugModeEnabled = Config.Bind("Debug Mode",
                "Debug Mode - Enabled",
                true,
                "Enable or disable the debug mode for logging");
            // Plugin startup logic
            harmony = new Harmony("no_tools");
            Logger = base.Logger;
            // CORE PATCHES
            harmony.PatchAll(typeof(RegisterControllerPatch));
            harmony.PatchAll(typeof(ControllerInputInterceptionPatch));
            harmony.PatchAll(typeof(LoadingScreenFix)); // game bug fix, always on
            //harmony.PatchAll(typeof(TestInput));
            // CONTROL PATCHES
            // Patch Target List Controller
            if (targetListControllerEnabled.Value) {
                Log($"Target Recall is enabled, patching...");
                harmony.PatchAll(typeof(TargetListControllerPlugin));
            }
            // Patch Countermeasure Controls
            if (countermeasureControlsEnabled.Value) {
                Log($"Countermeasure Controls is enabled, patching...");
                harmony.PatchAll(typeof(CountermeasureControlsPlugin));
                harmony.PatchAll(typeof(CountermeasureHoldToDeployPatch));
            }
            // Patch Weapon Switcher
            if (weaponSwitcherEnabled.Value) {
                Log($"Weapon Switcher is enabled, patching...");
                harmony.PatchAll(typeof(WeaponSwitcherPlugin));
            }
            // Esc Closes Menus (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(EscMenus.PausePatch));
            harmony.PatchAll(typeof(EscMenus.AircraftSelectionPatch));
            harmony.PatchAll(typeof(EscMenus.KeyBindingPatch));
            // No game input from the F1 window (always on)
            harmony.PatchAll(typeof(F1Input.FocusPatch));
            harmony.PatchAll(typeof(F1Input.TextFieldPatch));
            harmony.PatchAll(typeof(F1Input.GameTextFieldPatch));
            harmony.PatchAll(typeof(F1Input.DirectReadsPatch));
            // COCKPIT DISPLAY PATCHES
            // Target Camera / SA hold (does nothing until its button is pressed)
            harmony.PatchAll(typeof(TargetCamRadar.InputPatch));
            harmony.PatchAll(typeof(TargetCamRadar.ResetPatch));
            harmony.PatchAll(typeof(TargetCamRadar.CamTogglePatch));
            // Patch Weapon Display
            if (weaponDisplayEnabled.Value) {
                Log($"Weapon Display is enabled, patching...");
                harmony.PatchAll(typeof(WeaponDisplayPlugin));
            }
            // Patch Loadout Preview
            if (loadoutPreviewEnabled.Value) {
                Log($"Loadout Preview is enabled, patching...");
                harmony.PatchAll(typeof(LoadoutPreviewPlugin));
            }
            // Patch Ammo Conservation Indicator
            if (ammoConIndicatorEnabled.Value) {
                Log("Ammo Conservation Indicator is enabled, patching...");
                harmony.PatchAll(typeof(AmmoConIndicatorPlugin));
            }
            // Cockpit RWR (always patched: the option can change in flight)
            harmony.PatchAll(typeof(CockpitRwr.InitPatch));
            harmony.PatchAll(typeof(CockpitRwr.UpdatePatch));
            harmony.PatchAll(typeof(CockpitRwr.RadarWarningPatch));
            harmony.PatchAll(typeof(CockpitRwr.GearIconPatch));
            harmony.PatchAll(typeof(CockpitRwr.PhysicalGearIconPatch));
            // Cockpit max FOV (120 = game default)
            harmony.PatchAll(typeof(CockpitMaxFov));
            // Helmet (always patched: the options can change in flight)
            harmony.PatchAll(typeof(Helmet.VolumePatch));
            harmony.PatchAll(typeof(Helmet.StartupPatch));
            // HMD DISPLAY PATCHES
            // Chat Size (100 % = game default)
            harmony.PatchAll(typeof(ChatSize));
            chatSize.SettingChanged += (_, _) => ChatSize.Apply();
            // HUD DISPLAY PATCHES
            // MAP DISPLAY PATCHES
            // Patch Map Zoom
            if (mapZoomEnabled.Value) {
                Log($"Map Zoom is enabled, patching...");
                harmony.PatchAll(typeof(MapZoom.SavePatch));
                harmony.PatchAll(typeof(MapZoom.RestorePatch));
            }
            // Patch Map Panels
            if (mapPanelsEnabled.Value) {
                Log($"Map Panels is enabled, patching...");
                harmony.PatchAll(typeof(MapPanels.MissionStartPatch));
                harmony.PatchAll(typeof(MapPanels.RestorePatch));
                harmony.PatchAll(typeof(MapPanels.SaveLeftPatch));
                harmony.PatchAll(typeof(MapPanels.SaveRightPatch));
            }
            // Patch Fuel HUD
            if (fuelHudEnabled.Value) {
                Log($"Fuel HUD is enabled, patching...");
                harmony.PatchAll(typeof(FuelHudPlugin));
            }
            // Gun Dot Sight (always patched: the option can change in flight)
            harmony.PatchAll(typeof(GunDotSight.LegacyInitPatch));
            harmony.PatchAll(typeof(GunDotSight.LegacyUpdatePatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalInitPatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalUpdatePatch));
            harmony.PatchAll(typeof(GunDotSight.LegacyHidePatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalHidePatch));
            harmony.PatchAll(typeof(GunDotSight.LegacyNosePatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalNosePatch));
            gunDotSightCross.SettingChanged += (_, _) => GunDotSight.Apply();
            // Patch HUD Scaling Range
            if (hudScalingRangeEnabled.Value) {
                Log($"HUD Scaling Range is enabled, patching...");
                harmony.PatchAll(typeof(HudScalingRange.LimitsPatch));
                harmony.PatchAll(typeof(HudScalingRange.SliderPatch));
            }
            // Custom Cursor (no patch: sets the hardware cursor once)
            NO_Tactitools.UI.CustomCursor.Apply();
            customCursorEnabled.SettingChanged += (_, _) => NO_Tactitools.UI.CustomCursor.Apply();
            //Finished patching
            //Load audio assets
            Log("Loading audio assets...");
            UIBindings.Sound.LoadAllSounds();
            // Load all style labels
            UIBindings.Draw.LoadAllStyleLabels();
            // Log completion
            Log("NO Tactitools loaded successfully !");
        }


        // Moves the saved value of a renamed setting to its new name. Call it before the new name is bound.
        static void RenameSetting(ConfigFile config, string oldSection, string oldKey, string section, string key) {
            // Saved values that no setting has asked for yet.
            var saved = (Dictionary<ConfigDefinition, string>)AccessTools.Property(typeof(ConfigFile), "OrphanedEntries").GetValue(config);
            if (saved.Remove(new ConfigDefinition(oldSection, oldKey), out string value))
                saved.TryAdd(new ConfigDefinition(section, key), value);
        }

        // Binds the gun cross option and takes over the two switches it replaced (Hidden wins, otherwise Enabled decides).
        static ConfigEntry<GunCross> BindGunCross(ConfigFile config) {
            const string section = "Gun Dot Sight";
            ConfigEntry<GunCross> cross = config.Bind(section,
                "Gun Dot Sight - Cross",
                GunCross.Circle,
                new ConfigDescription(
                    "Gun boresight cross in the legacy and 3D HUD. Game Default = the game's own cross, Circle = a circle with a dot in the middle and four ticks, Thin Cross = a thin solid cross in the primary HUD color, Hidden = no cross. Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    }));
            ConfigEntry<bool> oldEnabled = config.Bind(section, "Gun Dot Sight - Enabled", true, "");
            ConfigEntry<bool> oldHidden = config.Bind(section, "Gun Dot Sight - Hidden", false, "");
            config.Remove(oldEnabled.Definition);
            config.Remove(oldHidden.Definition);
            // Without the old keys both have their defaults, so the saved option stays as it is.
            if (oldHidden.Value) cross.Value = GunCross.Hidden;
            else if (!oldEnabled.Value) cross.Value = GunCross.GameDefault;
            config.Save();
            return cross;
        }

        public static void Log(string message) {
            if (debugModeEnabled.Value) {
                TimeSpan timeSpan = TimeSpan.FromSeconds(Time.realtimeSinceStartup);
                string formattedTime = string.Format("{0:D2}:{1:D2}:{2:D2}", timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds);
                Logger.LogInfo("[" + formattedTime + "] " + message);
            }
        }
    }
}
