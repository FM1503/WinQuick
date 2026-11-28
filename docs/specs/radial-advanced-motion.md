---
status: approved
wireframe: approved
slug: radial-advanced-motion
date: 2026-11-23
review: required
ui-files:
  - preview/advanced-motion-preview.html
code-files:
  - design/tokens.json
  - src/WinQuick.Core/Motion/SpringModel.cs
  - src/WinQuick.App/Radial/RadialRingVisual.cs
  - src/WinQuick.App/Radial/RadialRingVisual.ChildArc.cs
  - src/WinQuick.App/Radial/RadialWindow.cs
  - tests/WinQuick.Core.Tests/SpringModelTests.cs
---

# 轮盘高级动画（调研 → 原型 → 挑定）

> 本 spec 的交付物是**可实操的 HTML 原型**；产品代码改动范围以用户挑定的方向为准，挑定后回填 code-files。
> 用户指令：「研究高级的轮盘动画，先调研，再出原型看效果」。

## 0. 现状基线（不重做，只在其上升级）

| 通道 | 现状（v1.2.0） | 定稿记录 |
|---|---|---|
| 入场 | 整窗缩放 0.86→1（300ms 过冲）+ 旋转 −24°→0（380ms）+ 淡入 167ms | M7 §15 用户从原型选定 ②+④ |
| 悬停 | 高亮 83ms + 鼓出 12px/130ms | M7 |
| 子环 | 弧级展开 167ms + 各项径向滑出 60px/260ms | M7 §19 选定 ③ |
| 层级位移 | 扇面展开 300ms | wheel2 原型选定 ② |
| 退场 | 167ms 收缩淡出（退场必须快，Kando #650 教训） | M7 |
| 已否决 | 逐格顺时针整套（M7 §17 删）、伪 3D 透视（M9 评审不采用） | 用户判断 |

**现状的表现力天花板**：所有动画都是**预设贝塞尔**——不可中途改写、不携带速度、
换目标就重头播。这正是「高级感」与「现状」的分水岭（Apple 803：Behavior ≠ animation）。

## 1. 调研结论与来源

| # | 结论 | 出处 | 获取状态 |
|---|---|---|---|
| S1 | **流体交互八原则**：Response（警惕一切延迟）；Redirection & Interruption（动画随时可重定向，思维与手势并行）；Spatial Consistency（进出路径对称）；Hint toward final state（过渡中朝终态生长）；Lightweight+Amplified（由位置/速度/力生成惯性画像）；Rubber-Banding（软边界、无撞墙感）；Smooth frames（关键在帧间视觉变化：motion blur / **motion stretching** 弹性拉伸）；**Behavior ≠ animation**（用质量差代替预设曲线） | Apple WWDC 2018《Designing Fluid Interfaces》(session 803 文字稿) | ✅ 全文抓到 |
| S2 | **弹簧的两个设计参数**：damping ratio（0%=永远振荡、100%=不过冲）与 response（到值快慢，规范上**不叫 duration**）；推荐值：**任务型默认 100%**；**带惯性的手势收尾 80%**（奖励轻微回弹）；按钮用「越用力越弹」传达按压深度 | 同上 | ✅ |
| S3 | **Momentum projection**：落点 = position + velocity × decelerationRate，用投影位置而非当前位置选择最近端点——「把端点对齐手势里编码的意图」；适用于 position/scale/rotation | 同上 | ✅ |
| S4 | 交互侧数值：滞回阈值 10pt；一一对应跟手；触摸按下即高亮、抬起确认、移出+边距取消 | 同上 | ✅ |
| S5 | Fluent/Material 曲线与时长体系：Direct Entrance 167ms、Strong Entrance 三段弹性、M3 emphasized 与 spatial spring 参数——**已内化进现状 tokens**（M7 §1.2/§12.2） | Microsoft Learn《Motion》、M3 规范（M7 存档） | ✅（历史轮） |
| S6 | 粒子：≤30 颗短促爆发与基线无法区分（帧率不敏感，代价在分配）；800 颗才有 GC 停顿；必须画进现有轮盘窗口、禁止新开分层窗口 | 本项目 docs/M6-particles.md 实测 | ✅ |
| S7 | 同工具先例：Kando 主题体系带悬停磁吸类效果（magnetize：图标随指针轻微偏移并放大）；其霓虹档已被本项目吸收为皮肤身份 | Kando（M8 调研在案；本轮 kando.menu 官网抓取 403，**如实降级为既有调研+社区语汇**） | ◐ |
| S8 | 径向菜单社区的「转动选项」（spin/swipe-to-select）：整盘惯性旋转+吸附，见于游戏与移动控件语汇（Rocket League 方向轮盘等） | 社区经验值（按 AGENTS.md 规矩标注） | ◐ |

