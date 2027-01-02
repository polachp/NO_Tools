// Replaces the gun boresight cross with a circle with a dot or a thin solid cross, and the nose mark (waterline)
// with a W, in the primary HUD color (legacy canvas HUD and 3D HUD).
// Visibility stays the game's: the gun cross shows while a boresight weapon (gun) is selected and the gear is up,
// the nose mark is off at that time.
using System;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using UnityEngine;
using UnityEngine.UI;

namespace NO_Tactitools.UI.HUD;

public enum GunCross { GameDefault, Circle, ThinCross, Hidden }
public enum NoseMark { W, GameDefault }

public static class GunDotSight {
    // Quad sizes at 100 %; the cross fills 3/4 of the quad (see DotTexture).
    const float LegacyDotSize = 18.7f;   // screen pixels
    const float PhysicalDotFraction = 0.27f; // 3D: relative to the original cross

    // The circle and the W, in pixels at 1080 pixels of screen height (x right, y up, origin = boresight).
    const float SymbolQuad = 56f; // side of the picture, with a margin for smooth edges
    const float SymbolLine = 1.22f; // as thick as the pitch ladder without zoom: 1.36 rows of its picture (4096 rows, 12.6 % of them over 40 HUD units)
    static readonly Vector2[] _wLines = { new(-17, 0), new(-9, 0), new(-4.5f, -8), new(0, 0), new(4.5f, -8), new(9, 0), new(17, 0) };

    static readonly TraverseCache<HUDBoresightState, Image> _boresight = new("boresight");
    static readonly TraverseCache<PhysicalHUDBoresightState, MeshRenderer> _crosshair = new("boresightCrosshair");

    static Texture2D _dotTex;
    static Sprite _dotSprite;
    static MeshRenderer _replaced3D; // the current 3D cross, if replaced
    static Vector3 _physicalScale; // its original scale
    static Texture2D _circleTex, _wTex;
    static Sprite _circleSprite, _wSprite;
    static MeshRenderer _nose3D; // the W in the 3D HUD
    static bool _noseFailed;
    static Vector2 _legacyNoseSize; // the game's own values of the legacy nose mark
    static Color _legacyNoseColor;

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

