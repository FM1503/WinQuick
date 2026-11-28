---
slug: radial-holo-panels-fit-fix
tier: L
status: approved
date: 2026-11-25
changed-files: src/WinQuick.Core/Radial/PanelLayout3D.cs, src/WinQuick.Core/Radial/PanelStackLayout.cs, src/WinQuick.Core/Radial/HoloMotion.cs, src/WinQuick.App/Radial/HoloPanelView.cs, src/WinQuick.Core/Design/DesignTokens.cs, design/tokens.json, tests/WinQuick.Core.Tests/PanelLayout3DTests.cs, tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs, tests/WinQuick.Core.Tests/HoloMotionTests.cs, tests/WinQuick.Core.Tests/HoloPanelViewTests.cs, tests/WinQuick.Core.Tests/DesignTokensTests.cs, src/WinQuick.App/Radial/RadialWindow.cs, src/WinQuick.App/Hosting/OverlayController.cs, tests/WinQuick.Core.Tests/OverlayDormancyTests.cs
review: required
---

# 变更单（L）：面板堆五连修——题带贴合 / 生长倒角 / 快捷盘出画布 / 子盘内容截断 / 入场两闪（规格 docs/specs/radial-holo-panels.md，approved）

## 背景
任务面板 WINQ #20–#24（用户 2026-11-25 实操验收），全部落在「全息面板堆」（HoloPanels）这一条渲染路径上。
五条互相独立、但都动同一批文件，合成一轮交付以省一次发布。分级：涉界面且净变更远超 M 级 120 行，按 L。

| 任务 | 用户原话 | 根因（核实） |
|---|---|---|
| #20 | 「面板标题的灰色底板没有和面板贴合」 | 题带用 `RowBandQuad` 画直角四边形，盘体是 `ChamferQuad(·,0.05)` 八边形——四角悬在切角之外，两侧各留 1.2% 缝 |
| #21 | 「面板的四角倒角在入场动画时没有显示，动画结束才显示」 | 子盘生长多边形逐帧写的是**无倒角的四角整轮廓**，只有 `FinishMorph` 落下的真盘体才有倒角 |
| #22 | 「快捷面板的内容显示不全」 | 快捷盘心 x=82、半宽 95，tilt=7° 使左缘更近、投影放大 ≈1.3%，左缘到 −14.2 → 整条被窗口裁掉 |
| #23 | 「子盘的内容显示不全」 | 子盘 >7 项走双列（每列标签空间 ≈100 单位）+ 标签 `MaxWidth=150` 写死 → 长英文标签截断/压邻列 |
| #24 | 「入场动画的闪烁效果需要整改，观感不好」 | 入场透明度是六个离散关键帧（两闪 dip 0.12/0.2），肉眼读成闪 |

## 修复清单

