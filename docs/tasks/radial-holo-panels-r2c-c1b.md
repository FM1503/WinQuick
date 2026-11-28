# 任务书：R2c-c1b——面板堆点击分派（展开/启动/关闭）

- 规格：docs/specs/radial-holo-panels.md；变更单：docs/changes/radial-holo-panels-r2c-c1b.md；前置：c1a1（注册+映射）、c1a2（分流+防崩）、c1d（卫生修复）
- 目标文件：src/WinQuick.App/Radial/RadialWindow.cs；src/WinQuick.App/Radial/HoloPanelView.cs（MenuIndex 文档与参数名，c1a1 审查 P2 处置）
- 期望行为：见变更单。语义基线=产品既有模型：悬停只高亮、点击才展开（用户历史要求「全部改成点击后再展开」）、按住可反悔、Esc 分层退出、右键空白即取消。
- 验收：下表，表外禁跑；交互手感=用户实测（R3 publish 后）。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 八处 Edit 落位 | 静态 | grep -c "HandleHoloClick" src/WinQuick.App/Radial/RadialWindow.cs；grep -c "using WinQuick.Core.Radial;" src/WinQuick.App/Radial/RadialWindow.cs；grep -c nameof(face) src/WinQuick.App/Radial/HoloPanelView.cs | 2、1、1（c1b 勘误：RadialWindow.cs 里 HandleHoloClick=定义+调用两处即上限，第三处引用在 HoloPanelView.cs 文档注释；原 ≥3 系决策层 grep 归属文件笔误，worker 实测 2 正确） | 5s |
| AC2 App 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 警告 0 错误 | 120s |
| AC3/AC4 Core 回归 | 单元 | dotnet test … --filter PanelLayout3DTests --nologo；… --filter PanelStackLayoutTests --nologo | 13 绿；7 绿 | 各 120s |