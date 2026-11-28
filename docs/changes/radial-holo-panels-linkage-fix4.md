---
slug: radial-holo-panels-linkage-fix4
tier: M
status: approved
date: 2026-11-24
changed-files: preview/holo-panels-preview.html, preview/_verify.mjs
review: quick
---

# 变更单（M）：linkage fix4（修订版）——q3 落定遮挡与鬼影（链审 P1×2）+ 空行/哨兵 P2 清理（规格 docs/specs/radial-holo-panels.md，approved）

## 根因
链审（radial-holo-panels-linkage.review-report.json，pass-with-issues）实测两点 P1：一、morphChildPoly.done() 用 svgPoly 追加落定本体，时序在子行命中多边形（.cchild）之后→不透明本体盖住子行，悬停高亮失效、pointerenter/click 被吞；二、无代际令牌，hideChild/换档后在途 rAF 与 setTimeout(done) 照常执行→收起后补出鬼影本体。同轮清理 fix1/fix3 的 <NL> 转录空行与 _verify 哨兵文本假绿路（缺 selfcheck 元素时 r.check 非空不含判红词→仍绿）。
本版修订记录两笔工具级教训：一、编辑行的锚点列必须是首行真实子串（`-` 占位仅适用新文件行）——空行删除改为并入相邻代码行块；二、新内容单元格尾部多余 <NL> 会在替换块末尾造新空行——删除尾 <NL>。

- 改什么：morphChildPoly 重写（++morphGen 令牌、done 内 insertBefore 回子行前、帧内代际检查）；hideChild flat 分支加 morphGen++；三处空行清除（732-734、653-655、586-589 块内）；_verify 判红词表补「没有 selfcheck 元素」。
- 为什么：链审 P1×2（用户已批准处置=立即修）+ P2×3。
- 影响面：q3 生长动画落定与取消路径；其余五档渲染不动；selfCheck 断言逻辑不动。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-linkage-fix4.rollback.json（上次 FAIL 未应用任何补丁，本快照即修订版应用前状态）。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | preview/holo-panels-preview.html | 732 | const keep=state.band | 3 | <NL>   const keep=state.band,e0=window.__errors.length,res=[];<NL>   ["q1","q4","q5","q6"].forEach(sb=>{try{state.band=sb;drawBandPath(mq0,mH2,1,cq0);res.push([sb,bandsvg.childNodes.length]);} |
| 2 | preview/holo-panels-preview.html | 653 | function drawOldWheel(){ | 3 | <NL>function drawOldWheel(){<NL>  flatsvg.innerHTML="";flatrows.innerHTML="";cssstack.innerHTML="";bandsvg.innerHTML=""; // 修 P2-3：切现状轮盘也要清光路残留 |
| 3 | preview/holo-panels-preview.html | 586 | if(state.render==="css"){cssstack | 4 | <NL>  if(state.render==="css"){cssstack.querySelectorAll(".childp,.crow").forEach(e=>e.remove());bandsvg.innerHTML="";}<NL>  else{flatsvg.querySelectorAll(".cgone").forEach(e=>e.remove());flatrows.querySelectorAll(".cgoe").forEach(e=>e.remove());bandsvg.innerHTML="";morphGen++;} // 修 P2-3 清 bandsvg；修 q3-P1：收起即废在途生长动画 |
| 4 | preview/holo-panels-preview.html | 289 | function morphChildPoly | 6 | <NL>let morphGen=0; // 生长动画代际令牌：hideChild/换档/重渲染即作废在途 rAF 与落定回调（链审 q3-P1 鬼影本体）<NL>function morphChildPoly(rowQ,cq,ch){ // q3：面板从悬停行矩形「长」到子盘终形（240ms），落定后静置零痕迹<NL>  const gen=++morphGen,t0=performance.now(),D=240,p=svgPoly(rowQ,"url(#holo)",P().line,1.4,"cgone cmorph");<NL>  const done=()=>{if(gen!==morphGen)return;p.remove();<NL>    const b=svgPoly(chamferQuad(cq,chamferF()),"url(#holo)",P().line,1.4,"cgone");<NL>    if(first)flatsvg.insertBefore(b,first); // 本体必须插回子行命中层之前，svgPoly 追加会盖死 pointerenter/click（链审 q3-P1）<NL>    drawCorners(cq);headBand(cq,ch);};<NL>  const first=flatsvg.querySelector(".cchild");<NL>  (function fr(){if(gen!==morphGen){p.remove();return;}<NL>    const k=Math.min(1,(performance.now()-t0)/D),e=1-Math.pow(1-k,3);<NL>    p.setAttribute("points",lerpQuad(rowQ,cq,e).map(q=>q[0].toFixed(1)+","+q[1].toFixed(1)).join(" "));<NL>    if(k<1)requestAnimationFrame(fr);else setTimeout(done,120);})();} |
| 5 | preview/_verify.mjs | 77 | const failed = | 1 | const failed = /✗\|❌/.test(r.check) \|\| /出错\|失败\|不达标/.test(r.check) \|\| /没有 selfcheck 元素/.test(r.check) \|\| !(r.check\|\|"").trim(); // 修 P1-2+链审 P2：判红词表补 ❌/不达标/缺 selfcheck 哨兵——页死与页缺自检容器都不得判绿 |

## expect_after

| 文件 | 包含子串 |
|---|---|
| preview/holo-panels-preview.html | const gen=++morphGen |
| preview/holo-panels-preview.html | flatsvg.insertBefore(b,first) |
| preview/holo-panels-preview.html | morphGen++;} |
| preview/_verify.mjs | 没有 selfcheck 元素 |

## 验证

（各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix4.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```