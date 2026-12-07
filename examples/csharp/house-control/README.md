# house-control

从 UI 切换即时生产、忽略前置、造价时间倍率、全局建造速度和生产许可，展示队列与建筑放置。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/house-control/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。同时使用本示例的 `mod.ini`。界面通过消息请求切换，规则端校验所属方。生产和放置仍经标准玩家命令。

参考原例：[Rust](../../rust/house-control)。
