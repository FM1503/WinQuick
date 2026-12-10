---
slug: queue-url-items-version
status: approved
date: 2026-12-10
tier: S
changed-files: src/WinQuick.App/WinQuick.App.csproj
---

# v1.4.0 版本号（行号现场核实：`<Version>` 在 L13）

- 改什么：csproj L13 `<Version>1.3.1</Version>` → `<Version>1.4.0</Version>`。
- 为什么：本版是**新能力**——PMX #8「启动队列支持添加网页链接并用默认浏览器打开」，
  新增队列条目的「网页链接…」入口与 `UrlEntry` 校验。按仓库惯例新功能升 minor
  （v1.3.0 全息面板、v1.2.0 配色重设计同理）。
- 影响面：Velopack 更新索引与「关于」版本；tag v1.4.0 触发 CI。
- 回滚方式：docs/changes/queue-url-items-version.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | src/WinQuick.App/WinQuick.App.csproj | 13 | 1.3.1 | 1 | <NL>    <Version>1.4.0</Version> |

## expect_after

| 文件 | 包含子串 |
| --- | --- |
| src/WinQuick.App/WinQuick.App.csproj | <Version>1.4.0</Version> |

## 验证

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.14.0/scripts/compile-change.mjs" docs/changes/queue-url-items-version.md | python - ; dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && echo BUILD-OK
```