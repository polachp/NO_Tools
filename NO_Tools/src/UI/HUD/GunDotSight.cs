// Replaces the gun boresight cross with a thin solid cross in the primary HUD color (legacy canvas HUD and 3D HUD).
// Visibility stays the game's: shown while a boresight weapon (gun) is selected, hidden with gear down.
// Which cross is shown is the option Gun Dot Sight - Cross.
using System;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using UnityEngine;
using UnityEngine.UI;

namespace NO_Tactitools.UI.HUD;

public enum GunCross { GameDefault, ThinCross, Hidden }

public static class GunDotSight {
    // Quad sizes at 100 %; the cross fills 3/4 of the quad (see DotTexture).
    const float LegacyDotSize = 18.7f;   // screen pixels
    const float PhysicalDotFraction = 0.27f; // 3D: relative to the original cross

    static readonly TraverseCache<HUDBoresightState, Image> _boresight = new("boresight");
    static readonly TraverseCache<PhysicalHUDBoresightState, MeshRenderer> _crosshair = new("boresightCrosshair");

    static Texture2D _dotTex;
    static Sprite _dotSprite;
    static MeshRenderer _replaced3D; // the current 3D cross, if replaced
    static Vector3 _physicalScale; // its original scale

    // The game creates a new cross each time it shows a weapon station, so showing the current one again applies the option.
    public static void Apply() {
        CombatHUD hud = SceneSingleton<CombatHUD>.i;
        if (hud == null || hud.aircraft == null) return;
        WeaponStation station = hud.GetWeaponStation();
        if (station?.WeaponInfo != null && station.WeaponInfo.boresight) hud.ShowWeaponStation(station);
    }

