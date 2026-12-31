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
var errors = new List<string>();
void CheckImport(string module, Match m)
{
    string key = module + "/" + m.Groups[1].Value;
    if (!expected.Add(key) || !bindings.TryGetValue(key, out var method) || !abi.RootElement.TryGetProperty(key, out var declaration))
    {
        errors.Add("Missing or duplicate binding for " + key);
        return;
    }
    string result = m.Groups[3].Value == "()" ? "none" : m.Groups[3].Value;
    var parameters = Regex.Matches(m.Groups[2].Value, @":\s*(\w+)").Select(p => p.Groups[1].Value).ToArray();
    var managed = Regex.Matches(method.Groups[4].Value, @"(\w+)\s+@\w+").Select(p => TypeOf(p.Groups[1].Value));
    if (declaration.GetProperty("module").GetString() != module || declaration.GetProperty("result").GetString() != result ||
        TypeOf(method.Groups[3].Value) != result || !parameters.SequenceEqual(managed) ||
        !parameters.SequenceEqual(declaration.GetProperty("parameters").EnumerateArray().Select(p => p.GetString())))
        errors.Add("Signature mismatch for " + key);
}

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
    foreach (Match m in registrations) CheckImport(module, m);
}

// The transport has its own linker and allowlist, separate from wasm-ext and WASI.
string netAbi = Rust("../wasm-net/src/abi.rs");
string netHost = Rust("../wasm-net/src/lib.rs");
string netModule = Regex.Match(netAbi, @"pub const NET_IMPORT_MODULE:\s*&str\s*=\s*""([^""]+)"";").Groups[1].Value;
var netBindings = Regex.Matches(netHost,
    @"func_wrap\(\s*abi::NET_IMPORT_MODULE,\s*""(\w+)"",\s*\|[^|]*?HostState>,([^|]+)\|\s*->\s*(i32|i64|\(\))");
var allowed = Entries(netAbi, "NET_IMPORTS", 0).Values.ToHashSet();
if (netModule.Length == 0 || netBindings.Count == 0 || netBindings.Count != Regex.Count(netHost, @"func_wrap\(\s*abi::NET_IMPORT_MODULE,") ||
    !allowed.SetEquals(netBindings.Select(m => m.Groups[1].Value)))
    throw new InvalidDataException("Network registrations do not match NET_IMPORTS.");
foreach (Match m in netBindings) CheckImport(netModule, m);
if (!Entries(netAbi, "WASI_ALLOWED_IMPORTS", 0).ContainsValue("fd_write") ||
    !netAbi.Contains("WASI_PREVIEW1_MODULE: &str = \"wasi_snapshot_preview1\""))
    errors.Add("Transport stdout requires wasi_snapshot_preview1/fd_write.");
var manifest = abi.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
foreach (var key in bindings.Keys.Union(manifest).Except(expected)) errors.Add("Unexpected import " + key);
if (manifest.Distinct().Count() != manifest.Length) errors.Add("Duplicate import in finalizer manifest.");
if (errors.Count == 0) Console.WriteLine($"PASS {expected.Count} host registrations, C# bindings and finalizer signatures");

static string Normalize(string name) => name.Replace(".", "").Replace("_", "").ToLowerInvariant();
static int Constant(string source, string name)
{
    var id = Regex.Match(source, @"pub const " + name + @":\s*i32\s*=\s*(\d+);");
    return id.Success ? int.Parse(id.Groups[1].Value) : throw new InvalidDataException("Missing constant " + name);
}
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
    int before = errors.Count;
    foreach (var (id, name) in entries)
        if (!actual.TryGetValue(id, out var value) || Normalize(name) != Normalize(value))
            errors.Add($"Expected {type}.{name} = {id}, found {value}");
    if (entries.Count == 0) errors.Add("Empty engine table for " + type);
    if (exact)
        foreach (int id in actual.Keys.Except(entries.Keys)) errors.Add($"Unexpected {type}.{actual[id]} = {id}");
    if (before == errors.Count) Console.WriteLine($"PASS {entries.Count} engine entries for {type}");
}

