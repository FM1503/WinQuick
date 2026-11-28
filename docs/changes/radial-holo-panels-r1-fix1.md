---
slug: radial-holo-panels-r1-fix1
tier: M
status: approved
date: 2026-11-24
changed-files: tests/WinQuick.Core.Tests/PanelLayout3DTests.cs
review: quick
---

# 变更单（M）：r1-fix1——RowQuadAt 用例断言自错修正（规格 docs/specs/radial-holo-panels.md，approved）

## 根因
r1 该用例把 Expected 写成「左缘在 t0 处的插值」，而 band[0] 是 92% 列位点；tilt=14 时左右缘同 t 的 y 不同，断言必然红。**实现与原型 rowBandQuad 逐式一致是正确的**——测试自己错（CenterZonesTests 头注同款病：实现、断言一起错会全绿假象；这里幸而断言按左缘、实现按列位,不一致反而暴露了）。修正：整数矩形精确钉 t 换算 + 原型参数留冒烟 + 教训入注释。

- 改什么：PanelLayout3DTests.cs 的 RowQuadAt_ToolRow 方法（109..118）重写。
- 为什么：r1 唯一红项定性为测试断言错误，非实现缺陷。
- 影响面：仅测试文件一个方法体。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-r1-fix1.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | tests/WinQuick.Core.Tests/PanelLayout3DTests.cs | 109 | [Fact] | 10 | <NL>    [Fact]<NL>    public void RowQuadAt_ToolRow_MatchesPrototypeParameters()<NL>    {<NL>        // 先用整数矩形把 t 换算钉死（t=(headH+index·rowH)/panelH；矩形上所有值精确，行号错一档必红）<NL>        var rect = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);<NL>        var exact = PanelLayout3D.RowQuadAt(rect, 80, 10, 20, 2, 0.92, 0.998);<NL>        Assert.Equal(60 + 0.625 * 80, exact[0].Y, Eps);<NL>        Assert.Equal(60 + 0.875 * 80, exact[2].Y, Eps);<NL>        Assert.Equal(0 + 0.92 * 200, exact[0].X, Eps);<NL>        Assert.Equal(0 + 0.998 * 200, exact[1].X, Eps);<NL>        // 原型「工具行」接线冒烟：MW=320/HEAD=30/RH=34/8 组→mH=316，i=1，tilt=14。<NL>        // 上一版教训：tilt≠0 时左缘与 92% 列位点的 y 不同，Expected 取左缘插值是测试自错非实现错（CenterZones 注释同款病，留档）。<NL>        var q = PanelLayout3D.PanelQuad(355, 300, 320, 316, 0, 14);<NL>        var band = PanelLayout3D.RowQuadAt(q, 316, 30, 34, 1, 0.92, 0.998);<NL>        Assert.True(band[0].Y < band[2].Y);<NL>        Assert.True(band[1].X > band[0].X);<NL>        Assert.True(band[0].Y > q[0].Y);<NL>    } |

## expect_after

| 文件 | 包含子串 |
|---|---|
| tests/WinQuick.Core.Tests/PanelLayout3DTests.cs | 先用整数矩形把 t 换算钉死 |
| tests/WinQuick.Core.Tests/PanelLayout3DTests.cs | 行号错一档必红 |

## 验证

（各步显式 timeout ≤120000ms；在 D:/Work/WinQuick 根目录执行；仅以下两条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r1-fix1.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo
```