using HarmonyLib;
using System.Collections.Generic;
using NO_Tactitools.Core;
using UnityEngine.UI;
using UnityEngine;
using NuclearOption.SceneLoading;
using Unity.Properties;
using System.Linq;
using TMPro;

namespace NO_Tactitools.Controls;

[HarmonyPatch(typeof(MainMenu), "Start")]
class TargetListControllerPlugin {
    private static bool initialized = false;

    static void Postfix() {
        if (!initialized) {
            Plugin.Log($"[TC] Target List Controller plugin starting !");
            Plugin.harmony.PatchAll(typeof(TargetListControllerComponent.OnPlatformStart));
            Plugin.harmony.PatchAll(typeof(TargetListControllerComponent.OnPlatformUpdate));
            Plugin.harmony.PatchAll(typeof(TargetListControllerComponent.OnTargetInfo));
            InputCatcher.RegisterNewInput(
                Plugin.MFDNavUp,
                onRelease: RecallTargets,
                onLongPress: RememberTargets,
                enabled: Plugin.targetListControllerEnabled);
            InputCatcher.RegisterNewInput(
                Plugin.MFDNavRight,
                onRelease: NextTarget,
                onLongPress: SortTargetsByDistance,
                enabled: Plugin.targetListControllerEnabled);
            InputCatcher.RegisterNewInput(
                Plugin.MFDNavLeft,
                onRelease: PreviousTarget,
                onLongPress: SortTargetsByName,
                enabled: Plugin.targetListControllerEnabled);
            InputCatcher.RegisterNewInput(
                Plugin.MFDNavEnter,
                onRelease: KeepOnlyCurrentTarget,
                onLongPress: PopCurrentTarget,
                enabled: Plugin.targetListControllerEnabled);
            InputCatcher.RegisterNewInput(
                Plugin.MFDNavDown,
                onRelease: KeepOnlyDataLinkedTargets,
                onLongPress: KeepClosestTargetsBasedOnAmmo,
                enabled: Plugin.targetListControllerEnabled);
            initialized = true;
            Plugin.Log("[TC] Target List Controller plugin succesfully started !");
        }
    }

    private static void NextTarget() {
        Plugin.Log($"[TC] NextTarget");
        if (GameBindings.Player.TargetList.Rotate(forward: true)) {
            UIBindings.Sound.PlaySound("beep_scroll");
        }
    }

    private static void PreviousTarget() {
        Plugin.Log($"[TC] PreviousTarget");
        if (GameBindings.Player.TargetList.Rotate(forward: false)) {
            UIBindings.Sound.PlaySound("beep_scroll");
        }
    }

    private static void PopCurrentTarget() {
        Plugin.Log($"[TC] DeselectCurrentTarget");
        List<Unit> currentTargets = GameBindings.Player.TargetList.GetTargets();
        if (currentTargets.Count > 0) {
            Unit targetToDeselect = currentTargets[0];
            GameBindings.Player.TargetList.DeselectUnit(targetToDeselect);
        }
    }

    private static void KeepOnlyCurrentTarget() {
        Plugin.Log($"[TC] KeepOnlyCurrentTarget");
        List<Unit> currentTargets = GameBindings.Player.TargetList.GetTargets();
        if (currentTargets.Count > 0) {
            Unit targetToKeep = currentTargets[0];
            GameBindings.Player.TargetList.DeselectAll();
            GameBindings.Player.TargetList.AddTargets([targetToKeep]);
        }
    }

    private static void KeepOnlyDataLinkedTargets() {
        Plugin.Log($"[TC] KeepOnlyDataLinkedTargets");
        if (GameBindings.Player.TargetList.GetTargets().Count == 0) {
            return;
        }
        List<Unit> currentTargets = GameBindings.Player.TargetList.GetTargets();
        List<Unit> dataLinkedTargets = [];
        foreach (Unit target in currentTargets) {
            if (TargetListControllerComponent.InternalState.playerFactionHQ.IsTargetPositionAccurate(target, 20f)) {
                dataLinkedTargets.Add(target);
            }
        }
        if (dataLinkedTargets.Count >= 0) {
            GameBindings.Player.TargetList.DeselectAll();
            GameBindings.Player.TargetList.AddTargets(dataLinkedTargets);
            TargetListControllerComponent.InternalState.resetOrder = true;
            UIBindings.Game.DisplayToast($"Kept <b>{dataLinkedTargets.Count.ToString()}</b> data linked target" + (dataLinkedTargets.Count > 1 ? "s" : ""), 3f);
        }
    }

