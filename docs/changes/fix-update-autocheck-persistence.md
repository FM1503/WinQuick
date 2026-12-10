---
slug: fix-update-autocheck-persistence
tier: M
status: approved
date: 2026-12-10
code-files: src/WinQuick.App/Hosting/ResidentHost.cs, src/WinQuick.App/Radial/SettingsPanel.xaml.cs, src/WinQuick.App/Config/ConfigStore.cs, src/WinQuick.App/Hosting/OverlayController.cs
review: quick
---

# 变更单：重启后「启动时自动检查更新」勾选状态丢失

> 说明：本次实际改动落在 4 个源文件（ResidentHost / SettingsPanel / ConfigStore / OverlayController）
> 与 1 个测试文件（tests/WinQuick.Core.Tests/UpdateConfigTests.cs）。
> `AppConfig` 仅被读取、未改。

## 问题

用户报告「重启后，设置里的启动时自动检查更新勾选框被取消勾选」（PMX 任务 #9）。

排查结论：`updates.autoCheck` 的序列化往返、`ConfigStore.RenderConfig` 的 updates 段、
面板的 `BuildConfig` 读控件，三者本身都是对的。缺陷在**状态流的「陈旧基底覆盖」族**：
某条保存路径拿了一份过时的配置当基底，把用户刚改动（还在去抖窗内）或文件里已有的值写回旧值。

## 根因（三条）

### H1：换肤快照以 `_config.Config` 为基底，覆盖去抖窗内的改动

- 位置：`src/WinQuick.App/Hosting/ResidentHost.cs` `OnSkinChanged`（约 799 行起）。
- 机制：设置面板勾选 `AutoUpdateBox` → `OnSettingsChanged` 把新配置存进 `_pendingSettings`
  → 启动 500ms 去抖，**写盘与 `_config.Config` 刷新都还没发生**。
  此时用户点一下皮肤 → `OnSkinChanged` 用 `_config.Config with { Appearance = … }` 构造新快照，
  `Updates` 段沿用 `_config.Config` 里的**旧值**（false），`_pendingSettings` 被整份替换。
- 结果：500ms 后 `PersistSettings` 写盘的是换肤快照 —— `updates.autoCheck` 回到 false。
  同一原因也覆盖：若某次 `Reload` 校验失败、`_config.Config` 未刷新，换肤会把旧值写一遍。
- **掩盖机制**：`AutoUpdateBox` 的勾选态来自控件本身，不回读文件；
  用户看到面板仍显示「已勾选」，直到**重启**面板按文件重建时才穿帮。

### H2：设置面板只建一次、重开不重载；热重载不刷新面板基底

- 位置：`src/WinQuick.App/Hosting/OverlayController.cs` `OpenSettings`（约 991 行 `_settingsPanel ??=`）；
  `SettingsPanel._original`（readonly）；`ResidentHost.OnConfigChanged`（约 660 行）。
- 机制：面板进程内复用，`SettingsPanel._original` 是 readonly，重开从不调用 `LoadFrom` ——
  面板永远显示**首次创建时**的配置。`_overlay._settings` 也只在 `OpenSettings` 入口赋值一次，
  热重载（手改 config.json、外部进程写）不刷新它。
- 结果：文件里已是 false、面板仍显示已勾；用户随后任何一次「改动即保存」都会以控件状态
  （已勾）和 `_original` 旧值重建整份配置 —— **把错误状态固化写回**，掩盖并延续 H1 的后果。

### H3：渲染模板硬编码 / 漏键，保存即重置

- 位置：`src/WinQuick.App/Config/ConfigStore.cs` `RenderConfig`（约 405–430 行）。
- 机制一：`"shellMenu": true,` **硬编码**，无视 `config.ShellMenu` —— 用户取消勾选
  「文件右键菜单」后，下一次任何保存都会把 true 写回文件，重启复活。
- 机制二：`behavior` 段漏了 `trimMemoryWhenIdle` —— 解析时回落到 `BehaviorConfig` 默认 `true`，
  用户的显式关闭在每次保存后被重置。`SettingsPanel.BuildConfig` 同样漏键，
  内存里的配置对象先丢了这一项，写盘再丢一次。

## 改动

### 1. `src/WinQuick.App/Hosting/ResidentHost.cs`

- `OnSkinChanged`（约 800 行）：基底改为 `_pendingSettings ?? _config.Config`（先取进局部变量
  `basis`，`with` 的两处引用同一基底），并加注释写明去抖窗覆盖机制与 PMX #9 的因果。
