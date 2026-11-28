# 执行书：radial-holo-panels-linkage-fix1（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | preview/holo-panels-preview.html | 724 | const el=document.getElementById | 1 |  |
| 2 | preview/holo-panels-preview.html | 714 | try{["q1","q4","q5","q6"] | 2 | <NL>   ["q1","q4","q5","q6"].forEach(sb=>{try{state.band=sb;drawBandPath(mq0,mH2,1,cq0);res.push([sb,bandsvg.childNodes.length]);}<NL>     catch(err){res.push([sb,0]);window.__errors.push(sb+" 渲染抛错: "+err.message);}});<NL>   state.band=keep;bandsvg.innerHTML=""; |
| 3 | preview/holo-panels-preview.html | 636 | cssstack.innerHTML=""; | 1 | <NL>  flatsvg.innerHTML="";flatrows.innerHTML="";cssstack.innerHTML="";bandsvg.innerHTML=""; // 修 P2-3：切现状轮盘也要清光路残留 |
| 4 | preview/holo-panels-preview.html | 571 | .cgoe").forEach(e=>e.remove());} | 1 | <NL>  else{flatsvg.querySelectorAll(".cgone").forEach(e=>e.remove());flatrows.querySelectorAll(".cgoe").forEach(e=>e.remove());bandsvg.innerHTML=""; // 修 P2-3：flat 链收起子盘时清 bandsvg |
| 5 | preview/_verify.mjs | 77 | const failed = /✗/ | 1 | const failed = /✗\|❌/.test(r.check) \|\| /出错\|失败\|不达标/.test(r.check) \|\| !(r.check\|\|"").trim(); // 修 P1-2：本页断言行用 ❌/「共 N 行不达标」；自检文本为空=页内脚本没跑起来，同样判红（此前空文本假绿被 linkage 事故实锤） |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLWxpbmthZ2UtZml4MSIsInBhdGNoZXMiOlt7ImZpbGUiOiJwcmV2aWV3L2hvbG8tcGFuZWxzLXByZXZpZXcuaHRtbCIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjcyNCwiYW5jaG9yIjoiY29uc3QgZWw9ZG9jdW1lbnQuZ2V0RWxlbWVudEJ5SWQiLCJvbGRfY291bnQiOjEsIm5ldyI6IiJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6NzE0LCJhbmNob3IiOiJ0cnl7W1wicTFcIixcInE0XCIsXCJxNVwiLFwicTZcIl0iLCJvbGRfY291bnQiOjIsIm5ldyI6IlxuICAgW1wicTFcIixcInE0XCIsXCJxNVwiLFwicTZcIl0uZm9yRWFjaChzYj0+e3RyeXtzdGF0ZS5iYW5kPXNiO2RyYXdCYW5kUGF0aChtcTAsbUgyLDEsY3EwKTtyZXMucHVzaChbc2IsYmFuZHN2Zy5jaGlsZE5vZGVzLmxlbmd0aF0pO31cbiAgICAgY2F0Y2goZXJyKXtyZXMucHVzaChbc2IsMF0pO3dpbmRvdy5fX2Vycm9ycy5wdXNoKHNiK1wiIOa4suafk+aKm+mUmTogXCIrZXJyLm1lc3NhZ2UpO319KTtcbiAgIHN0YXRlLmJhbmQ9a2VlcDtiYW5kc3ZnLmlubmVySFRNTD1cIlwiOyJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6NjM2LCJhbmNob3IiOiJjc3NzdGFjay5pbm5lckhUTUw9XCJcIjsiLCJvbGRfY291bnQiOjEsIm5ldyI6IlxuICBmbGF0c3ZnLmlubmVySFRNTD1cIlwiO2ZsYXRyb3dzLmlubmVySFRNTD1cIlwiO2Nzc3N0YWNrLmlubmVySFRNTD1cIlwiO2JhbmRzdmcuaW5uZXJIVE1MPVwiXCI7IC8vIOS/riBQMi0z77ya5YiH546w54q26L2u55uY5Lmf6KaB5riF5YWJ6Lev5q6L55WZIn0seyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjo1NzEsImFuY2hvciI6Ii5jZ29lXCIpLmZvckVhY2goZT0+ZS5yZW1vdmUoKSk7fSIsIm9sZF9jb3VudCI6MSwibmV3IjoiXG4gIGVsc2V7ZmxhdHN2Zy5xdWVyeVNlbGVjdG9yQWxsKFwiLmNnb25lXCIpLmZvckVhY2goZT0+ZS5yZW1vdmUoKSk7ZmxhdHJvd3MucXVlcnlTZWxlY3RvckFsbChcIi5jZ29lXCIpLmZvckVhY2goZT0+ZS5yZW1vdmUoKSk7YmFuZHN2Zy5pbm5lckhUTUw9XCJcIjsgLy8g5L+uIFAyLTPvvJpmbGF0IOmTvuaUtui1t+WtkOebmOaXtua4hSBiYW5kc3ZnIn0seyJmaWxlIjoicHJldmlldy9fdmVyaWZ5Lm1qcyIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjc3LCJhbmNob3IiOiJjb25zdCBmYWlsZWQgPSAv4pyXLyIsIm9sZF9jb3VudCI6MSwibmV3IjoiY29uc3QgZmFpbGVkID0gL+Kcl3zinYwvLnRlc3Qoci5jaGVjaykgfHwgL+WHuumUmXzlpLHotKV85LiN6L6+5qCHLy50ZXN0KHIuY2hlY2spIHx8ICEoci5jaGVja3x8XCJcIikudHJpbSgpOyAvLyDkv64gUDEtMu+8muacrOmhteaWreiogOihjOeUqCDinYwv44CM5YWxIE4g6KGM5LiN6L6+5qCH44CN77yb6Ieq5qOA5paH5pys5Li656m6PemhteWGheiEmuacrOayoei3kei1t+adpe+8jOWQjOagt+WIpOe6ou+8iOatpOWJjeepuuaWh+acrOWBh+e7v+iiqyBsaW5rYWdlIOS6i+aVheWunumUpO+8iSJ9XSwiZXhwZWN0IjpbeyJmaWxlIjoicHJldmlldy9ob2xvLXBhbmVscy1wcmV2aWV3Lmh0bWwiLCJjb250YWlucyI6Iua4suafk+aKm+mUmSJ9LHsiZmlsZSI6InByZXZpZXcvaG9sby1wYW5lbHMtcHJldmlldy5odG1sIiwiY29udGFpbnMiOiLkv64gUDItMyJ9LHsiZmlsZSI6InByZXZpZXcvX3ZlcmlmeS5tanMiLCJjb250YWlucyI6IuS4jei+vuaghyJ9XX0=").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix1.md | python - && （各步显式 timeout ≤120s；在 D:/Work/WinQuick 根目录执行；仅这两条，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-linkage-fix1.md | python - && node preview/_verify.mjs file:///D:/Work/WinQuick/preview/holo-panels-preview.html
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-linkage-fix1.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-linkage-fix1.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-linkage-fix1"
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