| # | 问题 | 修法 | 锁（可失败） |
|---|---|---|---|
| 20 | 题带与盘体不贴 | `PanelLayout3D.HeadBandQuad(quad,tHead,f)`：六边形题带，外沿取盘体上缘两个切点、侧边落在盘体左右缘；`ChamferF=0.05` 提为常量，盘体与题带共用；`DrawBody` 标题字起点改取题带 A 点 | `PanelLayout3DTests.HeadBandQuad_OuterEdgeLiesOnChamferedOutline`（A/B/F/C 与盘体切点逐点重合 + 旧直角带的角点/侧缝判别）、`HeadBandQuad_LongitudinalRatio_And_FZeroDegenerates`（D/E 纵向比例；f=0 退化） |
| 21 | 生长期间无倒角 | `StartMorph` 初始点与 `SetMorphPoints` 逐帧都先 `ChamferQuad(quad, ChamferF)` 再写 Points；终形与盘体多边形逐点重合；`FinishMorph` 注释改写为「描边宽度差 + 落影垫色」两条真实理由 | `HoloPanelViewTests.子盘生长_…`（8 个切点、缓动 0.875、到位与盘体切点重合）、`生长起点对齐此刻可见的主盘行带`（按倒角后的行带比对） |
| 22 | 快捷盘左缘出画布 | 新增 `PanelStackPlanBuilder.FitLeft(plan, areaH, reserveLeft)`：放不下才把 Main/Quick/Child 整体右移 shortfall，再过一遍 `FitChild` 消化右缘；`HoloPanelView.BuildPlan` 先 FitLeft（reserveLeft=`HoloParallaxGain*0.5+2`）再 FitChild | `PanelStackLayoutTests.FitLeft_快捷盘左缘越界时整堆右移_缘距与纵向不变`（收纳前 minX<0 对照、收纳后 ≥ reserveLeft、缘距 18 不变）、`FitLeft_放得下则…_子盘跟随平移`；`HoloPanelViewTests.快捷盘左缘_连同视差余量留在画布内` |
| 23 | 子盘内容截断 | 计划层子盘分支恒单列（`cols=1`、`cw=ChildWidth`）；`DrawRows` 标签 `MaxWidth` 改按行带实宽：`min(band[1].X,band[2].X) − (分组行?24:8) − (band[0].X+38)`，下限 40 | `ChildPanel_IsAlwaysSingleColumn`、`ChildToolPanel_SizePositionRow1`（单列 ch=434）、`PanelSpec_TwoColumnRowQuad_IndexMapping`（双列通用能力保留）、`HoloPanelViewTests.双列子盘_…`（改断言恒单列） |
| 24 | 入场两闪 | `PlayEntrance` 透明度改 `MotionSplines.FromTo(Root.Opacity, 1.0, HoloEnterMs, HoloEnterEasing)`；删 `HoloMotion.EntranceOpacityFrames`、`HoloFlickerMs/DipA/DipB` 令牌（C# + tokens.json）、对应两条单测 | 无纯函数可锁（透明度由 WPF 时钟驱动）；令牌删净靠 grep，行为归用户实测 |

## 偏离与如实登记
1. **#23 的宽度口径**：任务书写 `cw=ChildWidth(300)`、同句写「每列标签空间约 100 单位」——两句互相矛盾（NarrowWidth 才是 190/双列 150）。本轮按**明示的 300** 实现（单列要放长标签，窄盘放不下），未采用 190。
2. **#22 平移量与右缘交互**：任务书写「之后的右/下夹取会自行消化」。子盘宽 300 时投影右缘 873 本来就越界，整堆右移后夹回量随之变小（实测：3 项子盘净位移 = shift − 44.79）。`FitLeft` 内再过一遍 `FitChild(moved, areaH, 0, 0)`；`BuildPlan` 之后再按真实右/下余量跑一次，顺序与理由写在方法注释与调用点。
3. **既有单测的期望值随几何改**（不是放宽）：
   - `ChildToolPanel_SizePositionRow1` CenterY 226.175 → 227（单列 ch=434，半高 217，允许域 [227,373]，226.175 被抬到下限）；
   - `ChildPanel_ClampsInSmallerArea` 263 → 227（同因：`ClampPanelCenterY` 是 `Max(下限, Min(上限, y))`，域为空时下限胜出 —— 该函数本轮未改，行为一直是下限胜出）；
   - `FitChild_放得下则原样返回…` 改名为单列版本：3 项子盘宽 300 时右缘 873 越界，`Assert.Same` 不再成立，改钉「横向挪了、纵向没动」；
   - `FitLeft_放得下…` 的 child 位移断言改为 `shift − (收纳后仍越界的 overX)`，并加「右移量 > 10」「子盘右缘被压回 860」两个判别位；
   - `命中偏移_各面取各的…`：子盘宽 300 被夹回后左缘贴住主盘右缘，原「无偏移必为 null」的前提消失，改为「探针确在子盘面外 + 偏移后被拉回子盘行」，判别「各面取自己的偏移」的仍是「主盘偏移不够」那一侧（注释写明）；
   - `双列子盘_…_单列位置不变`：子盘右缘夹取必然发生，参考值改为按视图真实管道（FitLeft→FitChild）独立复算。
   - `QuickPanel_PrototypeEdgeGap18` 的 quickCount 4 → 20（12/4 项时快捷盘纵向下缘会碰到底边留白、被 `ClampPanelCenterY` 移动，不再是纯挑定档常量；这条锁的是 qx=82 本身）。
   - `HeadBandQuad` 两条新测的首版断言按「我推导的几何」写，实测有三处与推导不符（上缘两点 y 相同、f=0 时 C 落在上缘角、Fe 在 t=tHead）——已改为以实测几何为准并在注释里写明结论，未放宽成恒真。
