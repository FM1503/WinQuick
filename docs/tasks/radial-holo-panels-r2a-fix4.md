# 任务书：r2a-fix4——注释正源订正 + 空行清除（radial-holo-panels-r2a-fix4）

- 依据：docs/changes/radial-holo-panels-r2a-fix3.review-report.json P2×2
- 目标文件：tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs（三块注释；断言代码零改动；Edit 模式，compile-change 弃用原因见变更单根因）
- 期望行为：sR/行心/缘点数字链=reviewer 复算值且注释块内无空行；7 案仍全绿。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 三处 Edit 落位 | 静态 | 变更单「验证」前三条 grep | 226.1755=0、0.9587636=0、空行模式=0 | 5s |
| AC2 计划层 7 案仍全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0、通过 7 | 120s |