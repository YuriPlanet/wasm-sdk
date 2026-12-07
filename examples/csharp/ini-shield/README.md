# ini-shield

用 INI 规则设置护盾，并通过同步决策拦截或削减伤害。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/ini-shield/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。同时使用本示例的 `mod.ini`。将附带的 `rulesmd.ini` 片段合并进完整的原版规则副本；不要用片段替换整份规则。

参考原例：[Rust](../../rust/ini-shield) · [TypeScript](../../typescript/ini-shield)。
