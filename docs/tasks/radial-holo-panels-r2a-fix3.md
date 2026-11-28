# 任务书：r2a-fix3——倾角反号真防线 + 独立钉值替换同式交叉（radial-holo-panels-r2a-fix3）

- 依据：docs/changes/radial-holo-panels-r2a-fix2.review-report.json（P1：`band[1].Y > q[0].Y` 在 MainTiltDeg 反号后照绿，20 案无倾角符号防线=静默观感反转漏洞；P2：CenterY 断言与 Builder 同式=自洽循环）
- 目标文件：tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs（两处，L29 与 L51-54）
- 期望行为：tilt 反号必红（左右缘同 t 的 y 大小关系翻转）；子盘行心改独立手算钉值 226.175±0.01。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix3.md \| python - | [compile-change] OK: 2 patches applied | 10s |
| AC2 计划层 7 案全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0、通过 7 | 120s |