# Minimal rules

C# 最小模块示例。

- 场景启动时记录 `minimal-rules: started`。
- 每 15 个逻辑帧给所属方 0 增加 100 信用点，成功时记录 `minimal-rules: paid 100`。
- 第 30 个逻辑帧将红警 2 局部变量 5 设置为 1。
- 客户端启动时显示 `C# minimal-rules loaded` 状态。

从本目录构建。

```powershell
dotnet build -c Release
```

产物为 `build/rules.wasm` 和 `build/ui.wasm`。规则实现位于 [Rules/Mod.cs](Rules/Mod.cs)，客户端实现位于 [Ui/Mod.cs](Ui/Mod.cs)。两者分别继承 `RulesModule` 和 `ClientModule`。
