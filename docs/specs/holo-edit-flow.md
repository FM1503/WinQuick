---
status: approved
wireframe: approved
slug: holo-edit-flow
date: 2026-11-28
review: required
ui-files:
  - preview/holo-editflow-preview.html
  - preview/_verify.mjs
code-files:
  - design/tokens.json
  - src/WinQuick.Core/Design/DesignTokens.cs
  - src/WinQuick.App/Radial/RadialWindow.cs
  - src/WinQuick.App/Radial/HoloPanelView.cs
  - src/WinQuick.App/Hosting/OverlayController.cs
  - tests/WinQuick.Core.Tests/HoloPanelViewTests.cs
  - tests/WinQuick.Core.Tests/HoloEditFlowTests.cs
---

# 面板形态（SAO）编辑流程适配——右键设置菜单 + 长按进编辑态

## 1. 需求规格

### 背景与脉络

任务 WINQ #40/#41 验收（2026-11-28）暴露：SAO 面板形态缺「设置流程」的另一半——
`docs/specs/radial-holo-panels.md:91`（Q-A 裁决，2026-11-23 用户）原文「编辑态等旧功能在旧形态上不受影响，面板形态下的编辑语义另行立项」；
`:59` 记「编辑态/长按：面板形态下的重命名/拖拽重排语义重新设计，不在本期」。本单即该立项，由两轮用户访谈（2026-11-28）收口。

验收暴露的两条症状（用户原话）：

- 「子盘选项右键无法显示设置菜单，右键时子盘直接关闭了」——面板堆右键被 r2c-c1b 一刀切接成 `DismissRequested`（RadialWindow.cs `OnMouseRightDown` 面板堆分支）；
- 「左键长按无法进入设置模式」——面板堆按下分支不启动长按计时器（RadialWindow.cs `OnMouseLeftDown` 注释「长按进编辑不在本批，不启动计时器」）。

### 用户已裁决的范围（两轮访谈，2026-11-28）

| 决策点 | 结论 |
|---|---|
| 右键菜单内容 | 对齐轮盘：重命名（输入框）+ 移除 |
| 本期能力档 | 菜单 + 长按进编辑态 + 编辑态内「＋添加」；拖拽重排后置立项 |
| 右键语义 | 行上=菜单；空白/盘外=关闭整棵（推翻 r2c-c1b 一刀切） |
| 移除确认 | 直接移除（对齐轮盘 `ResidentHost.OnSectorEditRequested` 现状） |
| 编辑态退出 | Esc 分层退出、编辑态下点空白先退编辑态（对齐轮盘） |
| 编辑态点叶项 | 不执行，防误启动（对齐轮盘 `HandleClick`） |
| 长按时长 | 沿用现有 `Interaction.LongPressMs` 令牌（=1000ms，下限 400ms） |
| 线框基线 | 方案甲：行旁浮层菜单 + 行尾编辑控件（用户 2026-11-28 挑定） |

### 功能需求

- **FR1** 右键主盘行/快捷盘行/子盘行 → 弹该行设置菜单（重命名/移除）；动作复用现有 `SectorEditRequested` 事件链（RootIndex/ChildIndex 语义与轮盘一致，`HoloPanelView.MenuIndex` 提供行→原索引映射，与 `HandleHoloClick` 同构）。
- **FR2** 右键空白/盘外 → `DismissRequested` 关闭整棵（现状保留）。
- **FR3** 左键长按行 ≥ `LongPressMs` → 进入编辑态（复用 `_editMode` 单一真源，接入既有 `_pointerPoll`→`CheckLongPress` 计时路径）。
- **FR4** 编辑态呈现按原型挑定档；编辑态内出现「＋添加」入口，复用现有 `AddItemRequested`/`AddGroupRequested` 链（添加程序…/新建分组…）。
- **FR5** 编辑态下左键点行不执行（子盘行同理）。
- **FR6** Esc 分层：编辑态先退编辑态，再按才关覆盖层（`HandleEscape` 面板堆分支扩展）。
- **FR7** 编辑态下左键点空白先退编辑态，再点才关闭。
- **FR8** 非编辑态既有行为零变化：点行=启动、点分组行=展开/收起、子盘开关、右键空白=关闭。
- **FR9** 轮盘形态零变化（改动限 `_holo` 分支/面板堆渲染层；轮盘分支一行不动）。

