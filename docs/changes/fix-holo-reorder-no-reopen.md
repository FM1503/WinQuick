---
slug: fix-holo-reorder-no-reopen
tier: S
status: approved
date: 2026-11-28
code-files: src/WinQuick.App/Radial/HoloPanelView.cs, src/WinQuick.App/Radial/RadialWindow.cs, tests/WinQuick.Core.Tests/HoloPanelViewTests.cs, tests/WinQuick.Core.Tests/HoloReorderRestoreTests.cs
review: quick
---

# 变更单：面板堆重排落盘后子盘恢复改为静态

## 现象（用户原话）
「选项拖拽调整松开后子盘会重新打开一次，体验不好」。

上一单 `docs/changes/holo-drag-reorder.md` 的「已知限制」里写着「重排后子盘重开会走一次生长动画，
可接受」——本单是用户对这条限制的否决，把它关掉。

## 根因（读码 + 单测实测，与主会话推断的差异标了出来）
1. 松手 → `ReorderRequested` → `ResidentHost.OnReorderRequested` → `MenuEditor.Move` → `PersistMenu`
   → 配置热重载 → `RebuildForMenu` → `ApplyMenuCore` 面板堆分支 → `ApplyHoloCore`
   → `HoloPanelView.Build` 全新视图（`_childParent` 从 null 起步）。与推断一致。
2. 上一单为此补的恢复是 `OpenChild`：`MotionOn && HoloMotionMs > 0` 时走 `Rebuild(morph:true)`，
   即 240ms 从主盘行带「长出来」。用户看到的「重新打开一次」就是这段动画重放。与推断一致。
3. **【与推断不符的一处】** 两条恢复路径不是「可能」并存，而是**一次拖拽会连着重建两次**：
   第一份重建发生在 `RebuildForMenu`（用窗口自己记的值 `CaptureHoloChildSpec`），
   紧接着 `ResidentHost.OnConfigChanged` 里内容签名判定为真，再调一次 `RebuildForMenu`
   （中间还夹着按原菜单下标猜的 `ReopenChildArc`），于是 `ApplyHoloCore` 又跑一遍。
   第二次时旧视图早已不是「用户在看的那份」，记录值取不到——只剩按原菜单下标映射的那条路。
4. **【与推断不符的第二处】** `ReopenChildArc` 的**轮盘分支**（`_path.SwitchBranch` +
   `ExpandChildArcForPath(immediate:true)`）在窗口当前是轮盘形态时会被这条旗标调到：
   它不重建视图、无动画，只是把 `_path` 静默改成「展开那一组」——用户没在轮盘上做任何事，
   却留下一个下次唤出才看得见的路径变更。这是上一单接线时带出来的越界。
   （`ResidentHost` 的旗标路径本身对连按两次是幂等的：`if (IsVisible)` 前置 + 消费后置 -1。）
5. 另外两处核对结论：`ApplyHoloCore` 的「重建 → 交换 Content」在同一个同步块内，不存在子盘先消失一帧；
   **holo 入场（`_mainEnterT` / 根不透明度）不会在 Build 时重放**（只在唤出时由 `PrepareEntrance`/
   `PlayEntrance` 驱动），所以可见的「重放」只有生长。不构成阻塞。
6. 图标不闪：`ShellIcons.GetScaled` 有跨视图的进程内缓存（另加磁盘 iconcache），换视图不重新解码。

## 一个实测发现（写下来省下一次）
`MenuItemSpec` 是 record，**但 `Children` 是列表**——record 的等值比较逐项走列表引用。
重排落盘后重解析出来的「同一个分组」与旧实例 `Equals` 为 **false**。
所以只按记录值找的新行号会静默落空、子盘被收起（本轮用最小菜单直接验到：
旧行 0 与新行 1 标签相同、`Equals` 为 false）。

## 修法
1. `HoloPanelView.OpenChildImmediate(mainIndex)`：置 `_childParent` + `Rebuild(morph:false)`，
   与 `MotionOn=false` 的瞬现**同一处实现**。交互式 `OpenChild` 一字未动（用户主动点分组展开
   仍要从行带长出来，那是挑定的 c1 观感，不是本单对象）。
2. `RadialWindow.ApplyHoloCore`：
   - 恢复改调 `OpenChildImmediate`，且**放在 `Content = holo.Root` 交换之前**（新视图未挂树时
     `Build` 的初始 `Rebuild` 与静态展开是同一时刻的同一件事，首帧即终态，也少一次整树重画）；
   - 交换之后补一次 `ApplyParallax` + `SetHover`（重建前的视差与最后指针取自旧视图，
     见 `CaptureHoloViewState` / `RestoreHoloViewState`）——否则松手后指针停着不动的那一段时间里，
     盘先跳回“居中”、高亮先丢。
