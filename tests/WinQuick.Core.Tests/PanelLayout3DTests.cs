using WinQuick.Core.Geometry;
using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// 面板堆布局数学的回归锁：每条断言对应 preview/holo-panels-preview.html selfCheck 的同款数值。
///
/// 为什么值得单独锁死：C# 与原型 JS 从此不再共享代码，观感一致性全靠公式一致；
/// 任何一方「顺手改一下公式」都会让用户在原型里挑定的观感和产品里的观感不是一回事（AGENTS.md §3.5 的病根）。
/// 各含一条「可失败对照」：约定反号/顶点序错乱时这些用例必须变红。
/// </summary>
public class PanelLayout3DTests
{
    private const double Eps = 1e-9;

    [Fact]
    public void PerspectiveScale_MonotonicAndIdentity()
    {
        // 原型 T：「perspScale 单调与恒等（正 z=近，CSS 语义）」——反号约定在这里必须红
        Assert.True(PanelLayout3D.PerspectiveScale(200) > 1);
        Assert.True(PanelLayout3D.PerspectiveScale(-200) < 1);
        Assert.Equal(1.0, PanelLayout3D.PerspectiveScale(0), Eps);
    }

    [Fact]
    public void PanelQuad_ZeroTilt_DegeneratesExactRect()
    {
        // 原型 T：「对照 θ=0,z=0 退化为矩形」同款坐标：中心(100,100) w=200 h=80 → TL(0,60) BR(200,140)
        var q = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);
        Assert.Equal(0, q[0].X, Eps); Assert.Equal(60, q[0].Y, Eps);
        Assert.Equal(200, q[1].X, Eps); Assert.Equal(200, q[2].X, Eps);
        Assert.Equal(140, q[3].Y, Eps);
    }

    [Fact]
    public void PanelQuad_PositiveTilt_LeftColumnTaller()
    {
        // 原型 T：「θ=14 近大远小」：左列高 > 右列高
        var q = PanelLayout3D.PanelQuad(380, 280, 300, 300, 0, 14);
        Assert.True(q[2].Y - q[1].Y < q[3].Y - q[0].Y);
    }

    [Fact]
    public void PanelQuad_PositiveZ_ScalesByPerspFactor()
    {
        var near = PanelLayout3D.PanelQuad(0, 0, 200, 100, 55, 0);
        var s = PanelLayout3D.PerspectiveScale(55);
        Assert.Equal(200 * s, near[1].X - near[0].X, 1e-6);
        Assert.True(near[1].X - near[0].X > 200); // 可失败对照：z 语义反号会红
    }

    [Fact]
    public void RowBandQuad_T0T1_And_XInsets_ExactOnRect()
    {
        var q = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);
        var band = PanelLayout3D.RowBandQuad(q, 0.25, 0.75, 0.02, 0.98);
        Assert.Equal(60 + 0.25 * 80, band[0].Y, Eps);
        Assert.Equal(60 + 0.75 * 80, band[2].Y, Eps);
        Assert.Equal(0 + 0.02 * 200, band[0].X, Eps);
        Assert.Equal(0 + 0.98 * 200, band[1].X, Eps);
        // 原型 T：「行带 t=0 顶边/t=1 底边」端点贴角
        var edge = PanelLayout3D.RowBandQuad(q, 0, 1, 0, 1);
        Assert.Equal(q[0].X, edge[0].X, Eps); Assert.Equal(q[0].Y, edge[0].Y, Eps);
        Assert.Equal(q[2].X, edge[2].X, Eps); Assert.Equal(q[2].Y, edge[2].Y, Eps);
    }

    [Fact]
    public void ChamferQuad_ZeroF_Identity_And_Octagon()
    {
        var q = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);
        Assert.Equal(q, PanelLayout3D.ChamferQuad(q, 0));
        var c = PanelLayout3D.ChamferQuad(q, 0.05);
        Assert.Equal(8, c.Length);
        Assert.Equal(10, c[0].X, Eps); Assert.Equal(60, c[0].Y, Eps); // 上缘 TL 侧切点
        Assert.Equal(190, c[1].X, Eps);
        Assert.Equal(200, c[2].X, Eps); Assert.Equal(64, c[2].Y, Eps); // 右缘 TR 侧切点（f·h=4）
    }

    [Fact]
    public void HeadBandQuad_OuterEdgeLiesOnChamferedOutline()
    {
        // 任务 #20：题带外沿逐点落在倒角盘体上（「贴合」的定义）
        var q = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);
        var body = PanelLayout3D.ChamferQuad(q, PanelLayout3D.ChamferF);
        var head = PanelLayout3D.HeadBandQuad(q, 30.0 / 316, PanelLayout3D.ChamferF);
        Assert.Equal(6, head.Length);
        // A、B 与盘体上缘两个切点（ChamferQuad[0]/[1]）重合
        Assert.Equal(body[0].X, head[0].X, Eps); Assert.Equal(body[0].Y, head[0].Y, Eps);
        Assert.Equal(body[1].X, head[1].X, Eps); Assert.Equal(body[1].Y, head[1].Y, Eps);
        // F、C 与盘体左右缘靠上的切点（ChamferQuad[7]/[2]）重合——两侧没有缝
        Assert.Equal(body[7].X, head[5].X, Eps); Assert.Equal(body[7].Y, head[5].Y, Eps);
        Assert.Equal(body[2].X, head[2].X, Eps); Assert.Equal(body[2].Y, head[2].Y, Eps);
        // 判别位：直角四边形（修法前）在这里露在切角外——左上角点 x 比上缘切点更靠左（切角外），
        // 题带左缘（x=0）走出盘体左缘的那一段（y<切点、题带却有高度）就是「两侧的缝」。
        // 取 0.15 让题带底边落在切点之下：底边走的是 x<切点 的盘内区，两侧那段缝才判得出来
        var band = PanelLayout3D.RowBandQuad(q, 0, 0.15, 0, 1);
        Assert.True(band[0].X + 0.01 < head[0].X); // 左上角点落在切角里（盘体上缘从 body[0] 才开始）
        Assert.True(band[0].Y < body[7].Y);       // 那个角的高度在左缘切点之上
        Assert.True(band[3].Y > body[7].Y);       // 题带底边已在切点之下：左缘 x=0 那一段走出盘体，就是侧缝
        // 对照：按主盘题带比例（30/316≈0.095）时底边只探出切角一点点（67.59 vs 64），
        // 缝只有 0.19×tilt 那一条细线——这才是这条 bug 在真机上「看着只是没贴住」的原因；
        // 高件（如 0.15 那档）才放大成明显的侧条
        var shortBand = PanelLayout3D.RowBandQuad(q, 0, 30.0 / 316, 0, 1);
        Assert.True(shortBand[3].Y > body[7].Y);
        Assert.True(shortBand[3].Y - body[7].Y < 5);
    }

    [Fact]
    public void HeadBandQuad_LongitudinalRatio_And_FZeroDegenerates()
    {
        // D/E 在左右缘上的纵向比例恰为 tHead
        var q = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);
        const double tHead = 0.25;
        var head = PanelLayout3D.HeadBandQuad(q, tHead, PanelLayout3D.ChamferF);
        Assert.Equal(60 + tHead * 80, head[3].Y, Eps); // D 右缘
        Assert.Equal(60 + tHead * 80, head[4].Y, Eps); // E 左缘
        Assert.Equal(200, head[3].X, Eps);
        Assert.Equal(0, head[4].X, Eps);
        // f=0：退化为「上缘整条 + 两侧竖边」的普通题带——A/B 贴上缘两角，C/F 落在左右缘的 tHead 处
        //（此时 A 与 F、B 与 C 各自同点重合，六边形断面收成四边形）
        var flat = PanelLayout3D.HeadBandQuad(q, tHead, 0);
        Assert.Equal(q[0].X, flat[0].X, Eps); Assert.Equal(q[0].Y, flat[0].Y, Eps);
        Assert.Equal(q[1].X, flat[1].X, Eps);
        // f=0 时 A 与 F 同点、B 与 C 同点（切点落到上缘角上）：上缘整条 + 两条竖边收成四边形
        Assert.Equal(200, flat[2].X, Eps);
        Assert.Equal(60, flat[2].Y, Eps);
        Assert.Equal(0, flat[5].X, Eps);
        Assert.Equal(60, flat[5].Y, Eps);
        Assert.Equal(200, flat[3].X, Eps);
        Assert.Equal(60 + tHead * 80, flat[3].Y, Eps);  // D 右侧 tHead 处
        Assert.Equal(0, flat[4].X, Eps);
        Assert.Equal(60 + tHead * 80, flat[4].Y, Eps);  // E 左侧 tHead 处
    }

    [Fact]
    public void HitPoly_CenterInside_FarOutLeftOut()
    {
        // 原型 T：「多边形命中判定」同款（中心内、远处外），左外加一条对照：顶点序错乱必须红
        var q = PanelLayout3D.PanelQuad(380, 280, 300, 300, 0, 14);
        var cx = (q[0].X + q[2].X) / 2; var cy = (q[0].Y + q[2].Y) / 2;
        Assert.True(PanelLayout3D.HitPoly(cx, cy, q));
        Assert.False(PanelLayout3D.HitPoly(5000, 5000, q));
        Assert.False(PanelLayout3D.HitPoly(q[0].X - 100, cy, q));
    }

    [Theory]
    [InlineData(7, 1, 7)] [InlineData(8, 2, 4)] [InlineData(13, 2, 7)] [InlineData(14, 2, 7)]
    public void ColsRows_MatchPrototypeRule(int count, int cols, int rows)
    {
        // 原型 T：「colsOf/rowsOf 双列规则」
        Assert.Equal(cols, PanelLayout3D.ColsOf(count));
        Assert.Equal(rows, PanelLayout3D.RowsOf(count));
    }

    [Fact]
    public void ClampPanelCenterY_HugsRowButStaysInArea()
    {
        // 原型栈 600/留白 10、子盘 ch=254：允许域 [137,463]；rowY=300 原样
        Assert.Equal(300, PanelLayout3D.ClampPanelCenterY(300, 254, 0, 600), Eps);
        Assert.Equal(463, PanelLayout3D.ClampPanelCenterY(560, 254, 0, 600), Eps);
        Assert.Equal(137, PanelLayout3D.ClampPanelCenterY(20, 254, 0, 600), Eps);
    }

    [Fact]
    public void RowQuadAt_ToolRow_MatchesPrototypeParameters()
    {
        // 先用整数矩形把 t 换算钉死（t=(headH+index·rowH)/panelH；矩形上所有值精确，行号错一档必红）
        var rect = PanelLayout3D.PanelQuad(100, 100, 200, 80, 0, 0);
        var exact = PanelLayout3D.RowQuadAt(rect, 80, 10, 20, 2, 0.92, 0.998);
        Assert.Equal(60 + 0.625 * 80, exact[0].Y, Eps);
        Assert.Equal(60 + 0.875 * 80, exact[2].Y, Eps);
        Assert.Equal(0 + 0.92 * 200, exact[0].X, Eps);
        Assert.Equal(0 + 0.998 * 200, exact[1].X, Eps);
        // 原型「工具行」接线冒烟：MW=320/HEAD=30/RH=34/8 组→mH=316，i=1，tilt=14。
        // 上一版教训：tilt≠0 时左缘与 92% 列位点的 y 不同，Expected 取左缘插值是测试自错非实现错（CenterZones 注释同款病，留档）。
        var q = PanelLayout3D.PanelQuad(355, 300, 320, 316, 0, 14);
        var band = PanelLayout3D.RowQuadAt(q, 316, 30, 34, 1, 0.92, 0.998);
        Assert.True(band[0].Y < band[2].Y);
        Assert.True(band[1].X > band[0].X);
        Assert.True(band[0].Y > q[0].Y);
    }
}
