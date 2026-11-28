---
slug: radial-holo-panels-r2c-c1b
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/RadialWindow.cs, src/WinQuick.App/Radial/HoloPanelView.cs
review: quick
---

# 变更单（M）：R2c-c1b——面板堆点击分派（规格 docs/specs/radial-holo-panels.md，approved；语义基线=产品既有点击模型，悬停展开已退休）

## 改动清单表（8 处 Edit，old 全取自落地文本）

| 序号 | 文件 | 旧（整块） | 新（整块） |
|---|---|---|---|
| 1 | src/WinQuick.App/Radial/RadialWindow.cs | `using WinQuick.Core.Motion;` | `using WinQuick.Core.Motion;<NL>using WinQuick.Core.Radial;` |
| 2 | src/WinQuick.App/Radial/RadialWindow.cs | `    private HoloPanelView? _holo;` | `    private HoloPanelView? _holo;<NL><NL>    /// <summary>面板堆按下落点（r2c-c1b）：与抬起一致才派发——轮盘同款「按住可反悔」；<NL>    /// 编辑/拖拽计时对面板堆不适用（spec §2-5），故不启动任何长按计时器。</summary><NL>    private (PanelFace Face, int Index)? _holoPressed;` |
| 3 | src/WinQuick.App/Radial/RadialWindow.cs | `        // 面板堆的按下语义（长按不进编辑——spec §2-5 编辑态不在本批）在 c1b 统一分派；<NL>        // 本刀先挡掉 GetPosition(_view.Root) 对分离树的崩溃。<NL>        if (_holo is not null) return;` | `        // 面板堆按下=记录落点（r2c-c1b）；长按进编辑不在本批（spec §2-5），不启动计时器。<NL>        if (_holo is { } hd)<NL>        {<NL>            _holoPressed = hd.HitTest(e.GetPosition(hd.Root));<NL>            return;<NL>        }` |
| 4 | src/WinQuick.App/Radial/RadialWindow.cs | `        if (_holo is not null) return; // 点击分派归 c1b（分组展开/子项启动/盘外关闭）` | `        if (_holo is { } hu)<NL>        {<NL>            HandleHoloClick(hu, hu.HitTest(e.GetPosition(hu.Root)));<NL>            return;<NL>        }` |
| 5 | src/WinQuick.App/Radial/RadialWindow.cs | `        // 面板堆右键语义（=关闭，与轮盘「右键空白即取消」一致）归 c1b；先挡分离树崩溃。<NL>        if (_holo is not null) return;` | `        // 面板堆右键=直接关闭（r2c-c1b，与轮盘「右键非项=取消」对齐；右键从不承担「返回」，<NL>        // 子盘开着也一样——收子盘走左键再点一次或 Esc）。<NL>        if (_holo is not null)<NL>        {<NL>            DismissRequested?.Invoke(this, EventArgs.Empty);<NL>            return;<NL>        }` |
| 6 | src/WinQuick.App/Radial/RadialWindow.cs | `        var swapped = !ReferenceEquals(Content, holo.Root);<NL>        Content = holo.Root;<NL>        _holo = holo;<NL>        SurfaceOps.MenuRebuild(swapped: swapped);<NL>    }` | `        var swapped = !ReferenceEquals(Content, holo.Root);<NL>        Content = holo.Root;<NL>        _holo = holo;<NL>        SurfaceOps.MenuRebuild(swapped: swapped);<NL>    }<NL><NL>    /// <summary>面板堆抬起派发（r2c-c1b）：与按下落点不一致=反悔（轮盘同款）；盘外=关闭；<NL>    /// 主盘分组行=展开/收起 toggle；快捷盘叶=启动 [原索引]；子盘叶=启动 [父原索引, 组内索引]，<NL>    /// 与轮盘 StepsToRing2 同构。索引一律经 MenuIndex 回 menu.Items 原位，<NL>    /// 上层 ResidentHost 按索引树解析动作（错一项=启动错程序，故映射必须在此链最上游）。</summary><NL>    private void HandleHoloClick(HoloPanelView hv, (PanelFace Face, int Index)? released)<NL>    {<NL>        var pressed = _holoPressed;<NL>        _holoPressed = null;<NL>        if (pressed is null || released != pressed) return;<NL><NL>        if (released is not { } hit)<NL>        {<NL>            DismissRequested?.Invoke(this, EventArgs.Empty);<NL>            return;<NL>        }<NL><NL>        switch (hit.Face)<NL>        {<NL>            case PanelFace.Main:<NL>                if (hv.IsChildOpen && hv.ChildParentIndex == hit.Index) hv.CloseChild();<NL>                else hv.OpenChild(hit.Index);<NL>                hv.SetHover(hit);<NL>                break;<NL><NL>            case PanelFace.Quick:<NL>                ItemActivated?.Invoke(this, new[] { hv.MenuIndex(PanelFace.Quick, hit.Index) });<NL>                break;<NL><NL>            case PanelFace.Child when hv.ChildParentIndex is { } p:<NL>                ItemActivated?.Invoke(this, new[] { hv.MenuIndex(PanelFace.Main, p), hit.Index });<NL>                break;<NL>        }<NL>    }` |
| 7 | src/WinQuick.App/Radial/RadialWindow.cs | `            hv.SetHover(hv.HitTest(e.GetPosition(hv.Root)));` | `            hv.SetHover(hv.HitTest(e.GetPosition(hv.Root)));`（不变——仅确认此行为 c1b 上下文锚，不产生 Edit；跳过） |
| 8 | src/WinQuick.App/Radial/HoloPanelView.cs | `    /// <summary>面上第 i 条目回 menu.Items 的原索引（Child 面=子项在组内索引，不需映射）。</summary><NL>    public int MenuIndex(PanelFace face, int i) => face switch<NL>    {<NL>        PanelFace.Main => _mainIdx[i],<NL>        PanelFace.Quick => _quickIdx[i],<NL>        _ => throw new ArgumentOutOfRangeException(nameof(i)),<NL>    };` | `    /// <summary>面上第 i 条目回 menu.Items 的原索引。Child 面不可调用（子项索引=组内序号，<NL>    /// 父索引经 ChildParentIndex+Main 映射，见 RadialWindow.HandleHoloClick）——误用即抛，<NL>    /// 防「全脸通用映射」的想当然接线（r2c-c1b/c1a1 审查 P2 处置；参数名归因同步改正）。</summary><NL>    public int MenuIndex(PanelFace face, int i) => face switch<NL>    {<NL>        PanelFace.Main => _mainIdx[i],<NL>        PanelFace.Quick => _quickIdx[i],<NL>        _ => throw new ArgumentOutOfRangeException(nameof(face)),<NL>    };` |

