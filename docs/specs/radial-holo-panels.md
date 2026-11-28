---
status: approved
wireframe: approved
slug: radial-holo-panels
date: 2026-11-23
review: required
ui-files:
  - preview/holo-panels-preview.html
code-files:
  - design/tokens.json
  - design/skins.json
  - src/WinQuick.Core/Radial/PanelLayout3D.cs
  - src/WinQuick.Core/Radial/HoloTextFit.cs
  - src/WinQuick.Core/Radial/PanelStackLayout.cs
  - src/WinQuick.Core/Radial/HoloMotion.cs
  - src/WinQuick.App/Radial/HoloPanelView.cs
  - src/WinQuick.App/Radial/RadialWindow.cs
  - src/WinQuick.App/Radial/SkinPanel.xaml
  - tests/WinQuick.Core.Tests/PanelLayout3DTests.cs
  - tests/WinQuick.Core.Tests/HoloTextFitTests.cs
  - tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs
  - tests/WinQuick.Core.Tests/HoloPanelViewTests.cs
---

# 全息面板堆：轮盘呈现形态的 3D 更迭（调研 → 原型 → 挑定）

## 0. 需求脉络（三轮方向的沉淀）

1. radial-advanced-motion（弹簧/拖尾/磁吸等八方向）：用户实操后全数否决——「我要的是全新的 3D 动态效果」；
2. radial-sao-holo-3d（给轮盘加 3D 相机与全息材质）：用户判定「不是这个」——「我要另一种**和轮盘完全不同的表现形式**的 3D 效果」；
3. 形态定向问答（2026-11-23）：选定 **A 全息面板堆**（SAO 系统菜单本尊：悬浮在空间的矩形发光面板），
   交互语义**保留**（热键唤出、悬停选中、点击启动）——「可以改交互」被否决。

## 1. 关键调研结论

| # | 结论 | 出处 |
|---|---|---|
| S1 | SAO 游戏/动画 UI 是**预计算透视美术**：面板本身是固定倾角的梯形/平行四边形 2D 图形 + 扫描线 + 对角括号边角装饰，非实时 3D 引擎渲染 | 系列 UI 通识（本轮 wiki 抓取超时，如实标注）；**原型将证明该结论的观感成立性** |
| S2 | 对本项目的直接推论：WPF 可用「3D 数学算投影、2D 图形画结果」实现面板堆——面板几何=梯形 Path、条目位置=透视系数预计算、**文字保持 2D 渲染（全程清晰）**、命中=预计算梯形区域的多边形包含判定。无 Matrix3DProjection、无位图特效、不动窗口结构 | 本项目 M0/M9 分层窗口实测边界；由 S1 的「预计算」性质推出 |
| S3 | 悬浮多面板的深度语言：子面板从侧后方展开、各面板固定微异角（不同 rotateY）、层间辉光连接线 | SAO 界面语汇 + Apple 803 Spatial Consistency（进出对称、路径可预测） |
| S4 | 列表型悬浮面板必须解决「一屏放不下」：12 个一级项竖排超高 → 面板条目分双列 或 主面板只放分组、二级全走子面板（SAO 自己的做法是分屏） | 原型双档实操判定 |

**SAO 面板形态要素拆解**（原型逐项可开关）：
- Q1 面板本体：半透明发光矩形，梯形透视（上窄下宽/左近右远），对角括号边角、边缘亮线、水平扫描线；
- Q2 浮现：光点→竖向展开（scaleY 0→1 + clip 从中心线展开）+ flicker 两闪 + 条目逐行点亮（从上到下 30–40ms）；
- Q3 子面板：悬停分组项 → 侧后方面板展开（从主面板边缘斜着翻出，rotateY 异角），与主面板之间一条连接光带；
- Q4 选中：条目行=高亮滑入 + 左侧亮棒 + 图标微放大；**不再是扇区填充**；
- Q5 视差：鼠标移动→各面板按深度微移（近多远少），静止态保持预计算倾角（无持续动画）；
- Q6 收散：条目反向熄灭 + 面板向中心光点塌缩；
- Q7 底部状态条：选中项名称 + 路径小字（SAO 面板下方那一条），兼作「这是什么」的防误启动提示。

## 2. 技术方案（挑定后细化）

1. **`PanelLayout3D`（Core 新，纯函数）**：输入（面板世界坐标尺寸/倾角/深度、相机参数、条目表）→ 输出（每条目屏幕多边形 + 文本基线 + z 序）。全部可单测：梯形面积、近大远小系数、命中包含判定（点在多边形内）、层级叠放序。这就是 S2 的数学层，也是原型与产品的**同源公式**（原型 JS 版与本类逐式对照，同前两轮的 selfCheck 纪律）。
2. **`HoloPanelView`（App 新）**：与 `RadialRingVisual` 并列的呈现实现——同样的对外契约（Show/Hide/SetHover/启动回调/子环展开回调），内部由 Path（梯形面板）+ 2D 文字/图标 + 动画通道组成。现有热键/队列/配置/皮肤体系不动。
> 2026-11-24 R2a 勘定偏差登记：实测 RadialWindow↔RadialRingVisual 耦合 132 处调用/40+ 成员（扇区特有语义与探针面占大头），「同样的对外契约」并列替换成本大于收益——面板堆改为独立呈现路径，RadialWindow 仅在顶层接缝分流（形态=面板堆时不构建扇区视觉；分流点清单见 docs/tasks/radial-holo-panels-r2a.md）。
3. 形态体系决策（2026-11-24 用户拍板，c/q 两轮实操后）：面板堆作为 `RingForm` 第 5 种形态（与饼/圆角/花瓣/刻度盘并列可切），**默认仍为轮盘**；关联标示整体否决——面板堆**不实现任何连接线/标示**，子盘直接悬浮展开；渲染走预计算版（=原型「产品路线」档）；皮肤基调 M4 白金（tokens 接线见后续轮）。
4. 皮肤体系衔接：全息材质并入 tokens 颜色键（面板底/边角/扫描线可随皮肤翻转），「全息蓝」作为新皮肤或默认深色上的可切换材质层（原型定观感）。
5. 编辑态/长按：面板形态下的重命名/拖拽重排语义重新设计，**不在本期**（原型只读交互）；spec 记为后续单。
6. 无障碍：系统关动画=直接落定；读屏不适用（工具类界面，与现状一致）。

