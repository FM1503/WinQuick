---
slug: radial-holo-panels-r2c-c1d
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/RadialWindow.cs
review: quick
---

# 变更单（M）：R2c-c1d——分流卫生修复（依据 r2c-c1a2 审查 P1/P2；规格 docs/specs/radial-holo-panels.md，approved）

## 根因
c1a2 复审实测链：轮盘进编辑→切面板堆→关覆盖层时 SetEditMode(false) 被 holo 分支吞掉→_editMode 永卡 true→切回轮盘凭空带出「＋」与拖拽。其余：ApplyHoloCore 复用轮盘画布使 entrance _transform/Opacity 经共享 Canvas 作用到面板堆；不调 _view.ResetInteraction() 违反自家「丢树前先摘回调」契约（25ms 轮询对孤儿视图空转）；swapped:true 硬编码虚报；出栈早退绕过 EnsureToolWindowStyle；_lastPointer 残留 holo 坐标污染切回首帧。

## 改动清单表（6 处 Edit，old 全取自 sed 实证文本）

| 序号 | 旧（整块） | 新（整块） |
|---|---|---|
| 1 | `        if (_form == RingForm.HoloPanels)<NL>        {<NL>            _menu = menu;<NL>            ApplyHoloCore(menu);<NL>            return;<NL>        }` | `        if (_form == RingForm.HoloPanels)<NL>        {<NL>            // editMode 先消费再走独立路径（r2c-c1d/reviewer P1）：面板堆不渲染编辑 UI，但 _editMode<NL>            // 是控制器↔窗口状态机的单一真源——吞掉它会让「轮盘进编辑→切面板堆→关闭→切回轮盘」<NL>            // 凭空带着编辑态回来（「＋」扇区与拖拽语义都在）。<NL>            if (editMode.HasValue) _editMode = editMode.Value;（r2c-c1d 追加 Edit：CS0136 同作用域模式变量冲突，决策层裁定 HasValue 等价式；方法尾部原行逐字不动）<NL>            _menu = menu;<NL>            ApplyHoloCore(menu);<NL>            return;<NL>        }` |
| 2 | `    private void ApplyHoloCore(MenuSpec menu)<NL>    {<NL>        var holo = HoloPanelView.Build(menu,<NL>            _tokens.Radius.WindowSize * HoloPanelView.StackHeightUnits / HoloPanelView.StackWidthUnits,<NL>            reuse: Content as Canvas);<NL>        Content = holo.Root;<NL>        _holo = holo;<NL>    }` | `    private void ApplyHoloCore(MenuSpec menu)<NL>    {<NL>        // 丢树之前先摘轮盘的逐帧回调（同 ApplyMenuCore 契约，r2c-c1d/reviewer P2）：<NL>        // 面板堆态 _view 成孤儿，_pointerPoll 仍每 25ms 对它跑 CheckLongPress，<NL>        // render 动画不摘就持续把整棵旧树引用在内存里。<NL>        _view.ResetInteraction();<NL>        // 不复用轮盘画布（r2c-c1d/reviewer P2）：entrance 的 _transform 与 Opacity 动画挂在那块共享 Canvas 上，<NL>        // 复用即让面板堆被顺带缩放/旋转/淡入；画布所有权归单一形态。<NL>        // 代价=形态切换时一次窗口级布局——比换皮肤低频得多，M0 闪屏结论针对高频路径，可接受。<NL>        var holo = HoloPanelView.Build(menu,<NL>            _tokens.Radius.WindowSize * HoloPanelView.StackHeightUnits / HoloPanelView.StackWidthUnits);<NL>        var swapped = !ReferenceEquals(Content, holo.Root);<NL>        Content = holo.Root;<NL>        _holo = holo;<NL>        SurfaceOps.MenuRebuild(swapped: swapped);<NL>    }` |
| 3 | `        if (form == RingForm.HoloPanels)<NL>        {<NL>            ApplyHoloCore(_menu);<NL>            EnsureToolWindowStyle();<NL>            SurfaceOps.MenuRebuild(swapped: true);<NL>            return;<NL>        }` | `        if (form == RingForm.HoloPanels)<NL>        {<NL>            // SurfaceOps 计数已收进 ApplyHoloCore（r2c-c1d：单路径单记录点，swapped 不再硬编码）<NL>            ApplyHoloCore(_menu);<NL>            EnsureToolWindowStyle();<NL>            return;<NL>        }` |
| 4 | `        if (_holo is not null)<NL>        {<NL>            _holo = null;<NL>            ApplyMenu(_menu);<NL>            return;<NL>        }` | `        if (_holo is not null)<NL>        {<NL>            _holo = null;<NL>            ApplyMenu(_menu);<NL>            // 切回后补窗口样式（r2c-c1d/reviewer P2）：正常路径的 EnsureToolWindowStyle 挂在就地换材质分支尾部，<NL>            // 本强制重建早退若不带它，靠的是上一次调用的残留——语义上应显式走全。<NL>            EnsureToolWindowStyle();<NL>            return;<NL>        }` |
| 5 | `        if (_holo is { } hv)<NL>        {<NL>            hv.SetHover(hv.HitTest(e.GetPosition(hv.Root)));<NL>            return;<NL>        }` | `        if (_holo is { } hv)<NL>        {<NL>            // _lastPointer 是轮盘侧处理器专用字段：留旧 holo 坐标会让切回轮盘首帧的<NL>            // EvaluateHover 拿过期点位误高亮（r2c-c1d/reviewer P2）。面板堆自己的点位每次现取。<NL>            _lastPointer = null;<NL>            hv.SetHover(hv.HitTest(e.GetPosition(hv.Root)));<NL>            return;<NL>        }` |
| 6 | `        if (_holo is { } hv)<NL>        {<NL>            hv.SetHover(null);<NL>            return;<NL>        }` | `        if (_holo is { } hv)<NL>        {<NL>            // 同 OnMouseMove：清残留指针再返回（r2c-c1d）。<NL>            _lastPointer = null;<NL>            hv.SetHover(null);<NL>            return;<NL>        }` |

