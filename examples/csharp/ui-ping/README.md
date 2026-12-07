# UI ping

演示 C# 客户端模块与模拟模块的消息往返。

1. 客户端启动时记录 `UI-PING started`。
2. 第 120 个渲染帧，存在本地观察所属方时，发送内容为单字节 `7` 的消息，并记录发送结果。
3. 模拟模块校验消息后，给发送方增加 1 信用点，通过 `Pong` 通知回传消息内容，并记录 `UI-PING message`。
4. 客户端通过 `NotifyName.Is` 匹配通知，通过 `record.Payload` 校验回复内容后记录 `UI-PING pong`。

消息回调使用 `ReadOnlySpan<byte>`，客户端事件回调使用 `ReadOnlySpan<ClientEventRecord>`，缓冲区转换由 SDK 完成。事件附带的数据可通过 `record.Payload` 读取。

`Pong` 在 [vera.json](vera.json) 的 `notify` 数组中声明。构建将声明写入 `rules.wasm`，客户端通过宿主查询本局已声明的通知名称。

从本目录构建。

```powershell
dotnet build -c Release
```

产物为 `build/rules.wasm` 和 `build/ui.wasm`，请将两个文件一起放入 Mod。规则和客户端分别位于 [Rules/Mod.cs](Rules/Mod.cs) 和 [Ui/Mod.cs](Ui/Mod.cs)。
