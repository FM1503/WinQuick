---
slug: radial-holo-panels-r2c-c1e
tier: M
status: approved
date: 2026-11-24
changed-files: src/WinQuick.App/Radial/RadialWindow.cs, docs/changes/radial-holo-panels-r2c-c1d.test-report.json, docs/changes/radial-holo-panels-r2c-c1b.test-report.json
review: quick
---

# 变更单（M）：R2c-c1e——盘外 dismiss 死分支 + holo 复位接线（依据 r2c-c1b 审查 P1×2；规格 docs/specs/radial-holo-panels.md，approved）

## 根因
c1b 的 HandleHoloClick 用 `pressed is null || released != pressed` 作守卫，但 _holoPressed=null 同时承载「未按」与「按下在盘外」两语义——盘外按下+抬起被 `pressed is null` 拦回，下面的 `released is not {} → DismissRequested` 成死分支（reviewer 坐实为可稳定触发的跨形态不一致，采其 _holoDown 旗标分离方案而非删死分支——产品 dismiss 模型「点盘外=关闭」是基线，轮盘/面板堆必须同构）。次因：窗口级 ResetInteraction 只复位 _view；c1d 把 OpenChild/ResetInteraction 接线写成「已在点击刀闭环」不实（c1b 未做，reviewer 戳穿），本单接线并收回措辞。

## 改动清单表（6 处 Edit，old 全取自落地文本）

| 序号 | 文件 | 旧（整块） | 新（整块） |
|---|---|---|---|
| 1 | src/WinQuick.App/Radial/RadialWindow.cs | `    /// <summary>面板堆按下落点（r2c-c1b）：与抬起一致才派发——轮盘同款「按住可反悔」；<NL>    /// 编辑/拖拽计时对面板堆不适用（spec §2-5），故不启动任何长按计时器。</summary><NL>    private (PanelFace Face, int Index)? _holoPressed;` | `    /// <summary>面板堆按下落点（r2c-c1b）：与抬起一致才派发——轮盘同款「按住可反悔」；<NL>    /// 编辑/拖拽计时对面板堆不适用（spec §2-5），故不启动任何长按计时器。<NL>    /// null=盘外落点而非「未按」——后者由 _holoDown 单独表达（r2c-c1e/reviewer P1：<NL>    /// 两语义挤一个 null 会把「盘外按下+抬起=关闭」拦成死代码）。</summary><NL>    private (PanelFace Face, int Index)? _holoPressed;<NL><NL>    /// <summary>本轮按下是否发生过（r2c-c1e）：与落点等值判断分离，null==null 天然放行盘外对。</summary><NL>    private bool _holoDown;` |
| 2 | src/WinQuick.App/Radial/RadialWindow.cs | `        // 面板堆按下=记录落点（r2c-c1b）；长按进编辑不在本批（spec §2-5），不启动计时器。<NL>        if (_holo is { } hd)<NL>        {<NL>            _holoPressed = hd.HitTest(e.GetPosition(hd.Root));<NL>            return;<NL>        }` | `        // 面板堆按下=记录落点+置按下旗（r2c-c1b/c1e）；长按进编辑不在本批，不启动计时器。<NL>        if (_holo is { } hd)<NL>        {<NL>            _holoDown = true;<NL>            _holoPressed = hd.HitTest(e.GetPosition(hd.Root));<NL>            return;<NL>        }` |
| 3 | src/WinQuick.App/Radial/RadialWindow.cs | `        var pressed = _holoPressed;<NL>        _holoPressed = null;<NL>        if (pressed is null \|\| released != pressed) return;` | `        var pressed = _holoPressed;<NL>        _holoPressed = null;<NL>        // 旗标与等值分离（r2c-c1e/reviewer P1）：原先 pressed is null 早退让「盘外按下+盘外抬起」<NL>        // 永远走不到下面的 Dismiss——轮盘同构路径会关，跨形态不一致。null==null 由 == 天然放行。<NL>        if (!_holoDown) return;<NL>        _holoDown = false;<NL>        if (released != pressed) return; // 反悔：按下与抬起落点不同（含盘外↔盘内互移）` |
| 4 | src/WinQuick.App/Radial/RadialWindow.cs | `    public void ResetInteraction()<NL>    {<NL>        _view.DismissPanel();<NL>        _view.ResetInteraction();<NL>    }` | `    public void ResetInteraction()<NL>    {<NL>        _view.DismissPanel();<NL>        _view.ResetInteraction();<NL>        // 面板堆态的复位对象是 holo 本身（r2c-c1e/reviewer P1：c1b 登记了这条却没接线）——<NL>        // 不复位则子盘开态/hover 跨 Park/唤出残留；_view 两行对孤儿轮盘视图是无害空转，保持对称不动。<NL>        _holo?.ResetInteraction();<NL>    }` |
| 5 | docs/changes/radial-holo-panels-r2c-c1d.test-report.json | （grep -F 定位含「已在点击刀接线」的 note 片段原文，整段替换时保持 JSON 合法） | 该片段改为：「OpenChild/ResetInteraction 零调用曾登记 c1b 待办但 c1b 未接线（c1b 审查 P1 坐实，本条 note 原述不实已于 c1e 收回），复位与 dismiss 修复见 docs/changes/radial-holo-panels-r2c-c1e.test-report.json」 |
| 6 | docs/changes/radial-holo-panels-r2c-c1b.test-report.json | （grep -F 定位 summary.note 中「盘外/右键=DismissRequested」片段原文） | 改为：「盘外=关闭在 c1b 曾被 pressed-is-null 守卫拦成死分支（c1b 审查 P1#1），c1e 旗标分离后真实生效；右键=关闭自 c1b 有效」 |

- 为什么：修 reviewer 坐实的两 P1，收回不实报告措辞；dismiss 基线=产品既有「点盘外=关闭」模型跨形态同构。
- 影响面：仅 holo 路径守卫与复位；轮盘主路径零触碰（序号 4 注释已言明 _view 两行不动）。
- 回滚方式：代码四处 Edit 反操作；两份 JSON 恢复原句。

## expect_after

| 文件 | 包含子串 |
|---|---|
| src/WinQuick.App/Radial/RadialWindow.cs | if (!_holoDown) return; |
| src/WinQuick.App/Radial/RadialWindow.cs | _holo?.ResetInteraction(); |
| docs/changes/radial-holo-panels-r2c-c1d.test-report.json | 原述不实已于 c1e 收回 |

## 验证

（timeout ≤120000ms；仅以下串联，表外禁跑）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && grep -c "_holoDown" src/WinQuick.App/Radial/RadialWindow.cs && grep -c "_holo?.ResetInteraction();" src/WinQuick.App/Radial/RadialWindow.cs && node -e "JSON.parse(require('fs').readFileSync('docs/changes/radial-holo-panels-r2c-c1d.test-report.json','utf8'));JSON.parse(require('fs').readFileSync('docs/changes/radial-holo-panels-r2c-c1b.test-report.json','utf8'));console.log('both-parse-ok')"
```
（预期：0 错误；13 绿；7 绿；_holoDown 计数=4；复位行=1；both-parse-ok。）