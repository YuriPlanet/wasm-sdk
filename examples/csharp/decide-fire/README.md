# decide-fire

同步处理开火与致死决策，演示否决、修改弹体方案及保留未修改的标志。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/decide-fire/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[TypeScript](../../typescript/decide-fire)。
