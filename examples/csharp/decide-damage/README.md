# decide-damage

同步处理伤害决策，演示绑定、过滤和修改引擎建议值。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/decide-damage/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/decide-damage) · [TypeScript](../../typescript/decide-damage)。
