---
slug: queue-url-items
tier: L
status: approved
date: 2026-12-10
changed-files: src/WinQuick.Core/Config/UrlEntry.cs, src/WinQuick.Core/Config/MenuAction.cs, src/WinQuick.App/Radial/UrlEntryWindow.xaml, src/WinQuick.App/Radial/UrlEntryWindow.xaml.cs, src/WinQuick.App/Radial/SystemLocationPicker.xaml, src/WinQuick.App/Radial/SystemLocationPicker.xaml.cs, tests/WinQuick.Core.Tests/UrlEntryTests.cs
review: quick
---

# 变更单：启动队列支持添加网页链接（PMX #8）

## 背景

需求原文：「启动队列需要支持添加浏览器网页链接，用默认浏览器打开」。

## 现状勘探结论：只缺「添加入口」

执行、持久、显示三侧都是现成的，本变更一行都没改它们：

- **执行侧**：`ActionExecutor.Run`（`src/WinQuick.App/Actions/ActionExecutor.cs:82`）已有
  `"url" => OpenWithShell(NormalizeUrl(action.Target))` —— 用默认浏览器打开，输入无 scheme 时
  `NormalizeUrl` 自动补 `https://`。
- **持久侧**：队列项复用 `MenuItemSpec` + `MenuAction`，`launch-queues.json` 往返整份动作
  （`src/WinQuick.Core/Config/LaunchQueues.cs`，`LaunchQueueItemFile.Action` 的注释写明
  「launch / open / url / shell」）。队列执行器逐项走 `ActionExecutor.ExecuteSync`
  （`src/WinQuick.App/Actions/LaunchQueueRunner.cs:162`）；文件夹批只圈 `open` 类型，url 项自然走单步。
- **显示侧**：队列编辑器行在图标取不到时已有占位圆 + 首字兜底
  （`src/WinQuick.App/Radial/SettingsPanel.xaml.cs:1009` 起）。

缺口只有一个：「添加…」选择界面（`SystemLocationPicker`）没有录入网址的入口，
用户只能去手写 `launch-queues.json`。

## 方案

1. **`UrlEntry`（Core，纯函数）**：输入规范化与标签派生，可脱离 UI 单测。
   - 去首尾空白；输入里没有「://」时补 `https://`（用户最常见的输入是裸域名）；
   - 必须解析为绝对 URI、**scheme 白名单只收 http/https**、host 非空。
     白名单的安全理由：执行侧是 `Process.Start` + `UseShellExecute`，它会把任意 scheme
     交给系统协议处理器 —— `file:///`、`ms-xxx:` 之类不该从这条入口进来。
   - 浏览器执行时若目标没有协议头也会自动补 `https://`（`ActionExecutor.NormalizeUrl`），
     这里**入队前就规范化**，两份 json 里存的就是可直接打开的标准 URL。
2. **`UrlEntryWindow`（App）**：单输入微对话框，视觉与 `SystemLocationPicker` 同一套令牌与样式；
   输错时红字提示、窗口不关，改完可重试。
3. **`SystemLocationPicker` 第三个按钮「网页链接…」，仅队列语境可见**：
   任务口径是启动队列；菜单「＋」是启动器语境，先不放。执行侧 url 类型本来就通吃，
   菜单侧将来要开只需去掉那行可见性判断。

## 验收标准（用户实测项）

1. 设置 → 启动队列 →「添加…」→ 出现「网页链接…」按钮 → 输入 `github.com` → 确定后队列里出现
   标签为 `github.com` 的条目；
2. 触发该队列 → 默认浏览器打开该网址；
3. 重启应用后条目仍在，且仍能打开；
4. 输入 `ftp://x` 或空串 → 红字提示，窗口不关，程序不崩。

## 分级说明（tier L）

净变更约 335 行（4 个新建文件全文 + 3 处修改），超出 S(30)/M(120) 上限，按行数定级 L；审查走 quick（frontmatter review: quick）+ 用户实测验收。

## 验证

- `dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && echo BUILD-OK`：0 error；
- `dotnet test --filter FullyQualifiedName~UrlEntryTests --nologo && echo TESTS-OK`：全绿。