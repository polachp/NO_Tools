using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Rewired;
using NO_Tactitools.Controls;
using NO_Tactitools.UI.HMD;
using NO_Tactitools.UI.MFD;
using NO_Tactitools.UI.HUD;
using BepInEx.Bootstrap;

namespace NO_Tactitools.Core {
    [BepInPlugin("NO_TOOLS", "NO_TOOLS", MyPluginInfo.PLUGIN_VERSION)]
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
        public static RewiredInputConfig weaponSwitcher0;
        public static RewiredInputConfig weaponSwitcher1;
        public static RewiredInputConfig weaponSwitcher2;
        public static RewiredInputConfig weaponSwitcher3;
        public static RewiredInputConfig weaponSwitcher4;
        public static RewiredInputConfig weaponSwitcher5;
        public static ConfigEntry<bool> weaponDisplayEnabled;
        public static ConfigEntry<bool> weaponDisplayVanillaUIEnabled;
        public static ConfigEntry<bool> unitDistanceEnabled;
        public static ConfigEntry<int> unitDistanceThreshold;
        public static ConfigEntry<bool> unitDistanceSoundEnabled;
        public static ConfigEntry<int> chatSize;
        public static ConfigEntry<bool> deliveryCheckerEnabled;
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
        public static ConfigEntry<bool> cameraTweaksEnabled;
        public static ConfigEntry<int> resetCockpitFOVSpeed;
        public static RewiredInputConfig resetCockpitFOV;
        public static RewiredInputConfig lookAtNearestAirbase;
        public static ConfigEntry<bool> fuelHudEnabled;
        public static ConfigEntry<float> fuelHudOffset3D;
        public static ConfigEntry<bool> gunDotSightEnabled;
        public static ConfigEntry<int> gunDotSightSize;
        public static ConfigEntry<bool> gunDotSightHidden;
        public static ConfigEntry<bool> mapZoomEnabled;
        public static ConfigEntry<bool> hudScalingRangeEnabled;
        public static ConfigEntry<bool> customCursorEnabled;
        public static ConfigEntry<bool> debugModeEnabled;
        internal static new ManualLogSource Logger;
        public static Plugin Instance;

        private void Update() {
            RewiredConfigManager.Update();
        }

