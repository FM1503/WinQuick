---
slug: radial-holo-panels-r2a-fix5
tier: M
status: approved
date: 2026-11-24
changed-files: tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs
review: quick
---

# 变更单（M）：r2a-fix5——注释去手抄数字改公式链（依据 r2a-fix4 审查 P1×2/P2；规格 docs/specs/radial-holo-panels.md，approved）

## 根因
手抄数字作为「正源存档」连续三轮失真（fix3 链末位、fix4 中间值 TR.Y/Δy 与 14.4pt）——同一个错误模式重复到第 N 次时，修数据无效，要修模式：**注释从此不含小数，公式即真源**；终值唯一落点=断言与容差本身；「定位谁漂了」由 test-report 附可执行 node 复算脚本承担。附带修正 r2a-fix4 变更单根因节的口径（三处空行中 L29/L55 属合理代码分组、当时未清亦不该清）。

## 改动清单表（2 处 Edit；old 先 grep 唯一）

| 序号 | 旧（整块，\n 为换行） | 新（整块） |
|---|---|---|
| 1 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs · `        // 倾角反号真防线（r2a-fix3/reviewer P1；fix4 订正数字链）：tilt>0 左缘近→同 t 行带缘点 y 左 201.776\n        // < 右 209.876（逐角缩放两缘差 ~14.4pt）；MainTiltDeg 反号两值互换、此线必红` | `        // 倾角反号真防线（r2a-fix3/reviewer P1；fix5 起注释只写公式不抄数字）：缘点 y=300−94·s(±tilt)，\n        // s=900/(900∓160·sin MainTiltDeg)→tilt>0 左缘 s 大、y 更小；MainTiltDeg 反号两缘互换、此线必红` |
| 2 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs · `        // 行心独立手算链（fix4 按 reviewer 复算值订正）：sR=900/938.7075=0.9587651 → TR.Y=148.5154、\n        // t=81/316、Δy=302.9693 → 行心=148.5154+0.2563291×302.9693≈226.1751（钉 226.175±0.01）` | `        // 行心公式链（fix5：手抄小数退役，公式可复算、终值以断言为准）：\n        // sR=900/(900+160·sin14°)、TR.Y=300−158·sR、t=(30+51)/316、Δy=316·sR、行心=TR.Y+t·Δy=300−77·sR` |

- 为什么：修模式不修数据；两轮审查实证手抄链必失真。
- 影响面：仅两注释块（4 行→4 行）；断言/容差/代码零触碰。
- 回滚方式：Edit 反操作。

## 验证

（timeout ≤120000ms；仅以下四条串联，表外禁跑）

```bash
grep -c "201.776\|209.876\|148.5154\|302.9693\|14.4pt" tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | grep -qx 0 && grep -c "226.1755\|0.9587636" tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | grep -qx 0 && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && node -e "const sR=900/(900+160*Math.sin(14*Math.PI/180)),sL=900/(900-160*Math.sin(14*Math.PI/180));console.log((300-158*sR).toFixed(4),(316*sR).toFixed(4),(300-77*sR).toFixed(4),(300-94*sL).toFixed(4),(300-94*sR).toFixed(4))"
```
（第 3 条预期 失败 0 通过 7；第 4 条预期输出 148.5151 302.9698 226.1751 201.7755 209.8761——行心复算值 ∈ 断言容差即公式链自洽）