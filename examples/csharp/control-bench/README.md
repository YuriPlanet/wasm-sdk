# control-bench

脚本接口集成测试场：覆盖查询、变量、INI、触发器、命令、战斗与移动决策，并输出 `DEMO-OK` 检查点。

从仓库根目录构建：

```powershell
dotnet build examples/csharp/control-bench/Mod.slnx -c Release
```

将 `build/rules.wasm` 和 `build/ui.wasm` 放入同一个 Mod 目录。同时使用本示例的 `mod.ini`。将附带的 `rulesmd.ini` 片段合并进完整的原版规则副本；不要用片段替换整份规则。 `map.ini` 是测试地图的覆盖片段，不是完整地图。可使用引擎的 `control_bench_reaches_every_mark` 测试，将 `VERA20K_TEST_CONTROL_BENCH` 指向本例的 `build/rules.wasm`。

参考原例：[Rust](../../rust/control-bench) · [TypeScript](../../typescript/control-bench)。

## 引擎回归测试

在引擎仓库根目录设置实际原版游戏路径和本示例的模块路径：

```powershell
$env:RA2_DIR = '<原版游戏目录>'
$env:VERA20K_REQUIRE_RETAIL_ASSETS = '1'
$env:VERA20K_TEST_CONTROL_BENCH = '<本仓库>/examples/csharp/control-bench/build/rules.wasm'
python -m tools.cargo_run -- test -p vera20k-core --lib control_bench_reaches_every_mark -- --nocapture
```

测试会以原版地图 XMP03T4 和示例的 `map.ini` 合成 `ControlBench.map`，并合并规则。默认跑 6000 帧，要求集齐 222 个检查点、输出 `DEMO-OK bench.all`，且没有 `BENCH-FAIL` 或宿主调用拒绝。
