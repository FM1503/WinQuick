---
slug: radial-holo-panels-r2a-fix3
tier: M
status: approved
date: 2026-11-24
changed-files: tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs
review: quick
---

# 变更单（M）：r2a-fix3——倾角反号真防线 + 独立钉值（依据 r2a-fix2 审查 P1/P2；规格 docs/specs/radial-holo-panels.md，approved）

- 改什么：L29 断言改 band[1].Y > band[0].Y（tilt 反号即翻，真防线）；L47 注释措辞去「同式交叉」不实声明；L52-54 同式交叉三行改独立手算钉值 226.175±0.01。
- 为什么：fix2 审查 P1——旧断言 band[1].Y>q[0].Y 在 MainTiltDeg 反号后照绿（20 案无倾角符号防线=静默观感反转漏洞）；P2——CenterY 与 Builder 同式属自洽循环。
- 影响面：仅测试三处；源码零改动。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-r2a-fix3.rollback.json。

## 变更表（行号降序，防连锁漂移；均据 sed -n 实况勘定）

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 52 | var mo = plan.Main.Outline | 3 | <NL>        // sR=900/(900+160·sin14°)=0.9587636 → TR.Y=148.5154、t=81/316、Δy=302.9693 → 行心≈226.1755（独立手算）<NL>        Assert.Equal(226.175, c.CenterY, 0.01); // r2a-fix3 独立钉值替换同式交叉=自洽循环（reviewer P2） |
| 2 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 47 | 行心 y=主盘右缘 | 1 | <NL>        // 行心 y=主盘右缘 TR..BR 按 (HEAD+(i+0.5)RH)/mH——r2a-fix3 改独立手算钉值验证（见下方 CenterY 断言） |
| 3 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 29 | band[1].Y > q[0].Y | 1 | <NL>        // 倾角反号真防线（r2a-fix3/reviewer P1）：tilt>0 左缘近→同 t 左缘 y 小于右缘；MainTiltDeg 反号此线必红<NL>        Assert.True(band[1].Y > band[0].Y); |

## expect_after

| 文件 | 包含子串 |
|---|---|
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | Assert.True(band[1].Y > band[0].Y); |
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | Assert.Equal(226.175, c.CenterY, 0.01); |
| tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 倾角反号真防线 |

## 验证

（timeout ≤120000ms；仅这两条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix3.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo
```