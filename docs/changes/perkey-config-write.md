---
slug: perkey-config-write
status: approved
date: 2026-12-10
tier: L
changed-files: src/WinQuick.App/Config/ConfigStore.cs, src/WinQuick.App/Radial/SettingsPanel.xaml.cs, src/WinQuick.App/Hosting/OverlayController.cs, src/WinQuick.App/Hosting/ResidentHost.cs, src/WinQuick.Probes/M0/SettingsProbe.cs, tests/WinQuick.Core.Tests/UpdateConfigTests.cs, src/WinQuick.App/WinQuick.App.csproj
review: quick
---

# config.json 改为「同文件·按键写入」（PMX #9 重开）

## 背景

config.json 此前由「整份快照写回」：设置面板/换肤各自组装一份完整 `AppConfig`，
再整体覆盖文件。任何持旧快照的路径都会覆写用户没打算改的键。

PMX #9 已经因此丢过两轮勾选：

- v1.3.1 修掉了三处已知回滚路径（换肤快照基底、面板重开不刷新、模板漏键）；
- **v1.4.0 仍被实测丢失**：10:22 取证，config.json 是 1.4.0 模板写入的，
  `autoCheck` / `shellMenu` / `autoStart` 三个键全成了 `false` ——
  这是整份快照写回机制的残留路径，而不是某个单点 bug。

用户决策原文：「这类用户配置应该单独持久化保存，不能因为程序更新或重启就被轻易覆写，
只能由用户手动操作变更」。经确认选「同文件·按键写入」（而不是另开文件或按段分文件）。

## 方案

### 1. 写入核心（`ConfigStore`）

- `ApplyMutations(basis, mutations)`：纯静态函数，把一串按键变更按序叠加到一份配置上，
  **叠加之后整体** `Validate()`，通过则返回 `RenderConfig(next)` 全文，失败则整体拒绝并给第一条问题。
  纯函数 + 无文件系统 = 单测落点。
- `UpdateConfig(mutations, out error)`：设置类改动的**唯一写入口**。
  基底取**磁盘最新值**（`File.ReadAllText` + `Parse`），解析失败退回内存值（顺手修复坏文件并记日志）；
  成功后 `WriteAllText` + `Reload()`（与 `SaveConfig` 同一收尾口径，检查 `AllOk`）。
- `SaveConfig` 保留，但**设置链路不再走它**，只留给首启种子/迁移这类不经过用户逐键操作的路径。

### 2. 面板逐键提交（`SettingsPanel`）

构造参数由 `Action<AppConfig> applyConfig` 改成 `Action<Func<AppConfig, AppConfig>> commit`。
`ApplyAndPersist` / `BuildConfig` 删除。每个 handler 只提交自己的那一个键：

| 控件 | 提交的键 |
| --- | --- |
| 遮罩滑块 | `appearance.dimOpacity` |
| 热键（探测通过） | `hotkey` |
| 调色盘提交 | `appearance.accentColor` + `appearance.recentAccentColors` |
| 调色盘拖拽预览 | `appearance.accentColor` |
| 动画三档 | `behavior.animationsEnabled` |
| 失焦关闭 | `behavior.hideOnFocusLoss` |
| 右键菜单集成 | `shellMenu` |
| 开机自启 | `startup.autoStart`（注册表仍是事实源，配置值仅作首启种子） |
| 自动检查更新 | `updates.autoCheck` |
| 恢复默认 | 整份 `new AppConfig()`（用户显式动作，**允许**整份重置） |

恢复默认顺带改成 `LoadFrom(notify: false)` + 一次整份提交：原 `notify: true` 会在
`_loading=false` 下逐控件赋值、各触发一次半截提交，去抖窗内被打断会留下半份默认值。

### 3. 宿主（`OverlayController` / `ResidentHost`）

- `SettingsChanged`（`EventHandler<AppConfig>`）→ `SettingsMutated`（`EventHandler<Func<AppConfig, AppConfig>>`）。
- `ResidentHost` 的待落盘队列从「一份快照」改成「按序的 mutation 列表」；
  `_live`（磁盘值 + 已排队变更的叠加态）只用于即时预览，不落盘。
