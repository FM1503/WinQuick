---
slug: radial-holo-panels-r3a
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/SkinPanel.xaml.cs, src/WinQuick.App/Radial/SkinPanel.xaml, src/WinQuick.App/Radial/RingForm.cs
review: quick
---

# 变更单（M）：R3a——皮肤面板第五形态卡 + 两处「四种形态」文案订正（规格 docs/specs/radial-holo-panels.md，approved）

## 背景
用户拍板：面板堆=第五种形态、默认仍轮盘、可切换。SkinPanel 形态区数组写死四形态；且 SkinPanel.xaml hint「四种形态共用同一套角度区间，命中与交互不变」在第五卡出现后将误导（面板堆非环形、点击展开语义不同），RingForm.cs 头注「本批只做…四种」自 c1a1 起同样失实——文案与实现同轮收口（AGENTS.md：注释解释为什么，也要如实是什么）。

## 改动清单表（3 处 Edit，old 取自 sed 实证文本）

| 序号 | 文件 | 旧（整块） | 新（整块） |
|---|---|---|---|
| 1 | src/WinQuick.App/Radial/SkinPanel.xaml.cs | `            foreach (var form in new[] { RingForm.Pie, RingForm.Rounded, RingForm.Petal, RingForm.Dial })` | `            // 第五卡「面板堆」（r3a，docs/specs/radial-holo-panels.md 用户拍板）：行构建/选中态走通用路，<NL>            // 呈现分流由 RadialWindow.RebuildForSkin 负责；默认仍轮盘（配置不动）。<NL>            foreach (var form in new[] { RingForm.Pie, RingForm.Rounded, RingForm.Petal, RingForm.Dial, RingForm.HoloPanels })` |
| 2 | src/WinQuick.App/Radial/SkinPanel.xaml | `                               Text="形态与皮肤正交：皮肤换材质与动效，形态换单元的外形。四种形态共用同一套角度区间，命中与交互不变。" />` | `                               Text="形态与皮肤正交：皮肤换材质与动效，形态换单元的外形。前四种共用环形角度区间、命中与交互不变；「面板堆」是独立呈现（点击切换面板展开，见 docs/specs/radial-holo-panels.md）。" />` |
| 3 | src/WinQuick.App/Radial/RingForm.cs | `/// 本批只做**沿用同一个环形扇区占位**的四种 —— 圆角、花瓣、刻度盘都落在<NL>/// 原有扇区的角度区间里，所以命中测试与既有的几何不变量原样成立。<NL>/// 卡片弧与网格（把单元换成矩形、把环换成格子）需要重写命中测试与整套校验规则，<NL>/// 不在本批（见 docs/M8-skins.md §11）。` | `/// 环形四形态（饼/圆角/花瓣/刻度盘）**沿用同一个扇区占位**——都落在原有角度区间里，<NL>/// 所以命中测试与既有的几何不变量原样成立。<NL>/// 第五形态「面板堆」（HoloPanels，r3a）是第一个非环形形态：单元换成矩形、环换成面板，<NL>/// 几何/命中/交互全走 HoloPanelView + PanelStackLayout 独立路径（docs/specs/radial-holo-panels.md）<NL>/// ——M8 当年「卡片弧/网格需重写规则、不在本批」的预留，以它的名义单独兑现。` |

- 为什么：形态入口收口+文案如实；不加第五卡则面板堆只能手改 JSON 配置、违背「可切换选项」的拍板。
- 影响面：形态区多一行（选中态逻辑通用，BuildFormRow 无需改）；文案两处；分流/渲染/交互零触碰。
- 回滚方式：Edit 反操作。

## expect_after

| 文件 | 包含子串 |
|---|---|
| src/WinQuick.App/Radial/SkinPanel.xaml.cs | RingForm.Dial, RingForm.HoloPanels }) |
| src/WinQuick.App/Radial/SkinPanel.xaml | 面板堆」是独立呈现 |
| src/WinQuick.App/Radial/RingForm.cs | 第五形态「面板堆」 |

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && grep -c "RingForm.HoloPanels" src/WinQuick.App/Radial/SkinPanel.xaml.cs && grep -c "四种形态共用同一套角度区间" src/WinQuick.App/Radial/SkinPanel.xaml
```
（预期：0 错误；13 绿；7 绿；≥1；0——末条 grep -c 命中 0 时退出码 1，以计数值判定，如实汇报。）