4. **#24 的实测说明**：`HoloEnterOpacityFrom`（预备帧起始暗度）保留，`PrepareEntrance/ResetAnimationState` 按要求未动。

## 实施形态
全部用 Edit 精确替换（不走 compile-change 表格：本轮改动分散在 10 个文件的数十处，表格转录成本高于直接编辑，且 r4c/r4d 已就「复杂改动不走表格」定过前例）。

## 改动清单（r4d / r4c 审查修复，2026-11-26 追加）

前五条（#20–#24）与本节的四项互相独立，但改的是同一批文件、同一轮交付，故并入本单。
前二项（守表、ResetInteraction）已在树内并核实过 0 错 88 绿，**本轮未重做、未改动**；
第三项是本轮的修复对象。

| # | 出处 | 文件:行 | 改动 | 锁（可失败） | 本轮 |
|---|---|---|---|---|---|
| 1 | r4d 审查 **P1** | `src/WinQuick.Core/Design/DesignTokens.cs:131-133` | 缓动**守表**补进三条面板堆缓动：`holoEnterEasing` / `holoExitEasing` / `holoExitOpacityEasing`。理由：这三条只被 App 侧 `HoloPanelView` 消费，全部单测都用 `new MotionTokens()` 默认值 —— 不进守表就再没有一处会去看 `tokens.json` 里那份（写错字符串只在运行期表现为「动画不动」） | `DesignTokensTests` 守表用例（新增 15 行）——令牌里改坏一条缓存字符串即红 | 已在树内，本轮未动 |
| 2 | r4d 审查 **P2** | `src/WinQuick.App/Radial/RadialWindow.cs:474`（`RebuildForSkin` 出面板堆分支） | 丢弃 `_holo` 之前先 `_holo.ResetInteraction()`：在途生长的 `CompositionTarget.Rendering` 是**静态事件**，丢引用不会自摘，会继续对已脱离视觉树的旧画布跑到生长到位（morph+hold≈360ms）。与 `ApplyHoloCore` 同构，「凡是丢树的地方都先走这条」 | `HoloPanelViewTests.生长钩子必摘…`（`IsMorphHooked` 判别位） | 已在树内，本轮未动 |
| 3 | r4c 复审 **P1** | `src/WinQuick.App/Hosting/OverlayController.cs:1293`（`RebuildForAppearance`，现 1293-1313） | 尾部补 `if (!IsVisible) _radial.ResetForDormancy();`，与 `RebuildForMenu`（239 行）**完全同构、同顺序**：先 `_radial.RebuildForSkin(form)`，之后且仅当不可见时压回休眠。理由见下方「顺序语义」 | `tests/WinQuick.Core.Tests/OverlayDormancyTests.停放态换肤重建_面板堆仍是透明的_可见态重建则不透明` | **本轮新增** |

### 第三项的顺序语义与落点（与 239 行同构的说明）

守卫**写在重建之后**，不是之前：

- 写在**之前**等于没写 —— `RebuildForSkin` 面板堆分支走 `ApplyHoloCore → HoloPanelView.Build`，
  不复用画布（entrance 的缩放/透明度动画挂在共享 Canvas 上，复用会让面板堆被顺带淡入），
  新画布出厂 `Root.Opacity = 1`，会覆盖掉先前的置 0。
- 条件必须读 `IsVisible`（控制器的**逻辑**可见态，不是 `_radial.IsVisible` 窗口态）：
  只有「覆盖层收起着」才存在「停放窗口里留终态」的问题；可见时置 0 会把用户正在看的轮盘弄没。
- 这是**旧 P1#1 症状（下次唤出首帧先闪上一轮终态）的第三条路径**，与 r4d 修的两条并列：
  ① `FinishHide` 的 `ResetForDormancy`、② `RebuildForMenu` 的守卫、③ 本条。

同步为验这条不变量加了一对**诊断接缝**（与既有 `RadialHandle`/`IsChildArcVisible` 同档）：