- 换肤不再自己拼快照，而是把所有外观变更当成**一条 mutation** 入同一条队列。
- `PersistSettings` 一次取走整个队列调 `UpdateConfig`，成功后 `Reload` 让内存跟上磁盘。

### 4. 更新重启前强制冲刷（关键新路径）

`SetUpdateHooks` 的重启回调里，在 `ApplyAndRestart` 之前：

```csharp
_saveDebounce?.Stop();
PersistSettings();
```

机制：Velopack 的 `ApplyUpdatesAndRestart` 会**硬杀进程**去安装，WPF 的 `OnExit` 不会跑
（`Dispose` 里那次 `PersistSettings` 也就不存在）。不冲刷的话，去抖窗内最后 500ms 的改动
——典型就是「勾上自动检查更新 → 点立即更新」——会随旧进程一起消失，升级重启后又回到未勾选。

## 验收标准（用户实测项）

1. 勾选「自动检查更新」→ 立即更新并重启（或普通重启）→ **保持勾选**。
2. 取消勾选「自动检查更新」→ 重启 → **保持取消**。
3. 换肤/拖遮罩滑块不再影响任何未触碰的键：手改 config.json 里的无关键，
   再在面板做一次别的操作，该键仍在（用户自行加的注释除外 —— 模板重写本就覆盖注释，维持现状）。
4. 恢复默认仍整份重置（用户显式动作）。

## 验证

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && echo BUILD-OK
dotnet test tests/WinQuick.Core.Tests/WinQuick.Core.Tests.csproj --filter "FullyQualifiedName~UpdateConfigTests" --nologo && echo TESTS-OK
```

新增单测（`UpdateConfigTests`，直测 `ApplyMutations`）：

- `按键写入_未提及的键保留基底值`
- `按键写入_多变更按序叠加`
- `按键写入_非法合并整体拒绝`
- `按键写入_渲染文本含注释与全部键`

## 分级说明

定 L 而不是 S：净变更按实算 409 行（新增 369 / 删除 152，不含本变更单与版本号变更单），
`git diff --numstat` 逐文件：ConfigStore +84/-1、SettingsPanel +98/-93、OverlayController +7/-3、
ResidentHost +58/-24、SettingsProbe +39/-30、UpdateConfigTests +82/-0、csproj +1/-1。
且跨 App 的配置层、面板、两个宿主组件、
探针与单测五处，属于架构级改造而非单点修复。

## 现场偏差（与执行指令的差异）

- `ConfigStore` 实际在 **App 项目**（`WinQuick.App.Config`），不在 Core；
  单测能引用它是因为 `WinQuick.Core.Tests` 已引用 `WinQuick.App`。Core 未做任何改动（与指令一致）。
- `SettingsPanel` 的实时预览路径（`LiveAccent`）只提交 `accentColor` 一键，
  不把「最近使用」写进配置 —— 那是松手提交（`CommitAccent`）时才定的事。
- 探针 `--settings-probe` 的断言按逐键口径改写：原「一次 apply 写整份」的断言
  （高亮色经 `InvokeApplyForTest` 顺带写回）不再成立；现在断言
  「提交次数 = 2（热键、遮罩）」且「未提交调色盘时 `accentColor` 保持原值」。
## 顺带发现（留档不修，另案处理）

- 探针/首启噪音：内置默认菜单（DefaultMenu.Build）存在一个 action.target 为空的子项
  （menus.json: items[7].children[4]），每次 --settings-probe 与全新安装首启都会在崩溃日志
  记一条「配置有问题」（配置已被保底加载，不影响使用，但污染日志、干扰取证）。
- 探针「标题栏拖动」核对项为输入模拟类：本次复跑面板实际移动 (98,91) 且 PlacedByUser 通过，
  仅超出探针位移容差而标红——属 AGENTS.md 所述「受鼠标移动影响会间歇报红」的一类，不作常规依据。
