# VERA20K C# SDK

C# modules compile ahead of time with NetWasm.Sdk 0.18.0. The Mod template creates simulation, client and shared-library projects. Building the solution writes both `build/rules.wasm` and `build/ui.wasm`.

## Requirements

- .NET SDK 10 or newer, with the .NET 10 runtime available for the file-based build tools. SDK and module projects explicitly use C# 14.
- Access to NuGet for NetWasm.Sdk and its runtime packages.
- Binaryen 132. The first build downloads it into the local application-data cache and verifies its release checksum. Set `VERA_WASM_OPT` or the MSBuild property `VeraWasmOpt` to use an existing compatible `wasm-opt` executable.

The repository's `global.json` pins NetWasm.Sdk for the SDK, examples and test
fixtures. It intentionally has no `sdk` section, so it does not restrict which
.NET SDK is selected. To upgrade NetWasm, change `msbuild-sdks.NetWasm.Sdk` in
that file. The template package ships the same file into each generated Mod or
Bot root; its CLI SDK imports and Visual Studio guest-reference packages use
that project's pin. Keep `global.json` with the generated projects when copying
them or building outside this repository.

## Create a Mod

Install the template from NuGet.org once the packages are available.

```powershell
dotnet new install Vera20k.Templates
dotnet new vera-mod -o MyMod
dotnet build MyMod/Mod.slnx -c Release
```

The generated `Mod.slnx` builds `Rules/Rules.csproj`, `Ui/Ui.csproj` and `Shared/Shared.csproj`. Rules and UI both reference Shared and the compatible `Vera20k.Sdk` version pinned in `Vera20k.Mod.props`, independently of the template version, so no SDK checkout is needed. Copy the resulting `build/rules.wasm` and `build/ui.wasm` into the Mod directory alongside its `mod.ini`.

Use Shared for message types, payload encoding/decoding, common names and pure helpers. The template's `Shared.ModNames` defines the display name, action name and variable name used by Rules and UI; keep declaration names in sync with `vera.json`. Shared is a NetWasm class library without a module entry point or a dependency on `Vera20k.Sdk`. Its code is compiled into each consuming Wasm module; static fields and other runtime state remain separate between Rules and UI. Keep simulation operations in Rules and client operations in UI, and exchange runtime data through the SDK's messages, notifications and visible variables.

You can open `Mod.slnx` in Visual Studio 2026 to edit the projects with IntelliSense. Use `dotnet build` as shown above to generate the Wasm modules, then load them in VERA20K.

