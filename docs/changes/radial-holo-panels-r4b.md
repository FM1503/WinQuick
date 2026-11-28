---
slug: radial-holo-panels-r4b
tier: L
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/HoloPanelView.cs, src/WinQuick.App/Radial/RadialWindow.cs
review: required
---

# 变更单（L）：R4b——面板堆落影/分盘/视差接线（规格 docs/specs/radial-holo-panels.md §2，r4a 之上）

## 背景

用户实测面板堆「没有 3D 效果」，比对 preview/holo-panels-preview.html 定位：梯形几何在（单测钉死），深度线索的动效与投影层全空。用户 2026-11-24 拍板 A/B/C/D 全接。r4a 已把公式与令牌钉进 Core（27 条回归锁全绿）。r4b 落 C（矢量三层落影）+D（视差跟随）：HoloPanelView 整体重写为每盘「body+rows 双层画布」（r4c 子盘生长的盘体后落不需要动 Children 索引——原型 placeBodyUnderRows 的教训改成结构解决）；命中走 r4a 偏移重载，「看着哪个」与「点得中哪个」随盘移动不脱钩。红线二同步修订（bitmap Effect 仍禁；纯矢量多边形落影经用户裁决放行）。

分级订正（r4d）：独立审查按回滚快照计量本单净变更 182 行（HoloPanelView.cs +147/−24、RadialWindow.cs +10/−1）且涉界面，超 M 级判据（dev-sop 1.1 分级表），据此改 L；任务书 docs/tasks/radial-holo-panels-r4b.md（按实际执行回填）。

## 改动清单

0. （手动两段载荷执行，非本表行）src/WinQuick.App/Radial/HoloPanelView.cs 整文件重写：新内容=当前落盘文本；原 316 行版本备份在 docs/changes/radial-holo-panels-r4b-rollback/HoloPanelView.cs。
1..3 见下表（RadialWindow 三处接缝）。

## 变更表

首轮 compile-change 已应用原序号 1（Build 调用补 _tokens.Motion 与 AnimationsEnabled 两参），故本表删除该行；现存两行行号为落盘后真实坐标（+2 漂移来自序号 1 的 2 行→3 行）。r4b 应用前的完整快照见 radial-holo-panels-r4b.rollback.pre-patch1.json。序号 2 于第二轮 compile-change 落盘（同轮内把序号 3 锚点 +4 推至 1149），本表现存一行为序号 3。

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 3 | src/WinQuick.App/Radial/RadialWindow.cs | 1149 | hv.SetHover(null); | 2 | <NL>            // 离窗把视差偏移一并归零（r4b）：残留偏移会让下次唤出首帧指针与盘面错位。<NL>            hv.StopParallax();<NL>            hv.SetHover(null);<NL>            return; |

- 为什么：r4a 诊断——产品缺的不是透视，是原型的深度线索层；C/D 是两条静态腿（动效腿在 r4c）。
- 影响面：面板堆渲染/命中/输入接线；轮盘路径零触碰；数学层零改动（只消费 r4a 已锁函数）。
- 回滚方式（r4d 订正，原说明不可用——r4b 审查 P2#8）：本单的 HoloPanelView 重写已被 r4c、r4d 再次整文件重写覆盖，**不能再单独回滚**。要回到 r4b 之前，须 r4b+r4c+r4d 三单捆绑：HoloPanelView.cs 恢复 docs/changes/radial-holo-panels-r4b-rollback/HoloPanelView.cs（316 行版）；RadialWindow.cs 恢复 docs/changes/radial-holo-panels-r4b.rollback.pre-patch1.json 的快照（含三处接缝与 Build 调用的改前文本）；r4c/r4d 的其余文件按各自单据的回滚说明处理。表内那一行的 compile-change --rollback 只还原该行，单做会让树编不过。

## 验收标准（r4d 补——r4b 审查 P2#9）
- [x] AC1 App Release 编译 0 警告 0 错误
- [x] AC2 三处接缝落位（OnMouseMove 视差、OnMouseLeave 归零、Build 传令牌与动效开关）
- [x] AC3 渲染与命中消费同一份视差偏移且各面取各的——HoloPanelViewTests「视差偏移后_命中按同一份偏移解析」「命中偏移_各面取各的_子盘不被主盘的偏移代替」
- [x] AC4 落影按令牌偏移（主盘原值、子盘乘近层增益、纵向乘 Y 系数）——HoloPanelViewTests「落影偏移_主盘按原值_子盘乘近层增益」
- [x] AC5 子盘连同落影与视差余量不出画布（r4b 审查 P1#1，r4d 修复）——PanelStackLayoutTests「FitChild_」三条、HoloPanelViewTests「双列子盘_连同落影与视差余量留在画布内_单列位置不变」
- [x] AC6 视差 Y 不乘深度系数（r4b 审查 P2#4，r4d 修复）——HoloMotionTests「ParallaxShift_ChildLayerMovesMoreOnXOnly」
- [ ] AC7 观感（落影强度、视差幅度、像不像 3D）——归用户实测

## expect_after

| 文件 | 包含子串 |
|---|---|
| src/WinQuick.App/Radial/HoloPanelView.cs | private void AssembleFaces() |
| src/WinQuick.App/Radial/HoloPanelView.cs | public void ApplyParallax(double normX, double normY) |
| src/WinQuick.App/Radial/HoloPanelView.cs | _plan, _mainShift, _quickShift, _childShift |
| src/WinQuick.App/Radial/RadialWindow.cs | hv.ApplyParallax(winPos.X / Width, winPos.Y / Height); |
| src/WinQuick.App/Radial/RadialWindow.cs | _tokens.Motion, AnimationsEnabled); |

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑。r4d 订正：原链含 compile-change 应用步骤，补丁早已落盘，重跑会撞已应用文本而红——r4b 审查 P2#9。）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && grep -cF "private void AssembleFaces()" src/WinQuick.App/Radial/HoloPanelView.cs && grep -cF "public void ApplyParallax(double normX, double normY)" src/WinQuick.App/Radial/HoloPanelView.cs && grep -cF "_plan, _mainShift, _quickShift, _childShift" src/WinQuick.App/Radial/HoloPanelView.cs && grep -cF "hv.ApplyParallax(winPos.X / Width, winPos.Y / Height);" src/WinQuick.App/Radial/RadialWindow.cs && grep -cF "hv.StopParallax();" src/WinQuick.App/Radial/RadialWindow.cs && grep -cF "_tokens.Motion, AnimationsEnabled);" src/WinQuick.App/Radial/RadialWindow.cs && dotnet test tests/WinQuick.Core.Tests --filter HoloPanelViewTests --nologo
```
（预期：0 error 0 warning；六条 grep 各 =1；HoloPanelViewTests 11 绿。）