    private static void KeepClosestTargetsBasedOnAmmo() {
        Plugin.Log($"[TC] KeepClosestTargetsBasedOnAmmo");
        if (GameBindings.Player.TargetList.GetTargets().Count == 0) {
            return;
        }
        List<Unit> currentTargets = GameBindings.Player.TargetList.GetTargets();
        List<Unit> sortedTargets = [.. currentTargets];
        sortedTargets.Sort((a, b) => {

            float distanceA = Vector3.Distance(
                GameBindings.Player.Aircraft.GetAircraft().transform.position.ToGlobalPosition().AsVector3(),
                (Vector3)(GameBindings.Player.Aircraft.GetAircraft().NetworkHQ.GetKnownPosition(a)?.AsVector3()));
            float distanceB = Vector3.Distance(
                GameBindings.Player.Aircraft.GetAircraft().transform.position.ToGlobalPosition().AsVector3(),
                (Vector3)(GameBindings.Player.Aircraft.GetAircraft().NetworkHQ.GetKnownPosition(b)?.AsVector3()));
            return distanceA.CompareTo(distanceB);
        });
        int activeStationAmmo = GameBindings.Player.Aircraft.Weapons.GetActiveStationAmmo();
        List<Unit> closestTargets = sortedTargets.GetRange(0, Mathf.Min(activeStationAmmo, sortedTargets.Count));
        List<Unit> targetsToKeep = [.. currentTargets.Where(closestTargets.Contains)];

        if (targetsToKeep.Count >= 0) {
            GameBindings.Player.TargetList.DeselectAll();
            GameBindings.Player.TargetList.AddTargets(targetsToKeep);
            TargetListControllerComponent.InternalState.resetOrder = true;
            UIBindings.Game.DisplayToast($"Kept <b>{targetsToKeep.Count.ToString()}</b> closest targets", 3f);
        }
    }

    private static void RememberTargets() {
        Plugin.Log($"[TC] HandleLongPress");
        if (UIBindings.Game.GetCombatHUDTransform() != null) {
            if (GameBindings.Player.TargetList.GetTargets().Count == 0) {
                return;
            }
            TargetListControllerComponent.InternalState.unitRecallList = GameBindings.Player.TargetList.GetTargets();
            string report = $"Saved <b>{TargetListControllerComponent.InternalState.unitRecallList.Count.ToString()}</b> targets";
            UIBindings.Game.DisplayToast(report, 3f);
            UIBindings.Sound.PlaySound("beep_remember");
        }
    }

    private static void RecallTargets() {
        Plugin.Log($"[TC] HandleClick");
        if (TargetListControllerComponent.InternalState.unitRecallList != null) {
            if (TargetListControllerComponent.InternalState.unitRecallList.Count > 0) {
                GameBindings.Player.TargetList.DeselectAll();
                GameBindings.Player.TargetList.AddTargets(TargetListControllerComponent.InternalState.unitRecallList);
                TargetListControllerComponent.InternalState.unitRecallList = GameBindings.Player.TargetList.GetTargets();
                string report = $"Recalled <b>{TargetListControllerComponent.InternalState.unitRecallList.Count.ToString()}</b> targets";
                TargetListControllerComponent.InternalState.resetOrder = true;
                UIBindings.Game.DisplayToast(report, 3f);
            }
        }
    }

    private static void SortTargetsByDistance() {
        Plugin.Log($"[TC] SortTargetsByDistance");
        if (GameBindings.Player.TargetList.GetTargets().Count < 2) {
            return;
        }
        List<Unit> currentTargets = GameBindings.Player.TargetList.GetTargets();
        List<Unit> sortedTargets = [.. currentTargets];
        sortedTargets.Sort((a, b) => {

            float distanceA = Vector3.Distance(
                GameBindings.Player.Aircraft.GetAircraft().transform.position.ToGlobalPosition().AsVector3(),
                (Vector3)(GameBindings.Player.Aircraft.GetAircraft().NetworkHQ.GetKnownPosition(a)?.AsVector3()));
            float distanceB = Vector3.Distance(
                GameBindings.Player.Aircraft.GetAircraft().transform.position.ToGlobalPosition().AsVector3(),
                (Vector3)(GameBindings.Player.Aircraft.GetAircraft().NetworkHQ.GetKnownPosition(b)?.AsVector3()));
            return distanceA.CompareTo(distanceB);
        });
        GameBindings.Player.TargetList.DeselectAll();
        GameBindings.Player.TargetList.AddTargets(sortedTargets, muteSound: true);
        string report = $"Sorted <b>{sortedTargets.Count.ToString()}</b> targets by distance";
        TargetListControllerComponent.InternalState.resetOrder = true;
        UIBindings.Game.DisplayToast(report, 3f);
        UIBindings.Sound.PlaySound("beep_sort");
    }