## 3. 原型（preview/holo-panels-preview.html，CSS 3D 复刻「预计算透视」的两版）

- 全屏沉浸延续上轮定稿：右浮层 ☰ 档位（Q1–Q7 逐项开关 + 布局档 + 异角幅度 + 相机倾角 + 色相）；
- **布局双档**（S4）：a) 主面板双列 12 项；b) 主面板 4~6 分组 + 全子面板（SAO 分屏做法）——悬停展开验证哪种不挡鼠标路径（面板堆最大的交互风险：**子面板展开方向与鼠标行进路线打架**）；
- 现状轮盘对照按钮（v1.2.0 平面盘）——确认「完全不同的表现形式」跨到位；
- 「CSS 真 3D 版」与「预计算梯形版」切换：两版观感差距由用户实操判定（这是产品最终形态的选定，不再是「折扣容忍」）；
- 交互全流程可玩：悬停条目→子面板翻出→悬停子项→高亮；空格=重播浮现/收散；
- selfCheck：PanelLayout3D 数学的 JS 同源断言（透视系数、梯形命中、z 序、双列换行数）、对照档可失败性；`node preview/_verify.mjs` 可跑。
- 线框（原型页）：

```
┌──────────────────────────────────────────────┐
│                              ☰ 档位浮层      │
│                                              │
│    ╔══════════╗                               │
│    ║ ▸ 回收站 ║╲        ╭───────────╮          │
│    ║ ▸ 项目   ║ ╲      │ 新建文档   │ ← 子面板 │
│    ║ ▸ 开发   ║──光带──│ 工单系统   │  异角悬浮 │
│    ║ ▸ 办公   ║ ╱      │ 项目归档   │          │
│    ║ …       ║╱       ╰───────────╯          │
│    ╚══════════╝                               │
│    ── 底部状态条：选中项 · 路径 ──              │
│                                              │
│   [布局 a 双列 | 布局 b 分屏] [CSS真3D|预计算] │
└──────────────────────────────────────────────┘
```

## 4. 开放问题（审批时一并裁决）

- **Q-A 形态关系**：**已裁决（2026-11-23 用户）**——面板堆作为 `RingForm` 第 5 种形态「全息面板」与饼/圆角/花瓣/刻度盘并列可切，保留回退；编辑态等旧功能在旧形态上不受影响，面板形态下的编辑语义另行立项。
- **Q-B 档位取舍**：原型实操后定——布局 a/b、真 3D/预计算版、异角幅度等。

## 5. 验收 checklist

- [ ] 原型实操：「和轮盘完全不同」成立；子面板展开不与鼠标路径打架；两版（CSS/预计算）观感差距用户接受其一。
- [ ] PanelLayout3D 纯函数单测锁数学；命中/布局/z 序确定可复现。
- [ ] 实机：文字全程清晰（预计算版无投影）、帧率不劣于现状（perf-probe）、crash.log 干净。
- [ ] 交互回归：唤出→悬停→启动全链路 + 编辑态/长按在 Q-A 定稿后补设计。

## 6. 非目标

- 不实时 3D 引擎（无 Matrix3DProjection 常驻、无位图特效）；本期不做编辑态与启动队列在面板形态下的重设计；不做音效。
## 7. 五连修记录（2026-11-25，任务 WINQ #20–#24）

本轮是用户实操后的缺陷修复，不改形态方向，只改几何与动效细节。变更单 `docs/changes/radial-holo-panels-fit-fix.md`。

| # | 问题 | 根因 | 修法 | 影响面 |
|---|---|---|---|---|
| 20 | 标题题带与盘体不贴（四角悬在切角外、两侧有缝） | 题带是直角四边形，盘体是切角八边形 | 新 `PanelLayout3D.HeadBandQuad`，与 `ChamferQuad` 共用 `ChamferF`；标题起点改取题带外沿 | 三面的盘体层；行带与命中的四边形语义不变 |
| 21 | 子盘生长动画期间是直角，落定才变倒角 | 生长多边形逐帧写的是四角整轮廓 | 起点与每帧都套 `ChamferQuad` | 仅生长通道；终形与盘体逐点重合 |
| 22 | 快捷盘左缘整条在画布外 | 快捷盘心 82、半宽 95，tilt 放大后左缘 −14.2 | 新 `FitLeft`：放不下才整堆右移，挑定档常量不动 | 三面整体位置；缘距保持 |
| 23 | 子盘里长标签被截断 | 计划层 >7 项双列（每列 ≈100 单位）+ 标签宽写死 150 | 子盘恒单列、宽 300；标签宽按行带实宽 | 子盘几何与行层文字；双列能力保留在 RowQuad 层 |
| 24 | 入场两闪观感不好 | 原型 steps(1) 两闪折成离散关键帧 | 删六帧表与 flicker 令牌，改连续淡入 | 仅入场透明度通道 |

**与原型（preview/holo-panels-preview.html）的差异登记**：#23 有意背离原型「>7 项双列」的挑定档——
真实菜单是长英文标签，双列必然截断，用户 2026-11-25 验收口径是「无截断」。#22 的修法同样不改原型的
挑定档常量，只在越界时平移。

**仍开放**：S4 的「一屏放不下」结论在子盘恒单列后靠「高盘 + 纵向夹取」承担；项数继续增长（>18 项）时
子盘高度会超过 600 可用区，届时需要分页或滚动（本批未做）。

## 8. 文字贴合 / 间距 / 生长标题：挑定与实现（2026-11-26，L 级）

