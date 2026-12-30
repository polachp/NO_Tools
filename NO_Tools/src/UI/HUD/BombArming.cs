// Shows the arming time of free-fall bombs beside the game's time of fall ("ToF 6.2/8.0"), red when the bomb would hit
// before it is armed, in the 3D HUD and the legacy canvas HUD.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Logic = NO_Tactitools.UI.HUD.BombArmingLogic;

namespace NO_Tactitools.UI.HUD;

public static class BombArming {
    private static readonly TraverseCache<OpticalSeekerBomb, float> _armDelay = new("armDelay");
    private static readonly TraverseCache<MountedMissile, MountedMissile.RailDirection> _railDirection = new("railDirection");
    private static readonly TraverseCache<MountedMissile, float> _railLength = new("railLength");
    private static readonly TraverseCache<MountedMissile, float> _railSpeed = new("railSpeed");
    private static readonly Display<PhysicalHUDBombingState> _physical = new("ccipFallTimeText", "ccrpFallTimeText", "ccipPipper", "ccipFallLine");
    private static readonly Display<HUDBombingState> _legacy = new("ccipFallTime", "ccrpFallTime", "ccipPipper", "ccipLine");
    private static bool _failed; // the game's own text stays until the game is closed

    [HarmonyPatch(typeof(PhysicalHUDBombingState), nameof(PhysicalHUDBombingState.UpdateWeaponDisplay))]
    public static class PhysicalPatch {
        public static void Postfix(PhysicalHUDBombingState __instance, Aircraft aircraft, List<Unit> targetList) =>
            _physical.Update(__instance, aircraft, targetList, PhysicalHUDRoot.CanUpdateText);
    }

    [HarmonyPatch(typeof(HUDBombingState), nameof(HUDBombingState.UpdateWeaponDisplay))]
    public static class LegacyPatch {
        public static void Postfix(HUDBombingState __instance, Aircraft aircraft, List<Unit> targetList) =>
            _legacy.Update(__instance, aircraft, targetList, true);
    }

    // The seconds of fall of the next bomb to the height hitY.
    private static float FallTime(Aircraft aircraft, WeaponStation station, float hitY) {
        float y = aircraft.GlobalPosition().y, climb = aircraft.rb.velocity.y; // linearVelocity in Unity 6, the build references 2022
        if (station.Weapons.FirstOrDefault(w => w != null && w.GetAmmoLoaded() > 0) is not MountedMissile bomb)
            return Logic.FallTime(y - hitY, climb, 0f, 0f);
        float speed = _railSpeed.GetValue(bomb, true);
        Transform rack = bomb.transform;
        Vector3 direction = _railDirection.GetValue(bomb, true) switch {
            MountedMissile.RailDirection.Forward => rack.forward,
            MountedMissile.RailDirection.Backward => -rack.forward,
            MountedMissile.RailDirection.Up => rack.up,
            MountedMissile.RailDirection.Down => -rack.up,
            MountedMissile.RailDirection.Left => -rack.right,
            _ => rack.right
        };
        return Logic.FallTime(rack.GlobalPosition().y - hitY, climb, speed > 0f ? _railLength.GetValue(bomb, true) / speed : 0f, direction.y * speed);
    }

    // One of the two HUDs, by the names of its fields.
    private class Display<T>(string ccipText, string targetText, string pipper, string line) where T : HUDWeaponState {
        private readonly TraverseCache<T, TMP_Text> _ccipText = new(ccipText), _targetText = new(targetText);
        private readonly TraverseCache<T, Component> _pipper = new(pipper), _line = new(line);
        private readonly TraverseCache<T, WeaponStation> _station = new("weaponStation");
        private readonly TraverseCache<T, GlobalPosition> _hit = new("ccipImpactPoint"), _target = new("averageTargetPosition");
        private T _red; // the display whose CCIP is red

        public void Update(T hud, Aircraft aircraft, List<Unit> targets, bool canUpdateText) {
            if (_failed) return;
            try {
                bool red = false;
                TMP_Text ccip = _ccipText.GetValue(hud, true), withTarget = _targetText.GetValue(hud, true);
                WeaponStation station = _station.GetValue(hud, true);
                OpticalSeekerBomb seeker = Plugin.bombArmingEnabled.Value && station != null
                    ? station.WeaponInfo.weaponPrefab.GetComponent<OpticalSeekerBomb>() : null;
                if (seeker != null) {
                    float arm = _armDelay.GetValue(seeker, true);
                    if (withTarget.enabled) ShowWithTarget(withTarget, _target.GetValue(hud, true).y);
                    else if (ccip.enabled) {
                        float fall = FallTime(aircraft, station, _hit.GetValue(hud, true).y);
                        SetText(ccip, fall);
                        red = Logic.TooLow(fall, arm);
                    }

                    void SetText(TMP_Text text, float fall) {
                        if (!canUpdateText) return;
                        text.textWrappingMode = TextWrappingModes.NoWrap;
                        text.text = Logic.Text(fall, arm);
                    }

                    // The number is the game's, REL is calculated from it. The game sets its color again in every frame.
                    void ShowWithTarget(TMP_Text text, float targetY) {
                        float shown = Kinematics.FallTime(aircraft.GlobalPosition().y - targetY, aircraft.rb.velocity.y);
                        SetText(text, shown);
                        float highest = targetY;
                        foreach (Unit target in targets)
                            if (!target.disabled && aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition known))
                                highest = Mathf.Max(highest, known.y + station.WeaponInfo.airburstHeight);
                        if (Logic.TooLow(Mathf.Min(shown, FallTime(aircraft, station, highest)), arm))
                            text.color = ThemeManager.Active.ColorTheme.Alert;
                    }
                }
                if (!red && _red != hud) return;
                foreach (Component part in new[] { ccip, _pipper.GetValue(hud, true), _line.GetValue(hud, true) })
                    if (red) SetColor(part, ThemeManager.Active.ColorTheme.Alert);
                    else Traverse.Create(part.GetComponent<StyleApplierBase>()).Method("Apply").GetValue(); // the color of the game's theme
                _red = red ? hud : null;
            }
            catch (Exception ex) {
                _failed = true;
                Plugin.Logger.LogError($"[BombArming] Turned off, the game's own text stays: {ex}");
            }
        }

        private static void SetColor(Component part, Color color) {
            if (part is Graphic graphic) graphic.color = color;
            else ((MeshRenderer)part).SetColor(color);
        }
    }
}
