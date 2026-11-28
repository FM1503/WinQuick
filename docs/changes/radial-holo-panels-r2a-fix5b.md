---
slug: radial-holo-panels-r2a-fix5b
tier: M
status: approved
date: 2026-11-24
changed-files: tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs, docs/tasks/radial-holo-panels-r2a-fix5.md, docs/changes/radial-holo-panels-r2a-fix5.md, docs/tasks/radial-holo-panels-r2c-c1a1.md, docs/changes/radial-holo-panels-r2c-c1a1.md
review: quick
---

# 变更单（M）：r2a-fix5b——公式笔误订正 + c1a1 AC1 阈值勘误（规格 docs/specs/radial-holo-panels.md，approved）

## 根因
fix5 落地后第 4 条复算脚本暴露决策层两处算式笔误：一、注释链 Δy 写成 154·sR（正确=BR.Y−TR.Y=316·sR，因 h/2=158 对应两端点、全高投影为 316·sR）；二、脚本第 2/3 位沿用 154*sR 与 223-77*sR（正确 316*sR=302.9698、300-77*sR=226.1751——预期输出列本来就对）。另 c1a1 的 AC1 阈值 ≥7 为笔误：RingForm.cs 六处 Edit 结构上恰产出 6 行 HoloPanels，应为 ≥6。断言与容差全程未动（7/7 已绿）。

## 改动清单表（5 处 Edit）

| 序号 | 文件 | 旧 | 新 |
|---|---|---|---|
| 1 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | `        // sR=900/(900+160·sin14°)、TR.Y=300−158·sR、t=(30+51)/316、Δy=154·sR、行心=TR.Y+t·Δy` | `        // sR=900/(900+160·sin14°)、TR.Y=300−158·sR、t=(30+51)/316、Δy=316·sR、行心=TR.Y+t·Δy=300−77·sR` |
| 2 | docs/tasks/radial-holo-panels-r2a-fix5.md | `| AC3 公式链复算自证 | 静态 | node -e "const sR=900/(900+160*Math.sin(14*Math.PI/180)),sL=900/(900-160*Math.sin(14*Math.PI/180));console.log((300-158*sR).toFixed(4),(154*sR).toFixed(4),(223-77*sR).toFixed(4),(300-94*sL).toFixed(4),(300-94*sR).toFixed(4))" | 148.5151 302.9698 226.1751 201.7755 209.8761 | 5s |` | `| AC3 公式链复算自证 | 静态 | node -e "const sR=900/(900+160*Math.sin(14*Math.PI/180)),sL=900/(900-160*Math.sin(14*Math.PI/180));console.log((300-158*sR).toFixed(4),(316*sR).toFixed(4),(300-77*sR).toFixed(4),(300-94*sL).toFixed(4),(300-94*sR).toFixed(4))" | 148.5151 302.9698 226.1751 201.7755 209.8761 | 5s |` |
| 3 | docs/changes/radial-holo-panels-r2a-fix5.md | `node -e "const sR=900/(900+160*Math.sin(14*Math.PI/180)),sL=900/(900-160*Math.sin(14*Math.PI/180));console.log((300-158*sR).toFixed(4),(154*sR).toFixed(4),(223-77*sR).toFixed(4),(300-94*sL).toFixed(4),(300-94*sR).toFixed(4))"`（该串出现一处：验证节（决策层原称两处系计数疏漏；改动清单表「旧」列为历史引用不改、「新」列由本单序号 7 订正）） | `node -e "const sR=900/(900+160*Math.sin(14*Math.PI/180)),sL=900/(900-160*Math.sin(14*Math.PI/180));console.log((300-158*sR).toFixed(4),(316*sR).toFixed(4),(300-77*sR).toFixed(4),(300-94*sL).toFixed(4),(300-94*sR).toFixed(4))"` |
| 4 | docs/tasks/radial-holo-panels-r2c-c1a1.md | `| AC1 Edit 落位 | 静态 | grep -c "HoloPanels" src/WinQuick.App/Radial/RingForm.cs 与 grep -c "_mainIdx" src/WinQuick.App/Radial/HoloPanelView.cs、grep -c "public int MenuIndex" src/WinQuick.App/Radial/HoloPanelView.cs | ≥7、≥3、1 | 5s |` | `| AC1 Edit 落位（fix5b 勘误：RingForm 六处 Edit 结构上限=6，≥7 系决策层笔误；worker 停报正确） | 静态 | grep -c "HoloPanels" src/WinQuick.App/Radial/RingForm.cs 与 grep -c "_mainIdx" src/WinQuick.App/Radial/HoloPanelView.cs、grep -c "public int MenuIndex" src/WinQuick.App/Radial/HoloPanelView.cs | ≥6、≥3、1 | 5s |` |
| 5 | docs/changes/radial-holo-panels-r2c-c1a1.md | `grep -c "HoloPanels" src/WinQuick.App/Radial/RingForm.cs && grep -c "_mainIdx" src/WinQuick.App/Radial/HoloPanelView.cs`（验证节，若文中含 ≥7 表述一并改为 ≥6） | 同串不变（grep 本身无阈值语义；仅当该文档出现「≥7」或「预期为 ≥7」文字时替换为「≥6（fix5b 勘误）」） |

- 为什么：决策层笔误的即时勘误；断言未动、7/7 全绿不受影响；复算脚本从此与注释公式逐字一致。
- 影响面：1 行注释 + 4 处文档串。
- 回滚方式：Edit 反操作。

## 验证

（timeout ≤120000ms；仅以下三条串联，表外禁跑）

```bash
grep -c "154·sR\|154\\*sR\|223-77" tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs docs/tasks/radial-holo-panels-r2a-fix5.md docs/changes/radial-holo-panels-r2a-fix5.md | grep -v ":0" ; node -e "const sR=900/(900+160*Math.sin(14*Math.PI/180)),sL=900/(900-160*Math.sin(14*Math.PI/180));console.log((300-158*sR).toFixed(4),(316*sR).toFixed(4),(300-77*sR).toFixed(4),(300-94*sL).toFixed(4),(300-94*sR).toFixed(4))" && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo
```
（第一条预期：无输出（所有计数 0——grep -v ":0" 过滤后为空即过，退出码非零则改判据为逐文件 grep -c 全 0，贴原文汇报）；第二条预期 `148.5151 302.9698 226.1751 201.7755 209.8761`；第三条预期 失败 0 通过 7。）