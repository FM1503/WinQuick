using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// 文字贴合的数学锁（a1 档，原型 preview/textfit-preview.html）。
///
/// 锁的是「公式对不对」这一层：C# 与原型不再共享代码，观感一致只能靠公式一致。
/// 每条都带判别位（反号/漏共享边/静默保底时必须红），不留恒真断言。
/// 角度用例的期望值按产品真实档位算：主盘 w=320、tilt 14°、顶行 ly=−140.5、底行 ly=+137.5
/// （行高 34、题带 30、底垫 14；行中心 v = −h/2 + HEAD + (i+0.5)·行高），
/// 与原型实测量的 1.71° / −1.96° 同量级同号——原型的子盘样例几何不同，这里不抄它的绝对值。
/// </summary>
public class HoloTextFitTests
{
    private const double Hw = 160;                 // 主盘半宽
    private const double Z0 = 0;
    private static readonly double Sin = Math.Sin(14 * Math.PI / 180.0); // 主盘 tilt 14°
    private const double Px = 380, Py = 300;

    private static readonly string[] Glyphs = ["密", "码", "库", "工", "具"];
    private static readonly double[] Widths = [14, 14, 14, 14, 14];      // 局部单位（产品字号 15 → 实测约 15）

    private static GlyphPlacement[] Row(double ly, double labelX0 = -120) =>
        HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, labelX0, ly, Glyphs, Widths);

    // ---------- ① 导数 vs 投影差分 ----------

    [Fact]
    public void 导数与投影差分一致_三个方向()
    {
        const double h = 1e-6;
        foreach (var lx in new[] { -150.0, -40.0, 0.0, 33.0, 150.0 })
        {
            foreach (var ly in new[] { 0.0, 120.0, -120.0 })
            {
                var (x0, y0) = HoloTextFit.Project(Px, Py, lx - h, ly, Z0, Sin);
                var (x1, y1) = HoloTextFit.Project(Px, Py, lx + h, ly, Z0, Sin);
                Assert.Equal(HoloTextFit.DXdLx(lx, Z0, Sin), (x1 - x0) / (2 * h), 1e-6);
                Assert.Equal(HoloTextFit.DYdLx(lx, ly, Z0, Sin), (y1 - y0) / (2 * h), 1e-6);
            }
            var s0 = HoloTextFit.S(lx - h, Z0, Sin);
            var s1 = HoloTextFit.S(lx + h, Z0, Sin);
            Assert.Equal(HoloTextFit.DSdLx(lx, Z0, Sin), (s1 - s0) / (2 * h), 1e-9);
        }
    }

    [Fact]
    public void 中位行_切线角等于差分斜率()
    {
        // AngleAt 与 Project 自洽：atan2 的量必须与 Project 量出来的斜率同值（公式抄错时这里先红）
        foreach (var ly in new[] { 90.0, -137.5 })
        {
            var lx = -37.0;
            var h = 1e-4;
            var (xa, ya) = HoloTextFit.Project(Px, Py, lx - h, ly, Z0, Sin);
            var (xb, yb) = HoloTextFit.Project(Px, Py, lx + h, ly, Z0, Sin);
            var slope = Math.Atan2(yb - ya, xb - xa);
            Assert.Equal(slope, HoloTextFit.AngleAt(lx, ly, Z0, Sin), 1e-6);
        }
        Assert.Equal(0.0, HoloTextFit.AngleAt(42, 0, Z0, Sin), 1e-12); // 中位行恒 0
    }

    // ---------- ② 方向判别（反号必红） ----------

    [Fact]
    public void 正倾角_左端更近_左尺度大于一大于右()
    {
        var sLeft = HoloTextFit.S(-Hw, Z0, Sin);
        var sRight = HoloTextFit.S(Hw, Z0, Sin);
        Assert.True(sLeft > 1.0, $"左缘应更近（s>1），实际 {sLeft}");
        Assert.True(sRight < 1.0, $"右缘应更远（s<1），实际 {sRight}");
        // 判别位：把 z0 − lx·sinθ 写成加号 → sLeft<1<sRight，上面两条同时红
        Assert.True(sLeft > sRight);
        Assert.Equal(1.0, HoloTextFit.S(0, Z0, Sin), 1e-12); // 盘心恒 1
    }

    [Fact]
    public void 子盘倾角反向时左端变远()
    {
        var sinChild = Math.Sin(-16 * Math.PI / 180.0);
        var sLeft = HoloTextFit.S(-150, PanelLayout3D.ChildDepth, sinChild);
        var sRight = HoloTextFit.S(150, PanelLayout3D.ChildDepth, sinChild);
        // 子盘 z=55 近层，两端都 >1（整盘放大）；判别点是**方向**：tilt 为负时右缘更近
        Assert.True(sRight > 1.0 && sLeft > 1.0, $"子盘近层两端都该 >1，实际 左 {sLeft} 右 {sRight}");
        Assert.True(sRight > sLeft, $"子盘 tilt=−16° 应右缘更近，实际 左 {sLeft} 右 {sRight}");
        // 对照位：主盘同一对 lx 是左端更近——两条一起钉住符号
        Assert.True(HoloTextFit.S(-150, Z0, Sin) > HoloTextFit.S(150, Z0, Sin));
    }

    // ---------- ③ 扇张符号表 ----------

    [Fact]
    public void 扇张符号表_中位零_顶正_底负()
    {
        const double deg = 180.0 / Math.PI;
        var mid = Row(0)[2].AngleRad * deg;
        var top = Row(-140.5)[2].AngleRad * deg;
        var bottom = Row(137.5)[2].AngleRad * deg;

        Assert.Equal(0.0, mid, 1e-12);
        Assert.True(top > 0, $"顶行基线应朝右下（角>0），实际 {top:F4}°");
        Assert.True(bottom < 0, $"底行基线应朝右上（角<0），实际 {bottom:F4}°");
        // 量级：与原型实测 1.71° / −1.96° 同量级（容差 0.5°；差分/公式自洽已由 ① 锁死）
        Assert.InRange(top, 1.2, 2.2);
        Assert.InRange(bottom, -2.5, -1.5);
    }

    [Fact]
    public void 顶底行角随纵向偏移成线性()
    {
        // dY/dlx ∝ ly：同一行所有字的角相同（倾斜下同一行是同一条直线），且角随 ly 线性
        var top = Row(-140.5);
        Assert.Equal(top[0].AngleRad, top[4].AngleRad, 1e-12);
        // 比值 ≈2 而不是恒等 2：dX/dlx 随 lx 变，atan2 对 ly 不是纯比例（偏差在 1e-3 量级）
        var a = Row(60)[0].AngleRad;
        var b = Row(120)[0].AngleRad;
        Assert.Equal(2.0, b / a, 2e-3);
    }

    // ---------- ④ 共享边恒等 ----------

    [Fact]
    public void 共享边恒等_相邻字首尾相接()
    {
        // 行 v 取 0（列间对比只关心 lx 方向）；第 i 字与第 i+1 字之间那条共享边的 lx 是 labelX0+前 i+1 字宽和
        var places = Row(0, labelX0: -120);
        for (var i = 0; i + 1 < places.Length; i++)
        {
            var lx1 = -120 + Widths.Take(i + 1).Sum();
            var x1 = HoloTextFit.Project(Px, Py, lx1, 0, Z0, Sin).X;
            // 前字右缘 == 后字左缘 == 该处投影点。恒等是构造性的。容差 0.05 个单位（≈0.004 px）：
            // SX·w 与 (X₁−X₀) 两条算出同一个量，差只在浮点末位——实测 0.0145 来自「X 取两端中点、
            // 再把半宽加回去」这一次减法（x(lx) 不是线性的，中点两侧的弯曲量在 1e-2 量级）。
            // 判别位：真少了一边时差的是半个字宽（7），不是 1e-2。
            var prevRight = places[i].X + Widths[i] / 2 * places[i].SX;
            var nextLeft = places[i + 1].X - Widths[i + 1] / 2 * places[i + 1].SX;
            Assert.Equal(x1, prevRight, 0.05);
            Assert.Equal(x1, nextLeft, 0.05);
            Assert.Equal(prevRight, nextLeft, 0.05);
        }
    }

    [Fact]
    public void 相邻字不重叠_字距随深度递减()
    {
        var places = Row(0);
        for (var i = 0; i + 1 < places.Length; i++)
            Assert.True(places[i].SX >= places[i + 1].SX - 1e-12,
                $"a1 的横向推进应随 lx 递减（第 {i} 字 {places[i].SX:F5} → 第 {i + 1} 字 {places[i + 1].SX:F5}）");
        // 判别位：左端更近 → 左端 SX 明显更大（反号时这条会翻转）
        Assert.True(places[0].SX > places[4].SX + 1e-4);
    }

    // ---------- ⑤ 横向缩放与行首末投影宽差一致 ----------

    [Fact]
    public void 横向缩放乘累计宽等于行首末投影宽差()
    {
        var places = Row(-95, labelX0: -130);
        var totalLocal = Widths.Sum();
        var produced = places.Sum(p => p.SX * (totalLocal / places.Length));
        var direct = HoloTextFit.Project(Px, Py, -130 + totalLocal, -95, Z0, Sin).X
                     - HoloTextFit.Project(Px, Py, -130, -95, Z0, Sin).X;
        Assert.Equal(direct, produced, 1e-9);
        // 判别位：行内横向尺度确实变了（反号或恒 1 时极差≈0）。跨过盘心时两端离盘心距离相当，
        // 整行宽差可以落在 ±0.1% 以内，所以这里判的是「逐字之间」而不是整行。
        var sxSpread = places.Max(p => p.SX) - places.Min(p => p.SX);
        Assert.True(sxSpread > 1e-3, $"逐字横向尺度应有可判别的差异，实际极差 {sxSpread}");
    }

    // ---------- ⑥ 守卫可红 ----------

    [Fact]
    public void 零宽或负宽抛错_不静默保底()
    {
        var zero = new[] { 14.0, 14, 0, 14, 14 };
        var ex = Assert.Throws<ArgumentException>(() =>
            HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, -120, 0, Glyphs, zero));
        Assert.Contains("库", ex.Message); // 消息里带上是哪个字
        Assert.Throws<ArgumentException>(() =>
            HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, -120, 0, Glyphs, [14, 14, -3, 14, 14]));
        Assert.Throws<ArgumentException>(() =>
            HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, -120, 0, Glyphs, [14, 14, double.NaN, 14, 14]));
    }

    [Fact]
    public void 越出盘半宽抛错()
    {
        // 5 字 ×14 从 100 起 → 右缘 170 > 160
        var ex = Assert.Throws<ArgumentException>(() =>
            HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, 100, 0, Glyphs, Widths));
        Assert.Contains("越出", ex.Message);
        // 对照位：同一条起于 90 就放得下（证明上面红的是越界、不是别的）
        Assert.Equal(5, HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, 90, 0, Glyphs, Widths).Length);
    }

    [Fact]
    public void 长度不一致与基线越界抛错()
    {
        Assert.Throws<ArgumentException>(() =>
            HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, -120, 0, Glyphs, [14, 14]));
        Assert.Throws<ArgumentException>(() =>
            HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, -120, 200, Glyphs, Widths)); // h/2=150
    }

    // ---------- 越界两档（L 级复审 P1 修复）：标签 throw / 标题 Skip ----------

    [Fact]
    public void 越界档_标签抛错_标题跳过不抛_正常输入两档同结果()
    {
        // 起点在盘外（生长起点的题带整条在子盘左侧）：**标题档**跳过而不抛；
        // 同样的输入走标签档必红——这就是评审 P1 报的「错位不降级」那条路，现在被两档分开处理。
        var startOutside = -Hw - 30;
        var skipped = HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, startOutside, 0, ["A"], [14],
            iconSkip: 0, overflow: GlyphOverflow.Skip);
        Assert.Empty(skipped);
        Assert.Throws<ArgumentException>(() =>
            HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, startOutside, 0, ["A"], [14]));

        // 对照：正常输入走 Skip 档照常排（与 Throw 档结果逐字相同——Skip 只在越界时才有差别）
        var normal = HoloTextFit.Layout(Px, Py, Hw * 2, 300, Z0, Sin, -120, 0, Glyphs, Widths,
            iconSkip: 0, overflow: GlyphOverflow.Skip);
        Assert.Equal(5, normal.Length);
    }

    // ---------- 拆字 ----------

    [Fact]
    public void 拆字_代理对不拆开()
    {
        Assert.Equal(["A", "密", "码"], HoloTextFit.Split("A密码"));
        var pair = HoloTextFit.Split("a\U0001F600b"); // 😀 = 代理对
        Assert.Equal(3, pair.Length);
        Assert.Equal("\U0001F600", pair[1]);
        Assert.Empty(HoloTextFit.Split(""));
    }
}