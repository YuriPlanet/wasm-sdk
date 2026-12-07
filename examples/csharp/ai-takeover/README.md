# ai-takeover

认领电脑所属方的指定 AI 控制域，并在脚本中重新分配其单位与生产任务。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/ai-takeover/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。同时使用本示例的 `mod.ini`。将附带的 `rulesmd.ini` 片段合并进完整的原版规则副本；不要用片段替换整份规则。

参考原例：[Rust](../../rust/ai-takeover) · [TypeScript](../../typescript/ai-takeover)。
