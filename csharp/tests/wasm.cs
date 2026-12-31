#:property TargetFramework=net10.0
#:property Nullable=enable
#:property TreatWarningsAsErrors=true
#:package Wasmtime@50.0.1
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using Wasmtime;
using Vera.WasmTests;
using static Vera.WasmTests.BotWire;

// C# 单文件测试入口；无需 csproj，首次运行由 dotnet 自动还原 Wasmtime。

string root = FindRoot();
try
{
    switch (args.FirstOrDefault() ?? "smoke")
    {
        case "smoke" when args.Length <= 1:
            ExtendedTests.Run(root);
            ModuleSmokeTests.Run(root);
            GapTests.Run(root, Path.Combine(root, "csharp/tests/fixtures/GapApi/build"), 256);
            CampTests.Run(root);
            BotSmokeTests.Run(root); break;
        case "extended" when args.Length == 1:
            ExtendedTests.Run(root); break;
        case "gaps" when args.Length is 1 or 3:
            GapTests.Run(root, args.Length == 3 ? Path.GetFullPath(args[1]) : Path.Combine(root, "csharp/tests/fixtures/GapApi/build"),
                args.Length == 3 ? int.Parse(args[2]) : 256); break;
        case "bot" when args.Length == 1:
            BotSmokeTests.Run(root); break;
        case "camp" when args.Length == 1:
            CampTests.Run(root); break;
        default:
            Console.Error.WriteLine("Usage: dotnet run --file csharp/tests/wasm.cs -- [smoke | extended | bot | camp | gaps [directory pages]]");
            return 2;
    }
    return 0;
}
catch (Exception error) { Console.Error.WriteLine(error); return 1; }

static string FindRoot([CallerFilePath] string source = "")
    => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "../.."));

namespace Vera.WasmTests
{

// 使用独立的测试宿主执行最终 Wasm；不引用 SDK，避免掩盖 ABI 编号错误。
internal static class Check
{
    public static void True(bool value, string message = "assertion failed")
    { if (!value) throw new InvalidDataException(message); }
    public static void Equal<T>(T expected, T actual, string message = "values differ")
    { True(EqualityComparer<T>.Default.Equals(expected, actual), $"{message}: expected {expected}, got {actual}"); }
    public static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T> actual)
    { True(expected.SequenceEqual(actual), "sequences differ"); }
    public static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidDataException($"expected {typeof(T).Name}");
    }
}

internal sealed class WasmModule : IDisposable
{
    private readonly Engine engine = CreateEngine();
    private static Engine CreateEngine()
    {
        // .NET 9+ Windows apphost 的 CET shadow stack 与信号式 trap 恢复不兼容。
        // 改用运行时显式边界检查；仍然执行实际 Wasm 并捕获真正的 TrapException。
        using var config = new Config().WithSignalsBasedTraps(false).WithRelaxedSIMD(false, true).WithSIMD(false);
        return new Engine(config);
    }
    public Module Module { get; }
    private readonly byte[] bytes;
    public WasmModule(string path)
    {
        try
        {
            bytes = File.ReadAllBytes(path);
            Module = Module.FromBytes(engine, Path.GetFileName(path), bytes);
        }
        catch { engine.Dispose(); throw; }
    }
    public Linker NewLinker() => new(engine);
    public Store NewStore() => new(engine);
    public byte[][] Sections(string name)
    {
        using var stream = new MemoryStream(bytes, false);
        using var reader = new BinaryReader(stream, Encoding.UTF8);
        Check.Equal(0x6d736100u, reader.ReadUInt32(), "Wasm magic");
        Check.Equal(1u, reader.ReadUInt32(), "Wasm version");
        var result = new List<byte[]>();
        while (stream.Position < stream.Length)
        {
            byte id = reader.ReadByte();
            int size = ReadLeb(reader);
            long end = checked(stream.Position + size);
            Check.True(end <= stream.Length, "truncated Wasm section");
            if (id == 0)
            {
                int length = ReadLeb(reader);
                Check.True(stream.Position + length <= end, "truncated custom section name");
                string sectionName = Encoding.UTF8.GetString(reader.ReadBytes(length));
                if (sectionName == name) result.Add(reader.ReadBytes(checked((int)(end - stream.Position))));
            }
            stream.Position = end;
        }
        return result.ToArray();
    }
    private static int ReadLeb(BinaryReader reader)
    {
        uint value = 0;
        for (int shift = 0; shift < 35; shift += 7)
        {
            byte b = reader.ReadByte();
            Check.True(shift != 28 || (b & 0xf0) == 0, "invalid u32 LEB128");
            value |= (uint)(b & 127) << shift;
            if ((b & 128) == 0) return checked((int)value);
        }
        throw new InvalidDataException("invalid LEB128");
    }
    public void Dispose() { Module.Dispose(); engine.Dispose(); }
}

internal delegate int ImportCallback(WasmInstance host, ReadOnlySpan<ValueBox> args);

internal sealed class WasmInstance : IDisposable
{
    private readonly Store store;
    private readonly Linker linker;
    public Instance Instance { get; }
    public Memory Memory => Instance.GetMemory("memory") ?? throw new InvalidDataException("missing memory export");
    public WasmInstance(WasmModule module, string world, IReadOnlyDictionary<string, ImportCallback> callbacks, bool copilot = false)
    {
        store = module.NewStore(); linker = module.NewLinker();
        try
        {
            foreach (var import in module.Module.Imports)
            {
                string expected = copilot && import.Name is ("snapshot_capture" or "copilot_intents" or "order_at" or "async_submit" or "async_receipt")
                    ? "vera:copilot@1.0" : world;
                if (world == "vera:net@1.0" && import.Name == "fd_write") expected = "wasi_snapshot_preview1";
                Check.Equal(expected, import.ModuleName, "import world");
                Check.True(import is FunctionImport, $"non-function import {import.Name}");
                var function = (FunctionImport)import;
                Check.True(callbacks.TryGetValue(import.Name, out var callback), $"unmocked import {import.Name}");
                Check.True(function.Results.Count <= 1 && function.Results.All(k => k == ValueKind.Int32), "unexpected result signature");
                linker.DefineFunction(import.ModuleName, import.Name, (_, args, results) =>
                {
                    int value = callback!(this, args);
                    if (results.Length == 1) results[0] = value;
                }, function.Parameters, function.Results);
            }
            Instance = linker.Instantiate(store, module.Module);
        }
        catch { linker.Dispose(); store.Dispose(); throw; }
    }
    public Span<byte> Bytes(int ptr, int length) => Memory.GetSpan(ptr, length);
    public string Text(int ptr, int length) => Encoding.UTF8.GetString(Bytes(ptr, length));
    public int I32(int ptr) => BinaryPrimitives.ReadInt32LittleEndian(Bytes(ptr, 4));
    public long I64(int ptr) => BinaryPrimitives.ReadInt64LittleEndian(Bytes(ptr, 8));
    public void Put32(int ptr, int value) => BinaryPrimitives.WriteInt32LittleEndian(Bytes(ptr, 4), value);
    public void Put64(int ptr, long value) => BinaryPrimitives.WriteInt64LittleEndian(Bytes(ptr, 8), value);
    public void Call(string name, params ValueBox[] args)
        => (Instance.GetFunction(name) ?? throw new InvalidDataException($"missing export {name}")).Invoke(args);
    public void CheckMemoryLimit(int pages)
    {
        Memory.Grow(pages - Memory.GetSize());
        Check.Equal((long)pages, Memory.GetSize(), "memory page limit");
        Check.Throws<WasmtimeException>(() => Memory.Grow(1));
        Check.Equal((long)pages, Memory.GetSize(), "failed growth changed memory");
    }
    public void Dispose() { linker.Dispose(); store.Dispose(); }
}

internal static class ExtendedTests
{
    private const long Cell = (2L << 48) | (3L << 16) | 4;
    private static int Delivery(WasmModule module) => BinaryPrimitives.ReadInt32LittleEndian(module.Sections("vera.delivery").Single().AsSpan(1));

    public static void Run(string root)
    {
        string directory = Path.Combine(root, "csharp/tests/fixtures/ExtendedApi/build");
        Rules(Path.Combine(directory, "rules.wasm"));
        Ui(Path.Combine(directory, "ui.wasm"));
        Copilot(Path.Combine(directory, "copilot.wasm"));
        Decoder(Path.Combine(directory, "decoder.wasm"));
        Net(Path.Combine(directory, "net.wasm"));
    }