3. 跨两次重建的凭据：`_holoPendingReopen`（交接棒，落实即清空）。第二次重建时旧视图没开子盘，
   沿用它，于是两条路径收敛到**同一次**静态恢复，不再有第二次生长/第二次按原下标猜。
4. `ReopenChildArc`：holo 分支改 `OpenChildImmediate`；**非面板堆态直接返回**
   （否则会把轮盘 `_path` 静默改成「展开那一组」，见根因 4）。轮盘自己的子弧重开走
   `ApplyMenuCore` 的 `previousOpenParent` 分支，不经过这里，行为无损失。
5. 恢复时找新行号 `FindHoloRow` 三级：记录值 → 标签 → 原菜单下标。
   最后一级只在「这一项没动过、只是内容变了」（改名热重载）时走得到。
6. `HoloPanelView` 记录视差来源指针位（`TryGetParallax`），`StopParallax` 一并清掉——偏移与指针是同一对状态。

**未改动**（按要求）：`ApplyMenuCore` 的 #40 `ReferenceEquals` 跳过守卫、轮盘分支本体、
`EndHoloDrag` / `PanelDragReorder` 拖拽逻辑、交互式 `OpenChild` 的生长、任何令牌。

## 已知限制关闭清单
| 限制 | 出处 | 状态 |
|---|---|---|
| 「重排后子盘会走一次生长展开动画」 | `docs/changes/holo-drag-reorder.md` §已知限制 | **本单关闭** |
| 「菜单内容真变更时的重建仍会收起子盘」 | `docs/changes/fix-holo-settings-child-keep.md` §已知限制 | **本单关闭**（同上一条恢复路径，热重载/换肤一视同仁） |

旧变更单原文不改，以本单为准。

## 仍然存在的边界（如实登记）
- **重建本身仍在**：一次拖拽依然会重建两次视图（第二次是菜单热重载带来的），只是都静默、
  子盘不再重放动画。要消掉第二次重建得改 `ResidentHost`/`OverlayController` 的重建判定
  （本单不动那条链：它是所有菜单变更的唯一入口）。
- 恢复「按标签」兜底：两个分组同名且其中一个被拖出主盘时，可能把子盘开到另一个同名分组上。
  这是「宁可错开一个分组也不收起」的取舍；同级重名本身在菜单里就不可区分。
- 不做行位移跟随/插入间隙动画（沿用 v1 范围）。

## 验收标准
1. 设置模式拖**子盘**某行松手 → 子盘不播「重新打开」动画，顺序直接是新的；
2. 拖**主盘**行且子盘开着 → 子盘原地保持且仍指向原分组（不被收起、不被指到别的组）；
3. 主动点开/收起子盘 → 生长动画照旧；
4. 非设置模式与轮盘形态照旧；轮盘态不再受「在面板堆里拖过一行」的影响（下次唤出不预展开某组）；
5. #40 设置开关子盘保持照旧；换肤、菜单热重载时子盘不再被收起。

## 验证
- `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo` → 0 警告 0 错误；
  `src/WinQuick.Probes` 同 → 0 警告 0 错误。
- `dotnet test --filter "FullyQualifiedName~Holo|~Panel|~Reorder|~MenuEditor"` → 148 项全绿。
  新增 `HoloReorderRestoreTests` 6 项（子行重排静态恢复、主盘行重排仅凭记录值恢复、用户点开仍生长、
  菜单真变更静态保持、换肤静态保持、轮盘态旗标不改路径），
  `HoloPanelViewTests` 新增 4 项（静态开子盘不播生长、交互式仍请求生长、动效关时同构、视差状态成对清零）。
  上一单的「按记录值找回新行号」逻辑仍在（`FindHoloRow`），并由「主盘行重排后父项是行 1」锁定。
- 静态 vs 动画本身不做单测锁动画（不是纯逻辑）；能锁的都锁了：`IsMorphHooked`（恢复走生长必红）、
  `OpenChild` 仍请求生长（交互式被改静态必红）。
- 不做像素/采样核对、不启界面自查（AGENTS.md §1：观感与手感归用户）。

## 回滚
`docs/changes/fix-holo-reorder-no-reopen.rollback.json`（RadialWindow.cs、HoloPanelView.cs、
HoloPanelViewTests.cs 本单改动后的快照，base64）；新增文件 `tests/WinQuick.Core.Tests/HoloReorderRestoreTests.cs`
直接删除即可回滚。

## 验收

用户 2026-11-28 实测通过：验收标准 1-5 逐条过（子盘不重播打开动画、拖主盘行子盘原地保持、主动点开收起仍生长、非设置与轮盘照旧、换肤与菜单热重载不收起子盘）。
