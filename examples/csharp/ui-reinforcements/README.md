# ui-reinforcements

客户端按钮发送购买请求；规则端校验后在路径点 3 发放犀牛坦克、扣款并通知客户端。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/ui-reinforcements/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

参考原例：[Rust](../../rust/ui-reinforcements) · [TypeScript](../../typescript/ui-reinforcements)。
