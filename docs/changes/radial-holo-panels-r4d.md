---
slug: radial-holo-panels-r4d
tier: L
status: approved
date: 2026-11-25
changed-files: src/WinQuick.Core/Radial/HoloMotion.cs, src/WinQuick.Core/Radial/PanelStackLayout.cs, src/WinQuick.Core/Design/DesignTokens.cs, design/tokens.json, src/WinQuick.App/Radial/HoloPanelView.cs, src/WinQuick.App/Radial/RadialWindow.cs, src/WinQuick.App/Hosting/OverlayController.cs, tests/WinQuick.Core.Tests/HoloMotionTests.cs, tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs, tests/WinQuick.Core.Tests/HoloPanelViewTests.cs
review: required
---

# 变更单（L）：R4d——r4b/r4c 独立审查的修复轮（规格 docs/specs/radial-holo-panels.md，approved）

## 背景
r4b 独立审查 pass-with-issues（P1×2 / P2×8）、r4c 独立审查 fail（P1×3 / P2×9），报告见同目录 radial-holo-panels-r4b.review-report.json 与 radial-holo-panels-r4c.review-report.json。按 dev-sop 第 8 节「fail → 主会话整理修复指令 → 修复 → 重审」走修复循环。主会话逐条回原型原文（preview/holo-panels-preview.html）与代码契约核实，**属实的才改**；每条修复配判别位测试或文本守卫。
分级：涉界面变更且净变更超 M 级 120 行上限，按 dev-sop 1.1 分级表定 L；任务书 docs/tasks/radial-holo-panels-r4d.md。

## 修复清单

| # | 来源 | 问题（核实结论） | 修法 | 锁 |
|---|---|---|---|---|
| 1 | r4c P1#1 | 停放窗口仍在渲染，ResetForDormancy 只清轮盘孤儿画布，面板堆根留 1，下次唤出先闪一帧终态（属实；契约见 OverlayLifecycle.PreShowOpacity） | HoloPanelView.ResetForDormancy（根透明度=0）；RadialWindow.ResetForDormancy 按当前形态分流 | HoloPanelViewTests「动画通道_预备帧写起始值_复位回静止_休眠置透明」 |
| 2 | r4c P1#2 | 收散 opacity 套了 (0.7,0,0.84,0)；原型 opacity 走 CSS 默认 ease（属实，preview 635 行） | 新令牌 holoExitOpacityEasing=cubic-bezier(0.25,0.1,0.25,1)，不透明度与缩放分曲线 | HoloMotionTests「收散两通道曲线不同_不透明度取CSS默认ease」 |
| 3 | r4c P1#3 | 浮现六帧表的 panel 淡入是线性；原型 opacity 与 transform 共用 cubic-bezier(0.05,0.7,0.1,1)（属实，preview 628 行） | EntranceOpacityFrames 加可空 CubicBezier 参数，App 传入场曲线 | HoloMotionTests「EntranceOpacityFrames_PanelFadeFollowsEnterEasing」（100ms≈0.887 对线性 0.536） |
| 4 | r4b P1#1 | 双列子盘（>7 项）投影右缘 872.98 超出 860 画布：盘体被裁、右侧落影整段在窗外（属实，按 PanelQuad 复算一致） | PanelStackPlanBuilder.FitChild：放不下才左移/上移恰好够的量；余量=最大落影×子盘增益+视差幅度 | PanelStackLayoutTests「FitChild_」三条；HoloPanelViewTests「双列子盘_连同落影与视差余量留在画布内_单列位置不变」 |
| 5 | r4b P2#4 | 视差 Y 也乘了深度系数 k；原型是 translate(-dx·k, dy)（属实，preview 652 行） | ParallaxShift 返回 (-dx·k, dy)，注释订正 | HoloMotionTests「ParallaxShift_ChildLayerMovesMoreOnXOnly」 |
| 6 | r4c P2 | 原型生长到位后静置 120ms 才换盘体，实现立即换（属实：setTimeout(done,120)） | 新令牌 holoChildHoldMs=120；StepMorph 到位→静置→FinishMorph | HoloPanelViewTests「子盘生长_中途按缓动插值_到位后静置_落定不留生长多边形」 |
| 7 | r4c P2 | PlayExit 写死从 1.0 起，入场途中收起会先跳回全亮再塌缩 | 两条通道从当前值起步 | 未上锁（要读被时钟驱动的插值，测试进程里没有渲染时钟；如实登记，由代码推理确认） |
| 8 | r4c P2 | _motionEnabled 是构造期快照，运行期切动画开关不生效 | 改 Func<bool> 实时取（Build 形参），RadialWindow 传方法组 | HoloPanelViewTests「关动效时_…视差守卫生效…」判别位补强 |
| 9 | r4c P2 | ApplyHoloCore 换视图前不复位旧视图，旧生长钩子最长 240ms 后才自摘 | 换视图前 _holo?.ResetInteraction() | HoloPanelViewTests「生长钩子_落定或作废后必摘除」 |
| 10 | r4c P2 | 退场窗内 Hide→Show 时 IsHitTestVisible 不恢复（只在真正休眠那步恢复，计时器一停就不发生） | Show() 开头补 IsHitTestVisible=true | 文本守卫 |
| 11 | r4b P2#7 | 生长起点随子盘面偏移，与可见主盘行带差 (mainShift−childShift) | 起点补偿该差值 | HoloPanelViewTests「生长起点对齐此刻可见的主盘行带」 |
| 12 | r4b P2#5/#6、r4c P2 | 测试判别位恒真或缺失（关动效视差、落影增益、缓动、按面偏移） | 补强与新增判别位 | HoloPanelViewTests 各条 |
| 13 | r4b P2#10、r4c P2 | 注释与事实不符（「子盘的落影压在主盘上」「B 生长接线」） | 订正 | — |
| 14 | r4b P1#2、P2#8、P2#9 | 分级超 M 判据；回滚说明不可用；缺验收标准清单 | r4b/r4c/r4d 改 tier L 并补任务书；r4b 单据补验收标准与捆绑回滚说明 | — |

