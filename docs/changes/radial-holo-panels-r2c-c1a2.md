---
slug: radial-holo-panels-r2c-c1a2
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/RadialWindow.cs
review: quick
---

# 变更单（M）：R2c-c1a2——RadialWindow 顶层分流（面板堆渲染切换+防崩短路+hover/Esc 语义）（规格 docs/specs/radial-holo-panels.md，approved）

- 改什么：RadialWindow.cs 十处 Edit：_holo 字段、ApplyMenuCore 顶部、ApplyHoloCore 新方法、RebuildForSkin 双向、OnMouseMove/OnMouseLeave/OnMouseLeftDown/OnMouseLeftUp/OnMouseRightDown/HandleEscape。
- 为什么：面板堆=与轮盘互斥的呈现路径（spec §2-2 偏差登记的落地形态）；GetPosition(_view.Root) 在 Content 被换后对分离树会抛，分流必须逐处理器覆盖；RebuildForSkin 的原地换材质快路对 holo 态是陷阱（旧轮盘树+holo 画布的混合态）。
- 影响面：_holo 恒 null 时全部为原路径（默认轮盘，行为零变化）；本刀后面板堆可见可高亮可 Esc 分层退，点击语义留 c1b。
- 回滚方式：Edit 反操作（old/new 互换），十处均唯一锚定。

## 改动清单表

