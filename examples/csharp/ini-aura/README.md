# ini-aura

从 INI 读取光环定义和发射者，应用范围修饰器并发布模块事件。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/ini-aura/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。同时使用本示例的 `mod.ini`。将附带的 `rulesmd.ini` 片段合并进完整的原版规则副本；不要用片段替换整份规则。

参考原例：[Rust](../../rust/ini-aura) · [TypeScript](../../typescript/ini-aura)。