未修（如实登记）：r4b P2#3 快捷盘左缘越界约 14 单位（r2a 既有，与本次 3D 修复无关，留待用户定夺）；r3a 审查 P2 的「四种形态」措辞残留（另行小单）；r4c P2「标题出现时机」未逐帧对照（观感归用户）。

## 实施形态
同 r4c：HoloPanelView.cs、PanelStackLayout.cs、DesignTokens.cs、RadialWindow.cs、OverlayController.cs、tokens.json 用 Edit 精确替换（不走 compile-change 表格，理由见 r4c「实施形态」）；HoloMotion.cs、HoloMotionTests.cs、HoloPanelViewTests.cs 为整文件覆写；PanelStackLayoutTests.cs 末尾追加。

## 验收标准
- [x] AC1 App Release 编译 0 警告 0 错误
- [x] AC2 四组回归锁全绿（HoloMotionTests 9 / PanelStackLayoutTests 10 / PanelLayout3DTests 13 / HoloPanelViewTests 11，合计 43）
- [x] AC3 修复落位的文本守卫全中
- [x] AC4 tokens.json 可解析且含两个新令牌
- [ ] AC5 观感（浮现节奏、收散、生长静置、落影、视差）——归用户实测

## expect_after

| 文件 | 包含 |
|---|---|
| src/WinQuick.App/Radial/HoloPanelView.cs | public void ResetForDormancy() => Root.Opacity = 0; |
| src/WinQuick.App/Radial/HoloPanelView.cs | MotionSplines.FromTo(Root.Opacity, 0.0, dur, _motion.HoloExitOpacityEasing) |
| src/WinQuick.App/Radial/HoloPanelView.cs | internal bool IsMorphHooked => _morphHooked; |
| src/WinQuick.Core/Radial/HoloMotion.cs | return (-dx * k, dy); |
| src/WinQuick.Core/Radial/PanelStackLayout.cs | public static PanelStackPlan FitChild( |
| src/WinQuick.App/Radial/RadialWindow.cs | hd.ResetForDormancy(); |
| src/WinQuick.App/Hosting/OverlayController.cs | _radial.IsHitTestVisible = true; |
| design/tokens.json | "holoExitOpacityEasing" |

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑。）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter "FullyQualifiedName~HoloPanelViewTests|FullyQualifiedName~HoloMotionTests|FullyQualifiedName~PanelStackLayoutTests|FullyQualifiedName~PanelLayout3DTests" --nologo && grep -cF "public void ResetForDormancy() => Root.Opacity = 0;" src/WinQuick.App/Radial/HoloPanelView.cs && grep -cF "MotionSplines.FromTo(Root.Opacity, 0.0, dur, _motion.HoloExitOpacityEasing)" src/WinQuick.App/Radial/HoloPanelView.cs && grep -cF "return (-dx * k, dy);" src/WinQuick.Core/Radial/HoloMotion.cs && grep -cF "public static PanelStackPlan FitChild(" src/WinQuick.Core/Radial/PanelStackLayout.cs && grep -cF "hd.ResetForDormancy();" src/WinQuick.App/Radial/RadialWindow.cs && grep -cF "_radial.IsHitTestVisible = true;" src/WinQuick.App/Hosting/OverlayController.cs && grep -cF "holoExitOpacityEasing" design/tokens.json && grep -cF "holoChildHoldMs" design/tokens.json && python -I -c "import json;json.load(open(r'design/tokens.json',encoding='utf-8'));print('tokens-json-ok')"
```
（预期：0 error 0 warning；43 绿；grep 中 IsHitTestVisible 一条 =2（休眠处原有 1 + Show 处新增 1），其余各 =1；tokens-json-ok。）