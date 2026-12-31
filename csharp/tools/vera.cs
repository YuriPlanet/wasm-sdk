#:property TargetFramework=net10.0
#:property PublishAot=false
using System.Diagnostics;
using System.Formats.Tar;
using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Vera20k.Tools;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            switch (args)
            {
                case ["generate"]:
                    Generator.Run(FindSdk());
                    break;
                case ["exports", var world, var moduleType, var output]:
                    ModuleExports.Write(world, moduleType, output);
                    break;
                case ["scalar-corelib", var input, var output]:
                    ScalarCoreLib.Write(input, output);
                    break;
                case ["prepare", var input, var output]:
                    Prepare(input, output);
                    break;
                case ["memory-check", var world, var source, var seats, var memoryMiB]:
                    Console.WriteLine("Wasm memory maximum: " + MemoryPolicy.Pages(world, source, seats, memoryMiB) / 16 + " MiB");
                    break;
                case ["finalize", var input, var interop, var layout, var config, var world, var output, var optimizer, var source, var seats, var memoryMiB]:
                    int pages = MemoryPolicy.Pages(world, source, seats, memoryMiB);
                    Finalizer.Run(input, interop, layout, config, world, output, await NativeTools.ResolveOptimizer(optimizer), pages);
                    break;
                case ["finalize", var input, var interop, var layout, var config, var world, var output, var optimizer]:
                    Finalizer.Run(input, interop, layout, config, world, output, await NativeTools.ResolveOptimizer(optimizer), world == "net" ? 2048 : world == "decoder" ? 1024 : world is "bot" or "copilot" ? 512 : 256);
                    break;
                case ["setup"]:
                    Console.WriteLine(await NativeTools.ResolveOptimizer(""));
                    break;
                default:
                    Console.WriteLine("dotnet run csharp/tools/vera.cs -- generate|setup");
                    return args.Length == 0 || args is ["--help"] ? 0 : 1;
            }
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    internal static string FindSdk([CallerFilePath] string source = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, ".."));

    private static void Prepare(string input, string output)
    {
        var layout = JsonNode.Parse(File.ReadAllText(input))!.AsObject();
        // Runtime materialization places its globals and heap after this reservation.
        var offset = checked((layout["applicationStaticDataEnd"]!.GetValue<int>() + 7) & ~7);
        layout["applicationStaticDataEnd"] = checked(offset + 32768);
        var text = layout.ToJsonString(new() { WriteIndented = true }) + "\n";
        if (!File.Exists(output) || File.ReadAllText(output) != text) File.WriteAllText(output, text);
    }
}

internal static class MemoryPolicy
{
    public static int Pages(string world, string source, string seatsText, string memoryText)
    {
        if (world is not ("rules" or "ui" or "bot" or "copilot" or "decoder" or "net")) throw new InvalidDataException("VeraWorld must be rules, ui, bot, copilot, decoder or net.");
        if (source is not ("map" or "mod")) throw new InvalidDataException("VeraModuleSource must be map or mod.");
        // Current engine SKIRMISH_MAX_SLOT_COUNT is 120; do not assume an eight-player room.
        if (!int.TryParse(seatsText, NumberStyles.None, CultureInfo.InvariantCulture, out int seats) || seats is < 0 or > 120)
            throw new InvalidDataException("VeraModAiSeats must be an integer from 0 to 120.");
        if (seats != 0 && (source != "mod" || world != "rules"))
            throw new InvalidDataException("VeraModAiSeats applies only to Mod rules modules.");
        int limit = world switch
        {
            "net" => 128,
            "decoder" => 64,
            "bot" or "copilot" => 32,
            _ => source == "mod" ? 32 + seats * 8 : 16
        };
        if (!int.TryParse(memoryText, NumberStyles.None, CultureInfo.InvariantCulture, out int memory) || memory < 1 || memory > limit)
            throw new InvalidDataException($"VeraMemoryMiB must be an integer from 1 to {limit} for this module.");
        return memory * 16;
    }
}


internal static class ModuleExports
{
    public static bool ReturnsInt(string name) =>
        name is "buffer" or "open" or "decrypt_block" ||
        name.StartsWith("vera_net_", StringComparison.Ordinal) && name != "vera_net_free";

    public static void Write(string world, string moduleType, string output)
    {
        if (!Regex.IsMatch(moduleType, @"\A(?:global::)?[A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*\z"))
            throw new InvalidDataException("VeraModuleType must be a qualified C# type name.");
        if (!moduleType.StartsWith("global::", StringComparison.Ordinal)) moduleType = "global::" + moduleType;
        var methods = world switch
        {
            "rules" or "bot" or "copilot" => new (string Export, string Method, string Parameters, string Arguments)[]
            {
                ("vera_init", "OnInit", "", ""),
                ("on_scenario_start", "OnScenarioStart", "", ""),
                ("on_rules", "OnRules", "", ""),
                ("on_frame", "OnFrame", "", ""),
                ("on_events", "OnEvents", "int pointer, int count", "pointer, count"),
                ("on_decide", "OnDecide", "int pointer, int count", "pointer, count"),
                ("on_message", "OnMessage", "long from, int pointer, int length", "from, pointer, length")
            },
            "net" =>
            [
                ("vera_net_init", "OnInit", "", ""),
                ("vera_net_host_start", "OnHostStart", "int primaryPort, int alternatePort", "primaryPort, alternatePort"),
                ("vera_net_alloc", "Alloc", "int length", "length"),
                ("vera_net_connect", "Connect", "int pointer, int length", "pointer, length"),
                ("vera_net_free", "Free", "int pointer, int length", "pointer, length"),
                ("vera_net_poll", "OnPoll", "long elapsedMs", "elapsedMs"),
                ("vera_net_stop", "OnStop", "", "")
            ],
            "decoder" =>
            [
                ("buffer", "Buffer", "int length", "length"),
                ("open", "Open", "int pointer, int length", "pointer, length"),
                ("decrypt_block", "DecryptBlock", "int handle, long index, int input, int length, int output", "handle, index, input, length, output"),
                ("close", "Close", "int handle", "handle")
            ],
            "ui" =>
            [
                ("client_init", "OnInit", "", ""),
                ("client_on_start", "OnStart", "", ""),
                ("client_on_render", "OnRender", "float elapsed, float interpolation", "elapsed, interpolation"),
                ("client_on_events", "OnEvents", "int pointer, int count", "pointer, count")
            ],
            _ => throw new InvalidDataException("VeraWorld must be rules, ui, bot, copilot, decoder or net.")
        };
        string baseType = world switch { "rules" => "RulesModule", "bot" => "BotModule", "copilot" => "CopilotModule", "decoder" => "DecoderModule", "net" => "NetModule", _ => "ClientModule" };
        var text = new StringBuilder("// Generated by Vera20k.Mod.targets.\nnamespace Vera20k.Generated;\ninternal static class ModuleExports\n{\n");
        text.AppendLine($"    private static readonly global::Vera20k.{baseType} module = new {moduleType}();");
        text.AppendLine("    public static void Main() { }");
        foreach (var method in methods)
        {
            if (world is ("bot" or "copilot") && method.Export == "on_rules") continue;
            text.AppendLine($"    [global::System.Runtime.InteropServices.JavaScript.JSExport(\"{method.Export}\")]");
            string result = ReturnsInt(method.Export) ? "int" : "void";
            text.AppendLine($"    public static {result} {method.Method}({method.Parameters}) => module.{method.Method}({method.Arguments});");
        }
        text.AppendLine("}");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        if (!File.Exists(output) || File.ReadAllText(output) != text.ToString()) File.WriteAllText(output, text.ToString());
    }
}

internal static class ScalarCoreLib
{
    public static void Write(string input, string output)
    {
        byte[] bytes = File.ReadAllBytes(input);
        using var reader = new PEReader(new MemoryStream(bytes));
        var metadata = reader.GetMetadataReader();
        int changed = 0;
        int packedSimdGetter = 0;
        foreach (var handle in metadata.TypeDefinitions)
        {
            var type = metadata.GetTypeDefinition(handle);
            if (metadata.GetString(type.Namespace) != "System.Runtime.Intrinsics.Wasm" || metadata.GetString(type.Name) != "PackedSimd") continue;
            foreach (var methodHandle in type.GetMethods())
                if (metadata.GetString(metadata.GetMethodDefinition(methodHandle).Name) == "get_IsSupported")
                    packedSimdGetter = System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(methodHandle);
        }
        if (packedSimdGetter == 0) throw new InvalidDataException("Missing PackedSimd capability getter.");
        var opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(OpCode))
            .Select(field => (OpCode)field.GetValue(null)!).ToDictionary(opcode => unchecked((ushort)opcode.Value));
        foreach (var methodHandle in metadata.MethodDefinitions)
        {
            var method = metadata.GetMethodDefinition(methodHandle);
            if (method.RelativeVirtualAddress == 0) continue;
            var il = reader.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!;
            int start = BodyOffset(reader, bytes, method.RelativeVirtualAddress);
            for (int index = 0; index < il.Length;)
            {
                int instruction = index;
                ushort code = il[index++];
                if (code == 0xfe) code = (ushort)(0xfe00 | il[index++]);
                var opcode = opcodes[code];
                if (opcode == OpCodes.Call && BitConverter.ToInt32(il, index) == packedSimdGetter)
                {
                    bytes[start + instruction] = 0x16;
                    Array.Clear(bytes, start + instruction + 1, 4);
                }
                index += opcode.OperandType switch
                {
                    OperandType.InlineNone => 0,
                    OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                    OperandType.InlineVar => 2,
                    OperandType.InlineI8 or OperandType.InlineR => 8,
                    OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, index),
                    _ => 4
                };
            }
        }
        foreach (var handle in metadata.TypeDefinitions)
        {
            var type = metadata.GetTypeDefinition(handle);
            var fullName = metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name);
            if (fullName is not ("System.Numerics.Vector" or "System.Runtime.Intrinsics.Vector128")) continue;
            foreach (var methodHandle in type.GetMethods())
            {
                var method = metadata.GetMethodDefinition(methodHandle);
                if (metadata.GetString(method.Name) != "get_IsHardwareAccelerated") continue;
                var body = reader.GetMethodBody(method.RelativeVirtualAddress);
                if (body.GetILBytes() is not [0x17, 0x2a])
                    throw new InvalidDataException("Unsupported NetWasm SIMD getter in " + fullName);
                bytes[BodyOffset(reader, bytes, method.RelativeVirtualAddress)] = 0x16; // ldc.i4.0, selecting CoreLib's scalar paths.
                changed++;
            }
        }
        if (changed != 2) throw new InvalidDataException("Expected two NetWasm SIMD capability getters.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        if (!File.Exists(output) || !File.ReadAllBytes(output).AsSpan().SequenceEqual(bytes)) File.WriteAllBytes(output, bytes);
    }

    private static int BodyOffset(PEReader reader, byte[] bytes, int rva)
    {
        var section = reader.PEHeaders.SectionHeaders.Single(section => rva >= section.VirtualAddress && rva < section.VirtualAddress + section.SizeOfRawData);
        int start = section.PointerToRawData + rva - section.VirtualAddress;
        int headerSize = (bytes[start] & 3) == 2 ? 1 : (bytes[start + 1] >> 4) * 4;
        return start + headerSize;
    }
}

