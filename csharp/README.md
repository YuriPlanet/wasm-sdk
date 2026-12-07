# VERA20K C# SDK

C# modules compile ahead of time with NetWasm.Sdk 0.16.1. A Mod solution contains a simulation project and a client project. Building the solution writes both `build/rules.wasm` and `build/ui.wasm`.

## Requirements

- .NET SDK 10 or newer, with the .NET 10 runtime available for the file-based build tools.
- Access to NuGet for NetWasm.Sdk and its runtime packages.
- Binaryen 132. The first build downloads it into the local application-data cache and verifies its release checksum. Set `VERA_WASM_OPT` or the MSBuild property `VeraWasmOpt` to use an existing compatible `wasm-opt` executable.

## Create a Mod

Install the template from NuGet.org once the packages are available.

```powershell
dotnet new install Vera20k.Templates@0.1.0-preview.4
dotnet new vera-mod -o MyMod
dotnet build MyMod/Mod.slnx -c Release
```

The generated `Mod.slnx` builds `Rules/Rules.csproj` and `Ui/Ui.csproj`. Both reference the compatible `Vera20k.Sdk` version pinned in `Vera20k.Mod.props`, independently of the template version, so no SDK checkout is needed. Copy the resulting `build/rules.wasm` and `build/ui.wasm` into the Mod directory alongside its `mod.ini`.

You can open `Mod.slnx` in Visual Studio 2026 to edit the projects with IntelliSense. Use `dotnet build` as shown above to generate the Wasm modules, then load them in VERA20K.

