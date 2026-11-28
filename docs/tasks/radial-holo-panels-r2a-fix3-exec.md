# 执行书：radial-holo-panels-r2a-fix3（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 52 | var mo = plan.Main.Outline | 3 | <NL>        // sR=900/(900+160·sin14°)=0.9587636 → TR.Y=148.5154、t=81/316、Δy=302.9693 → 行心≈226.1755（独立手算）<NL>        Assert.Equal(226.175, c.CenterY, 0.01); // r2a-fix3 独立钉值替换同式交叉=自洽循环（reviewer P2） |
| 2 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 47 | 行心 y=主盘右缘 | 1 | <NL>        // 行心 y=主盘右缘 TR..BR 按 (HEAD+(i+0.5)RH)/mH——r2a-fix3 改独立手算钉值验证（见下方 CenterY 断言） |
| 3 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | 29 | band[1].Y > q[0].Y | 1 | <NL>        // 倾角反号真防线（r2a-fix3/reviewer P1）：tilt>0 左缘近→同 t 左缘 y 小于右缘；MainTiltDeg 反号此线必红<NL>        Assert.True(band[1].Y > band[0].Y); |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLXIyYS1maXgzIiwicGF0Y2hlcyI6W3siZmlsZSI6InRlc3RzL1dpblF1aWNrLkNvcmUuVGVzdHMvUGFuZWxTdGFja0xheW91dFRlc3RzLmNzIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6NTIsImFuY2hvciI6InZhciBtbyA9IHBsYW4uTWFpbi5PdXRsaW5lIiwib2xkX2NvdW50IjozLCJuZXciOiJcbiAgICAgICAgLy8gc1I9OTAwLyg5MDArMTYwwrdzaW4xNMKwKT0wLjk1ODc2MzYg4oaSIFRSLlk9MTQ4LjUxNTTjgIF0PTgxLzMxNuOAgc6UeT0zMDIuOTY5MyDihpIg6KGM5b+D4omIMjI2LjE3NTXvvIjni6znq4vmiYvnrpfvvIlcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDIyNi4xNzUsIGMuQ2VudGVyWSwgMC4wMSk7IC8vIHIyYS1maXgzIOeLrOeri+mSieWAvOabv+aNouWQjOW8j+S6pOWPiT3oh6rmtL3lvqrnjq/vvIhyZXZpZXdlciBQMu+8iSJ9LHsiZmlsZSI6InRlc3RzL1dpblF1aWNrLkNvcmUuVGVzdHMvUGFuZWxTdGFja0xheW91dFRlc3RzLmNzIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6NDcsImFuY2hvciI6IuihjOW/gyB5PeS4u+ebmOWPs+e8mCIsIm9sZF9jb3VudCI6MSwibmV3IjoiXG4gICAgICAgIC8vIOihjOW/gyB5PeS4u+ebmOWPs+e8mCBUUi4uQlIg5oyJIChIRUFEKyhpKzAuNSlSSCkvbUjigJTigJRyMmEtZml4MyDmlLnni6znq4vmiYvnrpfpkonlgLzpqozor4HvvIjop4HkuIvmlrkgQ2VudGVyWSDmlq3oqIDvvIkifSx7ImZpbGUiOiJ0ZXN0cy9XaW5RdWljay5Db3JlLlRlc3RzL1BhbmVsU3RhY2tMYXlvdXRUZXN0cy5jcyIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjI5LCJhbmNob3IiOiJiYW5kWzFdLlkgPiBxWzBdLlkiLCJvbGRfY291bnQiOjEsIm5ldyI6IlxuICAgICAgICAvLyDlgL7op5Llj43lj7fnnJ/pmLLnur/vvIhyMmEtZml4My9yZXZpZXdlciBQMe+8ie+8mnRpbHQ+MCDlt6bnvJjov5HihpLlkIwgdCDlt6bnvJggeSDlsI/kuo7lj7PnvJjvvJtNYWluVGlsdERlZyDlj43lj7fmraTnur/lv4XnuqJcbiAgICAgICAgQXNzZXJ0LlRydWUoYmFuZFsxXS5ZID4gYmFuZFswXS5ZKTsifV0sImV4cGVjdCI6W3siZmlsZSI6InRlc3RzL1dpblF1aWNrLkNvcmUuVGVzdHMvUGFuZWxTdGFja0xheW91dFRlc3RzLmNzIiwiY29udGFpbnMiOiJBc3NlcnQuVHJ1ZShiYW5kWzFdLlkgPiBiYW5kWzBdLlkpOyJ9LHsiZmlsZSI6InRlc3RzL1dpblF1aWNrLkNvcmUuVGVzdHMvUGFuZWxTdGFja0xheW91dFRlc3RzLmNzIiwiY29udGFpbnMiOiJBc3NlcnQuRXF1YWwoMjI2LjE3NSwgYy5DZW50ZXJZLCAwLjAxKTsifSx7ImZpbGUiOiJ0ZXN0cy9XaW5RdWljay5Db3JlLlRlc3RzL1BhbmVsU3RhY2tMYXlvdXRUZXN0cy5jcyIsImNvbnRhaW5zIjoi5YC+6KeS5Y+N5Y+355yf6Ziy57q/In1dfQ==").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r2a-fix3.md | python - && （timeout ≤120000ms；仅这两条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix3.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-r2a-fix3.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r2a-fix3.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-r2a-fix3"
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
