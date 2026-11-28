---
slug: radial-holo-panels-r4c
tier: L
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/HoloPanelView.cs, src/WinQuick.App/Radial/RadialWindow.cs, src/WinQuick.App/Hosting/OverlayController.cs, src/WinQuick.Core/Design/DesignTokens.cs, design/tokens.json, tests/WinQuick.Core.Tests/HoloPanelViewTests.cs
review: required
---

# 变更单（L）：R4c——面板堆动效腿接线（A 浮现 / B 收散 / C 子盘生长；D 视差与落影已在 r4b；规格 docs/specs/radial-holo-panels.md，approved；用户裁决 2026-11-24「A+B+C+D 全做」）

## 背景
r4a 落了动效公式与令牌（27 条回归锁），r4b 落了矢量三层落影、body+rows 双层盘、视差接缝。本单接最后一条腿：
- A 浮现（原型 Q2）：每盘 scaleY HoloEnterScaleYFrom→1（HoloEnterMs/HoloEnterEasing）+ 整堆 flicker 透明度六帧表（HoloMotion.EntranceOpacityFrames，r4a 单测钉死）；缩放原点在**各盘自身盘心**（显式 T(−c)·S·T(+c)，见「实施形态」自查①）——整堆缩放会把三块盘黏到窗口中心，读掉「各自悬浮」；
- B 收散（原型 vanishReplay）：scaleY→HoloExitScaleYTo + opacity→0（280ms；缩放曲线 0.7,0,0.84,0，不透明度走 CSS 默认 ease=holoExitOpacityEasing，r4d 审查修复）；OverlayController 退场计时由写死的轮盘 ExitDurationMs 改为 _radial.CurrentExitMs——否则收散在 167ms 处被掐掉六成；
- C 子盘生长（原型 morphChildPoly）：主盘行终形（RowQuad 0.92..0.998）→子盘 Outline 逐顶点插值（LerpQuad+EaseOutCubic），rows 先就位、落定后盘体垫到文字下（r4b 双层结构兑现 placeBodyUnderRows）；到位后静置 holoChildHoldMs 再落盘体并摘 CompositionTarget.Rendering 钩子（M6 纪律；静置为 r4d 审查修复）；
- 新令牌 holoEnterOpacityFrom=0.4（原型 panel.animate opacity 起始 .4）；
- 顺带采纳 c1e 审查 P2#1：窗口 ResetInteraction 里一并复位 _holoDown/_holoPressed。

## 实施形态（教训记录，reviewer 按此对照）
HoloPanelView.cs 采**整文件重写**（两段载荷直写，未走 compile-change 表格）：本单表格曾按多行块试装两轮，暴露脚本两处结构性约束——①单元格首段被 trim（首行缩进丢失）；②同轮串行落盘行号互不补偿，多行块行号账差一即 FAIL。故大体量文件回归「直写终形」先例（r4b 同法），表格只承载单行/小块接缝。
- 重写基线（440 行版）快照：docs/changes/radial-holo-panels-r4c-rollback/HoloPanelView.cs（19534 字节，sha256 4a239d91…9625a88）；
- 首轮半应用（两条）已经 compile-change --rollback 全量还原（7 文件逐字节回快照）后再重写；
- r4c 落定时 658 行（含审查前两处自查修正与 StepMorph 测试缝）；r4d 修复轮后为 716 行。r4c 落定时的内容：新增 usings（Media.Animation/App.Design）、三盘 EnterT 与生长状态字段、AssembleFaces 组合变换、PrepareEntrance/PlayEntrance/PlayExit/ResetAnimationState/ExitMs、StartMorph/OnMorphFrame/FinishMorph/CancelMorph、Rebuild(bool morphChild)、DrawPanel 拆分为 DrawBody/DrawRows、OpenChild 生长接线。
- r3a 审查 P2#1/P2#2（RadialRingVisual/SectorGeometry 的「四种形态」措辞）**移出本单**：纯注释改动与动效代码同单会让审查/回滚互相牵连，另行小单处理。
- 审查前自查（主会话复读落盘文本）修正两处，均在本文件内：①缩放轴心原写法取 RenderTransformOrigin(0.5,0.5)——面画布无显式尺寸，而 Canvas 的期望尺寸是子元素期望尺寸的累加，其包围盒与盘无关，按它取原点会把缩放轴甩到任意位置；改为显式 T(−c)·S·T(+c)（c=盘心，SetFaceCenters 随 Rebuild 刷新）。②FinishMorph 原只置空引用、未把生长多边形从 _childBody 摘掉，终形（无倒角、带描边）会留在倒角四角露「耳朵」并被落影压色；补 Children.Remove。
- 行为回归锁（新增 tests/WinQuick.Core.Tests/HoloPanelViewTests.cs，r4c 时 5 条，r4d 后 11 条）：入场缩放绕盘自身中心（盘心为不动点、盘心上方 100px 压到 2px；含子盘心 y≠300 的判别位）、视差平移不被入场缩放吞掉、视差偏移后命中按同一份偏移解析（行带左缘外 1px：无偏移不中、偏移后命中）、子盘生长中途在起止形之间且落定后不留生长多边形、关动效瞬现且视差不进且 ExitMs=0。为可测把生长步进抽成带时间参数的 internal StepMorph（渲染回调只是传时钟差）。

