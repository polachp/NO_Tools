// Replaces the mouse cursor with assets/cursor/cursor.png (hotspot = image center).
// Only the hardware cursor is set: the game keeps full control of visibility/lock via CursorManager,
// so there is no second software-drawn copy (the bug in NOCursorOverride 0.0.2).
using System.IO;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI;

public static class CustomCursor {
    static Texture2D _tex;

    public static void Apply() {
        if (!Plugin.customCursorEnabled.Value) {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            return;
        }
        if (_tex == null) {
            string path = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "assets", "cursor", "cursor.png");
            if (!File.Exists(path)) { Plugin.Logger.LogError("[Cursor] Image not found: " + path); return; }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            if (!tex.LoadImage(File.ReadAllBytes(path))) { Plugin.Logger.LogError("[Cursor] Failed to load PNG: " + path); return; }
            _tex = tex;
        }
        Cursor.SetCursor(_tex, new Vector2(_tex.width / 2, _tex.height / 2), CursorMode.Auto);
        Plugin.Log($"[Cursor] Custom cursor set ({_tex.width}x{_tex.height})");
    }
}