internal static class ProcessRunner
{
    public static int Run(string executable, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start " + executable);
        process.WaitForExit();
        return process.ExitCode;
    }

    public static string Capture(string executable, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start " + executable);
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(stdout, stderr);
        if (process.ExitCode != 0) throw new InvalidOperationException(executable + " failed. " + stderr.Result);
        return stdout.Result;
    }

    public static void Require(string executable, params string[] arguments)
    {
        if (Run(executable, arguments) != 0) throw new InvalidOperationException(executable + " failed.");
    }
}



internal sealed class ModConfig
{
    public List<string> Actions { get; set; } = [];
    public List<VariableConfig> Vars { get; set; } = [];
    public List<string> Notify { get; set; } = [];
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static ModConfig Read(string file)
    {
        var config = JsonSerializer.Deserialize<ModConfig>(File.ReadAllText(file), Options)
            ?? throw new InvalidDataException("vera.json must be an object.");
        Names(config.Actions, "action");
        Names(config.Vars.Select(variable => variable.Name), "variable");
        Names(config.Notify, "notification");
        if (config.Vars.Count > 4096 || config.Notify.Count > 4096)
            throw new InvalidDataException("At most 4096 variables and 4096 notifications may be declared.");
        var notificationIds = config.Notify.Select(NotificationId).ToArray();
        if (notificationIds.Contains(-1) || notificationIds.Distinct().Count() != notificationIds.Length)
            throw new InvalidDataException("Notification names have a hash collision or hash to -1.");
        if (config.Actions.Select(ActionKey).Distinct().Count() != config.Actions.Count)
            throw new InvalidDataException("Named actions have a hash collision.");
        foreach (var variable in config.Vars)
        {
            if (variable.Scope is not ("global" or "house" or "object")) throw new InvalidDataException("Invalid variable scope: " + variable.Name);
            if (variable.Visibility is not ("private" or "allies" or "insight" or "public")) throw new InvalidDataException("Invalid visibility: " + variable.Name);
            if (variable.Visibility == "insight" && variable.Scope != "object") throw new InvalidDataException("insight requires object scope.");
            _ = variable.InitialValue;
        }
        return config;
    }

    private static void Names(IEnumerable<string> names, string label)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            if (name == null || name.Length is < 1 or > ushort.MaxValue || name.Any(character => character > 127))
                throw new InvalidDataException(label + " names must have 1..65535 ASCII bytes.");
            if (!used.Add(name)) throw new InvalidDataException("Duplicate " + label + ": " + name);
        }
    }

    private static int NotificationId(string name)
    {
        uint hash = 0x811c9dc5;
        foreach (char character in name.ToLowerInvariant())
            hash = unchecked((hash ^ (byte)character) * 0x01000193);
        return (int)hash;
    }

    internal static int ActionKey(string name) => (NotificationId(name) & 0x3fffffff) | 0x40000000;

    public void WriteSections(Stream output, string world, int offset, int capacity)
    {
        if (world is "decoder" or "net") return;
        Section(output, "vera.delivery", writer => { writer.Write((byte)1); writer.Write(offset); writer.Write(capacity); });
        if (world is ("bot" or "copilot") && Vars.Count > 0)
            throw new InvalidDataException("Bot modules cannot declare variables (vera.vars).");
        if (world == "ui") return;
        if (Notify.Count > 0) Section(output, "vera.notify", writer =>
        {
            writer.Write((byte)1); writer.Write(Notify.Count);
            foreach (var name in Notify) Name(writer, name);
        });
        if (Actions.Count > 0) Section(output, "vera.actions", writer =>
        {
            writer.Write((byte)1); writer.Write(Actions.Count);
            foreach (var name in Actions) { Name(writer, name); writer.Write(ActionKey(name)); }
        });
        if (Vars.Count > 0) Section(output, "vera.vars", writer =>
        {
            writer.Write((byte)1); writer.Write(Vars.Count);
            foreach (var variable in Vars)
            {
                Name(writer, variable.Name);
                writer.Write((byte)Array.IndexOf(["global", "house", "object"], variable.Scope));
                writer.Write((byte)Array.IndexOf(["private", "allies", "insight", "public"], variable.Visibility));
                writer.Write(variable.InitialValue);
            }
        });
    }

    private static void Name(BinaryWriter writer, string name)
    {
        var bytes = Encoding.ASCII.GetBytes(name);
        writer.Write((ushort)bytes.Length); writer.Write(bytes);
    }

    private static void Section(Stream output, string name, Action<BinaryWriter> write)
    {
        using var body = new MemoryStream();
        var nameBytes = Encoding.UTF8.GetBytes(name);
        Leb(body, nameBytes.Length);
        body.Write(nameBytes);
        using (var writer = new BinaryWriter(body, Encoding.UTF8, leaveOpen: true)) write(writer);
        output.WriteByte(0);
        Leb(output, checked((int)body.Length));
        body.Position = 0;
        body.CopyTo(output);
    }

    private static void Leb(Stream stream, int value)
    {
        do { int next = value & 127; value >>>= 7; stream.WriteByte((byte)(next | (value > 0 ? 128 : 0))); } while (value > 0);
    }
}

internal sealed class VariableConfig
{
    public string Name { get; set; } = "";
    public string Scope { get; set; } = "global";
    public string Visibility { get; set; } = "private";
    public JsonElement Initial { get; set; }
    [JsonIgnore]
    public long InitialValue => Initial.ValueKind switch
    {
        JsonValueKind.Undefined => 0,
        JsonValueKind.String => long.Parse(Initial.GetString()!, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture),
        JsonValueKind.Number => Initial.GetInt64(),
        _ => throw new InvalidDataException("Variable initial must be an i64 integer or decimal string.")
    };
}

internal static class NativeTools
{
    private const string Version = "132";

