// Replaces the mouse cursor with assets/cursor/cursor.png (hotspot = image center).
// Only the hardware cursor is set: the game keeps full control of visibility/lock via CursorManager,
// so there is no second software-drawn copy (the bug in NOCursorOverride 0.0.2).
// Windows stretches hardware cursors to the system cursor size (32x32 at 100 % DPI), which makes small
// images big and blurry, so the image is centered on a transparent canvas of exactly that size.
using System;
using System.IO;
using System.Runtime.InteropServices;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI;

public static class CustomCursor {
    static Texture2D _tex;
    static Vector2 _hotspot;

    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    const int SM_CXCURSOR = 13, SM_CYCURSOR = 14;

    public static void Apply() {
        if (!Plugin.customCursorEnabled.Value) {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            return;
        }
        if (_tex == null && !Load()) return;
        Cursor.SetCursor(_tex, _hotspot, CursorMode.Auto);
    }

    static bool Load() {
        string path = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "assets", "cursor", "cursor.png");
        if (!File.Exists(path)) { Plugin.Logger.LogError("[Cursor] Image not found: " + path); return false; }
        var img = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!img.LoadImage(File.ReadAllBytes(path))) { Plugin.Logger.LogError("[Cursor] Failed to load PNG: " + path); return false; }

        int sysW = 32, sysH = 32;
        try { sysW = GetSystemMetrics(SM_CXCURSOR); sysH = GetSystemMetrics(SM_CYCURSOR); } catch (Exception) { }
        int w = Math.Max(img.width, sysW), h = Math.Max(img.height, sysH);
        int ox = (w - img.width) / 2, oy = (h - img.height) / 2;

        _tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        _tex.SetPixels32(new Color32[w * h]); // transparent
        _tex.SetPixels32(ox, oy, img.width, img.height, img.GetPixels32());
        _tex.Apply();
        // Texture y goes up, cursor hotspot y goes down from the top.
        _hotspot = new Vector2(ox + img.width / 2, h - 1 - (oy + img.height / 2));
        Plugin.Log("[Cursor] Image " + img.width + "x" + img.height + " on " + w + "x" + h + " canvas, hotspot " + _hotspot);
        UnityEngine.Object.Destroy(img);
        return true;
    }
}
