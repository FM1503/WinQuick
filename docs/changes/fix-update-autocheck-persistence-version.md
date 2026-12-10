---
slug: fix-update-autocheck-persistence-version
status: approved
date: 2026-12-10
tier: S
changed-files: src/WinQuick.App/WinQuick.App.csproj
---

# v1.3.1 版本号（行号现场核实：`<Version>` 在 L13）

- 改什么：csproj L13 `<Version>1.3.0</Version>` → `<Version>1.3.1</Version>`。
- 为什么：本版是**缺陷修复**——PMX #9「重启后『启动时自动检查更新』勾选被静默回滚」
  三处同族修复（换肤快照基底、面板重开刷新、模板 shellMenu/trimMemoryWhenIdle），
  用户已实测验收。按仓库惯例纯修复升 patch（v1.1.5、v1.1.4 同理）。
- 影响面：Velopack 更新索引与「关于」版本；tag v1.3.1 触发 CI。
- 回滚方式：docs/changes/fix-update-autocheck-persistence-version.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | src/WinQuick.App/WinQuick.App.csproj | 13 | 1.3.0 | 1 | <NL>    <Version>1.3.1</Version> |

## expect_after

| 文件 | 包含子串 |
| --- | --- |
| src/WinQuick.App/WinQuick.App.csproj | <Version>1.3.1</Version> |

## 验证

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.14.0/scripts/compile-change.mjs" docs/changes/fix-update-autocheck-persistence-version.md | python - ; dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && echo BUILD-OK
```