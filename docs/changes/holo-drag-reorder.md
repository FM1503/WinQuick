---
slug: holo-drag-reorder
tier: S
status: approved
date: 2026-11-28
code-files: src/WinQuick.Core/Radial/PanelDragReorder.cs, src/WinQuick.App/Radial/RadialWindow.cs, src/WinQuick.App/Radial/HoloPanelView.cs, tests/WinQuick.Core.Tests/PanelDragReorderTests.cs
review: quick
---

# 变更单：面板堆（SAO/Holo 形态）设置模式下行拖拽重排

## 需求
用户原话：「SAO 形态不能像轮盘一样可以自由拖动调整选项顺序，面板没有直接的设置编辑能力」。
挑定范围 = **仅拖拽排序**（加项/建组/改名/删除不在本单；那类完整对齐以后要做，且按 AGENTS.md §3.5 先出 HTML 原型）。

## 能力规格
1. **入口**：只在设置面板打开（`_editMode == true`）且当前形态是面板堆时生效。非编辑态行为一字不变。
2. **可拖的行**：主盘分组行、子盘行。快捷盘永不可拖（散项列表，没有可对齐的顺序语义）。
3. **手势**：按住行 → 指针相对**行心**的位移 > `LongPressMoveSlopDips`(14 DIP)
   （与轮盘长按取消、松手点击判别同一把尺 `PressReleaseGesture.Travel`）→ 拖拽态；
   源行显示半透明蓝底强调（与悬停同色相），目标行反馈沿用既有悬停高亮。
4. **松手**：
   - 拖拽态 + 同面 + 目标行 ≠ 源行 → 事件 `ReorderRequested(parent, from, to)`，全为**原菜单下标**：
     主盘 `parent = -1`、`from/to = _mainIdx[源/目标显示行]`；
     子盘 `parent = _mainIdx[父项显示行]`、`from/to = 组内序号`。
   - 拖拽态 + 异面 / 盘外 / 同行 → 空操作，**且不回落成点击**（镜像轮盘 CommitDrag 的 to<0/from==to 空操作）。
   - 未达阈值 → 走既有 `HandleHoloClick`（含反悔等值检查）。
5. **编辑态点击守卫**：Quick 叶、Child 叶 = 无操作；Main 分组行仍 toggle 子盘；Main 叶（不进主盘）不涉及。
   非编辑态点击行为一字不变。
6. **复位**：松手、菜单重建（`ApplyHoloCore`）、`SetEditMode(false)`、指针离窗、`ResetInteraction`（停放/切形态）。
7. **上下文保持**：
   - 子行重排 → `ReopenChildArc` 的 holo 分支（原菜单下标 → 主盘显示行号 → `OpenChild`）；
   - 主盘行重排 → `ApplyHoloCore` 重建前按**记录值**记下开着的子盘（父项 MenuItemSpec + 子盘里拖的那一行），
     重建后按记录值相等找回新行号重开；找不到不开。

## 与既有语义的对齐（读码核实）
- `MenuEditor.Move` 是**插入**语义（RemoveAt(from)+Insert(to)，to 为移除后的下标）；
  `RadialRingView.Drag.cs` 的 `DragTargetSlot` 是目标格子本身（按下即 `= index`，同行松手回落到 from）。
  所以面板堆原样回传"目标行下标"，`MenuEditor` 侧无需任何改动 ——「拖到目标行 = 移到目标行的位置」成立
  （单测 `应用计划后_主盘顺序是插入而不是交换` 用最终顺序钉死，并与交换语义对照必不同）。
- `_mainIdx` 填充处（HoloPanelView 构造）：按下标遍历 `menu.Items`，有子项进主盘，按决策顺序追加 →
  **主盘显示行号 ≠ 原菜单下标**（散项被跳过）。故 Main 的 from/to 必须查 `_mainIdx`；
  Child 面父项同理，子行是组内序号（不过滤，构造时 `_main[ci].Children` 全量入子盘）。

## 改动
1. 新增 `src/WinQuick.Core/Radial/PanelDragReorder.cs`：`CanDrag` / `Plan` / `DisplayRowOf`（纯函数）。
2. `RadialWindow`：编辑态按下记录源行（含行心、原菜单下标、子盘父项凭据）；MouseMove 过阈值进拖拽态；
   松手 `EndHoloDrag` 分派；`HandleHoloClick` 编辑态守卫；`SetEditMode(false)`/`ResetInteraction`/
   `OnMouseLeave` 复位；`ApplyHoloCore` 重建后按记录值重开子盘；`ReopenChildArc` 补 holo 分支
   （轮盘分支一行未动）。离窗选「取消」而非 `Mouse.Capture`，理由见方法注释。
3. `HoloPanelView`：`_dragSource` + `SetDragSource` / `DragSource` / `RowBand` / `RootItemAt` /
   `OpenChildSpec` / `ChildItemAt`；`ApplyHover` 增加源行一支（源行与悬停行重合时按悬停画）；
   `ResetInteraction` 一并放下源行。拖拽源用同色相压不透明度的 `DragSourceFill`，**未引入令牌新值**
   （没有新增视觉规格，只是同一画笔的 α 变体；若用户觉得不够辨识，走原型再定，届时按 §4 入 tokens）。
4. 测试 `tests/WinQuick.Core.Tests/PanelDragReorderTests.cs`（9 项）。

## 已知限制
- 重排后子盘重开会走一次生长动画（`OpenChild` 现状），可接受。
- 无行位移跟随 / 插入间隙动画（v1：源行强调 + 既有 hover）。
- 拖出窗口松手 = 取消本次拖拽（不留残态）；窗口外没有任何"继续拖"的反馈。

## 验收标准
1. 设置模式拖主盘行换位，重启后顺序保持；
2. 拖子盘行换位，松手后子盘仍开着且顺序是新的；
3. 同行松手 / 拖到另一块盘上 / 拖出盘外松手 → 顺序无变化；
4. 设置模式点快捷盘行、点子盘行不启动程序；点主盘分组行仍展开/收起子盘；
5. 关设置后一切照旧（点叶项启动、按住挪开可反悔、非编辑态长按进编辑）；
6. 快捷盘的行拖不动。

## 验证
- `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` → 0 警告 0 错误；
  `src/WinQuick.Probes` 同 → 0 警告 0 错误。
- `dotnet test --filter "FullyQualifiedName~Holo|~Panel|~Reorder|~MenuEditor"` → 139 项全绿。
- 不做像素/采样核对、不启界面自查（AGENTS.md §1）。

## 回滚
`docs/changes/holo-drag-reorder.rollback.json`（RadialWindow.cs、HoloPanelView.cs 改动前快照，base64）；
新增文件直接删除即可回滚。

## 验收

用户 2026-11-28 实测通过：验收标准 1-6 逐条过（主盘/子盘重排落盘、无效落点无变化、设置模式行不启动且分组仍展开收起、关设置后照旧、快捷盘行拖不动）。
