# 执行书：radial-holo-panels-r2a-fix2（compile-change 编译产物）

> 由 scripts/compile-change.mjs 编译 docs 变更单生成；勿手改，改变更单后重新编译。

## 变更表

| 序号 | 文件 | 行号 | 锚点 | 旧行数 | 新内容 |
| --- | --- | --- | --- | --- | --- |
| 1 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 141 | var rowY = (centerY | 1 | <NL>            var mo = main.Outline(); // 行中心 y=主盘右缘 TR..BR 按 t 插值（原型 from0 取行带右缘中点；<NL>            var rowY = mo[1].Y + (mo[2].Y - mo[1].Y) * t; // tilt≠0 左右缘同 t 不等高，朴素中心式会漂 ~3px——r2a-fix2 根因三） |
| 2 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 118 | 行中心 y 只依赖行参数 | 2 | <NL>    /// 子盘心 y=悬停行中心经 ClampPanelCenterY 夹取；行中心 y 取主盘右缘 TR..BR 插值（原型<NL>    /// from0=行带右缘中点；「左右缘同 t 等高」是误判——逐角投影下不等高，r2a-fix2 根因修正）。 |
| 3 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 112 | EdgeGap = 23 | 1 | public const double EdgeGap = 18; // 原型代码为准：QUICK_X=82→右缘 177、主盘左缘 195→缘距 18；原型注释「留 23px/172」是过时手记（r2a-fix2 根因二：注释与代码打架时以代码为准并回填注释） |
| 4 | src/WinQuick.Core/Radial/PanelStackLayout.cs | 100 | 缘隙 23 | 1 | <NL>/// MW=320、RH=34、CW=300、CRH=30、快捷盘宽 190、主盘↔快捷盘缘距 18（原型 QUICK_X=82）、子盘缘隙 40、子盘 z=55、 |
| 5 | tests/WinQuick.Core.Tests/PanelStackLayoutTests.cs | - | - | - | <NEWFILE>using WinQuick.Core.Radial;<NL><NL>namespace WinQuick.Core.Tests;<NL><NL>/// <summary><NL>/// 整盘计划与命中解析的回归锁：数值逐项对照原型 buildFlat/renderChildFlat 的布局段。<NL>/// 分工：PanelLayout3DTests 锁单面板公式，本类锁「三面板怎么摆 + 点谁中谁」——<NL>/// R2b/R2c 渲染与分流只允许消费本层结果，观感对不上时先用这些数值定位谁漂了。<NL>///<NL>/// r2a-fix2 根因留档：一、上一版钉值把逐角投影当整体缩放（tilt≠0 左右缘同 t 不等高）；<NL>/// 二、快捷盘缘距抄了原型过时注释（23），原型代码实为 18——代码与注释打架以代码为准；<NL>/// 三、Builder 行心从朴素中心式改为原型同款右缘 TR..BR 插值。<NL>/// </summary><NL>public class PanelStackLayoutTests<NL>{<NL>    private const double Eps = 1e-6;<NL><NL>    [Fact]<NL>    public void MainPanel_PrototypeGeometry()<NL>    {<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, mainCount: 8);<NL>        Assert.Equal(316, plan.Main.Height, Eps);<NL>        Assert.Equal(8, plan.Main.Rows);<NL>        // 行带顶边 y 用左缘 TL..BL 插值钉死（RowQuad 取 x0=0 时精确落在左缘）<NL>        var q = plan.Main.Outline();<NL>        var t = (PanelSpec.HeadHeight + 34) / 316.0;<NL>        var band = plan.Main.RowQuad(1, 0.0, 1.0);<NL>        Assert.Equal(q[0].Y + (q[3].Y - q[0].Y) * t, band[0].Y, Eps);<NL>        Assert.True(band[1].Y > q[0].Y); // 右缘起点比左缘深（tilt 语义对照：反号必红）<NL>    }<NL><NL>    [Fact]<NL>    public void QuickPanel_PrototypeEdgeGap18()<NL>    {<NL>        // 原型代码：QUICK_X=82 → 右缘 177；缘距回归 23 必红<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, quickCount: 4);<NL>        Assert.NotNull(plan.Quick);<NL>        Assert.Equal(82, plan.Quick!.CenterX, Eps);<NL>        Assert.Equal(177, plan.Quick.CenterX + PanelStackPlanBuilder.NarrowWidth / 2, Eps);<NL>        Assert.Equal(4, plan.Quick.Count);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildToolPanel_SizePositionRow1()<NL>    {<NL>        // 「工具」13 项→双列 7 行 ch=254；x=355+160+40+150=705；<NL>        // 行心 y=主盘右缘 TR..BR 按 (HEAD+(i+0.5)RH)/mH 插值（与 Builder 同式，交叉验证 Builder 接线）<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var c = plan.Child!;<NL>        Assert.Equal(254, c.Height, Eps);<NL>        Assert.Equal(705, c.CenterX, Eps);<NL>        var mo = plan.Main.Outline();<NL>        var t = (PanelSpec.HeadHeight + 1.5 * PanelStackPlanBuilder.MainRowHeight) / 316.0;<NL>        Assert.Equal(mo[1].Y + (mo[2].Y - mo[1].Y) * t, c.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void ChildPanel_ClampsInSmallerArea()<NL>    {<NL>        // areaH=400：允许上限 400-127-10=263；i=7 行心 ≈421 必夹到 263<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 400, 8, 4, (13, 7));<NL>        Assert.Equal(263, plan.Child!.CenterY, Eps);<NL>    }<NL><NL>    [Fact]<NL>    public void TwoColumnChild_IndexMapping()<NL>    {<NL>        // 列序=floor(i/rows)（原型逐式）：i=8 比 i=1 右移半盘宽；纵向同列对比 i=7（col1 row0）<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var a = plan.ChildRowQuad(1);<NL>        var b = plan.ChildRowQuad(8);<NL>        var row0 = plan.ChildRowQuad(7);<NL>        Assert.True(b[0].X - a[0].X > 100);<NL>        Assert.True(b[0].Y > row0[0].Y + 5);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_LayerOrderChildWinsOnOverlap()<NL>    {<NL>        // 人工重叠面：层序与渲染同序 Child→Quick→Main，反了必红<NL>        var main = new PanelSpec(0, 0, 400, 4, 50, 0, 0, false);<NL>        var child = new PanelSpec(0, 0, 400, 2, 50, 0, 0, false);<NL>        var plan = new PanelStackPlan(main, null, child);<NL>        var hit = PanelStackHit.Resolve(0, 0, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Child, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>    }<NL><NL>    [Fact]<NL>    public void Hit_MainRowInsideAndHeadBandNull()<NL>    {<NL>        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));<NL>        var mr = plan.MainRowQuad(0);<NL>        var cx = (mr[0].X + mr[2].X) / 2;<NL>        var cy = (mr[0].Y + mr[2].Y) / 2;<NL>        var hit = PanelStackHit.Resolve(cx, cy, plan);<NL>        Assert.NotNull(hit);<NL>        Assert.Equal(PanelFace.Main, hit!.Value.Face);<NL>        Assert.Equal(0, hit.Value.Index);<NL>        // 题带点不属任何行带 → null（原型语义：非行区不改悬停）<NL>        Assert.True(PanelStackHit.Resolve(355, 150, plan) is null);<NL>    }<NL>} |

## 补丁脚本

```python
import sys, os, json, base64, re
DATA = json.loads(base64.b64decode("eyJzbHVnIjoicmFkaWFsLWhvbG8tcGFuZWxzLXIyYS1maXgyIiwicGF0Y2hlcyI6W3siZmlsZSI6InNyYy9XaW5RdWljay5Db3JlL1JhZGlhbC9QYW5lbFN0YWNrTGF5b3V0LmNzIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6MTQxLCJhbmNob3IiOiJ2YXIgcm93WSA9IChjZW50ZXJZIiwib2xkX2NvdW50IjoxLCJuZXciOiJcbiAgICAgICAgICAgIHZhciBtbyA9IG1haW4uT3V0bGluZSgpOyAvLyDooYzkuK3lv4MgeT3kuLvnm5jlj7PnvJggVFIuLkJSIOaMiSB0IOaPkuWAvO+8iOWOn+WeiyBmcm9tMCDlj5booYzluKblj7PnvJjkuK3ngrnvvJtcbiAgICAgICAgICAgIHZhciByb3dZID0gbW9bMV0uWSArIChtb1syXS5ZIC0gbW9bMV0uWSkgKiB0OyAvLyB0aWx04omgMCDlt6blj7PnvJjlkIwgdCDkuI3nrYnpq5jvvIzmnLTntKDkuK3lv4PlvI/kvJrmvIIgfjNweOKAlOKAlHIyYS1maXgyIOagueWboOS4ie+8iSJ9LHsiZmlsZSI6InNyYy9XaW5RdWljay5Db3JlL1JhZGlhbC9QYW5lbFN0YWNrTGF5b3V0LmNzIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6MTE4LCJhbmNob3IiOiLooYzkuK3lv4MgeSDlj6rkvp3otZbooYzlj4LmlbAiLCJvbGRfY291bnQiOjIsIm5ldyI6IlxuICAgIC8vLyDlrZDnm5jlv4MgeT3mgqzlgZzooYzkuK3lv4Pnu48gQ2xhbXBQYW5lbENlbnRlclkg5aS55Y+W77yb6KGM5Lit5b+DIHkg5Y+W5Li755uY5Y+z57yYIFRSLi5CUiDmj5LlgLzvvIjljp/lnotcbiAgICAvLy8gZnJvbTA96KGM5bim5Y+z57yY5Lit54K577yb44CM5bem5Y+z57yY5ZCMIHQg562J6auY44CN5piv6K+v5Yik4oCU4oCU6YCQ6KeS5oqV5b2x5LiL5LiN562J6auY77yMcjJhLWZpeDIg5qC55Zug5L+u5q2j77yJ44CCIn0seyJmaWxlIjoic3JjL1dpblF1aWNrLkNvcmUvUmFkaWFsL1BhbmVsU3RhY2tMYXlvdXQuY3MiLCJuZXdmaWxlIjpmYWxzZSwibGluZW5vIjoxMTIsImFuY2hvciI6IkVkZ2VHYXAgPSAyMyIsIm9sZF9jb3VudCI6MSwibmV3IjoicHVibGljIGNvbnN0IGRvdWJsZSBFZGdlR2FwID0gMTg7IC8vIOWOn+Wei+S7o+eggeS4uuWHhu+8mlFVSUNLX1g9ODLihpLlj7PnvJggMTc344CB5Li755uY5bem57yYIDE5NeKGkue8mOi3nSAxOO+8m+WOn+Wei+azqOmHiuOAjOeVmSAyM3B4LzE3MuOAjeaYr+i/h+aXtuaJi+iusO+8iHIyYS1maXgyIOagueWboOS6jO+8muazqOmHiuS4juS7o+eggeaJk+aetuaXtuS7peS7o+eggeS4uuWHhuW5tuWbnuWhq+azqOmHiu+8iSJ9LHsiZmlsZSI6InNyYy9XaW5RdWljay5Db3JlL1JhZGlhbC9QYW5lbFN0YWNrTGF5b3V0LmNzIiwibmV3ZmlsZSI6ZmFsc2UsImxpbmVubyI6MTAwLCJhbmNob3IiOiLnvJjpmpkgMjMiLCJvbGRfY291bnQiOjEsIm5ldyI6IlxuLy8vIE1XPTMyMOOAgVJIPTM044CBQ1c9MzAw44CBQ1JIPTMw44CB5b+r5o2355uY5a69IDE5MOOAgeS4u+ebmOKGlOW/q+aNt+ebmOe8mOi3nSAxOO+8iOWOn+WeiyBRVUlDS19YPTgy77yJ44CB5a2Q55uY57yY6ZqZIDQw44CB5a2Q55uYIHo9NTXjgIEifSx7ImZpbGUiOiJ0ZXN0cy9XaW5RdWljay5Db3JlLlRlc3RzL1BhbmVsU3RhY2tMYXlvdXRUZXN0cy5jcyIsIm5ld2ZpbGUiOnRydWUsIm5ldyI6InVzaW5nIFdpblF1aWNrLkNvcmUuUmFkaWFsO1xuXG5uYW1lc3BhY2UgV2luUXVpY2suQ29yZS5UZXN0cztcblxuLy8vIDxzdW1tYXJ5PlxuLy8vIOaVtOebmOiuoeWIkuS4juWRveS4reino+aekOeahOWbnuW9kumUge+8muaVsOWAvOmAkOmhueWvueeFp+WOn+WeiyBidWlsZEZsYXQvcmVuZGVyQ2hpbGRGbGF0IOeahOW4g+WxgOauteOAglxuLy8vIOWIhuW3pe+8mlBhbmVsTGF5b3V0M0RUZXN0cyDplIHljZXpnaLmnb/lhazlvI/vvIzmnKznsbvplIHjgIzkuInpnaLmnb/mgI7kuYjmkYYgKyDngrnosIHkuK3osIHjgI3igJTigJRcbi8vLyBSMmIvUjJjIOa4suafk+S4juWIhua1geWPquWFgeiuuOa2iOi0ueacrOWxgue7k+aenO+8jOinguaEn+WvueS4jeS4iuaXtuWFiOeUqOi/meS6m+aVsOWAvOWumuS9jeiwgea8guS6huOAglxuLy8vXG4vLy8gcjJhLWZpeDIg5qC55Zug55WZ5qGj77ya5LiA44CB5LiK5LiA54mI6ZKJ5YC85oqK6YCQ6KeS5oqV5b2x5b2T5pW05L2T57yp5pS+77yIdGlsdOKJoDAg5bem5Y+z57yY5ZCMIHQg5LiN562J6auY77yJ77ybXG4vLy8g5LqM44CB5b+r5o2355uY57yY6Led5oqE5LqG5Y6f5Z6L6L+H5pe25rOo6YeK77yIMjPvvInvvIzljp/lnovku6PnoIHlrp7kuLogMTjigJTigJTku6PnoIHkuI7ms6jph4rmiZPmnrbku6Xku6PnoIHkuLrlh4bvvJtcbi8vLyDkuInjgIFCdWlsZGVyIOihjOW/g+S7juactOe0oOS4reW/g+W8j+aUueS4uuWOn+Wei+WQjOasvuWPs+e8mCBUUi4uQlIg5o+S5YC844CCXG4vLy8gPC9zdW1tYXJ5PlxucHVibGljIGNsYXNzIFBhbmVsU3RhY2tMYXlvdXRUZXN0c1xue1xuICAgIHByaXZhdGUgY29uc3QgZG91YmxlIEVwcyA9IDFlLTY7XG5cbiAgICBbRmFjdF1cbiAgICBwdWJsaWMgdm9pZCBNYWluUGFuZWxfUHJvdG90eXBlR2VvbWV0cnkoKVxuICAgIHtcbiAgICAgICAgdmFyIHBsYW4gPSBQYW5lbFN0YWNrUGxhbkJ1aWxkZXIuQnVpbGQoMzU1LCAzMDAsIDYwMCwgbWFpbkNvdW50OiA4KTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDMxNiwgcGxhbi5NYWluLkhlaWdodCwgRXBzKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDgsIHBsYW4uTWFpbi5Sb3dzKTtcbiAgICAgICAgLy8g6KGM5bim6aG26L65IHkg55So5bem57yYIFRMLi5CTCDmj5LlgLzpkonmrbvvvIhSb3dRdWFkIOWPliB4MD0wIOaXtueyvuehruiQveWcqOW3pue8mO+8iVxuICAgICAgICB2YXIgcSA9IHBsYW4uTWFpbi5PdXRsaW5lKCk7XG4gICAgICAgIHZhciB0ID0gKFBhbmVsU3BlYy5IZWFkSGVpZ2h0ICsgMzQpIC8gMzE2LjA7XG4gICAgICAgIHZhciBiYW5kID0gcGxhbi5NYWluLlJvd1F1YWQoMSwgMC4wLCAxLjApO1xuICAgICAgICBBc3NlcnQuRXF1YWwocVswXS5ZICsgKHFbM10uWSAtIHFbMF0uWSkgKiB0LCBiYW5kWzBdLlksIEVwcyk7XG4gICAgICAgIEFzc2VydC5UcnVlKGJhbmRbMV0uWSA+IHFbMF0uWSk7IC8vIOWPs+e8mOi1t+eCueavlOW3pue8mOa3se+8iHRpbHQg6K+t5LmJ5a+554Wn77ya5Y+N5Y+35b+F57qi77yJXG4gICAgfVxuXG4gICAgW0ZhY3RdXG4gICAgcHVibGljIHZvaWQgUXVpY2tQYW5lbF9Qcm90b3R5cGVFZGdlR2FwMTgoKVxuICAgIHtcbiAgICAgICAgLy8g5Y6f5Z6L5Luj56CB77yaUVVJQ0tfWD04MiDihpIg5Y+z57yYIDE3N++8m+e8mOi3neWbnuW9kiAyMyDlv4XnuqJcbiAgICAgICAgdmFyIHBsYW4gPSBQYW5lbFN0YWNrUGxhbkJ1aWxkZXIuQnVpbGQoMzU1LCAzMDAsIDYwMCwgOCwgcXVpY2tDb3VudDogNCk7XG4gICAgICAgIEFzc2VydC5Ob3ROdWxsKHBsYW4uUXVpY2spO1xuICAgICAgICBBc3NlcnQuRXF1YWwoODIsIHBsYW4uUXVpY2shLkNlbnRlclgsIEVwcyk7XG4gICAgICAgIEFzc2VydC5FcXVhbCgxNzcsIHBsYW4uUXVpY2suQ2VudGVyWCArIFBhbmVsU3RhY2tQbGFuQnVpbGRlci5OYXJyb3dXaWR0aCAvIDIsIEVwcyk7XG4gICAgICAgIEFzc2VydC5FcXVhbCg0LCBwbGFuLlF1aWNrLkNvdW50KTtcbiAgICB9XG5cbiAgICBbRmFjdF1cbiAgICBwdWJsaWMgdm9pZCBDaGlsZFRvb2xQYW5lbF9TaXplUG9zaXRpb25Sb3cxKClcbiAgICB7XG4gICAgICAgIC8vIOOAjOW3peWFt+OAjTEzIOmhueKGkuWPjOWIlyA3IOihjCBjaD0yNTTvvJt4PTM1NSsxNjArNDArMTUwPTcwNe+8m1xuICAgICAgICAvLyDooYzlv4MgeT3kuLvnm5jlj7PnvJggVFIuLkJSIOaMiSAoSEVBRCsoaSswLjUpUkgpL21IIOaPkuWAvO+8iOS4jiBCdWlsZGVyIOWQjOW8j++8jOS6pOWPiemqjOivgSBCdWlsZGVyIOaOpee6v++8iVxuICAgICAgICB2YXIgcGxhbiA9IFBhbmVsU3RhY2tQbGFuQnVpbGRlci5CdWlsZCgzNTUsIDMwMCwgNjAwLCA4LCA0LCAoMTMsIDEpKTtcbiAgICAgICAgdmFyIGMgPSBwbGFuLkNoaWxkITtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDI1NCwgYy5IZWlnaHQsIEVwcyk7XG4gICAgICAgIEFzc2VydC5FcXVhbCg3MDUsIGMuQ2VudGVyWCwgRXBzKTtcbiAgICAgICAgdmFyIG1vID0gcGxhbi5NYWluLk91dGxpbmUoKTtcbiAgICAgICAgdmFyIHQgPSAoUGFuZWxTcGVjLkhlYWRIZWlnaHQgKyAxLjUgKiBQYW5lbFN0YWNrUGxhbkJ1aWxkZXIuTWFpblJvd0hlaWdodCkgLyAzMTYuMDtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKG1vWzFdLlkgKyAobW9bMl0uWSAtIG1vWzFdLlkpICogdCwgYy5DZW50ZXJZLCBFcHMpO1xuICAgIH1cblxuICAgIFtGYWN0XVxuICAgIHB1YmxpYyB2b2lkIENoaWxkUGFuZWxfQ2xhbXBzSW5TbWFsbGVyQXJlYSgpXG4gICAge1xuICAgICAgICAvLyBhcmVhSD00MDDvvJrlhYHorrjkuIrpmZAgNDAwLTEyNy0xMD0yNjPvvJtpPTcg6KGM5b+DIOKJiDQyMSDlv4XlpLnliLAgMjYzXG4gICAgICAgIHZhciBwbGFuID0gUGFuZWxTdGFja1BsYW5CdWlsZGVyLkJ1aWxkKDM1NSwgMzAwLCA0MDAsIDgsIDQsICgxMywgNykpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMjYzLCBwbGFuLkNoaWxkIS5DZW50ZXJZLCBFcHMpO1xuICAgIH1cblxuICAgIFtGYWN0XVxuICAgIHB1YmxpYyB2b2lkIFR3b0NvbHVtbkNoaWxkX0luZGV4TWFwcGluZygpXG4gICAge1xuICAgICAgICAvLyDliJfluo89Zmxvb3IoaS9yb3dzKe+8iOWOn+Wei+mAkOW8j++8ie+8mmk9OCDmr5QgaT0xIOWPs+enu+WNiuebmOWuve+8m+e6teWQkeWQjOWIl+WvueavlCBpPTfvvIhjb2wxIHJvdzDvvIlcbiAgICAgICAgdmFyIHBsYW4gPSBQYW5lbFN0YWNrUGxhbkJ1aWxkZXIuQnVpbGQoMzU1LCAzMDAsIDYwMCwgOCwgNCwgKDEzLCAxKSk7XG4gICAgICAgIHZhciBhID0gcGxhbi5DaGlsZFJvd1F1YWQoMSk7XG4gICAgICAgIHZhciBiID0gcGxhbi5DaGlsZFJvd1F1YWQoOCk7XG4gICAgICAgIHZhciByb3cwID0gcGxhbi5DaGlsZFJvd1F1YWQoNyk7XG4gICAgICAgIEFzc2VydC5UcnVlKGJbMF0uWCAtIGFbMF0uWCA+IDEwMCk7XG4gICAgICAgIEFzc2VydC5UcnVlKGJbMF0uWSA+IHJvdzBbMF0uWSArIDUpO1xuICAgIH1cblxuICAgIFtGYWN0XVxuICAgIHB1YmxpYyB2b2lkIEhpdF9MYXllck9yZGVyQ2hpbGRXaW5zT25PdmVybGFwKClcbiAgICB7XG4gICAgICAgIC8vIOS6uuW3pemHjeWPoOmdou+8muWxguW6j+S4jua4suafk+WQjOW6jyBDaGlsZOKGklF1aWNr4oaSTWFpbu+8jOWPjeS6huW/hee6olxuICAgICAgICB2YXIgbWFpbiA9IG5ldyBQYW5lbFNwZWMoMCwgMCwgNDAwLCA0LCA1MCwgMCwgMCwgZmFsc2UpO1xuICAgICAgICB2YXIgY2hpbGQgPSBuZXcgUGFuZWxTcGVjKDAsIDAsIDQwMCwgMiwgNTAsIDAsIDAsIGZhbHNlKTtcbiAgICAgICAgdmFyIHBsYW4gPSBuZXcgUGFuZWxTdGFja1BsYW4obWFpbiwgbnVsbCwgY2hpbGQpO1xuICAgICAgICB2YXIgaGl0ID0gUGFuZWxTdGFja0hpdC5SZXNvbHZlKDAsIDAsIHBsYW4pO1xuICAgICAgICBBc3NlcnQuTm90TnVsbChoaXQpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoUGFuZWxGYWNlLkNoaWxkLCBoaXQhLlZhbHVlLkZhY2UpO1xuICAgICAgICBBc3NlcnQuRXF1YWwoMCwgaGl0LlZhbHVlLkluZGV4KTtcbiAgICB9XG5cbiAgICBbRmFjdF1cbiAgICBwdWJsaWMgdm9pZCBIaXRfTWFpblJvd0luc2lkZUFuZEhlYWRCYW5kTnVsbCgpXG4gICAge1xuICAgICAgICB2YXIgcGxhbiA9IFBhbmVsU3RhY2tQbGFuQnVpbGRlci5CdWlsZCgzNTUsIDMwMCwgNjAwLCA4LCA0LCAoMTMsIDEpKTtcbiAgICAgICAgdmFyIG1yID0gcGxhbi5NYWluUm93UXVhZCgwKTtcbiAgICAgICAgdmFyIGN4ID0gKG1yWzBdLlggKyBtclsyXS5YKSAvIDI7XG4gICAgICAgIHZhciBjeSA9IChtclswXS5ZICsgbXJbMl0uWSkgLyAyO1xuICAgICAgICB2YXIgaGl0ID0gUGFuZWxTdGFja0hpdC5SZXNvbHZlKGN4LCBjeSwgcGxhbik7XG4gICAgICAgIEFzc2VydC5Ob3ROdWxsKGhpdCk7XG4gICAgICAgIEFzc2VydC5FcXVhbChQYW5lbEZhY2UuTWFpbiwgaGl0IS5WYWx1ZS5GYWNlKTtcbiAgICAgICAgQXNzZXJ0LkVxdWFsKDAsIGhpdC5WYWx1ZS5JbmRleCk7XG4gICAgICAgIC8vIOmimOW4pueCueS4jeWxnuS7u+S9leihjOW4piDihpIgbnVsbO+8iOWOn+Wei+ivreS5ie+8mumdnuihjOWMuuS4jeaUueaCrOWBnO+8iVxuICAgICAgICBBc3NlcnQuVHJ1ZShQYW5lbFN0YWNrSGl0LlJlc29sdmUoMzU1LCAxNTAsIHBsYW4pIGlzIG51bGwpO1xuICAgIH1cbn0ifV0sImV4cGVjdCI6W3siZmlsZSI6InNyYy9XaW5RdWljay5Db3JlL1JhZGlhbC9QYW5lbFN0YWNrTGF5b3V0LmNzIiwiY29udGFpbnMiOiJwdWJsaWMgY29uc3QgZG91YmxlIEVkZ2VHYXAgPSAxODsifSx7ImZpbGUiOiJzcmMvV2luUXVpY2suQ29yZS9SYWRpYWwvUGFuZWxTdGFja0xheW91dC5jcyIsImNvbnRhaW5zIjoidmFyIHJvd1kgPSBtb1sxXS5ZICsgKG1vWzJdLlkgLSBtb1sxXS5ZKSAqIHQ7In0seyJmaWxlIjoidGVzdHMvV2luUXVpY2suQ29yZS5UZXN0cy9QYW5lbFN0YWNrTGF5b3V0VGVzdHMuY3MiLCJjb250YWlucyI6IlF1aWNrUGFuZWxfUHJvdG90eXBlRWRnZUdhcDE4In0seyJmaWxlIjoidGVzdHMvV2luUXVpY2suQ29yZS5UZXN0cy9QYW5lbFN0YWNrTGF5b3V0VGVzdHMuY3MiLCJjb250YWlucyI6IuS7peS7o+eggeS4uuWHhuW5tuWbnuWhq+azqOmHiiJ9XX0=").decode("utf-8"))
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
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r2a-fix2.md | python - && （各步显式 timeout ≤120000ms；在 D:/Work/WinQuick 根目录执行；仅这三条串联，表外禁跑）

```bash
node "C:/Users/22572/.zcode/cli/plugins/cache/dev-sop/dev-sop/1.9.0/scripts/compile-change.mjs" docs/changes/radial-holo-panels-r2a-fix2.md | python - && dotnet test tests/WinQuick.Core.Tests --filter PanelStackLayoutTests --nologo && dotnet test tests/WinQuick.Core.Tests --filter PanelLayout3DTests --nologo
```
```

## 回滚说明

执行正向补丁时已快照 docs/changes/radial-holo-panels-r2a-fix2.rollback.json。回滚（还原编辑、删除新建文件）：

```bash
node scripts/compile-change.mjs docs/changes/radial-holo-panels-r2a-fix2.md --rollback | python -
```

回滚脚本：

```python
import sys, os, json, base64
SLUG = "radial-holo-panels-r2a-fix2"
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
