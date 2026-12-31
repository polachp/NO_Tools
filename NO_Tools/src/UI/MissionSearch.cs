// A search field above the tags of the mission selection (single player and new multiplayer lobby).
// It only answers the game's own question which missions to show, so the list and the counts at the tags stay the game's.
using System;
using HarmonyLib;
using NO_Tactitools.Core;
using NuclearOption.SavedMission;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NO_Tactitools.UI;

public static class MissionSearch {
    const float FieldHeight = 32f, Space = 36f; // the bar with the tags is 36 high too

    static string _text = ""; // there is only one mission selection at a time

    static bool Contains(string where) => where != null && where.IndexOf(_text, StringComparison.OrdinalIgnoreCase) >= 0;

    [HarmonyPatch(typeof(MissionSelectPanel), "FilterByTags")]
    public static class FilterPatch {
        static void Postfix((MissionKey key, MissionQuickLoad mission) item, ref bool __result) {
            if (__result && _text != "")
                __result = Contains(item.key.Name) || Contains(item.mission.missionSettings.description);
        }
    }

    [HarmonyPatch(typeof(MissionSelectPanel), "Awake")]
    public static class PanelPatch {
        static void Postfix(MissionSelectPanel __instance) {
            _text = "";
            if (!Plugin.missionSearchEnabled.Value) return;
            GameObject root = null;
            try {
                var tags = __instance.transform.Find("Filter Tags") as RectTransform;
                var list = __instance.transform.Find("Background") as RectTransform; // the tabs and the missions
                Image bar = tags != null ? tags.GetComponent<Image>() : null;
                MissionSelectList missions = __instance.GetComponentInChildren<MissionSelectList>(true);
                TMP_Text label = missions != null ? missions.GetComponentInChildren<TMP_Text>(true) : null;
                if (list == null || bar == null || label == null) {
                    Plugin.Logger.LogWarning("[MissionSearch] The mission selection looks different, no search field added.");
                    return;
                }
                TMP_InputField field = Build(__instance.transform, bar, label.font, out root);
                field.onValueChanged.AddListener(text => {
                    _text = text.Trim();
                    Traverse.Create(__instance).Method("RefreshLists").GetValue();
                });
                tags.anchoredPosition += Vector2.down * Space;
                list.offsetMax += Vector2.down * Space;
            } catch (Exception e) {
                if (root != null) UnityEngine.Object.Destroy(root);
                Plugin.Logger.LogError("[MissionSearch] " + e);
            }
        }
    }

    // Colors, font size and margins of the search field in the game's list of lobbies.
    static TMP_InputField Build(Transform parent, Image bar, TMP_FontAsset font, out GameObject root) {
        RectTransform rect = Child("NO_TOOLS Mission Search", parent);
        root = rect.gameObject;
        root.SetActive(false); // the field reads its parts when it is switched on
        rect.anchorMin = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(0f, FieldHeight);
        Image background = root.AddComponent<Image>();
        background.sprite = bar.sprite;
        background.type = bar.type;
        background.color = new Color(0.29f, 0.318f, 0.361f);

        RectTransform area = Child("Text Area", rect);
        area.sizeDelta = new Vector2(-20f, 0f);
        area.gameObject.AddComponent<RectMask2D>();

        var field = root.AddComponent<TMP_InputField>();
        field.targetGraphic = background;
        field.textViewport = area;
        field.textComponent = Label("Text", area, font, 1f);
        field.placeholder = Label("Placeholder", area, font, 0.5f);
        ((TMP_Text)field.placeholder).text = "Search...";
        ((TMP_Text)field.placeholder).fontStyle = FontStyles.Italic;
        field.richText = false;
        field.navigation = new Navigation { mode = Navigation.Mode.None }; // a held W, A, S or D must not leave the field
        // Esc ends the input (EscMenus leaves that press to the field) and here also clears the text.
        field.restoreOriginalTextOnEscape = false;
        field.onEndEdit.AddListener(_ => { if (field.wasCanceled) field.text = ""; });
        root.SetActive(true);
        return field;
    }

    static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float alpha) {
        var label = Child(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = 16f;
        label.color = new Color(0.878f, 0.878f, 0.878f, alpha);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    // Fills its parent.
    static RectTransform Child(string name, Transform parent) {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer }.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        return rect;
    }
}
