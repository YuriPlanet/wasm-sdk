# ini-counter

从 INI 定义生产计数条件，按所属方累计并在达到门槛时发放奖励。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/ini-counter/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。同时使用本示例的 `mod.ini`。将附带的 `rulesmd.ini` 片段合并进完整的原版规则副本；不要用片段替换整份规则。

参考原例：[Rust](../../rust/ini-counter) · [TypeScript](../../typescript/ini-counter)。
