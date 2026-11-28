---
slug: radial-holo-panels-linkage-fix1
tier: M
status: approved
date: 2026-11-24
changed-files: preview/holo-panels-preview.html, preview/_verify.mjs
review: quick
---

# 变更单（M）：linkage 轮修复——重复 const el 致死、逐档 catch、bandsvg 残留、_verify 假绿防线（规格 docs/specs/radial-holo-panels.md，approved）

## 根因（决策层定位）
linkage 变更表序号 1 的旧块声明 11 行，实际 band6 块占 720..731（12 行，含块末 const el 行）；替换后 723/724 出现两行 `const el=document.getElementById("selfcheck");` → 同作用域重复 const → SyntaxError，整页脚本死亡（_verify 自检段空白仍判「全部通过」，即 band6 reviewer P1-2 预言的假绿路径）。同轮落实 P1-2（逐档 catch+判红词表）与 P2-3（flat hideChild 不清 bandsvg、drawOldWheel 不清 bandsvg）。

- 改什么：删 724 重复行；714-715 改逐档 try/catch；636、571 补 bandsvg 清理；_verify.mjs 77 行判红加 ❌/不达标/空文本。
- 为什么：修复 linkage 执行事故并堵 reviewer 认定有效的 P1-2/P2-3。
- 影响面：仅原型页与原型自检器的健壮性；q 系渲染逻辑不动。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-linkage-fix1.rollback.json；一键还原 node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix1.md --rollback | python -

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | preview/holo-panels-preview.html | 724 | const el=document.getElementById | 1 | |
| 2 | preview/holo-panels-preview.html | 714 | try{["q1","q4","q5","q6"] | 2 | <NL>   ["q1","q4","q5","q6"].forEach(sb=>{try{state.band=sb;drawBandPath(mq0,mH2,1,cq0);res.push([sb,bandsvg.childNodes.length]);}<NL>     catch(err){res.push([sb,0]);window.__errors.push(sb+" 渲染抛错: "+err.message);}});<NL>   state.band=keep;bandsvg.innerHTML=""; |
| 3 | preview/holo-panels-preview.html | 636 | cssstack.innerHTML=""; | 1 | <NL>  flatsvg.innerHTML="";flatrows.innerHTML="";cssstack.innerHTML="";bandsvg.innerHTML=""; // 修 P2-3：切现状轮盘也要清光路残留 |
| 4 | preview/holo-panels-preview.html | 571 | .cgoe").forEach(e=>e.remove());} | 1 | <NL>  else{flatsvg.querySelectorAll(".cgone").forEach(e=>e.remove());flatrows.querySelectorAll(".cgoe").forEach(e=>e.remove());bandsvg.innerHTML=""; // 修 P2-3：flat 链收起子盘时清 bandsvg |
| 5 | preview/_verify.mjs | 77 | const failed = /✗/ | 1 | const failed = /✗\|❌/.test(r.check) \|\| /出错\|失败\|不达标/.test(r.check) \|\| !(r.check\|\|"").trim(); // 修 P1-2：本页断言行用 ❌/「共 N 行不达标」；自检文本为空=页内脚本没跑起来，同样判红（此前空文本假绿被 linkage 事故实锤） |

## expect_after

| 文件 | 包含子串 |
|---|---|
| preview/holo-panels-preview.html | 渲染抛错 |
| preview/holo-panels-preview.html | 修 P2-3 |
| preview/_verify.mjs | 不达标 |

## 验证

（各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix1.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```