        private void Awake() {
            Instance = this;
            // MFD Nav
            MFDNavEnter = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Enter", "Target List: short press = keep ONLY current target, long press = deselect current target", 0);
            MFDNavUp = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Up", "Target List: short press = recall saved target group, long press = save target group", -1);
            MFDNavDown = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Down", "Target List: short press = keep only data-linked targets, long press = keep closest targets based on available ammo count", -2);
            MFDNavLeft = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Left", "Target List: short press = previous target, long press = sort targets by name", -3);
            MFDNavRight = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Right", "Target List: short press = next target, long press = sort targets by distance", -4);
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
            // Unit Distance settings
            unitDistanceEnabled = Config.Bind("Unit Marker Distance Indicator",
                "Unit Marker Distance Indicator - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the Unit Marker Distance Indicator feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    }));
            unitDistanceThreshold = Config.Bind("Unit Marker Distance Indicator",
                "Unit Marker Distance Indicator - Threshold",
                10,
                new ConfigDescription(
                    "Distance threshold in kilometers for the Unit Marker Distance Indicator to change the marker's orientation.",
                    new AcceptableValueRange<int>(5, 50),
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            unitDistanceSoundEnabled = Config.Bind("Unit Marker Distance Indicator",
                "Unit Marker Distance Sound - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the sound notification indicating that an enemy unit has crossed the distance threshold.",
                    null,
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
            // Delivery Checker settings
            deliveryCheckerEnabled = Config.Bind("Delivery Checker",
                "Delivery Checker - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the Delivery Checker feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            // Camera Tweaks settings
            cameraTweaksEnabled = Config.Bind("Camera Tweaks",
                "Camera Tweaks - Enabled",
                true,
                new ConfigDescription(
                    "Enable or disable the Reset Cockpit FOV feature.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    }));
            resetCockpitFOVSpeed = Config.Bind("Camera Tweaks",
                "Camera Tweaks - Reset Cockpit FOV - Speed",
                150,
                new ConfigDescription(
                    "Speed at which the FOV resets (50 - 300).",
                    new AcceptableValueRange<int>(50, 300),
                    new ConfigurationManagerAttributes {
                        Order = 1
                    }));
            resetCockpitFOV = new RewiredInputConfig(Config, "Camera Tweaks", "Camera Tweaks - Reset Cockpit FOV", "Input you want to assign for Resetting Cockpit FOV", 0);
            lookAtNearestAirbase = new RewiredInputConfig(Config, "Camera Tweaks", "Camera Tweaks - Look At Nearest Airbase", "Input for pointing the camera at the nearest Airbase.", 0);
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
            // Gun Dot Sight settings
            gunDotSightEnabled = Config.Bind("Gun Dot Sight",
                "Gun Dot Sight - Enabled",
                true,
                new ConfigDescription(
                    "Replace the gun boresight cross with a thin solid cross in the primary HUD color (legacy and 3D HUD). Requires restart.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 2
                    }));
            gunDotSightSize = Config.Bind("Gun Dot Sight",
                "Gun Dot Sight - Size",
                100,
                new ConfigDescription(
                    "Size of the cross in percent (legacy and 3D HUD). Applies immediately.",
                    new AcceptableValueRange<int>(50, 400),
                    new ConfigurationManagerAttributes {
                        Order = 0
                    }));
            gunDotSightHidden = Config.Bind("Gun Dot Sight",
                "Gun Dot Sight - Hidden",
                false,
                new ConfigDescription(
                    "Hide the gun boresight cross completely (legacy and 3D HUD), both the game's and the NO_TOOLS one. Works even when Gun Dot Sight - Enabled is off. Applies immediately.",
                    null,
                    new ConfigurationManagerAttributes {
                        Order = 1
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
            // COCKPIT DISPLAY PATCHES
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
            // Patch Delivery Checker
            if (deliveryCheckerEnabled.Value) {
                Log($"Delivery Checker is enabled, patching...");
                harmony.PatchAll(typeof(DeliveryCheckerPlugin));
            }
            // Patch Ammo Conservation Indicator
            if (ammoConIndicatorEnabled.Value) {
                Log("Ammo Conservation Indicator is enabled, patching...");
                harmony.PatchAll(typeof(AmmoConIndicatorPlugin));
            }
            // HMD DISPLAY PATCHES
            // Patch Unit Distance
            if (unitDistanceEnabled.Value) {
                Log($"Unit Marker Distance Indicator is enabled, patching...");
                harmony.PatchAll(typeof(UnitDistancePlugin));
            }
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
            // Patch Fuel HUD
            if (fuelHudEnabled.Value) {
                Log($"Fuel HUD is enabled, patching...");
                harmony.PatchAll(typeof(FuelHudPlugin));
            }
            // Patch Gun Dot Sight
            if (gunDotSightEnabled.Value) {
                Log($"Gun Dot Sight is enabled, patching...");
                harmony.PatchAll(typeof(GunDotSight.LegacyInitPatch));
                harmony.PatchAll(typeof(GunDotSight.LegacyUpdatePatch));
                harmony.PatchAll(typeof(GunDotSight.PhysicalInitPatch));
                harmony.PatchAll(typeof(GunDotSight.PhysicalUpdatePatch));
            }
            harmony.PatchAll(typeof(GunDotSight.LegacyHidePatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalHidePatch));
            // Patch HUD Scaling Range
            if (hudScalingRangeEnabled.Value) {
                Log($"HUD Scaling Range is enabled, patching...");
                harmony.PatchAll(typeof(HudScalingRange.LimitsPatch));
                harmony.PatchAll(typeof(HudScalingRange.SliderPatch));
            }
            // CAMERA TWEAKS PATCHES
            // Patch Camera Tweaks
            if (cameraTweaksEnabled.Value) {
                Log($"Camera Tweaks is enabled, patching...");
                harmony.PatchAll(typeof(CameraTweaksPlugin));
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


        public static void Log(string message) {
            if (debugModeEnabled.Value) {
                TimeSpan timeSpan = TimeSpan.FromSeconds(Time.realtimeSinceStartup);
                string formattedTime = string.Format("{0:D2}:{1:D2}:{2:D2}", timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds);
                Logger.LogInfo("[" + formattedTime + "] " + message);
            }
        }
    }
}
