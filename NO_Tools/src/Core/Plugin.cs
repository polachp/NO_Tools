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
        public static ConfigEntry<bool> laserSalvoEnabled;
        public static ConfigEntry<bool> ammoConIndicatorEnabled;
        public static ConfigEntry<bool> deliveryCounterEnabled;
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
        public static ConfigEntry<bool> loadoutPreviewManualPlacement;
        public static ConfigEntry<int> loadoutPreviewPositionX;
        public static ConfigEntry<int> loadoutPreviewPositionY;
        public static ConfigEntry<bool> cockpitRwrEnabled;
        public static ConfigEntry<int> bingoFuel;
        public static ConfigEntry<bool> fuelHudEnabled;
        public static ConfigEntry<float> fuelHudOffset3D;
        public static ConfigEntry<GunCross> gunDotSightCross;
        public static ConfigEntry<int> gunDotSightSize;
        public static ConfigEntry<int> gaugeSize;
        public static ConfigEntry<NoseMark> gunDotSightNoseMark;
        public static ConfigEntry<bool> mapZoomEnabled;
        public static ConfigEntry<bool> selectionMapEnabled;
        public static ConfigEntry<bool> mapPanelsEnabled;
        public static ConfigEntry<string> mapPanelsLeft;
        public static ConfigEntry<string> mapPanelsRight;
        public static ConfigEntry<bool> hudMissilesEnabled;
        public static ConfigEntry<bool> bombArmingEnabled;
        public static ConfigEntry<bool> hudScalingRangeEnabled;
        public static ConfigEntry<bool> customCursorEnabled;
        public static ConfigEntry<bool> escMenusEnabled;
        public static ConfigEntry<bool> menuWheelEnabled;
        public static ConfigEntry<float> f1TooltipDelay;
        public static ConfigEntry<bool> missionSearchEnabled;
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
            SelectionMap.Update();
            BingoVoice.Update();
            PilotBreath.Update();
        }

        private void LateUpdate() {
            F1Input.Apply(); // first, so that nothing can keep the input blocked
            EscMenus.Remember();
            MenuWheel.Update();
            Helmet.Update();
        }

        private void Awake() {
            Instance = this;
            // Target list (Target List Controller and MFD Nav)
            targetListControllerEnabled = Config.Bind("Target List Controller",
                "Target List Controller - Enabled",
                true,
                new ConfigDescription(
                    "Turns on the target buttons below. The target camera also outlines the current target, the one the HUD and your weapons use.",
                    null,
                    InF1("Target list", "Cycle, sort and filter targets")));
            const string longPressLength = " How long a long press is: \"Button Hold Delay\" in the game's settings.";
            MFDNavRight = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Right", "Target list", "Next target / sort by distance", "Short press: the next selected target becomes the current one. Long press: sorts the targets, the nearest first. Needs \"Cycle, sort and filter targets\"." + longPressLength);
            MFDNavLeft = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Left", "Target list", "Previous target / sort by name", "Short press: the previous selected target becomes the current one. Long press: sorts the targets by name. Needs \"Cycle, sort and filter targets\"." + longPressLength);
            MFDNavEnter = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Enter", "Target list", "Keep only this target / deselect it", "Short press: keeps only the current target. Long press: deselects the current target and keeps the others. Needs \"Cycle, sort and filter targets\"." + longPressLength);
            MFDNavUp = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Up", "Target list", "Recall / save target group", "Short press: selects the saved group of targets again. Long press: saves the targets selected now as the group. Needs \"Cycle, sort and filter targets\"." + longPressLength);
            MFDNavDown = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Down", "Target list", "Keep data-linked / closest targets", "Short press: keeps only the targets whose current position your side knows. Long press: keeps the closest targets, as many as the selected weapon has rounds. Needs \"Cycle, sort and filter targets\"." + longPressLength);
            // Flares and jammer buttons (Countermeasures)
            countermeasureControlsEnabled = Config.Bind("Countermeasures",
                "Countermeasure Controls - Enabled",
                true,
                new ConfigDescription(
                    "Turns on the two buttons below. Each one selects its countermeasure and deploys it as long as you hold the button.",
                    null,
                    InF1("Flares and jammer buttons", "Hold-to-deploy buttons")));
            countermeasureControlsFlare = new RewiredInputConfig(Config, "Countermeasures", "Countermeasure Controls - Flares", "Flares and jammer buttons", "Flares button", "Deploys flares while you hold it, but not on the ground. If you hold the jammer button too, flares win. Needs \"Hold-to-deploy buttons\".");
            countermeasureControlsJammer = new RewiredInputConfig(Config, "Countermeasures", "Countermeasure Controls - Jammer", "Flares and jammer buttons", "Jammer button", "Jams while you hold it, but not on the ground. Does nothing in an aircraft without a jammer. Needs \"Hold-to-deploy buttons\".");
            // Weapon slot buttons (Advanced Slot Selection), only in the cfg: in F1 they were confused with those of the mod NO_BetterWeaponControls
            weaponSwitcherEnabled = Config.Bind("Advanced Slot Selection",
                "Advanced Slot Selection - Enabled",
                false,
                new ConfigDescription(
                    "Turns on the buttons below, which select a weapon slot directly. The slots follow the order of the loadout screen, the first one is slot 0.",
                    null,
                    new ConfigurationManagerAttributes { Browsable = false }));
            weaponSwitcher0 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 0", "Weapon slot buttons", "Slot 0 button", "Selects weapon slot 0, the first one on the loadout screen. Needs \"Advanced Slot Selection - Enabled\".", inF1: false);
            weaponSwitcher1 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 1", "Weapon slot buttons", "Slot 1 button", "Selects weapon slot 1. Does nothing if the aircraft does not have it. Needs \"Advanced Slot Selection - Enabled\".", inF1: false);
            weaponSwitcher2 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 2", "Weapon slot buttons", "Slot 2 button", "Selects weapon slot 2. Does nothing if the aircraft does not have it. Needs \"Advanced Slot Selection - Enabled\".", inF1: false);
            weaponSwitcher3 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 3", "Weapon slot buttons", "Slot 3 button", "Selects weapon slot 3. Does nothing if the aircraft does not have it. Needs \"Advanced Slot Selection - Enabled\".", inF1: false);
            weaponSwitcher4 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 4", "Weapon slot buttons", "Slot 4 button", "Selects weapon slot 4. Does nothing if the aircraft does not have it. Needs \"Advanced Slot Selection - Enabled\".", inF1: false);
            weaponSwitcher5 = new RewiredInputConfig(Config, "Advanced Slot Selection", "Advanced Slot Selection - Slot 5", "Weapon slot buttons", "Slot 5 button", "Selects weapon slot 5. Does nothing if the aircraft does not have it. Needs \"Advanced Slot Selection - Enabled\".", inF1: false);
            // Laser rockets
            laserSalvoEnabled = Config.Bind("Laser Salvo",
                "Laser Salvo - Enabled",
                true,
                new ConfigDescription(
                    "With several targets selected, laser rockets are fired only at those lased by you or an ally at that moment, and none if no target is lased. Off: one rocket at every selected target, as in the game. Turn off the mod LaserRocketFix, it changes the same thing.",
                    null,
                    InF1("Laser rockets", "Fire only at lased targets")));
            // Target camera and SA
            foreach (string part in new[] { "Controller Name", "Button Index", "Input" })
                RenameSetting(Config, "Target Camera", "Target Camera - Toggle Radar - " + part, "Target Camera", "Target Camera - Hold SA - " + part);
            targetCamHoldSa = new RewiredInputConfig(Config, "Target Camera", "Target Camera - Hold SA", "Target camera and SA", "Hold SA button", "Press it while the target camera is on: the cockpit display keeps SA (contacts, radar pings and missiles) instead of the camera. Press it again to end the hold.");
            // Target camera marks (Ammo Conservation Indicator)
            ammoConIndicatorEnabled = Config.Bind("Ammo Conservation Indicator",
                "Ammo Conservation Indicator - Enabled",
                true,
                new ConfigDescription(
                    "A green dot below the box of a target in the target camera when a weapon is already on its way to it, also one fired by somebody else.",
                    null,
                    InF1("Target camera marks", "Dot on targets already under attack")));
            deliveryCounterEnabled = Config.Bind("Delivery Counter",
                "Delivery Counter - Enabled",
                true,
                new ConfigDescription(
                    "The target camera counts your missiles (M, left) and bombs (B, right): yellow = in flight, green = hit or went off at its target, red = missed. Beside the yellow number, the seconds until the first one hits (TTG missile, TTI bomb) or its radar turns on (ACT).",
                    null,
                    InF1("Target camera marks", "Count my missiles and bombs, with time to impact")));
            // Weapon display in the cockpit (CM & Weapon Display)
            weaponDisplayEnabled = Config.Bind("CM & Weapon Display",
                "CM & Weapon Display - Enabled",
                true,
                new ConfigDescription(
                    "The cockpit display shows the selected weapon, its ammo, the flares and the jammer.",
                    null,
                    InF1("Weapon display in the cockpit", "Show weapon and countermeasures")));
            weaponDisplayVanillaUIEnabled = Config.Bind("CM & Weapon Display",
                "CM & Weapon Display - Vanilla UI - Enabled",
                false,
                new ConfigDescription(
                    "Keeps the game's weapon panel on the HUD beside the weapon display, if it is turned on in the game's own HUD settings. Off (default) hides it. Needs \"Show weapon and countermeasures\".",
                    null,
                    InF1("Weapon display in the cockpit", "Keep the weapon panel on the HUD")));
            MFDNavToggle = new RewiredInputConfig(Config, "MFD Nav", "MFD Nav - Toggle Screens", "Weapon display in the cockpit", "Switch cockpit display", "Long press: switches that part of the cockpit display between the weapon display and the game's own content. Needs \"Show weapon and countermeasures\"." + longPressLength);
            // Loadout preview
            loadoutPreviewEnabled = Config.Bind("Loadout Preview",
                "Loadout Preview - Enabled",
                true,
                new ConfigDescription(
                    "When you select another weapon, the cockpit display shows all weapon slots and their ammo for a moment. Only in aircraft with two or more slots.",
                    null,
                    InF1("Loadout preview", "Show all weapons after a weapon change")));
            TurnOffHelmetPreview(Config, loadoutPreviewEnabled);
            loadoutPreviewOnlyShowOnBoot = Config.Bind("Loadout Preview",
                "Loadout Preview - Only Show On Boot",
                false,
                new ConfigDescription(
                    "Shows all weapons once at the start of each aircraft and not after a weapon change. Turned on in flight, it shows them from the next aircraft.",
                    null,
                    InF1("Loadout preview", "Only when the aircraft starts")));
            loadoutPreviewDuration = Config.Bind("Loadout Preview",
                "Loadout Preview - Duration",
                1f,
                new ConfigDescription(
                    "How long the list of all weapons stays visible, 0.5 to 3 seconds (default 1).",
                    new AcceptableValueRange<float>(0.5f, 3f),
                    InF1("Loadout preview", "Display time (s)")));
            loadoutPreviewManualPlacement = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Manual Placement",
                false,
                new ConfigDescription(
                    "Puts the weapons at the position set below on the cockpit display. Off (default): the mod chooses the place.",
                    null,
                    InF1("Loadout preview", "Own position")));
            loadoutPreviewPositionX = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Position X",
                0,
                new ConfigDescription(
                    "Distance from the middle in pixels of a 1920x1080 picture: -960 = left, 0 (default) = middle, 960 = right. Needs \"Own position\".",
                    new AcceptableValueRange<int>(-1920 / 2, +1920 / 2),
                    InF1("Loadout preview", "Horizontal position")));
            loadoutPreviewPositionY = Config.Bind("Loadout Preview",
                "Loadout Preview - Send To HMD - Position Y",
                0,
                new ConfigDescription(
                    "Distance from the middle in pixels of a 1920x1080 picture: -540 = bottom, 0 (default) = middle, 540 = top. Needs \"Own position\".",
                    new AcceptableValueRange<int>(-(int)1080 / 2, +(int)1080 / 2),
                    InF1("Loadout preview", "Vertical position")));
            // Cockpit RWR
            cockpitRwrEnabled = Config.Bind("Cockpit RWR",
                "Cockpit RWR - Enabled",
                true,
                new ConfigDescription(
                    "A radar warning receiver with lights for gear, airbrake and afterburner on the cockpit display, in place of the engine panels. It hides the fuel text and the gear icon on the HUD.",
                    null,
                    InF1("Cockpit RWR", "Show RWR in the cockpit")));
            // Fuel on the HUD (Fuel HUD)
            fuelHudEnabled = Config.Bind("Fuel HUD",
                "Fuel HUD - Enabled",
                true,
                new ConfigDescription(
                    "Fuel in percent below the G value on the HUD, with AFT for the afterburner and ABK for the airbrake. Not shown while the RWR is on the cockpit display.",
                    null,
                    InF1("Fuel on the HUD", "Show fuel and afterburner")));
            fuelHudOffset3D = Config.Bind("Fuel HUD",
                "Fuel HUD - 3D HUD Vertical Offset",
                -5f,
                new ConfigDescription(
                    "Moves the fuel text of the 3D HUD, in units of that HUD: a lower number puts it lower below the G value (default -5). Needs \"Show fuel and afterburner\".",
                    null,
                    InF1("Fuel on the HUD", "Height in the 3D HUD")));
            RenameSetting(Config, "Cockpit RWR", "Cockpit RWR - Bingo Fuel", "Fuel HUD", "Fuel HUD - Bingo Fuel");
            bingoFuel = Config.Bind("Fuel HUD",
                "Fuel HUD - Bingo Fuel",
                25,
                new ConfigDescription(
                    "A voice says \"Bingo, Bingo\" once when the fuel falls to this percentage, in every aircraft. 0 = off, 25 = default. Works with \"Show fuel and afterburner\" off too.",
                    new AcceptableValueRange<int>(0, 100),
                    InF1("Fuel on the HUD", "Bingo fuel voice (%)")));
            // HUD: gun cross and nose mark (Gun Dot Sight)
            gunDotSightCross = BindGunCross(Config);
            gunDotSightSize = Config.Bind("Gun Dot Sight",
                "Gun Dot Sight - Size",
                100,
                new ConfigDescription(
                    "Size of the gun cross, 50 to 400 % (default 100). Works with Circle and Thin Cross in \"Gun cross\".",
                    new AcceptableValueRange<int>(50, 400),
                    InF1("HUD: gun cross and nose mark", "Gun cross size (%)")));
            gunDotSightNoseMark = Config.Bind("Gun Dot Sight",
                "Gun Dot Sight - Nose Mark",
                NoseMark.W,
                new ConfigDescription(
                    "Where the nose of the aircraft points, in the middle of the HUD. W (default) = a W as in the F/A-18, Game Default = the game's small cross.",
                    null,
                    InF1("HUD: gun cross and nose mark", "Nose mark")));
            // HUD: incoming missiles
            hudMissilesEnabled = Config.Bind("HUD Missiles",
                "HUD Missiles - Enabled",
                true,
                new ConfigDescription(
                    "Above the small map: the distance of the nearest missile in large text with its type, and up to two more below it. Off: the game's own list, MSL [ARH] 3.2km.",
                    null,
                    InF1("HUD: incoming missiles", "Large distance and type of the missile")));
            // HUD: bombs
            bombArmingEnabled = Config.Bind("Bomb Arming",
                "Bomb Arming - Enabled",
                true,
                new ConfigDescription(
                    "ToF 6.2/8.0 = seconds of fall / seconds until the bomb is armed. Red: dropped now, it would hit before it is armed and not explode. Off: the game's own ToF.",
                    null,
                    InF1("HUD: bombs", "Show when a bomb is armed")));
            // HUD: nozzle and wing angle (Gauge Size)
            gaugeSize = Config.Bind("Gauge Size",
                "Gauge Size - Nozzle And Wing Angle",
                50,
                new ConfigDescription(
                    "Size of the drawing with the angle of the nozzles or wings at the right side of the HUD, 30 to 100 %. 50 by default, 100 = as in the game. Its text shrinks less, to about 70 % at 50 %.",
                    new AcceptableValueRange<int>(30, 100),
                    InF1("HUD: nozzle and wing angle", "Nozzle and wing angle gauge size (%)")));
            // HUD: text and icon size (HUD Scaling Range)
            hudScalingRangeEnabled = Config.Bind("HUD Scaling Range",
                "HUD Scaling Range - Enabled",
                true,
                new ConfigDescription(
                    "HMD/HUD Text Scaling and Unit Icon Scaling in the game's settings go from 25 to 200 % instead of 75 to 150 %. Set the sizes there; they apply to the 3D HUD.",
                    null,
                    InF1("HUD: text and icon size", "Wider range of the game's size settings")));
            // Cockpit view (Camera)
            cameraMaxCockpitFov = Config.Bind("Camera",
                "Camera - Max Cockpit FOV",
                120,
                new ConfigDescription(
                    "How far the cockpit view zooms out: the largest field of view, 20 to 120 degrees. 120 (default) = as in the game. After raising it, zoom out to see more.",
                    new AcceptableValueRange<int>(20, 120),
                    InF1("Cockpit view", "Widest view (FOV)")));
            // Sound: helmet
            RenameSetting(Config, "Helmet", "Helmet - Engine Volume", "Helmet", "Helmet - Volume");
            helmetVolume = Config.Bind("Helmet",
                "Helmet - Volume",
                50,
                new ConfigDescription(
                    "How loud the engines and the wind of your own aircraft are in the cockpit view. 0 = silent, 50 = default, 100 = as in the game.",
                    new AcceptableValueRange<int>(0, 100),
                    InF1("Sound: helmet", "Engine and wind volume (%)")));
            helmetMuffled = Config.Bind("Helmet",
                "Helmet - Muffled",
                false,
                new ConfigDescription(
                    "Damps the high tones of the engines and the wind of your own aircraft in the cockpit view, as through a helmet. Off by default; works together with the volume.",
                    null,
                    InF1("Sound: helmet", "Muffled engines and wind")));
            // Sound: pilot breathing
            pilotBreathEnabled = Config.Bind("Pilot Breathing",
                "Pilot Breathing - Enabled",
                true,
                new ConfigDescription(
                    "You hear the pilot breathe under high G and catch their breath after it. Only in the cockpit view of your own aircraft.",
                    null,
                    InF1("Sound: pilot breathing", "Breathing under G")));
            pilotBreathVolume = Config.Bind("Pilot Breathing",
                "Pilot Breathing - Volume",
                40,
                new ConfigDescription(
                    "0 = silent, 40 = default, 100 = loudest. It also follows the interface volume of the game. Needs \"Breathing under G\".",
                    new AcceptableValueRange<int>(0, 100),
                    InF1("Sound: pilot breathing", "Volume (%)")));
            pilotBreathMinG = Config.Bind("Pilot Breathing",
                "Pilot Breathing - Min G",
                5,
                new ConfigDescription(
                    "The G on the HUD at which the breathing starts, 2 to 10 (default 5). Needs \"Breathing under G\".",
                    new AcceptableValueRange<int>(2, 10),
                    InF1("Sound: pilot breathing", "Starts at (G)")));
            // Map
            mapZoomEnabled = Config.Bind("Map Zoom",
                "Map Zoom - Enabled",
                true,
                new ConfigDescription(
                    "The full-screen map opens with the zoom you used last, until you close the game. Off: always with the zoom of the game. A change applies when the map opens next time.",
                    null,
                    InF1("Map", "Remember zoom")));
            mapPanelsEnabled = Config.Bind("Map Panels",
                "Map Panels - Enabled",
                true,
                new ConfigDescription(
                    "The panels beside the full-screen map that were open last time open with it again, also in the next mission and after a restart. A change applies when the map opens next time.",
                    null,
                    InF1("Map", "Remember open panels")));
            mapPanelsLeft = Config.Bind("Map Panels", "Map Panels - Left", MapPanels.Faction, new ConfigDescription("Last open panel on the left, saved by the mod: Faction, the label of its button, or Closed", null, new ConfigurationManagerAttributes { Browsable = false }));
            mapPanelsRight = Config.Bind("Map Panels", "Map Panels - Right", "TGT", new ConfigDescription("Last open panel on the right, saved by the mod: Faction, the label of its button, or Closed", null, new ConfigurationManagerAttributes { Browsable = false }));
            selectionMapEnabled = Config.Bind("Selection Map",
                "Selection Map - Enabled",
                true,
                new ConfigDescription(
                    "The game's own key for the map also opens it while you choose the aircraft, weapons and fuel. The same key or Esc returns to the selection, where nothing has changed. Another airbase cannot be chosen on this map.",
                    null,
                    InF1("Map", "Map in the aircraft selection")));
            // Menus and chat
            escMenusEnabled = Config.Bind("Esc Closes Menus",
                "Esc Closes Menus - Enabled",
                true,
                new ConfigDescription(
                    "Esc works as the Back, Close or Cancel button of the open menu, one step per press.",
                    null,
                    InF1("Menus and chat", "Esc goes back in menus")));
            menuWheelEnabled = Config.Bind("No Wheel Zoom In Menus",
                "No Wheel Zoom In Menus - Enabled",
                true,
                new ConfigDescription(
                    "While a menu or window with the mouse cursor is open, the mouse wheel scrolls only there and does not zoom the view behind it. The full-screen map still zooms with the wheel.",
                    null,
                    InF1("Menus and chat", "Mouse wheel in menus does not zoom the view")));
            missionSearchEnabled = Config.Bind("Mission Search",
                "Mission Search - Enabled",
                true,
                new ConfigDescription(
                    "Adds a field above the tags of the mission selection that shows only missions with the typed text in their name or description. Esc in the field clears it. A change applies when you open single player or multiplayer again.",
                    null,
                    InF1("Menus and chat", "Search field in the mission selection")));
            chatSize = Config.Bind("Chat",
                "Chat - Size",
                100,
                new ConfigDescription(
                    "Size of the window with the chat and the kill feed, 30 to 100 %. 100 (default) = as in the game.",
                    new AcceptableValueRange<int>(30, 100),
                    InF1("Menus and chat", "Message window size (%)")));
            customCursorEnabled = Config.Bind("Custom Cursor",
                "Custom Cursor - Enabled",
                true,
                new ConfigDescription(
                    "Replaces the mouse cursor with the picture assets/cursor/cursor.png in the mod folder, a thin green cross by default. A replaced picture needs a restart of the game.",
                    null,
                    InF1("Menus and chat", "Custom mouse cursor")));
            ConfigurationManagerAttributes inSeconds = InF1("Menus and chat", "Delay of descriptions in this window (s)");
            inSeconds.ShowRangeAsPercent = false; // the window would show every range from 0 to 1 so
            f1TooltipDelay = Config.Bind("F1 Tooltips",
                "F1 Tooltips - Delay",
                0.7f,
                new ConfigDescription(
                    "How long the mouse has to rest on a name in the F1 window before its description appears, 0 to 1 second. 0 = at once, 0.7 = default. For the settings of all mods.",
                    new TenthsRange(0f, 1f),
                    inSeconds));
            // Debug (Debug Mode)
            debugModeEnabled = Config.Bind("Debug Mode",
                "Debug Mode - Enabled",
                true,
                new ConfigDescription(
                    "Writes what the mod does to BepInEx/LogOutput.log, to help find errors. On by default; off is better for normal play, errors are written always.",
                    null,
                    InF1("Debug", "Detailed log")));
            // Plugin startup logic
            harmony = new Harmony("no_tools");
            Logger = base.Logger;
            // CORE PATCHES
            harmony.PatchAll(typeof(RegisterControllerPatch));
            harmony.PatchAll(typeof(ControllerInputInterceptionPatch));
            harmony.PatchAll(typeof(LoadingScreenFix)); // game bug fix, always on
            //harmony.PatchAll(typeof(TestInput));
            // CONTROL PATCHES
            // Target List Controller (always patched: the option can change in flight)
            harmony.PatchAll(typeof(TargetListControllerPlugin));
            // Countermeasure Controls (always patched: the option can change in flight)
            harmony.PatchAll(typeof(CountermeasureControlsPlugin));
            harmony.PatchAll(typeof(CountermeasureHoldToDeployPatch));
            // Weapon Switcher (always patched: the option can change in flight)
            harmony.PatchAll(typeof(WeaponSwitcherPlugin));
            // Esc Closes Menus (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(EscMenus.PausePatch));
            harmony.PatchAll(typeof(EscMenus.AircraftSelectionPatch));
            harmony.PatchAll(typeof(EscMenus.KeyBindingPatch));
            // Mission Search (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(UI.MissionSearch.FilterPatch));
            harmony.PatchAll(typeof(UI.MissionSearch.PanelPatch));
            // No game input from the F1 window (always on)
            harmony.PatchAll(typeof(F1Input.FocusPatch));
            harmony.PatchAll(typeof(F1Input.TextFieldPatch));
            harmony.PatchAll(typeof(F1Input.GameTextFieldPatch));
            harmony.PatchAll(typeof(F1Input.DirectReadsPatch));
            // Delay of the tooltips in the F1 window
            harmony.PatchAll(typeof(F1Tooltip));
            // Mouse wheel in menus
            harmony.PatchAll(typeof(MenuWheel.CameraPatch));
            // Laser Salvo (always patched: the option can change in flight)
            harmony.PatchAll(typeof(LaserSalvo));
            // COCKPIT DISPLAY PATCHES
            // Target Camera / SA hold (does nothing until its button is pressed)
            harmony.PatchAll(typeof(TargetCamRadar.InputPatch));
            harmony.PatchAll(typeof(TargetCamRadar.ResetPatch));
            harmony.PatchAll(typeof(TargetCamRadar.CamTogglePatch));
            // Delivery Counter (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(DeliveryCounter.LaunchPatch));
            harmony.PatchAll(typeof(DeliveryCounter.DetonationPatch));
            harmony.PatchAll(typeof(DeliveryCounter.ScreenPatch));
            // Weapon Display (always patched: the option can change in flight)
            harmony.PatchAll(typeof(WeaponDisplayPlugin));
            weaponDisplayEnabled.SettingChanged += (_, _) => WeaponDisplayComponent.Apply();
            weaponDisplayVanillaUIEnabled.SettingChanged += (_, _) => WeaponDisplayComponent.ShowGamePanel();
            // Loadout Preview (always patched: all its options can change in flight)
            harmony.PatchAll(typeof(LoadoutPreviewPlugin));
            Config.SettingChanged += (_, e) => {
                if (e.ChangedSetting.Definition.Section == loadoutPreviewEnabled.Definition.Section) LoadoutPreviewComponent.Apply();
            };
            // Ammo Conservation Indicator (always patched: the option can change in flight)
            harmony.PatchAll(typeof(AmmoConIndicatorPlugin));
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
            // Map Zoom (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(MapZoom.SavePatch));
            harmony.PatchAll(typeof(MapZoom.RestorePatch));
            // Map Panels (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(MapPanels.MissionStartPatch));
            harmony.PatchAll(typeof(MapPanels.RestorePatch));
            harmony.PatchAll(typeof(MapPanels.SaveLeftPatch));
            harmony.PatchAll(typeof(MapPanels.SaveRightPatch));
            // Selection Map (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(SelectionMap.MenuPatch));
            harmony.PatchAll(typeof(SelectionMap.ResumePatch));
            harmony.PatchAll(typeof(SelectionMap.EndPatch));
            harmony.PatchAll(typeof(SelectionMap.KeyPatch));
            harmony.PatchAll(typeof(SelectionMap.OpenPatch));
            harmony.PatchAll(typeof(SelectionMap.ClosePatch));
            harmony.PatchAll(typeof(SelectionMap.BlockPatch));
            harmony.PatchAll(typeof(SelectionMap.SelectPatch));
            harmony.PatchAll(typeof(SelectionMap.CameraPatch));
            // Fuel HUD (always patched: the option can change in flight)
            harmony.PatchAll(typeof(FuelHudPlugin));
            // Gun Dot Sight (always patched: the option can change in flight)
            harmony.PatchAll(typeof(GunDotSight.PreparePatch));
            harmony.PatchAll(typeof(GunDotSight.LegacyInitPatch));
            harmony.PatchAll(typeof(GunDotSight.LegacyUpdatePatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalInitPatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalUpdatePatch));
            harmony.PatchAll(typeof(GunDotSight.LegacyHidePatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalHidePatch));
            harmony.PatchAll(typeof(GunDotSight.LegacyNosePatch));
            harmony.PatchAll(typeof(GunDotSight.PhysicalNosePatch));
            gunDotSightCross.SettingChanged += (_, _) => GunDotSight.Apply();
            // HUD Missiles (always patched: the option can change in flight)
            harmony.PatchAll(typeof(HudMissiles.PhysicalPatch));
            harmony.PatchAll(typeof(HudMissiles.LegacyPatch));
            harmony.PatchAll(typeof(HudMissiles.LegacyClearPatch));
            // Bomb Arming (always patched: the option can change in flight)
            harmony.PatchAll(typeof(BombArming.PhysicalPatch));
            harmony.PatchAll(typeof(BombArming.LegacyPatch));
            // Gauge Size (100 % = as in the game)
            harmony.PatchAll(typeof(GaugeSize.InitPatch));
            gaugeSize.SettingChanged += (_, _) => GaugeSize.Apply();
            // HUD Scaling Range (always patched: the option can change while the game runs)
            harmony.PatchAll(typeof(HudScalingRange.LimitsPatch));
            harmony.PatchAll(typeof(HudScalingRange.SliderPatch));
            harmony.PatchAll(typeof(HudScalingRange.KeepSavedPatch));
            hudScalingRangeEnabled.SettingChanged += (_, _) => HudScalingRange.Apply();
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


        static int _order;

        // The section and the name of a setting in the F1 window; the cfg keeps its own section and key, so saved values stay.
        // The window lists the sections and the settings in the order in which they are bound.
        internal static ConfigurationManagerAttributes InF1(string category, string name) => new() { Category = category, DispName = name, Order = --_order };

        // Saved values that no setting has asked for yet.
        static Dictionary<ConfigDefinition, string> SavedValues(ConfigFile config) =>
            (Dictionary<ConfigDefinition, string>)AccessTools.Property(typeof(ConfigFile), "OrphanedEntries").GetValue(config);

        // Moves the saved value of a renamed setting to its new name. Call it before the new name is bound.
        static void RenameSetting(ConfigFile config, string oldSection, string oldKey, string section, string key) {
            Dictionary<ConfigDefinition, string> saved = SavedValues(config);
            if (saved.Remove(new ConfigDefinition(oldSection, oldKey), out string value))
                saved.TryAdd(new ConfigDefinition(section, key), value);
        }

        // The preview on the helmet sight moved to the mod NO_BetterWeaponControls. Who had it there must not get it on the cockpit display.
        // The old value is removed, so the preview can be turned on again.
        static void TurnOffHelmetPreview(ConfigFile config, ConfigEntry<bool> enabled) {
            if (SavedValues(config).Remove(new ConfigDefinition("Loadout Preview", "Loadout Preview - Send To HMD"), out string value)
                && bool.TryParse(value, out bool onHelmet) && onHelmet) enabled.Value = false;
            config.Save();
        }

        // Binds the gun cross option and takes over the two switches it replaced (Hidden wins, otherwise Enabled decides).
        static ConfigEntry<GunCross> BindGunCross(ConfigFile config) {
            const string section = "Gun Dot Sight";
            ConfigEntry<GunCross> cross = config.Bind(section,
                "Gun Dot Sight - Cross",
                GunCross.Circle,
                new ConfigDescription(
                    "Where the gun points. Circle (default) = a circle with a dot and four ticks, Thin Cross = a thin cross, Game Default = the game's own cross, Hidden = no cross.",
                    null,
                    InF1("HUD: gun cross and nose mark", "Gun cross")));
            ConfigEntry<bool> oldEnabled = config.Bind(section, "Gun Dot Sight - Enabled", true, "");
            ConfigEntry<bool> oldHidden = config.Bind(section, "Gun Dot Sight - Hidden", false, "");
            // The next two settings take their places in the order of the F1 window, so they must be of the same section.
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
