# 任务书：r2a-fix2——倾斜投影钉值修正 + EdgeGap 代码为准 + Builder 行心贴原型（radial-holo-panels-r2a-fix2）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r2a-fix2.md
- 目标文件：src/WinQuick.Core/Radial/PanelStackLayout.cs（4 行）、tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs（整篇重写覆盖）
- 期望行为：EdgeGap=18（原型代码 QUICK_X=82 为准；原型注释 338 行「留 23px/右缘 172」是过时手记——代码赢，教训入注释）；Builder 行中心 y=主盘右缘 TR..BR 按 t 插值（原型 from0=行带右缘中点）；测试钉值全部倾斜感知（左右缘同 t 不等高是逐角投影的本性，PanelLayout3D 无误）。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC0 落盘自校验 | 静态 | grep -c "^\\| 5 \\|" 与 grep -c "QuickPanel_PrototypeEdgeGap18" docs/changes/radial-holo-panels-r2a-fix2.md；wc -c 同文件 | =1、=1、>6000 | 5s |
| AC1 补丁编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix2.md \\| python - | [compile-change] OK: 5 patches applied | 10s |
| AC2 计划层单测全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0、通过 7 | 120s |
| AC3 公式层回归锁不受影响 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo | 失败 0、通过 13 | 120s |