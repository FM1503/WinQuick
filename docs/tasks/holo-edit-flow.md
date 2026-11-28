---
slug: holo-edit-flow
spec: docs/specs/holo-edit-flow.md
date: 2026-11-28
---

# 任务书：面板形态编辑流程（右键设置菜单 + 长按进编辑态）

## 目标文件

- 原型（先行）：`preview/holo-editflow-preview.html`（新）、`preview/_verify.mjs`（按需扩展读取器）
- 实现（原型挑定后）：`src/WinQuick.App/Radial/RadialWindow.cs`、`src/WinQuick.App/Radial/HoloPanelView.cs`、`src/WinQuick.App/Hosting/OverlayController.cs`、`design/tokens.json`、`src/WinQuick.Core/Design/DesignTokens.cs`、`tests/WinQuick.Core.Tests/HoloEditFlowTests.cs`（新）、`tests/WinQuick.Core.Tests/HoloPanelViewTests.cs`

## 期望行为

1. 按 spec FR1–FR9 与 NF1–NF4 实现；结构基线=线框方案甲（行旁浮层+行尾控件），视觉/材质档由 HTML 原型用户挑定。
2. 事件链零新建：菜单动作走 `SectorEditRequested`、添加走 `AddItemRequested`/`AddGroupRequested`，`ResidentHost`/`MenuEditor` 不动。
3. `_editMode` 保持单一真源；改动限 `_holo` 分支与面板堆渲染层，轮盘分支一行不动。
4. 观感参数全部进 `design/tokens.json` 令牌并补 `DesignTokens` 守表（与既有守表用例同档）。
5. 原型按 AGENTS.md §3.5：单文件双击即开、复刻 UI 数据表真实几何、左列选项（轮廓缩略图）+右列预览、逐个播放+背靠背对比、每条标 时长/曲线/形态/实现成本/出处、真实菜单数据、页内 selfCheck。

## 验收标准与测试计划

| 验收标准 | 层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 编译 0 error | 静态 | dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo | 0 错误 | 60s |
| AC2 分派纯逻辑单测全绿 | 单元 | dotnet test tests/WinQuick.Core.Tests --filter HoloEditFlow | 新增用例全绿 | 60s |
| AC3 原型 selfCheck 无脚本错误 | 原型 | node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-editflow-preview.html | 自检通过 | 30s |
| AC4–AC9 观感与全链路 | 用户实测 | 按 spec §5 checklist | 用户确认 | 用户侧 |

## 参考

- `docs/specs/holo-edit-flow.md`（approved，wireframe approved）
- `AGENTS.md` §3.5（原型硬流程）、§1（视觉归用户）、§4（令牌）
- 轮盘对照实现：`RadialRingVisual.EditPanel.cs`（重命名/移除面板）、`RadialWindow.HandleClick/HandleEscape/CheckLongPress`