本节承接 §7 的五连修，是**文字与间距**这一面的落地记录。原为 M 级变更单
`docs/changes/radial-holo-panels-textfit-impl.md`，因体量（新 Core 模块 + 视图文字路径重写 +
跨模块计划层/生长动画）按判据实属 **L 级**，经主会话纠偏后并入本规格；变更单五件套（正文、
lint-report、test-report、rollback）随本节并入而删除，账面内容在本节完整保留。

**用户挑定原话（2026-11-26，AskUserQuestion）：「a1+b2+c1」**，规格样机 `preview/textfit-preview.html`：

| 档 | 含义 | 落地刀 |
|---|---|---|
| **a1** | 标签/标题**逐字投影贴合**盘面（近大远小 + 基线随行扇张） | 刀一（当日完成，103 测全绿） |
| **b2** | 子盘**缘距 8 单位**（近乎贴边）+ 夹取顺序「先保缘距、后裁余量」 | 刀二（同日完成） |
| **c1** | 子盘**生长期间题带跟着长 + 标题淡入** | 刀二（同日完成） |

刀二完成时本机目标测试 **108 项全绿**。本规格的 Core 公式与原型 `projScaleAt / dSdLx / dXdLx /
dYdLx / placeBox(a1 分支)` 逐式一致；产品代码与原型不共享代码，一致性靠下文单测钉死。

### 8.1 刀一（a1）：逐字投影的结构与公式

**结构（两阶段，与原型同构）**。原型第一版被判负的根因是**结构错**：流式布局的文字盒逐字套矩阵，
原点与推进必然乱。a1 改为：

1. **阶段 1 布局**：在盘局部系（u∈[−w/2,w/2]、v∈[−h/2,h/2]，原点=盘心）里，从行带左缘起按
   **实测字宽**逐字累加，得到每字的局部区间 `[lx0, lx1]`；相邻字共用一条边。
2. **阶段 2 投影**：把局部区间两端投到屏幕，差就是屏幕字宽；旋转角取该字中点的 `atan2(dY/dX)`。
   每个字是一个「Canvas 宿 + TextBlock + 单个 MatrixTransform」。

```
z(lx) = z0 − lx·sinθ          ← 与 PanelLayout3D.PanelQuad 的 zR = z − hw·sin r 同式
s(lx) = 900/(900 − z)
X = px + lx·s,  Y = py + ly·s
ds/dlx = −sinθ·s²/900         ← 唯一真源 DSdLx
dX/dlx = s + lx·ds/dlx        hS（水平推进比）
dY/dlx = ly·ds/dlx
angle  = atan2(dY/dlx, dX/dlx)

每字：lx0/lx1 = 局部左右边（共享边）
      X = (X(lx0)+X(lx1))/2, SX = (X(lx1)−X(lx0))/(lx1−lx0), SY = s(mid), Angle = angle(mid)
      Matrix = [cos·SX·scale, sin·SX·scale, −sin·SY·scale, cos·SY·scale, X·scale, Y·scale]
```

**反号坑**（原型 review R1 P1）：`z` 必须**减** `lx·sinθ`。写成加号时左缘 0.9588 / 右缘 1.0395
（方向反了），观感是「字朝反方向扇」。单测 ②（方向判别）与 ③（扇张符号表）会在反号时同时变红。

#### 8.1.1 与原型 a1 的口径差异（有意分歧，各一条）

| 项 | 原型 | 产品 | 为什么 |
|---|---|---|---|
| 测量失败 / 越界 | `throw`（为了在页内自检里打红） | 该标签**整行退回水平排布**，Debug 输出记一行 | 用户桌面上不能因为一行字的宽度让热键失灵。回退粒度是整行：半行投影半行平贴会两截对不齐 |
| 逐字数量 | 无上限 | **> 40 字的标签整行不投影**（退回水平） | 分层窗口每帧要把整棵树读回合成，逐字元素数随标签长度线性增长。40 已远超实际最长标签（实测最长 26 字） |

补齐口径（同样照原型）：**放不下整行**时（连一个字都放不进可用宽）同样整行退回水平——
原型是「超出右界不画」，产品这里水平路径的 `MaxWidth + CharacterEllipsis` 给出省略号，语义一致。

#### 8.1.2 台账差异（实测）

- **悬停换色**：原型逐字后只改颜色（正是「贴住了」的含义）。产品原来 `_rowTexts[i]` 一行一个 TextBlock，
  逐字后一行变 N 个，改用 `_rowTextStart` 前缀和按行切片；行间**不**统一字重（▸ 本来就比标签轻）。
- **图标**：未改图标形状（位图/圆底仍按平贴画在 `band[0].X+8, midY−12`）。图标的横向尺度和
  文字贴合不是同一件事，等用户在实操里判完文字再决定要不要动。

#### 8.1.3 角度实测（主盘 6 行，w=320、tilt=14°、行高 34）

视图里逐字矩阵读出的旋转角（首字，每行四个字同角）：

```
行0  1.188   行1  0.663   行2  0.139   行3 -0.386   行4 -0.910   行5 -1.435
```

Core 公式同参数直接算：`1.186 / 0.662 / 0.139 / −0.385 / −0.909 / −1.432`
（视图值略大是矩阵里 `sin(SX·scale), cos(SX·scale)` 的合成角，SX≠SY 时与解析角有 1e-3 量级差）。

符号表与量级：顶行 > 0（基线朝右下）、中点行 ≈ 0、底行 < 0（朝右上），自上而下线性递减。
与原型 `Rows −140.5 / +137.5` 的 1.71° / −1.96° 同量级（原型的行 v 范围更深，绝对值更大）。

### 8.2 刀二：b2（缘距 8 + 夹取顺序）+ c1（生长题带 + 标题淡入）