    private static void Rules(string path)
    {
        using var module = new WasmModule(path);
        var actions = new List<int>();
        var orders = new List<int>();
        var attacks = new List<(long Target, long Unit)>();
        var damage = new List<(long Target, int Warhead, long Amount, long Source)>();
        var writes = new List<(long Scope, int Id, long Value)>();
        const long house = (1L << 47) | 2;
        int triggers = 0;
        string log = "";
        using var host = new WasmInstance(module, "vera:sim@1.0", new Dictionary<string, ImportCallback>
        {
            ["log"] = (h, a) => { log = h.Text(a[0].AsInt32(), a[1].AsInt32()); return 0; },
            ["get"] = (h, a) =>
            {
                long value = a[1].AsInt32() switch
                {
                    243 => 2, 247 => 456, 248 => -1, 249 => 100, 318 => -1, 319 => 9,
                    _ => throw new InvalidDataException("unexpected property")
                };
                h.Put64(a[2].AsInt32(), value);
                return 0;
            },
            ["lookup"] = (h, a) =>
            {
                Check.Equal(15, a[0].AsInt32());
                Check.Equal("Score", h.Text(a[1].AsInt32(), a[2].AsInt32()));
                h.Put32(a[3].AsInt32(), 1001);
                return 0;
            },
            ["var_set"] = (_, a) =>
            {
                writes.Add((a[0].AsInt64(), a[1].AsInt32(), a[2].AsInt64()));
                return 0;
            },
            ["order"] = (h, a) =>
            {
                int p = a[1].AsInt32(), command = h.I32(p);
                orders.Add(command);
                Check.Equal(house, a[0].AsInt64());
                bool houseOrder = command is 10 or 22;
                Check.Equal(houseOrder ? 24 : 32, a[2].AsInt32());
                Check.Equal(houseOrder ? 0 : 1, h.I32(p + 4));
                Check.Equal(command == 10 ? (1L << 48) | 42 : 0L, h.I64(p + 16));
                if (command == 3)
                {
                    attacks.Add((h.I64(p + 8), h.I64(p + 24)));
                    return 0;
                }
                if (!houseOrder) Check.Equal(55L, h.I64(p + 24));
                Check.Equal(command switch { 17 or 18 or 25 => 88L, 21 or 22 or 26 => Cell, _ => 0L }, h.I64(p + 8));
                return 0;
            },
            ["trigger_create"] = (h, a) =>
            {
                int p = a[0].AsInt32();
                Check.Equal(1, ++triggers);
                Check.Equal(64 + 5 * 80, a[1].AsInt32(), "unexpected trigger size");
                Check.Equal(1, h.I32(p + 24)); Check.Equal(5, h.I32(p + 28));
                Check.Equal(1023, h.I32(p + 32)); Check.Equal(15, h.I32(p + 40));
                void CheckAction(int index, int kind, int target, int id, long value, long recipient = 0)
                {
                    int action = p + 64 + index * 80;
                    Check.Equal(kind, h.I32(action)); Check.Equal(target, h.I32(action + 4));
                    Check.Equal(id, h.I32(action + 8)); Check.Equal(value, h.I64(action + 24));
                    Check.Equal(recipient, h.I64(action + 48));
                }
                CheckAction(0, 1006, 1, 7, 90);
                CheckAction(1, 1006, 0, 7, 91);
                CheckAction(2, 1015, 4, 0, 23, house);
                CheckAction(3, 1015, 4, 0, 24, house);
                CheckAction(4, 1015, 4, 0, 25);
                h.Put64(a[2].AsInt32(), 44);
                return 0;
            },
            ["trigger_remove"] = (_, _) => throw new InvalidDataException("unexpected removal"),
            ["trigger_bind"] = (_, _) => throw new InvalidDataException("unexpected binding"),
            ["action"] = (h, a) =>
            {
                int kind = a[0].AsInt32(), p = a[2].AsInt32();
                long target = a[1].AsInt64();
                Check.Equal(72, a[3].AsInt32());
                actions.Add(kind);
                switch (kind)
                {
                    case 1043:
                        Check.Equal(55L, target); Check.Equal(2, h.I32(p)); Check.Equal(-1, h.I32(p + 4));
                        Check.Equal(2, h.I32(p + 8)); Check.Equal(32L, h.I64(p + 16)); Check.Equal(500L, h.I64(p + 24));
                        Check.Equal(Cell, h.I64(p + 32)); Check.Equal(9L, h.I64(p + 48)); break;
                    case 1044: Check.Equal(-1, h.I32(p)); break;
                    case 1027:
                        Check.Equal(55L, target); Check.Equal(15L, h.I64(p + 16)); Check.Equal(8L, h.I64(p + 48));
                        Check.Equal(48, h.I32(p + 68));
                        int spec = h.I32(p + 64);
                        Check.Equal(7, h.I32(spec)); Check.Equal(-1, h.I32(spec + 4)); Check.Equal(99L, h.I64(spec + 8));
                        Check.Equal(123L, h.I64(spec + 16)); Check.Equal(-17, h.I32(spec + 44)); break;
                    case 1028: Check.Equal(700L, target); break;
                    case 1029: Check.Equal(701L, target); break;
                    case 132: Check.Equal(4, h.I32(p)); Check.Equal(66L, h.I64(p + 16)); break;
                    case 140: Check.Equal(Cell, h.I64(p + 32)); break;
                    case 149: Check.Equal(55L, target); Check.Equal(8L, h.I64(p + 16)); break;
                    case 95: // NukeStrike
                        Check.Equal(Cell, target); Check.True(h.Bytes(p, 72).IndexOfAnyExcept((byte)0) < 0);
                        return 3; // Refused
                    case 11: // ShowText
                        Check.Equal(0L, target); Check.Equal("目标 A", h.Text(h.I32(p + 56), h.I32(p + 60))); break;
                    case 27: // TimerSet
                        Check.Equal(0L, target); Check.Equal(37L, h.I64(p + 16)); break;
                    case 134: // SuperWeaponReset
                        Check.Equal((1L << 47) | 2, target); Check.Equal(4, h.I32(p)); break;
                    case 1006: // Damage
                        damage.Add((target, h.I32(p), h.I64(p + 16), h.I64(p + 48))); break;
                    case 1007: // Heal
                        Check.Equal(57L, target); Check.Equal(23L, h.I64(p + 16)); break;
                    case 1015: // AddMoney
                        Check.Equal(house, target); Check.Equal(24L, h.I64(p + 16)); break;
                    case 1008: // CreateObject
                        Check.Equal(Cell, target); Check.Equal(42, h.I32(p)); Check.Equal(255, h.I32(p + 4));
                        Check.Equal((1L << 47) | 2, h.I64(p + 40));
                        h.Put64(a[4].AsInt32(), 4294967301L); return 0;
                }
                h.Put64(a[4].AsInt32(), kind == 1027 ? 700 : 0);
                return 0;
            }
        });
        host.Call("vera_init"); host.Call("on_frame");
        Check.Equal("rules ok", log);
        Check.Sequence(new[] { 7, 10, 14, 16, 17, 18, 20, 21, 22, 23, 24, 25, 26, 3, 3, 3, 3, 3, 3 }, orders);
        Check.Sequence(new[] { (81L, 56L), (82L, 55L), (83L, 55L), (84L, 55L), (85L, 56L), (86L, 57L) }, attacks);
        Check.Sequence(new[] { (0L, 5, 11L), (0L, 106, 12L), (house, 1001, 4294967301L), (house, 1001, -4294967302L), (0L, 7, 13L) }, writes);
        Check.Equal(1, triggers);
        Check.Sequence(new[] { 1043, 1044, 1027, 1028, 1029, 132, 140, 149, 95, 11, 27, 134, 1006, 1006, 1007, 1015, 1008 }, actions);
        Check.Sequence(new[] { (55L, 7, 90L, 88L), (56L, 0, 91L, 0L) }, damage);
        int record = Delivery(module);
        host.Bytes(record, 576).Clear();
        host.Put32(record + 148, record + 160); host.Put32(record + 152, 416);
        host.Call("on_decide", record, 1);
        Check.Equal(1, host.I32(record + 144)); Check.Equal(56L, host.I64(record + 136));
        Check.Equal(1, host.I32(record + 164)); Check.Equal(13L, host.I64(record + 208));
        host.Put32(record + 4, 1062);
        host.Put32(record + 144, 0);
        host.Call("on_decide", record, 1);
        Check.Equal(1, host.I32(record + 144));
        Check.Equal(-1, host.I32(record + 176)); Check.Equal(2, host.I32(record + 180));
        Console.WriteLine("PASS extended rules: properties, orders, variables, triggers, projectile spec, routines, stock actions, path");
    }

    private static void Ui(string path)
    {
        using var module = new WasmModule(path);
        string log = "";
        var writes = new List<(int, long)>();
        using var host = new WasmInstance(module, "vera:client@1.0", new Dictionary<string, ImportCallback>
        {
            ["client_log"] = (h, a) => { log = h.Text(a[0].AsInt32(), a[1].AsInt32()); return 0; },
            ["client_find"] = (_, _) => throw new InvalidDataException("invalid UI query reached the host"),
            ["client_get"] = (h, a) =>
            {
                Check.Equal(77L, a[0].AsInt64());
                h.Put64(a[2].AsInt32(), a[1].AsInt32() switch { 318 => 12, 319 => 4, _ => throw new InvalidDataException() });
                return 0;
            },
            ["client_set"] = (_, a) => { Check.Equal(77L, a[0].AsInt64()); writes.Add((a[1].AsInt32(), a[2].AsInt64())); return 0; }
        });
        host.Call("client_init"); host.Call("client_on_start");
        Check.Sequence(new[] { (250, 1L), (251, 2L) }, writes);
        int ptr = Delivery(module);
        host.Bytes(ptr, 96).Clear();
        host.Put32(ptr, 10); host.Put32(ptr + 16, -3); host.Put32(ptr + 20, 12);
        host.Put32(ptr + 32, 11); host.Put32(ptr + 48, 10); host.Put32(ptr + 52, 21);
        host.Put32(ptr + 64, 12); host.Put32(ptr + 84, 1);
        host.Call("client_on_events", ptr, 3);
        Check.Equal("drag ok", log);
        Console.WriteLine("PASS extended UI: dragging and image fit");
    }

