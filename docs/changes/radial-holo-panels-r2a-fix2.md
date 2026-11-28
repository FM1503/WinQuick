---
slug: radial-holo-panels-r2a-fix2
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.Core/Radial/PanelStackLayout.cs, tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs
review: quick
---

# 变更单（M）：r2a-fix2——逐角投影认知修正：EdgeGap 代码为准、行心右缘插值、测试倾斜感知钉值（规格 docs/specs/radial-holo-panels.md，approved）

## 根因（决策层复算，fix1 的三条红各归其位）
一、MainPanel/TwoColumn 两条红=测试钉值把逐角投影当整体缩放：PanelQuad 各角按自己的 dz 缩放，tilt≠0 时同一 t 的左缘 y 与右缘 y 差约 3-4px（源码 RowBandQuad 与原型逐式一致、无误）。二、QuickPanel 红=钉值与源码各抄了原型的一面：原型代码 QUICK_X=82（→右缘 177、缘距 18），原型注释「快捷右缘 172…留 23px」是面板加宽前的过时手记——**以代码为准**，EdgeGap=23 是源码错。三、Builder 行中心 y 用 s=1 朴素式，原型 from0 取行带右缘中点（TR..BR 插值）——观感上子盘贴行位置差 ~3px，与原型逐式对齐。