刀二**不动刀一的成果**（`HoloTextFit.cs`、`DrawRows` 逐字矩阵、`holoTextFit` 令牌原样）。
规格样机：`preview/textfit-preview.html` 的 b2 档（`gapOf` 的 `b2→8`）与 c1 档
（`drawChild` 的生长期分支 + `headBandQuad(mid, HEAD/L.ch, CHAMFER)` + `titleAlphaAt`）。

#### 8.2.1 为什么改夹取顺序

刀二之前 `FitChild` 把余量一起算进越界量（`overX = 盘右缘 + reserve − 860`），然后整块左移。
`PanelGap` 从 40 收到 8 之后子盘本来就近得多，这套旧序会把它再往左推（实测这一档要推 19.02 单位），
用户挑的「近乎贴边」被推成「压进主盘」。

**新阶梯（横向）**：

| 档 | 条件 | 动作 |
|---|---|---|
| 一 | `盘右缘 + reserve ≤ 860` | 不动（`Assert.Same`：连对象都不换） |
| 二 | 盘体放得下、余量放不下 | **只裁余量**（`granted = 860 − 盘右缘`，裁到 0 为止），盘体一个单位都不挪 |
| 三 | 盘体也放不下 | 挪盘体自身越界量；左移上限 = 主盘右缘 − `PanelGap`（再往左就是把子盘压进主盘） |

#### 8.2.2 纵向裁决（2026-11-26，主会话）——**纵向维持余量优先（旧序），已裁决保持**

**理由**：缘距冲突只在横向存在（子盘左边顶着主盘右缘，是唯一「贴边」的那条边）；纵向若也裁余量，
贴底行的子盘会带着 23 单位落影整段落到画布底缘之外，比横向裁掉一点余量更难看。

（原条目以「待你确认」挂在此处，主会话 2026-11-26 裁定后改为「已裁决保持」，实现维持旧序未改。）

#### 8.2.3 b2 的已知副作用（可接受观感，如实记账）

b2 之后子盘的**落影右缘、下缘部分出画布**——真实菜单「苹控」10 项那一档，横向余量从 31.83 裁到
19.02（落影最外层在 18×1.5=27 的位置，右端约 8 个单位落在窗外）；纵向余量给满，没有裁。
这是用户挑「近乎贴边」的必然代价：盘体必须优先留在画布内、缘距必须保住，落影就是唯一还能让位的东西。

**实测（默认 main=8 / quick=4 / child=10、第 6 行展开）**：

```
名义缘距（PanelGap）           8
实测缘距（子盘左缘中点所在 y） 12.292  ← 与 40 档在同一 y 上是 20.29，互差 8×透视比
子盘盘体投影右缘              840.98（< 860，b2 下本来就在画布内）
盘体放不下时的 leftMove       0
子盘心                          673.00（= 355+160+8+150）
```

#### 8.2.4 c1：生长题带 + 标题淡入的公式与原型对应

原型渲染分支（`drawChild`，`growT < 1` 时）：

```js
const mid = growthQuad(rowQ, cq, growT, true);            // growT 已由 growProgress 缓动
svgEl("polygon", { points: chamferQuad(mid, CHAMFER) … }); // 盘体
const hb = headBandQuad(mid, HEAD / L.ch, CHAMFER);        // ← c1 的题带
drawTitle(hb, mid);                                        // ← 标题：α = titleAlphaAt(growT)
```

产品同构（`HoloPanelView`）：

```
p_raw  = elapsedMs / HoloChildMorphMs                      ← 线性原始进度（喂 α）
t_geo  = EaseOutCubic(p_raw)                               ← 缓动后的进度（喂几何）
quad   = LerpQuad(from, to, t_geo)                         ← from = 主盘行带 0.92..0.998（已补视差差）
体     = ChamferQuad(quad, ChamferF)                        ← 生长盘体（原有）
题带   = HeadBandQuad(quad, HeadHeight / spec.Height, ChamferF)  ← 新增（同帧、同一 quad）
α      = clamp((p_raw − 0.4) / 0.6, 0, 1)                   ← TitleAlphaAt
标题字 = HoloTextFit.Layout(…, 题带 A 点 + 6 锚, 题带中线 v, …)  ← 与静态 DrawBody 同一条路径
```

**t=0.6 六顶点（实测，单位系；`e = easeOutCubic(0.6) = 0.936`）**：

```
A ( 449.947, 218.954)   ← 题带左上外沿（标题锚在这里 +6）
B ( 591.507, 229.853)   ← 右上外沿
C ( 593.046, 265.280)   ← 右下
D ( 517.574, 261.057)   ← 右侧收口
E ( 450.723, 254.376)   ← 左侧收口
F ( 449.111, 236.865)   ← 左下
```

与 `HeadBandQuad(LerpQuad(from, to, 0.936), 30/Height, 0.05)` 逐点相等（单测 `Near` 到 1e-6）；
与终形题带的 A 点差 21.36 单位——「没跟着长」的实现会停在终形，这条差就是判别位。

**标题 α 端点**：α(0.4)=0、α(0.5)=1/6、α(1)=1；生长期间 α 用**线性**原始进度（不是缓动后），
否则那 0.6 一段会被压成几帧、读成「一闪而出」。

**落定无跳变**：`FinishMorph` 同一帧做三件事——摘生长题带、摘生长盘体、`DrawBody` 落真盘体。
终帧题带顶点与 `DrawBody` 的题带顶点逐点相等（单测断言 6 点 `Near`），落定后 body 层只剩
一块题带（按 `HeadFill` 判唯一）。

**动效关**：`MotionOn=false` 或 `HoloChildMorphMs≤0` 时 `OpenChild` 不调 `StartMorph`，
走的仍是瞬现全就位路径（`DrawPanel`），c1 的题带/标题完全不在场。

#### 8.2.5 逐帧重排 + 同帧摘宿（L 级复审两条 P1 的修复，2026-11-26）

复审报告：`docs/specs/radial-holo-panels.review-report.json`（P1×2，均在生长标题路径）。