### 非功能需求

- **NF1** 观感参数（菜单尺寸/编辑态标记/时长）一律走 `design/tokens.json` 令牌，不写死代码。
- **NF2** 动画开关关闭（`MotionPreference`）时相关时长归零，功能仍可用。
- **NF3** 菜单/编辑视觉跟随当前皮肤（自绘档）。
- **NF4** 不留常驻每帧钩子（M6 底线）；不新建顶层窗口（`docs/z-order-architecture.md` 纪律）。

## 2. 调研结论与来源

1. Microsoft《Menus and context menus》（learn.microsoft.com/en-us/windows/apps/develop/ui/controls/menus-and-context-menus，updated 2026-10-13）：「Context menus … Are attached to a single element and display secondary commands. **Are invoked by right clicking** (or an equivalent action, such as pressing and holding with your finger).」「Menus and context menus are for organizing commands and saving space by hiding those commands until the user needs them.」
2. Microsoft《Touch interactions》（learn.microsoft.com/en-us/windows/apps/develop/input/touch-interactions，updated 2026-07-14）：「**Press and hold** to access a menu of secondary, contextual commands」「Feedback should be immediate on touch down」「Visual feedback should convey possible outcomes before the user commits to an action」；命中目标 ≥40×40 epx。
3. Microsoft《Menu flyout》（learn.microsoft.com/en-us/windows/apps/develop/ui/controls/menus，updated 2026-10-14）：图标只为常见/标准命令提供，「Cryptic icons aren't helpful, create visual clutter, and prevent users from focusing on the important menu items.」；light dismiss：点外部关闭且该次点击被吸收、不穿透下层。
4. Microsoft《Flyouts》（learn.microsoft.com/en-us/windows/apps/develop/ui/controls/dialogs-and-flyouts/flyouts）：「Use a context menu for contextual actions related to a UI element」；破坏性操作不得由 light dismiss 触发。
5. Apple HIG《Context menus》：页面为 JS 渲染，抓取不到正文——**不引用**（如实登记，不以记忆冒充来源）。

**已知差异（记录在案，不改）**：微软把「按住」等价为唤起右键菜单；本项目既定分工是「右键=菜单、长按=进编辑态」，用户两轮访谈明确选择保持。桌面鼠标为主输入。

## 3. 技术方案（结构层；视觉形态待原型挑定）

- **右键分派**：`OnMouseRightDown` 面板堆分支改 `HitTest`：命中行 → 发菜单请求事件；未命中 → `DismissRequested`（FR2）。
- **事件链零新建**：菜单动作 → 现有 `SectorEditRequested`；添加 → 现有 `AddItemRequested`/`AddGroupRequested`；上层 `ResidentHost.OnSectorEditRequested`/`MenuEditor` 不动。
- **长按**：`OnMouseLeftDown` 面板堆分支启动轮盘同款计时（`CheckLongPress` 判定位与令牌共用）。
- **编辑态**：渲染层读 `_editMode` 画候选视觉 +「＋添加」入口；`_editMode` 仍是控制器↔窗口状态机单一真源（r2c-c1d P1 教训，不得吞）。
- **退出分层**：`HandleEscape` 面板堆分支扩为「编辑态→退编辑态；子盘开→收子盘；否则关闭」；`HandleHoloClick` 盘外分支按 FR7 分层。
- **可测接缝**：右键分派决策/编辑态点击屏蔽/Esc 分层抽成内部方法或 `ForProbe` 接缝（与既有同档），纯逻辑进单测。

**候选形态（HTML 原型呈现，逐个标 时长/曲线/形态/实现成本/出处）**：

- 右键菜单：A 系统 MenuFlyout 质感（成本低，原生 light-dismiss/键盘导航，不随皮肤）／ B 自绘皮肤跟随小面板（复刻轮盘 EditPanel 观感，成本中）／ C 行内展开条（结构变体，成本中高）。
- 编辑态呈现：① 行尾控件（＋/⋯ + 行微亮）／ ② 盘底部「＋添加」行（结构变体）／ ③ 编辑皮（虚线框+角标，成本高）。