    // A solid "+" with 6-texel lines (1/8 of its width). The 8-texel margin keeps the edges smooth when
    // rotated, the mip bias keeps the thin lines sharp at a few screen pixels. White with alpha only, like the game's own texture.
    static Texture2D DotTexture() {
        if (_dotTex != null) return _dotTex;
        _dotTex = new Texture2D(64, 64, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, mipMapBias = -1f };
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++) {
                float dx = Mathf.Abs(x - 31.5f), dy = Mathf.Abs(y - 31.5f);
                bool filled = (dx < 3f || dy < 3f) && dx < 24f && dy < 24f;
                _dotTex.SetPixel(x, y, new Color(1f, 1f, 1f, filled ? 1f : 0f));
            }
        _dotTex.Apply();
        return _dotTex;
    }

    static Sprite DotSprite() =>
        _dotSprite != null ? _dotSprite
            : _dotSprite = Sprite.Create(DotTexture(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));

    static void HideChildren(Component root) {
        foreach (var g in root.GetComponentsInChildren<Graphic>(true)) if (g.gameObject != root.gameObject) g.enabled = false;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.gameObject != root.gameObject) r.enabled = false;
    }

    // --- legacy canvas HUD ---
    [HarmonyPatch(typeof(HUDBoresightState), nameof(HUDBoresightState.SetHUDWeaponState))]
    public static class LegacyInitPatch {
        public static void Postfix(HUDBoresightState __instance) {
            if (Plugin.gunDotSightCross.Value != GunCross.ThinCross) return;
            try {
                Image img = _boresight.GetValue(__instance, true);
                if (img == null || img.sprite == _dotSprite) return;
                img.sprite = DotSprite();
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                HideChildren(img);
                Plugin.Logger.LogInfo("[GunDot] Legacy boresight replaced");
            } catch (Exception e) { Plugin.Logger.LogError("[GunDot] Legacy init failed: " + e); }
        }
    }

    [HarmonyPatch(typeof(HUDBoresightState), nameof(HUDBoresightState.UpdateWeaponDisplay))]
    public static class LegacyUpdatePatch {
        public static void Postfix(HUDBoresightState __instance) {
            Image img = _boresight.GetValue(__instance, true);
            if (img == null || img.sprite != _dotSprite) return;
            img.color = ThemeManager.Active.ColorTheme.AllClear;
            float d = LegacyDotSize * Plugin.gunDotSightSize.Value / 100f / (img.canvas != null ? img.canvas.scaleFactor : 1f);
            img.rectTransform.sizeDelta = new Vector2(d, d);
        }
    }

    // --- 3D HUD ---
    [HarmonyPatch(typeof(PhysicalHUDBoresightState), nameof(PhysicalHUDBoresightState.SetHUDWeaponState))]
    public static class PhysicalInitPatch {
        public static void Postfix(PhysicalHUDBoresightState __instance) {
            if (Plugin.gunDotSightCross.Value != GunCross.ThinCross) return;
            try {
                MeshRenderer mr = _crosshair.GetValue(__instance, true);
                MeshFilter mf = mr != null ? mr.GetComponent<MeshFilter>() : null;
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name == "NO_GunDot") return;
                _replaced3D = mr;
                _physicalScale = mr.transform.localScale;
                Bounds b = mf.sharedMesh.bounds;
                mf.sharedMesh = BuildQuad(b, Mathf.Max(b.size.x, b.size.y, b.size.z) * PhysicalDotFraction);
                mr.SetBaseMap(DotTexture());
                mr.SetBaseMapST(new Vector4(1, 1, 0, 0));
                HideChildren(mr);
                Material m = mr.sharedMaterial;
                if (m != null && !m.HasProperty("_BaseMap"))
                    Plugin.Logger.LogWarning($"[GunDot] 3D shader '{m.shader.name}' has no _BaseMap, dot will render as a square.");
                Plugin.Logger.LogInfo($"[GunDot] 3D crosshair replaced, bounds {b.size}");
            } catch (Exception e) { Plugin.Logger.LogError("[GunDot] 3D init failed: " + e); }
        }
    }

    [HarmonyPatch(typeof(PhysicalHUDBoresightState), nameof(PhysicalHUDBoresightState.UpdateWeaponDisplay))]
    public static class PhysicalUpdatePatch {
        public static void Postfix(PhysicalHUDBoresightState __instance) {
            MeshRenderer mr = _crosshair.GetValue(__instance, true);
            if (mr == null || mr != _replaced3D) return;
            mr.SetColor(ThemeManager.Active.ColorTheme.AllClear);
            mr.transform.localScale = _physicalScale * (Plugin.gunDotSightSize.Value / 100f);
        }
    }

    // --- hide the cross ---
    // The game sets enabled again on every UpdateWeaponDisplay, so leaving Hidden needs no restore.
    [HarmonyPatch(typeof(HUDBoresightState), nameof(HUDBoresightState.UpdateWeaponDisplay))]
    public static class LegacyHidePatch {
        public static void Postfix(HUDBoresightState __instance) {
            if (Plugin.gunDotSightCross.Value != GunCross.Hidden) return;
            Image img = _boresight.GetValue(__instance, true);
            if (img != null) img.enabled = false;
        }
    }

    [HarmonyPatch(typeof(PhysicalHUDBoresightState), nameof(PhysicalHUDBoresightState.UpdateWeaponDisplay))]
    public static class PhysicalHidePatch {
        public static void Postfix(PhysicalHUDBoresightState __instance) {
            if (Plugin.gunDotSightCross.Value != GunCross.Hidden) return;
            MeshRenderer mr = _crosshair.GetValue(__instance, true);
            if (mr != null) mr.enabled = false;
        }
    }

    // Double-sided quad in the plane of the original cross (its thinnest bounds axis is the normal).
    static Mesh BuildQuad(Bounds b, float size) {
        Vector3 e = b.size;
        int n = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2;
        Vector3 u = n == 0 ? Vector3.forward : Vector3.right;
        Vector3 v = n == 2 ? Vector3.up : n == 1 ? Vector3.forward : Vector3.up;
        u *= size / 2f; v *= size / 2f;
        var mesh = new Mesh { name = "NO_GunDot" };
        mesh.vertices = new[] { -u - v, u - v, u + v, -u + v };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }
}