    // Distance in pixels from the lines of the symbol, 0 = on the center of a line.
    static float CircleDistance(Vector2 p) {
        float r = p.magnitude, across = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y)), along = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
        float tick = new Vector2(across, Mathf.Max(19f - along, along - 24f, 0f)).magnitude;
        float dot = r - (2f - SymbolLine / 2f); // filled, radius 2
        return Mathf.Min(Mathf.Abs(r - 19f), tick, dot);
    }

    static float WDistance(Vector2 p) {
        float distance = float.MaxValue;
        for (int i = 1; i < _wLines.Length; i++) {
            Vector2 a = _wLines[i - 1], line = _wLines[i] - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, line) / line.sqrMagnitude);
            distance = Mathf.Min(distance, (p - a - line * t).magnitude);
        }
        return distance;
    }

    static Texture2D SymbolTexture(ref Texture2D tex, Func<Vector2, float> distance) {
        if (tex != null) return tex;
        tex = new Texture2D(SymbolPixels, SymbolPixels, TextureFormat.RGBA32, true) {
            filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, mipMapBias = -0.5f,
            hideFlags = HideFlags.DontUnloadUnusedAsset // kept for all missions
        };
        tex.SetPixels32(SymbolColors(distance));
        tex.Apply();
        return tex;
    }

    const int SymbolPixels = 512; // sharp up to 400 %, the mipmaps smooth the smaller sizes

    static Color32[] SymbolColors(Func<Vector2, float> distance) {
        const int n = SymbolPixels;
        const float pixel = SymbolQuad / n;
        var colors = new Color32[n * n];
        for (int y = 0; y < n; y++) {
            int empty = 0; // pixels still to skip
            for (int x = 0; x < n; x++) {
                float alpha = 0f;
                if (empty > 0) empty--;
                else {
                    float d = distance(new Vector2((x + 0.5f - n / 2) * pixel, (y + 0.5f - n / 2) * pixel));
                    alpha = Mathf.Clamp01((SymbolLine / 2f - d) / pixel + 0.5f);
                    // One pixel further the distance is less by one pixel at most, so the line cannot be reached sooner.
                    empty = (int)((d - SymbolLine / 2f) / pixel) - 1;
                }
                colors[y * n + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        return colors;
    }

    static Texture2D CircleTexture() => SymbolTexture(ref _circleTex, CircleDistance);
    static Texture2D WTexture() => SymbolTexture(ref _wTex, WDistance);

    static Sprite SymbolSprite(ref Sprite sprite, Texture2D tex) =>
        sprite != null ? sprite
            : sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

    // In the menu, so that the first look at a picture does not stop the flight. Each is computed once, until the game is closed.
    [HarmonyPatch(typeof(MainMenu), "Start")]
    public static class PreparePatch {
        public static void Postfix() {
            try {
                if (Plugin.gunDotSightCross.Value == GunCross.Circle) CircleTexture();
                if (Plugin.gunDotSightNoseMark.Value == NoseMark.W) WTexture();
            } catch (Exception e) { Plugin.Logger.LogError("[GunDot] Pictures not prepared: " + e); }
        }
    }

    // screenPixels: size on the screen.
    static void SetSize(Image img, float screenPixels) {
        float d = screenPixels / (img.canvas != null ? img.canvas.scaleFactor : 1f) / img.transform.localScale.x;
        img.rectTransform.sizeDelta = new Vector2(d, d);
    }

    // Half of the side of a symbol in units of the 3D HUD. They keep their size on the screen with zoom.
    static float SymbolHalf3D() => SymbolQuad / 1080f * SceneSingleton<PhysicalHUDRoot>.i.CollimatedHalfHeight;

    static void HideChildren(Component root) {
        foreach (var g in root.GetComponentsInChildren<Graphic>(true)) if (g.gameObject != root.gameObject) g.enabled = false;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.gameObject != root.gameObject) r.enabled = false;
    }

    // --- legacy canvas HUD ---
    [HarmonyPatch(typeof(HUDBoresightState), nameof(HUDBoresightState.SetHUDWeaponState))]
    public static class LegacyInitPatch {
        public static void Postfix(HUDBoresightState __instance) {
            GunCross cross = Plugin.gunDotSightCross.Value;
            if (cross != GunCross.ThinCross && cross != GunCross.Circle) return;
            try {
                Image img = _boresight.GetValue(__instance, true);
                if (img == null) return;
                img.sprite = cross == GunCross.Circle ? SymbolSprite(ref _circleSprite, CircleTexture()) : DotSprite();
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
            if (img == null || img.sprite == null) return;
            bool circle = img.sprite == _circleSprite;
            if (!circle && img.sprite != _dotSprite) return;
            img.color = ThemeManager.Active.ColorTheme.AllClear;
            SetSize(img, (circle ? SymbolQuad * Screen.height / 1080f : LegacyDotSize) * Plugin.gunDotSightSize.Value / 100f);
        }
    }

    // --- 3D HUD ---
    [HarmonyPatch(typeof(PhysicalHUDBoresightState), nameof(PhysicalHUDBoresightState.SetHUDWeaponState))]
    public static class PhysicalInitPatch {
        public static void Postfix(PhysicalHUDBoresightState __instance) {
            GunCross cross = Plugin.gunDotSightCross.Value;
            if (cross != GunCross.ThinCross && cross != GunCross.Circle) return;
            try {
                MeshRenderer mr = _crosshair.GetValue(__instance, true);
                MeshFilter mf = mr != null ? mr.GetComponent<MeshFilter>() : null;
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name == "NO_GunDot") return;
                _replaced3D = mr;
                _physicalScale = mr.transform.localScale;
                Bounds b = mf.sharedMesh.bounds;
                if (cross == GunCross.Circle) {
                    Transform hud = SceneSingleton<PhysicalHUDRoot>.i.HUDCenterController.transform;
                    float half = SymbolHalf3D();
                    mf.sharedMesh = Quad(mr.transform.InverseTransformVector(hud.right * half), mr.transform.InverseTransformVector(hud.up * half), false);
                } else {
                    mf.sharedMesh = BuildQuad(b, Mathf.Max(b.size.x, b.size.y, b.size.z) * PhysicalDotFraction);
                }
                mr.SetBaseMap(cross == GunCross.Circle ? CircleTexture() : DotTexture());
                mr.SetBaseMapST(new Vector4(1, 1, 0, 0));
                HideChildren(mr);
                Material m = mr.sharedMaterial;
                if (m != null && !m.HasProperty("_BaseMap"))
                    Plugin.Logger.LogWarning($"[GunDot] 3D shader '{m.shader.name}' has no _BaseMap, the cross will render as a square.");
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

    // --- nose mark ---
    [HarmonyPatch(typeof(FlightHud), "Update")]
    public static class LegacyNosePatch {
        public static void Postfix(FlightHud __instance) {
            Image img = __instance.waterline;
            if (img == null) return;
            bool replaced = _wSprite != null && img.overrideSprite == _wSprite;
            if (Plugin.gunDotSightNoseMark.Value == NoseMark.W) {
                if (!replaced) {
                    _legacyNoseSize = img.rectTransform.sizeDelta;
                    _legacyNoseColor = img.color;
                    img.overrideSprite = SymbolSprite(ref _wSprite, WTexture());
                }
                img.color = ThemeManager.Active.ColorTheme.AllClear;
                SetSize(img, SymbolQuad * Screen.height / 1080f);
            } else if (replaced) {
                img.overrideSprite = null;
                img.rectTransform.sizeDelta = _legacyNoseSize;
                img.color = _legacyNoseColor;
            }
        }
    }

    // The weapon displays turn the game's nose mark on and off earlier in this LateUpdate. The W follows it,
    // the game's own picture is only not rendered.
    [HarmonyPatch(typeof(PhysicalHUDRoot), "LateUpdate")]
    public static class PhysicalNosePatch {
        public static void Postfix(PhysicalHUDRoot __instance) {
            if (_noseFailed) return;
            MeshRenderer game = __instance.HUDCenterController.WaterlineRenderer;
            try {
                bool on = Plugin.gunDotSightNoseMark.Value == NoseMark.W;
                if (on && _nose3D == null) _nose3D = CreateNose3D(__instance.HUDCenterController.transform, game);
                game.forceRenderingOff = on;
                if (_nose3D == null) return;
                _nose3D.enabled = on && game.enabled;
                if (_nose3D.enabled) _nose3D.SetColor(ThemeManager.Active.ColorTheme.AllClear);
            } catch (Exception e) {
                _noseFailed = true;
                if (game != null) game.forceRenderingOff = false;
                Plugin.Logger.LogError("[GunDot] 3D nose mark failed, the game's own one stays: " + e);
            }
        }
    }

    static MeshRenderer CreateNose3D(Transform hud, MeshRenderer game) {
        var go = new GameObject("NO_NoseMark") { layer = game.gameObject.layer };
        go.transform.SetParent(hud, false);
        go.transform.position = game.transform.position;
        float half = SymbolHalf3D();
        go.AddComponent<MeshFilter>().sharedMesh = Quad(Vector3.right * half, Vector3.up * half, false);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = game.sharedMaterial;
        mr.SetBaseMap(WTexture());
        mr.SetBaseMapST(new Vector4(1, 1, 0, 0));
        return mr;
    }

    // Double-sided quad in the plane of the original cross (its thinnest bounds axis is the normal).
    static Mesh BuildQuad(Bounds b, float size) {
        Vector3 e = b.size;
        int n = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2;
        Vector3 u = n == 0 ? Vector3.forward : Vector3.right;
        Vector3 v = n == 2 ? Vector3.up : n == 1 ? Vector3.forward : Vector3.up;
        return Quad(u * size / 2f, v * size / 2f, true);
    }

    // u, v: from the center to the right and to the upper edge.
    static Mesh Quad(Vector3 u, Vector3 v, bool doubleSided) {
        var mesh = new Mesh { name = "NO_GunDot" };
        mesh.vertices = new[] { -u - v, u - v, u + v, -u + v };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        mesh.triangles = doubleSided ? new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateBounds();
        return mesh;
    }
}
