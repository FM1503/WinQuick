---
slug: radial-holo-panels-r2a-fix4
tier: M
status: approved
date: 2026-11-24
changed-files: tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs
review: quick
---

# 变更单（M）：r2a-fix4——注释正源数字订正 + 空行 artifacts 清除（依据 r2a-fix3 审查 P2×2；规格 docs/specs/radial-holo-panels.md，approved）

## 根因
r2a-fix3 用 compile-change 交付，两处遗留：新内容首段 <NL> 在 L29/L49/L55 造出空行切断连续注释（该模式第三次复发，前次 fix2 报告已明令）；手算注释链数字为我誊错（0.9587636/226.1755），reviewer 独立复算权威值=sR 0.9587651、行心 226.1751、缘点 201.776/209.876。断言行与容差零改动（226.175±0.01 覆盖 226.1751，设计成立）。本单起 fix 类小改一律 Edit 模式。

## 改动清单表（Edit 实现，三处；old_string 先 grep 确认唯一）

| 序号 | 定位 | 旧（整块） | 新（整块） |
|---|---|---|---|
| 1 | ChildToolPanel 注释块（原 L48-51） | `        // 「工具」13 项→双列 7 行 ch=254；x=355+160+40+150=705；\n\n        // 行心 y=主盘右缘 TR..BR 按 (HEAD+(i+0.5)RH)/mH——r2a-fix3 改独立手算钉值验证（见下方 CenterY 断言）\n        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));` | `        // 「工具」13 项→双列 7 行 ch=254；x=355+160+40+150=705；\n        // 行心 y=主盘右缘 TR..BR 按 (HEAD+(i+0.5)RH)/mH 插值（独立手算钉值，见 CenterY 断言）\n        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));` |
| 2 | 行心推导链注释（原 L56 单行） | `        // sR=900/(900+160·sin14°)=0.9587636 → TR.Y=148.5154、t=81/316、Δy=302.9693 → 行心≈226.1755（独立手算）` | `        // 行心独立手算链（fix4 按 reviewer 复算值订正）：sR=900/938.7075=0.9587651 → TR.Y=148.5154、\n        // t=81/316、Δy=302.9693 → 行心=148.5154+0.2563291×302.9693≈226.1751（钉 226.175±0.01）` |
| 3 | 反号防线注释（原 L30 单行） | `        // 倾角反号真防线（r2a-fix3/reviewer P1）：tilt>0 左缘近→同 t 左缘 y 小于右缘；MainTiltDeg 反号此线必红` | `        // 倾角反号真防线（r2a-fix3/reviewer P1；fix4 订正数字链）：tilt>0 左缘近→同 t 行带缘点 y 左 201.776\n        // < 右 209.876（逐角缩放两缘差 ~14.4pt）；MainTiltDeg 反号两值互换、此线必红` |

- 为什么：订正「定位谁漂了」的正源存档数字；清除连续注释块被空行切断的转录 artifacts。
- 影响面：仅注释三块；断言、容差、var plan 等代码行零改动。
- 回滚方式：Edit 反操作（表中旧/新两列互换上回去），改动点唯一可定位。

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑）

```bash
grep -c "226.1755" tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | grep -qx 0; grep -c "0.9587636" tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | grep -qx 0; grep -Pzo "\n\n        // 行心 y=主盘右缘" tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | wc -c | grep -qx 0; dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo
```
（前三条 = 失真数字清零 + L49 空行确已清除；末条预期 失败 0 通过 7。若 grep -P 不可用则改 `awk` 判连续注释行，结果等价即可，贴命令原文汇报。）