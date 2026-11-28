---
slug: fix-editmode-click-expand-childarc
tier: S
status: approved
date: 2026-11-28
code-files: [src/WinQuick.App/Radial/RadialWindow.cs, src/WinQuick.Probes/M0/AddSectorProbe.cs, src/WinQuick.Core/Radial/PressReleaseGesture.cs, tests/WinQuick.Core.Tests/PressReleaseGestureTests.cs]
review: quick
---

# 变更单：轮盘设置模式（编辑态）下点分组扇区不切子环

## 现象
用户验收反馈：进入设置（`OverlayController.OpenSettings` → `RadialWindow.SetEditMode(true)`）后，
点轮盘上有子项的分组扇区，子环不切换 —— 表现为「点了没反应」。

## 根因（读码核实）
1. `RadialWindow.HandleLeftDown`：编辑态下按下任何真实项立即 `_pressBecameDrag = true` +
   `_view.BeginDrag(...)`（按下即拖拽，这是有意的：进编辑态之后不必每次再长按一秒）。
2. `HandleLeftUp`：`_pressBecameDrag` 为真**一律** `CommitDrag()` 后 return ——
   `HandleClick` 在编辑态对项的按下**永远不可达**；而 `CommitDrag` 对「没移动 / to == from」
   只静默返回，于是表现成点了没反应。
3. `HandleClick` 里本来就写着「编辑态下也照常展开 —— 要重排子环里的项，就得先进得去」，
   设计意图在，通路断了。
4. 原先的补位路径「悬停 200ms 自动展开子环」已按用户要求退休（b24317f），
   两路一断一拆，编辑态彻底没有切子环的方式。

该机制来自 f660446（2026-09-15），不是本轮回归，是既有缺口（本轮工作区改动未碰这段）。

## 改动
松手时用**移动距离**做最后判别（与 9-15 注释引用的安卓 touch-slop 语义一致）：

- 新增纯逻辑 `WinQuick.Core.Radial.PressReleaseGesture`：`Travel(...)` 与
  `IsClick(travelDips, slopDips)`（位移 ≤ 阈值算点击；拿不到抬起点则**不算**点击）。
- `RadialWindow.HandleLeftUp` 加一个带点位的重载：
  - `_pressBecameDrag` 且位移 ≤ `LongPressMoveSlopDips`（14 DIP，与长按取消同一阈值、同一取距离方式）
    → `_view.EndDrag()` + `_pressedIndex = -1` + `_pressBecameDrag = false`，再落到既有的
    `released != pressed` 等值检查之后走 `HandleClick(released)`；
  - 位移超过阈值 → 与原来一字不差：`CommitDrag()` 提交重排后 return。
- 真实事件 `OnMouseLeftUp` 现取一次抬起点传入；`ReleaseForProbe` 用调用方给的点位
  （探针不移动真鼠标，读 `_lastPointer` 会拿到按下时的旧坐标，那样永远判成「没动」）。
- 探针 `AddSectorProbe` 新增 5.7 节：编辑态原地松手点另一个分组 → 子弧换过去；
  对照：移过阈值再松手 → 子弧**不**换（拖拽不能被当成点击）。
- 叶项在编辑态点击仍无操作：`HandleClick` 的 `!_editMode` / 编辑态 break 守卫不动，不会误启动程序。

## 为什么不是无条件放行点击
拖拽的语义是「按下处 ≠ 目标格」。此时若照样走 `HandleClick(released)`，松开处的扇区就可能被
执行 —— 用户想移动图标，结果启动了程序。所以必须有一条客观的分界，`LongPressMoveSlopDips`
是现成且同义的（「手抖但不至于换项」），复用它而不是另立一个常数。

## 已知限制（如实登记）
- 长按进入编辑态后**原地**松手也会走到点击：这反而打通了「长按分组进编辑 → 松手展开子环 →
  拖子项」的完整工作流，按要求保留。
- 子环内的项在编辑态点击仍不做事（编辑支持两级以内），这是原有设计，本单不改。
- 位移在阈值边缘（14 DIP 上下）归哪一类取决于实际手抖，与长按取消的判定一致性优先于像素级精确。

## 验收标准
1. 设置模式下点有子项的分组 → 子环切换到该分组；
2. 设置模式下拖拽重排照常（松手出重排请求、不展开子环）；
3. 长按进编辑态后原地松手 → 展开该分组子环；
4. 非编辑态一切照旧（点分组展开、点叶项启动、按住挪开可反悔）；
5. 编辑态点叶项无反应（不启动程序）。

## 验证
- `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` → 0 error 0 warning
- `dotnet test --filter FullyQualifiedName~PressReleaseGestureTests` → 6 通过（含对照
  `ClickGate_OldUnconditionalCommitBehaviorFails`：旧行为下必红）
- 探针 `AddSectorProbe` 5.7 两条（正向 + 对照）：跑探针时由用户按需触发（AGENTS.md §1/§2）
- 行为项 1-5 归用户实测（AGENTS.md §1：观感/手感归用户）

## 回滚
`docs/changes/fix-editmode-click-expand-childarc.rollback.json`：`RadialWindow.cs` 与
`AddSectorProbe.cs` 应用前快照（base64）；`created` 列出的两个新文件删除即可。

## 验收

用户 2026-11-28 实测通过：验收标准 1-5 逐条过（设置模式点分组切子环、拖拽重排照常、长按原地松手展开子环、非编辑态照旧、编辑态点叶项无反应）。
