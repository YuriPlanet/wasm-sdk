# VERA20K Wasm SDK

[English](README.md) | [简体中文](README.zh-CN.md)

SDKs and example modules for [VERA20K](https://github.com/YuriPlanet/vera20k)'s Wasm extension modules.

A mod or a map can carry two kinds of WebAssembly module:

- **`rules.wasm`, a simulation module**, runs inside the match on every player's machine, in step. It reads the game, reacts to events and changes the game through its own rules: actions, property writes, modifiers, missions, orders and trigger actions.
- **`ui.wasm`, a client module**, runs only on the local machine, once per drawn frame. It adds buttons, texts, pictures and bars to the match interface, moves the camera and sends requests to its simulation module.

Both run in a sandbox with no files, no network and no clock. The engine and the design ([RFC 0001](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/rfcs/0001-wasm-extension-modules.md)) live in the vera20k repository; this repository holds what module authors build with.

The API is a preview: names and numbers may still change before version 1. The game tells a player when a module needs a newer API.

## Contents

| Path | Contents |
| --- | --- |
| [`rust/vera20k-sdk/`](rust/vera20k-sdk) | The Rust SDK (`no_std` crate) |
| [`typescript/`](typescript) | The TypeScript (AssemblyScript) SDK `@vera20k/sdk`, with the `vera20k` build command and a project template ([README](typescript/README.md)) |
| [`examples/rust/`](examples/rust) | Example modules in Rust |
| [`examples/typescript/`](examples/typescript) | TypeScript ports of the Rust examples |

## Rust

Install Rust from <https://rustup.rs>, add the WebAssembly target and build an example:

```sh
rustup target add wasm32-unknown-unknown
cd examples/rust/minimal-rules
cargo build --release
```

The module is `target/wasm32-unknown-unknown/release/minimal_rules.wasm`; rename it to `rules.wasm` (or `ui.wasm` for a client module). Each example's `.cargo/config.toml` builds for `wasm32-unknown-unknown` with only the Wasm features the engine accepts; copy it into your own crate. The crate is not on crates.io yet, so depend on it by path:

```toml
[dependencies]
vera20k-sdk = { path = "<path to this repository>/rust/vera20k-sdk" }
```

## TypeScript

The SDK compiles TypeScript to Wasm ahead of time with AssemblyScript 0.28.20; TypeScript never reaches the game. It needs Node.js. The package is not on npm yet, so use it from a clone of this repository:

```sh
cd typescript && npm install && cd ..
node typescript/bin/vera20k.js init my-module   # or: init my-ui --ui
cd my-module
npm install
npm run build                                   # build/rules.wasm
```

`vera.json` in the project names the module's kind, entry, variables, notifications and runtime; see [typescript/README.md](typescript/README.md).

## Using a module

| Module | In a mod | In a map |
| --- | --- | --- |
| `rules.wasm` | `Mods/<Mod>/rules.wasm`, beside the mod's `mod.ini` | Inside the map file, written by the game's `asset wasm-embed` tool |
| `ui.wasm` | `Mods/<Mod>/ui.wasm` | Not written by any tool yet |

The [guide](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/guide.md) covers packaging, INI triggers, limits and debugging.

## Tests

```sh
cd typescript && npm install && npm test
```

`npm test` builds every TypeScript example, type-checks them with `tsc` and checks each module against the engine's load rules that need no engine. The engine's own tests in vera20k run built modules; [typescript/README.md](typescript/README.md#tests) gives the command.

## Documentation

The documentation lives in the vera20k repository. It was written while the SDK sat in vera20k's `sdk/` folder, so its `sdk/rust/` and `sdk/typescript/` paths are this repository's `rust/` and `typescript/`.

| Document | English | 中文 |
| --- | --- | --- |
| Guide: what modules can do, packaging, limits | [guide](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/guide.md) | [指南](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/guide.md) |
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
