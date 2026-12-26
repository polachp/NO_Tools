using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// Read-only look into the asset files of the installed game: which display has which panels.
class GameData {
    // Class IDs of Unity.
    private const int GameObject = 1, Transform = 4, MonoBehaviour = 114, MonoScript = 115, RectTransform = 224;

    private readonly SerializedFile _file;
    private readonly Dictionary<long, string> _scripts = [];

    // Paths of all panels under the Canvas of the display and their rotation, by AircraftParameters.aircraftName.
    public readonly Dictionary<string, Dictionary<string, float>> Displays = [];

    public GameData(string folder) {
        SerializedFile managers = new(Path.Combine(folder, "globalgamemanagers.assets"));
        foreach ((long id, (int type, int start, _)) in managers.Objects)
            if (type == MonoScript) _scripts[id] = managers.Text(start, out _);
        _file = new(Path.Combine(folder, "resources.assets"));

        Dictionary<long, long> displays = []; // aircraft prefab -> display prefab
        foreach (long cockpit in Scripts("Cockpit")) {
            long display = References(cockpit).FirstOrDefault(r => HasScript(r, "TacScreen"));
            if (display != 0) displays[Root(_file.Reference(_file.Objects[cockpit].start))] = display;
        }
        foreach (long definition in Scripts("AircraftDefinition")) {
            List<long> references = References(definition).ToList();
            long prefab = references.FirstOrDefault(displays.ContainsKey);
            long parameters = references.FirstOrDefault(r => ScriptName(r) == "AircraftParameters");
            if (prefab == 0 || parameters == 0) continue;
            _file.Text(_file.Objects[parameters].start + 28, out int next);
            Dictionary<string, float> panels = Displays[_file.Text(next, out _)] = [];
            long canvas = Children(displays[prefab]).First(c => Name(c) == "Canvas");
            foreach (long child in Children(canvas)) Collect(child, "", 0f, panels);
        }
    }

    private void Collect(long gameObject, string parent, float rotation, Dictionary<string, float> panels) {
        string path = parent + Name(gameObject);
        int transform = _file.Objects[TransformOf(gameObject)].start;
        rotation += 2f * MathF.Atan2(_file.Float(transform + 20), _file.Float(transform + 24)) * 180f / MathF.PI;
        panels.TryAdd(path, rotation); // as Transform.Find: the first of the same name
        foreach (long child in Children(gameObject)) Collect(child, path + "/", rotation, panels);
    }

    private IEnumerable<long> Scripts(string name) =>
        _file.Objects.Where(o => ScriptName(o.Key) == name).Select(o => o.Key).ToList();

    private string ScriptName(long id) =>
        _file.Objects.TryGetValue(id, out var o) && o.type == MonoBehaviour
            ? _scripts.GetValueOrDefault(_file.Reference(o.start + 16)) : null;

    // Objects of the same file a script refers to: any value that is an object ID here.
    private IEnumerable<long> References(long script) {
        (_, int start, int size) = _file.Objects[script];
        for (int i = start + 28; i <= start + size - 12; i += 4) {
            long id = _file.Int(i) == 0 ? _file.Reference(i) : 0;
            if (id != 0 && _file.Objects.ContainsKey(id)) yield return id;
        }
    }

    private bool HasScript(long id, string name) =>
        _file.Objects[id].type == GameObject && Components(id).Any(c => ScriptName(c) == name);

    private IEnumerable<long> Components(long gameObject) {
        int start = _file.Objects[gameObject].start;
        return Enumerable.Range(0, _file.Int(start)).Select(i => _file.Reference(start + 4 + 12 * i));
    }

    private string Name(long gameObject) {
        int start = _file.Objects[gameObject].start;
        return _file.Text(start + 8 + 12 * _file.Int(start), out _);
    }

    private long TransformOf(long gameObject) =>
        Components(gameObject).First(c => _file.Objects.TryGetValue(c, out var o) && o.type is Transform or RectTransform);

    private IEnumerable<long> Children(long gameObject) {
        int start = _file.Objects[TransformOf(gameObject)].start;
        return Enumerable.Range(0, _file.Int(start + 52))
            .Select(i => _file.Reference(_file.Objects[_file.Reference(start + 56 + 12 * i)].start));
    }

    private long Root(long gameObject) {
        while (true) {
            int start = _file.Objects[TransformOf(gameObject)].start;
            long parent = _file.Reference(start + 56 + 12 * _file.Int(start + 52));
            if (parent == 0) return gameObject;
            gameObject = _file.Reference(_file.Objects[parent].start);
        }
    }

    // Unity serialized file (version 22), only what is needed here.
    private class SerializedFile {
        private readonly byte[] _data;
        public readonly Dictionary<long, (int type, int start, int size)> Objects = [];

        public SerializedFile(string path) {
            _data = File.ReadAllBytes(path);
            byte[] offset = _data[32..40];
            Array.Reverse(offset); // the header is big endian
            int content = (int)BitConverter.ToInt64(offset);
            int at = Array.IndexOf(_data, (byte)0, 48) + 6;
            int[] types = new int[Int(at)];
            at += 4;
            for (int i = 0; i < types.Length; i++) {
                types[i] = Int(at);
                at += 23 + (types[i] == MonoBehaviour ? 16 : 0);
            }
            int count = Int(at);
            at += 4;
            for (int i = 0; i < count; i++, at += 24) {
                at = at + 3 & ~3;
                Objects[BitConverter.ToInt64(_data, at)] =
                    (types[Int(at + 20)], content + (int)BitConverter.ToInt64(_data, at + 8), Int(at + 16));
            }
        }

        public int Int(int at) => BitConverter.ToInt32(_data, at);
        public float Float(int at) => BitConverter.ToSingle(_data, at);
        public long Reference(int at) => BitConverter.ToInt64(_data, at + 4); // file index, then object ID

        public string Text(int at, out int next) {
            int length = Int(at);
            next = at + 4 + (length + 3 & ~3);
            return Encoding.UTF8.GetString(_data, at + 4, length);
        }
    }
}