原型按 AGENTS.md §3.5 硬流程执行：单文件、双击即开、无依赖；复刻真实几何与参数；左列选项+右列预览并排；左列每项只画轮廓的小缩略图；可逐个播放、可背靠背对比；真实菜单数据（自 `%APPDATA%\WinQuick\menus.json` 抄）。

### UI 数据表（真实几何，原型必须复刻）

| 项 | 值 | 来源 |
|---|---|---|
| 单位系 | 860 × 600 单位 | `HoloPanelView.StackWidthUnits/StackHeightUnits` |
| 窗口 | 740 DIP 方窗；面板堆画布 740 × 516.3 DIP（740×600/860） | `design/tokens.json` radius.windowSize；`ApplyHoloCore` 换算 |
| 主盘 | 宽 320、行高 34、题带高 30 | `PanelStackLayout.MainWidth/MainRowHeight/HeadHeight` |
| 子盘 | 宽 300、行高 30 | `PanelStackLayout.ChildWidth/ChildRowHeight` |
| 快捷盘 | 窄宽 190 | `PanelStackLayout.NarrowWidth` |
| 字号 | 标签 15、题带 12.5（单位系 px，×scale 落屏） | `HoloPanelView.LabelFontPx/TitleFontPx` |
| 长按时长 | 1000ms（下限 400ms） | `design/tokens.json` interaction.longPressMs |

## 4. 测试计划（TDD，五列）

| 验收标准 | 层级 | 命令 | 预期输出 | 预计耗时 |
|---|---|---|---|---|
| AC1 编译 0 error | 静态 | `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` | 0 错误 | 60s |
| AC2 分派纯逻辑单测全绿（右键命中→菜单请求／空白→关闭／编辑态点行不执行／Esc 分层） | 单元 | `dotnet test tests/WinQuick.Core.Tests --filter HoloEditFlow` | 新增用例全绿 | 60s |
| AC3 原型页内 selfCheck 无脚本错误 | 原型 | `node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-editflow-preview.html` | 自检通过、无 page error | 30s |
| AC4–AC9 观感/手感/全链路 | 用户实测 | 按 §5 checklist 逐条 | 用户确认 | 用户侧 |

表外测试禁止执行（AGENTS.md §2：只跑针对改动的那一点）。

## 5. 验收 checklist

- [ ] AC1-SA 右键行出菜单，重命名改名写回 menus.json 生效
- [ ] AC2-SA 移除直接删，热重载后该行消失
- [ ] AC3-SA 右键空白/盘外 → 整棵关闭
- [ ] AC4-SA 长按行（1000ms）→ 编辑态视觉出现
- [ ] AC5-SA 编辑态「＋添加」全链路（添加程序…/新建分组…）可用
- [ ] AC6-SA 编辑态点行不执行；Esc/点空白分层退出
- [ ] AC7-SA 非编辑态行为零变化
- [ ] AC8-SA 轮盘形态零变化
- [ ] AC9-SA 换肤后菜单/编辑视觉跟随；动画关闭时功能可用

## 6. 线框（wireframe: approved——方案甲，2026-11-28 用户挑定）

```
方案甲 · 行旁浮层菜单 + 行尾编辑控件

 SAO 面板堆
 ┌───────────────────────────────┐
 │ 主盘                          │
 │ ┌─────────────────────┬────┐ │
 │ │ ▦ 分组一             │ ＋ │ │ ← 编辑态：行尾控件、行微亮
 │ │ ▦ 分组二             │ ＋ │ │
 │ └─────────────────────┴────┘ │
 │        ↘ 右键行               │
 │         ┌──────────────┐     │
 │         │ ✎ 重命名      │     │ ← 菜单：行右侧浮层
 │         │ 🗑 移除        │     │    （系统质感/自绘皮肤二选一由原型挑）
 │         └──────────────────┘ │
 │ 快捷盘 │ ▤ Chrome        │   │
 │ 子盘   │ ▤ 子项A         │   │
 └───────────────────────────────┘
```

结构备选（原型中可对比，若用户改选则本节线框需重新批准）：乙=行下展开+底部添加行；丙=行旁浮层+底部添加行。