- r4d（审查修复轮，docs/changes/radial-holo-panels-r4d.md）在本文件内追改：休眠透明度 ResetForDormancy、收散两通道分曲线且从当前值起步、浮现淡入走入场曲线、生长「到位→静置→落盘体」、起点补偿视差差值、动效开关改实时取（Func<bool>）、IsMorphHooked 测试缝、BuildPlan 接 FitChild。

## 变更表
（<NL>=换行；「新内容」首段一律空段——compile-change 对单元格首段做 trim，缩进行必须放第二段起，r4b 同款约定；锚点留空=锚定该位置的既有空行，空段落在本来就空的地方。行号=轮到该行时点的文件坐标，RadialWindow 六行累计漂移已折入：+5/+2/+2/+2/+2。）

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | src/WinQuick.App/Radial/RadialWindow.cs | 939 | } | 1 | <NL>        // c1e 审查 P2#1 采纳（r4c）：按下旗标随 Park/切形态一并复位——按住期间失焦收不到 MouseUp，<NL>        // 残留 true 会让下一轮「抬起无按下」被放行，可能误触 dismiss。<NL>        _holoDown = false;<NL>        _holoPressed = null;<NL>    } |
| 2 | src/WinQuick.App/Radial/RadialWindow.cs | 973 | if (!AnimationsEnabled()) | 1 | <NL>        if (_holo is { } hz) { hz.PrepareEntrance(); return; } // r4c：面板堆入场通道自走（轮盘 _scale/_rotate 不在 holo 树上）<NL>        if (!AnimationsEnabled()) |
| 3 | src/WinQuick.App/Radial/RadialWindow.cs | 1003 | var motion = _tokens.Motion; | 1 | <NL>        if (_holo is { } he) { he.PlayEntrance(); return; } // r4c：轮盘通道的 SetHover(-1) 与入场计划都在面板堆之外<NL>        var motion = _tokens.Motion; |
| 4 | src/WinQuick.App/Radial/RadialWindow.cs | 1056 | var motion = _tokens.Motion; | 1 | <NL>        if (_holo is { } hx) { hx.PlayExit(); return; } // r4c：收散由盘级 scaleY/opacity 承担<NL>        var motion = _tokens.Motion; |
| 5 | src/WinQuick.App/Radial/RadialWindow.cs | 1083 | _scale.BeginAnimation(ScaleTransform.ScaleXProperty, null); | 1 | <NL>        if (_holo is { } hr) hr.ResetAnimationState(); // r4c：面板堆通道一并复位；轮盘三行对孤儿视图是幂等空转，保持不动<NL>        _scale.BeginAnimation(ScaleTransform.ScaleXProperty, null); |
| 6 | src/WinQuick.App/Radial/RadialWindow.cs | 1093 |  | 1 | <NL>    /// <summary>本轮退场实际时长（r4c）：面板堆取 HoloExitMs、轮盘取全局 ExitDurationMs——<NL>    /// OverlayController 的 _exitTimer 用它，收散不再被轮盘 167ms 截断。</summary><NL>    internal int CurrentExitMs => _holo is { } hq ? hq.ExitMs : _tokens.Motion.ExitDurationMs;<NL> |
| 7 | src/WinQuick.App/Hosting/OverlayController.cs | 910 |  | 2 | <NL>        var exitMs = _radial.CurrentExitMs; // r4c：退场计时随形态（面板堆收散 280 / 轮盘 167），写死轮盘值会截断收散 |
| 8 | src/WinQuick.Core/Design/DesignTokens.cs | 502 |  | 1 | <NL>    /// <summary>浮现起始不透明度（原型 panel.animate opacity 起始 .4；六帧表首帧取它）。</summary><NL>    public double HoloEnterOpacityFrom { get; init; } = 0.4;<NL> |
| 9 | design/tokens.json | 128 | "holoEnterMs": 440, | 2 | <NL>    "holoEnterMs": 440,<NL>    "holoEnterScaleYFrom": 0.02,<NL>    "holoEnterOpacityFrom": 0.4, |

