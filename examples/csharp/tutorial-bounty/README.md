# tutorial-bounty

订阅击杀事件并给符合条件的所属方发放赏金。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/tutorial-bounty/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/tutorial-bounty) · [TypeScript](../../typescript/tutorial-bounty)。