See the [C# example catalog](../examples/csharp) for the Mod and bot examples. To build a checked-in example, run from the repository root.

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
            Actions.AddMoney(Refs.House(0), 100);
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
| `BotModule` | `OnInit()`, `OnScenarioStart()`, `OnFrame()`, `OnEvents(ReadOnlySpan<EventRecord> events)`, `OnDecide(Span<DecideRecord> decisions)`, `OnMessage(long from, ReadOnlySpan<byte> data)` |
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

Match the variable type to the scope in `vera.json`. For scoped writes, pass the house or object before the value.

| Scope | Declaration | Write |
| --- | --- | --- |
| Global | `var frames = new GlobalVar("FrameCount");` | `frames.Set(value)` |
| House | `var score = new HouseVar("Score");` | `score.Set(house, value)` |
| Object | `var hits = new ObjectVar("Hits");` | `hits.Set(target, value)` |

Use `Var.Local(5)` or `Var.Global(5)` for stock INI variables. Both use `Set(value)`.
Code that accepts a `Var` can call `Write(scope, value)` with zero for global scope.
Reading or writing an unresolved name reports `Status.NotFound`, and the read returns zero.

A `new Notification("Pong")` resolves the declared name and sends payloads with `Send(house, bytes)`. The UI can match an incoming notification with `new NotifyName("Pong").Is(record)`. See the [UI ping example](../examples/csharp/ui-ping).

## API

- `Sim` exposes simulation reads, property writes, raw actions, queries, variables, rules INI access, triggers, orders and notifications.
- `Actions` runs typed simulation actions. Pass a `TriggerAction` to `Trigger.Immediate` to run an action when the trigger fires.
- `Client` exposes local reads, visible rules INI values, UI nodes and properties, camera actions, orders, messages, status templates and local storage.
- `Refs` constructs house, type, cell and waypoint references, and provides global and client references. References use `long`.
- `Query` builds object, house, cell, type, modifier, projectile and superweapon queries. Use `Page` with a reusable result array and `Where` or `WhereVariable` for filters, or `SearchFirst` to retain a query and cursor across callbacks. The SDK serializes query descriptors internally.
- `Trigger` and `TriggerEvent` encode trigger events, filters, actions and decision handlers. Event filter subjects use `FilterSubject`. Action targets use `Target`.
- `Dispatch` registers event and decision handlers. `Decision` writes scalar answers and exposes typed views such as a projectile plan entry, mission outcome or movement step.
- `ActionParams`, `EventRecord`, `DecideRecord` and `ClientEventRecord` follow the engine's packed ABI layouts.

Host calls return `Status` or expose their status through `Sim.LastStatus` / `Client.LastStatus`. Both `Sim.Lookup` and `Client.Lookup` return `-1` on failure. Read methods that return a scalar default require checking the status to distinguish a missing value.

### Simulation and trigger actions

Pass the target first, then the amount. Both damage helpers take a warhead reference from `Rules.Warhead(name)` or `Refs.Type(NameKind.Warhead, id)`.
Check for `Refs.None` when resolving a warhead by name. Passing a failed lookup to either damage helper selects ID zero, which can be a valid warhead.

| Run now | Run when the trigger fires |
| --- | --- |
| `Actions.Damage(unit, amount, warhead)` | `TriggerAction.DealDamage(Target.Subject, amount, warhead)` |
| `Actions.Heal(unit, amount)` | `TriggerAction.Heal(Target.Subject, amount)` |
| `Actions.AddMoney(house, amount)` | `TriggerAction.AddMoneyTo(house, amount)` |

`Actions.Damage` accepts an optional fourth argument for the source. Pass `Refs.None` as the house in `AddMoneyTo` to use the event's house.

### Migrating deprecated APIs

The following APIs still accept their original arguments and now produce compiler warning `CS0618`. They will be removed in a future release.

| Deprecated call | Replacement |
| --- | --- |
| `Sim.AddMoney(house, amount)` | `Actions.AddMoney(house, amount)` |
| `Sim.Heal(target, amount)` | `Actions.Heal(target, amount)` |
| `Sim.Damage(target, id, amount)` | `Actions.Damage(target, amount, Refs.Type(NameKind.Warhead, id))` |
| `TriggerAction.Damage(target, warhead, amount)` | `TriggerAction.DealDamage(target, amount, warhead)` |
| `TriggerAction.AddMoney(amount, house)` | `TriggerAction.AddMoneyTo(house, amount)` |
| `TriggerAction.AddMoney(amount)` | `TriggerAction.AddMoneyTo(Refs.None, amount)` |
| `Order.Attack(target, units)` | `Order.AttackCopy(units, target)` |
| `new Variable(name)` | Choose `GlobalVar`, `HouseVar` or `ObjectVar` by scope. Change scoped writes from `Set(value, scope)` to `Set(scope, value)`. |
| `Variable.Local(n)`, `Variable.Global(n)` | `Var.Local(n)`, `Var.Global(n)` |
| `new Variable(stockId)` | `new GlobalVar("", stockId)` for a stock variable |

### Reading rules from UI

Use `Client.RulesGet(section, key)` in `ClientModule.OnStart` or later to read
the raw value from the match's merged rules. The host applies visibility checks
even when a map overrides the value. Read `Client.LastStatus` immediately after
the call to distinguish an empty value from an unavailable one.

```csharp
public override void OnStart()
{
    string label = Client.RulesGet("General", "Message.SilosNeeded");
    if (Client.LastStatus == Status.Ok)
        Client.Log("Silo warning label: " + label);
}
```

| Status | Meaning |
| --- | --- |
| `Ok` | The key exists. Its value may be empty. Long UTF-8 values are retried with a larger buffer. |
| `NotFound` | The section or key is absent. |
| `Refused` | The host hides this data, including scenario objects, scripts, AI plans and embedded packs. |
| `Unsupported` | The call ran during `OnInit` or the host has no merged rules available. |

Failed reads return `""`. Simulation code continues to use `Rules.Get` or
`Sim.RulesGet`. A module importing `client_rules_get` requires a host with
RFC 0001 API 0.6.6 or newer. An older host can reject the module at load time.

### Remaining operations

`Sim.BudgetLeft()` and `Client.BudgetLeft()` require RFC 0001 API 0.6.3 or
newer. They return the remaining operation count after charging for the call,
capped at `int.MaxValue`, and leave `LastStatus` unchanged. The simulation
reports the current call's budget. Client `OnInit` and `OnStart` have one-time
budgets. Client `OnEvents` and `OnRender` share a frame budget, so leave
enough operations for rendering when processing events.

### Queries across frames

An empty page with `Next != 0` is incomplete: the host charges scanned candidates
before filtering them. Continue with that cursor in a later callback. Only
`Next == 0` ends a search without a match. Several pages or expensive searches in
one callback can exhaust the host's budget and trap; `LastStatus` cannot recover
from a budget trap.

`Query.SearchFirst()` creates a simulation `QuerySearch`.
`Client.SearchFirst(query)` creates a `ClientQuerySearch`. Each snapshots the
query descriptor and filters, so later changes to the original builder do not
change its cursor. Each `Advance()` makes at most one host call. Call it once
per simulation frame or client render callback and budget other work separately.
The world can change between pages; this is a query snapshot, not a game snapshot.

```csharp
private QuerySearch? search;

public override void OnScenarioStart()
{
    search = Query.Objects().OwnedBy(Globals.SeatHouse())
        .Where(Prop.OnMap, Op.Eq, 1).SearchFirst();
}

public override void OnFrame()
{
    if (search == null || search.State != SearchState.Pending) return;
    SearchState state = search.Advance();
    if (state == SearchState.Found) Sim.Log("Found an object"); // search.Result
    else if (state == SearchState.Failed) Sim.Log("Search failed"); // search.LastStatus
    // Pending: continue next frame. NotFound: the search ended without a match.
}
```

The same pattern applies in `ClientModule.OnRender` with `ClientQuerySearch`.
Found, NotFound and Failed are terminal: further `Advance()` calls preserve the
result/status and do not call the host. Create a new search to retry or refresh.
Existing `Page` / `FindPage` APIs remain available for collecting multiple matches.

**Compatibility change:** `Query.First()` and `Client.FindFirst()` now scan only
one page. A zero result with `Status.Ok` means that page ended the search without
a match. An empty page with a continuation returns zero and `Status.Refused`, so
it cannot silently become a false "not found" answer when callers check status.
A host refusal also returns `Refused`. Use `SearchFirst` for complete searches.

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

`setup` prepares Binaryen. `generate` refreshes enum/property tables,
host-import declarations and `tools/abi.json` using the bundled Rust SDK as a
read-only baseline. Engine additions (bridge properties, Planning Mode commands,
picture animation, OnMap, bot seat, and public ABI enums
missing from the Rust baseline) are declared directly in the existing C# generator; it
checks for conflicts if the Rust baseline later catches up. Do not hand-edit
`Generated/` files or modify the Rust SDK to update C#. No engine checkout,
separate sync tool or JSON snapshot is needed for code generation.
`tools/abi.json` uses `module/name` keys so that the two `log` imports remain distinct.
See [runtime tests](tests/README.md) for the optional engine comparison and module checks.

Normal Mod builds generate lifecycle exports, reserve the delivery buffer, adapt the NetWasm runtime imports, validate the final Wasm and append the engine metadata sections.

## Engine API coverage

The SDK names 489 property IDs through `HouseCiviliansEvacuated` (488) and 31
command IDs through `PlanCommit` (30). The engine implements 30 commands and
reserves `EjectBunker` (15). Availability depends on module and seat.
Check `Sim.HasKind`, `Sim.LastStatus` or `Client.LastStatus` before relying
on optional features. The [extended fixtures](tests/fixtures/ExtendedApi) show
the wire formats exercised by the tests.

### Projectiles, routines and targeting

`Query.Projectiles()` searches the simulation. Supply a projectile type reference
to `OfType` and a house reference to `OwnedBy`. For creation, the spec contains
numeric IDs. Validate lookup results before extracting an ID from a reference.

```csharp
// During a simulation callback, with a valid origin, target and projectile type.
var spec = new ProjectileSpec {
    ProjectileType = Types.Id(projectileType),
    Weapon = -1, Target = target
};
long shot = Actions.CreateProjectile(origin, spec, speed: 32, source: shooter);
if (Sim.LastStatus == Status.Ok && shot != Refs.None)
    Sim.Set(shot, Prop.Data0, 123);
```

With weapon ID −1, supply positive speed in leptons per frame. Such shots cause
no weapon damage. A weapon ID allows speed zero to use the weapon's speed.
`Actions.CreateProjectile` holds the 48-byte spec through the synchronous call.
Use `Actions.DetonateProjectile` or `Actions.RemoveProjectile` for existing shots.
Creation is a direct action and cannot be embedded in a trigger definition.

`Actions.AttachRoutine(unit, RoutineKind.Kite, radiusCells: 8)` installs a
routine. Use `DetachRoutine(unit)` or supply a specific kind. Zero selects
defaults. Health floor uses per mille (1–1000, or −1 to disable), standoff and
radius allow 1–64 cells, and hold duration allows 1–600 frames. For
`SpyApproach`, pass the building as `target`. Use `Techno.SetTurretFacing` for
a turn and `Sim.Modify` with `Prop.TurretIdleFacing` or `Prop.TurretTurnLimit`
for persistent overrides. The decision form of `EventKind.TargetChanged` accepts
a target reference through `Decision.Set`.

`Decision.SetPath` accepts 1–16 triples. `Trigger.Create` returns zero with
`Status.Refused` for definitions outside the 1–16 event, 0–32 action, 16 clauses
per event and 1024 UTF-8 bytes per action limits. Include at least one action
or a decision handler.

### Client drag events and image sizing

Call `Node.SetDraggable(node, true)` on a module-placed node. In `OnEvents`,
`record.TryGetDragPosition(out int x, out int y)` returns screen coordinates
for `ClientEvent.DragStarted` and `DragMoved`. At `DragEnded`, check
`record.DragReleased` to distinguish release from cancellation. Use
`Node.SetArtFit(node, ArtFit.Stretch)` on images or buttons. `Own` keeps
native size and `Cut` clips the right and bottom edges. `record.Sender` exposes
`ClientSource` separately from modifier `Source`. Only notifications carry
a sender. Player-installed UI modules still use `VeraWorld=ui`.

### Seats, factories and orders

Simulation modules can inspect `House.BotStatus`, `BotSeat`, `BotFile`,
`BotDigest` and `BotFrameOps` where the host allows it. A host-selected standard
player seat can read production, combat, map and superweapon observations.
The new IDs 303–488 are provisional. `Techno.ActiveWeapon` (318) and
`Techno.OccupiedReach` (319) also work in ordinary simulation modules. Use
`Client.ActiveWeapon` and `Client.OccupiedReach` for your own objects in UI code.
IDs 333, 334, 357, 367, 390, 474 and 475 are reserved and return `Unsupported`.

On older engines check `Sim.HasKind(Table.Property, (int)prop)` before using a
new property in a query. Check `Sim.LastStatus` immediately after reading.
A zero result can mean that a subject was hidden, absent or unavailable.
See [the seat helpers](Vera20k.Sdk/StandardReads.cs) for the complete list.

| Subject | Example | Result |
| --- | --- | --- |
| Match | `Globals.IsCampaign()` | Solo or cooperative campaign |
| House | `House.Outcome(house)` | 0 pending, 1 victory, 2 defeat |
| Type | `Types.CurrentProducer(type)` | Producer object reference or zero |
| Object | `Techno.IncomingShotHoming(unit)` | -1 absent, 0 unguided, 1 homing |
| Cell | `Cell.OreStock(cell)` | Visible resource stage plus one |
| Projectile | `Projectile.ImpactCell(shot)` | Impact cell subject to visibility |
| Superweapon | `SuperWeapon.OwnSuperEta(weapon)` | -1 unavailable, 0 ready, positive frames left |

Pair queries use an own actor as the viewpoint. Construction queries take a
building type reference, and superweapon targeting queries take a superweapon
type reference. Each query has one shared viewpoint and one type. Use a fresh
query for each pair of inputs.

```csharp
var targets = Query.Objects().CanFireAtBy(unit);
var sites = Query.Cells().Near(origin, 6 * Cell.LeptonsPerCell).KnownPlaceable(buildingType);
var deploy = Query.Cells().DeploySiteAdmits(unit, buildingType);
var factories = Query.Cells().EligibleFactory(productType);
var weapons = Query.SuperWeapons().OfType(superWeaponType).OwnChronoEligible(unit);
var cells = Query.Cells().SuperTargetAdmits(superWeaponType);
var affected = Query.Objects().SuperAffected(superWeaponType);
```

These builders do not execute a search until you call a search method such as
`Page` or `SearchFirst`. A placement preview can still be refused at execution.
`EligibleFactory` returns factory anchor cells. Pass an instance reference from
`Query.SuperWeapons()` to `SuperWeapon.OwnSuperEta`. Effective stat multipliers
are 16.16 fixed-point values, with `Refs.FixedOne` representing 1.0.

With a superweapon type, a cell query accepts only `SuperTargetAdmits`. Object
queries accept only `SuperAffected`, `SuperCaptureEligible` and `Owner` clauses.
The SDK refuses incompatible combinations before calling the engine, which
would otherwise stop the module. These targeting queries require a standard seat.

`new Factory(houseOrBuilding, FactoryKind.Vehicle)` exposes queue fields
including `Exists`, `Generation`, `BalanceOwed`, `Suspended` and `OnHold`.
`Waiting` counts demands specific to a building. `Factory.Native(building)`
reads its own production queue. `ProductEntity` returns the held product serial
on either kind of factory. `QueuedCost` excludes the active product and requires
a factory category. `RunningProduct` only applies to a house's shared infantry
or vehicle factory. Check the status after each read, especially
when the factory may be absent. `House.PerFactoryQueues` and
`House.UsesPerFactoryQueues` distinguish rules configuration and active policy.

`Order.Attack(units, target)` borrows the unit list until the order is encoded.
Use `Order.AttackCopy(units, target)` to reuse the buffer immediately or to pass
an inline list such as `Order.AttackCopy([unit1, unit2], target)`.
The deprecated `Order.Attack(target, units)` still copies. In C# 14, passing a
`long[]` with both arguments named also selects this copying overload.
Use `Order.Attack(units: ids.AsMemory(), target: target)` to borrow explicitly.

Order constructors include `Harvest`, `Enter`, `CaptureBuilding`, `PlantC4`,
`ForceAttackCell`, `Scatter`, `ToggleRepair`, `TogglePrimaryFactory`,
`ToggleInfantryDeploy`, `UndeployBuilding`, `UnloadPassengers`,
`SellWallAtCell` and `SuspendProduction`. `OrderSucceeded` covers successful
commands without actor subjects. Actor commands still use `Commanded`.
Stock action helpers include `DamageBridgeAt`, `FlashTeam` and
`SuperWeaponSetRecharge`. The engine requires Ares for `FirestormOn`,
`FirestormOff`, `SetEvaVoice` and `SetGroup`.

For standard seats, probe events using `Sim.HasKind(Table.EventKind, (int)kind)`
and register with `Trigger.On(kind).Enqueue(handlerKey).Create()`. The provisional
events use the existing `EventRecord` layout. Register these globally for your
seat. The engine does not support binding them to objects or forwarding them to UI.

| Event | What to count |
| --- | --- |
| `OrderDispatched` | Use `record.TryGetOrderDispatch(out var receipt)` for the submit frame, ordinal, dispatch state, requested/applied/refused counts and optional product serial. Check effect events for the outcome. |
| `FactoryProductAbandoned` | A discarded product. Use `ProductionCancelled` for the credited refund. |
| `Sold`, `SaleRefund` | Two views of one sale. Count the refund in `Value` once. |
| `RepairToggled` | New and previous switch values in `Value` and `Value2` |
| `GrinderRefund` | Actual credit in `Value`. `Techno.GrinderRefund` is an estimate. |
| `SuicideDetonated`, `BombExploded`, `C4Planted`, `C4Exploded`, `EngineerRepaired` | Actor in `Subject`, observable target in `Other` |

For a rules decision, `Decision.NewMissionStep` now initializes `Mission` to
`MissionStepResult.NoMission` (-1). Set `(int)Mission.Sleep` explicitly if
you want the previous zero value. Use `Decision.MissionOutcome` to inspect
or preserve the current result.

### Specialized module builds

| VeraWorld | Base class | Output | Allowed imports | Maximum |
| --- | --- | --- | --- | --- |
| copilot | CopilotModule | copilot.wasm | sim and copilot | 32 MiB |
| decoder | DecoderModule | decoder.wasm | decoder | 64 MiB |
| net | NetModule | net.wasm | net and optional WASI `fd_write` | 128 MiB |

Set `<VeraWorld>copilot</VeraWorld>` in a NetWasm project using this SDK.
This builds a simulation guest for a standard player seat. It uses the bot
lifecycle, omits `on_rules` and disallows variable declarations. Ordinary
bots cannot import `vera:copilot@1.0`. This API is provisional. The host must
select the seat policy and supply the relevant permissions and worker mode.

`Copilot.SnapshotCapture` and `Copilot.Intents` accept a reusable byte span
and return a length. Retry with enough space after a short-buffer refusal.
After success, pass only the returned slice to `SeatSnapshot` or
`CopilotIntents`, check `IsValid` before reading and finish reading before
reusing the buffer. Snapshot values have individual statuses. `OrderAt`
reports admission for a current-frame ordinal. In worker mode, a positive
`AsyncSubmit` result is a ticket, negative values are `AsyncSubmission` codes.
Read `AsyncReceipt` and acknowledge terminal receipts. Check `Sim.LastStatus`
for every operation.

For a launcher content decoder, set `<VeraWorld>decoder</VeraWorld>` and
use an empty `{}` in `vera.json`. Implement `OnOpen`, `OnDecryptBlock` and
`Close` on `DecoderModule`. The SDK owns the inter-call buffer and generates
the four required exports. Input and output spans are callback-local. Return
a nonnegative handle or written length on success, a negative error otherwise.
`Decoder.SessionBlob` returns the full length even after a partial copy.
`Decoder.Log` refuses lines over 4096 UTF-8 bytes. Content format and decoding
logic belong to the module. The SDK supplies no keys or cryptographic algorithm.

### Network transport

For a separate LAN transport worker, set `<VeraWorld>net</VeraWorld>` and
derive your entry point from `NetModule`. Build the project as usual and put
`build/net.wasm` next to `mod.ini`. The loader accepts files up to 64 MiB.
The separate 128 MiB limit applies to linear memory. The transport ignores the simulation
declarations in `vera.json`. Add this section to the mod definition.

```ini
[NetTransport]
Module=net.wasm
Name=My transport
```

The SDK generates the seven `vera_net_*` exports and owns the address buffer.
Override `OnInit()`, `OnHostStart(primaryPort, alternatePort)`, `OnConnect(address)`,
`OnPoll(elapsedMs)` and `OnStop()` as needed. Only `OnPoll` is abstract. Host
implementations publish a share address with `Net.SetShareAddress`. A successful
guest connection returns a virtual IPv4 address in `10.200.0.0/16`, for example
`0x0ac80102` for `10.200.1.2`. The worker may stop without calling `OnStop`.

An invitation must contain 1–512 UTF-8 bytes, with no control characters or
leading or trailing whitespace. `Net.SetShareAddress` returns `NetError.Invalid`
for invalid input and leaves any active invitation intact. The engine does
not treat negative returns from `OnInit`, `OnHostStart` or `OnPoll` as status
updates. To report a failure, call `Net.ReportStatus` with a negative code.
Any nonnegative code resets the worker to bootstrapping. Both clear the invite.
Use `Console.WriteLine` for diagnostics without changing transport status.
The network worker routes stdout through WASI `fd_write` to its debug log.

Use `Net.PollOutbound` with a reusable `Net.MaxDatagramBytes` buffer (2048 bytes).
The host dequeues the packet before checking capacity. The SDK decodes the
big-endian IPv4 address and little-endian ports and flags. Route your received
payload to `Net.DeliverDatagram`. Negative results are `NetError` codes, including
`NetError.Again` when a nonblocking operation needs a retry. TCP reads and writes
can be partial. `Net.TcpConnect` provides plain TCP only. This engine ignores the
raw TLS flag. The default policy rejects loopback connections.

See [the transport test module](tests/fixtures/ExtendedApi/Net/Mod.cs) for
example calls using a mock host. Supply your own transport protocol for play.

### Bridges

`Techno.OnBridge(reference)` and `Client.OnBridge(reference)` read `OnBridge`
(241): the object stands on a **high** bridge deck. A unit crossing a low bridge
reads false. `Cell.BridgeDeck(cell)` and `Client.BridgeDeck(cell)` read the standing
deck (242): 0 none, 1 high bridge, 2 low bridge. A high deck takes precedence over
a low bridge piece underneath it; low bridge end pieces read 0.

Client reads retain host visibility checks: an unseen object is Gone, and a cell
outside current sight is Refused. Check `LastStatus` to distinguish a hidden
value from a successful zero. These properties can also be used in query filters.

`EventKind.BridgeDestroyed` (31) already supports cell bindings:

```csharp
// Register in OnInit. A bot may use this module-delivery trigger too.
int key = Dispatch.OnEvent(record =>
{
    int remainingDeck = Cell.BridgeDeck(record.Cell);
    // record.Holder is the bound cell too. Check Sim.LastStatus after reading.
});
Trigger.On(EventKind.BridgeDestroyed).Bind(Cell.At(10, 10)).Enqueue(key).Create();
```

The event means a collapse walked that cell's span, including cells that still
stand. It can repeat for one collapse; a bridge hut's death over a span with a
gap can raise it again. Repairs raise no event. Read BridgeDeck after delivery
to see whether the bound cell still has a deck.

### Planning Mode and large unit orders

`Order.PlanWaypoint(command, target, units)`, `Order.PlanConnect(waypoint, units)`
and `Order.PlanCommit()` encode commands 28, 29 and 30. Send them through
`Sim.Order` / `House.Order`; `Client.SendOrder` returns Unsupported for all three.
The host validates the same Planning Mode paths the player uses.

```csharp
// A module may control an eligible computer house; a Bot uses its own SeatHouse.
long house = Globals.SeatHouse();
long[] units = { myTank };
Status first = Sim.Order(house, Order.PlanWaypoint(Command.Move, Cell.At(20, 20), units));
Status second = Sim.Order(house, Order.PlanWaypoint(Command.AttackMove, Cell.At(30, 20), units));
Status third = Sim.Order(house, Order.PlanWaypoint(Command.Move, Cell.At(30, 30), units));
// Connecting to the first waypoint closes a loop of at least three waypoints.
// Issue this on a later frame after the queued waypoints have been executed:
// Sim.Order(house, Order.PlanConnect(Cell.At(20, 20), units));
// Sim.Order(house, Order.PlanCommit());
```

PlanWaypoint accepts Move, MoveToObject, Attack, AttackMove, Guard,
CaptureBuilding, PlantC4, ForceAttackCell, Enter and Harvest. Its target follows
that command's table; Guard requires a cell or object. The SDK preserves the
host's refusal statuses, including for invalid subcommands or targets.

These orders require a non-defeated computer house with its own command source.
Human/campaign PlayerControl houses are Refused. Custom control grants and
shared houses without a unique source are Unsupported. Bots may order only
their assigned house. Ok means queued for the next command step; execution can
still deliver OrderRefused. There are at most 16 waypoints per path and loop
closure needs at least three. PlanConnect can also join a unit with no path to
an existing one. Same-frame waypoints at the same place share the waypoint;
plan separate groups on different frames when they must remain separate.
Stock-session saves do not retain these paths; replan them after loading.

`Order.MaxUnits` is 1024. The host separately caps a module at 256 orders and
4096 unit entries per frame. `Local.Select` sends the whole supplied array,
without an SDK unit-count cap; host visibility and selection admission still
apply. Selection and orders do not share a wire capacity rule.

### Complete public ABI enums

The SDK covers all 28 numbered enums in RFC 0001 appendix 8.3, plus
`FactoryKind`, `QueryScope` and `QueryArea`. This includes `RefuseReason`,
`EngageResult`, `VarTarget`, `TagRepeat`, `IniKind`, `Hold` and the
`[Flags] Domain` mask. `Mission.None` is 255; `Relation.Self` aliases the
existing `Relation.SameHouse`. `FilterSubject.Var` is available for raw clauses.
`ActionKind` also includes the named stock and atomic actions; reserved
`EventKind.OnBehavior` / `OnBehaviorExpire` and `NameKind.VeraEffect` are defined
without implying that the engine supports them.

```csharp
// FactoryKind is a queue index; it is not the object's Category.
Order product = Order.TakeProduct(FactoryKind.Vehicle);
Domain control = Domain.Production | Domain.Forces;
bool cannotPlace = record.Value2 == (long)RefuseReason.CannotPlace;
Query modifiers = new Query(QueryScope.Modifiers);
Trigger trigger = Trigger.On(EventKind.OrderRefused).Repeat(TagRepeat.Repeating);
bool hasEvent = Sim.HasKind(Table.EventKind, (int)EventKind.OrderRefused);
```

Typed overloads retain the existing integer-based APIs. Enum presence describes
the wire format, not host support or permission: unsupported/later entries still
need capability checks and status handling. In particular, the current engine
does not implement the generic `Table.Enum` capability query.

### Objects, visibility and waypoint cells

`Techno.OnMap(reference)` reads simulation `Prop.OnMap`; `Client.OnMap(reference)`
reads it with the client's visibility checks. This means alive and not in limbo,
not necessarily positive health: a death animation can still be on the map.
For live units, filter both properties:

```csharp
var query = Query.Objects().OwnedBy(house).SeenBy(house)
    .Where(Prop.OnMap, Op.Eq, 1)
    .Where(Prop.HealthPercent, Op.Gt, 0);
long startCell = Sim.Get(Refs.Waypoint(0), Prop.Cell);
if (Sim.LastStatus == Status.Ok)
    query.Near(startCell, 12 * Cell.LeptonsPerCell);
```

A waypoint reference can also be passed directly to `Query.Near` or `Within`.
An unset waypoint returns `NotFound`, not a usable cell. Seat controllers can
read the whole simulation; use `SeenBy(house)` and `Visible`/`Revealed` when the
bot should respect its own sight. `OnMap` itself is not a visibility filter.

### Picture animation

`Node.SetArt(node, "effect.webp")` accepts engine-resolved PNG, APNG and WebP
picture files. The SDK exposes `Node.ArtFrame`, `ArtFrames`, `ArtSpeed` and
`ArtLoop`, with setters for all but the read-only frame count. Frames are zero
based; speed is percent (100 normally, 0 paused, maximum 1000). Frame count is
zero until the engine finds the picture when drawing it. Invalid frames and
speeds are left to the host to reject; setters return its `Status`.

```csharp
Node.SetArt(node, "effect.webp");
Node.SetArtLoop(node, false);
Node.SetArtSpeed(node, 100);
// In ClientModule.OnEvents:
// if (record.Kind == (int)ClientEvent.ArtEnded && record.Reference == node)
//     Node.SetArtFrame(node, 0);
```

`ArtEnded` (9) fires once per non-looping playback after the final frame has
been displayed for its duration. Setting `ArtFrame`, `Art`, or `ArtLoop` after
completion restarts playback according to the engine's animation rules.

### Independent bot seats

The same `Vera20k.Templates` package includes an independent bot template:

```powershell
dotnet new vera-bot -o MyBot
dotnet build MyBot/Bot.slnx -c Release
```

This creates a `BotModule` skeleton with empty lifecycle methods, an empty
`vera.json`, and the compatible SDK reference. It contains no strategy or sample
behavior and only builds `MyBot/build/bot.wasm`, without rules or UI projects.

See [seat-bot](../examples/csharp/seat-bot) for a complete strategy example. In a NetWasm
project referencing this SDK, set `<VeraWorld>bot</VeraWorld>` and derive the
module from `BotModule`. Building writes `build/bot.wasm`. Put it in the engine
settings folder's `Bots` directory and choose it for a Skirmish computer seat.

`Globals.SeatHouse()` returns this bot instance's house reference, or zero in a
normal mod/map rules module. The engine owns the seat's claim. Bot builds omit
`on_rules`, reject `vars` declarations in `vera.json`, and cap memory at 32 MiB.
Managed fields remain ordinary per-instance state. Bots share the simulation
imports but **not** all their permissions: issue orders only for the assigned
house; do not call rules edits, simulation actions, modifiers, notifications,
or variable writes. Use only module-delivery triggers, with no decision
handlers. The engine enforces these restrictions; successful compilation is
not permission to call a restricted host API.

## Runtime constraints

### Module memory

The default rules/UI build stays compatible with Map modules (16 MiB). Use these
MSBuild properties in the project or on `dotnet build` to target a Mod explicitly:

| Property | Default | Meaning |
| --- | --- | --- |
| VeraModuleSource | map | map or mod; Mod rules/UI allow 32 MiB |
| VeraModAiSeats | 0 | 0–120, only for mod rules; add 8 MiB per mod AI seat |
| VeraMemoryMiB | Source/world allowance | Optional smaller positive integer maximum, in MiB |

Bot and Copilot builds allow 32 MiB, Decoder 64 MiB, and Net 128 MiB regardless
of VeraModuleSource. Only controller rules can use VeraModAiSeats. UI modules cannot use seat memory. For controller rules,
the allowance is `32 + 8 * VeraModAiSeats` MiB. The engine grants that extra memory
only when `[VeraWasm] Controller=yes` and the actual match has those mod AI seats.
This build setting does not grant seats or permissions. Choose VeraMemoryMiB
for the smallest match the module must support: the engine clamps the maximum
to the actual allowance, and rejects initial memory above it.

```powershell
dotnet build MyMod/Mod.slnx -c Release -p:VeraModuleSource=mod
# Controller seat memory applies to the rules project, not to UI:
dotnet build MyMod/Rules/Rules.csproj -c Release -p:VeraModuleSource=mod -p:VeraModAiSeats=2
```

Use VeraMemoryMiB rather than NetWasmMaximumMemorySizeBytes to configure the
maximum. Build validation and finalization enforce the same source/world
allowance. A module compiled for 32 MiB is not automatically Map-compatible.
No memory settings change module permissions.

The SDK produces scalar Wasm. The build disables managed loop vectorization, copies CoreLib into each project's intermediate directory to disable its SIMD fast paths, and lowers fixed-size vector initialization, copies and ordinal literal comparisons to scalar operations. Remaining unsupported instructions fail final validation.

The finalizer strips exception handling to match the engine's accepted Wasm features. Managed exceptions terminate the current call. Catch/finally-based recovery from a thrown exception is unsupported. File, network, clock, threading and unsupported runtime-service imports trap. Modules must use the engine APIs for game state and deterministic simulation randomness.

The examples use SDK wrappers for actions, queries, INI registries, triggers, decision result views, orders, UI nodes, messages and notifications. Raw pointers and host imports stay in the SDK.
