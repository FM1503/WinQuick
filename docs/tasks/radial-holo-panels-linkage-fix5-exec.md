# 执行书：radial-holo-panels-linkage-fix5（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | preview/holo-panels-preview.html | 749 | 关联标示渲染无脚本错误 | 1 | <NL>   const pck=svgPoly([[60,60],[120,60],[120,90],[60,90]],"rgba(0,0,0,0)","rgba(0,0,0,0)",0,"cgone cchild tmpchk");<NL>   const bck=svgPoly([[20,20],[40,20],[40,40],[20,40]],"rgba(0,0,0,0)","rgba(0,0,0,0)",0,"cgone tmpchk");<NL>   placeBodyUnderRows(bck);<NL>   const zin=[...flatsvg.children].indexOf(bck)<[...flatsvg.children].indexOf(pck);<NL>   flatsvg.querySelectorAll(".tmpchk").forEach(e=>e.remove());<NL>   T("q3 落定 z 序：本体插到首个子行命中层之前",zin,"");<NL>   T("关联标示渲染无脚本错误",window.__errors.length===e0,window.__errors.slice(e0).join(" / "));} |
| 2 | preview/holo-panels-preview.html | 737 | const cq0=panelQuad(MAIN_X | 2 | const cq0=panelQuad(MAIN_X+MW/2+cwx/2+childGap(),300,cwx,chx,55,-state.tiltC); |
| 3 | preview/holo-panels-preview.html | 678 | function rebuild(){ | 2 | function rebuild(){<NL>  morphGen++; // 重渲染/切现状轮盘统一入口作废在途生长动画（fix5-P1）<NL>  cur.lvl=0;cur.row=0;cur.childRow=0;cur.main=-1;armIdx=null; |
| 4 | preview/holo-panels-preview.html | 592 | function hideChild(){ | 2 | function hideChild(){armIdx=null;cur.main=-1; |
| 5 | preview/holo-panels-preview.html | 534 | function renderChildFlat(){ | 2 | function renderChildFlat(){<NL>  morphGen++; // flat 重渲染即作废在途 q3 动画（fix5-P1：换档到非 q3 经此路径）<NL>  flatsvg.querySelectorAll(".cgone").forEach(e=>e.remove()); |
| 6 | preview/holo-panels-preview.html | 290 | let morphGen=0; | 12 | let morphGen=0; // 生长动画代际令牌：hideChild/换档/重渲染即作废在途 rAF 与落定回调（链审 q3-P1；fix5 补 renderChildFlat/rebuild 两入口）<NL>// 本体落位纯函数：插到首个子行命中多边形（.cchild）之前——svgPoly 追加会盖死 pointerenter/click。<NL>// 查询时机必须在 done() 时刻：morphChildPoly 调用瞬间子行尚未建（renderChildFlat 先删后建），fix4 在入口求值恒 null=死代码（复审 P0）。<NL>function placeBodyUnderRows(b){const first=flatsvg.querySelector(".cchild");if(first)flatsvg.insertBefore(b,first);}<NL>function morphChildPoly(rowQ,cq,ch){ // q3：面板从悬停行矩形「长」到子盘终形（240ms），落定后静置零痕迹<NL>  const gen=++morphGen,t0=performance.now(),D=240,p=svgPoly(rowQ,"url(#holo)",P().line,1.4,"cgone cmorph");<NL>  const done=()=>{if(gen!==morphGen)return;p.remove();<NL>    const b=svgPoly(chamferQuad(cq,chamferF()),"url(#holo)",P().line,1.4,"cgone");<NL>    placeBodyUnderRows(b); // done 时刻子行已在 DOM，此刻查询才有效<NL>    drawCorners(cq);headBand(cq,ch);};<NL>  (function fr(){if(gen!==morphGen){p.remove();return;}<NL>    const k=Math.min(1,(performance.now()-t0)/D),e=1-Math.pow(1-k,3);<NL>    p.setAttribute("points",lerpQuad(rowQ,cq,e).map(q=>q[0].toFixed(1)+","+q[1].toFixed(1)).join(" "));<NL>    if(k<1)requestAnimationFrame(fr);else setTimeout(done,120);})();} |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLWxpbmthZ2UtZml4NSIsInBhdGNoZXMiOlt7ImZpbGUiOiJwcmV2aWV3L2hvbG8tcGFuZWxzLXByZXZpZXcuaHRtbCIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjc0OSwiYW5jaG9yIjoi5YWz6IGU5qCH56S65riy5p+T5peg6ISa5pys6ZSZ6K+vIiwib2xkX2NvdW50IjoxLCJuZXciOiJcbiAgIGNvbnN0IHBjaz1zdmdQb2x5KFtbNjAsNjBdLFsxMjAsNjBdLFsxMjAsOTBdLFs2MCw5MF1dLFwicmdiYSgwLDAsMCwwKVwiLFwicmdiYSgwLDAsMCwwKVwiLDAsXCJjZ29uZSBjY2hpbGQgdG1wY2hrXCIpO1xuICAgY29uc3QgYmNrPXN2Z1BvbHkoW1syMCwyMF0sWzQwLDIwXSxbNDAsNDBdLFsyMCw0MF1dLFwicmdiYSgwLDAsMCwwKVwiLFwicmdiYSgwLDAsMCwwKVwiLDAsXCJjZ29uZSB0bXBjaGtcIik7XG4gICBwbGFjZUJvZHlVbmRlclJvd3MoYmNrKTtcbiAgIGNvbnN0IHppbj1bLi4uZmxhdHN2Zy5jaGlsZHJlbl0uaW5kZXhPZihiY2spPFsuLi5mbGF0c3ZnLmNoaWxkcmVuXS5pbmRleE9mKHBjayk7XG4gICBmbGF0c3ZnLnF1ZXJ5U2VsZWN0b3JBbGwoXCIudG1wY2hrXCIpLmZvckVhY2goZT0+ZS5yZW1vdmUoKSk7XG4gICBUKFwicTMg6JC95a6aIHog5bqP77ya5pys5L2T5o+S5Yiw6aaW5Liq5a2Q6KGM5ZG95Lit5bGC5LmL5YmNXCIsemluLFwiXCIpO1xuICAgVChcIuWFs+iBlOagh+ekuua4suafk+aXoOiEmuacrOmUmeivr1wiLHdpbmRvdy5fX2Vycm9ycy5sZW5ndGg9PT1lMCx3aW5kb3cuX19lcnJvcnMuc2xpY2UoZTApLmpvaW4oXCIgLyBcIikpO30ifSx7ImZpbGUiOiJwcmV2aWV3L2hvbG8tcGFuZWxzLXByZXZpZXcuaHRtbCIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjczNywiYW5jaG9yIjoiY29uc3QgY3EwPXBhbmVsUXVhZChNQUlOX1giLCJvbGRfY291bnQiOjIsIm5ldyI6ImNvbnN0IGNxMD1wYW5lbFF1YWQoTUFJTl9YK01XLzIrY3d4LzIrY2hpbGRHYXAoKSwzMDAsY3d4LGNoeCw1NSwtc3RhdGUudGlsdEMpOyJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6Njc4LCJhbmNob3IiOiJmdW5jdGlvbiByZWJ1aWxkKCl7Iiwib2xkX2NvdW50IjoyLCJuZXciOiJmdW5jdGlvbiByZWJ1aWxkKCl7XG4gIG1vcnBoR2VuKys7IC8vIOmHjea4suafky/liIfnjrDnirbova7nm5jnu5/kuIDlhaXlj6PkvZzlup/lnKjpgJTnlJ/plb/liqjnlLvvvIhmaXg1LVAx77yJXG4gIGN1ci5sdmw9MDtjdXIucm93PTA7Y3VyLmNoaWxkUm93PTA7Y3VyLm1haW49LTE7YXJtSWR4PW51bGw7In0seyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjo1OTIsImFuY2hvciI6ImZ1bmN0aW9uIGhpZGVDaGlsZCgpeyIsIm9sZF9jb3VudCI6MiwibmV3IjoiZnVuY3Rpb24gaGlkZUNoaWxkKCl7YXJtSWR4PW51bGw7Y3VyLm1haW49LTE7In0seyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjo1MzQsImFuY2hvciI6ImZ1bmN0aW9uIHJlbmRlckNoaWxkRmxhdCgpeyIsIm9sZF9jb3VudCI6MiwibmV3IjoiZnVuY3Rpb24gcmVuZGVyQ2hpbGRGbGF0KCl7XG4gIG1vcnBoR2VuKys7IC8vIGZsYXQg6YeN5riy5p+T5Y2z5L2c5bqf5Zyo6YCUIHEzIOWKqOeUu++8iGZpeDUtUDHvvJrmjaLmoaPliLDpnZ4gcTMg57uP5q2k6Lev5b6E77yJXG4gIGZsYXRzdmcucXVlcnlTZWxlY3RvckFsbChcIi5jZ29uZVwiKS5mb3JFYWNoKGU9PmUucmVtb3ZlKCkpOyJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6MjkwLCJhbmNob3IiOiJsZXQgbW9ycGhHZW49MDsiLCJvbGRfY291bnQiOjEyLCJuZXciOiJsZXQgbW9ycGhHZW49MDsgLy8g55Sf6ZW/5Yqo55S75Luj6ZmF5Luk54mM77yaaGlkZUNoaWxkL+aNouahoy/ph43muLLmn5PljbPkvZzlup/lnKjpgJQgckFGIOS4juiQveWumuWbnuiwg++8iOmTvuWuoSBxMy1QMe+8m2ZpeDUg6KGlIHJlbmRlckNoaWxkRmxhdC9yZWJ1aWxkIOS4pOWFpeWPo++8iVxuLy8g5pys5L2T6JC95L2N57qv5Ye95pWw77ya5o+S5Yiw6aaW5Liq5a2Q6KGM5ZG95Lit5aSa6L655b2i77yILmNjaGlsZO+8ieS5i+WJjeKAlOKAlHN2Z1BvbHkg6L+95Yqg5Lya55uW5q27IHBvaW50ZXJlbnRlci9jbGlja+OAglxuLy8g5p+l6K+i5pe25py65b+F6aG75ZyoIGRvbmUoKSDml7bliLvvvJptb3JwaENoaWxkUG9seSDosIPnlKjnnqzpl7TlrZDooYzlsJrmnKrlu7rvvIhyZW5kZXJDaGlsZEZsYXQg5YWI5Yig5ZCO5bu677yJ77yMZml4NCDlnKjlhaXlj6PmsYLlgLzmgZIgbnVsbD3mrbvku6PnoIHvvIjlpI3lrqEgUDDvvInjgIJcbmZ1bmN0aW9uIHBsYWNlQm9keVVuZGVyUm93cyhiKXtjb25zdCBmaXJzdD1mbGF0c3ZnLnF1ZXJ5U2VsZWN0b3IoXCIuY2NoaWxkXCIpO2lmKGZpcnN0KWZsYXRzdmcuaW5zZXJ0QmVmb3JlKGIsZmlyc3QpO31cbmZ1bmN0aW9uIG1vcnBoQ2hpbGRQb2x5KHJvd1EsY3EsY2gpeyAvLyBxM++8mumdouadv+S7juaCrOWBnOihjOefqeW9ouOAjOmVv+OAjeWIsOWtkOebmOe7iOW9ou+8iDI0MG1z77yJ77yM6JC95a6a5ZCO6Z2Z572u6Zu255eV6L+5XG4gIGNvbnN0IGdlbj0rK21vcnBoR2VuLHQwPXBlcmZvcm1hbmNlLm5vdygpLEQ9MjQwLHA9c3ZnUG9seShyb3dRLFwidXJsKCNob2xvKVwiLFAoKS5saW5lLDEuNCxcImNnb25lIGNtb3JwaFwiKTtcbiAgY29uc3QgZG9uZT0oKT0+e2lmKGdlbiE9PW1vcnBoR2VuKXJldHVybjtwLnJlbW92ZSgpO1xuICAgIGNvbnN0IGI9c3ZnUG9seShjaGFtZmVyUXVhZChjcSxjaGFtZmVyRigpKSxcInVybCgjaG9sbylcIixQKCkubGluZSwxLjQsXCJjZ29uZVwiKTtcbiAgICBwbGFjZUJvZHlVbmRlclJvd3MoYik7IC8vIGRvbmUg5pe25Yi75a2Q6KGM5bey5ZyoIERPTe+8jOatpOWIu+afpeivouaJjeacieaViFxuICAgIGRyYXdDb3JuZXJzKGNxKTtoZWFkQmFuZChjcSxjaCk7fTtcbiAgKGZ1bmN0aW9uIGZyKCl7aWYoZ2VuIT09bW9ycGhHZW4pe3AucmVtb3ZlKCk7cmV0dXJuO31cbiAgICBjb25zdCBrPU1hdGgubWluKDEsKHBlcmZvcm1hbmNlLm5vdygpLXQwKS9EKSxlPTEtTWF0aC5wb3coMS1rLDMpO1xuICAgIHAuc2V0QXR0cmlidXRlKFwicG9pbnRzXCIsbGVycFF1YWQocm93USxjcSxlKS5tYXAocT0+cVswXS50b0ZpeGVkKDEpK1wiLFwiK3FbMV0udG9GaXhlZCgxKSkuam9pbihcIiBcIikpO1xuICAgIGlmKGs8MSlyZXF1ZXN0QW5pbWF0aW9uRnJhbWUoZnIpO2Vsc2Ugc2V0VGltZW91dChkb25lLDEyMCk7fSkoKTt9In1dLCJleHBlY3QiOlt7ImZpbGUiOiJwcmV2aWV3L2hvbG8tcGFuZWxzLXByZXZpZXcuaHRtbCIsImNvbnRhaW5zIjoiZnVuY3Rpb24gcGxhY2VCb2R5VW5kZXJSb3dzKGIpIn0seyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJjb250YWlucyI6InBsYWNlQm9keVVuZGVyUm93cyhiKTsgLy8gZG9uZSDml7bliLvlrZDooYzlt7LlnKggRE9NIn0seyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJjb250YWlucyI6InEzIOiQveWumiB6IOW6jyJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwiY29udGFpbnMiOiJtb3JwaEdlbisrOyAvLyDph43muLLmn5Mv5YiH546w54q26L2u55uY57uf5LiA5YWl5Y+jIn1dfQ==").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix5.md | python - && （各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix5.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-linkage-fix5.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix5.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-linkage-fix5"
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
