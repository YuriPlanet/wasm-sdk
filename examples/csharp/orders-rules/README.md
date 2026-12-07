# orders-rules

按名称查询单位类型与属性，读取和覆盖规则，并向电脑所属方下达命令。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/orders-rules/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/orders-rules) · [TypeScript](../../typescript/orders-rules)。