| 序号 | 旧（整块） | 新（整块） |
|---|---|---|
| 1 | `    private RingForm _form = RingForm.Pie;` | `    private RingForm _form = RingForm.Pie;<NL><NL>    /// <summary>面板堆形态的独立呈现路径（r2c-c1a2，spec §2-2 偏差登记的落地）：<NL>    /// 非空=Content 是 holo 画布，所有轮盘侧处理器必须短路——<NL>    /// GetPosition(_view.Root) 对已分离视觉树会抛，这个字段就是防崩开关的单一真源。</summary><NL>    private HoloPanelView? _holo;` |
| 2 | `    private void ApplyMenuCore(<NL>        MenuSpec menu, bool? editMode, bool animateChildArc, IReadOnlyList<SectorSpan>? levelShiftFrom,<NL>        bool reopenChildArc)<NL>    {<NL>        var previousItemCount = _view.MenuItemCount;` | `    private void ApplyMenuCore(<NL>        MenuSpec menu, bool? editMode, bool animateChildArc, IReadOnlyList<SectorSpan>? levelShiftFrom,<NL>        bool reopenChildArc)<NL>    {<NL>        // 面板堆形态走独立路径直接返回（r2c-c1a2）：上面的动画/子弧参数对它不适用——<NL>        // 入场/层级动效 R3 才接 holo 自己的通道，本刀刻意留白（不做半套动画）。<NL>        if (_form == RingForm.HoloPanels)<NL>        {<NL>            _menu = menu;<NL>            ApplyHoloCore(menu);<NL>            return;<NL>        }<NL><NL>        var previousItemCount = _view.MenuItemCount;` |
| 3 | `    /// <summary><NL>    /// 把视觉树上的上报事件接到窗口上。` | `    /// <summary>面板堆渲染分流（r2c-c1a2）：复用当前 Canvas 防窗口级布局闪一下（与轮盘同契约）；<NL>    /// 传 windowHeight=WindowSize×600/860 使 scale=WindowSize/860——内容横恰满、纵向居中留白，<NL>    /// 方形窗口/遮罩/物理尺寸基建零改动（M0 结论沿用）。</summary><NL>    private void ApplyHoloCore(MenuSpec menu)<NL>    {<NL>        var holo = HoloPanelView.Build(menu,<NL>            _tokens.Radius.WindowSize * HoloPanelView.StackHeightUnits / HoloPanelView.StackWidthUnits,<NL>            reuse: Content as Canvas);<NL>        Content = holo.Root;<NL>        _holo = holo;<NL>    }<NL><NL>    /// <summary><NL>    /// 把视觉树上的上报事件接到窗口上。` |
| 4 | `        Width = Height = _tokens.Radius.WindowSize;<NL><NL>        // **优先就地换材质，不重建视觉树。**` | `        Width = Height = _tokens.Radius.WindowSize;<NL><NL>        // 面板堆⇄轮盘是呈现路径级的互斥（r2c-c1a2）。进面板堆：不碰轮盘视图树。<NL>        if (form == RingForm.HoloPanels)<NL>        {<NL>            ApplyHoloCore(_menu);<NL>            EnsureToolWindowStyle();<NL>            SurfaceOps.MenuRebuild(swapped: true);<NL>            return;<NL>        }<NL><NL>        // 出面板堆：必须强制走重建——下面 TryApplySkinInPlace 的就地快路会保留旧轮盘树、<NL>        // 而 Content 还挂着 holo 画布，混出「画面上是面板堆、事件打在扇区上」的脏状态。<NL>        if (_holo is not null)<NL>        {<NL>            _holo = null;<NL>            ApplyMenu(_menu);<NL>            return;<NL>        }<NL><NL>        // **优先就地换材质，不重建视觉树。**` |
| 5 | `    private void OnMouseMove(object sender, MouseEventArgs e)<NL>    {<NL>        _lastPointer = e.GetPosition(_view.Root);<NL>        UpdateDragPreview();<NL>        EvaluateHover();<NL>    }` | `    private void OnMouseMove(object sender, MouseEventArgs e)<NL>    {<NL>        // 面板堆的 hover 只控高亮（点击展开沿用产品既有语义——悬停展开已按用户历史要求退休；<NL>        // c1b 接点击）。GetPosition(hv.Root)：holo 画布就在树里，合法。<NL>        if (_holo is { } hv)<NL>        {<NL>            hv.SetHover(hv.HitTest(e.GetPosition(hv.Root)));<NL>            return;<NL>        }<NL><NL>        _lastPointer = e.GetPosition(_view.Root);<NL>        UpdateDragPreview();<NL>        EvaluateHover();<NL>    }` |
| 6 | `        // 指针离开窗口，等价于落在环外：清掉高亮即可。<NL>        // （以前这里要"安排一次子菜单收起"，悬停展开退休后没有这件事了。）<NL>        _lastPointer = null;` | `        // 指针离开窗口，等价于落在环外：清掉高亮即可。<NL>        // （以前这里要"安排一次子菜单收起"，悬停展开退休后没有这件事了。）<NL>        if (_holo is { } hv)<NL>        {<NL>            hv.SetHover(null);<NL>            return;<NL>        }<NL><NL>        _lastPointer = null;` |
| 7 | `    private void OnMouseLeftDown(object sender, MouseButtonEventArgs e)<NL>    {<NL>        e.Handled = true;<NL><NL>        var local = e.GetPosition(_view.Root);` | `    private void OnMouseLeftDown(object sender, MouseButtonEventArgs e)<NL>    {<NL>        e.Handled = true;<NL><NL>        // 面板堆的按下语义（长按不进编辑——spec §2-5 编辑态不在本批）在 c1b 统一分派；<NL>        // 本刀先挡掉 GetPosition(_view.Root) 对分离树的崩溃。<NL>        if (_holo is not null) return;<NL><NL>        var local = e.GetPosition(_view.Root);` |
| 8 | `    private void OnMouseLeftUp(object sender, MouseButtonEventArgs e)<NL>    {<NL>        e.Handled = true;<NL>        HandleLeftUp(_view.HitTest(e.GetPosition(_view.Root)));<NL>    }` | `    private void OnMouseLeftUp(object sender, MouseButtonEventArgs e)<NL>    {<NL>        e.Handled = true;<NL>        if (_holo is not null) return; // 点击分派归 c1b（分组展开/子项启动/盘外关闭）<NL>        HandleLeftUp(_view.HitTest(e.GetPosition(_view.Root)));<NL>    }` |
| 9 | `    private void OnMouseRightDown(object sender, MouseButtonEventArgs e)<NL>    {<NL>        e.Handled = true;<NL><NL>        if (_view.IsPanelOpen)` | `    private void OnMouseRightDown(object sender, MouseButtonEventArgs e)<NL>    {<NL>        e.Handled = true;<NL><NL>        // 面板堆右键语义（=关闭，与轮盘「右键空白即取消」一致）归 c1b；先挡分离树崩溃。<NL>        if (_holo is not null) return;<NL><NL>        if (_view.IsPanelOpen)` |
| 10 | `    private void HandleEscape()<NL>    {<NL>        // 从最内层开始逐层退出，是用户对 Esc 的一贯预期。` | `    private void HandleEscape()<NL>    {<NL>        // 面板堆的 Esc 分层退出与轮盘语义对齐（r2c-c1a2）：子盘开着先收，再按才关覆盖层。<NL>        if (_holo is { } hv)<NL>        {<NL>            if (hv.IsChildOpen) hv.CloseChild();<NL>            else DismissRequested?.Invoke(this, EventArgs.Empty);<NL>            return;<NL>        }<NL><NL>        // 从最内层开始逐层退出，是用户对 Esc 的一贯预期。` |

## expect_after

| 文件 | 包含子串 |
|---|---|
| src/WinQuick.App/Radial/RadialWindow.cs | private HoloPanelView? _holo; |
| src/WinQuick.App/Radial/RadialWindow.cs | ApplyHoloCore |
| src/WinQuick.App/Radial/RadialWindow.cs | hv.SetHover(hv.HitTest(e.GetPosition(hv.Root))); |
| src/WinQuick.App/Radial/RadialWindow.cs | if (hv.IsChildOpen) hv.CloseChild(); |

## 验证

（timeout ≤120000ms；仅以下四条串联，表外禁跑）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && grep -c "_holo" src/WinQuick.App/Radial/RadialWindow.cs
```
（预期：0 错误；13 绿；7 绿；_holo 计数 ≥10（勘误同上）。grep 放最后避免 && 短路干扰计数。）