**P1-1 逐帧标题重排**。旧实现只在 `StartMorph` 用 **t=0 的题带**排一次标题，之后从不重排——
`DrawProjectedTitle` 的局部系取自子盘 spec，`labelX0` 会落到子盘半宽之外（默认档约 −174 < −150），
字于是停在「悬在盘左缘外」的位置直到落定才跳进题带。修法：

- `TitleAnchor(px, halfWidth, depth, sinTheta, height, head)` 成为**唯一锚点真源**（静态 `DrawBody`
  与生长 `ReflowMorphTitle` 同走它）：起点 = `(head[0].X + 6 − px) / sLeft`，右界 = `(head[1].X − px) / sLeft`。
- `SetMorphPoints` 写完题带顶点后**同帧**调 `ReflowMorphTitle()`：按当帧 `head` 重跑 `HoloTextFit.Layout`
  并覆写各宿的矩阵/落点，只改属性、不新建元素（每帧新建元素＝每帧一次小 Rebuild，M6 否决）。
- `HoloTextFit.Layout` 新增 `GlyphOverflow` 档：`Throw`（标签路径，原行为）/ `Skip`（标题路径）+
  可选 `maxLocalX`。标题模式里**整行排在盘左之外**时返回空（生长起点就是这种帧），
  起点在盘内、右缘越界的字逐个跳过——「随带变宽逐字补出」。

**P1-2 落定同帧摘宿**。旧 `FinishMorph` 只摘生长盘体与题带，没摘 `AddProjectedGlyph` 加进 `_childBody`
的**标题宿主**：落定后那份 α=1 的标题以全亮残影留在 body 层，与 `DrawBody` 新画的真标题叠成两份粗字。
修法：`FinishMorph` 在 `CancelMorph()` **之前**按 `_morphTitleGlyphs` 收集宿主并逐个摘除，
与题带/盘体同帧；`CancelMorph` 同步清引用。

**三条新增锁（都能红，已用变异验证）**：

| 锁 | 断言 | 变异（人为改坏）实测 |
|---|---|---|
| `生长标题_逐帧按当前题带重排_不是停在t0` | 每个可见字的排布点 == 当帧题带算出的位置；首字 t=0.6 与 t=0 位置不同 | 去掉 `SetMorphPoints` 里的 `ReflowMorphTitle()` → 红 |
| `落定同帧摘掉生长标题宿_只剩一份` | body 层字形容器数恒 == 标题字数（生长中、静置末期、落定后三处） | 删掉 `FinishMorph` 的摘宿主循环 → 红（「分组甲分组甲」） |
| `落定帧_逐字位置与静态标题重合` | 静态宿主矩阵偏移 == 生长末帧排布点，逐字 | 给静态 `labelX0` +3 → 红（差 2.98） |

另加 `HoloTextFit` 的 `越界档_标签抛错_标题跳过不抛_正常输入两档同结果`（两档语义分开的回归锁）。

**口径**：生长态与静态态共用同一个 `TitleAnchor`——落定帧逐字重合靠的是「两处一条公式」，
不是靠容差；0.9 单位的公式差肉眼可见，所以只允许一条。

#### 8.2.6 复审后两把小刀（P2 对位 + Unloaded 旁路，2026-11-26）

**P2 对位错位**（`GlyphPlacement` 加 `Index`）。旧 `Layout(Skip)` 返回的数组可能比输入短、却不告知
跳了谁；`ReflowMorphTitle` 按 `places[i] ↔ glyph i` 对位——首字被跳时整排错一格、末字丢。修法：

- `GlyphPlacement` 增加 `Index`（该排布属于输入的第几个字），`Layout` 两种档都填它。
- `ReflowMorphTitle` / 标签路径 `/ 静态标题` 三处消费统一改为**按 `Index` 配对**
  （`byGlyph[p.Index] = p`，再按原字序取），不再拿数组下标当字序。`Throw` 档恒等、行为零变化。
- 锁：`生长标题跳过中间字时_保留字与字形按配对对应`（Core 层，两个样例：中间字出局 / 首字出局，
  断言 `places[k].Index` 与「按自己字序算出来的那一格」一致，并且旧式下标对位会错格）。

**Unloaded 旁路**（核实结论：**属实，已修**）。`CompositionTarget.Rendering` 是静态事件：视图拆离后
回调仍会对着孤儿树每帧跑。现有主动路径（`ApplyHoloCore` 换视图前 `_holo?.ResetInteraction()`、
出面板堆 `_holo.ResetInteraction()`、`Hide→FinishHide` 的 `ResetInteraction()`、
`OverlayController.Dispose → _radial.Close()`）都覆盖「我们主动拆」；而「换 `Content`、关窗口、
宿主重建」这类**由 WPF 发起**的拆离不经过任何视图方法——这就是旁路。修法：

- `HoloPanelView.Build` 在根画布上挂 `Unloaded`（先 `-=` 再 `+=`，复用画布重挂不会叠第二份），
  回调只调既有的 `CancelMorph()`（不新增机制）。
- 锁：`根画布Unloaded_生长钩子被摘除`（`Root.RaiseEvent(UnloadedEvent)` 后 `IsMorphHooked == false`；
  去掉订阅该锁变红，已用变异验证）。

**本轮实测**：build 0 警告 0 错误；五段 filter **114 通过 / 0 失败**（上轮 112 → 本轮 114：+1 配对锁、+1 Unloaded 锁）。

#### 8.2.7 成品集成坐标空间错位（用户实拍灾难，2026-11-26）

**现象**：用户实拍成品——图标在位，**标签与标题整片散落到桌面**，「SYSTEM MENU」横铺在盘右侧远处。

**为什么上一轮全套锁都是绿的**：13 条公式锁 + 2 条视图锁全部跑在 `windowHeight = 600`，
此时 `_scale = 600/600 = 1`。「多乘一次 scale」「盒心位移两次」这类错位在 scale=1 与 px 换算为 0
时**恰好隐形**——公式对、单测对、成品错。**这是本轮最贵的教训：成品级锁必须跑非 1 的 scale。**

