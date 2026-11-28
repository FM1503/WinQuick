---
slug: radial-holo-panels-linkage-fix2
tier: M
status: approved
date: 2026-11-24
changed-files: preview/holo-panels-preview.html
review: quick
---

# 变更单（M）：linkage fix2——重建被裸竖线截断的 drawBandCommon（规格 docs/specs/radial-holo-panels.md，approved）

## 根因
linkage 变更表序号 8 新内容单元格写了未转义 ASCII 竖线（==="q2"||state.band==="q3"），splitPipeRow 把竖线当列分隔：该单元格内容被截断到竖线前，其后（q1/q4/q5/q6 分支与闭合）整体丢失且无告警——工具级教训：变更表新内容里所有 ASCII 竖线必须转义为 \|。

- 改什么：preview/holo-panels-preview.html 第 295..297 行（残缺分发器三行）替换为完整 drawBandCommon。
- 为什么：恢复 linkage 本应落地的六档分发；fix1 的清理/防假绿行均在位不动。
- 影响面：仅 q 系连接渲染；语法恢复正常后 selfCheck 应全绿。
- 回滚方式：编译自动快照 docs/changes/radial-holo-panels-linkage-fix2.rollback.json；一键还原同 compile 管道加 --rollback。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
|---|---|---|---|---|---|
| 1 | preview/holo-panels-preview.html | 295 | function drawBandCommon(a){ | 3 | function drawBandCommon(a){<NL>  bandsvg.innerHTML="";const pal=P(),cq=a.cq;<NL>  if(state.band==="q2"\|\|state.band==="q3")return; // q2 的关系在投影与层序、q3 在生长瞬间——静态本就不该有「线」<NL>  if(state.band==="q1"){ // 气泡尖角：顶点=行右缘中点，底边压进子盘左缘 3px（Bootstrap/Radix arrow 语义）<NL>    const tip=a.from,bx=a.tgt[0]+3;<NL>    bandEl("polygon",{points:[tip,[bx,a.tgt[1]-10],[bx,a.tgt[1]+10]].map(p=>p[0].toFixed(1)+","+p[1].toFixed(1)).join(" "),fill:pal.accent});return;}<NL>  if(state.band==="q4"){const q=[a.rowTop,a.rowBot,cq[3],cq[0]]; // 漏斗：行「展开成整块面板」，面表达（桑基语汇）<NL>    const g=bandEl("polygon",{points:q.map(p=>p[0].toFixed(1)+","+p[1].toFixed(1)).join(" "),<NL>      fill:pal.accent,"fill-opacity":state.art==="m4"?"0.85":"0.4"});<NL>    g.style.transformBox="fill-box";g.style.transformOrigin="0% 50%";<NL>    g.animate([{transform:"scaleX(0.02)"},{transform:"scaleX(1)"}],{duration:260,easing:"cubic-bezier(0.16,1,0.3,1)",fill:"forwards"});return;}<NL>  if(state.band==="q5"){ // 血缘色标：标题区左缘一枚与选中行同色的竖标（关系写在文字与颜色里）<NL>    const y1=cq[0][1]+5,y2=cq[0][1]+25;<NL>    bandEl("rect",{x:(cq[0][0]+3).toFixed(1),y:y1.toFixed(1),width:3,height:(y2-y1).toFixed(1),fill:pal.accent});return;}<NL>  if(state.band==="q6"){ // 卯榫凸舌：主盘行缘伸出 12px 收腰舌，指向贴住它的子盘（标签插接隐喻）<NL>    const t=a.rowTop,bb=a.rowBot;<NL>    bandEl("polygon",{points:[t,[t[0]+12,t[1]+3],[bb[0]+12,bb[1]-3],bb]<NL>      .map(p=>p[0].toFixed(1)+","+p[1].toFixed(1)).join(" "),fill:pal.accent,"fill-opacity":"0.9"});return;}<NL>} |

## expect_after

| 文件 | 包含子串 |
|---|---|
| preview/holo-panels-preview.html | state.band==="q6" |
| preview/holo-panels-preview.html | 血缘色标 |
| preview/holo-panels-preview.html | 卯榫凸舌 |

## 验证

（各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix2.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```