    private static void SortTargetsByName() {
        Plugin.Log($"[TC] SortTargetsByName");
        if (GameBindings.Player.TargetList.GetTargets().Count < 2) {
            return;
        }
        List<Unit> currentTargets = GameBindings.Player.TargetList.GetTargets();
        List<Unit> sortedTargets = [.. currentTargets];
        sortedTargets.Sort((a, b) => {
            return a.unitName.CompareTo(b.unitName);
        });
        GameBindings.Player.TargetList.DeselectAll();
        GameBindings.Player.TargetList.AddTargets(sortedTargets, muteSound: true);
        string report = $"Sorted <b>{sortedTargets.Count.ToString()}</b> targets by name";
        TargetListControllerComponent.InternalState.resetOrder = true;
        UIBindings.Game.DisplayToast(report, 3f);
        UIBindings.Sound.PlaySound("beep_sort");
    }
}

public static class TargetListControllerComponent {
    static class LogicEngine {
        public static void Init() {
            InternalState.previousTargetList = [];
            InternalState.targetOrder = [];
            InternalState.playerFactionHQ = GameBindings.GameState.GetCurrentFactionHQ();
        }

        // True when the targets or their order have changed.
        public static bool Update() {
            List<Unit> targets = GameBindings.Player.TargetList.GetTargets();
            if (!InternalState.resetOrder && targets.SequenceEqual(InternalState.previousTargetList)) return false;
            InternalState.previousTargetList = targets;
            // A new target or a new order restarts the count at the current target; removing or cycling keeps it.
            if (InternalState.resetOrder || targets.Except(InternalState.targetOrder).Any()) {
                InternalState.targetOrder = [.. targets];
                InternalState.resetOrder = false;
            }
            else {
                InternalState.targetOrder = [.. InternalState.targetOrder.Intersect(targets)];
            }
            return true;
        }
    }

    public static class InternalState {
        public static List<Unit> unitRecallList;
        public static FactionHQ playerFactionHQ;
        public static List<Unit> previousTargetList = [];
        public static Color mainColor = Color.green;
        public static List<Unit> targetOrder = []; // order for the counter; stays when the game's list rotates
        public static bool resetOrder = false;
        public static Image outlinedBox;
        public static GameObject outline;
        public static bool active; // false until the first update with the option on
        public static int updatedFrame; // of the last update with the option on
        public static readonly TraverseCache<TargetScreenUI, FactionHQ> _hqCache = new("hq");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _typeTextCache = new("typeText");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _headingCache = new("heading");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _altitudeCache = new("altitude");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _relAltitudeCache = new("rel_altitude");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _speedCache = new("speed");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _relSpeedCache = new("rel_speed");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _pilotTextCache = new("pilotText");
        public static readonly TraverseCache<TargetScreenUI, TextMeshProUGUI> _distanceCache = new("distance");
        public static readonly TraverseCache<TargetScreenUI, List<Image>> _targetBoxesCache = new("targetBoxes");
    }
    static class DisplayEngine {