    private static void Copilot(string path)
    {
        using var module = new WasmModule(path);
        Check.True(module.Module.Exports.All(e => e.Name != "on_rules"));
        string log = "";
        int triggers = 0, queries = 0;
        int[] expectedTriggers = [1056, 1057, 1058, 1074];
        static void Order(WasmInstance h, int p, int size)
        {
            Check.Equal(32, size); Check.Equal(26, h.I32(p)); Check.Equal(1, h.I32(p + 4));
            Check.Equal(Cell, h.I64(p + 8)); Check.Equal(91L, h.I64(p + 24));
        }
        using var host = new WasmInstance(module, "vera:sim@1.0", new Dictionary<string, ImportCallback>
        {
            ["log"] = (h, a) => { log = h.Text(a[0].AsInt32(), a[1].AsInt32()); return 0; },
            ["frame"] = (_, _) => 33,
            ["get"] = (h, a) =>
            {
                int prop = a[1].AsInt32();
                long seat = (1L << 47) | 2;
                (long subject, long value) = prop switch
                {
                    293 => (6, 3), 302 => (6, 4), 309 => (6, 77),
                    >= 303 and <= 308 => (seat, 4294967296L + prop - 303),
                    >= 368 and <= 373 => (seat, 500 + prop - 368),
                    315 => (seat, 102), 316 => (seat, 103),
                    384 => (4L << 48, 1), 488 => (seat, 1), 310 => (Cell, 7),
                    429 => (91, -1), 446 => (91, 0),
                    _ => throw new InvalidDataException($"unexpected property {prop}")
                };
                Check.Equal(subject, a[0].AsInt64());
                h.Put64(a[2].AsInt32(), value);
                return prop == 446 ? 3 : 0;
            },
            ["find"] = (h, a) =>
            {
                int p = a[0].AsInt32();
                const long superType = (1L << 48) | (7L << 32) | 4;
                (int scope, long type, long viewpoint, int[] props) = queries++ switch
                {
                    0 => (2, (1L << 48) | 7, 91, new[] { 434 }),
                    1 => (0, 0L, 91, new[] { 415 }),
                    2 => (2, superType, 0, new[] { 435 }),
                    3 => (0, superType, 0, new[] { 436, 437, 1 }),
                    4 => (8, superType, 91, new[] { 398 }),
                    _ => throw new InvalidDataException("unexpected standard seat query")
                };
                Check.Equal(64 + 16 * props.Length, a[1].AsInt32());
                Check.Equal(scope, h.I32(p));
                Check.Equal(type, h.I64(p + 24));
                Check.Equal(viewpoint, h.I64(p + 40));
                Check.Equal(props.Length, h.I32(p + 56));
                if (props[0] == 435) { Check.Equal(Cell, h.I64(p + 8)); Check.Equal(1536, h.I32(p + 16)); }
                for (int i = 0; i < props.Length; i++)
                {
                    int clause = p + 64 + 16 * i;
                    Check.Equal(0, h.I32(clause));
                    Check.Equal(props[i], h.I32(clause + 4));
                    Check.Equal(props[i] == 1 ? (1L << 47) | 2 : 1L, h.I64(clause + 8));
                }
                h.Bytes(a[4].AsInt32(), 16).Clear();
                return 0;
            },
            ["trigger_create"] = (h, a) =>
            {
                Check.Equal(expectedTriggers[triggers++], h.I32(a[0].AsInt32() + 32));
                h.Put64(a[2].AsInt32(), 44);
                return 0;
            },
            ["trigger_remove"] = (_, _) => throw new InvalidDataException("unexpected removal"),
            ["trigger_bind"] = (_, _) => throw new InvalidDataException("unexpected binding"),
            ["snapshot_capture"] = (h, a) =>
            {
                h.Put32(a[2].AsInt32(), 224);
                if (a[1].AsInt32() < 224) return 3;
                int p = a[0].AsInt32();
                h.Bytes(p, 224).Clear(); h.Put32(p, 1); h.Put32(p + 4, 33); h.Put64(p + 8, (1L << 47) | 2);
                h.Put32(p + 16, 1); h.Put64(p + 24, 999); h.Put64(p + 84, 91); h.Put32(p + 220, 3);
                return 0;
            },
            ["copilot_intents"] = (h, a) =>
            {
                int p = a[0].AsInt32();
                h.Put32(a[2].AsInt32(), 72); h.Bytes(p, 72).Clear(); h.Put32(p, 1); h.Put64(p + 8, 17);
                h.Put32(p + 20, 1); h.Put32(p + 24, 1); h.Put32(p + 48, 2);
                h.Put64(p + 56, Cell); h.Put64(p + 64, 91); return 0;
            },
            ["order_at"] = (h, a) =>
            {
                Check.Equal(33, a[0].AsInt32()); Check.Equal(2, a[1].AsInt32());
                Order(h, a[2].AsInt32(), a[3].AsInt32()); h.Put64(a[4].AsInt32(), 1); return 0;
            },
            ["async_submit"] = (h, a) =>
            {
                Order(h, a[0].AsInt32(), a[1].AsInt32()); h.Put64(a[2].AsInt32(), 4294967300L); return 0;
            },
            ["async_receipt"] = (h, a) =>
            {
                Check.Equal(4294967300L, a[0].AsInt64()); Check.Equal(1, a[1].AsInt32());
                h.Put64(a[2].AsInt32(), 4); return 0;
            }
        }, copilot: true);
        host.Call("vera_init"); host.Call("on_frame");
        Check.Equal("copilot ok", log); Check.Equal(expectedTriggers.Length, triggers); Check.Equal(5, queries);
        int p = Delivery(module);
        host.Bytes(p, 480).Clear();
        host.Put32(p + 4, 1067); host.Put64(p + 72, 777);
        host.Put32(p + 124, 1074); host.Put64(p + 152, 4294967300L);
        int partial = p + 240, single = p + 360;
        host.Put32(partial + 4, 1057); host.Put64(partial + 72, unchecked((long)0x80000001f0000002UL));
        host.Put64(partial + 80, 7L | (5L << 16) | (2L << 32));
        host.Put32(partial + 88, 1); host.Put32(partial + 92, unchecked((int)0x80000003));
        host.Put32(single + 4, 1057); host.Put64(single + 32, 4294967301L);
        host.Put64(single + 80, 1L | (1L << 16)); host.Put32(single + 88, 1);
        host.Call("on_events", p, 4);
        Check.Equal("events ok", log); host.CheckMemoryLimit(512);
        Console.WriteLine("PASS copilot: restricted imports, factory and seat reads, query context, events, orders and receipts");
    }

    private static void Net(string path)
    {
        using var module = new WasmModule(path);
        foreach (string section in new[] { "vera.delivery", "vera.actions", "vera.vars", "vera.notify", "vera.config" })
            Check.Equal(0, module.Sections(section).Length);
        Check.Equal(15, module.Module.Imports.Count(i => i.ModuleName == "vera:net@1.0"));
        Check.Equal(16, module.Module.Imports.Count);
        var stdout = new StringBuilder();
        var messages = new List<string>();
        int polls = 0;
        var invites = new List<string>();
        using var host = new WasmInstance(module, "vera:net@1.0", new Dictionary<string, ImportCallback>
        {
            ["fd_write"] = (h, a) =>
            {
                Check.Equal(1, a[0].AsInt32()); Check.Equal(1, a[2].AsInt32());
                int vec = a[1].AsInt32(), size = h.I32(vec + 4);
                Check.True(size is >= 0 and <= 65536);
                stdout.Append(h.Text(h.I32(vec), size));
                h.Put32(a[3].AsInt32(), size);
                return 0;
            },
            ["net_report_status"] = (h, a) =>
            {
                Check.Equal(0, a[0].AsInt32());
                messages.Add(h.Text(a[1].AsInt32(), a[2].AsInt32()));
                return 0;
            },
            ["net_set_share_address"] = (h, a) =>
            {
                invites.Add(h.Text(a[0].AsInt32(), a[1].AsInt32())); return 0;
            },
            ["game_poll_outbound"] = (h, a) =>
            {
                if (polls++ != 0) return -11;
                Check.Equal(2048, a[2].AsInt32());
                int p = a[0].AsInt32();
                BinaryPrimitives.WriteInt32BigEndian(h.Bytes(p, 4), 0x0ac80102);
                h.Put32(p + 4, 1234 | (5678 << 16)); h.Put32(p + 8, unchecked((int)0x81234567));
                h.Bytes(a[1].AsInt32(), 3)[2] = 255;
                return 3;
            },
            ["game_deliver_datagram"] = (h, a) =>
            {
                Check.Equal(0x0ac80102, a[0].AsInt32()); Check.Equal(5678, a[1].AsInt32()); Check.Equal(1234, a[2].AsInt32());
                Check.Equal(2, a[4].AsInt32()); Check.Equal((byte)42, h.Bytes(a[3].AsInt32(), 2)[1]); return 0;
            },
            ["udp_bind"] = (_, a) => a[0].AsInt32() == 4 && a[1].AsInt32() == 1234 ? 7 : -22,
            ["udp_local_addr"] = (h, a) =>
            {
                Check.Equal(7, a[0].AsInt32()); "127.0.0.1:1234"u8.CopyTo(h.Bytes(a[1].AsInt32(), a[2].AsInt32())); return 14;
            },
            ["udp_send_to"] = (h, a) =>
            {
                Check.Equal(7, a[0].AsInt32()); Check.Equal("127.0.0.1:1234", h.Text(a[1].AsInt32(), a[2].AsInt32()));
                Check.Equal((byte)255, h.Bytes(a[3].AsInt32(), a[4].AsInt32())[2]); return 3;
            },
            ["udp_recv_from"] = (h, a) =>
            {
                Check.Equal(7, a[0].AsInt32()); "127.0.0.1:5678\0"u8.CopyTo(h.Bytes(a[1].AsInt32(), a[2].AsInt32()));
                h.Bytes(a[3].AsInt32(), a[4].AsInt32())[1] = 42; return 2;
            },
            ["udp_close"] = (_, a) => a[0].AsInt32() == 7 ? 0 : -22,
            ["tcp_connect"] = (h, a) =>
            {
                Check.Equal("localhost", h.Text(a[0].AsInt32(), a[1].AsInt32()));
                Check.Equal(1235, a[2].AsInt32()); Check.Equal(0, a[3].AsInt32()); return 8;
            },
            ["tcp_poll_ready"] = (_, a) => a[0].AsInt32() == 8 ? 0 : -22,
            ["tcp_write"] = (h, a) =>
            {
                Check.Equal(8, a[0].AsInt32()); Check.Equal((byte)42, h.Bytes(a[1].AsInt32(), a[2].AsInt32())[1]); return 2;
            },
            ["tcp_read"] = (_, a) => a[0].AsInt32() == 8 && a[2].AsInt32() == 2048 ? -11 : -22,
            ["tcp_close"] = (_, a) => a[0].AsInt32() == 8 ? 0 : -22,
            ["net_wait"] = (_, a) => a[0].AsInt32() == 2 ? 1 : 0
        });
        int Invoke(string name, params ValueBox[] args) => (int)host.Instance.GetFunction("vera_net_" + name)!.Invoke(args)!;
        Check.Equal(0, Invoke("init"));
        Check.Equal(0, Invoke("host_start", 1234, 1235));
        Check.Equal("邀请已发布", stdout.ToString().TrimEnd('\r', '\n'));
        Check.Sequence(new[] { new string('界', 170) + "ab", "本地:1234" }, invites);
        Check.Equal(-1, Invoke("alloc", 0));
        Check.Equal(-1, Invoke("alloc", 513));
        var address = "本地:1234"u8;
        int ptr = Invoke("alloc", address.Length);
        Check.True(ptr > 0);
        Check.Equal(-1, Invoke("alloc", address.Length));
        address.CopyTo(host.Bytes(ptr, address.Length));
        Check.Equal(-22, Invoke("connect", ptr + 1, address.Length));
        Check.Equal(-22, Invoke("connect", ptr, address.Length - 1));
        host.Call("vera_net_free", ptr, address.Length - 1);
        Check.Equal(0x0ac80102, Invoke("connect", ptr, address.Length));
        host.Call("vera_net_free", ptr, address.Length);
        Check.Equal(-22, Invoke("connect", ptr, address.Length));
        ptr = Invoke("alloc", 512);
        Check.True(ptr > 0);
        host.Call("vera_net_free", ptr, 512);
        Check.Equal(1, Invoke("poll", 4294967297L)); Check.Equal(2, polls);
        Check.Equal(0, Invoke("stop"));
        Check.Sequence(new[] { "初始化", "stop" }, messages);
        host.CheckMemoryLimit(2048);
        Console.WriteLine("PASS net: 15 transport imports, WASI stdout, callbacks, UTF-8, mixed-endian datagrams, nonblocking errors and memory");
    }

