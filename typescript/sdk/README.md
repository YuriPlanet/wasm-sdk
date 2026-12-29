# @vera20k/sdk — TypeScript SDK for Wasm modules

Write VERA20K rules, UI, bot, Copilot and decoder modules in TypeScript. The SDK compiles them to Wasm ahead of time with [AssemblyScript](https://www.assemblyscript.org), pinned to exactly 0.28.20, as RFC 0001 section 5a specifies. The game loads the compiled module like any other. TypeScript never reaches the game.

Run `npm run tables` in `typescript/sdk` to regenerate the property, event and action tables and the event and decision views. The generator uses the bundled Rust SDK and adds the engine extensions listed in `scripts/tables.js`. It works without an engine checkout.

## Create a module

Use Node.js 20.5.0 or later and npm 10 or later. Run the generator in the directory where you want to create your project.

```sh
npm create vera20k@latest
```

Enter a project name or press Enter to accept `vera20k-project`. Use ↑/↓ to choose `rules`, `ui` or `bot` and press Enter. Then install the dependencies and build the module.

```sh
cd vera20k-project  # Replace this with the name you entered.
npm install
npm run check
npm run build
```

The build produces `build/rules.wasm`, `build/ui.wasm` or `build/bot.wasm`. Run `npm run watch` to rebuild on save.

Pass a project name, `--kind` or both to skip the corresponding prompts. For example, `npm create vera20k@latest my-bot -- --kind bot` creates a bot directly. The `--ui` and `--bot` aliases are also available. In a non-interactive terminal, omitted values default to `vera20k-project` and `rules`.

A bot builds to `build/bot.wasm` and uses the simulation SDK. The engine skips the rules phase for bots. The SDK omits the `onRules` hook and rejects `vars` declarations and explicit `on_rules` exports.

## Add the SDK to an existing project

The templates already include the SDK. To add it to an existing AssemblyScript module, run these commands in the project directory.

```sh
npm install -D @vera20k/sdk
npx vera20k build
```

The default entry is `src/index.ts`. This example `rules` module pays a bounty for kills of `E1` units.

```ts
import { Action, Event, KilledEvent, NO_HANDLE, Rules, Status, Techno, Trigger,
         log, namedAction, onScenarioStart } from "@vera20k/sdk";

function onKill(e: KilledEvent): void {
  const house = Techno.owner(e.killer);
  if (house != NO_HANDLE && Action.addMoney(house, 200) == Status.Ok) log("Bounty: +200");
}
namedAction("OnKill", onKill);          // INI: Action1=Wasm:OnKill

onScenarioStart((): void => {
  Trigger.on(Event.Killed).bind(Rules.technoType("E1")).enqueue(onKill).done();
});
```

## Working with the engine API

The SDK exposes 303 properties, 193 named actions and 150 simulation events. Some IDs are reserved or require specific match settings. Use `hasKind(Table.ActionKind, ActionKind.SetGroup)` to check support. Check `lastStatus()` after a read or a call that returns a handle.

- `Find.projectiles()` and `Find.modifiers()` query the simulation. For a search that may span frames, keep the result of `query.searchFirst()` or `Client.searchFirst(query)` and call `advance()` once per frame. It returns `SearchState.Pending`, `Found`, `NotFound` or `Failed`. Read `result` on success. The search copies the query and keeps its cursor. The game state can change between pages.
- `ProjectileSpec.scratch()` clears the shared 48-byte spec and sets the weapon ID to −1. Fill it and submit immediately. A weaponless projectile needs positive speed in leptons per frame. Use `Action.detonateProjectile` or `Action.removeProjectile` to finish a shot. Creation is a direct action only.
- `TargetChangedDecision.setResult` supplies an object or cell reference, or zero to clear the target. `LaunchDecision.setPath` accepts 1–16 complete coordinate triples. Parabola and Spiral take one triple.
- A trigger supports up to 16 events, 16 clauses per event, 32 actions and 1024 UTF-8 bytes per action text. It needs an action or decision handler. Invalid sizes return `NO_HANDLE` with `Status.Refused`.
- Orders and local selection support up to 1024 units. `Order.planWaypoint(units, command, target)`, `Order.planConnect(units, waypoint)` and `Order.planCommit()` are simulation-only. The host validates the command and target.
- In `@vera20k/sdk/client`, use `Node.setDraggable(node, true)` on a module-placed node. `DragEvent.x` and `.y` hold screen coordinates for `ClientEvent.DragStarted` and `DragMoved`. `DragEndedEvent.released` distinguishes release from cancellation. `Node.setArtFit` accepts `ArtFit.Own`, `Stretch` or `Cut`.

```ts
import { Action, ProjectileSpec, Ref, TypeRef } from "@vera20k/sdk";

// Supply a valid projectile type reference and an object or cell for each endpoint.
function launch(origin: Ref, target: Ref, projectile: TypeRef): i64 {
  const shot = ProjectileSpec.scratch();
  shot.projectileType = TypeRef.id(projectile);
  shot.target = target;
  return Action.createProjectile(origin, shot, 32);
}
```

## Specialized module kinds

Set `kind` in `vera.json` and use the corresponding entry below. The project generator offers the three ordinary kinds. For a specialized module, replace the starter source and remove any incompatible declarations.

| Kind | SDK entry | Default output | Memory limit |
| --- | --- | --- | --- |
| `copilot` | `@vera20k/sdk` and `@vera20k/sdk/copilot` | `build/copilot.wasm` | 32 MiB |
| `decoder` | `@vera20k/sdk/decoder` | `build/decoder.wasm` | 64 MiB |

**Copilot** uses the bot lifecycle. It cannot declare variables or export `on_rules`. The host must select a standard player seat and grant permissions. Ordinary bots cannot import the provisional Copilot functions. Standard seats can use `new Factory(houseOrBuilding, FactoryKind.Vehicle)`, `Factory.native(building)`, `TypeRef.buildCost` and `Find.objects().canEnter(unit)`. Check `lastStatus()` after each read. `Event.OrderSucceeded` reports a successful house-level order without actors. Actor commands use `Event.Commanded`.

`Copilot.snapshotCapture(bytes)` and `Copilot.intents(bytes)` return the required length. A short buffer gets `Status.Refused` and no partial write. On success, pass `bytes.subarray(0, length)` to `new SeatSnapshot(...)` or `new CopilotIntents(...)`. Check `valid` and finish reading before reusing the buffer. `Copilot.orderAt(frame, ordinal, order)` reports admission. In worker mode a positive `Copilot.asyncSubmit(order)` result is a ticket for `Copilot.asyncReceipt(ticket, acknowledge)`. Negative values are `AsyncSubmission` codes.

**Decoder** runs outside the simulation. Register three callbacks at top level with `Decoder.register(open, block, close)`. They receive a header, a block with a 64-bit index, and a file handle respectively. Array views are callback-local. Return a nonnegative handle from open, a byte count from block, or a negative error. `Decoder.sessionBlob(out)` returns the full length even after a short copy. `Decoder.log` accepts up to 4096 UTF-8 bytes. The launcher supplies the session data, and the module provides the content format and decoding logic.

The decoder exports `buffer`, `open`, `decrypt_block` and `close`. The first buffer request initializes the module once. It has no simulation metadata or delivery area. Prefer the incremental runtime for long-running decoders, since they have no frame callback to collect garbage.

## What `vera20k build` does

- Compiles `src/index.ts` (the `entry` in `vera.json`) with the SDK's exports file, keeping only the exports the module registers something for. A module without `onFrame` exports no `on_frame`, so the engine makes no call for it each frame.
- Runs top-level code through `vera_init`, `client_init` or the first decoder buffer request. No Wasm start section is emitted.
- Emits no `env.abort`, `env.trace` or `env.seed` import, and uses only the Wasm features the engine accepts.
- Writes the following `vera.*` custom sections for non-decoder modules.
  - `vera.actions` from the `namedAction("Name", fn)` string literals;
  - `vera.vars` and `vera.notify` from `vera.json`;
  - `vera.delivery`, the delivery area at bytes 8..32768. The build reserves that range with `--memoryBase 32768`. A frame can bring a client module up to 1,024 events (`SimEvent`s of its player's objects arrive whether or not it takes them), and a large area delivers them in few calls; events of a kind no `onClientEvent` handler takes are skipped at a load and a test.
- Generates `src/generated/vars.ts` and `notify.ts` from `vera.json`.

`vera.json`:

```json
{
  "kind": "rules",
  "entry": "src/index.ts",
  "out": "build/rules.wasm",
  "vars": [{ "name": "Wave", "scope": "global", "visibility": "public", "initial": 1 }],
  "notify": ["WaveStarted"],
  "runtime": "incremental"
}
```

`runtime` picks how the module's memory is collected:

- `"incremental"` (the default) collects garbage by itself and keeps a shadow stack, which every access to an object pays for in operations.
- `"minimal"` has no shadow stack. The SDK collects at the end of a frame export (`on_frame`, `client_on_render`) every 150 frames, when no reference is on the stack; a decision or an event batch never collects. Code runs far cheaper.
- `"stub"` never collects: memory taken is never given back. It suits a module that allocates only as it starts and keeps its state in fixed arrays, allocating nothing per frame; `memoryBytes()` tells how much memory the module holds.

## Building without Node

`bin/build-core.js` holds everything of `vera20k build` that needs no disk or Node (it imports no `node:*` module), so a browser or a web worker can build a module too. Its `compile(asc, { files, dir, sdk, debug })` takes the compiler (`assemblyscript/asc` 0.28.20), the module's files as text by path (`dir` is the module's folder among them, holding its `vera.json`) and the SDK's own files (`index.ts`, `client.ts`, `copilot.ts`, `decoder.ts`, `assembly/…`, as an object or a function). It resolves to the same module `vera20k build` writes, with its named actions and the `src/generated/` files to keep, or to the errors, each with its file and the line and column where it starts and ends:

```js
import asc from "assemblyscript/asc";
import { compile } from "@vera20k/sdk/bin/build-core.js";

const result = await compile(asc, { files: { "vera.json": "{}", "src/index.ts": source }, sdk });
if (result.ok) save(result.wasm);
else for (const e of result.errors) show(`${e.file}:${e.line}:${e.column} ${e.message}`);
```

`bin/build-core.d.ts` gives its types. The VERA20K launcher's Mod workshop builds a project's modules this way.

## TypeScript rules

The code is AssemblyScript-compatible TypeScript. Both `tsc` and the compiler accept the same source.

- Write every parameter and return type, e.g. `(): void => {}`. Use `i32`, `i64` and `f32`.
- No closures over local variables, `any`, unions other than `T | null`, object literals, or `try`/`catch`.
- References (`Techno`, `House`, `Cell`, `TypeRef`, …) are plain `i64` values. Read and write them through namespace functions, e.g. `Techno.health(t)` and `Techno.setMission(t, Mission.Hunt)`.
- Calls that write return a `Status`. Calls that read or create return the value, which is the empty value (`0`, `NO_HANDLE`, `NO_ID`) on failure; `lastStatus()` then gives the reason.
- Event and decision views (`KilledEvent`, `TakeDamageDecision`, …) read the record in place. They are valid only during their callback. Decision handlers must not write, and should not allocate.

## Layout

| Path | Contents |
| --- | --- |
| `assembly/` | The SDK: `core.ts` (calls, references, actions, search, orders), `triggers.ts`, `records.ts`, `vars.ts`, `exports.ts`, `client/` |
| `assembly/generated/` | Tables and views generated from the Rust SDK and engine extensions |
| `bin/vera20k.js` | `build`, `watch`, `generate` |
| `bin/build-core.js` | What `build` does without Node: `vera.json`, the generated files, the compiler run and checks, the custom sections; `compile` builds from memory |
| `bin/transform.js` | The compiler transform: named actions and the exports to keep |
| `../template/` | Separate `create-vera20k` npm project generator and starter template |
| `../../examples/typescript/` | TypeScript examples with one shared npm project |

## Build examples from this repository

Start at the repository root. All examples share one installation of the SDK from this checkout.

```sh
cd examples/typescript
npm install
npm run build -- minimal-rules
```

Use `npm run build -- muster-field` for both modules or `npm run build -- muster-field/ui` for just the UI. Run `npm run build` to build every example. Run `npm run check` to generate bindings and type-check all examples. After changing the SDK source, run `npm ci` here to refresh the installed copy.

## Tests

From the repository root, run the SDK tests to build and type-check every example and check each module's imports and sections.

```sh
npm ci --prefix typescript/sdk
npm test --prefix typescript/sdk
```

The suite also instantiates Wasm with mock host callbacks to check order limits, trigger and path bounds, projectile parameters, search continuation, drag events, Copilot payloads and decoder buffer handling. Decoder tests copy synthetic bytes.

For a separate source comparison, run `npm run test:abi` in `typescript/sdk`. It reads the sibling `vera20k` checkout by default. Use `npm run test:abi -- /path/to/vera20k` to specify another checkout. It compares host import names and signatures, generated tables, query scopes and the order limit.

To test the built examples in the engine, start in the same repository root and set the paths to your engine checkout and game installation.

```sh
E=$PWD/examples/typescript
cd <vera20k checkout>
VERA20K_TEST_RULES_WASM=$E/minimal-rules/build/rules.wasm \
VERA20K_TEST_DECIDE_WASM=$E/decide-damage/build/rules.wasm \
VERA20K_TEST_TS_WASM=$E/minimal-rules/build/rules.wasm:$E/tutorial-bounty/build/rules.wasm:$E/decide-damage/build/rules.wasm \
RA2_DIR=<retail install> cargo test -p vera20k-core --lib -- a_rust_built typescript_modules_restore_their_complete_state
```

`typescript_modules_restore_their_complete_state` compares the entire serialized module state immediately after a save/load and after another 30 frames. Both matches must keep the module running.

RFC 0001 open question 2 is still open. With the same module paths, `cargo test -p vera20k-core --lib typescript_modules_resume_from_a_save_exactly -- --ignored` runs the separate 9,000-frame compiler experiment. It also requires bounded memory and identical whole-game saves. The original headless experiment produced different whole-game saves with both the TypeScript examples and the Rust control, despite matching module digests. Passing the short module regression does not establish whole-game equality.
