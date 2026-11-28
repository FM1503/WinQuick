# 执行书：radial-holo-panels-r4c（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | src/WinQuick.App/Radial/RadialWindow.cs | 939 | } | 1 | <NL>        // c1e 审查 P2#1 采纳（r4c）：按下旗标随 Park/切形态一并复位——按住期间失焦收不到 MouseUp，<NL>        // 残留 true 会让下一轮「抬起无按下」被放行，可能误触 dismiss。<NL>        _holoDown = false;<NL>        _holoPressed = null;<NL>    } |
| 2 | src/WinQuick.App/Radial/RadialWindow.cs | 973 | if (!AnimationsEnabled()) | 1 | <NL>        if (_holo is { } hz) { hz.PrepareEntrance(); return; } // r4c：面板堆入场通道自走（轮盘 _scale/_rotate 不在 holo 树上）<NL>        if (!AnimationsEnabled()) |
| 3 | src/WinQuick.App/Radial/RadialWindow.cs | 1003 | var motion = _tokens.Motion; | 1 | <NL>        if (_holo is { } he) { he.PlayEntrance(); return; } // r4c：轮盘通道的 SetHover(-1) 与入场计划都在面板堆之外<NL>        var motion = _tokens.Motion; |
| 4 | src/WinQuick.App/Radial/RadialWindow.cs | 1056 | var motion = _tokens.Motion; | 1 | <NL>        if (_holo is { } hx) { hx.PlayExit(); return; } // r4c：收散由盘级 scaleY/opacity 承担<NL>        var motion = _tokens.Motion; |
| 5 | src/WinQuick.App/Radial/RadialWindow.cs | 1083 | _scale.BeginAnimation(ScaleTransform.ScaleXProperty, null); | 1 | <NL>        if (_holo is { } hr) hr.ResetAnimationState(); // r4c：面板堆通道一并复位；轮盘三行对孤儿视图是幂等空转，保持不动<NL>        _scale.BeginAnimation(ScaleTransform.ScaleXProperty, null); |
| 6 | src/WinQuick.App/Radial/RadialWindow.cs | 1093 |  | 1 | <NL>    /// <summary>本轮退场实际时长（r4c）：面板堆取 HoloExitMs、轮盘取全局 ExitDurationMs——<NL>    /// OverlayController 的 _exitTimer 用它，收散不再被轮盘 167ms 截断。</summary><NL>    internal int CurrentExitMs => _holo is { } hq ? hq.ExitMs : _tokens.Motion.ExitDurationMs;<NL> |
| 7 | src/WinQuick.App/Hosting/OverlayController.cs | 910 |  | 2 | <NL>        var exitMs = _radial.CurrentExitMs; // r4c：退场计时随形态（面板堆收散 280 / 轮盘 167），写死轮盘值会截断收散 |
| 8 | src/WinQuick.Core/Design/DesignTokens.cs | 502 |  | 1 | <NL>    /// <summary>浮现起始不透明度（原型 panel.animate opacity 起始 .4；六帧表首帧取它）。</summary><NL>    public double HoloEnterOpacityFrom { get; init; } = 0.4;<NL> |
| 9 | design/tokens.json | 128 | "holoEnterMs": 440, | 2 | <NL>    "holoEnterMs": 440,<NL>    "holoEnterScaleYFrom": 0.02,<NL>    "holoEnterOpacityFrom": 0.4, |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLXI0YyIsInBhdGNoZXMiOlt7ImZpbGUiOiJzcmMvV2luUXVpY2suQXBwL1JhZGlhbC9SYWRpYWxXaW5kb3cuY3MiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjo5MzksImFuY2hvciI6In0iLCJvbGRfY291bnQiOjEsIm5ldyI6IlxuICAgICAgICAvLyBjMWUg5a6h5p+lIFAyIzEg6YeH57qz77yIcjRj77yJ77ya5oyJ5LiL5peX5qCH6ZqPIFBhcmsv5YiH5b2i5oCB5LiA5bm25aSN5L2N4oCU4oCU5oyJ5L2P5pyf6Ze05aSx54Sm5pS25LiN5YiwIE1vdXNlVXDvvIxcbiAgICAgICAgLy8g5q6L55WZIHRydWUg5Lya6K6p5LiL5LiA6L2u44CM5oqs6LW35peg5oyJ5LiL44CN6KKr5pS+6KGM77yM5Y+v6IO96K+v6KemIGRpc21pc3PjgIJcbiAgICAgICAgX2hvbG9Eb3duID0gZmFsc2U7XG4gICAgICAgIF9ob2xvUHJlc3NlZCA9IG51bGw7XG4gICAgfSJ9LHsiZmlsZSI6InNyYy9XaW5RdWljay5BcHAvUmFkaWFsL1JhZGlhbFdpbmRvdy5jcyIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjk3MywiYW5jaG9yIjoiaWYgKCFBbmltYXRpb25zRW5hYmxlZCgpKSIsIm9sZF9jb3VudCI6MSwibmV3IjoiXG4gICAgICAgIGlmIChfaG9sbyBpcyB7IH0gaHopIHsgaHouUHJlcGFyZUVudHJhbmNlKCk7IHJldHVybjsgfSAvLyByNGPvvJrpnaLmnb/loIblhaXlnLrpgJrpgZPoh6rotbDvvIjova7nm5ggX3NjYWxlL19yb3RhdGUg5LiN5ZyoIGhvbG8g5qCR5LiK77yJXG4gICAgICAgIGlmICghQW5pbWF0aW9uc0VuYWJsZWQoKSkifSx7ImZpbGUiOiJzcmMvV2luUXVpY2suQXBwL1JhZGlhbC9SYWRpYWxXaW5kb3cuY3MiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjoxMDAzLCJhbmNob3IiOiJ2YXIgbW90aW9uID0gX3Rva2Vucy5Nb3Rpb247Iiwib2xkX2NvdW50IjoxLCJuZXciOiJcbiAgICAgICAgaWYgKF9ob2xvIGlzIHsgfSBoZSkgeyBoZS5QbGF5RW50cmFuY2UoKTsgcmV0dXJuOyB9IC8vIHI0Y++8mui9ruebmOmAmumBk+eahCBTZXRIb3ZlcigtMSkg5LiO5YWl5Zy66K6h5YiS6YO95Zyo6Z2i5p2/5aCG5LmL5aSWXG4gICAgICAgIHZhciBtb3Rpb24gPSBfdG9rZW5zLk1vdGlvbjsifSx7ImZpbGUiOiJzcmMvV2luUXVpY2suQXBwL1JhZGlhbC9SYWRpYWxXaW5kb3cuY3MiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjoxMDU2LCJhbmNob3IiOiJ2YXIgbW90aW9uID0gX3Rva2Vucy5Nb3Rpb247Iiwib2xkX2NvdW50IjoxLCJuZXciOiJcbiAgICAgICAgaWYgKF9ob2xvIGlzIHsgfSBoeCkgeyBoeC5QbGF5RXhpdCgpOyByZXR1cm47IH0gLy8gcjRj77ya5pS25pWj55Sx55uY57qnIHNjYWxlWS9vcGFjaXR5IOaJv+aLhVxuICAgICAgICB2YXIgbW90aW9uID0gX3Rva2Vucy5Nb3Rpb247In0seyJmaWxlIjoic3JjL1dpblF1aWNrLkFwcC9SYWRpYWwvUmFkaWFsV2luZG93LmNzIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6MTA4MywiYW5jaG9yIjoiX3NjYWxlLkJlZ2luQW5pbWF0aW9uKFNjYWxlVHJhbnNmb3JtLlNjYWxlWFByb3BlcnR5LCBudWxsKTsiLCJvbGRfY291bnQiOjEsIm5ldyI6IlxuICAgICAgICBpZiAoX2hvbG8gaXMgeyB9IGhyKSBoci5SZXNldEFuaW1hdGlvblN0YXRlKCk7IC8vIHI0Y++8mumdouadv+WghumAmumBk+S4gOW5tuWkjeS9je+8m+i9ruebmOS4ieihjOWvueWtpOWEv+inhuWbvuaYr+W5guetieepuui9rO+8jOS/neaMgeS4jeWKqFxuICAgICAgICBfc2NhbGUuQmVnaW5BbmltYXRpb24oU2NhbGVUcmFuc2Zvcm0uU2NhbGVYUHJvcGVydHksIG51bGwpOyJ9LHsiZmlsZSI6InNyYy9XaW5RdWljay5BcHAvUmFkaWFsL1JhZGlhbFdpbmRvdy5jcyIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjEwOTMsImFuY2hvciI6IiIsIm9sZF9jb3VudCI6MSwibmV3IjoiXG4gICAgLy8vIDxzdW1tYXJ5PuacrOi9rumAgOWcuuWunumZheaXtumVv++8iHI0Y++8ie+8mumdouadv+WghuWPliBIb2xvRXhpdE1z44CB6L2u55uY5Y+W5YWo5bGAIEV4aXREdXJhdGlvbk1z4oCU4oCUXG4gICAgLy8vIE92ZXJsYXlDb250cm9sbGVyIOeahCBfZXhpdFRpbWVyIOeUqOWug++8jOaUtuaVo+S4jeWGjeiiq+i9ruebmCAxNjdtcyDmiKrmlq3jgII8L3N1bW1hcnk+XG4gICAgaW50ZXJuYWwgaW50IEN1cnJlbnRFeGl0TXMgPT4gX2hvbG8gaXMgeyB9IGhxID8gaHEuRXhpdE1zIDogX3Rva2Vucy5Nb3Rpb24uRXhpdER1cmF0aW9uTXM7XG4ifSx7ImZpbGUiOiJzcmMvV2luUXVpY2suQXBwL0hvc3RpbmcvT3ZlcmxheUNvbnRyb2xsZXIuY3MiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjo5MTAsImFuY2hvciI6IiIsIm9sZF9jb3VudCI6MiwibmV3IjoiXG4gICAgICAgIHZhciBleGl0TXMgPSBfcmFkaWFsLkN1cnJlbnRFeGl0TXM7IC8vIHI0Y++8mumAgOWcuuiuoeaXtumaj+W9ouaAge+8iOmdouadv+WghuaUtuaVoyAyODAgLyDova7nm5ggMTY377yJ77yM5YaZ5q276L2u55uY5YC85Lya5oiq5pat5pS25pWjIn0seyJmaWxlIjoic3JjL1dpblF1aWNrLkNvcmUvRGVzaWduL0Rlc2lnblRva2Vucy5jcyIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjUwMiwiYW5jaG9yIjoiIiwib2xkX2NvdW50IjoxLCJuZXciOiJcbiAgICAvLy8gPHN1bW1hcnk+5rWu546w6LW35aeL5LiN6YCP5piO5bqm77yI5Y6f5Z6LIHBhbmVsLmFuaW1hdGUgb3BhY2l0eSDotbflp4sgLjTvvJvlha3luKfooajpppbluKflj5blroPvvInjgII8L3N1bW1hcnk+XG4gICAgcHVibGljIGRvdWJsZSBIb2xvRW50ZXJPcGFjaXR5RnJvbSB7IGdldDsgaW5pdDsgfSA9IDAuNDtcbiJ9LHsiZmlsZSI6ImRlc2lnbi90b2tlbnMuanNvbiIsIm5ld2ZpbGUiOmZhbHNlLCJsaW5lbm8iOjEyOCwiYW5jaG9yIjoiXCJob2xvRW50ZXJNc1wiOiA0NDAsIiwib2xkX2NvdW50IjoyLCJuZXciOiJcbiAgICBcImhvbG9FbnRlck1zXCI6IDQ0MCxcbiAgICBcImhvbG9FbnRlclNjYWxlWUZyb21cIjogMC4wMixcbiAgICBcImhvbG9FbnRlck9wYWNpdHlGcm9tXCI6IDAuNCwifV0sImV4cGVjdCI6W3siZmlsZSI6InNyYy9XaW5RdWljay5BcHAvUmFkaWFsL0hvbG9QYW5lbFZpZXcuY3MiLCJjb250YWlucyI6InByaXZhdGUgdm9pZCBTdGFydE1vcnBoKFBhbmVsU3BlYyBzcGVjLCBzdHJpbmcgdGl0bGUpIn0seyJmaWxlIjoic3JjL1dpblF1aWNrLkFwcC9SYWRpYWwvSG9sb1BhbmVsVmlldy5jcyIsImNvbnRhaW5zIjoiTW90aW9uU3BsaW5lcy5Gcm9tVG8oc3QuU2NhbGVZLCAxLjAsIGR1ciwgX21vdGlvbi5Ib2xvRW50ZXJFYXNpbmcpIn0seyJmaWxlIjoic3JjL1dpblF1aWNrLkFwcC9SYWRpYWwvUmFkaWFsV2luZG93LmNzIiwiY29udGFpbnMiOiJpbnRlcm5hbCBpbnQgQ3VycmVudEV4aXRNcyJ9LHsiZmlsZSI6InNyYy9XaW5RdWljay5BcHAvUmFkaWFsL1JhZGlhbFdpbmRvdy5jcyIsImNvbnRhaW5zIjoiX2hvbG9Eb3duID0gZmFsc2U7In0seyJmaWxlIjoic3JjL1dpblF1aWNrLkFwcC9Ib3N0aW5nL092ZXJsYXlDb250cm9sbGVyLmNzIiwiY29udGFpbnMiOiJ2YXIgZXhpdE1zID0gX3JhZGlhbC5DdXJyZW50RXhpdE1zOyJ9LHsiZmlsZSI6InNyYy9XaW5RdWljay5Db3JlL0Rlc2lnbi9EZXNpZ25Ub2tlbnMuY3MiLCJjb250YWlucyI6IkhvbG9FbnRlck9wYWNpdHlGcm9tIn0seyJmaWxlIjoiZGVzaWduL3Rva2Vucy5qc29uIiwiY29udGFpbnMiOiJob2xvRW50ZXJPcGFjaXR5RnJvbSJ9XX0=").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r4c.md | python - && （timeout ≤120000ms；仅以下串联，表外禁跑；补丁应用与编译验证分两次执行——r4c 执行记录。）

```bash
dotnet build src/WinQuick.App/WinQuick.App.csproj -c Release --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo && grep -cF "hz.PrepareEntrance()" src/WinQuick.App/Radial/RadialWindow.cs && grep -cF "hr.ResetAnimationState()" src/WinQuick.App/Radial/RadialWindow.cs && grep -cF "_radial.CurrentExitMs" src/WinQuick.App/Hosting/OverlayController.cs && grep -cF "HoloEnterOpacityFrom" src/WinQuick.Core/Design/DesignTokens.cs && grep -cF "holoEnterOpacityFrom" design/tokens.json && python -I -c "import json;json.load(open(r'design/tokens.json',encoding='utf-8'));print('tokens-json-ok')"
```
（预期：0 error；13 绿；五条 grep 各 =1；tokens-json-ok。）
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-r4c.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r4c.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-r4c"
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
