# 任务书：r2b-fix1——图标尺寸乘 _scale（radial-holo-panels-r2b-fix1）

- 规格：docs/specs/radial-holo-panels.md；变更单：docs/changes/radial-holo-panels-r2b-fix1.md；复审依据 docs/changes/radial-holo-panels-r2b.review-report.json P1
- 目标文件：src/WinQuick.App/Radial/HoloPanelView.cs（仅图标尺寸三行；其余零改动）
- 期望行为：Image.Width/Height 与 Ellipse.Width/Height 从定值 24 改为 24 * _scale，与位置 S() 缩放一致；scale<1 时图标不再压标签。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 改动落盘核对 | 静态 | grep -n "Width = 24 \\* _scale\|Height = 24 \\* _scale" src/WinQuick.App/Radial/HoloPanelView.cs | 命中 ≥4（Image W/H + Ellipse W/H），且 grep -c "Width = 24," =0、grep -c "Width = 24," 无裸 24 | 5s |
| AC2 App 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 已成功生成、0 警告 0 错误 | 120s |