    private static void Decoder(string path)
    {
        using var module = new WasmModule(path);
        Check.Equal(0, module.Sections("vera.delivery").Length);
        string log = "";
        using var host = new WasmInstance(module, "vera:decoder@1.0", new Dictionary<string, ImportCallback>
        {
            ["log"] = (h, a) => { log = h.Text(a[0].AsInt32(), a[1].AsInt32()); return 0; },
            ["session_blob"] = (h, a) =>
            {
                Check.Equal(2, a[1].AsInt32()); h.Bytes(a[0].AsInt32(), 2)[1] = 19; return 3;
            }
        });
        int Invoke(string name, params ValueBox[] args) => (int)host.Instance.GetFunction(name)!.Invoke(args)!;
        int p = Invoke("buffer", 1);
        Check.True(p > 0); host.Bytes(p, 1)[0] = 42; Check.Equal(7, Invoke("open", p, 1));
        p = Invoke("buffer", 8);
        host.Put32(p, 12345);
        Check.Equal(4, Invoke("decrypt_block", 7, 4294967297L, p, 4, p + 4));
        Check.Equal(12345, host.I32(p + 4)); Check.Equal(-1, Invoke("decrypt_block", 7, 0L, p, 4, p + 4));
        host.Call("close", 7); Check.Equal("closed", log); host.CheckMemoryLimit(1024);
        Console.WriteLine("PASS decoder: exports, buffer growth, session length, block and close");
    }
}

internal static class ModuleSmokeTests
{
    // 独立定义线协议编号；不要从待测 SDK 的生成结果中读取。
    private const int Art = 152, ArtFrame = 235, ArtSpeed = 237, ArtLoop = 238;
    private const long Global = 4L << 48, Node = (5L << 48) | 1;
    public static void Run(string root)
    {
        foreach (string world in new[] { "rules", "ui" })
        {
            using var module = new WasmModule(Path.Combine(root, $"csharp/tests/fixtures/EngineApi/build/{world}.wasm"));
            var sections = module.Sections("vera.delivery");
            Check.Equal(1, sections.Length); Check.Equal(0, module.Sections("vera.vars").Length);
            Check.Equal((byte)1, sections[0][0]);
            int eventPointer = BinaryPrimitives.ReadInt32LittleEndian(sections[0].AsSpan(1));
            Check.True(BinaryPrimitives.ReadUInt32LittleEndian(sections[0].AsSpan(5)) >= 32);
            var logs = new List<string>(); var writes = new List<(int, long)>();
            ImportCallback log = (h, a) => { logs.Add(h.Text(a[0].AsInt32(), a[1].AsInt32())); return 0; };
            ImportCallback get = (h, a) =>
            {
                long reference = a[0].AsInt64(); int prop = a[1].AsInt32();
                long value = (reference, prop) switch
                {
                    (Global, 240) => 0,
                    (_, 239) => reference == 101 ? 1 : 0,
                    (Node, ArtFrame) => 2,
                    (Node, 236) => 4,
                    (Node, ArtSpeed) => 100,
                    (Node, ArtLoop) => 1,
                    _ => throw new InvalidDataException($"unexpected get {reference}/{prop}")
                };
                h.Put64(a[2].AsInt32(), value); return 0;
            };
            var callbacks = new Dictionary<string, ImportCallback>
            {
                ["log"] = log, ["client_log"] = log, ["get"] = get, ["client_get"] = get,
                ["client_node_create"] = (h, a) =>
                {
                    Check.Equal(6, a[0].AsInt32()); Check.Equal(0L, a[1].AsInt64()); Check.Equal(0, a[3].AsInt32());
                    h.Put64(a[4].AsInt32(), Node); return 0;
                },
                ["client_set"] = (_, a) =>
                {
                    Check.Equal(Node, a[0].AsInt64()); int prop = a[1].AsInt32(); long value = a[2].AsInt64();
                    writes.Add((prop, value)); return prop == ArtSpeed && value < 0 ? 3 : 0;
                },
                ["client_set_bytes"] = (h, a) =>
                {
                    Check.Equal(Node, a[0].AsInt64()); Check.Equal(Art, a[1].AsInt32());
                    Check.Equal("fixture.webp", h.Text(a[2].AsInt32(), a[3].AsInt32())); return 0;
                }
            };
            using var host = new WasmInstance(module, world == "ui" ? "vera:client@1.0" : "vera:sim@1.0", callbacks);
            if (world == "ui")
            {
                host.Call("client_init"); host.Call("client_on_start");
                Check.Sequence(new[] { (ArtFrame, 3L), (ArtSpeed, 50L), (ArtLoop, 0L), (ArtSpeed, -1L) }, writes.Take(4));
                host.Bytes(eventPointer, 32).Clear(); host.Put32(eventPointer, 9); host.Put64(eventPointer + 8, Node);
                host.Call("client_on_events", eventPointer, 1);
                Check.Equal((ArtFrame, 0L), writes[^1]);
                Check.Sequence(new[] { "ui properties ok", "ui refused ok", "art ended ok" }, logs);
            }
            else
            {
                host.Call("vera_init"); host.Call("on_rules"); host.Call("on_scenario_start"); host.Call("on_frame");
                Check.Sequence(new[] { "rules hook", "rules properties ok" }, logs);
                string[] literals = Enumerable.Range(8, 9).Select(length => "abcdefghijklmnop"[..length]).ToArray();
                string[] comparisons = ["", "abcdefg", "abcdefghijklmnopq", "abcdefghXjklmnop", "xbcdefghijklmnop", "abcdefghijklmnoX", "\u4e2d\u6587\u6d4b\u8bd5abcdefgh",
                    .. literals, .. literals.Select(value => "x" + value), .. literals.Select(value => value + "x")];
                foreach (string value in comparisons)
                {
                    byte[] input = Encoding.UTF8.GetBytes(value);
                    input.CopyTo(host.Bytes(eventPointer, input.Length));
                    host.Call("on_message", 0L, eventPointer, input.Length);
                    int expected = 0;
                    for (int length = 8; length <= 16; length++)
                        if (value == "abcdefghijklmnop"[..length]) expected |= 1 << (length - 8);
                    if (value.StartsWith("abcdefgh", StringComparison.Ordinal)) expected |= 512;
                    if (value.EndsWith("abcdefgh", StringComparison.Ordinal)) expected |= 1024;
                    if (value == "abcdefghijklmnop") expected |= 2048;
                    if (value == "abcdefghi") expected |= 4096;
                    if (value == "abcdefghij") expected |= 8192;
                    if (value.StartsWith("abcdefghijk", StringComparison.Ordinal)) expected |= 16384;
                    if (value.EndsWith("abcdefghijkl", StringComparison.Ordinal)) expected |= 32768;
                    if (value == "abcdefghijklm") expected |= 65536;
                    if (value != "abcdefghijklmn") expected |= 131072;
                    if (value == "abcdefghijklmno") expected |= 262144;
                    Check.Equal(expected.ToString(), logs[^1], $"scalar ordinal comparison: {value}");
                }
                Check.Equal(2 + comparisons.Length, logs.Count, "comparison callbacks");
                Console.WriteLine($"PASS scalar ordinal string/span comparisons: {comparisons.Length} runtime inputs");
            }
            host.CheckMemoryLimit(256);
            Console.WriteLine($"PASS {world}: new properties, lifecycle and 16 MiB limit");
        }
    }
}

internal static class CampTests
{
    public static void Run(string root)
    {
        using var module = new WasmModule(Path.Combine(root, "csharp/tests/fixtures/CampSearch/build/rules.wasm"));
        foreach (string scenario in new[] { "late", "absent", "refused", "two-humans", "player-absent" })
        {
            int frame = 0, lastFindFrame = -1, firstBaseFrame = -1, finds = 0;
            var logs = new List<string>();
            long House(int index) => (1L << 47) | (uint)index;
            var callbacks = new Dictionary<string, ImportCallback>
            {
                ["log"] = (h, a) => { logs.Add(h.Text(a[0].AsInt32(), a[1].AsInt32())); return 0; },
                ["lookup"] = (h, a) =>
                {
                    Check.Equal(0, a[0].AsInt32());
                    string name = h.Text(a[1].AsInt32(), a[2].AsInt32());
                    Check.True(name is "AMCV" or "GACNST");
                    h.Put32(a[3].AsInt32(), name == "AMCV" ? 1 : 2); return 0;
                },
                ["get"] = (h, a) =>
                { Check.Equal(101L, a[0].AsInt64()); Check.Equal(9, a[1].AsInt32()); h.Put64(a[2].AsInt32(), (2L << 48) | (10L << 16) | 10); return 0; },
                ["find"] = (h, a) =>
                {
                    Check.True(frame > lastFindFrame, "multiple camp pages in one frame");
                    lastFindFrame = frame; finds++;
                    int q = a[0].AsInt32(), output = a[2].AsInt32(), result = a[4].AsInt32();
                    int scope = h.I32(q), count = 0; long after = h.I64(q + 48), next = 0;
                    if (scope == 1)
                    {
                        Check.Equal(16, a[3].AsInt32()); Check.Equal(1, h.I32(q + 56));
                        Check.Equal(88, h.I32(q + 68)); // IsHuman
                        bool human = h.I64(q + 72) == 1;
                        if (after == 0) next = 10; // Empty first page must be retained.
                        else if (after == 10)
                        {
                            h.Put64(output, House(human ? 1 : 2)); count = 1; next = 20;
                        }
                        else
                        {
                            Check.Equal(20L, after);
                            if (!human) { h.Put64(output, House(3)); h.Put64(output + 8, House(4)); count = 2; }
                            else if (scenario == "two-humans") { h.Put64(output, House(5)); count = 1; }
                        }
                    }
                    else
                    {
                        Check.Equal(0, scope); Check.Equal(1, a[3].AsInt32());
                        long owner = h.I64(q + 32), type = h.I64(q + 24);
                        if (owner == House(1))
                        {
                            Check.Equal(0L, type);
                            if (after == 0) next = 100;
                            else { Check.Equal(100L, after); if (scenario != "player-absent") { count = 1; h.Put64(output, 101); } }
                        }
                        else
                        {
                            Check.True(owner == House(2) || owner == House(3) || owner == House(4));
                            Check.True(type == (1L << 48 | 1) || type == (1L << 48 | 2));
                            if (firstBaseFrame < 0) firstBaseFrame = frame;
                            Check.Equal(0, logs.Count, "camp decided before base scan finished");
                            if (scenario == "refused") return 3;
                            if (after == 0) next = 200;
                            else if (after == 200) next = 300;
                            else
                            {
                                Check.Equal(300L, after);
                                if (scenario == "late" && owner != House(2) && type == (1L << 48 | 2))
                                { count = 1; h.Put64(output, owner == House(3) ? 201 : 202); }
                            }
                        }
                    }
                    h.Put32(result, count); h.Put32(result + 4, 0); h.Put64(result + 8, next); return 0;
                }
            };
            using var host = new WasmInstance(module, "vera:sim@1.0", callbacks);
            host.Call("vera_init"); host.Call("on_scenario_start");
            for (frame = 1; frame <= 80 && logs.Count == 0; frame++) host.Call("on_frame");
            Check.Equal(1, logs.Count);
            if (scenario == "late") { Check.Equal("camp ready", logs[0]); Check.True(frame > firstBaseFrame + 3); }
            else if (scenario == "refused") Check.Equal("camp failed: Refused", logs[0]);
            else Check.True(logs[0].StartsWith("camp invalid: ", StringComparison.Ordinal));
            int completedFinds = finds;
            for (int i = 0; i < 3; i++) { frame++; host.Call("on_frame"); }
            Check.Equal(completedFinds, finds); Check.Equal(1, logs.Count);
            Console.WriteLine($"PASS camp: {scenario}, bounded pages and terminal state");
        }
    }
}