Compare("Prop", Entries(lib, "PROPERTIES", 0));
var actions = Rust("abi/src/action_kinds.rs");
Compare("ActionKind", Entries(actions, "STOCK_ACTIONS", 0)
    .Concat(Entries(actions, "ATOMIC_ACTIONS", Constant(actions, "FIRST_ATOMIC_ACTION"))).ToDictionary());
var events = Rust("abi/src/event_kinds.rs");
var eventIds = Entries(events, "STOCK_EVENTS", 0)
    .Concat(Entries(events, "DELIVERED_EVENTS", Constant(events, "FIRST_DELIVERED_EVENT"))).ToDictionary();
var eventSources = new Dictionary<string, string>
{
    ["triggers"] = Rust("abi/src/triggers.rs"),
    ["decide"] = Rust("abi/src/decide.rs")
};
// Sparse event tables refer to constants. Their positions are not IDs.
foreach (string table in new[] { "STANDARD_PLAYER_EVENTS", "DECISION_EVENT_NAMES" })
{
    var body = Regex.Match(events, "pub const " + table + @":[^=]+=\s*&\[(.*?)\];", RegexOptions.Singleline).Groups[1].Value;
    var rows = Regex.Matches(body, @"\(\s*crate::(\w+)::(EVENT_\w+),\s*""(\w+)""\s*,?\s*\)");
    if (rows.Count == 0 || rows.Count != Regex.Count(body, @"""[^""]+"""))
        throw new InvalidDataException("Missing or unrecognized event table " + table);
    foreach (Match row in rows)
    {
        int id = Constant(eventSources[row.Groups[1].Value], row.Groups[2].Value);
        if (!eventIds.TryAdd(id, row.Groups[3].Value))
            errors.Add($"Duplicate event ID {id} for {row.Groups[3].Value}");
    }
}
// The name table and the simulation's emission/decision constants must agree.
foreach (var source in eventSources.Values)
foreach (Match m in Regex.Matches(source, @"pub const EVENT_(\w+):\s*i32\s*=\s*(\d+);"))
{
    int id = int.Parse(m.Groups[2].Value);
    string name = m.Groups[1].Value == "MODULE" ? "ModuleEvent" : m.Groups[1].Value;
    if (!eventIds.TryGetValue(id, out string? row) || Normalize(name) != Normalize(row))
        errors.Add($"Engine EVENT_{m.Groups[1].Value} = {id} disagrees with event table entry '{row}'");
}
Compare("EventKind", eventIds);
foreach (var (type, source, block) in new[]
{
    ("ClientEvent", client, "client_event"), ("NodeKind", client, "node_kind"),
    ("ClientActionKind", client, "client_action"), ("RefuseReason", lib, "refuse_reason"),
    ("CommandIssuer", lib, "command_issuer"), ("RoutineKind", lib, "routine_kind")
})
{
    string body = Regex.Match(source, "pub mod " + block + @"\s*\{([^}]+)").Groups[1].Value;
    Compare(type, Regex.Matches(body, @"pub const (\w+):\s*i(?:32|64)\s*=\s*(\d+);")
        .ToDictionary(m => int.Parse(m.Groups[2].Value), m => m.Groups[1].Value));
}
Compare("EngageResult", Regex.Matches(lib, @"pub const ENGAGE_(\w+): i64 = (\d+);")
    .ToDictionary(m => int.Parse(m.Groups[2].Value), m => m.Groups[1].Value));
// Teams, triggers and tags are reserved by the RFC, with no current engine constants.
Compare("QueryScope", Regex.Matches(lib, @"pub const SCOPE_(\w+): i32 = (\d+);")
    .ToDictionary(m => int.Parse(m.Groups[2].Value), m => m.Groups[1].Value), exact: false);

Compare("FactoryKind", Entries(lib, "FACTORY_KINDS", 0));
if (errors.Count > 0)
{
    foreach (string error in errors) Console.Error.WriteLine(error);
    Environment.ExitCode = 1;
}
