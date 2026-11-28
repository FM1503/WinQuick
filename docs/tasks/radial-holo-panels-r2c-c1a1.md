# 任务书：R2c-c1a1——HoloPanels 形态注册 + 启动链索引映射（radial-holo-panels-r2c-c1a1）

- 规格：docs/specs/radial-holo-panels.md（approved）；变更单：docs/changes/radial-holo-panels-r2c-c1a1.md
- 目标文件：src/WinQuick.App/Radial/RingForm.cs（枚举+五处映射+Metrics 注记）；src/WinQuick.App/Radial/HoloPanelView.cs（索引字段+ctor 循环+MenuIndex）
- 期望行为：配置 "holopanels" 可被 RingForms.Parse 识别（未识别值仍安全落 Pie）；HoloPanelView 能把任一面行号映射回 menu.Items 原索引（启动链 [原索引(,子索引)] 语义与轮盘一致）；现有形态/轮盘行为零变化。
- 不做：RadialWindow 分流（c1a-2）；设置面板 UI（R3）；Core 改动。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 Edit 落位（fix5b 勘误：RingForm 六处 Edit 结构上限=6，≥7 系决策层笔误；worker 停报正确） | 静态 | grep -c "HoloPanels" src/WinQuick.App/Radial/RingForm.cs 与 grep -c "_mainIdx" src/WinQuick.App/Radial/HoloPanelView.cs、grep -c "public int MenuIndex" src/WinQuick.App/Radial/HoloPanelView.cs | ≥6、≥3、1 | 5s |
| AC2 App 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 警告 0 错误 | 120s |
| AC3 既有回归锁不受影响 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0 通过 7 | 120s |