internal static class GapTests
{
    private const long Bridge = (2L << 48) | (10L << 16) | 10;
    // Independent ABI expectations: do not infer the expected signature from the
    // module, SDK assembly or abi.json used by the production finalizer.
    private static void CheckImports(WasmModule module, bool client)
    {
        foreach (var import in module.Module.Imports)
        {
            Check.Equal(client ? "vera:client@1.0" : "vera:sim@1.0", import.ModuleName);
            Check.True(import is FunctionImport);
            var function = (FunctionImport)import;
            ValueKind[] parameters = import.Name switch
            {
                "budget_left" or "client_budget_left" => [],
                "client_rules_get" => [ValueKind.Int32, ValueKind.Int32, ValueKind.Int32, ValueKind.Int32, ValueKind.Int32, ValueKind.Int32, ValueKind.Int32],
                "log" or "client_log" or "client_send_order" => [ValueKind.Int32, ValueKind.Int32],
                "get" or "client_get" or "order" => [ValueKind.Int64, ValueKind.Int32, ValueKind.Int32],
                "find" or "client_find" => [ValueKind.Int32, ValueKind.Int32, ValueKind.Int32, ValueKind.Int32, ValueKind.Int32],
                "random" or "client_random" or "trigger_create" => [ValueKind.Int32, ValueKind.Int32, ValueKind.Int32],
                "trigger_bind" => [ValueKind.Int64, ValueKind.Int64],
                "trigger_remove" => [ValueKind.Int64],
                "client_action" => [ValueKind.Int32, ValueKind.Int64, ValueKind.Int32, ValueKind.Int32],
                _ => throw new InvalidDataException($"Unexpected gap import {import.Name}")
            };
            Check.Sequence(parameters, function.Parameters);
            Check.Sequence(import.Name is "log" or "client_log" ? Array.Empty<ValueKind>() : [ValueKind.Int32], function.Results);
        }
    }
    public static void Run(string root, string directory, int pages)
    {
        foreach (string world in new[] { "rules", "ui" })
        {
            bool client = world == "ui";
            using var module = new WasmModule(Path.Combine(directory, world + ".wasm"));
            CheckImports(module, client);
            int delivery = BinaryPrimitives.ReadInt32LittleEndian(module.Sections("vera.delivery").Single().AsSpan(1));
            int frame = 0, eventKey = 0, orders = 0, selections = 0;
            bool initializing = true;
            int budgetCalls = 0, longReads = 0, retryReads = 0;
            bool collapsed = false;
            var logs = new List<string>();
            var queries = new Dictionary<(int Frame, int Type), int>();
            ImportCallback get = (h, a) =>
            {
                long reference = a[0].AsInt64(); int prop = a[1].AsInt32();
                long value; int status = 0;
                if (prop == 241)
                {
                    Check.True(reference is 101 or 102 or 103);
                    value = reference == 101 ? 1 : 0;
                    if (reference == 103) { Check.True(client); status = 1; }
                }
                else
                {
                    Check.Equal(242, prop); Check.True(reference >= Bridge && reference <= Bridge + (3L << 16));
                    int x = (int)((reference >> 16) & 65535);
                    value = x == 10 ? (collapsed ? 0 : 1) : x == 11 ? 2 : 0;
                    if (x == 13) { Check.True(client); status = 3; }
                }
                h.Put64(a[2].AsInt32(), value); return status;
            };
            ImportCallback order = (h, a) =>
            {
                int index = client ? 0 : 1, ptr = a[index].AsInt32(), length = a[index + 1].AsInt32();
                int kind = h.I32(ptr), count = h.I32(ptr + 4); long target = h.I64(ptr + 8), value = h.I64(ptr + 16);
                Check.True(count is >= 0 and <= 1024); Check.Equal(24 + count * 8, length);
                for (int i = 0; i < count; i++) Check.Equal(1000L + i, h.I64(ptr + 24 + i * 8));
                if (!client)
                {
                    long owner = a[0].AsInt64();
                    if (owner == ((1L << 47) | 9)) { Check.Equal(30, kind); orders++; return 4; }
                    if (owner == ((1L << 47) | 10)) { Check.Equal(30, kind); orders++; return 3; }
                    Check.Equal((1L << 47) | 2, owner);
                }
                if (orders < 3)
                {
                    Check.Equal(0, kind); Check.Equal(Bridge, target); Check.Equal(0L, value);
                    Check.Equal(new[] { 64, 65, 1024 }[orders], count);
                }
                else if (orders < 13)
                {
                    Check.Equal(28, kind); Check.Equal(1, count);
                    int command = new[] { 0, 1, 3, 4, 5, 17, 18, 21, 25, 26 }[orders - 3];
                    Check.Equal((long)command, value);
                    Check.Equal(command is 0 or 4 or 5 or 21 or 26 ? Bridge : 101L, target);
                }
                else if (orders < 15)
                {
                    Check.Equal(29, kind); Check.Equal(1, count); Check.Equal(0L, value);
                    Check.Equal(orders == 13 ? Bridge : 101L, target);
                }
                else { Check.Equal(15, orders); Check.Equal(30, kind); Check.Equal(0, count); Check.Equal(0L, target); Check.Equal(0L, value); }
                orders++;
                return client && kind is >= 28 and <= 30 ? 4 : 0;
            };
            ImportCallback find = (h, a) =>
            {
                int ptr = a[0].AsInt32(), length = a[1].AsInt32(), output = a[2].AsInt32(), result = a[4].AsInt32();
                Check.Equal(1, a[3].AsInt32());
                int type = (int)(h.I64(ptr + 24) & 0xffffffffL); Check.True(type is >= 1 and <= 6);
                Check.Equal((1L << 48) | (uint)type, h.I64(ptr + 24));
                int clauses = h.I32(ptr + 56); Check.Equal(64 + clauses * 16, length); Check.Equal(type <= 2 ? 1 : 0, clauses);
                if (clauses == 1)
                {
                    Check.Equal(type == 1 ? 0 : 2, h.I32(ptr));
                    Check.Equal(type == 1 ? 241 : 242, h.I32(ptr + 68));
                    Check.Equal(type == 1 ? 1L : 2L, h.I64(ptr + 72));
                    Check.Equal((byte)0, h.Bytes(ptr + 65, 1)[0]);
                }
                var key = (frame, type); queries.TryGetValue(key, out int calls); queries[key] = calls + 1;
                Check.Equal(0, calls, "more than one page per search/callback");
                long after = h.I64(ptr + 48); int count = 0; long next = 0;
                if (frame == 0)
                {
                    Check.Equal(0L, after);
                    if (type == 1) next = 10;
                    else
                    {
                        Check.True(type is >= 4 and <= 6);
                        if (type == 4) { count = 1; h.Put64(output, 888); }
                        if (type == 6) return 3;
                    }
                }
                else if (type == 1)
                {
                    Check.True(frame <= 3, "completed search called host");
                    Check.Equal(frame == 1 ? 0L : frame == 2 ? 10L : 30L, after);
                    if (frame == 3) { count = 1; h.Put64(output, 777); }
                    else next = frame == 1 ? 10 : 30;
                }
                else if (type == 2)
                {
                    Check.True(frame <= 2); Check.Equal(frame == 1 ? 0L : 20L, after); next = frame == 1 ? 20 : 0;
                }
                else { Check.Equal(1, frame); Check.Equal(0L, after); return 3; }
                h.Put32(result, count); h.Put32(result + 4, 0); h.Put64(result + 8, next); return 0;
            };
            var callbacks = new Dictionary<string, ImportCallback>
            {
                [client ? "client_budget_left" : "budget_left"] = (_, _) =>
                {
                    Check.True(initializing);
                    budgetCalls++;
                    return client ? 123456 : int.MaxValue;
                },
                ["client_rules_get"] = (h, a) =>
                {
                    Check.True(client);
                    string section = h.Text(a[0].AsInt32(), a[1].AsInt32());
                    string key = h.Text(a[2].AsInt32(), a[3].AsInt32());
                    int ptr = a[4].AsInt32(), capacity = a[5].AsInt32(), length = a[6].AsInt32();
                    h.Put32(length, -1);
                    if (initializing) return 4;
                    string value;
                    switch (section, key)
                    {
                        case ("General", "BuildSpeed"): value = "0.75"; break;
                        case ("General", "Empty"): value = ""; break;
                        case ("General", "Missing"): return 2;
                        case ("Units", "0"): return 3;
                        case ("界面", "说明"):
                            longReads++;
                            value = new string('矿', 400) + "!";
                            break;
                        case ("General", "Retry"):
                            if (++retryReads == 1) { h.Put32(length, capacity + 1); return 0; }
                            return 3;
                        default: throw new InvalidDataException($"Unexpected rule [{section}] {key}");
                    }
                    byte[] bytes = Encoding.UTF8.GetBytes(value);
                    h.Put32(length, bytes.Length);
                    if (bytes.Length <= capacity) bytes.AsSpan().CopyTo(h.Bytes(ptr, bytes.Length));
                    return 0;
                },
                [client ? "client_log" : "log"] = (h, a) => { logs.Add(h.Text(a[0].AsInt32(), a[1].AsInt32())); return 0; },
                [client ? "client_get" : "get"] = get,
                [client ? "client_find" : "find"] = find,
                [client ? "client_send_order" : "order"] = order,
                [client ? "client_random" : "random"] = (h, a) =>
                { Check.Equal(int.MinValue, a[0].AsInt32()); Check.Equal(int.MaxValue, a[1].AsInt32()); h.Put32(a[2].AsInt32(), int.MaxValue); return 0; },
                ["trigger_create"] = (h, a) =>
                {
                    int ptr = a[0].AsInt32(); Check.Equal(144, a[1].AsInt32()); Check.Equal(31, h.I32(ptr + 32));
                    Check.Equal(1, h.I32(ptr + 24)); Check.Equal(1, h.I32(ptr + 28)); Check.Equal(1036, h.I32(ptr + 64));
                    eventKey = h.I32(ptr + 72); h.Put64(a[2].AsInt32(), 9001); return 0;
                },
                ["trigger_bind"] = (_, a) => { Check.Equal(9001L, a[0].AsInt64()); Check.Equal(Bridge, a[1].AsInt64()); return 0; },
                ["trigger_remove"] = (_, _) => throw new InvalidDataException("unexpected trigger removal"),
                ["client_action"] = (h, a) =>
                {
                    Check.Equal(5, a[0].AsInt32()); int ptr = a[2].AsInt32(); Check.Equal(72, a[3].AsInt32());
                    Check.Equal((long)selections, h.I64(ptr + 16)); int count = selections == 0 ? 65 : 1025;
                    Check.Equal(count * 8, h.I32(ptr + 68)); int data = h.I32(ptr + 64);
                    for (int i = 0; i < count; i++) Check.Equal(1000L + i, h.I64(data + i * 8));
                    selections++; return 0;
                }
            };
            using var host = new WasmInstance(module, client ? "vera:client@1.0" : "vera:sim@1.0", callbacks);
            try
            {
                host.Call(client ? "client_init" : "vera_init");
                initializing = false;
                host.Call(client ? "client_on_start" : "on_scenario_start");
                Check.Equal(1, budgetCalls);
                Check.Equal(client ? 2 : 0, longReads);
                Check.Equal(client ? 2 : 0, retryReads);
                Check.Sequence(new[] { "start checks ok" }, logs);
                Check.Equal(client ? 16 : 18, orders); Check.Equal(client ? 2 : 0, selections);
                for (frame = 1; frame <= 4; frame++)
                {
                    if (client) host.Call("client_on_render", 0.016f, 0f); else host.Call("on_frame");
                }
                Check.Equal(10, queries.Values.Sum());
                if (!client)
                {
                    collapsed = true; host.Bytes(delivery, 120).Clear();
                    host.Put32(delivery, eventKey); host.Put32(delivery + 4, 31);
                    host.Put64(delivery + 16, Bridge); host.Put64(delivery + 64, Bridge);
                    host.Call("on_events", delivery, 1); Check.Equal("bridge event ok", logs[^1]);
                }
                host.CheckMemoryLimit(client ? Math.Min(pages, 512) : pages);
            }
            catch (Exception error) { throw new InvalidDataException($"{world} gap fixture failed; guest logs: {string.Join(", ", logs)}", error); }
            Console.WriteLine($"PASS {world}: bridge, planning wire/status, unit boundaries, query continuations, memory maximum");
        }
    }
}