**根因（两处叠加）**：

1. **盒心位移两次**（主因）。`AddProjectedGlyph` 既用 `Canvas.SetLeft/Top = S(X,Y) − 盒心/2` 把宿主摆到位，
   矩阵又用 `Offset = S(X,Y)` 把盒心送到 `S(X,Y)` ——两笔相加，盒心实际落在 `2·S(X,Y)`。
   scale=1 时表现为每个字整体下移约 (X+Y)：主盘 `S` 应在 y≈276，实到 **566**（偏 290 单位）。
2. **倾斜没消**。`HoloTextFit` 的局部系是「未倾斜的盘」，行带四边形却是已倾斜盘上的像；
   矩阵把「盒心已含倾斜位置」的宿主再按字形角转一次，倾斜被乘了两遍（scale=1.17 时字盒横向多出约 6%）。

**复现锁**：`HoloTextFitIntegrationTests`（2 条 × 三档 windowHeight 432 / 600 / 702，即 scale 0.72 / 1.0 / 1.17）
——用真实 `Build` 造视图，断言**每个**投影标签字/标题字/▸ 的**盒心屏幕位置**落在
「`spec.Outline()` 经 `S()` 变换后的多边形」内（`HitPoly`），三盘全查。
复现时的样本（windowHeight=702）：

| 字 | 实测盒心 | 盘范围 | 错位 |
|---|---|---|---|
| 主盘标题「S」 | (581.7, 718.5) | x[242.2,617.3] y[303.3,398.7] | (0, **+319.8**) |
| 主盘标题「U」 | (782.3, 712.1) | 同上 | (**+164.9**, +313.4) |
| 主盘标签「G」 | (667.2, 795.6) | 同上 | (+49.8, **+396.9**) |

**修法**：

- 字形宿主**恒钉在原点**（`SetLeft/Top = 0`），位置**只由矩阵**给——一处位移，不会重复。
- `GlyphMatrix` 改成「绕盒心缩放旋转、再整体挪到 `S(X,Y)`」：
  `Offset = S(X,Y) − 盒心·M`，`M` 的旋转角 = **行带角 + 字形角**（`RowRotationAt`
  取行带上下缘斜率矢量的角平分线，逐帧重算，生长期间题带倾斜每帧变）。
- scale 只在矩阵里乘一次（`SX·scale / SY·scale / X·scale`）。

**验证**：三档 scale 全绿（6/6）。变异验证（把 `g.X * _scale` 改成 `·_scale·_scale`）
→ scale 0.72 / 1.17 两档报红、1.0 档仍绿，证明这条锁的判别力正好落在「scale≠1」这个暴露面上。

**本修复轮测试基线：120 通过（含 HoloTextFitIntegrationTests 三档 scale 锁）；令牌 holoTextFit 维持 false 待主会话复验后重开。**

#### 8.2.8 悬停换色错行（用户实拍 2026-11-27）

**现象**：子盘上悬停**选项二**，底色高亮停在第二行，**文字的白/粗却落在选项一**。

**根因一句话**：行文字区间表 `_rowTextStart` 是**跨三面共用的全局前缀和**，而 `DrawRows` 每面调用一次、
每面末尾各补一个「末尾哨兵」——三面多出三个条目，`_rowTextStart[i]` 从此不再是第 i 行的区间，
`ApplyHover` 按错位的下标取字 → 底色对、文字错行。

实测证据（主盘 3 行 + 快捷盘 1 行 + 子盘 2 行）：

```
_rowFills     = 5 行
_rowTextStart = 8 项   ← 应为 6（行数+1），多出 3 个（每面一个哨兵）
start = 0,2,5,5,6,6,8,10
```

于是子盘的 `Child[1]` 取到 `[6,6)`（空区间）、`Child[2]` 取到 `[8,10)` 里属于上一行的字——
这正是「悬停二、亮一」。**子盘排在最后，错得最多；只测主盘看不出来。**

**为什么 a1 之前没有**：逐字化之前一行 = 1 个 TextBlock，且首个哨兵恰好落在正确位置；
逐字之后每行 N 个字形、多面同时存在，错位才显形。

**修法**：

- 哨兵从 `DrawRows`（每面一次）移到 **`Rebuild` 末尾一次**（`EndRowTextRanges`），三面都画完再补右端。
- `EndRowTextRanges` 内加**契约自检**：`_rowTextStart.Count != _rowFills.Count + 1` 直接抛
  ——这类错位是静默的（不报错、只是错行），宁可开发机炸掉，也不要再让用户实拍发现。
- 顺手：▸ 不再进 `_rowTexts`（它是行内标记不是行文字，之前会跟着悬停变白）。

**锁**（`HoloPanelHoverTests`，三档 scale 432/600/702）：

| 锁 | 判据 |
|---|---|
| `逐面逐行_悬停点亮且只点亮该行` | 悬停第 i 行 → 该行**每个**标签字形都 HoverText+Bold，**其余每行一个都不许变**；清空后全部复原 |
| `行文字区间表条目数_恒为行数加一` | `_rowTextStart.Count == _rowFills.Count + 1`（防再漂移） |
| `悬停变色集合_不含指示符Arrow` | ▸ 不变白 |
| `行填充矩形与行一一对应_悬停只点亮一行` | `_rowFills` 与行数一致、悬停只点亮一块 |

**变异验证**（恢复「每面各补哨兵」）：

- 契约自检先报 `_rowTextStart=8 项，_rowFills=5 行`；
- 关掉自检后，**行为锁自身也红**：「Quick[0] 的字「Q」没被点亮」——
  即不依赖守卫、光看行为也能抓住错行。

**验证**：build 0 警告 0 错误；五段 filter **128 通过 / 0 失败**（上轮 120 → +8）。

**令牌**：`motion.holoTextFit` 保持 `true` 不动。

