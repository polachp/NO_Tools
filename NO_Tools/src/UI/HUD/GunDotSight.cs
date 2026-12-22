// Replaces the gun boresight cross with a tiny 4-pixel cross (hollow center) in the primary HUD color (legacy canvas HUD and 3D HUD).
// Visibility stays the game's: shown while a boresight weapon (gun) is selected, hidden with gear down.
using System;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using UnityEngine;
using UnityEngine.UI;

namespace NO_Tactitools.UI.HUD;

public static class GunDotSight {
    const float LegacyDotSize = 3f;     // screen pixels (3x3 texture)
    const float PhysicalDotFraction = 0.03f; // 3D: dot diameter relative to the original cross

    static readonly TraverseCache<HUDBoresightState, Image> _boresight = new("boresight");
    static readonly TraverseCache<PhysicalHUDBoresightState, MeshRenderer> _crosshair = new("boresightCrosshair");

    static Texture2D _dotTex;
    static Sprite _dotSprite;

    // 3x3 texels: four opaque pixels around a transparent center (a tiny "+" with a hole).
    static Texture2D DotTexture() {
        if (_dotTex != null) return _dotTex;
        _dotTex = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                _dotTex.SetPixel(x, y, (x == 1) != (y == 1) ? Color.white : Color.clear);
        _dotTex.Apply();
        return _dotTex;
    }

    static Sprite DotSprite() =>
        _dotSprite != null ? _dotSprite
            : _dotSprite = Sprite.Create(DotTexture(), new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f));

    static void HideChildren(Component root) {
        foreach (var g in root.GetComponentsInChildren<Graphic>(true)) if (g.gameObject != root.gameObject) g.enabled = false;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.gameObject != root.gameObject) r.enabled = false;
    }

    // --- legacy canvas HUD ---
    [HarmonyPatch(typeof(HUDBoresightState), nameof(HUDBoresightState.SetHUDWeaponState))]
    public static class LegacyInitPatch {
        public static void Postfix(HUDBoresightState __instance) {
            try {
                Image img = _boresight.GetValue(__instance, true);
                if (img == null || img.sprite == _dotSprite) return;
                Vector2 s = img.rectTransform.sizeDelta;
                float d = LegacyDotSize / (img.canvas != null ? img.canvas.scaleFactor : 1f); // 1 texel = 1 screen pixel
                img.sprite = DotSprite();
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.rectTransform.sizeDelta = new Vector2(d, d);
                HideChildren(img);
                Plugin.Logger.LogInfo($"[GunDot] Legacy boresight replaced, size {s} -> {d}");
            } catch (Exception e) { Plugin.Logger.LogError("[GunDot] Legacy init failed: " + e); }
        }
    }

    [HarmonyPatch(typeof(HUDBoresightState), nameof(HUDBoresightState.UpdateWeaponDisplay))]
    public static class LegacyUpdatePatch {
        public static void Postfix(HUDBoresightState __instance) {
            Image img = _boresight.GetValue(__instance, true);
            if (img != null) img.color = ThemeManager.Active.ColorTheme.AllClear;
        }
    }

    // --- 3D HUD ---
    [HarmonyPatch(typeof(PhysicalHUDBoresightState), nameof(PhysicalHUDBoresightState.SetHUDWeaponState))]
    public static class PhysicalInitPatch {
        public static void Postfix(PhysicalHUDBoresightState __instance) {
            try {
                MeshRenderer mr = _crosshair.GetValue(__instance, true);
                MeshFilter mf = mr != null ? mr.GetComponent<MeshFilter>() : null;
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name == "NO_GunDot") return;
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
            if (mr != null) mr.SetColor(ThemeManager.Active.ColorTheme.AllClear);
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