    public static async Task<string> ResolveOptimizer(string configured)
    {
        configured = string.IsNullOrWhiteSpace(configured) ? Environment.GetEnvironmentVariable("VERA_WASM_OPT") ?? "" : configured;
        if (configured.Length > 0) { CheckVersion(configured); return configured; }
        var platform = (OperatingSystem.IsWindows(), OperatingSystem.IsMacOS(), RuntimeInformation.ProcessArchitecture) switch
        {
            (true, _, Architecture.X64) => "x86_64-windows",
            (_, true, Architecture.Arm64) => "arm64-macos",
            (_, true, Architecture.X64) => "x86_64-macos",
            (false, false, Architecture.X64) when OperatingSystem.IsLinux() => "x86_64-linux",
            (false, false, Architecture.Arm64) when OperatingSystem.IsLinux() => "aarch64-linux",
            _ => throw new PlatformNotSupportedException("Set VERA_WASM_OPT to a native Binaryen 132 wasm-opt executable.")
        };
        var executable = OperatingSystem.IsWindows() ? "wasm-opt.exe" : "wasm-opt";
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vera20k", "wasm-sdk", "binaryen-" + Version, platform);
        var tool = Path.Combine(directory, executable);
        Directory.CreateDirectory(directory);
        // Rules and UI may start concurrently during solution builds.
        using var installLock = await AcquireLock(Path.Combine(directory, "install.lock"));
        if (File.Exists(tool)) { CheckVersion(tool); return tool; }
        var archive = Path.Combine(directory, Guid.NewGuid() + ".tar.gz");
        var staging = tool + ".tmp";
        var asset = "binaryen-version_" + Version + "-" + platform + ".tar.gz";
        var url = "https://github.com/WebAssembly/binaryen/releases/download/version_" + Version + "/" + asset;
        try
        {
            Console.WriteLine("Downloading native Binaryen " + Version + " for " + platform);
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            var checksum = (await client.GetStringAsync(url + ".sha256")).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
            using (var input = await client.GetStreamAsync(url))
            using (var output = File.Create(archive)) await input.CopyToAsync(output);
            using (var input = File.OpenRead(archive))
            {
                var actual = Convert.ToHexString(await SHA256.HashDataAsync(input));
                if (!actual.Equals(checksum, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Binaryen archive checksum mismatch.");
            }
            using var compressed = File.OpenRead(archive);
            using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
            using var tar = new TarReader(gzip);
            while (tar.GetNextEntry() is { } entry)
            {
                if (entry.Name != "binaryen-version_" + Version + "/bin/" + executable) continue;
                using (var output = File.Create(staging)) entry.DataStream!.CopyTo(output);
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(staging, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                CheckVersion(staging);
                File.Move(staging, tool, true);
                return tool;
            }
            throw new InvalidDataException("Binaryen archive has no " + executable);
        }
        finally { File.Delete(archive); File.Delete(staging); }
    }

    private static void CheckVersion(string tool)
    {
        var version = ProcessRunner.Capture(tool, "--version");
        if (!Regex.IsMatch(version, @"\bversion 132\b")) throw new InvalidOperationException("Native Binaryen 132 is required: " + tool);
    }

    private static async Task<FileStream> AcquireLock(string file)
    {
        for (int attempt = 0; ; attempt++)
        {
            try { return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (attempt < 6000) { await Task.Delay(100); }
        }
    }
}

internal static class Generator
{
    public static void Run(string sdk)
    {
        var rust = Path.GetFullPath(Path.Combine(sdk, "..", "rust", "vera20k-sdk", "src"));
        var output = Path.Combine(sdk, "Vera20k.Sdk", "Generated");
        Directory.CreateDirectory(output);
        string Read(string name) => File.ReadAllText(Path.Combine(rust, name)).Replace("\r\n", "\n");
        var tables = new StringBuilder("// Generated by tools/vera.cs from the Rust SDK plus C# engine additions.\nnamespace Vera20k;\n\n");
        // Public ABI enums from RFC 0001 appendix 8.2/8.3 and abi/src/lib.rs.
        // Rust is a read-only baseline, not the authority for C# API coverage.
        // Keep explicit wire values here so generation needs no engine checkout.
        static (string Name, string Value)[] Sequence(params string[] names) =>
            names.Select((name, value) => (name, value.ToString(CultureInfo.InvariantCulture))).ToArray();
        static (string Name, string Value)[] Numbered(string entries) =>
            entries.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(entry => entry.Split('=')).Select(parts => (parts[0], parts[1])).ToArray();
        var engineEnums = new Dictionary<string, (string Name, string Value)[]>
        {
            // Stock and atomic action names from abi/src/action_kinds.rs, including reserved/later IDs.
            ["ActionKind"] = Numbered("""
                DeclareWinner=1 DeclareLoser=2 BeginProduction=3 CreateTeam=4 DestroyTeams=5 AllToHunt=6
                Reinforce=7 DropZoneFlare=8 FireSale=9 PlayMovie=10 ShowText=11 DestroyTrigger=12
                BeginAutocreate=13 ChangeHouse=14 AllowWin=15 RevealAll=16 RevealAround=17 RevealZone=18
                PlaySound=19 PlayTheme=20 PlaySpeech=21 ForceTrigger=22 TimerStart=23 TimerStop=24
                TimerExtend=25 TimerShorten=26 TimerSet=27 SetGlobal=28 ClearGlobal=29 AutoBaseBuilding=30
                GrowShroud=31 DestroyObject=32 OneTimeSuperWeapon=33 RepeatingSuperWeapon=34 PreferredTarget=35 AllChangeHouse=36
                MakeAlly=37 MakeEnemy=38 SetVisibleMapArea=40 PlayAnimAt=41 DetonateWeaponAt=42 PlayVoxelAnimAt=43
                IonStormStart=44 IonStormStop=45 LockInput=46 UnlockInput=47 CenterCamera=48 Reshroud=51
                SpotlightBehavior=52 EnableTrigger=53 DisableTrigger=54 RadarEvent=55 SetLocal=56 ClearLocal=57
                MeteorShower=58 ReduceOre=59 SellBuilding=60 TurnOffBuilding=61 TurnOnBuilding=62 DamageBridgeAt=63
                LightFlashSmall=64 LightFlashMedium=65 LightFlashLarge=66 AnnounceWin=67 AnnounceLose=68 EndScenario=69
                DestroyTag=70 SetAmbientStep=71 SetAmbientRate=72 SetAmbientLight=73 AiTriggersOn=74 AiTriggersOff=75
                RatioAiTriggers=76 RatioAircraft=77 RatioInfantry=78 RatioUnits=79 ReinforceAt=80 WakeUp=81
                WakeSleepers=82 WakeHarmless=83 WakeGroup=84 VeinGrowth=85 OreGrowth=86 IceGrowth=87
                CreateParticleSystem=88 RemoveParticleSystems=89 LightningStrike=90 GoBerserk=91 FirestormOn=92 FirestormOff=93
                IonCannonStrike=94 NukeStrike=95 ChemStrike=96 ToggleTrainCargo=97 PlaySoundAtRandomWaypoint=98 PlaySoundAt=99
                PlayRadarMovie=100 ReshroudAt=101 LightningStormStrike=102 TimerText=103 FlashTeam=104 TalkBubble=105
                SetTechLevel=106 ReinforceByChrono=107 CreateCrate=108 IronCurtainAt=109 PauseGame=110 EvictOccupants=111
                JumpCamera=112 Cheer=113 SetSidebarTab=114 FlashCameo=115 StopSoundsAt=116 PlayRadarMovieAndPause=117
                ClearSmudges=118 DestroyAll=119 DestroyAllBuildings=120 DestroyAllLandUnits=121 DestroyAllNavalUnits=122 MindControlBase=123
                RestoreMindControlledBase=124 CreateBuildingAt=125 RestoreStartingTechnos=126 ChronoScreenEffect=127 TeleportAll=128 SuperWeaponSetCharge=129
                RestoreStartingBuildings=130 FlashBuildings=131 SuperWeaponSetRecharge=132 SuperWeaponResetRecharge=133 SuperWeaponReset=134 SetPreferredTargetCell=135
                ClearPreferredTargetCell=136 SetAlternateBase=137 ClearAlternateBase=138 RadarBlackout=139 SetDefensiveTargetCell=140 ClearDefensiveTargetCell=141
                RetintRed=142 RetintGreen=143 RetintBlue=144 HomeCamera=145 AddAuxPower=146 KillDrivers=147
                SetEvaVoice=148 SetGroup=149 FireWeapon=1000 LaunchSuperWeapon=1001 SpawnAnim=1002 AttachAnim=1003
                Remove=1004 Kill=1005 Damage=1006 Heal=1007 CreateObject=1008 SetMission=1009
                Teleport=1010 ClearTarget=1011 ClearDisguise=1012 ClearMindControl=1013 AddExperience=1014 AddMoney=1015
                AllowType=1016 SetOwner=1017 AddAmmo=1018 AddPassenger=1019 RemovePassenger=1020 SetProperty=1021
                Modify=1022 RemoveModifiers=1023 SetVar=1024 DetonateWeapon=1025 DetonateWarhead=1026 CreateProjectile=1027
                DetonateProjectile=1028 RemoveProjectile=1029 EndFor=1030 SetScore=1031 AddScore=1032 Log=1033
                Convert=1034 Push=1035 Module=1036 CreateTeamUnlimited=1037 DisbandTeam=1038 AddTeamMember=1039
                RemoveTeamMember=1040 ApplyEffect=1041 RaiseEvent=1042 AttachRoutine=1043 DetachRoutine=1044 SetFacing=1045
                DetachAnim=1046
                """),
            ["EventKind"] = Numbered("""
                OnBehavior=1037 OnBehaviorExpire=1038 OrderSucceeded=1056
                OrderDispatched=1057 FactoryProductAbandoned=1058 Sold=1066 SaleRefund=1067 RepairToggled=1068
                GrinderRefund=1069 SuicideDetonated=1070 BombExploded=1071 C4Planted=1072 C4Exploded=1073
                EngineerRepaired=1074
                """),
            ["ClientSource"] = Sequence("Mod", "Map", "Player"),
            ["BotStatus"] = Sequence("None", "Waiting", "Playing", "Stopped"),
            ["ArtFit"] = Sequence("Own", "Stretch", "Cut"),
            ["Compare"] = Sequence("Less", "LessEqual", "Equal", "GreaterEqual", "Greater", "NotEqual"),
            ["VarTarget"] = Sequence("Global", "Subject", "Other", "House"),
            ["Source"] = Sequence("Mod", "Map", "PhobosEffect", "Behavior"),
            ["Table"] = Sequence("EventKind", "ActionKind", "Property", "NameKind", "Scope",
                "NodeKind", "ClientEvent", "ClientActionKind", "Enum"),
            ["LandType"] = Sequence("Clear", "Road", "Water", "Rock", "Wall", "Tiberium",
                "Beach", "Rough", "Ice", "Railroad", "Tunnel", "Weeds"),
            ["Difficulty"] = Sequence("Easy", "Normal", "Hard"),
            ["TagRepeat"] = Sequence("OneTimeOr", "OneTimeAnd", "Repeating"),
            ["Rank"] = Sequence("Rookie", "Veteran", "Elite"),
            ["SuperWeaponKind"] = Sequence("MultiMissile", "IronCurtain", "LightningStorm", "ChronoSphere",
                "ChronoWarp", "ParaDrop", "AmerParaDrop", "PsychicDominator", "SpyPlane",
                "GeneticConverter", "ForceShield", "PsychicReveal"),
            ["Hold"] = Sequence("TopLeft", "Top", "TopRight", "Left", "Middle", "Right",
                "BottomLeft", "Bottom", "BottomRight"),
            ["IniKind"] = Sequence("Key", "Registry", "Event"),
            // Domain is a mask: the RFC lists bit positions, NOT their wire values.
            ["Domain"] = [("None", "0"), ("Production", "1"), ("Forces", "2"),
                ("Abilities", "4"), ("SuperWeapons", "8"), ("All", "15")],
            ["RefuseReason"] = Sequence("Other", "Gone", "IgnoresOrders", "IllegalTarget", "Prerequisite",
                "CannotAfford", "QueueFull", "CannotPlace", "NotReady", "Vetoed", "RateLimited"),
            ["EngageResult"] = Sequence("Ok", "Illegal", "OutOfRange", "NoDamage"),
            // Factory kind is NOT Category: TakeProduct and Factory.<Kind>.* use this order.
            ["FactoryKind"] = Sequence("Building", "Defense", "Infantry", "Vehicle", "Naval", "Aircraft"),
            ["QueryScope"] = Sequence("Objects", "Houses", "Cells", "Types", "Teams", "Triggers", "Tags",
                "Modifiers", "SuperWeapons", "Projectiles"),
            ["QueryArea"] = Sequence("Map", "Circle", "Rect"),
        };
        var emitted = new HashSet<string>();
        void Emit(string name, IEnumerable<(string Name, string Value)> values)
        {
            var entries = values.ToList();
            if (entries.Count == 0) throw new InvalidDataException("No entries found for " + name);
            if (!emitted.Add(name)) throw new InvalidDataException("Duplicate enum: " + name);
            (string Name, string Value)[] additions = name switch
            {
                // 303 onward are provisional. Preserve reserved IDs to match the engine's name table.
                "Prop" => Numbered("""
                    ArtFrame=235 ArtFrames=236 ArtSpeed=237 ArtLoop=238 OnMap=239 SeatHouse=240 OnBridge=241
                    BridgeDeck=242 BotStatus=243 BotSeat=244 BotFile=245 BotDigest=246 BotFrameOps=247
                    TurretIdleFacing=248 TurretTurnLimit=249 Draggable=250 ArtFit=251 BuildCost=252
                    VisibleBombAttachment=253 CanEnter=254 IsPrimaryFactory=255 PerFactoryQueues=256
                    UsesPerFactoryQueues=257 Factory_Building_Exists=258 Factory_Building_Generation=259
                    Factory_Building_BalanceOwed=260 Factory_Building_Suspended=261 Factory_Building_OnHold=262
                    Factory_Building_Waiting=263 Factory_Defense_Exists=264 Factory_Defense_Generation=265
                    Factory_Defense_BalanceOwed=266 Factory_Defense_Suspended=267 Factory_Defense_OnHold=268
                    Factory_Defense_Waiting=269 Factory_Infantry_Exists=270 Factory_Infantry_Generation=271
                    Factory_Infantry_BalanceOwed=272 Factory_Infantry_Suspended=273 Factory_Infantry_OnHold=274
                    Factory_Infantry_Waiting=275 Factory_Vehicle_Exists=276 Factory_Vehicle_Generation=277
                    Factory_Vehicle_BalanceOwed=278 Factory_Vehicle_Suspended=279 Factory_Vehicle_OnHold=280
                    Factory_Vehicle_Waiting=281 Factory_Naval_Exists=282 Factory_Naval_Generation=283
                    Factory_Naval_BalanceOwed=284 Factory_Naval_Suspended=285 Factory_Naval_OnHold=286
                    Factory_Naval_Waiting=287 Factory_Aircraft_Exists=288 Factory_Aircraft_Generation=289
                    Factory_Aircraft_BalanceOwed=290 Factory_Aircraft_Suspended=291 Factory_Aircraft_OnHold=292
                    Factory_Aircraft_Waiting=293 NativeFactory_Exists=294 NativeFactory_Generation=295
                    NativeFactory_BalanceOwed=296 NativeFactory_Suspended=297 NativeFactory_OnHold=298
                    NativeFactory_Type=299 NativeFactory_Progress=300 NativeFactory_Ready=301
                    NativeFactory_Queued=302
                    Factory_Building_ProductEntity=303 Factory_Defense_ProductEntity=304
                    Factory_Infantry_ProductEntity=305 Factory_Vehicle_ProductEntity=306
                    Factory_Naval_ProductEntity=307 Factory_Aircraft_ProductEntity=308
                    NativeFactory_ProductEntity=309 OreStock=310 PowerBlackout=311 SpentCredits=312 BuildDuration=313
                    ExtraFactoryDuration=314 Factory_Infantry_RunningProduct=315 Factory_Vehicle_RunningProduct=316
                    ServiceLinkClear=317 ActiveWeapon=318 OccupiedReach=319 Controller=320 ControlledByOwn=321
                    ControlImmune=322 FactoryHandoff=323 RepairBay=324 Repairing=325 Warping=326
                    InvulnerabilityLeft=327 ImpactCell=328 Homing=329 BuildingRepairing=330 GrinderRefund=331
                    RepairQuoteCost=332 OwnSelected=333 OwnControlGroup=334 TeamScriptMember=335 Earned=336
                    InPlayfield=337 HasGroundGrid=338 MapWidth=339 MapHeight=340 CanRepackYard=341 RulesDigest=342
                    RulesComplete=343 PlayfieldWidth=344 PlayfieldHeight=345 AirSortieDock=346 HasParasite=347
                    TankBunker=348 StrikeKind=349 StrikeRadius=350 OwnSellable=351 ObservedWeaponRange=352
                    ObservedMindControlRange=353 StrikeNuclearDamage=354 StrikeLightningDamage=355
                    StrikeDominatorDamage=356 StrikeSaleForecast=357 Spyable=358 LiberationTarget=359
                    RepairBayAvailable=360 UndeployOrigin=361 VisibleCrate=362 RepairBayVisitAvailable=363
                    BunkerEntryAvailable=364 OwnGarrisonAvailable=365 VisibleBridgeNeedsRepair=366
                    EngineeringSite=367 Factory_Building_QueuedCost=368 Factory_Defense_QueuedCost=369
                    Factory_Infantry_QueuedCost=370 Factory_Vehicle_QueuedCost=371 Factory_Naval_QueuedCost=372
                    Factory_Aircraft_QueuedCost=373 ControlledByForeign=374 OwnLiberationController=375
                    VisibleEnemyInvulnerable=376 GrinderEnterAvailable=377 CanReachBy=378 PairCanTakeBuilding=379
                    CanGarrisonBy=380 ShoreReachBy=381 GrinderAcceptBy=382 CanControlNeutralBy=383 IsCampaign=384
                    WallAt=385 WallOwnerAt=386 VisiblePassiveStructure=387 CanDisarmOwnBombBy=388 OwnRearmStart=389
                    EasyCaptureCandidate=390 NavalContactVisible=391 NavalContactSensedAt=392
                    SpyUniformMatchesVisibleEnemyBy=393 OwnBunkerContact=394 IntelligenceContact=395 OwnSuperEta=396
                    ChronoSourceCell=397 OwnChronoEligible=398 OwnPrimaryFactory=399 OwnPrimarySelectable=400
                    OwnPrimarySameGroupBy=401 SuperActorObservable=402 CellVisible=403 GroundWalkable=404
                    BunkerEntryBy=405 CurrentProducer=406 PendingProductionCommands=407 PendingPrimaryCommands=408
                    SpyClassEffectMask=409 EngineerTakesInOne=410 ParasiteReachAgainst=411 CanEngageBy=412
                    C4PlantableBy=413 CanHurtBy=414 CanFireAtBy=415 KnownPlaceable=416 BuildingPerimeterRows=417
                    ClearForDeploy=418 WallSiteAdmits=419 OccupiableBuildings=420 PlacementAdmits=421
                    IncomingShotCount=422 IncomingShotMinFrames=423 IncomingShotDamage=424 IncomingShotWarhead=425
                    IncomingShotImpactCell=426 IncomingShotSource=427 IncomingShotProjectile=428
                    IncomingShotHoming=429 EligibleFactory=430 WallUpperDamage=431 ForeignYard=432 DeployAdmitsAt=433
                    DeploySiteAdmits=434 SuperTargetAdmits=435 SuperAffected=436 SuperCaptureEligible=437
                    RadiationLevel=438 RadiationExposed=439 VisibleGasCloud=440 GasDensity=441 BerserkActive=442
                    BerserkRemaining=443 TemporalTargeted=444 TemporalWarpRemaining=445 EmpActive=446
                    EmpRemaining=447 Operational=448 OperationalReason=449 EffectiveArmorMultiplier=450
                    EffectiveFirepowerMultiplier=451 EffectiveSpeedMultiplier=452 EffectiveROFMultiplier=453
                    EffectiveWeaponRangeMultiplier=454 AttachEffectActive=455 AttachEffectCount=456
                    AttachEffectRemaining=457 InvulnerabilityKind=458 ForceShieldActive=459 IronCurtainActive=460
                    Prone=461 Webbed=462 WebRemaining=463 FearLevel=464 Psycho=465 EngineerTargetFlags=466
                    ConditionRedBits=467 EngineerCaptureLevelBits=468 EngineerRepairsBuildingBy=469
                    SuperNukeTarget=470 SuperEmpTarget=471 SuperPreferredTarget=472 SuperPreferredKind=473
                    SuperDefenseCell=474 SuperDefenseFrame=475 SuperSuspended=476 SuperChargeDrainState=477
                    SuperOneTime=478 SuperCanLose=479 SuperChargeOwner=480 SuperBuildingChargeCount=481
                    HouseHasWon=482 HouseHasLost=483 HouseOutcome=484 HouseOutcomeTimerLeft=485 HouseLeftGame=486
                    HouseToDie=487 HouseCiviliansEvacuated=488
                    """),
                "Command" => [("PlanWaypoint", "28"), ("PlanConnect", "29"), ("PlanCommit", "30")],
                "ClientEvent" => [("ArtEnded", "9"), ("DragStarted", "10"), ("DragMoved", "11"), ("DragEnded", "12")],
                "Mission" => [("None", "255")],
                "NameKind" => [("VeraEffect", "23")],
                // Preserve SameHouse for existing callers; Self is the RFC spelling.
                "Relation" => [("Self", "0")],
                _ => engineEnums.GetValueOrDefault(name) ?? []
            };
            foreach (var addition in additions)
            {
                if (entries.Contains(addition)) continue;
                bool alias = name == "Relation" && addition == ("Self", "0") && entries.Contains(("SameHouse", "0"));
                if (entries.Any(entry => entry.Name == addition.Name || (!alias && entry.Value == addition.Value)))
                    throw new InvalidDataException("Conflicting engine addition: " + name + "." + addition.Name);
                entries.Add(addition);
            }
            if (name == "Domain") tables.Append("[System.Flags]\n");
            tables.Append("public enum ").Append(name).Append("\n{\n");
            foreach (var entry in entries)
            {
                if (name == "Prop" && entry.Value is "333" or "334" or "357" or "367" or "390" or "474" or "475")
                    tables.Append("    /// <summary>Reserved by the engine. Reads return Unsupported.</summary>\n");
                tables.Append("    ").Append(entry.Name).Append(" = ").Append(entry.Value).Append(",\n");
            }
            tables.Append("}\n\n");
        }
        Emit("Prop", Regex.Matches(Read("props.rs"), @"pub const (\w+): Prop = Prop\((\d+)\);").Select(match => (match.Groups[1].Value, match.Groups[2].Value)));
        foreach (var file in new[] { "lib.rs", "client.rs", "ini.rs", "vars.rs", "decide.rs" })
        {
            foreach (Match match in Regex.Matches(Read(file), @"pub enum (\w+)\s*\{([\s\S]*?)\n\}"))
            {
                if (match.Groups[1].Value == "Status") continue;
                var entries = Regex.Matches(match.Groups[2].Value, @"^\s*(\w+)\s*=\s*(-?\d+),", RegexOptions.Multiline);
                if (entries.Count > 0) Emit(match.Groups[1].Value, entries.Select(entry => (entry.Groups[1].Value, entry.Groups[2].Value)));
            }
        }
        foreach (var (file, type, name) in new[] { ("triggers.rs", "Event", "EventKind"), ("lib.rs", "Action", "ActionKind"), ("client.rs", "Local", "ClientActionKind") })
        {
            var source = Read(file);
            int start = source.IndexOf("impl " + type + " {", StringComparison.Ordinal);
            if (start < 0) throw new InvalidDataException("Missing Rust implementation for " + type);
            int end = source.IndexOf("\n}\n", start, StringComparison.Ordinal);
            Emit(name, Regex.Matches(source[start..end], @"pub const ([A-Z0-9_]+): i32 = (-?\d+);").Select(match => (Pascal(match.Groups[1].Value), match.Groups[2].Value)));
        }
        foreach (var (name, values) in engineEnums)
            if (!emitted.Contains(name)) Emit(name, values);
        WriteIfChanged(Path.Combine(output, "Tables.cs"), tables.ToString().TrimEnd() + "\n");
        var imports = new StringBuilder("// Generated by tools/vera.cs from Rust sys.rs and engine extensions.\nusing System.Runtime.InteropServices.JavaScript;\nnamespace Vera20k;\n\n");
        var signatures = new Dictionary<string, Abi>();
        void Import(string module, string name, string result, params (string Name, string Type)[] parameters)
        {
            imports.Append("    [JSImport(\"").Append(name).Append("\", \"").Append(module).Append("\")]\n    public static extern ")
                .Append(result).Append(' ').Append(Pascal(name)).Append('(')
                .AppendJoin(", ", parameters.Select(p => p.Type + " @" + p.Name)).Append(");\n\n");
            signatures.Add(module + "/" + name, new Abi(module, parameters.Select(p => p.Type == "long" ? "i64" : "i32").ToArray(),
                result switch { "long" => "i64", "int" => "i32", _ => "none" }));
        }
        int worlds = 0;
        foreach (Match block in Regex.Matches(Read("sys.rs"), "#\\[link\\(wasm_import_module = \"([^\"]+)\"\\)\\]\\s*unsafe extern \"C\" \\{([\\s\\S]*?)\\n\\}"))
        {
            var module = block.Groups[1].Value;
            var className = module switch { "vera:sim@1.0" => "SimImports", "vera:client@1.0" => "ClientImports", _ => throw new InvalidDataException("Unknown world " + module) };
            imports.Append("public static class ").Append(className).Append("\n{\n");
            foreach (Match match in Regex.Matches(block.Groups[2].Value, @"pub fn (\w+)\(([\s\S]*?)\)(?: -> (\w+))?;"))
            {
                var parameters = Regex.Matches(match.Groups[2].Value, @"(\w+):\s*(\*(?:const|mut)\s+\w+|i32|i64)")
                    .Select(parameter => (Name: parameter.Groups[1].Value, Type: parameter.Groups[2].Value == "i64" ? "long" : "int")).ToArray();
                var result = match.Groups[3].Value switch { "i64" => "long", "i32" => "int", "" => "void", _ => throw new InvalidDataException("Unknown Rust return type") };
                Import(module, match.Groups[1].Value, result, parameters);
            }
            imports.Append("}\n\n");
            worlds++;
        }
        if (worlds != 2 || signatures.Count == 0) throw new InvalidDataException("Expected the two Rust import worlds.");
        const string copilot = "vera:copilot@1.0", decoder = "vera:decoder@1.0";
        imports.Append("public static class CopilotImports\n{\n");
        foreach (var name in new[] { "snapshot_capture", "copilot_intents" })
            Import(copilot, name, "int", ("out", "int"), ("cap", "int"), ("len_out", "int"));
        Import(copilot, "async_submit", "int", ("ptr", "int"), ("len", "int"), ("out", "int"));
        Import(copilot, "async_receipt", "int", ("ticket", "long"), ("ack", "int"), ("out", "int"));
        Import(copilot, "order_at", "int", ("frame", "int"), ("ordinal", "int"), ("ptr", "int"), ("len", "int"), ("out", "int"));
        imports.Append("}\n\npublic static class DecoderImports\n{\n");
        Import(decoder, "session_blob", "int", ("out", "int"), ("cap", "int"));
        Import(decoder, "log", "void", ("ptr", "int"), ("len", "int"));
        imports.Append("}\n\npublic static class NetImports\n{\n");
        const string net = "vera:net@1.0";
        Import(net, "udp_bind", "int", ("family", "int"), ("port", "int"));
        Import(net, "udp_local_addr", "int", ("handle", "int"), ("out_ptr", "int"), ("out_cap", "int"));
        Import(net, "udp_send_to", "int", ("handle", "int"), ("addr_ptr", "int"), ("addr_len", "int"), ("data_ptr", "int"), ("data_len", "int"));
        Import(net, "udp_recv_from", "int", ("handle", "int"), ("addr_out", "int"), ("addr_cap", "int"), ("data_out", "int"), ("data_cap", "int"));
        Import(net, "udp_close", "int", ("handle", "int"));
        Import(net, "tcp_connect", "int", ("host_ptr", "int"), ("host_len", "int"), ("port", "int"), ("use_tls", "int"));
        Import(net, "tcp_poll_ready", "int", ("handle", "int"));
        Import(net, "tcp_read", "int", ("handle", "int"), ("out_ptr", "int"), ("out_cap", "int"));
        Import(net, "tcp_write", "int", ("handle", "int"), ("data_ptr", "int"), ("data_len", "int"));
        Import(net, "tcp_close", "int", ("handle", "int"));
        Import(net, "game_deliver_datagram", "int", ("peer_v4", "int"), ("src_port", "int"), ("dst_port", "int"), ("data_ptr", "int"), ("data_len", "int"));
        Import(net, "game_poll_outbound", "int", ("hdr_out", "int"), ("data_out", "int"), ("data_cap", "int"));
        Import(net, "net_wait", "int", ("timeout_ms", "int"));
        Import(net, "net_set_share_address", "int", ("ptr", "int"), ("len", "int"));
        Import(net, "net_report_status", "int", ("code", "int"), ("msg_ptr", "int"), ("msg_len", "int"));
        imports.Append("}\n");
        WriteIfChanged(Path.Combine(output, "Imports.cs"), imports.ToString().TrimEnd() + "\n");
        WriteIfChanged(Path.Combine(sdk, "tools", "abi.json"), JsonSerializer.Serialize(signatures, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }) + "\n");
        Console.WriteLine("Generated C# tables and " + signatures.Count + " import signatures from Rust and engine additions.");
    }

    private static void WriteIfChanged(string path, string content)
    {
        // Preserve timestamps so a no-op generation does not invalidate downstream builds.
        if (!File.Exists(path) || File.ReadAllText(path) != content)
            File.WriteAllText(path, content);
    }

    private static string Pascal(string name) => string.Concat(name.ToLowerInvariant().Split('_').Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
}

internal sealed record Abi(string Module, string[] Parameters, string Result);

// Read only direct children of an S-expression. Function bodies and data segments
// stay verbatim, including quoted bytes and nested expressions.
internal static class Wat
{
    public static List<string> Parts(string expression)
    {
        int index = 0;
        Skip(expression, ref index);
        if (index >= expression.Length || expression[index++] != '(') throw new InvalidDataException("Expected WAT expression.");
        var parts = new List<string>();
        while (true)
        {
            Skip(expression, ref index);
            if (index >= expression.Length) throw new InvalidDataException("Unclosed WAT expression.");
            if (expression[index] == ')') return parts;
            int start = index;
            ReadToken(expression, ref index);
            parts.Add(expression[start..index]);
        }
    }

    public static string Head(string expression) => Parts(expression)[0];
    public static string Quote(string value) => "\"" + value.Replace("\\", "\\5c").Replace("\"", "\\22") + "\"";
    public static string Unquote(string value)
    {
        if (value.Length < 2 || value[0] != '"' || value[^1] != '"') throw new InvalidDataException("Expected WAT string.");
        using var bytes = new MemoryStream();
        for (int i = 1; i < value.Length - 1; i++)
        {
            if (value[i] != '\\') { bytes.WriteByte(checked((byte)value[i])); continue; }
            char escaped = value[++i];
            if (Uri.IsHexDigit(escaped) && i + 1 < value.Length - 1 && Uri.IsHexDigit(value[i + 1]))
                bytes.WriteByte(Convert.ToByte(value.Substring(i++, 2), 16));
            else bytes.WriteByte(escaped switch { 'n' => 10, 'r' => 13, 't' => 9, _ => (byte)escaped });
        }
        return Encoding.UTF8.GetString(bytes.ToArray());
    }

    public static (string Name, string[] Parameters, string Result) Signature(string function)
    {
        var parts = Parts(function);
        if (parts[0] != "func" || !parts[1].StartsWith('$')) throw new InvalidDataException("Expected named function.");
        var parameters = new List<string>();
        string result = "none";
        foreach (var part in parts.Skip(2).Where(part => part.StartsWith('(')))
        {
            var fields = Parts(part);
            if (fields[0] == "param") parameters.AddRange(fields.Skip(1).Where(field => !field.StartsWith('$')));
            if (fields[0] == "result")
            {
                if (fields.Count != 2) throw new InvalidDataException("Unsupported multivalue ABI result.");
                result = fields[1];
            }
            if (fields[0] is not ("param" or "result" or "type")) break;
        }
        return (parts[1], parameters.ToArray(), result);
    }

    private static void ReadToken(string text, ref int index)
    {
        if (text[index] == '"') { ReadString(text, ref index); return; }
        if (text[index] != '(')
        {
            while (index < text.Length && !char.IsWhiteSpace(text[index]) && text[index] is not ('(' or ')')) index++;
            return;
        }
        int depth = 0;
        do
        {
            Skip(text, ref index);
            if (index >= text.Length) throw new InvalidDataException("Unclosed WAT group.");
            char character = text[index];
            if (character == '"') { ReadString(text, ref index); continue; }
            index++;
            if (character == '(') depth++;
            if (character == ')') depth--;
        } while (depth != 0);
    }

    private static void ReadString(string text, ref int index)
    {
        index++;
        while (index < text.Length)
        {
            char character = text[index++];
            if (character == '\\') { index++; continue; }
            if (character == '"') return;
        }
        throw new InvalidDataException("Unclosed WAT string.");
    }

    private static void Skip(string text, ref int index)
    {
        while (index < text.Length)
        {
            if (char.IsWhiteSpace(text[index])) { index++; continue; }
            if (index + 1 < text.Length && text[index..(index + 2)] == ";;")
            {
                while (index < text.Length && text[index] != '\n') index++;
                continue;
            }
            if (index + 1 < text.Length && text[index..(index + 2)] == "(;")
            {
                index += 2;
                int depth = 1;
                while (depth > 0 && index + 1 < text.Length)
                {
                    var pair = text[index..(index + 2)];
                    if (pair == "(;") { depth++; index += 2; }
                    else if (pair == ";)") { depth--; index += 2; }
                    else index++;
                }
                if (depth > 0) throw new InvalidDataException("Unclosed WAT comment.");
                continue;
            }
            return;
        }
    }
}

internal static class ScalarWasm
{
    // NetWasm and Binaryen may use SIMD for fixed-size memory operations even with scalar managed code.
    public static string LowerMemoryOperations(string text)
    {
        text = LowerLiteralComparisons(text);
        bool usedStore = false, usedCopy = false;
        static string Offset(List<string> parts)
            => parts.FirstOrDefault(part => part.StartsWith("offset=", StringComparison.Ordinal))?[7..] ?? "0";
        // Binaryen can inline side effects into an anonymous value block around a
        // load. Keep those effects (and the destination-before-source evaluation
        // order), but let the block return the source address rather than v128.
        bool TryCopySource(string value, out string address, out string offset)
        {
            var parts = Wat.Parts(value);
            if (parts[0] == "v128.load")
            {
                address = Rewrite(parts[^1]);
                offset = Offset(parts);
                return true;
            }
            if (parts.Count >= 3 && parts[0] == "block" && parts[1] == "(result v128)"
                && TryCopySource(parts[^1], out var tail, out offset))
            {
                address = "(block (result i32)\n" + string.Join("\n", parts.Skip(2).SkipLast(1).Select(Rewrite)) + "\n" + tail + ")";
                return true;
            }
            address = offset = "";
            return false;
        }
        string Rewrite(string form)
        {
            if (!form.StartsWith('(') || !form.Contains("v128.store", StringComparison.Ordinal)) return form;
            var parts = Wat.Parts(form);
            if (parts[0] == "v128.store")
            {
                var constant = Wat.Parts(parts[^1]);
                if (TryCopySource(parts[^1], out var source, out var sourceOffset))
                {
                    usedCopy = true;
                    return $"(call $vera_copy128 {Rewrite(parts[^2])} {source} (i64.const {Offset(parts)}) (i64.const {sourceOffset}))";
                }
                if (constant.Count != 6 || constant[0] != "v128.const" || constant[1] != "i32x4")
                    throw new InvalidDataException("Unsupported SIMD store value: " + parts[^1]);
                var offset = Offset(parts);
                ulong Word(int index) => uint.Parse(constant[index][2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                ulong low = Word(2) | (Word(3) << 32);
                ulong high = Word(4) | (Word(5) << 32);
                usedStore = true;
                return $"(call $vera_store128constant {Rewrite(parts[^2])} (i64.const {offset}) (i64.const 0x{low:x16}) (i64.const 0x{high:x16}))";
            }
            return "(" + string.Join("\n", parts.Select(Rewrite)) + ")";
        }
        var forms = Wat.Parts(text);
        forms.RemoveAt(0);
        var rewritten = forms.Select(Rewrite).ToList();
        if (usedStore) rewritten.Add("""
            (func $vera_store128constant (param $address i32) (param $offset i64) (param $low i64) (param $high i64)
              (local $effective i64)
              (local.set $effective (i64.add (i64.extend_i32_u (local.get $address)) (local.get $offset)))
              (if (i64.gt_u (i64.add (local.get $effective) (i64.const 16))
                    (i64.shl (i64.extend_i32_u (memory.size)) (i64.const 16)))
                (then (unreachable)))
              (i64.store align=1 (i32.wrap_i64 (local.get $effective)) (local.get $low))
              (i64.store offset=8 align=1 (i32.wrap_i64 (local.get $effective)) (local.get $high)))
            """);
        if (usedCopy) rewritten.Add("""
            (func $vera_copy128 (param $destination i32) (param $source i32) (param $destination_offset i64) (param $source_offset i64)
              (local $dst i64) (local $src i64) (local $limit i64)
              (local.set $dst (i64.add (i64.extend_i32_u (local.get $destination)) (local.get $destination_offset)))
              (local.set $src (i64.add (i64.extend_i32_u (local.get $source)) (local.get $source_offset)))
              (local.set $limit (i64.shl (i64.extend_i32_u (memory.size)) (i64.const 16)))
              (if (i32.or (i64.gt_u (i64.add (local.get $dst) (i64.const 16)) (local.get $limit))
                          (i64.gt_u (i64.add (local.get $src) (i64.const 16)) (local.get $limit)))
                (then (unreachable)))
              (memory.copy (i32.wrap_i64 (local.get $dst)) (i32.wrap_i64 (local.get $src)) (i32.const 16)))
            """);
        return "(module\n" + string.Join("\n", rewritten) + "\n)\n";
    }

    // NetWasm 0.17 unrolls ordinal literal comparisons into two overlapping
    // 128-bit reads, independently of the managed loop-vectorization setting.
    private static string LowerLiteralComparisons(string text)
    {
        var forms = Wat.Parts(text);
        for (int index = 1; index < forms.Count; index++)
        {
            if (Wat.Head(forms[index]) != "func" || !forms[index].Contains("i8x16.all_true", StringComparison.Ordinal)) continue;
            var locals = new List<string>();
            var vectorLocals = new Dictionary<string, (string Low, string High)>();
            string Local(string type)
            {
                string name = "$vera_compare_" + locals.Count;
                locals.Add($"(local {name} {type})");
                return name;
            }
            string Rewrite(string form)
            {
                if (!form.StartsWith('(')) return form;
                var parts = Wat.Parts(form);
                if (parts[0] == "local.set" && vectorLocals.TryGetValue(parts[1], out var target))
                {
                    var statements = new List<string>();
                    var value = Vector(parts[2], statements);
                    return "(block\n" + string.Join("\n", statements) +
                        $"\n(local.set {target.Low} {value.Low})\n(local.set {target.High} {value.High}))";
                }
                if (parts[0] == "i8x16.all_true" && parts.Count == 2)
                {
                    var equality = Wat.Parts(parts[1]);
                    if (equality[0] == "i8x16.eq" && equality.Count == 3)
                    {
                        var statements = new List<string>();
                        var left = Vector(equality[1], statements);
                        var right = Vector(equality[2], statements);
                        return "(block (result i32)\n" + string.Join("\n", statements) +
                            $"\n(i32.and (i64.eq {left.Low} {right.Low}) (i64.eq {left.High} {right.High})))";
                    }
                }
                return "(" + string.Join("\n", parts.Select(Rewrite)) + ")";
            }
            (string Low, string High) Vector(string form, List<string> statements)
            {
                var parts = Wat.Parts(form);
                if (parts[0] is "local.get" or "local.tee" && vectorLocals.TryGetValue(parts[1], out var target))
                {
                    if (parts[0] == "local.tee")
                    {
                        var value = Vector(parts[2], statements);
                        statements.Add($"(local.set {target.Low} {value.Low})");
                        statements.Add($"(local.set {target.High} {value.High})");
                    }
                    string low = Local("i64"), high = Local("i64");
                    statements.Add($"(local.set {low} (local.get {target.Low}))");
                    statements.Add($"(local.set {high} (local.get {target.High}))");
                    return ($"(local.get {low})", $"(local.get {high})");
                }
                if (parts[0] == "v128.const" && parts.Count == 6 && parts[1] == "i32x4")
                {
                    ulong Word(int lane) => uint.Parse(parts[lane][2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                    return ($"(i64.const 0x{Word(2) | Word(3) << 32:x16})", $"(i64.const 0x{Word(4) | Word(5) << 32:x16})");
                }
                if (parts[0] == "v128.load")
                {
                    // Read both halves now: the next operand can mutate memory
                    // or an address local. Check the original 16-byte access.
                    string address = Local("i64"), low = Local("i64"), high = Local("i64");
                    string offset = parts.FirstOrDefault(part => part.StartsWith("offset=", StringComparison.Ordinal))?[7..] ?? "0";
                    statements.Add($"(local.set {address} (i64.add (i64.extend_i32_u {Rewrite(parts[^1])}) (i64.const {offset})))");
                    statements.Add($"(if (i64.gt_u (i64.add (local.get {address}) (i64.const 16)) (i64.shl (i64.extend_i32_u (memory.size)) (i64.const 16))) (then (unreachable)))");
                    statements.Add($"(local.set {low} (i64.load align=1 (i32.wrap_i64 (local.get {address}))))");
                    statements.Add($"(local.set {high} (i64.load offset=8 align=1 (i32.wrap_i64 (local.get {address}))))");
                    return ($"(local.get {low})", $"(local.get {high})");
                }
                if (parts[0] is "v128.xor" or "v128.or" or "v128.and" && parts.Count == 3)
                {
                    var left = Vector(parts[1], statements);
                    var right = Vector(parts[2], statements);
                    string operation = "i64." + parts[0][5..];
                    return ($"({operation} {left.Low} {right.Low})", $"({operation} {left.High} {right.High})");
                }
                if (parts.Count >= 3 && parts[0] == "block" && parts[1] == "(result v128)")
                {
                    statements.AddRange(parts.Skip(2).SkipLast(1).Select(Rewrite));
                    return Vector(parts[^1], statements);
                }
                throw new InvalidDataException("Unsupported SIMD comparison value: " + form);
            }
            var function = Wat.Parts(forms[index]);
            int body = 2;
            while (body < function.Count && function[body].StartsWith('(') && Wat.Head(function[body]) is "type" or "param" or "result" or "local") body++;
            var declarations = new List<string>();
            foreach (string declaration in function.Take(body))
            {
                if (declaration.StartsWith('(') && Wat.Parts(declaration) is ["local", var name, "v128"])
                    vectorLocals.Add(name, (Local("i64"), Local("i64")));
                else declarations.Add(declaration);
            }
            var rewritten = function.Skip(body).Select(Rewrite).ToArray();
            forms[index] = "(" + string.Join("\n", declarations.Concat(locals).Concat(rewritten)) + ")";
        }
        return "(" + string.Join("\n", forms) + ")\n";
    }
}

internal static class Finalizer
{
    public static void Run(string input, string interopFile, string layoutFile, string configFile, string world, string output, string optimizer, int maxPages)
    {
        if (world is not ("rules" or "bot" or "ui" or "copilot" or "decoder" or "net")) throw new InvalidDataException("World must be rules, ui, bot, copilot, decoder or net.");
        // A transport can live beside rules and UI without consuming their declarations.
        var config = world == "net" ? new ModConfig() : ModConfig.Read(configFile);
        if (world == "decoder" && (config.Vars.Count != 0 || config.Actions.Count != 0 || config.Notify.Count != 0))
            throw new InvalidDataException("Decoder modules cannot declare simulation sections.");
        if (world is ("bot" or "copilot") && config.Vars.Count > 0)
            throw new InvalidDataException("Bot modules cannot declare variables (vera.vars).");
        using var layout = JsonDocument.Parse(File.ReadAllText(layoutFile));
        const int capacity = 32768;
        int offset = checked(layout.RootElement.GetProperty("applicationStaticDataEnd").GetInt32() - capacity);
        if (offset < 0 || offset % 8 != 0) throw new InvalidDataException("Invalid delivery reservation.");
        var abi = JsonSerializer.Deserialize<Dictionary<string, Abi>>(File.ReadAllText(Path.Combine(Program.FindSdk(), "tools", "abi.json")), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        using var interop = JsonDocument.Parse(File.ReadAllText(interopFile));
        var declarations = interop.RootElement.GetProperty("imports").EnumerateArray().ToArray();
        string host = world switch { "ui" => "vera:client@1.0", "decoder" => "vera:decoder@1.0", "net" => "vera:net@1.0", _ => "vera:sim@1.0" };
        // The standard-player guest alone may combine the sim and copilot imports.
        abi = abi.Where(pair => pair.Value.Module == host || (world == "copilot" && pair.Value.Module == "vera:copilot@1.0"))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        var lifecycle = world != "ui"
            ? new Dictionary<string, string[]> { ["vera_init"] = [], ["on_scenario_start"] = [], ["on_rules"] = [], ["on_frame"] = [], ["on_events"] = ["i32", "i32"], ["on_decide"] = ["i32", "i32"], ["on_message"] = ["i64", "i32", "i32"] }
            : new Dictionary<string, string[]> { ["client_init"] = [], ["client_on_start"] = [], ["client_on_render"] = ["f32", "f32"], ["client_on_events"] = ["i32", "i32"] };
        if (world is "bot" or "copilot") lifecycle.Remove("on_rules");
        if (world == "net") lifecycle = new()
        {
            ["vera_net_init"] = [], ["vera_net_host_start"] = ["i32", "i32"],
            ["vera_net_alloc"] = ["i32"], ["vera_net_connect"] = ["i32", "i32"],
            ["vera_net_free"] = ["i32", "i32"], ["vera_net_poll"] = ["i64"], ["vera_net_stop"] = []
        };
        if (world == "decoder") lifecycle = new()
        {
            ["buffer"] = ["i32"], ["open"] = ["i32", "i32"],
            ["decrypt_block"] = ["i32", "i64", "i32", "i32", "i32"], ["close"] = ["i32"]
        };
        var scratch = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(input))!, "vera-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try
        {
            var rawText = Path.Combine(scratch, "raw.wat");
            ProcessRunner.Require(optimizer, input, "--all-features", "--disable-compact-imports", "--emit-text", "-o", rawText, "--vacuum");
            var forms = Wat.Parts(File.ReadAllText(rawText));
            if (forms[0] != "module") throw new InvalidDataException("Expected a core Wasm module.");
            forms.RemoveAt(0);
            ValidateExports(forms, lifecycle);
            var reachableText = Path.Combine(scratch, "reachable.wat");
            var reachable = forms.Where(form =>
            {
                var parts = Wat.Parts(form);
                if (parts[0] == "start") throw new InvalidDataException("A start function is forbidden by the engine.");
                return parts[0] != "export" || Wat.Unquote(parts[1]) == "memory" || lifecycle.ContainsKey(Wat.Unquote(parts[1]));
            });
            File.WriteAllText(reachableText, "(module\n" + string.Join("\n", reachable) + "\n)\n");
            ProcessRunner.Require(optimizer, reachableText, "--all-features", "--disable-compact-imports", "--strip-eh", "-O2", "--remove-unused-module-elements", "--emit-text", "-o", rawText);
            forms = Wat.Parts(File.ReadAllText(rawText));
            forms.RemoveAt(0);
            var kept = new List<string>();
            var imports = new List<string>();
            var wrappers = new List<string>();
            var rawNames = new Dictionary<string, string>();
            string RawImport(string module, string name)
            {
                string key = module + "/" + name;
                if (rawNames.TryGetValue(key, out var existing)) return existing;
                if (!abi.TryGetValue(key, out var declaration) || declaration.Module != module) throw new InvalidDataException("Unsupported host import: " + name);
                string local = "$vera_raw_" + rawNames.Count;
                imports.Add("(import " + Wat.Quote(module) + " " + Wat.Quote(name) + " (func " + local + Signature(declaration.Parameters, declaration.Result) + "))");
                rawNames.Add(key, local);
                return local;
            }
            string NetStdout(bool streaming)
            {
                // net.wasm has no delivery callbacks. Use its reserved area for
                // one WASI ciovec and the byte count, never for the payload.
                // net_report_status would invalidate the room's invitation.
                const string wasi = "wasi_snapshot_preview1";
                abi.TryAdd(wasi + "/fd_write", new Abi(wasi, ["i32", "i32", "i32", "i32"], "i32"));
                string write = RawImport(wasi, "fd_write");
                // The worker permits 64 KiB per ciovec and logs the first 4 KiB.
                string prepare = $"""
                    (i32.store (i32.const {offset}) (local.get 1))
                    (i32.store (i32.const {offset + 4})
                      (select (local.get 2) (i32.const 65536) (i32.lt_u (local.get 2) (i32.const 65536))))
                    """;
                string call = $"(call {write} (i32.const 1) (i32.const {offset}) (i32.const 1) (i32.const {offset + 8}))";
                // Stream results pack the byte count above the low four status bits.
                // NetWasm retries partial writes. Status 1 closes a failed stream.
                if (streaming)
                    return prepare + $" (if (result i32) {call} (then (i32.const 1)) (else (i32.shl (i32.load (i32.const {offset + 8})) (i32.const 4))))";
                return prepare + $" (i32.store8 (local.get 3) (i32.ne {call} (i32.const 0)))";
            }
            foreach (var form in forms)
            {
                var parts = Wat.Parts(form);
                if (parts[0] == "export")
                {
                    var name = Wat.Unquote(parts[1]);
                    if (name == "memory" || lifecycle.ContainsKey(name)) kept.Add(form);
                    continue;
                }
                if (parts[0] == "start") throw new InvalidDataException("A start function is forbidden by the engine.");
                if (parts[0] != "import") { kept.Add(form); continue; }
                if (parts.Count != 4 || Wat.Head(parts[3]) != "func") throw new InvalidDataException("Only function imports are supported.");
                string module = Wat.Unquote(parts[1]), nameOfImport = Wat.Unquote(parts[2]);
                var function = Wat.Signature(parts[3]);
                string body;
                if (module.StartsWith("vera:", StringComparison.Ordinal))
                {
                    if (!abi.TryGetValue(module + "/" + nameOfImport, out var declaration) || declaration.Module != module) throw new InvalidDataException("Import from the wrong world: " + module + "/" + nameOfImport);
                    var matches = declarations.Where(item => item.GetProperty("module").GetString() == module && item.GetProperty("name").GetString() == nameOfImport).ToArray();
                    if (matches.Length != 1) throw new InvalidDataException("Missing interop declaration for " + nameOfImport);
                    var declared = matches[0];
                    var declaredResult = declared.GetProperty("result").GetString();
                    if ((declaredResult == "void" ? "none" : declaredResult) != declaration.Result || !declared.GetProperty("parameters").EnumerateArray().Select(item => item.GetString()).SequenceEqual(declaration.Parameters) || declared.GetProperty("asyncReturn").ValueKind != JsonValueKind.Null)
                        throw new InvalidDataException("Incompatible interop declaration for " + nameOfImport);
                    if (declared.GetProperty("call").GetString() == "direct")
                    {
                        RequireSignature(function.Parameters, function.Result, declaration.Parameters, declaration.Result);
                        imports.Add(form);
                        continue;
                    }
                    RequireSignature(function.Parameters, function.Result, [.. declaration.Parameters, "i32"], "i32");
                    string call = "(call " + RawImport(module, nameOfImport) + string.Concat(declaration.Parameters.Select((_, i) => " (local.get " + i + ")")) + ")";
                    body = declaration.Result == "none" ? call : "(" + declaration.Result + ".store (local.get " + declaration.Parameters.Length + ") " + call + ")";
                    body += " (i32.const 0)";
                }
                else
                {
                    switch (module + "/" + nameOfImport)
                    {
                        // NetWasm 0.18 stdout writes complete synchronously on the
                        // transport worker. The stream and future handles are local.
                        case "wasi:cli/stdout@0.3.2/[stream-new-0]write-via-stream" when world == "net":
                            RequireSignature(function.Parameters, function.Result, [], "i64");
                            body = "(i64.const 4294967297)"; break;
                        case "cm32p2|wasi:cli/stdout@0.3/write-via-stream" when world == "net":
                            RequireSignature(function.Parameters, function.Result, ["i32"], "i32");
                            body = "(i32.const 1)"; break;
                        case "wasi:cli/stdout@0.3.2/[async-lower][stream-write-0]write-via-stream" when world == "net":
                            RequireSignature(function.Parameters, function.Result, ["i32", "i32", "i32"], "i32");
                            body = NetStdout(streaming: true); break;
                        case "$root/[thread-yield]" when world == "net":
                            RequireSignature(function.Parameters, function.Result, [], "i32");
                            body = "(i32.const 0)"; break;
                        case "cm32p2|wasi:cli/environment@0.3/get-environment":
                            RequireSignature(function.Parameters, function.Result, ["i32"], "none");
                            body = "(i64.store (local.get 0) (i64.const 0))"; break;
                        case "cm32p2|wasi:cli/stdout@0.2/get-stdout":
                        case "cm32p2|wasi:cli/stderr@0.2/get-stderr":
                            RequireSignature(function.Parameters, function.Result, [], "i32");
                            body = "(i32.const 1)"; break;
                        case "cm32p2|wasi:io/streams@0.2/[method]output-stream.blocking-write-and-flush":
                            RequireSignature(function.Parameters, function.Result, ["i32", "i32", "i32", "i32"], "none");
                            if (world == "net") { body = NetStdout(streaming: false); break; }
                            body = "(call " + RawImport(host, world != "ui" ? "log" : "client_log") + " (local.get 1) (local.get 2)) (i32.store8 (local.get 3) (i32.const 0))"; break;
                        case "cm32p2|wasi:io/error@0.2/error_drop":
                        case "cm32p2|wasi:io/streams@0.2/output-stream_drop":
                            RequireSignature(function.Parameters, function.Result, ["i32"], "none"); body = "(nop)"; break;
                        case "cm32p2|wasi:cli/exit@0.2/exit":
                            RequireSignature(function.Parameters, function.Result, ["i32"], "none"); body = "(unreachable)"; break;
                        case "$root/[waitable-set-new]":
                            RequireSignature(function.Parameters, function.Result, [], "i32"); body = "(i32.const 1)"; break;
                        case "$root/[waitable-join]":
                            RequireSignature(function.Parameters, function.Result, ["i32", "i32"], "none"); body = "(nop)"; break;
                        case "netwasm.host.v1/error_pending_managed":
                            RequireSignature(function.Parameters, function.Result, [], "i64"); body = "(i64.const 0)"; break;
                        case "netwasm.host.v1/error_take":
                            RequireSignature(function.Parameters, function.Result, [], "i32"); body = "(i32.const 0)"; break;
                        case "cm32p2|wasi:filesystem/preopens@0.3/get-directories":
                            RequireSignature(function.Parameters, function.Result, ["i32"], "none");
                            body = "(i64.store (local.get 0) (i64.const 0))"; break;
                        case "netwasm.host.v1/report_terminal_exception_v2":
                            RequireSignature(function.Parameters, function.Result, ["i32", "i32", "i32", "i32", "i32"], "none"); body = "(unreachable)"; break;
                        case "netwasm.host.v1/raise_terminal_exception":
                            RequireSignature(function.Parameters, function.Result, [], "none"); body = "(unreachable)"; break;
                        case "netwasm.host.v1/report_terminal_exception_v1":
                            RequireSignature(function.Parameters, function.Result, ["i32", "i32", "i32"], "none"); body = "(unreachable)"; break;
                        default:
                            if (module == "$root" || module.StartsWith("wasi:", StringComparison.Ordinal) || module.StartsWith("cm32p2|wasi:", StringComparison.Ordinal) || module == "netwasm.host.v1")
                            {
                                // Sandbox services have no implementation. Reaching one terminates the call.
                                body = "(unreachable)";
                                break;
                            }
                            throw new InvalidDataException("Unsupported runtime import: " + module + "/" + nameOfImport);
                    }
                }
                wrappers.Add("(func " + function.Name + Signature(function.Parameters, function.Result) + " " + body + ")");
            }
            string adaptedText = Path.Combine(scratch, "adapted.wat"), adaptedBinary = Path.Combine(scratch, "adapted.wasm");
            File.WriteAllText(adaptedText, "(module\n" + string.Join("\n", imports.Concat(kept).Concat(wrappers)) + "\n)\n");
            // Managed failures terminate the module. The engine has no Wasm EH support.
            ProcessRunner.Require(optimizer, adaptedText, "--all-features", "--disable-compact-imports", "--strip-eh", "-O2", "--shrink-level=1", "--remove-unused-module-elements", "--vacuum", "-o", adaptedBinary);
            var scalarText = Path.Combine(scratch, "scalar.wat");
            ProcessRunner.Require(optimizer, adaptedBinary, "--all-features", "--disable-compact-imports", "--emit-text", "--vacuum", "-o", scalarText);
            // Debug keeps the small literal helpers out of line, with v128
            // parameters. Inline them before lowering their comparison bodies.
            var scalarForms = Wat.Parts(File.ReadAllText(scalarText)).Skip(1).ToArray();
            bool inlineComparisons = false;
            for (int index = 0; index < scalarForms.Length; index++)
            {
                if (Wat.Head(scalarForms[index]) != "func") continue;
                var signature = Wat.Parts(scalarForms[index]).Skip(2).TakeWhile(part => part.StartsWith('(') && Wat.Head(part) is "type" or "param" or "result");
                if (!signature.Any(part => part.Contains("v128", StringComparison.Ordinal))) continue;
                scalarForms[index] = "(@binaryen.inline \"\\7f\")\n" + scalarForms[index];
                inlineComparisons = true;
            }
            if (inlineComparisons)
            {
                File.WriteAllText(scalarText, "(module\n" + string.Join("\n", scalarForms) + "\n)");
                ProcessRunner.Require(optimizer, scalarText, "--all-features", "--disable-compact-imports", "--inlining-optimizing", "-O2", "--remove-unused-module-elements", "--strip-toolchain-annotations", "--emit-text", "-o", scalarText);
            }
            File.WriteAllText(scalarText, ScalarWasm.LowerMemoryOperations(File.ReadAllText(scalarText)));
            var validated = Path.Combine(scratch, "validated.wasm");
            ProcessRunner.Require(optimizer, scalarText, "--mvp-features", "--enable-mutable-globals", "--enable-nontrapping-float-to-int", "--enable-sign-ext", "--enable-multivalue", "--enable-bulk-memory", "--enable-bulk-memory-opt", "--vacuum", "-o", validated);
            var checkedText = Path.Combine(scratch, "checked.wat");
            ProcessRunner.Require(optimizer, validated, "--all-features", "--disable-compact-imports", "--emit-text", "--vacuum", "-o", checkedText);
            ValidateFinal(Wat.Parts(File.ReadAllText(checkedText)).Skip(1).ToList(), abi, lifecycle, offset, capacity, maxPages);
            var destination = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            var staging = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = File.Create(staging))
                {
                    using (var source = File.OpenRead(validated)) source.CopyTo(stream);
                    config.WriteSections(stream, world, offset, capacity);
                    // The LAN loader limits the file separately from Wasm linear memory.
                    if (world == "net" && stream.Length > 64L * 1024 * 1024)
                        throw new InvalidDataException("net.wasm exceeds the 64 MiB transport file limit.");
                }
                File.Move(staging, destination, true);
            }
            finally { File.Delete(staging); }
            Console.WriteLine(world + " -> " + destination + " (" + new FileInfo(destination).Length + " bytes)");
        }
        finally { Directory.Delete(scratch, true); }
    }

    private static string Signature(string[] parameters, string result) =>
        (parameters.Length > 0 ? " (param " + string.Join(" ", parameters) + ")" : "") + (result != "none" ? " (result " + result + ")" : "");

    private static void RequireSignature(string[] parameters, string result, string[] expected, string expectedResult)
    {
        if (!parameters.SequenceEqual(expected) || result != expectedResult) throw new InvalidDataException("Unsupported Wasm function signature.");
    }

    private static void ValidateExports(List<string> forms, Dictionary<string, string[]> lifecycle)
    {
        var functions = forms.Where(form => Wat.Head(form) == "func").ToDictionary(form => Wat.Parts(form)[1]);
        var exports = forms.Where(form => Wat.Head(form) == "export").ToDictionary(form => Wat.Unquote(Wat.Parts(form)[1]));
        foreach (var (name, expected) in lifecycle)
        {
            if (!exports.TryGetValue(name, out var exported)) throw new InvalidDataException("Missing lifecycle export: " + name);
            var value = Wat.Parts(Wat.Parts(exported)[2]);
            if (value[0] != "func" || !functions.TryGetValue(value[1], out var function)) throw new InvalidDataException("Invalid lifecycle export: " + name);
            var signature = Wat.Signature(function);
            RequireSignature(signature.Parameters, signature.Result, expected, ModuleExports.ReturnsInt(name) ? "i32" : "none");
        }
    }

    private static void ValidateFinal(List<string> forms, Dictionary<string, Abi> abi, Dictionary<string, string[]> lifecycle, int offset, int capacity, int maxPages)
    {
        ValidateExports(forms, lifecycle);
        foreach (var form in forms.Where(form => Wat.Head(form) == "import"))
        {
            var parts = Wat.Parts(form);
            var name = Wat.Unquote(parts[2]);
            string module = Wat.Unquote(parts[1]);
            if (!abi.TryGetValue(module + "/" + name, out var declaration) || declaration.Module != module || Wat.Head(parts[3]) != "func") throw new InvalidDataException("Unexpected final import: " + name);
            var signature = Wat.Signature(parts[3]);
            RequireSignature(signature.Parameters, signature.Result, declaration.Parameters, declaration.Result);
        }
        var memories = forms.Where(form => Wat.Head(form) == "memory").ToArray();
        if (memories.Length != 1) throw new InvalidDataException("Expected one linear memory.");
        var memory = Wat.Parts(memories[0]);
        // Binaryen names every memory in its emitted text.
        if (memory.Count != 4 || !int.TryParse(memory[2], out int initial) || !int.TryParse(memory[3], out int maximum) || maximum > maxPages || initial > maximum || (long)initial * 65536 < (long)offset + capacity)
            throw new InvalidDataException($"Invalid delivery memory or memory maximum exceeds {maxPages / 16} MiB.");
        var memoryExports = forms.Where(form => Wat.Head(form) == "export").Select(Wat.Parts).Where(parts => Wat.Head(parts[2]) == "memory").ToArray();
        if (memoryExports.Length != 1 || Wat.Unquote(memoryExports[0][1]) != "memory") throw new InvalidDataException("Expected the exported memory.");
        if (forms.Any(form => Wat.Head(form) == "start")) throw new InvalidDataException("Unexpected start function.");
    }
}
