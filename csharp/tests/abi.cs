#:property TargetFramework=net10.0
#:property Nullable=enable
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

// Optional source comparison. No engine checkout is needed to generate or build the SDK.
static string Sdk([CallerFilePath] string path = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, ".."));
string sdk = Sdk();
string engine = args.Length == 1 ? Path.GetFullPath(args[0]) : Path.GetFullPath(Path.Combine(sdk, "../../vera20k"));
string ext = Path.Combine(engine, "crates/wasm-ext");
string Rust(string path) => Regex.Replace(File.ReadAllText(Path.Combine(ext, path)), @"//[^\n]*", "");
string tables = File.ReadAllText(Path.Combine(sdk, "Vera20k.Sdk/Generated/Tables.cs"));
string imports = File.ReadAllText(Path.Combine(sdk, "Vera20k.Sdk/Generated/Imports.cs"));
using var abi = JsonDocument.Parse(File.ReadAllText(Path.Combine(sdk, "tools/abi.json")));
var bindings = Regex.Matches(imports, @"\[JSImport\(""(\w+)"", ""([^""]+)""\)\]\s*public static extern (\w+) \w+\(([^)]*)\);")
    .ToDictionary(m => m.Groups[2].Value + "/" + m.Groups[1].Value);
static string TypeOf(string type) => type switch
{
    "int" => "i32", "long" => "i64", "void" => "none", _ => throw new InvalidDataException(type)
};
string lib = Rust("abi/src/lib.rs"), client = Rust("abi/src/client.rs");
var expected = new HashSet<string>();
foreach (var (world, file) in new[] { ("sim", "host"), ("client", "client_host"), ("copilot", "copilot_host"), ("decoder", "decoder_host") })
{
    string source = world switch { "client" => client, "decoder" => Rust("abi/src/decoder.rs"), _ => lib };
    string module = Regex.Match(source, @"pub const " + world.ToUpperInvariant() + @"_IMPORT_MODULE:\s*&str\s*=\s*""([^""]+)"";").Groups[1].Value;
    if (module.Length == 0) throw new InvalidDataException("Missing import module for " + world);
    string host = Rust("src/" + file + ".rs");
    var registrations = Regex.Matches(host,
        @"\$wrap!\(\s*(?:\w+,\s*)?""(\w+)"",\s*\w+\(([^)]*)\)\s*->\s*(i32|i64|\(\))\s*\);");
    if (registrations.Count == 0 || registrations.Count != Regex.Count(host, @"\$wrap!"))
        throw new InvalidDataException("Missing or unrecognized host registration in " + file);
    foreach (Match m in registrations)
    {
        string key = module + "/" + m.Groups[1].Value;
        if (!expected.Add(key) || !bindings.TryGetValue(key, out var method) || !abi.RootElement.TryGetProperty(key, out var declaration))
            throw new InvalidDataException("Missing or duplicate binding for " + key);
        string result = m.Groups[3].Value == "()" ? "none" : m.Groups[3].Value;
        var parameters = Regex.Matches(m.Groups[2].Value, @":\s*(\w+)").Select(p => p.Groups[1].Value).ToArray();
        var managed = Regex.Matches(method.Groups[4].Value, @"(\w+)\s+@\w+").Select(p => TypeOf(p.Groups[1].Value));
        if (declaration.GetProperty("module").GetString() != module || declaration.GetProperty("result").GetString() != result ||
            TypeOf(method.Groups[3].Value) != result || !parameters.SequenceEqual(managed) ||
            !parameters.SequenceEqual(declaration.GetProperty("parameters").EnumerateArray().Select(p => p.GetString())))
            throw new InvalidDataException("Signature mismatch for " + key);
    }
}
if (expected.Count != bindings.Count || expected.Count != abi.RootElement.EnumerateObject().Count())
    throw new InvalidDataException("Extra SDK or manifest imports.");
Console.WriteLine($"PASS {expected.Count} host registrations, C# bindings and finalizer signatures");

static string Normalize(string name) => name.Replace(".", "").Replace("_", "").ToLowerInvariant();
static Dictionary<int, string> Entries(string source, string constant, int start)
{
    var table = Regex.Match(source, @"pub const " + constant + @":[^=]+=\s*&?\[([\s\S]*?)\];");
    if (!table.Success) throw new InvalidDataException("Missing table " + constant);
    return Regex.Matches(table.Groups[1].Value, @"""([\w.]+)""|\bNone\b")
        .Select((m, i) => (Id: i + start, Name: m.Groups[1].Value)).Where(x => x.Name.Length != 0)
        .ToDictionary(x => x.Id, x => x.Name);
}
void Compare(string type, Dictionary<int, string> entries, bool exact = true)
{
    string body = Regex.Match(tables, @"public enum " + type + @"\s*\{([^}]+)\}").Groups[1].Value;
    var actual = Regex.Matches(body, @"(\w+)\s*=\s*(\d+),").ToDictionary(m => int.Parse(m.Groups[2].Value), m => m.Groups[1].Value);
    foreach (var (id, name) in entries)
        if (!actual.TryGetValue(id, out var value) || Normalize(name) != Normalize(value))
            throw new InvalidDataException($"Expected {type}.{name} = {id}, found {value}");
    if (entries.Count == 0 || exact && actual.Count != entries.Count) throw new InvalidDataException("Unexpected entries for " + type);
    Console.WriteLine($"PASS {entries.Count} engine entries for {type}");
}

Compare("Prop", Entries(lib, "PROPERTIES", 0));
var actions = Rust("abi/src/action_kinds.rs");
Compare("ActionKind", Entries(actions, "STOCK_ACTIONS", 0).Concat(Entries(actions, "ATOMIC_ACTIONS", 1000)).ToDictionary());
var events = Rust("abi/src/event_kinds.rs");
var eventIds = Entries(events, "STOCK_EVENTS", 0).Concat(Entries(events, "DELIVERED_EVENTS", 1000)).ToDictionary();
foreach (Match m in Regex.Matches(Rust("abi/src/decide.rs"), @"pub const EVENT_(\w+): i32 = (\d+);"))
    eventIds.TryAdd(int.Parse(m.Groups[2].Value), m.Groups[1].Value);
Compare("EventKind", eventIds);
foreach (var (type, block) in new[] { ("ClientEvent", "client_event"), ("NodeKind", "node_kind"), ("ClientActionKind", "client_action") })
{
    string body = Regex.Match(client, "pub mod " + block + @"\s*\{([^}]+)").Groups[1].Value;
    Compare(type, Regex.Matches(body, @"pub const (\w+): i32 = (\d+);")
        .ToDictionary(m => int.Parse(m.Groups[2].Value), m => m.Groups[1].Value));
}
// Teams, triggers and tags are reserved by the RFC, with no current engine constants.
Compare("QueryScope", Regex.Matches(lib, @"pub const SCOPE_(\w+): i32 = (\d+);")
    .ToDictionary(m => int.Parse(m.Groups[2].Value), m => m.Groups[1].Value), exact: false);