// 故意与 SDK 独立，使用线协议编号检查真实 Wasm 的参数编码。
internal static class BotWire
{
    internal static class P
    {
        public const int Type=0, Owner=1, Category=2, HealthPercent=5, Cell=9, Mission=12,
            Relation=32, Money=82, LowPower=85, IsDefeated=87, Ore=95, Revealed=96,
            Placeable=97, Cost=116, Visible=156, BuildingType=189, BuildingReady=191,
            BuildingQueued=192, InfantryReady=199, InfantryQueued=200,
            VehicleReady=203, VehicleQueued=204, OnMap=239, SeatHouse=240;
    }
    internal static class C
    {
        public const int AttackMove=4, Deploy=6, Queue=9, Place=12, Harvest=26, Take=27;
    }
    public const long GlobalRef=4L<<48, House=(1L<<47)|2, OtherHouse=(1L<<47)|5;
    public static long Cell(int x, int y) => (2L<<48)|((long)x<<16)|(uint)y;
    public static (int X, int Y) XY(long cell) => ((int)((cell>>16)&65535), (int)(cell&65535));
    public static readonly long Home=Cell(30,30);
    public static readonly string[][] Names = [
        ["SMCV","NACNST","NAPOWR","NAREFN","NAHAND","NAWEAP","E2","HTNK","HARV"],
        ["AMCV","GACNST","GAPOWR","GAREFN","GAPILE","GAWEAP","E1","MTNK","CMIN"]
    ];
}

internal sealed class BotObject
{
    public long Ref, Type, Owner, Category, Cell, Mission;
    public long OnMap=1, Health=100, Visible=1, Relation;
}
internal sealed record Order(int Frame, int Command, long Target, long Value, long[] Units, int Status);
internal sealed record Clause(int Prop, byte Op, long Value);
internal sealed record Query(int Scope, int Area, long Cell, int Radius, long Type, long Owner,
    long Viewpoint, long After, List<Clause> Clauses);

internal sealed class BotHost : IDisposable
{
    private readonly WasmModule module;
    private readonly WasmInstance vm;
    private readonly Dictionary<string,int> nameIds;
    private readonly Dictionary<long,long> costs;
    private readonly Queue<Order> pending=[];
    private readonly bool noSeat, automatic, rejectFirstPlacement;
    private readonly string? missingType;
    private readonly int pageSize, ownedScanLimit;
    private int eventKey, infantryProduct, vehicleProduct;
    private long serial=100;
    public int Frame { get; private set; }
    public bool RejectedPlacement { get; private set; }
    public List<string> Logs { get; }=[];
    public List<Order> Orders { get; }=[];
    public List<Query> Queries { get; }=[];
    public Dictionary<int,long> Props { get; }=[];
    public List<BotObject> Objects { get; }=[];
    public List<long> Places { get; }=[Cell(34,32),Cell(35,30),Cell(31,35)];
    public List<long> Ore { get; }=[Cell(38,34)];
    public Dictionary<int,long> Starts { get; }=new() { [0]=Home,[1]=Cell(90,90),[2]=Cell(110,40) };
    public long[] Types { get; }
    public Func<Query,bool>? FailFind { get; set; }
    public Func<Order,bool>? RefuseOrder { get; set; }

