// Finds every type, method and field that the built NO_TOOLS.dll uses in the DLLs of the installed game (only reads them).
// One that is missing there, or has another type, throws MissingMethodException or similar in the game. Exit code 1 = failed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Mono.Cecil;

string game = "C:/Program Files (x86)/Steam/steamapps/common/Nuclear Option";
string mod = args.Length > 0 ? args[0] : Path.Combine(Here(), "../../NO_Tools/bin/check/NO_TOOLS.dll");
string[] folders = [Path.Combine(game, "NuclearOption_Data/Managed"), Path.Combine(game, "BepInEx/core")];
foreach (string folder in folders)
    if (!Directory.Exists(folder)) { Console.WriteLine("SKIPPED, the game was not found: " + folder); return 0; }
if (!File.Exists(mod)) { Console.WriteLine("FAILED, build the mod first: " + mod); return 1; }

using GameResolver resolver = new(folders);
using ModuleDefinition module = ModuleDefinition.ReadModule(mod, new ReaderParameters { AssemblyResolver = resolver });
List<string> missing = [];
int count = 0;
void Check(MemberReference member, Func<object> resolve) {
    count++;
    string problem = null;
    try { if (resolve() == null) problem = "not in the game"; }
    catch (AssemblyResolutionException ex) { problem = $"no {ex.AssemblyReference.Name}.dll in the game"; }
    if (problem != null) missing.Add($"{member.FullName}: {problem}");
}
foreach (TypeReference type in module.GetTypeReferences()) Check(type, type.Resolve);
foreach (MemberReference member in module.GetMemberReferences()) {
    if (member.DeclaringType is ArrayType) continue; // made by the runtime
    Check(member, member is MethodReference method ? method.Resolve : ((FieldReference)member).Resolve);
}
// MenuWheel.cs redirects Player.GetAxis right after the name of a zoom action in every camera; another shape would slip through.
ModuleDefinition code = resolver.Resolve(new AssemblyNameReference("Assembly-CSharp", null)).MainModule;
var zooms = code.Types.Where(t => t.BaseType?.Name == "CameraBaseState").SelectMany(t => t.Methods).Where(m => m.HasBody)
    .SelectMany(m => m.Body.Instructions, (m, i) => (Method: m, Code: i)).Where(x => x.Code.Operand is "Zoom View" or "FOV").ToList();
foreach (var (method, name) in zooms)
    if (name.Next?.Operand is not MethodReference { FullName: "System.Single Rewired.Player::GetAxis(System.String)" })
        missing.Add($"{method.FullName}: reads {name.Operand} in another way");
if (zooms.Count == 0) missing.Add("CameraBaseState: no camera reads Zoom View or FOV");
Console.WriteLine("Zoom of the cameras: " + string.Join(", ", zooms.Select(x => $"{x.Method.DeclaringType.Name}.{x.Method.Name} {x.Code.Operand}")));
foreach (string line in missing.Distinct().Order()) Console.WriteLine("FAILED " + line);
Console.WriteLine($"{count} references of {Path.GetFileName(mod)}, built {File.GetLastWriteTime(mod):yyyy-MM-dd HH:mm}");
Console.WriteLine(count > 0 && missing.Count == 0 ? "OK" : missing.Count + " failed");
return count > 0 && missing.Count == 0 ? 0 : 1;

static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path);

// Only the folders of the game: the default resolver would also look beside the mod and in the installed .NET.
class GameResolver(string[] folders) : IAssemblyResolver {
    private readonly Dictionary<string, AssemblyDefinition> _loaded = [];

    public AssemblyDefinition Resolve(AssemblyNameReference name) => Resolve(name, new ReaderParameters());

    public AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters) {
        if (_loaded.TryGetValue(name.Name, out AssemblyDefinition loaded)) return loaded;
        string file = folders.Select(f => Path.Combine(f, name.Name + ".dll")).FirstOrDefault(File.Exists)
            ?? throw new AssemblyResolutionException(name);
        parameters.AssemblyResolver = this;
        return _loaded[name.Name] = AssemblyDefinition.ReadAssembly(file, parameters);
    }

    public void Dispose() {
        foreach (AssemblyDefinition assembly in _loaded.Values) assembly.Dispose();
    }
}
