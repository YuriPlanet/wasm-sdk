# VERA20K Wasm SDK

[![@vera20k/sdk](https://img.shields.io/npm/v/@vera20k/sdk?label=%40vera20k%2Fsdk&logo=npm)](https://www.npmjs.com/package/@vera20k/sdk)
[![create-vera20k](https://img.shields.io/npm/v/create-vera20k?label=create-vera20k&logo=npm)](https://www.npmjs.com/package/create-vera20k)
[![Vera20k.Sdk](https://img.shields.io/nuget/vpre/Vera20k.Sdk?label=Vera20k.Sdk&logo=nuget)](https://www.nuget.org/packages/Vera20k.Sdk)
[![Vera20k.Templates](https://img.shields.io/nuget/vpre/Vera20k.Templates?label=Vera20k.Templates&logo=nuget)](https://www.nuget.org/packages/Vera20k.Templates)
[![vera20k-sdk](https://img.shields.io/crates/v/vera20k-sdk?label=vera20k-sdk&logo=rust)](https://crates.io/crates/vera20k-sdk)

[English](README.md) | [简体中文](README.zh-CN.md)

用 [TypeScript](#typescript)、[C#](#c) 或 [Rust](#rust) 为 [VERA20K](https://github.com/YuriPlanet/vera20k) 编写 Mod、地图脚本和遭遇战 Bot。

[安装模块](#安装模块) · [示例](#示例) · [测试](#测试) · [文档](#文档)

## TypeScript

编译 AssemblyScript 模块需要 Node.js 20.5.0+ 和 npm 10+。

```sh
npm create vera20k@latest my-rules -- --kind rules
cd my-rules
npm install
npm run check
npm run build
```

编译后得到 `build/rules.wasm`。要写界面或独立 Bot，把 `--kind rules` 换成 `--kind ui` 或 `--kind bot`。也可以运行 `npm create vera20k@latest`，按提示选择模板。

已有的 AssemblyScript 项目可直接运行 `npm install -D @vera20k/sdk`。

[SDK 文档](typescript/sdk/README.md) · [项目模板](typescript/template/README.md)

## C#

需要 .NET SDK 10 或更高版本及 .NET 10 运行时。首次使用时安装模板。

```sh
dotnet new install Vera20k.Templates@0.1.0-preview.9
```

### Mod

```sh
dotnet new vera-mod -o MyMod
dotnet build MyMod/Mod.slnx -c Release
```

在 `Rules/Mod.cs` 里写游戏逻辑，在 `Ui/Mod.cs` 里写界面。编译后，`rules.wasm` 和 `ui.wasm` 都在 `MyMod/build/` 下。

### 独立 Bot

```sh
dotnet new vera-bot -o MyBot
dotnet build MyBot/Bot.slnx -c Release
```

编辑 `MyBot/Bot/Mod.cs`，编译后得到 `MyBot/build/bot.wasm`。

首次构建会下载 Binaryen。已有 `wasm-opt` 时，可将环境变量 `VERA_WASM_OPT` 指向它。详见 [C# SDK 文档](csharp/README.md)。

## Rust

安装 [Rust](https://rustup.rs) 后，在仓库根目录构建 `minimal-rules` 示例。

```sh
rustup target add wasm32-unknown-unknown
cd examples/rust/minimal-rules
cargo build --release
```

将 `target/wasm32-unknown-unknown/release/minimal_rules.wasm` 复制到 Mod 目录，改名为 `rules.wasm`。

把示例中的 [`.cargo/config.toml`](examples/rust/minimal-rules/.cargo/config.toml) 复制到项目根目录下的 `.cargo/`，然后在 `Cargo.toml` 里填入 [Rust SDK](rust/vera20k-sdk) 的本地路径。

```toml
[dependencies]
vera20k-sdk = { path = "<本仓库路径>/rust/vera20k-sdk" }
```

## 安装模块

**Mod** 的 `.wasm` 文件放在 `Mods/<Mod>/` 下，与 `mod.ini` 同级。

- `rules.wasm` 在所有玩家的机器上同步运行，处理伤害、资金和单位命令等游戏逻辑。
- `ui.wasm` 在本机绘制界面，向 `rules.wasm` 发送请求。

要把模拟模块嵌入**地图**，运行 `asset wasm-embed <原地图> rules.wasm <输出地图>`。游戏从 `[VeraWasmUIPack]` 段读取界面模块，`wasm-embed` 暂不支持写入这一段。

**独立 Bot 和副驾驶** 的安装路径以 `VERA.INI` 所在目录为准。

- 把 `bot.wasm` 复制为 `Bots/<名称>.wasm`，在遭遇战中给电脑席位选择这个 Bot。
- 把副驾驶模块放到 `Copilots/<名称>.wasm`。对局允许自动操作时，副驾驶才能下达命令。

## 示例

**[TypeScript](examples/typescript)**

```sh
cd examples/typescript
npm install
npm run build -- minimal-rules
```

将 `minimal-rules` 换成 `muster-field/ui` 可单独编译佣兵点兵场的界面。省略 `-- minimal-rules` 可构建全部示例。

**[C#](examples/csharp)**

在仓库根目录运行。

```sh
dotnet build examples/csharp/minimal-rules/Mod.slnx -c Release
dotnet build examples/csharp/ui-ping/Mod.slnx -c Release
dotnet build examples/csharp/seat-bot/Mod.slnx -c Release
```

编译后的文件在各示例的 `build/` 目录下。`seat-bot` 只生成 `bot.wasm`。

**[Rust](examples/rust)**

进入示例目录，运行 `cargo build --release`。

### 示例列表

| 示例 | 效果 | 源码 |
| --- | --- | --- |
| 最小模块 | 每 15 帧给 0 号所属方增加 100 点资金，第 30 帧将局部变量 5 设为 1。 | [Rust](examples/rust/minimal-rules) · [TypeScript](examples/typescript/minimal-rules) · [C#](examples/csharp/minimal-rules) |
| 击杀赏金 | 击杀美国大兵或动员兵可获得 200 点赏金。 | [Rust](examples/rust/tutorial-bounty) · [TypeScript](examples/typescript/tutorial-bounty) · [C#](examples/csharp/tutorial-bounty) |
| 动作演示 | 用 `Super` 弹头打伤第一辆载具，再修好它并下令警戒。 | [Rust](examples/rust/actions-demo) · [TypeScript](examples/typescript/actions-demo) · [C#](examples/csharp/actions-demo) |
| 临时火力加成 | 开局时让第一个物体的火力翻倍，30 帧后恢复。 | [Rust](examples/rust/modifier-vars) · [TypeScript](examples/typescript/modifier-vars) · [C#](examples/csharp/modifier-vars) |
| 规则与命令 | 美国大兵的生命值翻倍。电脑控制的一辆载具向东移动两格。 | [Rust](examples/rust/orders-rules) · [TypeScript](examples/typescript/orders-rules) · [C#](examples/csharp/orders-rules) |
| 受击触发器 | 每次触发 `TakeDamage` 时，在日志中记录伤害值。 | [Rust](examples/rust/panic-triggers) · [TypeScript](examples/typescript/panic-triggers) · [C#](examples/csharp/panic-triggers) |
| 伤害减半 | 在 `TakeDamage` 回调中把本次伤害除以 2。 | [Rust](examples/rust/decide-damage) · [TypeScript](examples/typescript/decide-damage) · [C#](examples/csharp/decide-damage) |
| 开火决策 | 美国大兵每次开火射出两发子弹，阵亡时不播放单位损失语音。 | [TypeScript](examples/typescript/decide-fire) · [C#](examples/csharp/decide-fire) |
| 遭遇战试玩 | 人类玩家每 30 秒获得 1000 点资金，手下的美国大兵、动员兵、灰熊和犀牛坦克只受一半伤害。 | [Rust](examples/rust/playtest) · [TypeScript](examples/typescript/playtest) · [C#](examples/csharp/playtest) |
| 老兵之怒 | 单位击杀第三个目标时晋升。坦克重伤后短暂获得额外护甲。 | [Rust](examples/rust/veteran-fury) · [TypeScript](examples/typescript/veteran-fury) · [C#](examples/csharp/veteran-fury) |
| 攻城学说 | 防御建筑生命值翻倍，重型坦克和超级武器分别在第 5、10 分钟解锁。 | [Rust](examples/rust/siege-doctrine) · [TypeScript](examples/typescript/siege-doctrine) · [C#](examples/csharp/siege-doctrine) |
| 流星风暴 | 每 45 秒在矿区降下一场流星雨。 | [Rust](examples/rust/meteor-storm) · [TypeScript](examples/typescript/meteor-storm) · [C#](examples/csharp/meteor-storm) |
| 触发器实验室 | 美国大兵首次开火或乘客登车时，消息栏会显示提示。 | [Rust](examples/rust/trigger-lab) · [TypeScript](examples/typescript/trigger-lab) · [C#](examples/csharp/trigger-lab) |
| 接口测试 | 每项检查首次通过时，在日志中输出 `DEMO-OK` 和检查项名称。 | [Rust](examples/rust/control-bench) · [TypeScript](examples/typescript/control-bench) · [C#](examples/csharp/control-bench) |
| 军校 | 步兵进驻 INI 中指定的军校后晋升。 | [Rust](examples/rust/ini-academy) · [TypeScript](examples/typescript/ini-academy) · [C#](examples/csharp/ini-academy) |
| INI 光环 | 在 INI 中设置光环半径、作用对象和属性加成。 | [Rust](examples/rust/ini-aura) · [TypeScript](examples/typescript/ini-aura) · [C#](examples/csharp/ini-aura) |
| INI 计数器 | 苏军有雷达站时，每训练 3 名动员兵就送一辆犀牛坦克。 | [Rust](examples/rust/ini-counter) · [TypeScript](examples/typescript/ini-counter) · [C#](examples/csharp/ini-counter) |
| 护盾 | 给单位加护盾，在 INI 中设置护盾强度和恢复延迟。 | [Rust](examples/rust/ini-shield) · [TypeScript](examples/typescript/ini-shield) · [C#](examples/csharp/ini-shield) |
| 接管电脑玩家 | 替电脑玩家建造基地、生产部队并发起进攻。 | [Rust](examples/rust/ai-takeover) · [TypeScript](examples/typescript/ai-takeover) · [C#](examples/csharp/ai-takeover) |
| 独立 Bot | 指挥盟军或苏军展开基地车、采矿、造兵和进攻。 | [C#](examples/csharp/seat-bot) |
| 生产控制 | 在侧边栏切换即时生产，或取消生产所需的前置条件。 | [Rust](examples/rust/house-control) · [C#](examples/csharp/house-control) |
| 购买援军 | 点击按钮支付 2000 点资金，犀牛坦克随即出现在路径点 3。 | [Rust](examples/rust/ui-reinforcements) · [TypeScript](examples/typescript/ui-reinforcements) · [C#](examples/csharp/ui-reinforcements) |
| 模块通信 | 界面发送 `Ping`，模拟模块给发送者增加 1 点资金并回复 `Pong`。 | [Rust](examples/rust/ui-ping) · [TypeScript](examples/typescript/ui-ping) · [C#](examples/csharp/ui-ping) |
| 击杀星级 | 在单位上方显示击杀数和等级，每击杀两个目标升一级，最高 10 级。 | [TypeScript](examples/typescript/kill-stars) · [C#](examples/csharp/kill-stars) |
| 佣兵点兵场 | 招募佣兵，合并三个相同的单位，迎战一波波敌军。 | [Rust](examples/rust/muster-field) · [TypeScript](examples/typescript/muster-field) · [C#](examples/csharp/muster-field) |
| AutoPlay Bot | 根据当前规则判断能造哪些建筑、能训练哪些部队。 | [Rust](examples/rust/autoplay-bot) |
| AutoPlay 副驾驶 | 可单独开启自动建设、训练或作战。已编队的单位仍由玩家控制。 | [Rust](examples/rust/autoplay-copilot) |

## 测试

在仓库根目录运行 TypeScript 测试。

```sh
npm ci --prefix typescript/sdk
npm test --prefix typescript/sdk
npm ci --prefix typescript/template
npm test --prefix typescript/template
```

[引擎测试](typescript/sdk/README.md#tests) · [C# 测试](csharp/tests/README.md)

## 文档

| 文档 | 中文 | English |
| --- | --- | --- |
| 模块指南 | [指南](https://github.com/YuriPlanet/vera20k/blob/main/docs/zh-CN/wasm-modules/guide.md) | [guide](https://github.com/YuriPlanet/vera20k/blob/main/docs/en/wasm-modules/guide.md) |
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
