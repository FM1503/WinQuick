# 任务书：R2c-c1a2——RadialWindow 面板堆分流（渲染切换+防崩短路+hover+Esc）

- 规格：docs/specs/radial-holo-panels.md；变更单：docs/changes/radial-holo-panels-r2c-c1a2.md；前置：r2c-c1a1（形态注册+MenuIndex 映射）
- 目标文件：src/WinQuick.App/Radial/RadialWindow.cs
- 期望行为：form=HoloPanels 时 Content 走 HoloPanelView（复用同一 Canvas；Build 传 WindowSize×600/860 → scale=WindowSize/860，方形窗口零改动）；离面板堆回轮盘强制重建路径（防 TryApplySkinInPlace 就地换材质把 holo 画布留在 Content 上的 bug）；五个鼠标处理器+Esc 在 _holo 非空时短路或走 holo 语义（GetPosition(_view.Root) 对分离视觉树会抛 IllegalArgumentException=崩溃根源）；hover=高亮 only（点击展开归 c1b，沿用产品「全部改成点击后再展开」的历史用户要求）。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 十处 Edit 落位 | 静态 | grep -c "_holo" src/WinQuick.App/Radial/RadialWindow.cs | ≥10（r2c-c1a2 勘误：十处 Edit 各含 1 次 _holo=结构上限，原 ≥14 系决策层笔误；worker 逐行对应核验正确） | 5s |
| AC2 App 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 警告 0 错误 | 120s |
| AC3 Core 回归锁不受影响 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo | 失败 0 通过 13 | 120s |
| AC4 计划层回归不受影响 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo | 失败 0 通过 7 | 120s |