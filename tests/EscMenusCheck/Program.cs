using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NO_Tactitools.Controls;

// Compares the paths of EscMenuPaths.cs with the asset files of the installed game (only reads them).
string data = args.Length > 0 ? args[0] : "C:/Program Files (x86)/Steam/steamapps/common/Nuclear Option/NuclearOption_Data";
if (!Directory.Exists(data)) { Console.WriteLine("SKIPPED, the game was not found: " + data); return 0; }

// Windows without a button for Esc. Every other path of TopDown must be a button.
string[] windows = ["/DisconnectNotification", "/SteamConnectionFail", "/RestartRequiredPopUp", "/Error Popup", "/Page (4)", "/modal-creating lobby"];

Dictionary<string, bool> objects = []; // path -> has a button that takes clicks: the script is on and interactable
GameData.SerializedFile managers = new(Path.Combine(data, "globalgamemanagers.assets"));
HashSet<long> buttonScripts = managers.Objects
    .Where(o => o.Value.type == 115 && managers.Text(o.Value.start, out _) is "Button" or "CustomButton").Select(o => o.Key).ToHashSet();
foreach (string name in new[] { "level1", "level2", "level3", "level4", "level5", "resources.assets", "sharedassets1.assets", "sharedassets2.assets" }) {
    GameData.SerializedFile file = new(Path.Combine(data, name));
    foreach ((int type, int transform, _) in file.Objects.Values) {
        if (type is not (4 or 224)) continue;
        string path = "";
        for (int at = transform; ;) {
            int gameObject = file.Objects[file.Reference(at)].start;
            path = "/" + file.Text(gameObject + 8 + 12 * file.Int(gameObject), out _) + path;
            long parent = file.Reference(at + 56 + 12 * file.Int(at + 52));
            if (parent == 0) break;
            at = file.Objects[parent].start;
        }
        int own = file.Objects[file.Reference(transform)].start;
        bool button = Enumerable.Range(0, file.Int(own)).Select(i => file.Reference(own + 4 + 12 * i))
            .Any(c => file.Objects.TryGetValue(c, out var o) && o.type == 114 && buttonScripts.Contains(file.Reference(o.start + 16))
                && (file.Int(o.start + 12) & 0xff) == 1 && Interactable(file, o.start, o.size));
        objects[path] = objects.GetValueOrDefault(path) || button;
    }
}

// Selectable: the names of the five animation triggers, then m_Interactable.
static bool Interactable(GameData.SerializedFile file, int start, int size) {
    for (int at = start + 28; at < start + size - 16; at += 4)
        if (file.Int(at) == 8 && file.Text(at, out int next) == "Disabled") return (file.Int(next) & 0xff) == 1;
    return false;
}

int failed = 0;
void Check(string path, bool? button) {
    // "/Parent/Menu(Clone)/Button": the parent is in a scene, the menu is a prefab.
    int clone = path.IndexOf("(Clone)", StringComparison.Ordinal);
    int menu = clone < 0 ? 0 : path.LastIndexOf('/', clone);
    string prefab = clone < 0 ? path : path[menu..].Replace("(Clone)", "");
    string problem = menu > 0 && !objects.ContainsKey(path[..menu]) ? "no parent"
        : !objects.TryGetValue(prefab, out bool isButton) ? "not in the game"
        : button != null && isButton != button ? (isButton ? "is a button" : "is not a button") : null;
    if (problem == null) return;
    failed++;
    Console.WriteLine($"FAILED {path}: {problem}");
}
foreach (string path in EscMenuPaths.TopDown) Check(path, !windows.Any(path.EndsWith));
foreach (string path in EscMenuPaths.HandsOff) Check(path, null);
Check(EscMenuPaths.AircraftSelection, null);
if (EscMenuPaths.TopDown.Distinct().Count() != EscMenuPaths.TopDown.Length) { failed++; Console.WriteLine("FAILED a path is there twice"); }

Console.WriteLine(failed == 0 ? "OK" : failed + " failed");
return failed == 0 ? 0 : 1;