### 8.3 三刀改动清单

**刀一（a1）**

| 文件 | 改动 |
|---|---|
| `src/WinQuick.Core/Radial/HoloTextFit.cs` | **新建**。纯函数、无 WPF 依赖：`S`、`DSdLx`（导数唯一真源）、`DXdLx`、`DYdLx`、`AngleAt`、`Project`、`Layout`（逐字排布）、`Split`（代理对不拆）、`TotalWidth` |
| `src/WinQuick.App/Radial/HoloPanelView.cs` | 字宽测量（`MeasureWidths`/`MeasureOne`，App 侧唯一测量点）；`AddProjectedLabel`（标签+▸ 逐字投影）；`DrawProjectedTitle`（标题字沿题带上缘逐字投影，静态态）；`AddProjectedGlyph` + `GlyphMatrix`（单矩阵，不叠三件套）；`_rowTextStart` 前缀和让悬停换色覆盖整行；旧水平路径保留为 `AddFlatLabel`/`AddFlatArrow`；`MainRowsForTest` 测试接缝 |
| `src/WinQuick.Core/Design/DesignTokens.cs` | `MotionTokens.HoloTextFit`（默认 `true`）+ 注释写明它是**回退位**不是观感参数 |
| `design/tokens.json` | motion 段新增 `"holoTextFit": true` + `_comment` 一条说明 |
| `tests/WinQuick.Core.Tests/HoloTextFitTests.cs` | **新建**。13 条数学锁（导数差分、方向判别、扇张符号表、共享边恒等、横向缩放与投影宽差、守卫可红、拆字） |
| `tests/WinQuick.Core.Tests/HoloPanelViewTests.cs` | 新增 2 条视图锁（逐字盒中心落在投影行带内 + 悬停换色覆盖整行；开关关闭整行退回单个 TextBlock）；1 条旧锁改为认「有字形的容器」 |

**刀二（b2 + c1）**

| 文件 | 改动 |
|---|---|
| `src/WinQuick.Core/Radial/PanelStackLayout.cs` | `PanelGap` 40→8（注释写明「b2 挑定、推翻原型挑定 40」）；`FitChild` 改为**横向先保缘距、后裁余量**（三阶梯 + 缘距下限），新增 `out grantedRight/grantedBottom` 重载；纵向保留旧序（余量一起算）；`FitLeft` 末尾改为 `FitChildVertical`（横向只收盘体真越界） |
| `src/WinQuick.App/Radial/HoloPanelView.cs` | `BuildPlan` 消费 `grantedRight/Bottom` 并暴露测试接缝 `ChildReserveGrantedForTest`；`ChildReserve` 注释改为「上限」；c1：`StartMorph` 新增题带多边形 `_morphHead` 与标题字 `_morphTitleGlyphs`，`SetMorphPoints` 同帧更新题带，`TitleAlphaAt`（α 曲线）、`ApplyTitleAlpha`、`FinishMorph` 同一帧摘题带并落盘体；`DrawProjectedTitle` 加 `out glyphs` 重载；`AddPolygon` 返回 `Polygon`；测试接缝 `MorphHeadForTest / MorphHeadPointsForTest / MorphTitleGlyphsForTest / HeadBandForTest / StaticChildHeadForTest / HeadFillForTest` |
| `tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs` | 新增 `FitChild_b2_名义缘距8_放得下时盘体不动_实测缘距个位数`、`FitChild_盘体也放不下时_挪盘但缘距不越过名义值`；受 b2 影响的三条旧测重算（见 8.4） |
| `tests/WinQuick.Core.Tests/HoloPanelViewTests.cs` | 新增 c1 三条锁（题带六顶点 = 公式值、标题 α 端点与线性、落定逐点重合且只剩一块题带）；b2 影响的旧锁重算（见 8.4） |

**令牌（AGENTS §4）**

| 键 | 值 | 含义 |
|---|---|---|
| `motion.holoTextFit` | `true` | 文字贴合开关。`false` = 完全退回原来的水平渲染（无障碍 / 性能回退位） |

#### 8.3.1 收口小刀（2026-11-26）与开关去参

- **开关去参**：`HoloPanelView.Build` / 构造函数去掉过渡期的 `textFit` 入参，
  改为 `private bool TextFit => _motion.HoloTextFit`（`MotionTokens` 本就传入——过渡期那个入参
  只让「开关真源」有了两份，内联回令牌是唯一真源）。
- **`RadialWindow.cs` 移出本面**：删掉过渡期加的两行传参 + 注释，文件恢复刀一之前的原样；
  该文件现存 diff 全属 r2c/r4d/fit-fix 历史任务，不是文字贴合这一面的改动。
- **rollback 快照**：随本面并入规格而删除（原 M 单的 `.rollback.json` 同时移除）。
- **test-report**：原 M 单的 `.test-report.json` 随并入删除；其两条实测记录（编译 1707 ms /
  测试 5675 ms）在 8.5 表内留档，与当时文件内容一致。
- **lint**：原 M 单的 `.lint-report.json` 随并入删除；期间暴露的两点口径已在 8.5 末「lint 口径」
  如实记录（M 级 linecap 误判与「`## 13. 验证` 不被识别」）。

### 8.4 受影响旧测重算（逐条注明原因，未放宽判据）

