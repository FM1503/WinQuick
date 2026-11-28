# 任务书：R4c——面板堆动效腿接线（浮现 / 收散 / 子盘生长）（radial-holo-panels-r4c）

- 回填说明：本单执行时按 M 级变更单推进，随 r4b 一并按 dev-sop 1.1 分级表改级 L 并补本任务书；内容按实际执行如实回填。
- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r4c.md（tier L）；修复轮：docs/changes/radial-holo-panels-r4d.md
- 目标：接上原型 Q2 浮现、vanishReplay 收散、morphChildPoly 子盘生长三条动效通道，并让退场计时随形态。
- 目标文件：src/WinQuick.App/Radial/HoloPanelView.cs（整文件重写）、src/WinQuick.App/Radial/RadialWindow.cs、src/WinQuick.App/Hosting/OverlayController.cs、src/WinQuick.Core/Design/DesignTokens.cs、design/tokens.json、tests/WinQuick.Core.Tests/HoloPanelViewTests.cs
- 不做：观感调参；入场/退场缩放期的命中（已登记为已知边界，待用户实测后定）。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 App 编译 0 警告 0 错误 | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 个警告 0 个错误 | 15s |
| AC2 九条接缝与自查修正落位 | 静态 | 变更单「验证」节的 grep 串 | 各 =1 | 2s |
| AC3 视图行为回归锁 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter HoloPanelViewTests --nologo | 失败 0，通过 11（r4d 后） | 30s |
| AC4 观感（浮现节奏、收散、生长静置） | 人工 | 用户实测 | — | — |