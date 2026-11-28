---
slug: radial-holo-panels-linkage-fix5
tier: M
status: approved
date: 2026-11-24
changed-files: preview/holo-panels-preview.html
review: quick
---

# 变更单（M）：linkage fix5——q3 z 序死代码与令牌覆盖修复（复审 fix4 fail 后的第一轮整改；规格 docs/specs/radial-holo-panels.md，approved）

## 根因（复审实测，非推断）
一、fix4 的 `const first=flatsvg.querySelector(".cchild")` 在 morphChildPoly 调用瞬间求值，而 renderChildFlat 先删光 .cgone 后 554-565 行才建子行→first 恒 null，insertBefore 永不执行，本体仍盖在子行上（CDP 实测：本体子元素索引 30 > 首个 .cchild 17）。二、morphGen++ 只加了 hideChild 一路径，换档到非 q3（band 处理器直调 renderChildFlat 前无令牌作废）、切现状轮盘（drawOldWheel）、rebuild 均不作废，三条路径各实测出鬼影本体（headBand/角括无 class，.cgone 清理扫不到）。三、selfCheck 无落定 z 序断言，16 行全绿恰为本轮 P0 盲区。

- 改什么：本体落位抽成 placeBodyUnderRows 纯函数并在 done() 时刻调用；morphGen++ 补进 renderChildFlat 与 rebuild（drawOldWheel 只经 rebuild 进入，一并覆盖）；592/593、737/738 两块空行净删；selfCheck 增「q3 落定 z 序」可失败断言。
- 为什么：fix4 复审 fail 的 P0/P1/P2 全部处置。
- 影响面：仅 q3 落定与取消路径、selfCheck、两处空行；其余五档渲染不动。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-linkage-fix5.rollback.json。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | preview/holo-panels-preview.html | 749 | 关联标示渲染无脚本错误 | 1 | <NL>   const pck=svgPoly([[60,60],[120,60],[120,90],[60,90]],"rgba(0,0,0,0)","rgba(0,0,0,0)",0,"cgone cchild tmpchk");<NL>   const bck=svgPoly([[20,20],[40,20],[40,40],[20,40]],"rgba(0,0,0,0)","rgba(0,0,0,0)",0,"cgone tmpchk");<NL>   placeBodyUnderRows(bck);<NL>   const zin=[...flatsvg.children].indexOf(bck)<[...flatsvg.children].indexOf(pck);<NL>   flatsvg.querySelectorAll(".tmpchk").forEach(e=>e.remove());<NL>   T("q3 落定 z 序：本体插到首个子行命中层之前",zin,"");<NL>   T("关联标示渲染无脚本错误",window.__errors.length===e0,window.__errors.slice(e0).join(" / "));} |
| 2 | preview/holo-panels-preview.html | 737 | const cq0=panelQuad(MAIN_X | 2 | const cq0=panelQuad(MAIN_X+MW/2+cwx/2+childGap(),300,cwx,chx,55,-state.tiltC); |
| 3 | preview/holo-panels-preview.html | 678 | function rebuild(){ | 2 | function rebuild(){<NL>  morphGen++; // 重渲染/切现状轮盘统一入口作废在途生长动画（fix5-P1）<NL>  cur.lvl=0;cur.row=0;cur.childRow=0;cur.main=-1;armIdx=null; |
| 4 | preview/holo-panels-preview.html | 592 | function hideChild(){ | 2 | function hideChild(){armIdx=null;cur.main=-1; |
| 5 | preview/holo-panels-preview.html | 534 | function renderChildFlat(){ | 2 | function renderChildFlat(){<NL>  morphGen++; // flat 重渲染即作废在途 q3 动画（fix5-P1：换档到非 q3 经此路径）<NL>  flatsvg.querySelectorAll(".cgone").forEach(e=>e.remove()); |
| 6 | preview/holo-panels-preview.html | 290 | let morphGen=0; | 12 | let morphGen=0; // 生长动画代际令牌：hideChild/换档/重渲染即作废在途 rAF 与落定回调（链审 q3-P1；fix5 补 renderChildFlat/rebuild 两入口）<NL>// 本体落位纯函数：插到首个子行命中多边形（.cchild）之前——svgPoly 追加会盖死 pointerenter/click。<NL>// 查询时机必须在 done() 时刻：morphChildPoly 调用瞬间子行尚未建（renderChildFlat 先删后建），fix4 在入口求值恒 null=死代码（复审 P0）。<NL>function placeBodyUnderRows(b){const first=flatsvg.querySelector(".cchild");if(first)flatsvg.insertBefore(b,first);}<NL>function morphChildPoly(rowQ,cq,ch){ // q3：面板从悬停行矩形「长」到子盘终形（240ms），落定后静置零痕迹<NL>  const gen=++morphGen,t0=performance.now(),D=240,p=svgPoly(rowQ,"url(#holo)",P().line,1.4,"cgone cmorph");<NL>  const done=()=>{if(gen!==morphGen)return;p.remove();<NL>    const b=svgPoly(chamferQuad(cq,chamferF()),"url(#holo)",P().line,1.4,"cgone");<NL>    placeBodyUnderRows(b); // done 时刻子行已在 DOM，此刻查询才有效<NL>    drawCorners(cq);headBand(cq,ch);};<NL>  (function fr(){if(gen!==morphGen){p.remove();return;}<NL>    const k=Math.min(1,(performance.now()-t0)/D),e=1-Math.pow(1-k,3);<NL>    p.setAttribute("points",lerpQuad(rowQ,cq,e).map(q=>q[0].toFixed(1)+","+q[1].toFixed(1)).join(" "));<NL>    if(k<1)requestAnimationFrame(fr);else setTimeout(done,120);})();} |

## expect_after

| 文件 | 包含子串 |
|---|---|
| preview/holo-panels-preview.html | function placeBodyUnderRows(b) |
| preview/holo-panels-preview.html | placeBodyUnderRows(b); // done 时刻子行已在 DOM |
| preview/holo-panels-preview.html | q3 落定 z 序 |
| preview/holo-panels-preview.html | morphGen++; // 重渲染/切现状轮盘统一入口 |

## 验证

（各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix5.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```