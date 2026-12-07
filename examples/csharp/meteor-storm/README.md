# meteor-storm

用计时器触发器定期在矿区生成陨石效果并引爆弹头，每第四场风暴尝试启动闪电风暴。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/meteor-storm/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/meteor-storm) · [TypeScript](../../typescript/meteor-storm)。
