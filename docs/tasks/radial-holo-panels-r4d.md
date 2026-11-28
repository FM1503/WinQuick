# 任务书：R4d——r4b/r4c 独立审查修复轮（radial-holo-panels-r4d）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r4d.md（tier L）；上游审查报告：docs/changes/radial-holo-panels-r4b.review-report.json、docs/changes/radial-holo-panels-r4c.review-report.json
- 目标：把两份独立审查里的 P1 全部修掉、可当场闭合的 P2 一并闭合；每条先回原型原文与代码契约核实，属实的才改。
- 目标文件：src/WinQuick.Core/Radial/HoloMotion.cs、src/WinQuick.Core/Radial/PanelStackLayout.cs、src/WinQuick.Core/Design/DesignTokens.cs、design/tokens.json、src/WinQuick.App/Radial/HoloPanelView.cs、src/WinQuick.App/Radial/RadialWindow.cs、src/WinQuick.App/Hosting/OverlayController.cs；测试 tests/WinQuick.Core.Tests/HoloMotionTests.cs、PanelStackLayoutTests.cs、HoloPanelViewTests.cs
- 不做：观感调参（归用户实测）；快捷盘左缘越界（r2a 既有，r4b 审查 P2#3，留待用户定夺）；「四种形态」措辞残留（r3a 审查 P2，另行小单）。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 App 编译 0 警告 0 错误 | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 个警告 0 个错误 | 15s |
| AC2 四组回归锁全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter "FullyQualifiedName~HoloPanelViewTests\|FullyQualifiedName~HoloMotionTests\|FullyQualifiedName~PanelStackLayoutTests\|FullyQualifiedName~PanelLayout3DTests" --nologo | 失败 0，通过 43 | 30s |
| AC3 修复落位的文本守卫 | 静态 | 变更单「验证」节的 grep 串 | IsHitTestVisible 一条 =2，其余各 =1 | 2s |
| AC4 tokens.json 合法且含两个新令牌 | 静态 | python -I -c "import json;json.load(open(r'design/tokens.json',encoding='utf-8'))" | 无输出，退出码 0 | 1s |
| AC5 观感（浮现节奏/收散/生长静置/落影/视差） | 人工 | 用户实测 | — | — |