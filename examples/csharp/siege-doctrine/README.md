# siege-doctrine

加载时调整防御建筑属性，并通过同步决策限制早期的重型坦克、超级武器和工程师命令。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/siege-doctrine/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/siege-doctrine) · [TypeScript](../../typescript/siege-doctrine)。
