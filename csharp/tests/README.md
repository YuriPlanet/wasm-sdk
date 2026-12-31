# C# SDK runtime tests

Run from the repository root. Requires .NET 10+ with its runtime and the normal
NetWasm/Binaryen build dependencies. The test runner is a C# file-based app;
there is no test runner `.csproj`, JavaScript, Node.js or Python dependency.
`wasm.cs` pins Wasmtime with `#:package`; its first run restores that NuGet package.

```powershell
dotnet build csharp/tests/fixtures/EngineApi/Mod.slnx -c Release -m:1
dotnet build csharp/tests/fixtures/ExtendedApi/Mod.slnx -c Release -m:1
dotnet build csharp/tests/fixtures/GapApi/Mod.slnx -c Release -m:1
dotnet build csharp/tests/fixtures/CampSearch/Rules/Rules.csproj -c Release -m:1
dotnet build examples/csharp/seat-bot/Mod.slnx -c Release -m:1
dotnet run --file csharp/tests/wasm.cs --no-cache -- smoke
```

Run `dotnet run --file csharp/tests/wasm.cs --no-cache -- extended` to exercise
the ExtendedApi fixtures separately. They check all 13 added order constructors,
borrowed and copied attack buffers, argument order for current and legacy
damage, trigger and variable helpers,
projectile and routine parameters, trigger rejection, UTF-8 text length, path
bounds, factory and seat reads, UI dragging, both Copilot observation formats,
64-bit tickets, and the decoder lifecycle with a synthetic copy operation.
The seat tests check all six factory categories, query viewpoint and type,
superweapon filter restrictions, hidden reads, partial order receipts and
delivery of sale and engineer events. The network fixture
runs all 15 transport imports, WASI stdout and seven exports against a mock transport with no sockets.
It checks address ownership, invitation validation at the 512-byte UTF-8 limit,
mixed-endian datagram headers and negative
results. Copilot, decoder and transport tests grow memory to 32, 64 and 128 MiB.

For a source comparison with an engine checkout, run
`dotnet run --file csharp/tests/abi.cs --no-cache -- ../vera20k`. The optional
argument is the engine root. This checks host registration macros against the
generated imports and finalizer manifest, and compares the property, action,
event, client event, node, client action, factory, refusal reason, issuer,
routine, engagement result and implemented query scope tables. It checks event
names against the Rust dispatch and decision constants and checks the separate
network linker against its import allowlist.
It reads Rust source and does not compile or modify the engine.

`wasm.cs -- smoke` executes the actual finalized rules/UI modules against an ABI
mock with independently specified wire IDs. It verifies ordinary globals, both
OnMap reads, picture properties and host refusal, ArtEnded delivery and the
16 MiB cap. It also checks scalar ordinal string/span comparisons against 34 runtime
inputs, including 8–16 character literals, overlapping reads, prefixes, suffixes,
mismatches and UTF-8 input. Wasmtime disables SIMD and relaxed SIMD for every test.
The GapApi fixture then checks bridge reads and refused/hidden values,
bridge cell binding and event delivery after a collapse, all ten Planning Mode
subcommand encodings and host statuses, order counts 64/65/1024/1025, large local
selection, and full-i32 random arguments. Query checks cover scan-limited empty
pages, cursor continuation across callbacks, builder snapshot isolation,
Found/NotFound/Failed states, terminal idempotence and bounded synchronous First
(immediate match, exhaustion, incomplete page and host refusal).
The independent host checks wire IDs and values without referencing the SDK.
GapApi also asserts explicit import worlds and parameter/result types, independently
of the production `abi.json` and the signatures declared by the Wasm itself.
It checks both budget imports during initialization and exercises client rules
reads with UTF-8 section names, keys and values, including a long value that
requires a second call. The mock distinguishes empty, absent, hidden and
unavailable values and can refuse the second read.
It then runs all 21 bot scenarios, which can also be run independently:

```powershell
dotnet run --file csharp/tests/wasm.cs --no-cache -- bot
```

The CampSearch fixture compiles the actual `muster-field/Rules/camp-search.cs`
source. It verifies empty human/house/object pages, a base found after two empty
pages, exhausted base searches, host refusal, a second human on a later page and
a missing player object. Every frame may make at most one find; terminal calls
do not query again. Run it alone with `dotnet run --file csharp/tests/wasm.cs --no-cache -- camp`.

The bot tests cover Soviet and Allied build/train/attack progression, delayed
order execution, deployment throttling, missing rules, defeated/no-seat cases,
construction priorities and funds, scan-limited empty pages, bounded paginated searches, placement retries
from immediate and asynchronous refusal, production queues and ready products,
miner priority and idle-only mining, visibility and enemy/ally/neutral filtering,
scout persistence/arrival/timeout, command refusal and the 32 MiB cap. Their bot
house index is deliberately not zero. The production model is simplified and
exists to exercise the guest module, not to reproduce the engine simulation.

To check the Debug build too, rebuild the bot with `-c Debug` and repeat the `bot`
command. Each build replaces the finalized `build/bot.wasm` consumed by the tests.
Rebuild `csharp/tests/fixtures/EngineApi/Mod.slnx` with `-c Debug` and repeat
`smoke` to cover ordinal comparisons whose vector helpers stay out of line
before finalization.

Run the GapApi fixture alone with `dotnet run --file csharp/tests/wasm.cs --no-cache -- gaps`.
`--no-cache` avoids stale file-app dependency resolution on .NET SDK 11; it is not
a Wasm engine setting. Build and execute the memory-policy matrix with:

```powershell
dotnet run --file csharp/tests/memory.cs --no-cache
```

This verifies valid and rejected Map/Mod/Bot policy values, builds Map 16 MiB and
Mod 32 MiB rules/UI, builds controller rules at 40 MiB, and grows the finalized
modules to their actual Wasm maxima (and rejects one extra page). It also checks
that the finalizer rejects a 40 MiB raw module under a 32 MiB policy and that a
Map 17 MiB build fails. Artifacts go under `artifacts/csharp-engine-gap/memory-tests`.
The large seat-count boundary is policy-tested without allocating its memory.
Negative tests capture stdout/stderr and require the specific expected diagnostic,
as well as a nonzero exit code. The finalizer case checks all inputs exist and no
output module was written. An unrelated failure is explicitly rejected by the
test runner's result validator.

These tests are not a complete ABI audit, standalone SIMD-lowering regressions,
in-game rendering tests or full bot matches. The engine, not the SDK or the
mocks, enforces visibility, Planning Mode execution and bot permissions. The
bridge event and statuses here are delivered by a mock: this does not prove a
real engine collapse, patrol, replay or save/load behavior. For manual validation, run the
seat-bot in a normal Soviet/Allied Skirmish with an MCV and ore, and exercise an
APNG/WebP node in a UI module, including completion/replay.