- 为什么：c1a2 快审 P1（用户可触发的编辑态卡死）+ 四项分流卫生 P2；点击/展开调用缺失归 c1b，不混入本单。
- 影响面：仅 holo 分支与 ApplyHoloCore；轮盘主路径零触碰（editMode 消费行与原版逐字同式）。
- 回滚方式：Edit 反操作（old/new 互换）。

## expect_after

| 文件 | 包含子串 |
|---|---|
| src/WinQuick.App/Radial/RadialWindow.cs | var swapped = !ReferenceEquals(Content, holo.Root); |
| src/WinQuick.App/Radial/RadialWindow.cs | SurfaceOps.MenuRebuild(swapped: swapped); |
| src/WinQuick.App/Radial/RadialWindow.cs | 画布所有权归单一形态 |
| src/WinQuick.App/Radial/RadialWindow.cs | if (editMode.HasValue) _editMode = editMode.Value; |

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑；grep -A8 段若无 reuse 命中则 `grep -c "reuse:"` 输出 0、退出码 1，此时以计数值为准判定）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && grep -c "if (editMode is { } mode) _editMode = mode;" src/WinQuick.App/Radial/RadialWindow.cs
```
（预期：0 错误；13 绿；7 绿；editMode 消费核对：grep -c "if (editMode is { } mode) _editMode = mode;"=1（仅方法尾部原位）且 grep -c "if (editMode.HasValue) _editMode = editMode.Value;"=1（holo 分支，追加 Edit 后）。另附一条独立静态核对：`sed -n "/private void ApplyHoloCore/,/^    }/p" src/WinQuick.App/Radial/RadialWindow.cs | grep -c "ResetInteraction\|swapped"` ≥3。）