# 任务书：R4b——面板堆矢量三层落影 + 双层盘面 + 视差跟随（radial-holo-panels-r4b）

- 回填说明：本单执行时按 M 级变更单推进，独立审查指出净变更 182 行且涉界面、超 M 判据，据此改级 L 并补本任务书；内容按实际执行如实回填，不是事前计划。
- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r4b.md（tier L）
- 目标：用户实测面板堆「没有 3D 效果」，缺的是原型的深度线索层。本单落实用户 2026-11-24 拍板的 C（矢量三层落影）与 D（视差跟随），并把每盘拆成 body+rows 双层，为 r4c 的子盘生长铺路。
- 目标文件：src/WinQuick.App/Radial/HoloPanelView.cs（整文件重写）、src/WinQuick.App/Radial/RadialWindow.cs（三处接缝）
- 不做：动效通道（r4c）；位图 Effect（M0 结论仍禁）；连接线/关联标示（用户否决）。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 App 编译 0 警告 0 错误 | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 个警告 0 个错误 | 15s |
| AC2 三处接缝落位 | 静态 | 变更单「验证」节的六条 grep | 各 =1 | 2s |
| AC3 渲染与命中同源偏移（含按面取偏移） | 单元 | dotnet test tests/WinQuick.Core.Tests --filter HoloPanelViewTests --nologo | 失败 0，通过 11 | 30s |
| AC4 落影偏移按令牌 | 单元 | 同上（「落影偏移_主盘按原值_子盘乘近层增益」） | 通过 | — |
| AC5 子盘不出画布（r4d 修复） | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0，通过 10 | 30s |
| AC6 观感（落影强度、视差幅度） | 人工 | 用户实测 | — | — |