        public static void Init() {
        }
        // The texts for several targets, in place of the game's own.
        public static void UpdateTargetTexts() {
            TargetScreenUI targetScreen = UIBindings.Game.GetTargetScreenUIComponent();
            if (targetScreen == null) return;

            List<Unit> targets = GameBindings.Player.TargetList.GetTargets();
            if (targets.Count < 2) return;
            Unit unit = targets[0];
            FactionHQ hq = InternalState._hqCache.GetValue(targetScreen);
            
            TextMeshProUGUI typeText = InternalState._typeTextCache.GetValue(targetScreen);
            TextMeshProUGUI heading = InternalState._headingCache.GetValue(targetScreen);
            TextMeshProUGUI altitude = InternalState._altitudeCache.GetValue(targetScreen);
            TextMeshProUGUI rel_altitude = InternalState._relAltitudeCache.GetValue(targetScreen);
            TextMeshProUGUI speed = InternalState._speedCache.GetValue(targetScreen);
            TextMeshProUGUI rel_speed = InternalState._relSpeedCache.GetValue(targetScreen);
            TextMeshProUGUI pilotText = InternalState._pilotTextCache.GetValue(targetScreen);
            
            TextMeshProUGUI distance = InternalState._distanceCache.GetValue(targetScreen);
            /* Text bearingText = traverse.Field("bearingText").GetValue<Text>();
            Image bearingImg = traverse.Field("bearingImg").GetValue<Image>(); */

            bool isAirOrMissile = unit is Aircraft || unit is Missile;

            if (unit.NetworkHQ == null) {
                typeText.color = Color.white;
            }
            else {
                typeText.color = (unit.NetworkHQ == hq) ? GameAssets.i.HUDFriendly : GameAssets.i.HUDHostile;
            }

            if (isAirOrMissile) {
                Aircraft aircraft = unit as Aircraft;
                if (aircraft != null && aircraft.pilots[0].player != null) {
                    pilotText.gameObject.SetActive(true);
                    pilotText.text = "Pilot : " + aircraft.pilots[0].player.GetPlayerName();
                    pilotText.color = typeText.color;
                }
                else {
                    pilotText.gameObject.SetActive(false);
                }
            }
            else {
                pilotText.gameObject.SetActive(false);
            }

            if (hq.IsTargetPositionAccurate(unit, 20f) && isAirOrMissile) {
                GlobalPosition globalPos = unit.GlobalPosition();
                Vector3 relPos = globalPos - GameBindings.Player.Aircraft.GetAircraft().GlobalPosition();

                heading.text = string.Format("HDG {0:F0}°", unit.transform.eulerAngles.y);
                altitude.text = "ALT " + UnitConverter.AltitudeReading(globalPos.y);
                rel_altitude.text = "REL " + UnitConverter.AltitudeReading(relPos.y);
                speed.text = "SPD " + UnitConverter.SpeedReading(unit.speed);
                rel_speed.text = "REL " + UnitConverter.SpeedReading(Vector3.Dot(GameBindings.Player.Aircraft.GetAircraft().rb.velocity, relPos.normalized) - Vector3.Dot(unit.rb.velocity, relPos.normalized));
            }
            else {
                heading.text = "HDG -";
                altitude.text = "ALT -";
                rel_altitude.text = "REL -";
                speed.text = "SPD -";
                rel_speed.text = "REL -";
            }
            distance.text = "RNG " + UnitConverter.DistanceReading(Vector3.Distance(GameBindings.Player.Aircraft.GetAircraft().transform.position, unit.transform.position));
            typeText.text = string.Format("[{0}/{1}] ", InternalState.targetOrder.IndexOf(unit) + 1, targets.Count) + ((unit is Aircraft) ? unit.definition.unitName : unit.unitName);
        }

        public static void Update() {
            if (UIBindings.Game.GetCombatHUDTransform() == null ||
                UIBindings.Game.GetTargetScreenTransform(silent: true) == null) {
                return;
            }

            List<Unit> targets = GameBindings.Player.TargetList.GetTargets();
            if (targets.Count == 0) return;

            // The game's first box always marks the first target in its list, the current one.
            List<Image> targetIcons = InternalState._targetBoxesCache.GetValue(UIBindings.Game.GetTargetScreenUIComponent());
            if (targetIcons.Count > 0 && targetIcons[0] != InternalState.outlinedBox) {
                InternalState.outlinedBox = targetIcons[0];
                Vector2 halfSize = (targetIcons[0].rectTransform.rect.size + new Vector2(4f, 4f)) / 2f;
                UIBindings.Draw.UIAdvancedRectangle selectionRect = new(
                    "SelectionOutline",
                    -halfSize,
                    halfSize,
                    InternalState.mainColor,
                    4f,
                    targetIcons[0].transform,
                    Color.clear
                );
                selectionRect.GetImageComponent().raycastTarget = false;
                InternalState.outline = selectionRect.GetGameObject();
            }
        }

        // The game writes its own texts again by itself, ten times a second.
        public static void Clear() {
            if (InternalState.outline != null) Object.Destroy(InternalState.outline);
            InternalState.outline = null;
            InternalState.outlinedBox = null;
        }
    }

    [HarmonyPatch(typeof(TacScreen), "Initialize")]
    public static class OnPlatformStart {
        static void Postfix() {
            LogicEngine.Init();
            DisplayEngine.Init();
        }
    }

    [HarmonyPatch(typeof(TacScreen), "Update")]
    public static class OnPlatformUpdate {
        static void Postfix() {
            if (Plugin.targetListControllerEnabled.Value != InternalState.active) {
                InternalState.active = !InternalState.active;
                if (InternalState.active) LogicEngine.Init(); // the targets have changed without it
                else DisplayEngine.Clear();
            }
            if (!InternalState.active) return;
            InternalState.updatedFrame = Time.frameCount;
            bool changed = LogicEngine.Update();
            DisplayEngine.Update();
            if (changed) DisplayEngine.UpdateTargetTexts(); // at once, not with the next update of the game
        }
    }

    // The game has just written its own texts, as it does ten times a second.
    [HarmonyPatch(typeof(TargetScreenUI), "UpdateTargetInfo")]
    public static class OnTargetInfo {
        static void Postfix() {
            // Only while the cockpit display runs, which keeps the order of the targets.
            if (InternalState.active && Time.frameCount - InternalState.updatedFrame <= 1) DisplayEngine.UpdateTargetTexts();
        }
    }
}


