---
slug: radial-holo-panels-r2b-fix1
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/HoloPanelView.cs
review: quick
---

# 变更单（M）：r2b-fix1——图标尺寸乘 _scale（依据 r2b 审查 P1；规格 docs/specs/radial-holo-panels.md，approved）

## 根因
r2b 交付里图标位置走单位系（S() 乘 _scale、midY-12 是单位半高），但 Image/Ellipse 的 Width/Height 写死 24（DIP 逻辑单位，不随 scale）。scale≈0.5 时 24 DIP = 约 48 单位宽，压过 band[0].X+38 处的标签文字。决策层规格疏漏（约束了点位缩放未约束尺寸缩放），非 worker 越界。

## 改动清单表（Edit 实现，非 compile-change；三行，缩进保持原样）

| 序号 | 文件 | 定位（唯一锚点子串） | 旧 | 新 |
|---|---|---|---|---|
| 1 | src/WinQuick.App/Radial/HoloPanelView.cs | Image 块内 `Width = 24,` | `                    Width = 24,` | `                    Width = 24 * _scale,` |
| 2 | src/WinQuick.App/Radial/HoloPanelView.cs | Image 块内 `Height = 24,`（紧邻上条 Width 之后） | `                    Height = 24,` | `                    Height = 24 * _scale,` |
| 3 | src/WinQuick.App/Radial/HoloPanelView.cs | else 分支 `new Ellipse { Width = 24, Height = 24, Fill = IconCircle }` | `                var circle = new Ellipse { Width = 24, Height = 24, Fill = IconCircle };` | `                var circle = new Ellipse { Width = 24 * _scale, Height = 24 * _scale, Fill = IconCircle };` |

- 为什么：修 r2b P1（图标尺寸违反 scale 契约压标签）。
- 影响面：仅三行尺寸表达式；语义、颜色、其它几何不动。
- 回滚方式：人工（三行表达式回退为 24），改动点唯一可定位。

## 验证

（timeout ≤120000ms；在 D:/Work/WinQuick 根目录；仅这两条串联，表外禁跑）

```bash
grep -n "24 \* _scale" src/WinQuick.App/Radial/HoloPanelView.cs && dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo
```