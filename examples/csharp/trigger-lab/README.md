# trigger-lab

演示事件、条件、绑定、命名动作与触发器生命周期。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/trigger-lab/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/trigger-lab) · [TypeScript](../../typescript/trigger-lab)。
