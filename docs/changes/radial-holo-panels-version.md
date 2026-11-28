---
slug: radial-holo-panels-version
status: approved
date: 2026-11-28
tier: S
changed-files: src/WinQuick.App/WinQuick.App.csproj
---

# v1.3.0 版本号（行号现场核实：`<Version>` 在 L13，前例写的 L12 已因文件增行漂移）

- 改什么：csproj L13 `<Version>1.2.0</Version>` → `<Version>1.3.0</Version>`。
- 为什么：本批是**新能力**——全息面板堆（SAO 形态）整套源码首次入库、面板拖拽重排、
  编辑态点击切子环、设置态子盘保持。按仓库惯例新功能升 minor（v1.1.2 面板摆位、
  v1.2.0 配色重设计同理）。
- 影响面：Velopack 更新索引与「关于」版本；tag v1.3.0 触发 CI。
- 回滚方式：docs/changes/radial-holo-panels-version.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | src/WinQuick.App/WinQuick.App.csproj | 13 | 1.2.0 | 1 | <NL>    <Version>1.3.0</Version> |

## expect_after

| 文件 | 包含子串 |
| --- | --- |
| src/WinQuick.App/WinQuick.App.csproj | <Version>1.3.0</Version> |

## 验证

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.12.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-version.md | python - ; timeout 115 dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo
```