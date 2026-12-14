# C# 示例

包含 24 个 Mod 示例和 1 个独立 Bot 示例。Mod 的 `Mod.slnx` 构建 `Rules` 和 `Ui` 项目；只有一侧有行为时，另一侧提供空模块。独立 Bot 只构建 `Bot` 项目，见下方 [独立 Bot 席位](#独立-bot-席位)。需要 .NET SDK 10 或更新版本以及 .NET 10 运行时。

在仓库根目录运行，例如：

```powershell
dotnet build examples/csharp/control-bench/Mod.slnx -c Release
```

Mod 产物位于示例的 `build/rules.wasm` 和 `build/ui.wasm`。将两者放入同一个 Mod 目录，与 `mod.ini` 同级；涉及规则覆盖或自定义地图的示例还需要对应的 INI 文件。

| 示例 | 内容 |
| --- | --- |
| [actions-demo](actions-demo) | 开局击杀一个步兵，打伤并修复一辆载具、命令其警戒，再用原版动作设置全局变量。 |
| [ai-takeover](ai-takeover) | 认领电脑所属方的指定 AI 控制域，并在脚本中重新分配其单位与生产任务。 |
| [control-bench](control-bench) | 脚本接口集成测试场：覆盖查询、变量、INI、触发器、命令、战斗与移动决策，并输出 `DEMO-OK` 检查点。 |
| [decide-damage](decide-damage) | 同步处理伤害决策，演示绑定、过滤和修改引擎建议值。 |
| [decide-fire](decide-fire) | 同步处理开火与致死决策，演示否决、修改弹体方案及保留未修改的标志。 |
| [house-control](house-control) | 从 UI 切换即时生产、忽略前置、造价时间倍率、全局建造速度和生产许可，展示队列与建筑放置。 |
| [ini-academy](ini-academy) | 用自定义 INI 项与键定义训练学院，给符合条件的新单位授予经验。 |
| [ini-aura](ini-aura) | 从 INI 读取光环定义和发射者，应用范围修饰器并发布模块事件。 |
| [ini-counter](ini-counter) | 从 INI 定义生产计数条件，按所属方累计并在达到门槛时发放奖励。 |
| [ini-shield](ini-shield) | 用 INI 规则设置护盾，并通过同步决策拦截或削减伤害。 |
| [kill-stars](kill-stars) | 规则端累计击杀并计算展示星级，客户端用单位状态模板显示星级和击杀数。 |
| [meteor-storm](meteor-storm) | 用计时器触发器定期在矿区生成陨石效果并引爆弹头，每第四场风暴尝试启动闪电风暴。 |
| [minimal-rules](minimal-rules) | 每 15 个逻辑帧给所属方 0 增加 100 信用点，第 30 帧设置局部变量 5，客户端显示加载状态。 |
| [modifier-vars](modifier-vars) | 演示声明、读取和写入变量，以及创建和移除临时属性修饰器。 |
| [muster-field](muster-field) | 佣兵点兵场：招募、三合一、补给和波次战斗；可用单位命令或客户端面板操作。 |
| [orders-rules](orders-rules) | 按名称查询单位类型与属性，读取和覆盖规则，并向电脑所属方下达命令。 |
| [panic-triggers](panic-triggers) | 运行时创建可重复的受击触发器，绑定地图上的物体，收到事件后记录伤害并设置局部变量。 |
| [playtest](playtest) | 每 30 秒给人类玩家 1000 信用点，并用同步伤害决策保护指定的人类步兵和坦克。 |
| [siege-doctrine](siege-doctrine) | 加载时调整防御建筑属性，并通过同步决策限制早期的重型坦克、超级武器和工程师命令。 |
| [trigger-lab](trigger-lab) | 演示事件、条件、绑定、命名动作与触发器生命周期。 |
| [tutorial-bounty](tutorial-bounty) | 订阅击杀事件并给符合条件的所属方发放赏金。 |
| [ui-ping](ui-ping) | 客户端发送 Ping，模拟模块给发送方增加 1 信用点并回复 Pong 通知。 |
| [ui-reinforcements](ui-reinforcements) | 客户端按钮发送购买请求；规则端校验后在路径点 3 发放犀牛坦克、扣款并通知客户端。 |
| [veteran-fury](veteran-fury) | 根据单位的战斗事件和变量为精英单位施加临时强化。 |

模块类继承 `RulesModule` 或 `ClientModule`，Wasm 入口由构建生成；示例不需要指针、`unsafe` 或手写导出。模板、构建要求及运行时限制见 [C# SDK 文档](../../csharp/README.md)。

当前源码中的 `Query.First()` / `Client.FindFirst()` 只扫描一页。旧示例中的同步
查询适用于小型演示场景；在较大的地图上，返回 0 时应检查 `LastStatus`，不能将
`Refused` 当作确定不存在。需要完整查找时，按 [SDK 增量查询示例](../../csharp/README.md#queries-across-frames)
使用 `SearchFirst()`，每个逻辑帧或 render callback 调用一次 `Advance()`。
`muster-field` 的开局发现已使用该模式，可参考其 `Rules/camp-search.cs`；它同时
处理阵营列表分页，并在完整查询结束前保留等待阶段。

示例通过 `UnitNames`、`BuildingNames`、`WeaponNames` 等 SDK 常量引用原版规则名；示例自己定义的类型和配置键仍保留在示例中。

## 独立 Bot 席位

[seat-bot](seat-bot) 是一个独立 `BotModule` 示例，构建得到 `build/bot.wasm`，
不生成规则/UI 双模块。它读取 `Globals.SeatHouse()`，支持苏军/盟军展开基地车、建设、采矿、生产和侦察进攻，
演示 `OnMap` 筛选、敌我关系、席位视野、分页查询和异步命令失败处理。主逻辑包含中文注释。把产物放入引擎设置目录的 `Bots` 文件夹，
即可在遭遇战中为电脑席位选择它。需要支持 RFC 0.5.0 的引擎。

```powershell
dotnet build examples/csharp/seat-bot/Mod.slnx -c Release
```

产物：`examples/csharp/seat-bot/build/bot.wasm`。运行条件和行为说明见
[seat-bot 使用说明](seat-bot/README.md)。
