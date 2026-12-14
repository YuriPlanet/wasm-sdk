# muster-field

佣兵点兵场：招募、三合一、补给和波次战斗；可用单位命令或客户端面板操作。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/muster-field/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。使用自己的 `mod.ini`。

`Shared/` 保存规则端和客户端共用的表格、文本与消息协议，由两个项目直接编译。

开局发现按逻辑帧推进：`Rules/camp-search.cs` 保留阵营分页、玩家落点和电脑基地查询
的游标，每帧最多一次 `find`。空页仍有后续时保持等待，查询全部完成后才清理
起始单位并进入招募阶段；真正查无基地和查询失败分别给出提示。

参考原例：[Rust](../../rust/muster-field) · [TypeScript](../../typescript/muster-field)。

## 权利声明

该扩展模块（佣兵点兵场 / Muster Field）是 VERA20K Wasm 扩展模块的演示，玩法参考了
B 站 UP 主 MK 的「红警酒馆」。招募、三合一合成、补给、波次作战这套思路来自 MK 的作品，
在此致谢。

该扩展模块代码仅为演示效果，不得单独作为独立 mod 发布。

游戏中的单位、建筑、音效等原版内容属于《命令与征服：红色警戒 2》及《尤里的复仇》的
版权方（Electronic Arts）。该扩展模块不包含这些原版资源，运行时需要自备原版游戏。
