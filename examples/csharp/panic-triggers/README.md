# panic-triggers

运行时创建可重复的受击触发器，绑定地图上的物体，收到事件后记录伤害并设置局部变量。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/panic-triggers/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/panic-triggers) · [TypeScript](../../typescript/panic-triggers)。
