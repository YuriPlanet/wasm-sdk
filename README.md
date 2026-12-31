# VERA20K Wasm SDK

[![@vera20k/sdk](https://img.shields.io/npm/v/@vera20k/sdk?label=%40vera20k%2Fsdk&logo=npm)](https://www.npmjs.com/package/@vera20k/sdk)
[![create-vera20k](https://img.shields.io/npm/v/create-vera20k?label=create-vera20k&logo=npm)](https://www.npmjs.com/package/create-vera20k)
[![Vera20k.Sdk](https://img.shields.io/nuget/v/Vera20k.Sdk?label=Vera20k.Sdk&logo=nuget)](https://www.nuget.org/packages/Vera20k.Sdk)
[![Vera20k.Templates](https://img.shields.io/nuget/v/Vera20k.Templates?label=Vera20k.Templates&logo=nuget)](https://www.nuget.org/packages/Vera20k.Templates)
[![vera20k-sdk](https://img.shields.io/crates/v/vera20k-sdk?label=vera20k-sdk&logo=rust)](https://crates.io/crates/vera20k-sdk)

[English](README.md) | [简体中文](README.zh-CN.md)

Write [VERA20K](https://github.com/YuriPlanet/vera20k) mods, map scripts and skirmish bots in [TypeScript](#typescript), [C#](#c) or [Rust](#rust).

[Using a module](#using-a-module) · [Examples](#examples) · [Tests](#tests) · [Documentation](#documentation)

## TypeScript

The AssemblyScript toolchain requires Node.js 20.5.0+ and npm 10+.

```sh
npm create vera20k@latest my-rules -- --kind rules
cd my-rules
npm install
npm run check
npm run build
```

The compiled module is `build/rules.wasm`. Use `--kind ui` for a client module or `--kind bot` for a standalone bot. To choose a template interactively, run `npm create vera20k@latest`.

For an existing AssemblyScript project, run `npm install -D @vera20k/sdk`.

[SDK documentation](typescript/sdk/README.md) · [Project templates](typescript/template/README.md)

## C#

Use .NET SDK 10 or later with the .NET 10 runtime. Install the templates once.

```sh
dotnet new install Vera20k.Templates@0.1.0
```

### Mod

```sh
dotnet new vera-mod -o MyMod
dotnet build MyMod/Mod.slnx -c Release
```

Edit `Rules/Mod.cs` for game logic and `Ui/Mod.cs` for the interface. The build writes `rules.wasm` and `ui.wasm` to `MyMod/build/`.

### Standalone bot

```sh
dotnet new vera-bot -o MyBot
dotnet build MyBot/Bot.slnx -c Release
```

Edit `MyBot/Bot/Mod.cs` and rebuild to update `MyBot/build/bot.wasm`.

The first build downloads Binaryen. To use an existing `wasm-opt` executable, set `VERA_WASM_OPT` to its path. See the [C# SDK documentation](csharp/README.md).

## Rust

Install [Rust](https://rustup.rs), then run these commands from the repository root.

```sh
rustup target add wasm32-unknown-unknown
cd examples/rust/minimal-rules
cargo build --release
```

Copy `target/wasm32-unknown-unknown/release/minimal_rules.wasm` into your Mod as `rules.wasm`.

For your own project, copy the example’s [`.cargo/config.toml`](examples/rust/minimal-rules/.cargo/config.toml) and add the local [Rust SDK](rust/vera20k-sdk) to `Cargo.toml`.

```toml
[dependencies]
vera20k-sdk = { path = "<path to this repository>/rust/vera20k-sdk" }
```

## Using a module

**Mods** load Wasm files from `Mods/<Mod>/`, alongside `mod.ini`.

- `rules.wasm` runs in sync on all players’ machines. It handles game logic such as damage, credits and unit orders.
- `ui.wasm` draws the local interface and sends requests to `rules.wasm`.

To embed the simulation in a **map**, run `asset wasm-embed <map> rules.wasm <output-map>`. The game reads the UI from `[VeraWasmUIPack]`. The tool cannot write that section yet.

**Standalone bots and co-pilots** go in subdirectories next to `VERA.INI`.

- Copy `bot.wasm` to `Bots/<name>.wasm`, then select it for a computer player in Skirmish.
- Put a co-pilot in `Copilots/<name>.wasm`. It can issue orders only when the match allows automation.

## Examples

**[TypeScript](examples/typescript)**

```sh
cd examples/typescript
npm install
npm run build -- minimal-rules
```

Omit the name to build all examples. To build just the UI, use a subdirectory such as `muster-field/ui`.

**[C#](examples/csharp)**

Run from the repository root.

```sh
dotnet build examples/csharp/minimal-rules/Mod.slnx -c Release
dotnet build examples/csharp/ui-ping/Mod.slnx -c Release
dotnet build examples/csharp/seat-bot/Mod.slnx -c Release
```

Each example writes to its own `build/` directory. The `seat-bot` example produces only `bot.wasm`.

**[Rust](examples/rust)**

Run `cargo build --release` in the example directory.

### Example list

| Name | Description | Source |
| --- | --- | --- |
| Minimal rules | Adds 100 credits to house 0 every 15 frames and sets local variable 5 to 1 on frame 30. | [Rust](examples/rust/minimal-rules) · [TypeScript](examples/typescript/minimal-rules) · [C#](examples/csharp/minimal-rules) |
| Kill bounty | Awards 200 credits for killing a GI or Conscript. | [Rust](examples/rust/tutorial-bounty) · [TypeScript](examples/typescript/tutorial-bounty) · [C#](examples/csharp/tutorial-bounty) |
| Actions demo | Damages the first vehicle with the `Super` warhead, repairs it and orders it to guard. | [Rust](examples/rust/actions-demo) · [TypeScript](examples/typescript/actions-demo) · [C#](examples/csharp/actions-demo) |
| Temporary firepower bonus | Doubles the first object’s firepower for 30 frames. | [Rust](examples/rust/modifier-vars) · [TypeScript](examples/typescript/modifier-vars) · [C#](examples/csharp/modifier-vars) |
| Rules and orders | Doubles GI health and orders a computer-controlled vehicle two cells east. | [Rust](examples/rust/orders-rules) · [TypeScript](examples/typescript/orders-rules) · [C#](examples/csharp/orders-rules) |
| Damage events | Logs the damage on each `TakeDamage` event. | [Rust](examples/rust/panic-triggers) · [TypeScript](examples/typescript/panic-triggers) · [C#](examples/csharp/panic-triggers) |
| Damage reduction | Halves each hit in the `TakeDamage` callback. | [Rust](examples/rust/decide-damage) · [TypeScript](examples/typescript/decide-damage) · [C#](examples/csharp/decide-damage) |
| Decide fire | Makes GIs fire two bullets per shot and suppresses the unit loss announcement when they die. | [TypeScript](examples/typescript/decide-fire) · [C#](examples/csharp/decide-fire) |
| Skirmish playtest | Human players earn 1,000 credits every 30 seconds. Their GIs, Conscripts, Grizzlies and Rhinos take half damage. | [Rust](examples/rust/playtest) · [TypeScript](examples/typescript/playtest) · [C#](examples/csharp/playtest) |
| Veteran’s Fury | Promotes units on their third kill and briefly boosts the armor of badly damaged tanks. | [Rust](examples/rust/veteran-fury) · [TypeScript](examples/typescript/veteran-fury) · [C#](examples/csharp/veteran-fury) |
| Siege Doctrine | Doubles base defense health and delays heavy tanks and superweapons until minutes 5 and 10. | [Rust](examples/rust/siege-doctrine) · [TypeScript](examples/typescript/siege-doctrine) · [C#](examples/csharp/siege-doctrine) |
| Meteor Storm | Strikes ore fields with meteors every 45 seconds. | [Rust](examples/rust/meteor-storm) · [TypeScript](examples/typescript/meteor-storm) · [C#](examples/csharp/meteor-storm) |
| Trigger Lab | Shows a message when a GI fires the first shot or a passenger boards a transport. | [Rust](examples/rust/trigger-lab) · [TypeScript](examples/typescript/trigger-lab) · [C#](examples/csharp/trigger-lab) |
| Control Bench | Logs `DEMO-OK` and the check name when each check first passes. | [Rust](examples/rust/control-bench) · [TypeScript](examples/typescript/control-bench) · [C#](examples/csharp/control-bench) |
| INI Academy | Promotes infantry when they garrison a building marked as an academy in INI. | [Rust](examples/rust/ini-academy) · [TypeScript](examples/typescript/ini-academy) · [C#](examples/csharp/ini-academy) |
| INI Aura | Reads the radius, targets and bonuses of each aura from INI. | [Rust](examples/rust/ini-aura) · [TypeScript](examples/typescript/ini-aura) · [C#](examples/csharp/ini-aura) |
| INI Counter | Soviet players with a radar earn a Rhino tank for every three Conscripts they train. | [Rust](examples/rust/ini-counter) · [TypeScript](examples/typescript/ini-counter) · [C#](examples/csharp/ini-counter) |
| INI Shield | Gives units shields with configurable strength and recharge delay. | [Rust](examples/rust/ini-shield) · [TypeScript](examples/typescript/ini-shield) · [C#](examples/csharp/ini-shield) |
| AI Takeover | Takes over computer players to build bases, train troops and attack. | [Rust](examples/rust/ai-takeover) · [TypeScript](examples/typescript/ai-takeover) · [C#](examples/csharp/ai-takeover) |
| Skirmish bot | Plays as the Allies or Soviets, deploys the MCV, mines ore and attacks. | [C#](examples/csharp/seat-bot) |
| Production controls | Toggles instant production and prerequisite checks from a sidebar. | [Rust](examples/rust/house-control) · [C#](examples/csharp/house-control) |
| Buy reinforcements | Clicking a button spends 2,000 credits and spawns a Rhino tank at waypoint 3. | [Rust](examples/rust/ui-reinforcements) · [TypeScript](examples/typescript/ui-reinforcements) · [C#](examples/csharp/ui-reinforcements) |
| UI ping | The UI sends `Ping`. The simulation gives the sender one credit and replies `Pong`. | [Rust](examples/rust/ui-ping) · [TypeScript](examples/typescript/ui-ping) · [C#](examples/csharp/ui-ping) |
| Kill stars | Shows kills and rank above each unit. Every two kills add a rank, up to 10. | [TypeScript](examples/typescript/kill-stars) · [C#](examples/csharp/kill-stars) |
| Muster Field | Recruit mercenaries, merge three of a kind and fight waves of enemies. | [Rust](examples/rust/muster-field) · [TypeScript](examples/typescript/muster-field) · [C#](examples/csharp/muster-field) |
| AutoPlay Bot | Reads the current rules to decide what to build and train. | [Rust](examples/rust/autoplay-bot) |
| Auto Commander (AutoPlay Co-pilot) | Automates construction, training or combat while leaving units in control groups to the player. | [Rust](examples/rust/autoplay-copilot) |

## Tests

Run the TypeScript tests from the repository root.

```sh
npm ci --prefix typescript/sdk
npm test --prefix typescript/sdk
npm ci --prefix typescript/template
npm test --prefix typescript/template
```

[Engine tests](typescript/sdk/README.md#tests) · [C# tests](csharp/tests/README.md)

## Documentation

| Document | English | 中文 |
| --- | --- | --- |
| Module guide | [guide](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/guide.md) | [指南](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/guide.md) |
| Rust tutorial (`rules.wasm`) | [rust-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/rust-tutorial.md) | [Rust 教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/rust-tutorial.md) |
| Rust client tutorial (`ui.wasm`) | [rust-ui-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/rust-ui-tutorial.md) | [Rust 客户端教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/rust-ui-tutorial.md) |
| Rust SDK reference | [rust-sdk](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/rust-sdk.md) | [Rust SDK 参考](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/rust-sdk.md) |
| TypeScript tutorial (`rules.wasm`) | [ts-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/ts-tutorial.md) | [TypeScript 教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/ts-tutorial.md) |
| TypeScript client tutorial (`ui.wasm`) | [ts-ui-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/ts-ui-tutorial.md) | [TypeScript 客户端教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/ts-ui-tutorial.md) |
| TypeScript SDK reference | [ts-sdk](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/ts-sdk.md) | [TypeScript SDK 参考](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/ts-sdk.md) |
| RFC 0001 and its API appendix | [RFC](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/rfcs/0001-wasm-extension-modules.md), [appendix](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/rfcs/0001-wasm-extension-modules-api.md) | [RFC](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/rfcs/0001-wasm-extension-modules.md)、[附录](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/rfcs/0001-wasm-extension-modules-api.md) |
| Implementation status | [status](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/status.md) | [开发进度](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/status.md) |

## License

[MIT](LICENSE)
