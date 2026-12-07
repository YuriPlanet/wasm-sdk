# veteran-fury

根据单位的战斗事件和变量为精英单位施加临时强化。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/veteran-fury/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/veteran-fury) · [TypeScript](../../typescript/veteran-fury)。
