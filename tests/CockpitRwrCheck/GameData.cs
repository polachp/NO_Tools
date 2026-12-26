using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;

// Read-only look into the asset files of the installed game: which display has which panels.
class GameData {
    // Class IDs of Unity.
    private const int GameObject = 1, Transform = 4, Material = 21, MeshRenderer = 23, MeshFilter = 33, MonoBehaviour = 114, MonoScript = 115, RectTransform = 224;

    private readonly SerializedFile _file;
    private readonly Dictionary<long, string> _scripts = [];

    // Paths of all panels under the Canvas of the display and their rotation, by AircraftParameters.aircraftName.
    public readonly Dictionary<string, Dictionary<string, float>> Displays = [];

    // Triangles of the glass that shows the display, by AircraftParameters.aircraftName.
    public readonly Dictionary<string, List<Triangle>> Glasses = [];

    // Canvas is the place in the picture (canvas units from the middle), Glass in meters, x to the right, y up.
    public record Triangle(Vector2[] Canvas, Vector3[] Glass) {
        // How the glass goes with one canvas unit to the right and up, and where the middle of the picture would be.
        public (Vector3 right, Vector3 up, Vector3 middle) Map {
            get {
                Vector2 a = Canvas[1] - Canvas[0], b = Canvas[2] - Canvas[0];
                Vector3 p = Glass[1] - Glass[0], q = Glass[2] - Glass[0];
                float det = a.X * b.Y - b.X * a.Y;
                Vector3 right = (p * b.Y - q * a.Y) / det, up = (q * a.X - p * b.X) / det;
                return (right, up, Glass[0] - right * Canvas[0].X - up * Canvas[0].Y);
            }
        }

