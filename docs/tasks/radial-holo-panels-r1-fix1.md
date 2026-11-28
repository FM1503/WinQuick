# 任务书：r1 测试断言修正（radial-holo-panels-r1-fix1）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r1-fix1.md；前轮 docs/changes/radial-holo-panels-r1.md（12/13 绿）
- 目标文件：tests/WinQuick.Core.Tests/PanelLayout3DTests.cs（仅重写 RowQuadAt_ToolRow 方法体；PanelLayout3D.cs 一字不动——实现是对的）
- 期望行为：13/13 全绿；整数矩形用例把 t 换算钉死（错一行必红）；原型工具行冒烟断言保留接线验证。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r1-fix1.md \| python - | [compile-change] OK: 1 patches applied | 10s |
| AC2 单测全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo | 失败: 0，通过: 13 | 120s |