## 2. 候选方向（A–H，全部进原型，按可实操呈现）

| # | 方向 | 一句话观感 | WPF 实现映射 | 成本 | 出处 | 交互语义 |
|---|---|---|---|---|---|---|
| **A** | **弹簧引擎替换贝塞尔**：鼓出/子环滑出/层级位移改 spring 语义（damping+response），换目标时**从当前值与当前速度续播**（retarget），不再重头弹 | 「活的、被推的」而不是「播放的」 | Core 纯函数 `SpringModel.Step(x,v,dt)`（半隐式欧拉，固定 16.67ms 步进）+ 现有逐帧回调里换掉 KeySpline 取值；单测锁参数语义 | 中 | S1/S2 | 不变 |
| **B** | **磁吸悬停（magnetize）**：悬停扇区的图标（或整个高亮芯）向指针方向偏移 ≤8px、弹性跟回（damping 80%） | 「被手指摸到」的贴手感 | 单个 TranslateTransform + A 的弹簧；只在悬停那格上挂 | 低（依赖 A） | S7（◐） | 不变 |
| **C** | **扫过拖尾**：快速划过时已过扇区的高亮不立刻掐断，按方向错时淡出 150–250ms（staggered decay） | 光被鼠标「拖着走」 | hover 状态机加「余晖队列」：每格独立 Opacity 衰减动画，写入点仍唯一 | 中 | S1（Smooth frames 族） | 不变 |
| **D** | **粒子点缀**：点击启动瞬间从该扇区 outward 爆发 12–24 颗粒子（0.3–0.5s），主题色；可选悬停涟漪 | 「点了有响声」的确认感 | 现有窗口内画粒子（M6 结论：短促爆发≈免费）；粒子状态纯函数可单测位置积分 | 中 | S6 | 不变 |
| **E** | **惯性旋转**：按住左键甩动整盘 → 旋转跟随 + 松手惯性衰减 + **momentum projection** 吸附到投影位置最近的扇区，停下即选中 | 轮盘作为「物理物件」的高级操作法 | 整窗 RotateTransform + 角速度积分 + S3 投影选择；命中测试改为「吸附后的扇区」；需指针轨迹角速度估计 | 高 | S3/S8（◐） | **改变**（新增拖拽语义，需防误触滞回 10pt） |
| **F** | **方向感知进出**：入场从指针位置方向优先生长/偏移原点缩放；退场朝当前指针方向收缩离场 | 进出「知道你要去哪」 | 变换原点改到指针侧（EntranceFromPoint 已有 ⑥ 原型先例）+ 退场向量取指针方向 | 低-中 | S1（Spatial Consistency/Hint toward final state） | 不变 |
| **G** | **预备与拉伸（squash & stretch）**：子环展开前父项 120% 一「吸」再放出；鼓出形变沿运动方向微拉伸 | 动画有「起势」 | 单通道 Transform 组合；拉伸=非等比 Scale 一帧组，几何不动 | 低 | S1（motion stretching / anticipation 语汇） | 不变 |
| **H** | **质量分层视差**：扇区底、图标、文字按不同 damping/response（0.9/0.75 质量差）到位，形成柔和尾随 | 各层「不是一起到的」 | A 的弹簧参数按层配置；写入点已分离（几何/Transform/Opacity） | 低（依赖 A） | S1 #8（behavior ≠ animation：用质量差） | 不变 |

**分组关系**：A 是 H/B/G 的地基（弹簧一旦落地，三者都是参数）；C/F 独立可做；D 独立可做；
E 是唯一改变交互语义的方向，单独挑（可与其它并存但风险最高：误触、与编辑态长按的边界）。

