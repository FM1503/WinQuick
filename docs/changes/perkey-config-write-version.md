---
slug: perkey-config-write-version
status: approved
date: 2026-12-10
tier: S
changed-files: src/WinQuick.App/WinQuick.App.csproj
---

# v1.4.1 版本号（行号现场核实：`<Version>` 在 L13）

- 改什么：csproj L13 `<Version>1.4.0</Version>` → `<Version>1.4.1</Version>`。
- 为什么：本版是**纯修复 + 架构加固**——config.json 从「整份快照写回」改为
  「同文件·按键写入」，并补上更新重启前的强制冲刷（见 docs/changes/perkey-config-write.md）。
  v1.4.0 仍被实测在更新重启窗口丢勾选，说明 1.3.1 修的已知回滚路径之外仍有残留。
  按仓库惯例纯修复升 patch（v1.3.1、v1.1.5 同理）；本批无新用户能力，不升 minor。
- 影响面：Velopack 更新索引与「关于」版本；tag v1.4.1 触发 CI。
- 回滚方式：docs/changes/perkey-config-write-version.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | src/WinQuick.App/WinQuick.App.csproj | 13 | 1.4.0 | 1 | <NL>    <Version>1.4.1</Version> |

## expect_after

| 文件 | 包含子串 |
| --- | --- |
| src/WinQuick.App/WinQuick.App.csproj | <Version>1.4.1</Version> |

## 验证

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.14.0/scripts/compile-change.mjs" docs/changes/perkey-config-write-version.md | python - ; dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && echo BUILD-OK
```