    public BotHost(WasmModule module, int side=0, bool noSeat=false, int pageSize=64,
        bool automatic=false, string? missingType=null, bool rejectFirstPlacement=false, int ownedScanLimit=int.MaxValue)
    {
        this.module=module; this.noSeat=noSeat; this.pageSize=pageSize;
        this.ownedScanLimit=ownedScanLimit;
        this.automatic=automatic; this.missingType=missingType; this.rejectFirstPlacement=rejectFirstPlacement;
        nameIds=Names.SelectMany(n=>n).Select((n,i)=>(n,i:i+1)).ToDictionary(p=>p.n,p=>p.i);
        Types=Names[side].Select(Type).ToArray();
        long[] prices=[3000,3000,800,2000,500,2000,100,800,1400];
        costs=Names.SelectMany(n=>n).Select((n,i)=>(id:Type(n),cost:prices[i%9])).ToDictionary(p=>p.id,p=>p.cost);
        foreach (int prop in typeof(P).GetFields().Select(f=>(int)f.GetRawConstantValue()!)) Props[prop]=0;
        Props[P.Money]=10000;
        var callbacks=new Dictionary<string,ImportCallback>
        {
            ["frame"]=(_,_)=>Frame,
            ["log"]=(v,a)=> { Logs.Add(v.Text(a[0].AsInt32(),a[1].AsInt32())); return 0; },
            ["lookup"]=(v,a)=>
            {
                Check.Equal(0,a[0].AsInt32()); string name=v.Text(a[1].AsInt32(),a[2].AsInt32());
                if (!nameIds.TryGetValue(name,out int id) || name==this.missingType) return 2;
                v.Put32(a[3].AsInt32(),id); return 0;
            },
            ["get"]=(v,a)=>Get(v,a[0].AsInt64(),a[1].AsInt32(),a[2].AsInt32()),
            ["find"]=(v,a)=>Find(v,a[0].AsInt32(),a[1].AsInt32(),a[2].AsInt32(),a[3].AsInt32(),a[4].AsInt32()),
            ["order"]=(v,a)=>Submit(v,a[0].AsInt64(),a[1].AsInt32(),a[2].AsInt32()),
            // Debug 会保留通用绑定和清理分支，但本示例不应调用这两个接口。
            ["trigger_bind"]=(_,_)=>throw new InvalidDataException("unexpected trigger binding"),
            ["trigger_remove"]=(_,_)=>throw new InvalidDataException("unexpected trigger removal"),
            ["trigger_create"]=(v,a)=>
            {
                int ptr=a[0].AsInt32(); Check.Equal(144,a[1].AsInt32()); Check.Equal(House,v.I64(ptr));
                Check.Equal(-1,v.I32(ptr+20)); // 没有 decision handler。
                Check.Equal(1,v.I32(ptr+24)); Check.Equal(1,v.I32(ptr+28));
                Check.Equal(1043,v.I32(ptr+32)); Check.Equal(1036,v.I32(ptr+64));
                eventKey=v.I32(ptr+72); v.Put64(a[2].AsInt32(),9001); return 0;
            }
        };
        vm=new WasmInstance(module,"vera:sim@1.0",callbacks);
        try
        {
            vm.Call("vera_init"); vm.Call("on_scenario_start");
            Check.True(vm.Instance.GetFunction("on_rules") is null,"bot must not export on_rules");
            Check.Equal(0,module.Sections("vera.vars").Length);
        }
        catch { vm.Dispose(); throw; }
    }
    private long Type(string name)=>(1L<<48)| (uint)nameIds[name];
    public BotObject Add(int slot, Action<BotObject>? configure=null)
    {
        var o=new BotObject { Ref=++serial,Type=Types[slot],Owner=House,
            Category=slot is 0 or 7 or 8 ? 1 : slot==6 ? 0 : 3,Cell=Home,Mission=5 };
        configure?.Invoke(o); Objects.Add(o); return o;
    }
    public BotHost Base() { for(int slot=1;slot<=5;slot++) Add(slot); return this; }
    public BotHost Army(int infantry=4,int tanks=2)
    { for(int i=0;i<infantry;i++) Add(6); for(int i=0;i<tanks;i++) Add(7); return this; }
    private static long Property(BotObject o,int prop)=>prop switch
    {
        P.Type=>o.Type,P.Owner=>o.Owner,P.Category=>o.Category,P.OnMap=>o.OnMap,
        P.HealthPercent=>o.Health,P.Visible=>o.Visible,P.Relation=>o.Relation,
        P.Cell=>o.Cell,P.Mission=>o.Mission,P.Placeable or P.Revealed or P.Ore=>1,
        _=>throw new InvalidDataException($"unmocked property {prop}")
    };
    private int Get(WasmInstance v,long reference,int prop,int output)
    {
        long value;
        if(reference==GlobalRef && prop==P.SeatHouse) value=noSeat?0:House;
        else if(reference==House) value=Props[prop];
        else if((reference>>48)==1 && prop==P.Cost) value=costs[reference];
        else if((reference>>48)==3 && prop==P.Cell)
        { if(!Starts.TryGetValue((int)(reference&0xffffffffL),out value)) return 2; }
        else
        {
            var o=Objects.SingleOrDefault(o=>o.Ref==reference);
            if(o is null) return 1;
            // 隐藏敌人的坐标不能被用来选取目标。
            if(prop==P.Cell && o.Owner!=House) Check.Equal(1L,o.Visible);
            value=Property(o,prop);
        }
        v.Put64(output,value); return 0;
    }
    private int Submit(WasmInstance v,long owner,int ptr,int length)
    {
        Check.Equal(House,owner);
        int command=v.I32(ptr),count=v.I32(ptr+4);
        Check.True(count>=0 && count<=1024); Check.Equal(24+count*8,length);
        var units=Enumerable.Range(0,count).Select(i=>v.I64(ptr+24+i*8)).ToArray();
        foreach(long unit in units)
            Check.True(Objects.Any(o=>o.Ref==unit&&o.Owner==House&&o.OnMap==1&&o.Health>0),"invalid ordered unit");
        var entry=new Order(Frame,command,v.I64(ptr+8),v.I64(ptr+16),units,0);
        if(RefuseOrder?.Invoke(entry)==true) entry=entry with { Status=3 };
        Orders.Add(entry); if(entry.Status==0 && automatic) pending.Enqueue(entry);
        return entry.Status;
    }
    private int Find(WasmInstance v,int ptr,int length,int output,int capacity,int result)
    {
        int count=v.I32(ptr+56); Check.True(count>=0); Check.Equal(64+16*count,length);
        var clauses=Enumerable.Range(0,count).Select(i=>new Clause(v.I32(ptr+68+i*16),v.Bytes(ptr+65+i*16,1)[0],v.I64(ptr+72+i*16))).ToList();
        var q=new Query(v.I32(ptr),v.I32(ptr+4),v.I64(ptr+8),v.I32(ptr+16),v.I64(ptr+24),v.I64(ptr+32),v.I64(ptr+40),v.I64(ptr+48),clauses);
        Check.Equal(House,q.Viewpoint,"queries must use bot viewpoint"); Queries.Add(q);
        if(FailFind?.Invoke(q)==true) return 3;
        IEnumerable<BotObject> candidates;
        if(q.Scope==0)
        {
            Check.True(clauses.Any(c=>c.Prop==P.OnMap&&c.Value==1));
            Check.True(clauses.Any(c=>c.Prop==P.HealthPercent&&c.Op==4&&c.Value==0));
            if(q.Owner!=0) Check.Equal(House,q.Owner);
            else
            {
                Check.True(clauses.Any(c=>c.Prop==P.Relation&&c.Value==2));
                Check.True(clauses.Any(c=>c.Prop==P.Visible&&c.Value==1));
            }
            candidates=Objects.Where(o=>q.Owner==0||o.Owner==q.Owner);
        }
        else
        {
            Check.Equal(2,q.Scope); Check.Equal(1,q.Area);
            bool placement=clauses.Any(c=>c.Prop==P.Placeable);
            Check.True(placement?q.Type!=0:clauses.Any(c=>c.Prop==P.Revealed&&c.Value==1));
            var (x,y)=XY(q.Cell);
            candidates=(placement?Places:Ore).Where(r=>
            {
                var (cx,cy)=XY(r); return Math.Pow(cx-x,2)+Math.Pow(cy-y,2)<=Math.Pow(q.Radius/256.0,2);
            }).Select(r=>new BotObject { Ref=r,Cell=r });
        }
        // The host charges candidate scans before checking type and clauses.
        // A scan cut short returns the first unexamined key, including on empty pages.
        int limit=Math.Min(capacity,pageSize), found=0, scanned=0;
        int scanLimit=q.Scope==0&&q.Owner!=0?ownedScanLimit:int.MaxValue;
        long next=0;
        if(limit>0) foreach(var o in candidates.Where(o=>o.Ref>=q.After).OrderBy(o=>o.Ref))
        {
            if(scanned==scanLimit) { next=o.Ref; break; }
            scanned++;
            if(q.Scope==0&&q.Type!=0&&q.Type!=o.Type) continue;
            if(!clauses.All(c=>c.Op switch
            {
                0=>Property(o,c.Prop)==c.Value,4=>Property(o,c.Prop)>c.Value,
                _=>throw new InvalidDataException($"unmocked op {c.Op}")
            })) continue;
            v.Put64(output+found*8,o.Ref);
            if(++found==limit) { next=o.Ref+1; break; }
        }
        v.Put32(result,found); v.Put64(result+8,next); return 0;
    }
    public BotHost Tick(int frame)
    {
        Frame=frame;
        if(automatic) while(pending.TryDequeue(out var order)) Apply(order);
        vm.Call("on_frame"); return this;
    }
    public BotHost Phase(int which,int frame=15) { for(int i=0;i<=which;i++) Tick(frame+i*15); return this; }
    public List<Order> OrdersOf(int command)=>Orders.Where(o=>o.Command==command).ToList();
    public void Refused(long owner=House,int reason=7,int command=12)
    {
        var delivery=module.Sections("vera.delivery").Single();
        Check.Equal((byte)1,delivery[0]); Check.True(BinaryPrimitives.ReadUInt32LittleEndian(delivery.AsSpan(5))>=120);
        int ptr=BinaryPrimitives.ReadInt32LittleEndian(delivery.AsSpan(1));
        vm.Bytes(ptr,120).Clear(); vm.Put32(ptr,eventKey); vm.Put32(ptr+4,1043);
        vm.Put64(ptr+40,owner); vm.Put64(ptr+72,command); vm.Put64(ptr+80,reason);
        vm.Call("on_events",ptr,1);
    }
    private void Apply(Order entry)
    {
        // 命令在下一 tick 才生效，保留接口的异步边界；这并不是完整游戏生产模型。
        int slot=Array.IndexOf(Types,entry.Value);
        if(entry.Command==C.Deploy) { Objects.RemoveAll(o=>entry.Units.Contains(o.Ref)); Add(1); }
        else if(entry.Command==C.Queue)
        {
            Props[P.Money]-=costs[entry.Value]; bool building=slot>=2&&slot<=5,infantry=slot==6;
            Props[building?P.BuildingQueued:infantry?P.InfantryQueued:P.VehicleQueued]=1;
            Props[building?P.BuildingReady:infantry?P.InfantryReady:P.VehicleReady]=1;
            if(building) Props[P.BuildingType]=entry.Value;
            else if(infantry) infantryProduct=slot; else vehicleProduct=slot;
        }
        else if(entry.Command==C.Place)
        {
            if(rejectFirstPlacement&&!RejectedPlacement) { RejectedPlacement=true; Refused(); return; }
            Add(slot,o=>o.Cell=entry.Target); Props[P.BuildingReady]=0; Props[P.BuildingQueued]=0;
            if(slot==3) Add(8); // 矿厂附送的第一辆矿车。
        }
        else if(entry.Command==C.Take)
        {
            bool infantry=entry.Value==2; Add(infantry?infantryProduct:vehicleProduct);
            Props[infantry?P.InfantryReady:P.VehicleReady]=0; Props[infantry?P.InfantryQueued:P.VehicleQueued]=0;
        }
        else if(entry.Command==C.Harvest)
            foreach(long unit in entry.Units) Objects.Single(o=>o.Ref==unit).Mission=10;
    }
    public void CheckMemoryLimit()=>vm.CheckMemoryLimit(512);
    public void Dispose()=>vm.Dispose();
}

