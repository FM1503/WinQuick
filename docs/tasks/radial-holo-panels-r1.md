# 任务书：面板堆 R1——PanelLayout3D 数学层 + 回归锁单测（radial-holo-panels-r1）

- 规格：docs/specs/radial-holo-panels.md（approved；§2-1 数学层、§2-3 形态拍板=第五种、默认不变）
- 变更单：docs/changes/radial-holo-panels-r1.md
- 目标文件（新建）：src/WinQuick.Core/Radial/PanelLayout3D.cs、tests/WinQuick.Core.Tests/PanelLayout3DTests.cs；文档行内更新：docs/specs/radial-holo-panels.md（§2 第 3 条拍板记录）
- 期望行为：投影数学与 preview/holo-panels-preview.html 逐式对照（PerspectiveScale/PanelQuad/RowBandQuad/ChamferQuad/HitPoly/ColsOf/RowsOf/ClampPanelCenterY/RowQuadAt）；单测断言取原型 selfCheck 同款数值（含可失败对照）；无任何连接线相关代码（用户已拍板不实现）。
- 不做：不动 RadialWindow/RingForm/App；不 publish；不启动产品。
- 依据：spec S2（3D 数学算投影、2D 图形画结果）；AGENTS.md §2（只跑改动相关测试）；dev-sop TDD（新数学全量配单测）。

## 验收测试计划（五列表，表外禁跑）

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 变更表编译+应用 | 静态 | node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r1.md \| python - | [compile-change] OK: 3 patches applied | 10s |
| AC2 Core 编译 0 error | 静态 | dotnet build src/WinQuick.Core/WinQuick.Core.csproj -c Release --nologo | 已成功生成、0 个错误 | 90s |
| AC3 PanelLayout3D 单测全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo | 已通过! - 失败: 0，通过数=测试类内全部用例（Theory 含 4 行内联数据） | 120s |