## 3. 原型（preview/advanced-motion-preview.html）

- 复刻真实几何（740/死区 56/环1 200/子环 218–350/间隙 1.2°），沿用 menus.json 真实标签。
- **可实操**（这是与入场原型的关键区别——高级感的载体是**实时交互**）：
  - 悬停扫过：直接划鼠标体验 B/C/H/G 的差异（每档开关）；
  - 点击扇区：D 的粒子爆发档（0/12/24 颗）；
  - 入场/退场：空格键反复唤出/收起体验 F（对照现状 ②+④）；
  - 子环：悬停分组项展开体验 A 续播（中途换目标）与 G 的父项预备；
  - 拖拽甩盘：E 档开/关，含 momentum projection 吸附演示与滞回阈值体验。
- 左列开关面板：A–H 每档「关/现状对照/弱/强」；右列轮盘；下方数据行显示鼠标角速度、当前弹簧状态值（给 E/A 提供可读证据）。
- selfCheck()：弹簧积分步进的收敛性（到值时间、过冲百分比与 damping 的映射表）、momentum projection 选择的正确端点断言、粒子位置纯函数轨迹；`node preview/_verify.mjs` 可跑。
- 线框（ASCII）：

```
┌──────────────────────────┬────────────────────────────────────┐
│ A 弹簧引擎 [关|弱|强]      │        （真实几何轮盘，鼠标可实操）      │
│ B 磁吸悬停 [关|8px|14px]   │   悬停=感受 B/C/H ｜ 空格=重播入场 F   │
│ C 扫过拖尾 [关|150|250ms]  │   点=粒子 D ｜ 按住甩=惯性旋转 E        │
│ D 粒子爆发 [0|12|24]       ├────────────────────────────────────┤
│ E 惯性旋转 [关|开]          │ 状态行：ω=… 弹簧 x/v=… 吸附目标=…      │
│ F 方向感知进出 [关|开]      │ （E 的 momentum 投影可视化成幽灵扇区）  │
│ G 预备/拉伸 [关|120%]      │                                    │
│ H 质量分层视差 [关|开]      │                                    │
└──────────────────────────┴────────────────────────────────────┘
```

## 4. 挑定后的实现预算（诚实报价）

| 组合 | 新增代码面 | 风险 |
|---|---|---|
| A+H（+B/G 顺带） | SpringModel 纯函数 + 4 个动画器换内核；单测 ~10 条 | 低：不改窗口/层级/命中 |
| C | hover 状态机加余晖队列（一个写入者规矩要守） | 中：与就地换肤/探针的冻结逻辑交互 |
| F | 变换原点参数化 | 低 |
| D | 粒子绘制进现有窗口层 | 低（M6 已验）；分配要走对象池 |
| E | 拖拽角速度估计 + 吸附选择 + 与长按编辑态/点击的仲裁 | **高**：交互语义变更，需要独立一轮 spec 评审 |

## 5. 验收 checklist

- [ ] 原型自跑逻辑自检全绿；用户逐个实操挑定方向与档位（观感归用户）。
- [ ] 挑定后实现：弹簧/投影/粒子轨迹等纯逻辑全部单测锁；帧率复测不劣于现状（perf-probe p50 不升、无新增长帧档）。
- [ ] 动画结束态逐像素回静止（flash-probe 既有不变量）；系统「显示动画」关闭时全部落定终态。
- [ ] 用户实机验收（含 E 若选定：误触率自测——连续点 20 次不应出现拖盘）。

## 6. 非目标

- 不复活逐格/伪 3D（用户已否决在案）；不改热键与编辑态语义；不新开任何窗口；不动 skin/formal 配色体系。

## 7. 原型实操结论（2026-11-23，用户实操判定）

用户在 preview/advanced-motion-preview.html 上实操全部 A–H 方向与 F 五档后判定：**候选全部不符合需求**——
「这些都不是我想要的，我要的是全新的 3D 动态效果，能体现出 3D 空间感，就像 Steam 上的 SAO UI」。
本 spec 到此归档，A–H 不进入实现（弹簧引擎等方向若将来 SAO 路线需要可回收，本 spec 内不实现）。
后续方向与规格见 docs/specs/radial-sao-holo-3d.md。