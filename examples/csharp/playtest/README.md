# playtest

每 30 秒给人类玩家 1000 信用点，并用同步伤害决策保护指定的人类步兵和坦克。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/playtest/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/playtest) · [TypeScript](../../typescript/playtest)。
