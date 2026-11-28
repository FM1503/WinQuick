# 执行书：radial-holo-panels-linkage-fix2（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | preview/holo-panels-preview.html | 295 | function drawBandCommon(a){ | 3 | function drawBandCommon(a){<NL>  bandsvg.innerHTML="";const pal=P(),cq=a.cq;<NL>  if(state.band==="q2"\|\|state.band==="q3")return; // q2 的关系在投影与层序、q3 在生长瞬间——静态本就不该有「线」<NL>  if(state.band==="q1"){ // 气泡尖角：顶点=行右缘中点，底边压进子盘左缘 3px（Bootstrap/Radix arrow 语义）<NL>    const tip=a.from,bx=a.tgt[0]+3;<NL>    bandEl("polygon",{points:[tip,[bx,a.tgt[1]-10],[bx,a.tgt[1]+10]].map(p=>p[0].toFixed(1)+","+p[1].toFixed(1)).join(" "),fill:pal.accent});return;}<NL>  if(state.band==="q4"){const q=[a.rowTop,a.rowBot,cq[3],cq[0]]; // 漏斗：行「展开成整块面板」，面表达（桑基语汇）<NL>    const g=bandEl("polygon",{points:q.map(p=>p[0].toFixed(1)+","+p[1].toFixed(1)).join(" "),<NL>      fill:pal.accent,"fill-opacity":state.art==="m4"?"0.85":"0.4"});<NL>    g.style.transformBox="fill-box";g.style.transformOrigin="0% 50%";<NL>    g.animate([{transform:"scaleX(0.02)"},{transform:"scaleX(1)"}],{duration:260,easing:"cubic-bezier(0.16,1,0.3,1)",fill:"forwards"});return;}<NL>  if(state.band==="q5"){ // 血缘色标：标题区左缘一枚与选中行同色的竖标（关系写在文字与颜色里）<NL>    const y1=cq[0][1]+5,y2=cq[0][1]+25;<NL>    bandEl("rect",{x:(cq[0][0]+3).toFixed(1),y:y1.toFixed(1),width:3,height:(y2-y1).toFixed(1),fill:pal.accent});return;}<NL>  if(state.band==="q6"){ // 卯榫凸舌：主盘行缘伸出 12px 收腰舌，指向贴住它的子盘（标签插接隐喻）<NL>    const t=a.rowTop,bb=a.rowBot;<NL>    bandEl("polygon",{points:[t,[t[0]+12,t[1]+3],[bb[0]+12,bb[1]-3],bb]<NL>      .map(p=>p[0].toFixed(1)+","+p[1].toFixed(1)).join(" "),fill:pal.accent,"fill-opacity":"0.9"});return;}<NL>} |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLWxpbmthZ2UtZml4MiIsInBhdGNoZXMiOlt7ImZpbGUiOiJwcmV2aWV3L2hvbG8tcGFuZWxzLXByZXZpZXcuaHRtbCIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjI5NSwiYW5jaG9yIjoiZnVuY3Rpb24gZHJhd0JhbmRDb21tb24oYSl7Iiwib2xkX2NvdW50IjozLCJuZXciOiJmdW5jdGlvbiBkcmF3QmFuZENvbW1vbihhKXtcbiAgYmFuZHN2Zy5pbm5lckhUTUw9XCJcIjtjb25zdCBwYWw9UCgpLGNxPWEuY3E7XG4gIGlmKHN0YXRlLmJhbmQ9PT1cInEyXCJ8fHN0YXRlLmJhbmQ9PT1cInEzXCIpcmV0dXJuOyAvLyBxMiDnmoTlhbPns7vlnKjmipXlvbHkuI7lsYLluo/jgIFxMyDlnKjnlJ/plb/nnqzpl7TigJTigJTpnZnmgIHmnKzlsLHkuI3or6XmnInjgIznur/jgI1cbiAgaWYoc3RhdGUuYmFuZD09PVwicTFcIil7IC8vIOawlOazoeWwluinku+8mumhtueCuT3ooYzlj7PnvJjkuK3ngrnvvIzlupXovrnljovov5vlrZDnm5jlt6bnvJggM3B477yIQm9vdHN0cmFwL1JhZGl4IGFycm93IOivreS5ie+8iVxuICAgIGNvbnN0IHRpcD1hLmZyb20sYng9YS50Z3RbMF0rMztcbiAgICBiYW5kRWwoXCJwb2x5Z29uXCIse3BvaW50czpbdGlwLFtieCxhLnRndFsxXS0xMF0sW2J4LGEudGd0WzFdKzEwXV0ubWFwKHA9PnBbMF0udG9GaXhlZCgxKStcIixcIitwWzFdLnRvRml4ZWQoMSkpLmpvaW4oXCIgXCIpLGZpbGw6cGFsLmFjY2VudH0pO3JldHVybjt9XG4gIGlmKHN0YXRlLmJhbmQ9PT1cInE0XCIpe2NvbnN0IHE9W2Eucm93VG9wLGEucm93Qm90LGNxWzNdLGNxWzBdXTsgLy8g5ryP5paX77ya6KGM44CM5bGV5byA5oiQ5pW05Z2X6Z2i5p2/44CN77yM6Z2i6KGo6L6+77yI5qGR5Z+66K+t5rGH77yJXG4gICAgY29uc3QgZz1iYW5kRWwoXCJwb2x5Z29uXCIse3BvaW50czpxLm1hcChwPT5wWzBdLnRvRml4ZWQoMSkrXCIsXCIrcFsxXS50b0ZpeGVkKDEpKS5qb2luKFwiIFwiKSxcbiAgICAgIGZpbGw6cGFsLmFjY2VudCxcImZpbGwtb3BhY2l0eVwiOnN0YXRlLmFydD09PVwibTRcIj9cIjAuODVcIjpcIjAuNFwifSk7XG4gICAgZy5zdHlsZS50cmFuc2Zvcm1Cb3g9XCJmaWxsLWJveFwiO2cuc3R5bGUudHJhbnNmb3JtT3JpZ2luPVwiMCUgNTAlXCI7XG4gICAgZy5hbmltYXRlKFt7dHJhbnNmb3JtOlwic2NhbGVYKDAuMDIpXCJ9LHt0cmFuc2Zvcm06XCJzY2FsZVgoMSlcIn1dLHtkdXJhdGlvbjoyNjAsZWFzaW5nOlwiY3ViaWMtYmV6aWVyKDAuMTYsMSwwLjMsMSlcIixmaWxsOlwiZm9yd2FyZHNcIn0pO3JldHVybjt9XG4gIGlmKHN0YXRlLmJhbmQ9PT1cInE1XCIpeyAvLyDooYDnvJjoibLmoIfvvJrmoIfpopjljLrlt6bnvJjkuIDmnprkuI7pgInkuK3ooYzlkIzoibLnmoTnq5bmoIfvvIjlhbPns7vlhpnlnKjmloflrZfkuI7popzoibLph4zvvIlcbiAgICBjb25zdCB5MT1jcVswXVsxXSs1LHkyPWNxWzBdWzFdKzI1O1xuICAgIGJhbmRFbChcInJlY3RcIix7eDooY3FbMF1bMF0rMykudG9GaXhlZCgxKSx5OnkxLnRvRml4ZWQoMSksd2lkdGg6MyxoZWlnaHQ6KHkyLXkxKS50b0ZpeGVkKDEpLGZpbGw6cGFsLmFjY2VudH0pO3JldHVybjt9XG4gIGlmKHN0YXRlLmJhbmQ9PT1cInE2XCIpeyAvLyDlja/mpqvlh7joiIzvvJrkuLvnm5jooYznvJjkvLjlh7ogMTJweCDmlLbohbDoiIzvvIzmjIflkJHotLTkvY/lroPnmoTlrZDnm5jvvIjmoIfnrb7mj5LmjqXpmpDllrvvvIlcbiAgICBjb25zdCB0PWEucm93VG9wLGJiPWEucm93Qm90O1xuICAgIGJhbmRFbChcInBvbHlnb25cIix7cG9pbnRzOlt0LFt0WzBdKzEyLHRbMV0rM10sW2JiWzBdKzEyLGJiWzFdLTNdLGJiXVxuICAgICAgLm1hcChwPT5wWzBdLnRvRml4ZWQoMSkrXCIsXCIrcFsxXS50b0ZpeGVkKDEpKS5qb2luKFwiIFwiKSxmaWxsOnBhbC5hY2NlbnQsXCJmaWxsLW9wYWNpdHlcIjpcIjAuOVwifSk7cmV0dXJuO31cbn0ifV0sImV4cGVjdCI6W3siZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwiY29udGFpbnMiOiJzdGF0ZS5iYW5kPT09XCJxNlwiIn0seyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJjb250YWlucyI6IuihgOe8mOiJsuaghyJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwiY29udGFpbnMiOiLlja/mpqvlh7joiIwifV19").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix2.md | python - && （各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix2.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-linkage-fix2.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix2.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-linkage-fix2"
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