实际生效 Edit=序号 1/2/3/4/5/6/8 共七处；序号 7 是锚点说明行，不执行。

- 为什么：点击刀。展开/启动/关闭三语义全部走既有事件面（ItemActivated/DismissRequested），payload 索引链与轮盘同构，ResidentHost 之下零改动。
- 影响面：仅 _holo 非空路径；轮盘主路径行为零变化。
- 回滚方式：Edit 反操作。

## expect_after

| 文件 | 包含子串 |
|---|---|
| src/WinQuick.App/Radial/RadialWindow.cs | using WinQuick.Core.Radial; |
| src/WinQuick.App/Radial/RadialWindow.cs | private void HandleHoloClick(HoloPanelView hv, (PanelFace Face, int Index)? released) |
| src/WinQuick.App/Radial/RadialWindow.cs | ItemActivated?.Invoke(this, new[] { hv.MenuIndex(PanelFace.Quick, hit.Index) }); |
| src/WinQuick.App/Radial/RadialWindow.cs | case PanelFace.Child when hv.ChildParentIndex is { } p: |
| src/WinQuick.App/Radial/HoloPanelView.cs | ArgumentOutOfRangeException(nameof(face)) |

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && grep -c "HandleHoloClick" src/WinQuick.App/Radial/RadialWindow.cs && grep -c "using WinQuick.Core.Radial;" src/WinQuick.App/Radial/RadialWindow.cs && grep -c "nameof(face)" src/WinQuick.App/Radial/HoloPanelView.cs
```
（预期：0 错误；13 绿；7 绿；2（c1b 勘误同上；定义在第 514 行、调用在第 1219 行，实测符合）；1；1。）