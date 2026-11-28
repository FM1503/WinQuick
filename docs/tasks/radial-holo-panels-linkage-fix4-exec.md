# 执行书：radial-holo-panels-linkage-fix4（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | preview/holo-panels-preview.html | 732 | const keep=state.band | 3 | <NL>   const keep=state.band,e0=window.__errors.length,res=[];<NL>   ["q1","q4","q5","q6"].forEach(sb=>{try{state.band=sb;drawBandPath(mq0,mH2,1,cq0);res.push([sb,bandsvg.childNodes.length]);} |
| 2 | preview/holo-panels-preview.html | 653 | function drawOldWheel(){ | 3 | <NL>function drawOldWheel(){<NL>  flatsvg.innerHTML="";flatrows.innerHTML="";cssstack.innerHTML="";bandsvg.innerHTML=""; // 修 P2-3：切现状轮盘也要清光路残留 |
| 3 | preview/holo-panels-preview.html | 586 | if(state.render==="css"){cssstack | 4 | <NL>  if(state.render==="css"){cssstack.querySelectorAll(".childp,.crow").forEach(e=>e.remove());bandsvg.innerHTML="";}<NL>  else{flatsvg.querySelectorAll(".cgone").forEach(e=>e.remove());flatrows.querySelectorAll(".cgoe").forEach(e=>e.remove());bandsvg.innerHTML="";morphGen++;} // 修 P2-3 清 bandsvg；修 q3-P1：收起即废在途生长动画 |
| 4 | preview/holo-panels-preview.html | 289 | function morphChildPoly | 6 | <NL>let morphGen=0; // 生长动画代际令牌：hideChild/换档/重渲染即作废在途 rAF 与落定回调（链审 q3-P1 鬼影本体）<NL>function morphChildPoly(rowQ,cq,ch){ // q3：面板从悬停行矩形「长」到子盘终形（240ms），落定后静置零痕迹<NL>  const gen=++morphGen,t0=performance.now(),D=240,p=svgPoly(rowQ,"url(#holo)",P().line,1.4,"cgone cmorph");<NL>  const done=()=>{if(gen!==morphGen)return;p.remove();<NL>    const b=svgPoly(chamferQuad(cq,chamferF()),"url(#holo)",P().line,1.4,"cgone");<NL>    if(first)flatsvg.insertBefore(b,first); // 本体必须插回子行命中层之前，svgPoly 追加会盖死 pointerenter/click（链审 q3-P1）<NL>    drawCorners(cq);headBand(cq,ch);};<NL>  const first=flatsvg.querySelector(".cchild");<NL>  (function fr(){if(gen!==morphGen){p.remove();return;}<NL>    const k=Math.min(1,(performance.now()-t0)/D),e=1-Math.pow(1-k,3);<NL>    p.setAttribute("points",lerpQuad(rowQ,cq,e).map(q=>q[0].toFixed(1)+","+q[1].toFixed(1)).join(" "));<NL>    if(k<1)requestAnimationFrame(fr);else setTimeout(done,120);})();} |
| 5 | preview/_verify.mjs | 77 | const failed = | 1 | const failed = /✗\|❌/.test(r.check) \|\| /出错\|失败\|不达标/.test(r.check) \|\| /没有 selfcheck 元素/.test(r.check) \|\| !(r.check\|\|"").trim(); // 修 P1-2+链审 P2：判红词表补 ❌/不达标/缺 selfcheck 哨兵——页死与页缺自检容器都不得判绿 |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLWxpbmthZ2UtZml4NCIsInBhdGNoZXMiOlt7ImZpbGUiOiJwcmV2aWV3L2hvbG8tcGFuZWxzLXByZXZpZXcuaHRtbCIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjczMiwiYW5jaG9yIjoiY29uc3Qga2VlcD1zdGF0ZS5iYW5kIiwib2xkX2NvdW50IjozLCJuZXciOiJcbiAgIGNvbnN0IGtlZXA9c3RhdGUuYmFuZCxlMD13aW5kb3cuX19lcnJvcnMubGVuZ3RoLHJlcz1bXTtcbiAgIFtcInExXCIsXCJxNFwiLFwicTVcIixcInE2XCJdLmZvckVhY2goc2I9Pnt0cnl7c3RhdGUuYmFuZD1zYjtkcmF3QmFuZFBhdGgobXEwLG1IMiwxLGNxMCk7cmVzLnB1c2goW3NiLGJhbmRzdmcuY2hpbGROb2Rlcy5sZW5ndGhdKTt9In0seyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjo2NTMsImFuY2hvciI6ImZ1bmN0aW9uIGRyYXdPbGRXaGVlbCgpeyIsIm9sZF9jb3VudCI6MywibmV3IjoiXG5mdW5jdGlvbiBkcmF3T2xkV2hlZWwoKXtcbiAgZmxhdHN2Zy5pbm5lckhUTUw9XCJcIjtmbGF0cm93cy5pbm5lckhUTUw9XCJcIjtjc3NzdGFjay5pbm5lckhUTUw9XCJcIjtiYW5kc3ZnLmlubmVySFRNTD1cIlwiOyAvLyDkv64gUDItM++8muWIh+eOsOeKtui9ruebmOS5n+imgea4heWFiei3r+aui+eVmSJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6NTg2LCJhbmNob3IiOiJpZihzdGF0ZS5yZW5kZXI9PT1cImNzc1wiKXtjc3NzdGFjayIsIm9sZF9jb3VudCI6NCwibmV3IjoiXG4gIGlmKHN0YXRlLnJlbmRlcj09PVwiY3NzXCIpe2Nzc3N0YWNrLnF1ZXJ5U2VsZWN0b3JBbGwoXCIuY2hpbGRwLC5jcm93XCIpLmZvckVhY2goZT0+ZS5yZW1vdmUoKSk7YmFuZHN2Zy5pbm5lckhUTUw9XCJcIjt9XG4gIGVsc2V7ZmxhdHN2Zy5xdWVyeVNlbGVjdG9yQWxsKFwiLmNnb25lXCIpLmZvckVhY2goZT0+ZS5yZW1vdmUoKSk7ZmxhdHJvd3MucXVlcnlTZWxlY3RvckFsbChcIi5jZ29lXCIpLmZvckVhY2goZT0+ZS5yZW1vdmUoKSk7YmFuZHN2Zy5pbm5lckhUTUw9XCJcIjttb3JwaEdlbisrO30gLy8g5L+uIFAyLTMg5riFIGJhbmRzdmfvvJvkv64gcTMtUDHvvJrmlLbotbfljbPlup/lnKjpgJTnlJ/plb/liqjnlLsifSx7ImZpbGUiOiJwcmV2aWV3L2hvbG8tcGFuZWxzLXByZXZpZXcuaHRtbCIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjI4OSwiYW5jaG9yIjoiZnVuY3Rpb24gbW9ycGhDaGlsZFBvbHkiLCJvbGRfY291bnQiOjYsIm5ldyI6IlxubGV0IG1vcnBoR2VuPTA7IC8vIOeUn+mVv+WKqOeUu+S7o+mZheS7pOeJjO+8mmhpZGVDaGlsZC/mjaLmoaMv6YeN5riy5p+T5Y2z5L2c5bqf5Zyo6YCUIHJBRiDkuI7okL3lrprlm57osIPvvIjpk77lrqEgcTMtUDEg6ay85b2x5pys5L2T77yJXG5mdW5jdGlvbiBtb3JwaENoaWxkUG9seShyb3dRLGNxLGNoKXsgLy8gcTPvvJrpnaLmnb/ku47mgqzlgZzooYznn6nlvaLjgIzplb/jgI3liLDlrZDnm5jnu4jlvaLvvIgyNDBtc++8ie+8jOiQveWumuWQjumdmee9rumbtueXlei/uVxuICBjb25zdCBnZW49Kyttb3JwaEdlbix0MD1wZXJmb3JtYW5jZS5ub3coKSxEPTI0MCxwPXN2Z1BvbHkocm93USxcInVybCgjaG9sbylcIixQKCkubGluZSwxLjQsXCJjZ29uZSBjbW9ycGhcIik7XG4gIGNvbnN0IGRvbmU9KCk9PntpZihnZW4hPT1tb3JwaEdlbilyZXR1cm47cC5yZW1vdmUoKTtcbiAgICBjb25zdCBiPXN2Z1BvbHkoY2hhbWZlclF1YWQoY3EsY2hhbWZlckYoKSksXCJ1cmwoI2hvbG8pXCIsUCgpLmxpbmUsMS40LFwiY2dvbmVcIik7XG4gICAgaWYoZmlyc3QpZmxhdHN2Zy5pbnNlcnRCZWZvcmUoYixmaXJzdCk7IC8vIOacrOS9k+W/hemhu+aPkuWbnuWtkOihjOWRveS4reWxguS5i+WJje+8jHN2Z1BvbHkg6L+95Yqg5Lya55uW5q27IHBvaW50ZXJlbnRlci9jbGlja++8iOmTvuWuoSBxMy1QMe+8iVxuICAgIGRyYXdDb3JuZXJzKGNxKTtoZWFkQmFuZChjcSxjaCk7fTtcbiAgY29uc3QgZmlyc3Q9ZmxhdHN2Zy5xdWVyeVNlbGVjdG9yKFwiLmNjaGlsZFwiKTtcbiAgKGZ1bmN0aW9uIGZyKCl7aWYoZ2VuIT09bW9ycGhHZW4pe3AucmVtb3ZlKCk7cmV0dXJuO31cbiAgICBjb25zdCBrPU1hdGgubWluKDEsKHBlcmZvcm1hbmNlLm5vdygpLXQwKS9EKSxlPTEtTWF0aC5wb3coMS1rLDMpO1xuICAgIHAuc2V0QXR0cmlidXRlKFwicG9pbnRzXCIsbGVycFF1YWQocm93USxjcSxlKS5tYXAocT0+cVswXS50b0ZpeGVkKDEpK1wiLFwiK3FbMV0udG9GaXhlZCgxKSkuam9pbihcIiBcIikpO1xuICAgIGlmKGs8MSlyZXF1ZXN0QW5pbWF0aW9uRnJhbWUoZnIpO2Vsc2Ugc2V0VGltZW91dChkb25lLDEyMCk7fSkoKTt9In0seyJmaWxlIjoicHJldmlldy9fdmVyaWZ5Lm1qcyIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjc3LCJhbmNob3IiOiJjb25zdCBmYWlsZWQgPSIsIm9sZF9jb3VudCI6MSwibmV3IjoiY29uc3QgZmFpbGVkID0gL+Kcl3zinYwvLnRlc3Qoci5jaGVjaykgfHwgL+WHuumUmXzlpLHotKV85LiN6L6+5qCHLy50ZXN0KHIuY2hlY2spIHx8IC/msqHmnIkgc2VsZmNoZWNrIOWFg+e0oC8udGVzdChyLmNoZWNrKSB8fCAhKHIuY2hlY2t8fFwiXCIpLnRyaW0oKTsgLy8g5L+uIFAxLTIr6ZO+5a6hIFAy77ya5Yik57qi6K+N6KGo6KGlIOKdjC/kuI3ovr7moIcv57y6IHNlbGZjaGVjayDlk6jlhbXigJTigJTpobXmrbvkuI7pobXnvLroh6rmo4Dlrrnlmajpg73kuI3lvpfliKTnu78ifV0sImV4cGVjdCI6W3siZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwiY29udGFpbnMiOiJjb25zdCBnZW49Kyttb3JwaEdlbiJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwiY29udGFpbnMiOiJmbGF0c3ZnLmluc2VydEJlZm9yZShiLGZpcnN0KSJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwiY29udGFpbnMiOiJtb3JwaEdlbisrO30ifSx7ImZpbGUiOiJwcmV2aWV3L192ZXJpZnkubWpzIiwiY29udGFpbnMiOiLmsqHmnIkgc2VsZmNoZWNrIOWFg+e0oCJ9XX0=").decode("utf-8"))
SLUG = DATA["slug"]; PATCHES = DATA["patches"]; EXPECT = DATA["expect"]
RB = os.path.join("docs", "changes", SLUG + ".rollback.json")

def fail(file, msg, lines, hit):
    ctx = "\n".join("%4d %s" % (i + 1, l) for i, l in enumerate(lines) if abs(i - hit) <= 3)
    sys.stderr.buffer.write(("[compile-change] FAIL %s: %s\n%s\n" % (file, msg, ctx)).encode("utf-8"))
    sys.exit(1)

# 执行前快照：编辑文件存原始字节，新文件存"已存在"或"created"标记
snap = {}; created = []
for p in PATCHES:
    f = p["file"]
    if p["newfile"]:
        if os.path.exists(f): snap[f] = base64.b64encode(open(f, "rb").read()).decode()
        else: created.append(f)
        continue
    if not os.path.exists(f): fail(f, "文件不存在", [], 0)
    if f not in snap: snap[f] = base64.b64encode(open(f, "rb").read()).decode()
os.makedirs(os.path.dirname(RB), exist_ok=True)
json.dump({"snapshot": snap, "created": created}, open(RB, "w"))

# 逐条应用
for p in PATCHES:
    f = p["file"]
    if p["newfile"]:
        d = os.path.dirname(f)
        if d: os.makedirs(d, exist_ok=True)
        open(f, "wb").write(p["new"].encode("utf-8"))
        continue
    raw = open(f, "rb").read(); text = raw.decode("utf-8")
    # 终修 P2-2：弃用 splitlines(True)（其把 \f \v \x1c-\x1e \x85 \u2028 \u2029 也当行界，
    # 致行号漂移）；改用 re.split 捕获 (\r\n|\r|\n) 重组，仅按这三种分隔符分行且保留原行尾。
    _segs = re.split("(\\r\\n|\\r|\\n)", text)
    ke = []
    for _j in range(0, len(_segs) - 1, 2): ke.append(_segs[_j] + _segs[_j + 1])
    if len(_segs) % 2 == 1 and _segs[-1] != "": ke.append(_segs[-1])  # 末行无行尾（P2-3）
    def _strip(l):
        if l.endswith("\r\n"): return l[:-2]
        if l.endswith("\n") or l.endswith("\r"): return l[:-1]
        return l
    lines = [_strip(l) for l in ke]
    idx = p["lineno"] - 1; oc = p["old_count"]; anchor = p["anchor"]
    if idx < 0 or idx >= len(ke): fail(f, "行号越界 %d" % p["lineno"], lines, max(idx, 0))
    if anchor and anchor not in lines[idx]: fail(f, "锚点不匹配: 期望该行含 %r" % anchor, lines, idx)
    end = idx + oc
    if oc > 0 and end > len(ke): fail(f, "旧行数越界: 行 %d 起 %d 行超出文件" % (p["lineno"], oc), lines, idx)
    _f = ke[idx]
    eol = "\r\n" if _f.endswith("\r\n") else ("\n" if _f.endswith("\n") else ("\r" if _f.endswith("\r") else "\n"))
    if p["new"] == "":
        repl = []  # P1-2：空新内容=删除区间（del lines[idx:end]）
    else:
        repl = [c + eol for c in p["new"].replace("\r\n", "\n").replace("\r", "\n").split("\n")]
        # 终修 P2-3：替换区间含文件末行且原末行无 EOL → 新内容末行同样不补尾 EOL（保持无尾换行）
        if repl and end == len(ke) and not (ke[-1].endswith("\n") or ke[-1].endswith("\r")):
            repl[-1] = _strip(repl[-1])
    ke[idx:end] = repl  # 未触碰行保持原始字节行尾
    open(f, "wb").write("".join(ke).encode("utf-8"))

# expect_after 后置断言
for e in EXPECT:
    f = e["file"]
    if not os.path.exists(f): fail(f, "expect_after 文件不存在", [], 0)
    d = open(f, "rb").read().decode("utf-8")
    if e["contains"] not in d:
        fail(f, "expect_after 缺少子串 %r" % e["contains"], d.replace("\r\n", "\n").split("\n"), 0)

print("[compile-change] OK: %d patches applied" % len(PATCHES))
```

## 执行命令

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix4.md | python - && （各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix4.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-linkage-fix4.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix4.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-linkage-fix4"
RB = os.path.join("docs", "changes", SLUG + ".rollback.json")
if not os.path.exists(RB):
    sys.stderr.buffer.write(("[compile-change] 回滚失败：缺少 %s\n" % RB).encode("utf-8")); sys.exit(1)
data = json.load(open(RB))
for f, b64 in data.get("snapshot", {}).items():
    d = os.path.dirname(f)
    if d: os.makedirs(d, exist_ok=True)
    open(f, "wb").write(base64.b64decode(b64))
for f in data.get("created", []):
    if os.path.exists(f): os.remove(f)
print("[compile-change] rollback ok: %d restored, %d removed" % (len(data.get("snapshot", {})), len(data.get("created", []))))
```
