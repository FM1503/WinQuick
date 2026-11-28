---
slug: radial-holo-panels-linkage-fix3
tier: M
status: approved
date: 2026-11-24
changed-files: preview/holo-panels-preview.html
review: quick
---

# 变更单（M）：linkage fix3——补回 hideChild else 分支闭合括号（规格 docs/specs/radial-holo-panels.md，approved）

## 根因
fix1 序号 4 的「新内容」以 `e.remove());` + 注释收尾，漏写原行的块闭合 `}`；hideChild 函数体亏一个右括号 → 整页 SyntaxError（决策层解析器二分定位：EOF depth 1，最后平衡点即在 hideChild 行；教训：跨轮改写整行时，替换文本必须逐字符含块尾）。

- 改什么：preview/holo-panels-preview.html 内 hideChild else 分支行补回 `}`。
- 为什么：恢复页面脚本运行（q 系渲染与自检全绿的前提）。
- 影响面：仅 hideChild flat 分支语法闭合；bandsvg 清理语义不变。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-linkage-fix3.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | preview/holo-panels-preview.html | 588 | .cgoe").forEach(e=>e.remove()); | 1 | <NL>  else{flatsvg.querySelectorAll(".cgone").forEach(e=>e.remove());flatrows.querySelectorAll(".cgoe").forEach(e=>e.remove());bandsvg.innerHTML="";} // 修 P2-3：flat 链收起子盘时清 bandsvg |

## expect_after

| 文件 | 包含子串 |
|---|---|
| preview/holo-panels-preview.html | .cgoe").forEach(e=>e.remove());bandsvg.innerHTML="";}` |

## 验证

（各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix3.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```