- `RadialWindow.ContentOpacity`：按 `_holo` 分流取「**当前显示的那棵树**」的不透明度，
  取法与 `ResetForDormancy` 完全相同 —— 面板堆态读孤儿轮盘画布会给出永远为 0 的假绿。
- `OverlayController.RadialContentOpacity`：把上一条转给测试。

回归锁选「控制器接缝」而非「视图单测」的原因：`HoloPanelView.ResetForDormancy` 本身早已被测过
（`动画通道_预备帧写起始值_复位回静止_休眠置透明`），但它证明不了**调用点有没有接**。
r4d 只堵了三处调用、漏了这条重建路径，正是「单元全绿而不变量仍被打破」的实例。
`OverlayController` 本身可在 STA 线程上独立构造（构造不做窗口映射、不弹任何界面），
所以这条锁驱动的是**真实的** Show/Hide/重建编排，不用桩。

**能红的实证**（不是恒真）：临时去掉本条守卫后重跑，该用例落在
`停放态重建面板堆后：期望 0，实际 1` —— 与 r4c 报告的机制描述逐字吻合；恢复守卫后转绿。
同一条用例里另有「可见态重建后应为 1」的对照断言，防止将来有人把它改成无条件置 0。

## 验收标准
- [x] AC1 `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` → 0 警告 0 错误
- [x] AC2 `dotnet test tests/WinQuick.Core.Tests --filter "Holo|Panel"` → 56 项全绿（含新增 8 项）
- [x] AC3 `EntranceOpacityFrames` / `HoloFlicker*` / `holoFlicker*` 在代码与令牌中零引用（只剩文档说明行）
- [x] AC4 `design/tokens.json` 可解析（holoFlicker 三键已删，注释补 #24）
- [ ] AC5 观感（题带贴合、生长倒角、快捷盘左缘、子盘长标签不截断、入场不再闪）——归用户实测
- [x] AC6（2026-11-26 追加）`dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` → **0 警告 0 错误**
- [x] AC7（2026-11-26 追加）`dotnet test tests/WinQuick.Core.Tests --filter "FullyQualifiedName~Holo|FullyQualifiedName~Panel|FullyQualifiedName~Token|FullyQualifiedName~Dormancy"` → **91 项全绿**（r4d 基线 88 + 新增休眠守卫 1 + 本锁命中的 2 项既有用例）。
  注：任务书给的过滤串 `"Holo|Panel|Token"` 在 vstest 里是对 **DisplayName（不带命名空间）** 做子串匹配，
  新测试的显示名是 `停放态换肤重建_面板堆仍是透明的_可见态重建则不透明`，**不含**这三个词 ——
  照抄原文跑只会得 88 绿，新增的这条一条都没跑。故改用显式的 `FullyQualifiedName~` 形式（88 条的结果与基线逐项一致，未放宽任何既有断言）。
- [x] AC8（2026-11-26 追加）休眠守卫**能红**：临时移除后该用例报 `停放态重建面板堆后：期望 0，实际 1`，恢复后转绿。

## 验证命令

（timeout ≤120000ms；仅以下两条）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter "Holo|Panel" --nologo
```

## 回滚
`docs/changes/radial-holo-panels-fit-fix.rollback.json`（**14 个**文件的 base64 快照，含令牌与测试）。
2026-11-26 追加的三项 r4d/r4c 修复把 `RadialWindow.cs`、`OverlayController.cs`、`DesignTokensTests.cs`、
`OverlayDormancyTests.cs`（新文件）并入（`DesignTokens.cs` 原本就在）。

**快照的口径（必读）**：

- `DesignTokens.cs` **沿用本单最初的「应用前」基**（早于 r4d 守表），不替换 —— 以后要整单回退时它才是对的；
  只想摘掉第 1 项（守表）请手工删 `DesignTokens.cs:131-133` 三行与 `DesignTokensTests` 里对应的守表用例。
- `RadialWindow.cs` / `OverlayController.cs` / `DesignTokensTests.cs` 取 **HEAD**：这三份在 HEAD 与工作区之间
  只差本轮 r4d/r4c 的改动，所以取 HEAD 即「前三项里只摘掉第三项」的精确状态，不会冲掉 fit-fix 的成果。
- `OverlayDormancyTests.cs`（新文件）快照值为**空串** —— 回滚即删除该文件。