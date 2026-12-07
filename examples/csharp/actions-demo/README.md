# actions-demo

开局击杀一个步兵，打伤并修复一辆载具、命令其警戒，再用原版动作设置全局变量。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/actions-demo/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/actions-demo) · [TypeScript](../../typescript/actions-demo)。
