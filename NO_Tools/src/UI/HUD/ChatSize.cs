// Scales the game's message window. MessageUI.messageBackground is the parent of the chat text, kill feed,
// chat input and autocomplete, and its pivot is the top left screen corner, so it stays in place when scaled.
using System;
using HarmonyLib;
using NO_Tactitools.Core;
using UnityEngine;

namespace NO_Tactitools.UI.HUD;

[HarmonyPatch(typeof(MessageUI), "Awake")]
public static class ChatSize {
    static readonly TraverseCache<MessageUI, GameObject> _window = new("messageBackground");

    static void Postfix() => Apply();

    public static void Apply() {
        try {
            MessageUI ui = SceneSingleton<MessageUI>.i;
            if (ui == null) return; // main menu: applied by the patch when a mission loads
            float scale = Plugin.chatSize.Value / 100f;
            _window.GetValue(ui).transform.localScale = new Vector3(scale, scale, 1f);
        } catch (Exception e) { Plugin.Logger.LogError("[ChatSize] " + e); }
    }
}
