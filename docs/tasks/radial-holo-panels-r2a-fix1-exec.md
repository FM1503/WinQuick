# 执行书：radial-holo-panels-r2a-fix1（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | - | - | - | <NEWFILE>using WinQuick.Core.Radial;<NL><NL>namespace WinQuick.Core.Tests;<NL><NL>/// <summary><NL>/// 整盘计划与命中解析的回归锁：数值逐项钉死原型 buildFlat/renderChildFlat 的布局段。<NL>/// 分工：PanelLayout3DTests 锁单面板公式，本类锁「三面板怎么摆 + 点谁中谁」——<NL>/// R2b/R2c 渲染与分流只允许消费本层结果，观感对不上时先用这些数值定位谁漂了。<NL>/// </summary><NL>public class PanelStackLayoutTests<NL>{<NL>    private const double Eps = 1e-6;<NL><NL>    [Fact]<NL>    public void MainPanel_PrototypeGeometry()<NL>    {<NL>        // 原型：MW=320、RH=34、8 组 → mH=316；顶缘 142；主盘行 1 顶边 y=142+30+34<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, mainCount: 8);<NL>        Assert.Equal(316, plan.Main.Height, Eps);<NL>        Assert.Equal(8, plan.Main.Rows);<NL>        var r1 = plan.MainRowQuad(1);<NL>        Assert.Equal(142 + 30 + 34, r1[0].Y, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void QuickPanel_PrototypeEdgeGap23()<NL>    {<NL>        // 原型：快捷盘右缘=177、主盘左缘=195 → 缘隙 23<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, quickCount: 4);<NL>        Assert.NotNull(plan.Quick);<NL>        Assert.Equal(177, plan.Quick!.CenterX + PanelStackPlanBuilder.NarrowWidth / 2, Eps);<NL>        Assert.Equal(4, plan.Quick.Count);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildToolPanel_SizePositionRow1()<NL>    {<NL>        // 原型「工具」13 项→双列 7 行 ch=30+7*30+14=254；x=355+160+40+150=705；i=1 行心 223 不夹<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var c = plan.Child!;<NL>        Assert.Equal(254, c.Height, Eps);<NL>        Assert.Equal(705, c.CenterX, Eps);<NL>        Assert.Equal(223, c.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildPanel_ClampsInSmallerArea()<NL>    {<NL>        // 产品可用高可能小于原型 600：areaH=400 时 i=7（行心 427）夹到 400-127-10=263<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 400, 8, 4, (13, 7));<NL>        Assert.Equal(263, plan.Child!.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void TwoColumnChild_IndexMapping()<NL>    {<NL>        // 双列列序=floor(i/rows)（原型逐式）：i=8 在 i=1 同 row 的右侧、同高<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var a = plan.ChildRowQuad(1);<NL>        var b = plan.ChildRowQuad(8);<NL>        Assert.True(b[0].X > a[0].X + 10);<NL>        Assert.Equal(a[0].Y, b[0].Y, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_LayerOrderChildWinsOnOverlap()<NL>    {<NL>        // 人工重叠面：层序反了必红（原型默认不重叠，小窗口分流后可能重叠——命中必须与渲染同序）<NL>        var main = new PanelSpec(0, 0, 400, 4, 50, 0, 0, false);<NL>        var child = new PanelSpec(0, 0, 400, 2, 50, 0, 0, false);<NL>        var plan = new PanelStackPlan(main, null, child);<NL>        var hit = PanelStackHit.Resolve(0, 0, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Child, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_MainRowInsideAndHeadBandNull()<NL>    {<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var mr = plan.MainRowQuad(0);<NL>        var cx = (mr[0].X + mr[2].X) / 2;<NL>        var cy = (mr[0].Y + mr[2].Y) / 2;<NL>        var hit = PanelStackHit.Resolve(cx, cy, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Main, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>        // 题带点（y=150）不属任何行带 → null（原型语义：非行区不改悬停）<NL>        Assert.True(PanelStackHit.Resolve(355, 150, plan) is null);<NL>    }<NL>}<NL> |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLXIyYS1maXgxIiwicGF0Y2hlcyI6W3siZmlsZSI6InRlc3RzL1dpblF1aWNrLkNvcmUuVGVzdHMvUGFuZWxTdGFja0xheW91dFRlc3RzLmNzIiwibmV3ZmlsZSI6dHJ1ZSwibmV3IjoidXNpbmcgV2luUXVpY2suQ29yZS5SYWRpYWw7XG5cbm5hbWVzcGFjZSBXaW5RdWljay5Db3JlLlRlc3RzO1xuXG4vLy8gPHN1bW1hcnk+XG4vLy8g5pW055uY6K6h5YiS5LiO5ZG95Lit6Kej5p6Q55qE5Zue5b2S6ZSB77ya5pWw5YC86YCQ6aG56ZKJ5q275Y6f5Z6LIGJ1aWxkRmxhdC9yZW5kZXJDaGlsZEZsYXQg55qE5biD5bGA5q6144CCXG4vLy8g5YiG5bel77yaUGFuZWxMYXlvdXQzRFRlc3RzIOmUgeWNlemdouadv+WFrOW8j++8jOacrOexu+mUgeOAjOS4iemdouadv+aAjuS5iOaRhiArIOeCueiwgeS4reiwgeOAjeKAlOKAlFxuLy8vIFIyYi9SMmMg5riy5p+T5LiO5YiG5rWB5Y+q5YWB6K645raI6LS55pys5bGC57uT5p6c77yM6KeC5oSf5a+55LiN5LiK5pe25YWI55So6L+Z5Lqb5pWw5YC85a6a5L2N6LCB5ryC5LqG44CCXG4vLy8gPC9zdW1tYXJ5PlxucHVibGljIGNsYXNzIFBhbmVsU3RhY2tMYXlvdXRUZXN0c1xue1xuICAgIHByaXZhdGUgY29uc3QgZG91YmxlIEVwcyA9IDFlLTY7XG5cbiAgICBbRmFjdF1cbiAgICBwdWJsaWMgdm9pZCBNYWluUGFuZWxfUHJvdG90eXBlR2VvbWV0cnkoKVxuICAgIHtcbiAgICAgICAgLy8g5Y6f5Z6L77yaTVc9MzIw44CBUkg9MzTjgIE4IOe7hCDihpIgbUg9MzE277yb6aG257yYIDE0Mu+8m+S4u+ebmOihjCAxIOmhtui+uSB5PTE0MiszMCszNFxuICAgICAgICB2YXIgcGxhbiA9IFBhbmVsU3RhY2tQbGFuQnVpbGRlci5CdWlsZCgzNTUsIDMwMCwgNjAwLCBtYWluQ291bnQ6IDgpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMzE2LCBwbGFuLk1haW4uSGVpZ2h0LCBFcHMpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoOCwgcGxhbi5NYWluLlJvd3MpO1xuICAgICAgICB2YXIgcjEgPSBwbGFuLk1haW5Sb3dRdWFkKDEpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMTQyICsgMzAgKyAzNCwgcjFbMF0uWSwgRXBzKTtcbiAgICB9XG5cbiAgICBbRmFjdF1cbiAgICBwdWJsaWMgdm9pZCBRdWlja1BhbmVsX1Byb3RvdHlwZUVkZ2VHYXAyMygpXG4gICAge1xuICAgICAgICAvLyDljp/lnovvvJrlv6vmjbfnm5jlj7PnvJg9MTc344CB5Li755uY5bem57yYPTE5NSDihpIg57yY6ZqZIDIzXG4gICAgICAgIHZhciBwbGFuID0gUGFuZWxTdGFja1BsYW5CdWlsZGVyLkJ1aWxkKDM1NSwgMzAwLCA2MDAsIDgsIHF1aWNrQ291bnQ6IDQpO1xuICAgICAgICBBc3NlcnQuTm90TnVsbChwbGFuLlF1aWNrKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDE3NywgcGxhbi5RdWljayEuQ2VudGVyWCArIFBhbmVsU3RhY2tQbGFuQnVpbGRlci5OYXJyb3dXaWR0aCAvIDIsIEVwcyk7XG4gICAgICAgIEFzc2VydC5FcXVhbCg0LCBwbGFuLlF1aWNrLkNvdW50KTtcbiAgICB9XG5cbiAgICBbRmFjdF1cbiAgICBwdWJsaWMgdm9pZCBDaGlsZFRvb2xQYW5lbF9TaXplUG9zaXRpb25Sb3cxKClcbiAgICB7XG4gICAgICAgIC8vIOWOn+Wei+OAjOW3peWFt+OAjTEzIOmhueKGkuWPjOWIlyA3IOihjCBjaD0zMCs3KjMwKzE0PTI1NO+8m3g9MzU1KzE2MCs0MCsxNTA9NzA177ybaT0xIOihjOW/gyAyMjMg5LiN5aS5XG4gICAgICAgIHZhciBwbGFuID0gUGFuZWxTdGFja1BsYW5CdWlsZGVyLkJ1aWxkKDM1NSwgMzAwLCA2MDAsIDgsIDQsICgxMywgMSkpO1xuICAgICAgICB2YXIgYyA9IHBsYW4uQ2hpbGQhO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMjU0LCBjLkhlaWdodCwgRXBzKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDcwNSwgYy5DZW50ZXJYLCBFcHMpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMjIzLCBjLkNlbnRlclksIEVwcyk7XG4gICAgfVxuXG4gICAgW0ZhY3RdXG4gICAgcHVibGljIHZvaWQgQ2hpbGRQYW5lbF9DbGFtcHNJblNtYWxsZXJBcmVhKClcbiAgICB7XG4gICAgICAgIC8vIOS6p+WTgeWPr+eUqOmrmOWPr+iDveWwj+S6juWOn+WeiyA2MDDvvJphcmVhSD00MDAg5pe2IGk9N++8iOihjOW/gyA0MjfvvInlpLnliLAgNDAwLTEyNy0xMD0yNjNcbiAgICAgICAgdmFyIHBsYW4gPSBQYW5lbFN0YWNrUGxhbkJ1aWxkZXIuQnVpbGQoMzU1LCAzMDAsIDQwMCwgOCwgNCwgKDEzLCA3KSk7XG4gICAgICAgIEFzc2VydC5FcXVhbCgyNjMsIHBsYW4uQ2hpbGQhLkNlbnRlclksIEVwcyk7XG4gICAgfVxuXG4gICAgW0ZhY3RdXG4gICAgcHVibGljIHZvaWQgVHdvQ29sdW1uQ2hpbGRfSW5kZXhNYXBwaW5nKClcbiAgICB7XG4gICAgICAgIC8vIOWPjOWIl+WIl+W6jz1mbG9vcihpL3Jvd3Mp77yI5Y6f5Z6L6YCQ5byP77yJ77yaaT04IOWcqCBpPTEg5ZCMIHJvdyDnmoTlj7PkvqfjgIHlkIzpq5hcbiAgICAgICAgdmFyIHBsYW4gPSBQYW5lbFN0YWNrUGxhbkJ1aWxkZXIuQnVpbGQoMzU1LCAzMDAsIDYwMCwgOCwgNCwgKDEzLCAxKSk7XG4gICAgICAgIHZhciBhID0gcGxhbi5DaGlsZFJvd1F1YWQoMSk7XG4gICAgICAgIHZhciBiID0gcGxhbi5DaGlsZFJvd1F1YWQoOCk7XG4gICAgICAgIEFzc2VydC5UcnVlKGJbMF0uWCA+IGFbMF0uWCArIDEwKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKGFbMF0uWSwgYlswXS5ZLCBFcHMpO1xuICAgIH1cblxuICAgIFtGYWN0XVxuICAgIHB1YmxpYyB2b2lkIEhpdF9MYXllck9yZGVyQ2hpbGRXaW5zT25PdmVybGFwKClcbiAgICB7XG4gICAgICAgIC8vIOS6uuW3pemHjeWPoOmdou+8muWxguW6j+WPjeS6huW/hee6ou+8iOWOn+Wei+m7mOiupOS4jemHjeWPoO+8jOWwj+eql+WPo+WIhua1geWQjuWPr+iDvemHjeWPoOKAlOKAlOWRveS4reW/hemhu+S4jua4suafk+WQjOW6j++8iVxuICAgICAgICB2YXIgbWFpbiA9IG5ldyBQYW5lbFNwZWMoMCwgMCwgNDAwLCA0LCA1MCwgMCwgMCwgZmFsc2UpO1xuICAgICAgICB2YXIgY2hpbGQgPSBuZXcgUGFuZWxTcGVjKDAsIDAsIDQwMCwgMiwgNTAsIDAsIDAsIGZhbHNlKTtcbiAgICAgICAgdmFyIHBsYW4gPSBuZXcgUGFuZWxTdGFja1BsYW4obWFpbiwgbnVsbCwgY2hpbGQpO1xuICAgICAgICB2YXIgaGl0ID0gUGFuZWxTdGFja0hpdC5SZXNvbHZlKDAsIDAsIHBsYW4pO1xuICAgICAgICBBc3NlcnQuTm90TnVsbChoaXQpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoUGFuZWxGYWNlLkNoaWxkLCBoaXQhLlZhbHVlLkZhY2UpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMCwgaGl0LlZhbHVlLkluZGV4KTtcbiAgICB9XG5cbiAgICBbRmFjdF1cbiAgICBwdWJsaWMgdm9pZCBIaXRfTWFpblJvd0luc2lkZUFuZEhlYWRCYW5kTnVsbCgpXG4gICAge1xuICAgICAgICB2YXIgcGxhbiA9IFBhbmVsU3RhY2tQbGFuQnVpbGRlci5CdWlsZCgzNTUsIDMwMCwgNjAwLCA4LCA0LCAoMTMsIDEpKTtcbiAgICAgICAgdmFyIG1yID0gcGxhbi5NYWluUm93UXVhZCgwKTtcbiAgICAgICAgdmFyIGN4ID0gKG1yWzBdLlggKyBtclsyXS5YKSAvIDI7XG4gICAgICAgIHZhciBjeSA9IChtclswXS5ZICsgbXJbMl0uWSkgLyAyO1xuICAgICAgICB2YXIgaGl0ID0gUGFuZWxTdGFja0hpdC5SZXNvbHZlKGN4LCBjeSwgcGxhbik7XG4gICAgICAgIEFzc2VydC5Ob3ROdWxsKGhpdCk7XG4gICAgICAgIEFzc2VydC5FcXVhbChQYW5lbEZhY2UuTWFpbiwgaGl0IS5WYWx1ZS5GYWNlKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDAsIGhpdC5WYWx1ZS5JbmRleCk7XG4gICAgICAgIC8vIOmimOW4pueCue+8iHk9MTUw77yJ5LiN5bGe5Lu75L2V6KGM5bimIOKGkiBudWxs77yI5Y6f5Z6L6K+t5LmJ77ya6Z2e6KGM5Yy65LiN5pS55oKs5YGc77yJXG4gICAgICAgIEFzc2VydC5UcnVlKFBhbmVsU3RhY2tIaXQuUmVzb2x2ZSgzNTUsIDE1MCwgcGxhbikgaXMgbnVsbCk7XG4gICAgfVxufVxuIn1dLCJleHBlY3QiOlt7ImZpbGUiOiJ0ZXN0cy9XaW5RdWljay5Db3JlLlRlc3RzL1BhbmVsU3RhY2tMYXlvdXRUZXN0cy5jcyIsImNvbnRhaW5zIjoicHVibGljIGNsYXNzIFBhbmVsU3RhY2tMYXlvdXRUZXN0cyJ9LHsiZmlsZSI6InRlc3RzL1dpblF1aWNrLkNvcmUuVGVzdHMvUGFuZWxTdGFja0xheW91dFRlc3RzLmNzIiwiY29udGFpbnMiOiJDaGlsZFRvb2xQYW5lbF9TaXplUG9zaXRpb25Sb3cxIn0seyJmaWxlIjoidGVzdHMvV2luUXVpY2suQ29yZS5UZXN0cy9QYW5lbFN0YWNrTGF5b3V0VGVzdHMuY3MiLCJjb250YWlucyI6IkhpdF9MYXllck9yZGVyQ2hpbGRXaW5zT25PdmVybGFwIn0seyJmaWxlIjoidGVzdHMvV2luUXVpY2suQ29yZS5UZXN0cy9QYW5lbFN0YWNrTGF5b3V0VGVzdHMuY3MiLCJjb250YWlucyI6IlF1aWNrUGFuZWxfUHJvdG90eXBlRWRnZUdhcDIzIn1dfQ==").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r2a-fix1.md | python - && （各步显式 timeout ≤120000ms；在 D:/Work/WinQuick 根目录执行；仅以下三条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix1.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-r2a-fix1.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r2a-fix1.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-r2a-fix1"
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