See the [C# example catalog](../examples/csharp) for all 24 Mods. To build a checked-in example, run from the repository root.

```powershell
dotnet build examples/csharp/minimal-rules/Mod.slnx -c Release
dotnet build examples/csharp/ui-ping/Mod.slnx -c Release
```

## Lifecycle

Inherit from `RulesModule` in the simulation project and override the hooks the module uses.

```csharp
using Vera20k;

public sealed class Mod : RulesModule
{
    public override void OnScenarioStart() => Sim.Log("C# scenario started");

    public override void OnFrame()
    {
        if (Sim.Frame() % 15 == 0)
            Sim.AddMoney(Refs.House(0), 100);
    }
}
```

Inherit from `ClientModule` in the client project.

```csharp
using Vera20k;

public sealed class Mod : ClientModule
{
    public override void OnStart() => Client.SetStatus("C# mod ready");
}
```

The build generates the entry point and Wasm exports. It creates one module instance on initialization. The default class name is `Mod`. Set `<VeraModuleType>MyNamespace.MyMod</VeraModuleType>` in a project to choose another public class with an accessible parameterless constructor.

| Base class | Hooks |
| --- | --- |
| `RulesModule` | `OnInit()`, `OnScenarioStart()`, `OnRules()`, `OnFrame()`, `OnEvents(ReadOnlySpan<EventRecord> events)`, `OnDecide(Span<DecideRecord> decisions)`, `OnMessage(long from, ReadOnlySpan<byte> data)` |
| `ClientModule` | `OnInit()`, `OnStart()`, `OnRender(float elapsed, float interpolation)`, `OnEvents(ReadOnlySpan<ClientEventRecord> events)` |

The SDK converts the engine delivery buffers into spans. The simulation base class routes event and decision records through `Dispatch`. Overrides can call the base implementation to retain registered-handler dispatch. Records and payload spans are valid during their callback. Use `ToArray()` to copy bytes that must survive the callback.

`ClientEventRecord.Payload` exposes event bytes, and `TryGetSimulationEvent(out EventRecord record)` decodes a forwarded simulation event. `Decision.Data(ref record)` exposes the writable decision buffer, `Decision.PreviousData(in record)` exposes its previous contents, and `Decision.Write(ref record, offset, bytes)` performs a bounds-checked copy. Update decision records by reference, then use `Decision.Set` or `Decision.Allow` to mark the answer handled.

Message callbacks receive `ReadOnlySpan<byte>`. `Client.SendMessage`, `Sim.SendNotify`, `Client.SetBytes` and `Client.StorageWrite` accept byte arrays and byte spans.

Use `Decision.TryReadPrevious<T>(in record, offset, out value)` and `Decision.Write<T>(ref record, offset, in value)` for unmanaged result structures such as `ProjectileSpec`. Offsets are measured in bytes. Both helpers check the complete structure fits before reading or writing.

`Sim.Action` and `Client.Action` have overloads taking `parameters` and `text`. `Client.Action` also accepts optional `extra` bytes. The SDK encodes the text as UTF-8 and pins the buffers during the host call. `Trigger.Do` also accepts a `text` argument and keeps the encoded text available while creating the trigger.

Register handlers in `OnInit` so dispatch keys are stable across saves and reloads.

```csharp
public override void OnInit()
{
    Dispatch.NamedAction("Hello", record => Sim.Log("Hello from C#"));
}
```

## Declarations

Both projects use the solution's `vera.json`. The build writes actions, variables and notification declarations into the simulation module.

```json
{
  "actions": ["Hello"],
  "vars": [
    { "name": "FrameCount", "scope": "global", "visibility": "public", "initial": 0 }
  ],
  "notify": ["Pong"]
}
```

Variable scopes are `global`, `house` and `object`. Visibility is `private`, `allies`, `insight` or `public`. Initial values accept signed 64-bit JSON numbers or decimal strings. Declaration names use ASCII and follow the engine's case-insensitive lookup rules.

Access a declared variable with `new Variable("FrameCount")`. Use `Variable.Local(5)` or `Variable.Global(5)` for stock INI variables. `Set(value, scope)` takes the value first. The scope defaults to zero for global variables and accepts a house or object reference for scoped variables. A read or write of an unresolved variable name reports `Status.NotFound`; a read also returns zero.

A `new Notification("Pong")` resolves the declared name and sends payloads with `Send(house, bytes)`. The UI can match an incoming notification with `new NotifyName("Pong").Is(record)`. See the [UI ping example](../examples/csharp/ui-ping).

## API

- `Sim` exposes simulation reads, property writes, actions, queries, variables, rules INI access, triggers, orders and notifications.
- `Client` exposes local reads, UI nodes and properties, camera actions, orders, messages, status templates and local storage.
- `Refs` constructs house, type, cell and waypoint references, and provides global and client references. References use `long`.
- `Query` builds object, house, cell, type, modifier and superweapon queries. Use `Page` with a reusable result array and `Where` or `WhereVariable` for filters. The SDK serializes query descriptors internally.
- `Trigger` and `TriggerEvent` encode trigger events, filters, actions and decision handlers. Event filter subjects use `FilterSubject`. Action targets use `Target`.
- `Dispatch` registers event and decision handlers. `Decision` writes scalar answers and exposes typed views such as a projectile plan entry, mission outcome or movement step.
- `ActionParams`, `EventRecord`, `DecideRecord` and `ClientEventRecord` follow the engine's packed ABI layouts.

Host calls return `Status` or expose their status through `Sim.LastStatus` / `Client.LastStatus`. Name lookup failure returns `-1`. Read methods that return a scalar default require checking the status to distinguish a missing value.

## Stock rules names

Use `UnitNames`, `BuildingNames`, `WeaponNames`, `WarheadNames`, `ProjectileNames`, `SuperWeaponNames`, `AnimationNames`, `VoxelAnimationNames`, `ParticleSystemNames` and `CountryNames` for common stock rules identifiers. Use `RulesSections` and `RulesKeys` to read or write stock INI values. IntelliSense lists the available names.

```csharp
long rhino = Rules.TechnoType(UnitNames.RhinoTank);
long warFactory = Rules.TechnoType(BuildingNames.SovietWarFactory);
long cannon = Rules.Weapon(WeaponNames.Cannon120Mm);
string strength = Rules.Get(UnitNames.RhinoTank, RulesKeys.Strength);

// Query distances are in leptons, not cells.
Query nearby = Query.Objects().OfType(rhino).Near(Cell.At(10, 10), 4 * Cell.LeptonsPerCell);
```

These are string constants, not runtime IDs or translated display names. The SDK still looks them up in the active rules, so a mod can override or omit a stock entry. Pass a string such as `Rules.TechnoType("MY_TANK")` for a custom type or a stock name that is not in the catalog.

## Build tooling

The tooling runs as a file-based C# application.

```powershell
dotnet run --file csharp/tools/vera.cs -- setup
dotnet run --file csharp/tools/vera.cs -- generate
```

`setup` prepares Binaryen. `generate` refreshes the enum/property tables and host-import declarations from the Rust SDK and `tools/abi.json`. Normal Mod builds generate lifecycle exports, reserve the delivery buffer, adapt the NetWasm runtime imports, validate the final Wasm and append the engine metadata sections.

## Runtime constraints

The engine accepts scalar Wasm and caps linear memory at 16 MiB. The build disables managed loop vectorization, copies CoreLib into each project's intermediate directory to disable its SIMD fast paths, and lowers fixed-size vector initialization and copies to scalar memory operations. Remaining unsupported instructions fail final validation.

The finalizer strips exception handling to match the engine's accepted Wasm features. Managed exceptions terminate the current call. Catch/finally-based recovery from a thrown exception is unsupported. File, network, clock, threading and unsupported runtime-service imports trap. Modules must use the engine APIs for game state and deterministic simulation randomness.

The examples use SDK wrappers for actions, queries, INI registries, triggers, decision result views, orders, UI nodes, messages and notifications. Raw pointers and host imports stay in the SDK.