        public bool Contains(Vector2 point) {
            float Side(int i) {
                Vector2 a = Canvas[i], b = Canvas[(i + 1) % 3];
                return (b.X - a.X) * (point.Y - a.Y) - (b.Y - a.Y) * (point.X - a.X);
            }
            float s0 = Side(0), s1 = Side(1), s2 = Side(2);
            return s0 >= 0 && s1 >= 0 && s2 >= 0 || s0 <= 0 && s1 <= 0 && s2 <= 0;
        }
    }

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
        Dictionary<long, List<Triangle>> glasses = []; // aircraft prefab -> triangles
        long material = _file.Objects.First(o => o.Value.type == Material
            && _file.Text(o.Value.start, out _) == "tacScreenDisplay").Key; // TacScreen.screenMaterial of every display
        foreach ((long id, (int type, int start, int size)) in _file.Objects) {
            if (type != MeshRenderer) continue;
            int submesh = MaterialsOf(start, size).IndexOf(material);
            if (submesh < 0) continue;
            long glass = _file.Reference(start), root = Root(glass);
            long filter = Components(glass).First(c => _file.Objects[c].type == MeshFilter);
            if (!displays.ContainsKey(root)) continue;
            if (!glasses.ContainsKey(root)) glasses[root] = [];
            glasses[root].AddRange(Mesh(_file.Reference(_file.Objects[filter].start + 12), submesh, folder));
        }
        foreach (long definition in Scripts("AircraftDefinition")) {
            List<long> references = References(definition).ToList();
            long prefab = references.FirstOrDefault(displays.ContainsKey);
            long parameters = references.FirstOrDefault(r => ScriptName(r) == "AircraftParameters");
            if (prefab == 0 || parameters == 0) continue;
            _file.Text(_file.Objects[parameters].start + 28, out int next);
            string name = _file.Text(next, out _);
            Dictionary<string, float> panels = Displays[name] = [];
            Glasses[name] = glasses.GetValueOrDefault(prefab) ?? [];
            long canvas = Children(displays[prefab]).First(c => Name(c) == "Canvas");
            foreach (long child in Children(canvas)) Collect(child, "", 0f, panels);
        }
    }

    // The list of materials in a renderer: the first count followed by that many materials.
    private List<long> MaterialsOf(int start, int size) {
        for (int i = start + 60; i <= start + size - 16; i += 4) {
            int count = _file.Int(i);
            if (count is < 1 or > 12 || i + 4 + 12 * count > start + size) continue;
            List<long> materials = Enumerable.Range(0, count).Select(m => _file.Reference(i + 4 + 12 * m)).ToList();
            if (materials.All(m => _file.Objects.TryGetValue(m, out var o) && o.type == Material)) return materials;
        }
        return [];
    }

    // The fields of a Mesh of Unity 6000.3 in their order. The glass objects have no rotation or scale in the prefabs.
    private IEnumerable<Triangle> Mesh(long id, int submesh, string folder) {
        (_, int at, int size) = _file.Objects[id];
        int end = at + size;
        _file.Text(at, out at);
        int submeshes = _file.Int(at), sub = at + 4 + 48 * submesh;
        at += 4 + 48 * submeshes;
        for (int i = 0; i < 4; i++, at += 4)
            if (_file.Int(at) != 0) throw new InvalidDataException("mesh with blend shapes");
        at += 4 + 64 * _file.Int(at); // bind poses
        at += 4 + 4 * _file.Int(at); // bones
        at += 4; // root bone
        at += 4 + 24 * _file.Int(at); // bounds of the bones
        at += 4 + 4 * _file.Int(at); // bone weights
        if ((_file.Int(at) & 0xff) != 0) throw new InvalidDataException("compressed mesh");
        bool wide = _file.Int(at + 4) != 0;
        int indices = at + 12;
        at = indices + (_file.Int(at + 8) + 3 & ~3);
        int vertices = _file.Int(at), channels = at + 8;
        at = channels + 4 * _file.Int(at + 4);
        byte[] data = _file.Bytes(at + 4, _file.Int(at));
        if (data.Length == 0) { // in the .resS file: offset, size, name
            int name = at + 4;
            while (name < end && !(_file.Int(name) == 21 && _file.Text(name, out _) == "resources.assets.resS")) name += 4;
            using FileStream stream = File.OpenRead(Path.Combine(folder, "resources.assets.resS"));
            stream.Position = _file.Long(name - 12);
            data = new byte[_file.Int(name - 4)];
            stream.ReadExactly(data);
        }

        // channel: stream, offset, format (0 = float, 1 = half), dimension
        byte[] Channel(int i) => _file.Bytes(channels + 4 * i, 4);
        int[] strides = new int[4], starts = new int[4];
        for (int i = 0; i < (at - channels) / 4; i++) {
            byte[] c = Channel(i);
            int width = c[2] switch { 0 or 10 or 11 => 4, 1 or 4 or 5 or 8 or 9 => 2, _ => 1 };
            if (c[3] != 0) strides[c[0]] = Math.Max(strides[c[0]], c[1] + width * (c[3] & 15) + 3 & ~3);
        }
        for (int i = 1; i < 4; i++) starts[i] = starts[i - 1] + strides[i - 1] * vertices + 15 & ~15;
        float Value(int channel, int vertex, int component) {
            byte[] c = Channel(channel);
            int start = starts[c[0]] + strides[c[0]] * vertex + c[1];
            return c[2] == 1 ? (float)BitConverter.ToHalf(data, start + 2 * component) : BitConverter.ToSingle(data, start + 4 * component);
        }

        int first = _file.Int(sub) / (wide ? 4 : 2), count = _file.Int(sub + 4), offset = _file.Int(sub + 12);
        int Index(int i) => offset + (wide ? _file.Int(indices + 4 * i) : _file.Int(indices + 2 * i) & 0xffff);
        for (int i = first; i < first + count; i += 3) {
            int[] v = [Index(i), Index(i + 1), Index(i + 2)];
            yield return new Triangle(
                v.Select(n => new Vector2(Value(4, n, 0) * 1024 - 512, Value(4, n, 1) * 512 - 256)).ToArray(),
                v.Select(n => new Vector3(Value(0, n, 0), Value(0, n, 1), Value(0, n, 2))).ToArray());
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
        public long Long(int at) => BitConverter.ToInt64(_data, at);
        public byte[] Bytes(int at, int length) => _data[at..(at + length)];
        public float Float(int at) => BitConverter.ToSingle(_data, at);
        public long Reference(int at) => BitConverter.ToInt64(_data, at + 4); // file index, then object ID

        public string Text(int at, out int next) {
            int length = Int(at);
            next = at + 4 + (length + 3 & ~3);
            return Encoding.UTF8.GetString(_data, at + 4, length);
        }
    }
}
