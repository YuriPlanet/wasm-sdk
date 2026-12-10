# C# 独立 Bot

## 构建和运行

需要 .NET SDK 10 或更新版本，以及 .NET 10 运行时。在此目录执行：

```powershell
dotnet build Bot.slnx -c Release
```

只生成 `build/bot.wasm`，不生成 `rules.wasm` 或 `ui.wasm`。
将它复制到引擎设置目录的 `Bots` 文件夹，并在遭遇战中为电脑席位选择此 Bot。
引擎需支持独立 Bot 席位（RFC 0.5.0 或更新）。

## 项目结构

- `Bot/Mod.cs`：继承 `BotModule` 的入口，仅保留空的生命周期方法，不包含策略行为。
- `Bot/Bot.csproj`：已配置 `VeraWorld=bot`，引用模板固定版本的 C# SDK。
- `vera.json`：空配置；Bot 不能声明 `vars`，自身状态使用普通实例字段保存。

通过 `Globals.SeatHouse()` 获取引擎分配的所属席位。只查询允许访问的游戏状态，
只向所属席位发送玩家命令。不要修改规则、直接执行模拟动作、写变量、发送通知或注册决策干预。
Bot 的内存上限为 32 MiB；只使用引擎提供的确定性接口，不依赖系统时间、文件或网络。
