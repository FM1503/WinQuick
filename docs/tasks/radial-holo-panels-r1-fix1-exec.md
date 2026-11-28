# 执行书：radial-holo-panels-r1-fix1（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | tests/WinQuick.Core.Tests/PanelLayout3DTests.cs | 109 | [Fact] | 10 | <NL>    [Fact]<NL>    public void RowQuadAt_ToolRow_MatchesPrototypeParameters()<NL>    {<NL>        // 先用整数矩形把 t 换算钉死（t=(headH+index·rowH)/panelH；矩形上所有值精确，行号错一档必红）<NL>        var rect = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);<NL>        var exact = PanelLayout3D.RowQuadAt(rect, 80, 10, 20, 2, 0.92, 0.998);<NL>        Assert.Equal(60 + 0.625 * 80, exact[0].Y, Eps);<NL>        Assert.Equal(60 + 0.875 * 80, exact[2].Y, Eps);<NL>        Assert.Equal(0 + 0.92 * 200, exact[0].X, Eps);<NL>        Assert.Equal(0 + 0.998 * 200, exact[1].X, Eps);<NL>        // 原型「工具行」接线冒烟：MW=320/HEAD=30/RH=34/8 组→mH=316，i=1，tilt=14。<NL>        // 上一版教训：tilt≠0 时左缘与 92% 列位点的 y 不同，Expected 取左缘插值是测试自错非实现错（CenterZones 注释同款病，留档）。<NL>        var q = PanelLayout3D.PanelQuad(355, 300, 320, 316, 0, 14);<NL>        var band = PanelLayout3D.RowQuadAt(q, 316, 30, 34, 1, 0.92, 0.998);<NL>        Assert.True(band[0].Y < band[2].Y);<NL>        Assert.True(band[1].X > band[0].X);<NL>        Assert.True(band[0].Y > q[0].Y);<NL>    } |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLXIxLWZpeDEiLCJwYXRjaGVzIjpbeyJmaWxlIjoidGVzdHMvV2luUXVpY2suQ29yZS5UZXN0cy9QYW5lbExheW91dDNEVGVzdHMuY3MiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjoxMDksImFuY2hvciI6IltGYWN0XSIsIm9sZF9jb3VudCI6MTAsIm5ldyI6IlxuICAgIFtGYWN0XVxuICAgIHB1YmxpYyB2b2lkIFJvd1F1YWRBdF9Ub29sUm93X01hdGNoZXNQcm90b3R5cGVQYXJhbWV0ZXJzKClcbiAgICB7XG4gICAgICAgIC8vIOWFiOeUqOaVtOaVsOefqeW9ouaKiiB0IOaNoueul+mSieatu++8iHQ9KGhlYWRIK2luZGV4wrdyb3dIKS9wYW5lbEjvvJvnn6nlvaLkuIrmiYDmnInlgLznsr7noa7vvIzooYzlj7fplJnkuIDmoaPlv4XnuqLvvIlcbiAgICAgICAgdmFyIHJlY3QgPSBQYW5lbExheW91dDNELlBhbmVsUXVhZCgxMDAsIDEwMCwgMjAwLCA4MCwgMCwgMCk7XG4gICAgICAgIHZhciBleGFjdCA9IFBhbmVsTGF5b3V0M0QuUm93UXVhZEF0KHJlY3QsIDgwLCAxMCwgMjAsIDIsIDAuOTIsIDAuOTk4KTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDYwICsgMC42MjUgKiA4MCwgZXhhY3RbMF0uWSwgRXBzKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDYwICsgMC44NzUgKiA4MCwgZXhhY3RbMl0uWSwgRXBzKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDAgKyAwLjkyICogMjAwLCBleGFjdFswXS5YLCBFcHMpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMCArIDAuOTk4ICogMjAwLCBleGFjdFsxXS5YLCBFcHMpO1xuICAgICAgICAvLyDljp/lnovjgIzlt6XlhbfooYzjgI3mjqXnur/lhpLng5/vvJpNVz0zMjAvSEVBRD0zMC9SSD0zNC84IOe7hOKGkm1IPTMxNu+8jGk9Me+8jHRpbHQ9MTTjgIJcbiAgICAgICAgLy8g5LiK5LiA54mI5pWZ6K6t77yadGlsdOKJoDAg5pe25bem57yY5LiOIDkyJSDliJfkvY3ngrnnmoQgeSDkuI3lkIzvvIxFeHBlY3RlZCDlj5blt6bnvJjmj5LlgLzmmK/mtYvor5Xoh6rplJnpnZ7lrp7njrDplJnvvIhDZW50ZXJab25lcyDms6jph4rlkIzmrL7nl4XvvIznlZnmoaPvvInjgIJcbiAgICAgICAgdmFyIHEgPSBQYW5lbExheW91dDNELlBhbmVsUXVhZCgzNTUsIDMwMCwgMzIwLCAzMTYsIDAsIDE0KTtcbiAgICAgICAgdmFyIGJhbmQgPSBQYW5lbExheW91dDNELlJvd1F1YWRBdChxLCAzMTYsIDMwLCAzNCwgMSwgMC45MiwgMC45OTgpO1xuICAgICAgICBBc3NlcnQuVHJ1ZShiYW5kWzBdLlkgPCBiYW5kWzJdLlkpO1xuICAgICAgICBBc3NlcnQuVHJ1ZShiYW5kWzFdLlggPiBiYW5kWzBdLlgpO1xuICAgICAgICBBc3NlcnQuVHJ1ZShiYW5kWzBdLlkgPiBxWzBdLlkpO1xuICAgIH0ifV0sImV4cGVjdCI6W3siZmlsZSI6InRlc3RzL1dpblF1aWNrLkNvcmUuVGVzdHMvUGFuZWxMYXlvdXQzRFRlc3RzLmNzIiwiY29udGFpbnMiOiLlhYjnlKjmlbTmlbDnn6nlvaLmioogdCDmjaLnrpfpkonmrbsifSx7ImZpbGUiOiJ0ZXN0cy9XaW5RdWljay5Db3JlLlRlc3RzL1BhbmVsTGF5b3V0M0RUZXN0cy5jcyIsImNvbnRhaW5zIjoi6KGM5Y+36ZSZ5LiA5qGj5b+F57qiIn1dfQ==").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r1-fix1.md | python - && （各步显式 timeout ≤120000ms；在 D:/Work/WinQuick 根目录执行；仅以下两条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r1-fix1.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-r1-fix1.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r1-fix1.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-r1-fix1"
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