- `OnConfigChanged`（约 667 行）：`ApplyPendingShellRequest` 之前补
  `_overlay.SetSettingsSource(_config.Config);` —— 热重载后让面板创建基底跟上新配置。

### 2. `src/WinQuick.App/Radial/SettingsPanel.xaml.cs`

- `_original`（约 50 行）去掉 `readonly`，注释说明重开时须跟着换，否则 `BuildConfig`
  沿用的字段（热键回退、皮肤/形态、悬停延迟）按首次创建的旧值写回。
- 新增 `public void RefreshFrom(AppConfig config)`（约 304 行）：换 `_original` +
  `LoadFrom(config, notify: false)`。只在面板不可见时调用（`OverlayController.OpenSettings` 已保证）。
- `BuildConfig` 的 `Behavior` 段（约 1464 行）补
  `TrimMemoryWhenIdle = _original.Behavior.TrimMemoryWhenIdle,`（沿用样板同 `HoverOpenDelayMs`）。

### 3. `src/WinQuick.App/Config/ConfigStore.cs`

- `RenderConfig` 模板：`"shellMenu": true,` → `"shellMenu": {{Bool(config.ShellMenu)}},`，上方补注释。
- `behavior` 段补 `"trimMemoryWhenIdle": {{Bool(config.Behavior.TrimMemoryWhenIdle)}}`
  （`hideOnFocusLoss` 行补逗号，新行作为段内最后一项不带逗号），上方补注释。

### 4. `src/WinQuick.App/Hosting/OverlayController.cs`（接线）

`OpenSettings` 在 `_settingsPanel ??= CreateSettingsPanel();` 之后补
`_settingsPanel.RefreshFrom(_settings);` —— `_settings` 已由 `ResidentHost.OpenSettings` /
`OnConfigChanged` / `OnSettingsChanged` 保持为最新，复用分支上刷新即可（面板此时不可见）。
不接线的话 `RefreshFrom` 只是死代码，H2 仍未修。`RefreshFrom` 内部 `LoadFrom(config, notify: false)`
有 `_loading` 守卫，不会因刷新本身写出配置。

### 5. `tests/WinQuick.Core.Tests/UpdateConfigTests.cs`

追加三条往返测试：`shellMenu_关闭态_渲染解析往返保持`、
`trimMemoryWhenIdle_关闭态_渲染解析往返保持`、`trimMemoryWhenIdle_默认渲染往返为开`；
类注释补同族缺陷说明。

## 验收标准（用户实测项）

1. 勾选「启动时自动检查更新」→ 换一次皮肤 → 关闭并重启应用 → 仍为勾选；
2. 取消勾选「启动时自动检查更新」→ 重启 → 仍未勾选；
3. 取消勾选「文件右键菜单」→ 保存任意其它设置 → 重启 → 仍未勾选（原为硬编码 true 必然复活）；
4. 手改 config.json 的 `updates.autoCheck` → 重开设置面板 → 面板勾选态与文件一致。

## 分级说明（tier M）

本单净变更约 79 行（4 个源文件 +73/-6 与测试 +25）、跨 5 个文件的状态流修复，
超出 S 级 30 行上限，故定级 M。审查走用户实测验收（见 accept 标记：
docs/changes/fix-update-autocheck-persistence-accept.md）。

## 验证

- `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo`：0 error；
- `dotnet test tests/WinQuick.Core.Tests/WinQuick.Core.Tests.csproj --filter "FullyQualifiedName~UpdateConfigTests|FullyQualifiedName~ConfigTests" --nologo && echo TESTS-OK`：
  - 新增：`shellMenu_关闭态_渲染解析往返保持`、`trimMemoryWhenIdle_关闭态_渲染解析往返保持`、
    `trimMemoryWhenIdle_默认渲染往返为开`；其余原有用例全绿。
- 缺陷 #1 / #2 属状态流，走不了纯函数单测，由用户按上面四条验收项实测。

## 顺带发现（留档不修）

`OnResetClick` → `LoadFrom(new AppConfig(), notify: true)` 在 `_loading = false` 的状态下
逐控件赋值，中途控件事件（如预设下拉变更）可能在半载入状态触发一次 `ApplyAndPersist`，
写出混合配置。最终一次写入会收敛为默认值，仅存在瞬态错盘窗口，未修。