internal static class BotSmokeTests
{
    public static void Run(string root)
    {
        using var module=new WasmModule(Path.Combine(root,"examples/csharp/seat-bot/build/bot.wasm"));
        int passed=0;
        void Test(string name,Action test)
        {
            try { test(); passed++; Console.WriteLine("PASS bot: "+name); }
            catch(Exception error) { throw new InvalidDataException("FAIL bot: "+name,error); }
        }
        Test("no seat / no work",()=>
        {
            using var h=new BotHost(module,noSeat:true); h.Phase(2);
            Check.Sequence(new[]{"seat-bot: no seat"},h.Logs); Check.Equal(0,h.Orders.Count); Check.Equal(0,h.Queries.Count);
        });
        Test("defeated and unscheduled frames",()=>
        {
            using var h=new BotHost(module); h.Add(0); h.Tick(14); Check.Equal(0,h.Queries.Count);
            h.Props[P.IsDefeated]=1; h.Tick(15); Check.Equal(0,h.Queries.Count);
        });
        Test("MCV deployment is throttled and does not assume immediate success",()=>
        {
            using var h=new BotHost(module); h.Add(0); h.Tick(15).Tick(30).Tick(60).Tick(75);
            Check.Sequence(new[]{15,75},h.OrdersOf(C.Deploy).Select(o=>o.Frame));
        });
        Test("faction detection resumes across scan-limited empty pages",()=>
        {
            using var h=new BotHost(module,ownedScanLimit:2);
            var tanks=Enumerable.Range(0,4).Select(_=>h.Add(7)).ToArray();
            var mcv=h.Add(0);
            h.Tick(15).Tick(16).Tick(17);
            Check.Equal(0,h.Orders.Count);
            Check.Sequence(new[]{0L,tanks[2].Ref,mcv.Ref},h.Queries.Select(q=>q.After));
            Check.True(h.Queries.All(q=>q.Type==h.Types[0]));
            for(int frame=18;frame<=60;frame++) h.Tick(frame);
            Check.Sequence(new[]{mcv.Ref},h.OrdersOf(C.Deploy).Single().Units);
            Check.True(h.Logs.Contains("seat-bot: Soviet build order"));
        });
        Test("construction waits for owned building searches to finish",()=>
        {
            using var h=new BotHost(module,ownedScanLimit:2);
            h.Add(1);
            h.Add(4); h.Add(5);
            var power=h.Add(2);
            for(int frame=15;frame<=90;frame++) h.Tick(frame);
            Check.Sequence(new[]{h.Types[3]},h.OrdersOf(C.Queue).Select(o=>o.Value));
            Check.True(h.Queries.Any(q=>q.Type==power.Type&&q.After!=0));
            Check.Equal(0,h.OrdersOf(C.Deploy).Count);
        });
        Test("missing rule types and unsupported faction do not issue invalid orders",()=>
        {
            using var h=new BotHost(module,missingType:"NAWEAP"); h.Add(0); h.Phase(2); Check.Equal(0,h.Orders.Count);
            Check.True(h.Logs.Contains("seat-bot: required rules type missing"));
            using var unknown=new BotHost(module); unknown.Add(0,o=>o.Type=999); unknown.Phase(2); Check.Equal(0,unknown.Orders.Count);
        });
        Test("construction, busy queues, and off-map products",()=>
        {
            using var h=new BotHost(module); h.Add(1); h.Add(2,o=>o.OnMap=0); h.Tick(15);
            Check.Equal(h.Types[2],h.OrdersOf(C.Queue)[0].Value);
            h.Props[P.BuildingQueued]=1; h.Tick(30).Tick(45).Tick(60); Check.Equal(1,h.OrdersOf(C.Queue).Count);
        });
        Test("low power queues another power plant",()=>
        {
            using var h=new BotHost(module); h.Base(); h.Props[P.LowPower]=1; h.Tick(15);
            Check.Equal(h.Types[2],h.OrdersOf(C.Queue)[0].Value);
        });
        Test("insufficient money never queues a building",()=>
        {
            using var h=new BotHost(module); h.Add(1); h.Props[P.Money]=10; h.Tick(15); Check.Equal(0,h.Orders.Count);
        });
        Test("placement queries paginate and retry a different legal cell",()=>
        {
            using var h=new BotHost(module,pageSize:1); h.Base(); h.Props[P.BuildingReady]=1; h.Props[P.BuildingType]=h.Types[2];
            h.Tick(15); long first=h.OrdersOf(C.Place)[0].Target;
            h.Refused(owner:OtherHouse); h.Tick(30).Tick(45).Tick(60); Check.Equal(first,h.OrdersOf(C.Place)[1].Target);
            h.Refused(); h.Tick(75).Tick(90).Tick(105); Check.True(first!=h.OrdersOf(C.Place)[2].Target);
            Check.True(h.Queries.Any(q=>q.Scope==2&&q.After!=0));
        });
        Test("synchronous placement refusal and no-placeable-cell handling",()=>
        {
            using var h=new BotHost(module); h.Base(); h.Props[P.BuildingReady]=1; h.Props[P.BuildingType]=h.Types[2];
            h.RefuseOrder=e=>e.Command==C.Place; h.Tick(15).Tick(30).Tick(45).Tick(60);
            Check.True(h.OrdersOf(C.Place)[0].Target!=h.OrdersOf(C.Place)[1].Target);
            h.Places.Clear(); int before=h.OrdersOf(C.Place).Count; h.Tick(75).Tick(90).Tick(105);
            Check.Equal(before,h.OrdersOf(C.Place).Count);
        });
        Test("training prioritizes miners and keeps a construction reserve",()=>
        {
            using var h=new BotHost(module); h.Base(); h.Props[P.Money]=1500; h.Phase(1);
            Check.Sequence(new[]{h.Types[8]},h.OrdersOf(C.Queue).Select(o=>o.Value));
            using var reserve=new BotHost(module); reserve.Base(); reserve.Add(8,o=>o.Mission=10);
            reserve.Props[P.Money]=500; reserve.Phase(1); Check.Equal(0,reserve.OrdersOf(C.Queue).Count);
        });
        Test("completed products are released even without money; queue caps hold",()=>
        {
            using var h=new BotHost(module); h.Base(); h.Add(8,o=>o.Mission=10); h.Props[P.Money]=0;
            h.Props[P.InfantryReady]=1; h.Props[P.VehicleReady]=1;
            h.Props[P.InfantryQueued]=2; h.Props[P.VehicleQueued]=2; h.Phase(1);
            Check.Sequence(new[]{3L,2L},h.OrdersOf(C.Take).Select(o=>o.Value)); Check.Equal(0,h.OrdersOf(C.Queue).Count);
        });
        Test("only idle miners are ordered to revealed ore",()=>
        {
            using var h=new BotHost(module); h.Base(); var idle=h.Add(8); h.Add(8,o=>o.Mission=10); h.Phase(1);
            Check.Sequence(new[]{idle.Ref},h.OrdersOf(C.Harvest)[0].Units);
            using var noOre=new BotHost(module); noOre.Base(); noOre.Add(8); noOre.Ore.Clear(); noOre.Phase(1);
            Check.Equal(0,noOre.OrdersOf(C.Harvest).Count);
        });
        Test("combat uses visible enemies, not allies, neutrals or hidden enemies",()=>
        {
            using var h=new BotHost(module,pageSize:2); h.Base().Army();
            h.Add(1,o=>{o.Owner=OtherHouse;o.Relation=1;o.Cell=Cell(31,31);});
            h.Add(1,o=>{o.Owner=OtherHouse;o.Relation=3;o.Cell=Cell(32,32);});
            h.Add(1,o=>{o.Owner=OtherHouse;o.Relation=2;o.Visible=0;o.Cell=Cell(33,33);});
            h.Add(7,o=>{o.Owner=OtherHouse;o.Relation=2;o.Cell=Cell(34,34);});
            h.Add(1,o=>{o.Owner=OtherHouse;o.Relation=2;o.Cell=Cell(90,90);});
            h.Add(1,o=>{o.Owner=OtherHouse;o.Relation=2;o.Cell=Cell(70,70);});
            h.Add(1,o=>{o.Owner=OtherHouse;o.Relation=2;o.Cell=Cell(80,80);});
            h.Phase(2); var attack=h.OrdersOf(C.AttackMove)[0];
            Check.Equal(Cell(70,70),attack.Target); Check.Equal(6,attack.Units.Length);
            h.Tick(60).Tick(75).Tick(90); Check.Equal(1,h.OrdersOf(C.AttackMove).Count);
        });
        Test("scouts keep their target until arrival, then choose the next start",()=>
        {
            using var h=new BotHost(module); h.Base().Army(); h.Phase(2);
            Check.Equal(Cell(90,90),h.OrdersOf(C.AttackMove)[0].Target);
            h.Tick(465).Tick(480).Tick(495); Check.Equal(Cell(90,90),h.OrdersOf(C.AttackMove)[1].Target);
            h.Objects.First(o=>o.Type==h.Types[6]).Cell=Cell(90,90);
            h.Tick(915).Tick(930).Tick(945); Check.Equal(Cell(110,40),h.OrdersOf(C.AttackMove)[2].Target);
        });
        Test("unreachable scouts time out",()=>
        {
            using var h=new BotHost(module); h.Base().Army(); h.Phase(2); h.Tick(3030).Tick(3045).Tick(3060);
            Check.Equal(Cell(110,40),h.OrdersOf(C.AttackMove)[1].Target);
        });
        Test("small armies / missing waypoints / rejected queries never attack",()=>
        {
            using var small=new BotHost(module); small.Base().Army(2,1); small.Phase(2); Check.Equal(0,small.OrdersOf(C.AttackMove).Count);
            using var noStart=new BotHost(module); noStart.Base().Army(); noStart.Starts.Clear(); noStart.Phase(2); Check.Equal(0,noStart.OrdersOf(C.AttackMove).Count);
            using var fail=new BotHost(module); fail.Base().Army(); fail.FailFind=q=>q.Owner==0; fail.Phase(2); Check.Equal(0,fail.OrdersOf(C.AttackMove).Count);
        });
        Test("bounded army pagination and rejected attacks",()=>
        {
            using var h=new BotHost(module,pageSize:7); h.Base().Army(50,50); h.RefuseOrder=e=>e.Command==C.AttackMove;
            h.Phase(2); Check.Equal(48,h.OrdersOf(C.AttackMove)[0].Units.Length);
            h.Tick(60).Tick(75).Tick(90); Check.Equal(2,h.OrdersOf(C.AttackMove).Count);
        });
        foreach(int side in new[]{0,1}) Test($"{(side==0?"Soviet":"Allied")} full mocked match progression",()=>
        {
            using var h=new BotHost(module,side:side,automatic:true,rejectFirstPlacement:true,pageSize:3);
            h.Props[P.Money]=100000; h.Add(0);
            for(int frame=15;frame<=1800;frame+=15) h.Tick(frame);
            var built=h.OrdersOf(C.Place).Select(o=>o.Value).ToHashSet();
            for(int slot=2;slot<=5;slot++) Check.True(built.Contains(h.Types[slot]),$"missing building {slot}");
            Check.True(h.OrdersOf(C.Deploy).Count>0); Check.True(h.RejectedPlacement);
            Check.True(h.OrdersOf(C.Harvest).Count>0); Check.True(h.OrdersOf(C.Take).Count>0);
            Check.True(h.OrdersOf(C.Queue).Any(o=>o.Value==h.Types[6]));
            Check.True(h.OrdersOf(C.Queue).Any(o=>o.Value==h.Types[7]));
            Check.True(h.OrdersOf(C.AttackMove).Count>0,"never formed an army");
            h.CheckMemoryLimit();
        });
        Check.Equal(21,passed,"bot scenario count"); Console.WriteLine($"{passed} bot scenarios passed");
    }
}

}
