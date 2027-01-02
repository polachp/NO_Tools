// The descriptions in the Configuration Manager window (F1) are drawn beside the window, so they do not cover the settings.
// The window clips what it draws itself, so it only tells the text and the description is drawn in OnGUI, outside of it.
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NO_Tactitools.Controls;

public static class F1Tooltip {
    static string _text;
    static Rect _window;
    static int _frame = -1; // when the window told the text
    static GUIStyle _style;

    // Without Configuration Manager, or with a version that has only one of the two methods, nothing is patched.
    static MethodInfo DrawTooltip => Find("DrawTooltip", typeof(Rect));
    static MethodInfo OnGUI => Find("OnGUI");
    static bool Found => DrawTooltip != null && OnGUI != null;
    static MethodInfo Find(string name, params System.Type[] parameters) => EscMenus.ConfigurationManager is { } manager
        ? AccessTools.DeclaredMethod(manager.GetType(), name, parameters) : null;

    [HarmonyPatch]
    public static class TextPatch {
        static bool Prepare() => Found;
        static MethodBase TargetMethod() => DrawTooltip;

        // __0: the window on the screen. Without room beside it the original draws the description.
        static bool Prefix(Rect __0) {
            bool beside = F1TooltipLayout.X(__0.xMin, __0.xMax, Screen.width) != null;
            if (Event.current.type == EventType.Repaint) { // GUI.tooltip is right only here
                _text = beside ? GUI.tooltip : null;
                _window = __0;
                _frame = Time.frameCount;
            }
            return !beside;
        }
    }

    [HarmonyPatch]
    public static class DrawPatch {
        static bool Prepare() => Found;
        static MethodBase TargetMethod() => OnGUI;

        // Unity draws the contents of windows after every OnGUI, so the text is from the previous frame; an older one is no longer true.
        // Only drawn in the repaint, without a control: it cannot take a click or the focus.
        static void Postfix() {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(_text) || _frame < Time.frameCount - 1
                || !EscMenus.ConfigurationManagerOpen()
                || F1TooltipLayout.X(_window.xMin, _window.xMax, Screen.width) is not { } x) return;
            _style ??= new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.UpperLeft, padding = new RectOffset(10, 10, 8, 8) };
            GUIContent content = new(_text);
            float height = _style.CalcHeight(content, F1TooltipLayout.Width);
            Rect place = new(x, F1TooltipLayout.Y(Event.current.mousePosition.y, height, Screen.height), F1TooltipLayout.Width, height);
            GUI.DrawTexture(place, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, Color.black, 0f, 0f);
            _style.Draw(place, content, false, false, false, false);
        }
    }
}
