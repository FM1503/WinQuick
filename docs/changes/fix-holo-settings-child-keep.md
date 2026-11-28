---
slug: fix-holo-settings-child-keep
tier: S
status: approved
date: 2026-11-28
code-files: src/WinQuick.App/Radial/RadialWindow.cs
review: quick
---

# 变更单：SAO 面板堆进设置态子盘被关（任务 #40 + #41 并入）

## 背景
任务面板 WINQ #40（priority 1）与 #41（priority 2），需求原文同一条：
「SAO UI风格的形态没有适配设置流程，进入设置状态时子盘会关掉」。
用户 2026-11-28 批准并入本轮一并关掉。

## 根因（读码核实）
1. 进设置态唯一动到轮盘的调用：`OverlayController.OpenSettings` → `_radial.SetEditMode(true)`（OverlayController.cs:1012）。
2. `SetEditMode` → `ApplyMenu(_menu, editMode)` → `ApplyMenuCore`（RadialWindow.cs:342）分两条形态分支：
   - 轮盘：重建后走 `reopenChildArc`（RadialWindow.cs:403-410）按「重建前展开的是谁」重新展开子弧 → 子环保住；
   - 面板堆（HoloPanels/SAO）：RadialWindow.cs:348-359 直接 `ApplyHoloCore` → `HoloPanelView.Build` 全新视图，子盘开态 `_childParent` 从 null 起步 → 子盘当场关掉。
3. 面板堆不渲染编辑 UI：`HoloPanelView.Build` 不收 editMode 参数、整个文件无编辑态引用 —— 这次重建无任何可见增益，纯丢状态。

## 改动
`RadialWindow.ApplyMenuCore` 面板堆分支：切编辑态但菜单引用未变时跳过 `ApplyHoloCore`（`ReferenceEquals` 守卫），菜单真变了才重建；`_editMode`/`_menu` 照常更新。约 +7/−1 行（含「为什么跳过」注释）。轮盘分支一行不动。

菜单热重载不会被误伤：ResidentHost.OnConfigChanged 有内容签名守卫（ResidentHost.cs:674-675），内容没变根本不调 RebuildForMenu。

## 已知限制（如实登记，不在本单范围）
- 换肤（RebuildForSkin 面板堆分支直接走 ApplyHoloCore）与菜单内容真变更时的重建仍会收起子盘（轮盘形态这两条路走 reopenChildArc 会保住）—— 与本单修的「仅切编辑态」是不同触发源。
- 面板堆形态下长按拖拽/「＋」扇区本就不存在（无编辑 UI），跳过重建不损失任何编辑能力。

## 验收标准
1. SAO 形态：展开子盘 → 开设置 → 子盘保持展开；关设置 → 仍展开；
2. 反复进出设置多次，子盘状态稳定；
3. 轮盘形态行为不变（子弧照旧保留）；
4. 菜单内容真变时面板堆照常重建。

## 验证
- `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` → 0 error（timeout ≤120000ms）
- 行为项 1-4 归用户实测（AGENTS.md §1：观感/手感归用户）。

## 回滚
`docs/changes/fix-holo-settings-child-keep.rollback.json`（RadialWindow.cs 应用前快照，base64）。