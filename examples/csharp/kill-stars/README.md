# kill-stars

规则端累计击杀并计算展示星级，客户端用单位状态模板显示星级和击杀数。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/kill-stars/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[TypeScript](../../typescript/kill-stars)。
