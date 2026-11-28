# 任务书：R2c-c1e——盘外 dismiss 死分支修复 + holo 复位接线（含 c1d 报告措辞收回）

- 依据：docs/changes/radial-holo-panels-r2c-c1b.review-report.json P1×2
- 目标文件：src/WinQuick.App/Radial/RadialWindow.cs（4 处）；docs/changes/radial-holo-panels-r2c-c1d.test-report.json、docs/changes/radial-holo-panels-r2c-c1b.test-report.json（各一处措辞收口）
- 期望行为：_holoDown 按下旗与落点等值分离——null==null 由 == 天然放行盘外对落入既有 Dismiss 分支；按下与抬起落点不同（盘外↔盘内互移）仍反悔；窗口级 ResetInteraction 对称复位 _holo（Park/Hide 全路径生效）。
- 验收：下表，表外禁跑；dismiss/残留手感=R3 publish 后用户实测。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 四处代码 Edit 落位 | 静态 | grep -c "_holoDown" 与 grep -c "_holo?.ResetInteraction();" src/WinQuick.App/Radial/RadialWindow.cs | 4、1 | 5s |
| AC2 App 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 警告 0 错误 | 120s |
| AC3/AC4 Core 回归 | 单元 | dotnet test … --filter PanelLayout3DTests；… --filter PanelStackLayoutTests | 13 绿；7 绿 | 各 120s |