- 改什么：PanelStackLayout.cs 的 EdgeGap（112）、头注数值行（100）、Builder doc 两行（118-119）、rowY 行（141）；PanelStackLayoutTests.cs 整篇重写（7 案，钉值倾斜感知）。
- 为什么：fix1 三红的定性修复；原型代码为观感单一真源。
- 影响面：Core 计划层与其测试；PanelLayout3D 零改动。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-r2a-fix2.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 141 | var rowY = (centerY | 1 | <NL>            var mo = main.Outline(); // 行中心 y=主盘右缘 TR..BR 按 t 插值（原型 from0 取行带右缘中点；<NL>            var rowY = mo[1].Y + (mo[2].Y - mo[1].Y) * t; // tilt≠0 左右缘同 t 不等高，朴素中心式会漂 ~3px——r2a-fix2 根因三） |
| 2 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 118 | 行中心 y 只依赖行参数 | 2 | <NL>    /// 子盘心 y=悬停行中心经 ClampPanelCenterY 夹取；行中心 y 取主盘右缘 TR..BR 插值（原型<NL>    /// from0=行带右缘中点；「左右缘同 t 等高」是误判——逐角投影下不等高，r2a-fix2 根因修正）。 |
| 3 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 112 | EdgeGap = 23 | 1 |     public const double EdgeGap = 18; // 原型代码为准：QUICK_X=82→右缘 177、主盘左缘 195→缘距 18；原型注释「留 23px/172」是过时手记（r2a-fix2 根因二：注释与代码打架时以代码为准并回填注释） |
| 4 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 100 | 缘隙 23 | 1 | <NL>/// MW=320、RH=34、CW=300、CRH=30、快捷盘宽 190、主盘↔快捷盘缘距 18（原型 QUICK_X=82）、子盘缘隙 40、子盘 z=55、 |
| 5 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | - | - | - | <NEWFILE>using WinQuick.Core.Radial;<NL><NL>namespace WinQuick.Core.Tests;<NL><NL>/// <summary><NL>/// 整盘计划与命中解析的回归锁：数值逐项对照原型 buildFlat/renderChildFlat 的布局段。<NL>/// 分工：PanelLayout3DTests 锁单面板公式，本类锁「三面板怎么摆 + 点谁中谁」——<NL>/// R2b/R2c 渲染与分流只允许消费本层结果，观感对不上时先用这些数值定位谁漂了。<NL>///<NL>/// r2a-fix2 根因留档：一、上一版钉值把逐角投影当整体缩放（tilt≠0 左右缘同 t 不等高）；<NL>/// 二、快捷盘缘距抄了原型过时注释（23），原型代码实为 18——代码与注释打架以代码为准；<NL>/// 三、Builder 行心从朴素中心式改为原型同款右缘 TR..BR 插值。<NL>/// </summary><NL>public class PanelStackLayoutTests<NL>{<NL>    private const double Eps = 1e-6;<NL><NL>    [Fact]<NL>    public void MainPanel_PrototypeGeometry()<NL>    {<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, mainCount: 8);<NL>        Assert.Equal(316, plan.Main.Height, Eps);<NL>        Assert.Equal(8, plan.Main.Rows);<NL>        // 行带顶边 y 用左缘 TL..BL 插值钉死（RowQuad 取 x0=0 时精确落在左缘）<NL>        var q = plan.Main.Outline();<NL>        var t = (PanelSpec.HeadHeight + 34) / 316.0;<NL>        var band = plan.Main.RowQuad(1, 0.0, 1.0);<NL>        Assert.Equal(q[0].Y + (q[3].Y - q[0].Y) * t, band[0].Y, Eps);<NL>        Assert.True(band[1].Y > q[0].Y); // 右缘起点比左缘深（tilt 语义对照：反号必红）<NL>    }<NL><NL>    [Fact]<NL>    public void QuickPanel_PrototypeEdgeGap18()<NL>    {<NL>        // 原型代码：QUICK_X=82 → 右缘 177；缘距回归 23 必红<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, quickCount: 4);<NL>        Assert.NotNull(plan.Quick);<NL>        Assert.Equal(82, plan.Quick!.CenterX, Eps);<NL>        Assert.Equal(177, plan.Quick.CenterX + PanelStackPlanBuilder.NarrowWidth / 2, Eps);<NL>        Assert.Equal(4, plan.Quick.Count);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildToolPanel_SizePositionRow1()<NL>    {<NL>        // 「工具」13 项→双列 7 行 ch=254；x=355+160+40+150=705；<NL>        // 行心 y=主盘右缘 TR..BR 按 (HEAD+(i+0.5)RH)/mH 插值（与 Builder 同式，交叉验证 Builder 接线）<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var c = plan.Child!;<NL>        Assert.Equal(254, c.Height, Eps);<NL>        Assert.Equal(705, c.CenterX, Eps);<NL>        var mo = plan.Main.Outline();<NL>        var t = (PanelSpec.HeadHeight + 1.5 * PanelStackPlanBuilder.MainRowHeight) / 316.0;<NL>        Assert.Equal(mo[1].Y + (mo[2].Y - mo[1].Y) * t, c.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildPanel_ClampsInSmallerArea()<NL>    {<NL>        // areaH=400：允许上限 400-127-10=263；i=7 行心 ≈421 必夹到 263<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 400, 8, 4, (13, 7));<NL>        Assert.Equal(263, plan.Child!.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void TwoColumnChild_IndexMapping()<NL>    {<NL>        // 列序=floor(i/rows)（原型逐式）：i=8 比 i=1 右移半盘宽；纵向同列对比 i=7（col1 row0）<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var a = plan.ChildRowQuad(1);<NL>        var b = plan.ChildRowQuad(8);<NL>        var row0 = plan.ChildRowQuad(7);<NL>        Assert.True(b[0].X - a[0].X > 100);<NL>        Assert.True(b[0].Y > row0[0].Y + 5);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_LayerOrderChildWinsOnOverlap()<NL>    {<NL>        // 人工重叠面：层序与渲染同序 Child→Quick→Main，反了必红<NL>        var main = new PanelSpec(0, 0, 400, 4, 50, 0, 0, false);<NL>        var child = new PanelSpec(0, 0, 400, 2, 50, 0, 0, false);<NL>        var plan = new PanelStackPlan(main, null, child);<NL>        var hit = PanelStackHit.Resolve(0, 0, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Child, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_MainRowInsideAndHeadBandNull()<NL>    {<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var mr = plan.MainRowQuad(0);<NL>        var cx = (mr[0].X + mr[2].X) / 2;<NL>        var cy = (mr[0].Y + mr[2].Y) / 2;<NL>        var hit = PanelStackHit.Resolve(cx, cy, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Main, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>        // 题带点不属任何行带 → null（原型语义：非行区不改悬停）<NL>        Assert.True(PanelStackHit.Resolve(355, 150, plan) is null);<NL>    }<NL>} |

## expect_after

| 文件 | 包含子串 |
|---|---|
| src/WinQuick.Core/Radial/PanelStackLayout.cs | public const double EdgeGap = 18; |
| src/WinQuick.Core/Radial/PanelStackLayout.cs | var rowY = mo[1].Y + (mo[2].Y - mo[1].Y) * t; |
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | QuickPanel_PrototypeEdgeGap18 |
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 以代码为准并回填注释 |

## 验证

（各步显式 timeout ≤120000ms；在 D:/Work/WinQuick 根目录执行；仅这三条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix2.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo
```