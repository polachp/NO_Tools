// A click on the name of a setting in the Configuration Manager window (F1) shows its description beside the window,
// so it does not cover the settings. The window clips what it draws itself, so the description is drawn in OnGUI, outside of it.
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NO_Tactitools.Controls;

public static class F1Tooltip {
    static readonly F1TooltipLogic _logic = new();
    static Rect _window; // on the screen
    static float _windowTop; // in the coordinates of GUIToScreenPoint
    static GUIStyle _style;
    static Func<string> _search;

    // Without Configuration Manager, or with a version that lacks any of these, nothing is patched.
    static MethodInfo OnGUI => Find("OnGUI");
    static MethodInfo SettingsWindow => Find("SettingsWindow", "Int32");
    static MethodInfo DrawSettingName => Find("DrawSettingName", "SettingEntryBase");
    static MethodInfo DrawTooltip => Find("DrawTooltip", "Rect");
    static MethodInfo SearchString => Find("get_SearchString");
    static bool Found => OnGUI != null && SettingsWindow != null && DrawSettingName != null && DrawTooltip != null && SearchString != null;
    static MethodInfo Find(string name, params string[] parameters) => EscMenus.ConfigurationManager is { } manager
        ? AccessTools.GetDeclaredMethods(manager.GetType()).FirstOrDefault(method =>
            method.Name == name && method.GetParameters().Select(p => p.ParameterType.Name).SequenceEqual(parameters)) : null;

    static string Search() =>
        (_search ??= (Func<string>)SearchString.CreateDelegate(typeof(Func<string>), EscMenus.ConfigurationManager))();

    // Only drawn in the repaint, without a control: it cannot take a click or the focus.
    static void Draw(float x, Func<float, float> y) {
        _style ??= new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.UpperLeft, padding = new RectOffset(10, 10, 8, 8) };
        GUIContent content = new(_logic.Text);
        float height = _style.CalcHeight(content, F1TooltipLayout.Width);
        Rect place = new(x, y(height), F1TooltipLayout.Width, height);
        GUI.DrawTexture(place, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, Color.black, 0f, 0f);
        _style.Draw(place, content, false, false, false, false);
    }

    [HarmonyPatch]
    public static class NamePatch {
        static bool Prepare() => Found;
        static MethodBase TargetMethod() => DrawSettingName;

        static void Postfix(object __0) {
            Event current = Event.current;
            bool click = current.type == EventType.MouseDown && current.button == 0;
            if (!click && !(current.type == EventType.Repaint && _logic.IsShown(__0))) return;
            Rect name = GUILayoutUtility.GetLastRect();
            float row = GUIUtility.GUIToScreenPoint(name.position).y - _windowTop;
            if (!click) _logic.Drawn(__0, row, Time.frameCount);
            else if (name.Contains(current.mousePosition)) {
                _logic.Click(__0, Traverse.Create(__0).Property("Description").GetValue<string>(), row, Search());
                current.Use(); // otherwise it would start to drag the window
            }
        }
    }

    [HarmonyPatch]
    public static class WindowPatch {
        static bool Prepare() => Found;
        static MethodBase TargetMethod() => SettingsWindow;

        static void Prefix() => _windowTop = GUIUtility.GUIToScreenPoint(Vector2.zero).y;

        static void Postfix() {
            if (Event.current.type == EventType.Repaint) _logic.WindowDrawn(Time.frameCount);
        }
    }

    // Called after all controls of the window, in place of the description under the mouse.
    [HarmonyPatch]
    public static class TooltipPatch {
        static bool Prepare() => Found;
        static MethodBase TargetMethod() => DrawTooltip;

        // __0: the window on the screen.
        static bool Prefix(Rect __0) {
            Rect window = _window = __0;
            if (Event.current.type == EventType.MouseDown) _logic.Hide(); // no name and no control has taken the click
            if (Event.current.type == EventType.Repaint && _logic.Text != null && F1TooltipLayout.X(window.xMin, window.xMax, Screen.width) == null)
                Draw(F1TooltipLayout.Gap, height => F1TooltipLayout.YInside(_logic.Row, height, window.height));
            return false;
        }
    }

    [HarmonyPatch]
    public static class DrawPatch {
        static bool Prepare() => Found;
        static MethodBase TargetMethod() => OnGUI;

        static void Postfix() {
            if (_logic.Text == null) return;
            Event current = Event.current;
            // rawType: another window may have taken the click.
            if (!EscMenus.ConfigurationManagerOpen() || current.rawType == EventType.MouseDown && !_window.Contains(current.mousePosition)) {
                _logic.Hide();
                return;
            }
            _logic.Searched(Search());
            if (current.type == EventType.Repaint && _logic.Text != null && F1TooltipLayout.X(_window.xMin, _window.xMax, Screen.width) is { } x)
                Draw(x, height => F1TooltipLayout.Y(_window.y + _logic.Row, height, Screen.height));
        }
    }
}
