---
slug: radial-holo-panels-r2a-fix1
tier: M
status: approved
date: 2026-11-24
changed-files: tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs
review: quick
---

# 变更单（M）：r2a-fix1——补交被转录遗漏的 PanelStackLayoutTests（规格 docs/specs/radial-holo-panels.md，approved）

- 改什么：新建 tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs（7 案：主盘 316 几何/快捷盘缘隙 23/子盘工具位 705·223/小窗口夹取 263/双列列序/层序对照/行内+题带 null）。
- 为什么：r2a 轮 worker 转录把序号 7 整行漏掉（落盘的新文件标记行仅 1 处），计划层回归锁缺失；本文件内容与 r2a 原序号 7 语义一致（QuickPanel 案去掉了当时的同义反复式冗余断言，只留缘隙 177 的钉值——该简化为决策层授权）。
- 影响面：仅新增测试文件；PanelStackLayout.cs/PanelLayout3D 等零改动。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-r2a-fix1.rollback.json（新文件回滚=删除）。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | - | - | - | <NEWFILE>using WinQuick.Core.Radial;<NL><NL>namespace WinQuick.Core.Tests;<NL><NL>/// <summary><NL>/// 整盘计划与命中解析的回归锁：数值逐项钉死原型 buildFlat/renderChildFlat 的布局段。<NL>/// 分工：PanelLayout3DTests 锁单面板公式，本类锁「三面板怎么摆 + 点谁中谁」——<NL>/// R2b/R2c 渲染与分流只允许消费本层结果，观感对不上时先用这些数值定位谁漂了。<NL>/// </summary><NL>public class PanelStackLayoutTests<NL>{<NL>    private const double Eps = 1e-6;<NL><NL>    [Fact]<NL>    public void MainPanel_PrototypeGeometry()<NL>    {<NL>        // 原型：MW=320、RH=34、8 组 → mH=316；顶缘 142；主盘行 1 顶边 y=142+30+34<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, mainCount: 8);<NL>        Assert.Equal(316, plan.Main.Height, Eps);<NL>        Assert.Equal(8, plan.Main.Rows);<NL>        var r1 = plan.MainRowQuad(1);<NL>        Assert.Equal(142 + 30 + 34, r1[0].Y, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void QuickPanel_PrototypeEdgeGap23()<NL>    {<NL>        // 原型：快捷盘右缘=177、主盘左缘=195 → 缘隙 23<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, quickCount: 4);<NL>        Assert.NotNull(plan.Quick);<NL>        Assert.Equal(177, plan.Quick!.CenterX + PanelStackPlanBuilder.NarrowWidth / 2, Eps);<NL>        Assert.Equal(4, plan.Quick.Count);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildToolPanel_SizePositionRow1()<NL>    {<NL>        // 原型「工具」13 项→双列 7 行 ch=30+7*30+14=254；x=355+160+40+150=705；i=1 行心 223 不夹<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var c = plan.Child!;<NL>        Assert.Equal(254, c.Height, Eps);<NL>        Assert.Equal(705, c.CenterX, Eps);<NL>        Assert.Equal(223, c.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildPanel_ClampsInSmallerArea()<NL>    {<NL>        // 产品可用高可能小于原型 600：areaH=400 时 i=7（行心 427）夹到 400-127-10=263<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 400, 8, 4, (13, 7));<NL>        Assert.Equal(263, plan.Child!.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void TwoColumnChild_IndexMapping()<NL>    {<NL>        // 双列列序=floor(i/rows)（原型逐式）：i=8 在 i=1 同 row 的右侧、同高<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var a = plan.ChildRowQuad(1);<NL>        var b = plan.ChildRowQuad(8);<NL>        Assert.True(b[0].X > a[0].X + 10);<NL>        Assert.Equal(a[0].Y, b[0].Y, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_LayerOrderChildWinsOnOverlap()<NL>    {<NL>        // 人工重叠面：层序反了必红（原型默认不重叠，小窗口分流后可能重叠——命中必须与渲染同序）<NL>        var main = new PanelSpec(0, 0, 400, 4, 50, 0, 0, false);<NL>        var child = new PanelSpec(0, 0, 400, 2, 50, 0, 0, false);<NL>        var plan = new PanelStackPlan(main, null, child);<NL>        var hit = PanelStackHit.Resolve(0, 0, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Child, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_MainRowInsideAndHeadBandNull()<NL>    {<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var mr = plan.MainRowQuad(0);<NL>        var cx = (mr[0].X + mr[2].X) / 2;<NL>        var cy = (mr[0].Y + mr[2].Y) / 2;<NL>        var hit = PanelStackHit.Resolve(cx, cy, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Main, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>        // 题带点（y=150）不属任何行带 → null（原型语义：非行区不改悬停）<NL>        Assert.True(PanelStackHit.Resolve(355, 150, plan) is null);<NL>    }<NL>}<NL> |

## expect_after

| 文件 | 包含子串 |
|---|---|
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | public class PanelStackLayoutTests |
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | ChildToolPanel_SizePositionRow1 |
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | Hit_LayerOrderChildWinsOnOverlap |
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | QuickPanel_PrototypeEdgeGap23 |

## 验证

（各步显式 timeout ≤120000ms；在 D:/Work/WinQuick 根目录执行；仅以下三条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix1.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo
```