- 为什么：动效公式/落影/视差已就位，缺通道接线则静置透视轮廓差仅 ±4%、读不出 3D（用户实测诊断）；CurrentExitMs 是「收散被截断」的直接修复。
- 影响面：仅 holo 分流后的通道与退场计时取值；轮盘路径零触碰（序号 2–5 全部是 holo 命中时的早退分支/旁路复位）。
- 回滚方式：接缝 9 行反操作（r4c.rollback.json 快照）；HoloPanelView 恢复 r4c-rollback/HoloPanelView.cs（440 行基线）。

## expect_after

| 文件 | 包含 |
|---|---|
| src/WinQuick.App/Radial/HoloPanelView.cs | private void StartMorph(PanelSpec spec, string title) |
| src/WinQuick.App/Radial/HoloPanelView.cs | MotionSplines.FromTo(st.ScaleY, 1.0, dur, _motion.HoloEnterEasing) |
| src/WinQuick.App/Radial/RadialWindow.cs | internal int CurrentExitMs |
| src/WinQuick.App/Radial/RadialWindow.cs | _holoDown = false; |
| src/WinQuick.App/Hosting/OverlayController.cs | var exitMs = _radial.CurrentExitMs; |
| src/WinQuick.Core/Design/DesignTokens.cs | HoloEnterOpacityFrom |
| design/tokens.json | holoEnterOpacityFrom |
| src/WinQuick.App/Radial/HoloPanelView.cs | internal void StepMorph(double elapsedMs) |
| tests/WinQuick.Core.Tests/HoloPanelViewTests.cs | public class HoloPanelViewTests |

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑；补丁应用与编译验证分两次执行——r4c 执行记录。）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo && grep -cF "hz.PrepareEntrance()" src/WinQuick.App/Radial/RadialWindow.cs && grep -cF "hr.ResetAnimationState()" src/WinQuick.App/Radial/RadialWindow.cs && grep -cF "_radial.CurrentExitMs" src/WinQuick.App/Hosting/OverlayController.cs && grep -cF "HoloEnterOpacityFrom" src/WinQuick.Core/Design/DesignTokens.cs && grep -cF "holoEnterOpacityFrom" design/tokens.json && ! grep -qF ".RenderTransformOrigin" src/WinQuick.App/Radial/HoloPanelView.cs && grep -cF "_childBody.Children.Remove(poly);" src/WinQuick.App/Radial/HoloPanelView.cs && grep -cF "SetFaceCenters();" src/WinQuick.App/Radial/HoloPanelView.cs && dotnet test tests/WinQuick.Core.Tests --filter HoloPanelViewTests --nologo && python -I -c "import json;json.load(open(r'design/tokens.json',encoding='utf-8'));print('tokens-json-ok')"
```
（预期：0 error；13 绿；七条 grep 各 =1；HoloPanelViewTests 11 绿（r4d 后）；tokens-json-ok。）
