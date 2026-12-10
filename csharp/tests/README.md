# C# SDK runtime tests

Run from the repository root. Requires .NET 10+ with its runtime and the normal
NetWasm/Binaryen build dependencies. The test runner is a C# file-based app;
there is no test runner `.csproj`, JavaScript, Node.js or Python dependency.
`wasm.cs` pins Wasmtime with `#:package`; its first run restores that NuGet package.

```powershell
dotnet build csharp/tests/fixtures/EngineApi/Mod.slnx -c Release -m:1
dotnet build examples/csharp/seat-bot/Mod.slnx -c Release -m:1
dotnet run --file csharp/tests/wasm.cs -- smoke
```

`wasm.cs -- smoke` executes the actual finalized rules/UI modules against an ABI
mock with independently specified wire IDs. It verifies ordinary globals, both
OnMap reads, picture properties and host refusal, ArtEnded delivery and the
16 MiB cap. It then runs all 21 bot scenarios, which can also be run independently:

```powershell
dotnet run --file csharp/tests/wasm.cs -- bot
```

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

These tests are not a complete ABI audit, standalone SIMD-lowering regressions,
in-game rendering tests or full bot matches. The engine, not the SDK or the
mocks, enforces visibility and bot permissions. For manual validation, run the
seat-bot in a normal Soviet/Allied Skirmish with an MCV and ore, and exercise an
APNG/WebP node in a UI module, including completion/replay.
