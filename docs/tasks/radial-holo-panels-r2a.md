# 任务书：R2a——PanelStackLayout 整盘计划 + 命中解析（radial-holo-panels-r2a）

- 规格：docs/specs/radial-holo-panels.md（approved；§2-2 偏差登记随本轮回写）；变更单：docs/changes/radial-holo-panels-r2a.md
- 目标文件：新建 src/WinQuick.Core/Radial/PanelStackLayout.cs、tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs；卫生修订 PanelLayout3D.cs 注释两处、PanelLayout3DTests.cs 双空行一处、spec §2 第 2/3 条各一行。
- 架构决定（决策层，用户报备过）：面板堆**不走**「RadialRingVisual 同契约替换」——实测 RadialWindow 对 _view 132 处调用/40+ 成员（扇区特有+探针面占大头），改为独立呈现路径、R2c 在 RadialWindow 顶层接缝分流（分流点清单：Show/Hide 路径、RebuildForSkin≈L419、命中 switch≈L1118/L1248/L1276、悬停状态机）。本条偏差已登记进 spec §2-2。
- 期望行为：由条数+悬停行生成整盘计划（主盘/快捷盘/子盘规格与行带四边形），命中解析按渲染层序 Child→Quick→Main 返回（面,行号），题带/面板缝返回 null；几何数值逐项钉死原型 buildFlat/renderChildFlat（mH=316、子盘工具 254/705/223、快捷盘间隙 23、夹取 463/137、双列列序 floor(i/rows)）。
- 不做：不动 App；不编译产品全量；不 publish；单测只跑 Panel* 两类。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 变更表编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a.md \| python - | [compile-change] OK: 7 patches applied | 10s |
| AC2 Core 编译 0 error | 静态 | dotnet build src/WinQuick.Core/WinQuick.Core.csproj -c Release --nologo | 已成功生成、0 个错误 | 90s |
| AC3 新单测全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0、通过 7 | 120s |
| AC4 回归锁不受卫生改动影响 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo | 失败 0、通过 13 | 120s |