| 旧测 | 旧期望 | 新期望 | 原因 |
|---|---|---|---|
| `PanelStackLayoutTests.ChildToolPanel_SizePositionRow1` | `CenterX = 705` | `673` | `355+160+40+150 → 355+160+8+150`（b2） |
| `PanelStackLayoutTests.FitChild_单列子盘连同落影视差余量不出画布`（更名 `…盘体留在画布内_余量不够时先裁余量`） | 盘右缘 > 860、夹取后「盘体+满额余量」全在画布内 | 盘体本来就在画布内；只裁余量、盘心不动；`granted < reserve` | b2 后这一档不再横向越界；余量语义变「上限」 |
| `PanelStackLayoutTests.FitChild_放得下则原样返回_底行子盘上移留余量` | 3 项档要右移 44.8；13 项档下缘+23.1 ≤ 600 | 3 项档 `Assert.Same`（不动）；纵向仍按旧序（余量一起算）因此**保留** `下缘+23.1 ≤ 600` | 横向 b2 收紧后 3 项档装得下；纵向刻意不改 |
| `PanelStackLayoutTests.FitLeft_放得下则原样返回_无快捷盘不适用_子盘跟随平移` | 子盘被压回 860、净位移 = shift − 越界量 | 子盘横向只收「盘体真越界」（右移后 860.22 → 860），净位移 ≈ shift | `FitLeft` 末尾不再按横向余量夹取（收纳会被抵消） |
| `HoloPanelViewTests.双列子盘_连同落影…`（更名 `子盘盘体留在画布内_余量不足时先裁余量不裁缘距`） | 子盘+满额余量在画布内、`FitChild` 必然改坐标 | 盘体在画布内、`granted` 满足；缘距落在 b2 量级（6..14）；子盘相对位置与计划层逐位一致 | 同上；另加「缘距没被吃掉」双端判别 |
| `HoloPanelViewTests.子盘生长_…` / `生长起点对齐…` / `生长钩子_…` | body 层「只有那一个生长多边形」 | 按**描边 1.4** 挑生长盘体、按 `MorphHeadForTest` 判题带至多一块 | c1 起 body 层同时有题带（描边 1）——判别方式升级，判据强度不变 |

### 8.5 验证

```
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo
  → 预期并实测：已成功生成。0 个警告 0 个错误

dotnet test tests/WinQuick.Core.Tests
  --filter "FullyQualifiedName~Holo|FullyQualifiedName~Panel|FullyQualifiedName~Token|FullyQualifiedName~TextFit|FullyQualifiedName~Fit"
  → 预期并实测：已通过! - 失败: 0，通过: 108，已跳过: 0
```

**判定口径**：两条命令都必须 `exit 0`；测试一条另要「失败: 0、通过: 108」逐字相符，任一不符即停报、不重试。
**timeout**：每条命令显式给足、单命令 ≤ 2 分钟；超时视为环境异常（停报），不是放宽判据。

**原 M 单两条实测记录**（Stopwatch 实测，随变更单并入本节留档；原 M 单已删）：

| 命令 | durationMs | 结果 | 输出结论 |
|---|---|---|---|
| `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` | 1707 | pass（退出码 0） | 已成功生成，0 个警告 0 个错误 |
| `dotnet test tests/WinQuick.Core.Tests --filter "…五段…" --nologo` | 5675 | pass（退出码 0） | 失败: 0，通过: 108，已跳过: 0，总计: 108 |

刀一（a1）当时的验证口径更窄一档，同样全绿：`--filter "Holo|Panel|Token|TextFit"` → **103 通过**。

**§8.2.5 修复后复跑（2026-11-26，本轮）**：

```
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo
  → 已成功生成。0 个警告 0 个错误（1677 ms）
dotnet test tests/WinQuick.Core.Tests --filter "…五段…" --nologo -c Release
  → 已通过! - 失败: 0，通过: 112，已跳过: 0（3791 ms）
```

条款数从 108 涨到 112：+3 条 P1 修复锁（视图）+1 条 `GlyphOverflow` 两档锁（数学）。
明细见 `docs/specs/radial-holo-panels.test-report.json`（只留本轮两条）。

**不做机器判定的部分**：a1 文字贴盘、b2 贴边（含落影右/下缘出画布的已知副作用）、c1 生长题带与标题淡入，
三项观感一律归用户实操（AGENTS §1）；本节只锁「编译得过 + 相关单测全绿」。

**用户验收要点**（不 publish、不启动产品；请实操确认）：
① 主盘/快捷盘/子盘的标签是否跟着盘面走（左右两端字高不同、整行基线随上下行扇张）；
② 长英文标签（如 `SPG16xx Firmware Downloader`）在右端是否被截断得合理；
③ 标题字是否落在题带内、没有沉进盘里；④ 悬停时整行（含 ▸）是否一起变白；
⑤ 子盘离主盘是否「近乎贴边」（缘距 8 单位，盘角切进去一点是这一档的本意）；
⑥ 子盘落影右缘/下缘有没有出画布（b2 的已知副作用，可接受才留）；
⑦ 子盘长出来时题带是否从主盘行带上「长」出来、标题是否在 0.4 进度后渐显；
⑧ 落定那一刻题带与标题有没有跳一下。

**lint 口径（随并入留档）**：原 M 单在 lint 上暴露两点，均属**分级与工具口径**、不是实现缺陷：
- **分级误判**：M 级上限 120 行，而本面真实体量远超（`HoloTextFit.cs` 157 行、`HoloTextFitTests.cs` 218 行，
  `HoloPanelView.cs` 与 `HoloPanelViewTests.cs` 在本次之前不在 HEAD 里、整文件全额计入）。主会话自认误判，
  本面按 **L 级**并入本规格（L 级不受 120 行上限约束）。
- **验证小节识别**：`review-lint` 只匹配标题**恰好**为「验证」的二级小节（`^## 验证`），
  `## 13. 验证（刀二）` 这类带编号加括号的写法不被识别。本节的验证内容统一落在 `### 8.5 验证`；
  spec 域只跑 exec-missing / test-cmd-empty / lint-stale 三条、不跑 verify，故此处不受影响——
  记下来是为了以后再写变更单时不必再踩一遍。

### 8.7 定账

审查定账（2026-11-26）：review-report verdict=pass-with-issues（P0/P1=0）已经用户确认定稿——用户经 AskUserQuestion 选择「确认账面定稿」；两条 P1 修复经增量复审确认消除，P2×2 已修（配对错位、Unloaded 钩子），P2×1 留观（长标题落定补字口径差，§8.2.6 记档）。
