# 任务书：R2c-c1d——分流卫生修复（编辑态消费+画布所有权+回调摘除）

- 依据：docs/changes/radial-holo-panels-r2c-c1a2.review-report.json（P1×1/P2×6 中代码可修四项；OpenChild/ResetInteraction 零调用归 c1b）
- 目标文件：src/WinQuick.App/Radial/RadialWindow.cs（六处 Edit）
- 期望行为：holo 分支消费 editMode（_editMode 单一真源不被吞）；ApplyHoloCore 不复用轮盘画布且入口 _view.ResetInteraction()（孤儿视图摘回调）；swapped 由 ReferenceEquals 实算并单点记录 SurfaceOps；出栈补 EnsureToolWindowStyle；两个 hover 处理器清 _lastPointer。
- 验收：下表，表外禁跑。

## 验收测试计划

| 验收标准 | 测试层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 六处 Edit 落位 | 静态 | grep -c "if (editMode is { } mode) _editMode = mode;"=1 与 grep -c "if (editMode.HasValue) _editMode = editMode.Value;"=1 与 grep -A8 "private void ApplyHoloCore" src/WinQuick.App/Radial/RadialWindow.cs \| grep -c "ResetInteraction" 及同段 grep -c "reuse:" | 1、1、1、0（r2c-c1d 追加 Edit 后判据） | 5s |
| AC2 App 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 警告 0 错误 | 120s |
| AC3/AC4 Core 回归 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo / --filter PanelStackLayoutTests --nologo | 13 绿 / 7 绿 | 各 120s |