# VERA20K Wasm SDK

[English](README.md) | [简体中文](README.zh-CN.md)

[VERA20K](https://github.com/YuriPlanet/vera20k) Wasm 扩展模块的 SDK 和示例模块。

Mod 或地图可以带两种 WebAssembly 模块：

- **`rules.wasm`，模拟模块**：在每个玩家的机器上随对局同步运行。它读取游戏状态、响应事件，并且只通过游戏自己的规则改变游戏：动作、属性写入、修正值、单位任务、电脑所属方的命令和触发动作。
- **`ui.wasm`，客户端模块**：只在本机运行，每画一帧运行一次。它往对局界面里加按钮、文字、图片和进度条，移动镜头，并向自己的模拟模块发送请求。

两种模块都运行在沙箱里，没有文件、网络和时钟。引擎和设计（[RFC 0001](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/rfcs/0001-wasm-extension-modules.md)）在 vera20k 仓库；本仓库放的是写模块要用的东西。

接口还是预览版：1.0 之前名字和编号还可能改。模块需要更新的接口时，游戏会告诉玩家。

## 目录

| 路径 | 内容 |
| --- | --- |
| [`rust/vera20k-sdk/`](rust/vera20k-sdk) | Rust SDK（`no_std` crate） |
| [`typescript/`](typescript) | TypeScript（AssemblyScript）SDK `@vera20k/sdk`，带 `vera20k` 构建命令和项目模板（[README](typescript/README.md)） |
| [`examples/rust/`](examples/rust) | Rust 示例模块 |
| [`examples/typescript/`](examples/typescript) | 这些示例的 TypeScript 版本 |

## Rust

从 <https://rustup.rs> 安装 Rust，加上 WebAssembly 目标，然后构建一个示例：

```sh
rustup target add wasm32-unknown-unknown
cd examples/rust/minimal-rules
cargo build --release
```

产物是 `target/wasm32-unknown-unknown/release/minimal_rules.wasm`，改名为 `rules.wasm`（客户端模块改名为 `ui.wasm`）。每个示例的 `.cargo/config.toml` 都按 `wasm32-unknown-unknown` 构建，只开引擎接受的 Wasm 特性；自己的 crate 照抄一份即可。这个 crate 还没发布到 crates.io，按路径依赖：

```toml
[dependencies]
vera20k-sdk = { path = "<本仓库路径>/rust/vera20k-sdk" }
```

## TypeScript

SDK 用 AssemblyScript 0.28.20 把 TypeScript 预先编译成 Wasm，游戏里不会出现 TypeScript。需要 Node.js。这个包还没发布到 npm，从本仓库的克隆里用：

```sh
cd typescript && npm install && cd ..
node typescript/bin/vera20k.js init my-module   # 客户端模块：init my-ui --ui
cd my-module
npm install
npm run build                                   # 生成 build/rules.wasm
```

项目里的 `vera.json` 写明模块的种类、入口、变量、通知和运行时，见 [typescript/README.md](typescript/README.md)。

## 使用模块

| 模块 | 放进 Mod | 放进地图 |
| --- | --- | --- |
| `rules.wasm` | `Mods/<Mod>/rules.wasm`，和 mod 的 `mod.ini` 放在一起 | 写进地图文件，用游戏自带的 `asset wasm-embed` 工具 |
| `ui.wasm` | `Mods/<Mod>/ui.wasm` | 还没有工具能写入 |

打包、INI 触发、限制和调试见[指南](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/guide.md)。

## 测试

```sh
cd typescript && npm install && npm test
```

`npm test` 构建所有 TypeScript 示例，用 `tsc` 做类型检查，并按引擎的加载规则（不需要引擎就能查的部分）检查每个模块。vera20k 自己的测试会运行构建好的模块，命令见 [typescript/README.md](typescript/README.md#tests)。

## 文档

文档在 vera20k 仓库里。写文档时 SDK 还在 vera20k 的 `sdk/` 目录下，所以文档里的 `sdk/rust/` 和 `sdk/typescript/` 就是本仓库的 `rust/` 和 `typescript/`。

| 文档 | 中文 | English |
| --- | --- | --- |
| 指南：功能、打包、限制 | [指南](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/guide.md) | [guide](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/guide.md) |
| Rust 教程（`rules.wasm`） | [Rust 教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/rust-tutorial.md) | [rust-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/rust-tutorial.md) |
| Rust 客户端模块教程（`ui.wasm`） | [Rust 客户端教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/rust-ui-tutorial.md) | [rust-ui-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/rust-ui-tutorial.md) |
| Rust SDK 参考 | [Rust SDK 参考](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/rust-sdk.md) | [rust-sdk](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/rust-sdk.md) |
| TypeScript 教程（`rules.wasm`） | [TypeScript 教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/ts-tutorial.md) | [ts-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/ts-tutorial.md) |
| TypeScript 客户端模块教程（`ui.wasm`） | [TypeScript 客户端教程](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/ts-ui-tutorial.md) | [ts-ui-tutorial](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/ts-ui-tutorial.md) |
| TypeScript SDK 参考 | [TypeScript SDK 参考](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/ts-sdk.md) | [ts-sdk](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/ts-sdk.md) |
| RFC 0001 及接口附录 | [RFC](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/rfcs/0001-wasm-extension-modules.md)、[附录](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/rfcs/0001-wasm-extension-modules-api.md) | [RFC](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/rfcs/0001-wasm-extension-modules.md), [appendix](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/rfcs/0001-wasm-extension-modules-api.md) |
| 开发进度 | [开发进度](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/status.md) | [status](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/status.md) |

## 许可证

[MIT](LICENSE)
