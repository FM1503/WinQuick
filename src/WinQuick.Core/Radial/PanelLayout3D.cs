using WinQuick.Core.Geometry;

namespace WinQuick.Core.Radial;

/// <summary>
/// 全息面板堆的布局数学（docs/specs/radial-holo-panels.md S2 路线：「3D 数学算投影、2D 图形画结果」）。
///
/// 本类只算不画：输入面板世界参数与条目表，输出屏幕多边形；App 侧拿结果拼 Path、命中判定用它。
/// 逐式对照 preview/holo-panels-preview.html 的 panelQuad/rowBandQuad/chamferQuad/hitPoly/colsOf/rowsOf——
/// 原型是观感挑定版，两份实现不再共享代码，观感一致全靠公式一致，所以单测打的是原型 selfCheck 的同款数值。
///
/// 符号约定（原型注释里反号坑踩过，别再反）：正 z = 近（透视系数 >1）；tiltDeg 正角 = 右缘转向远处，同 CSS rotateY(θ>0)。
/// </summary>
public static class PanelLayout3D
{
    /// <summary>相机焦距（原型 CAMF=900）。透视强度属观感参数——用户说「近大远小再猛点」时先想改它（将来令牌化在调用侧喂入）。</summary>
    public const double CameraFocal = 900;

    /// <summary>子盘默认深度（原型 z=55，主盘 z=0）。</summary>
    public const double ChildDepth = 55;

    /// <summary>默认倾角组（原型 state.tiltM=14 / tiltC 反角 -16）。默认值必须与原型初值一致，否则用户挑的和实现的不是一回事。</summary>
    public const double MainTiltDeg = 14;
    public const double ChildTiltDeg = -16;

/// <summary>近大远小系数：z 越大越近、系数越大；z 趋近 CameraFocal 时发散。</summary>
    /// 实际纵深上限 ChildDepth=55 距奇点约 16 倍余量——将来加大纵深先在此加防御或改正交投影（r1 审查 P2 处置）。
    public static double PerspectiveScale(double z) => CameraFocal / (CameraFocal - z);

    /// <summary>
    /// 面板四边形投影。顶点序 TL,TR,BR,BL 是契约——行带取左右列、切角绕行、命中多边形都按这个序。
    /// </summary>
    public static Vec2[] PanelQuad(double px, double py, double w, double h, double z, double tiltDeg)
    {
        var r = tiltDeg * Math.PI / 180.0;
        var hw = w / 2.0;
        // 端点深度=面板深度 ∓ 半宽在视线方向上的投影：tilt>0 时左缘转近、右缘转远（同 CSS rotateY(θ>0)）
        var zR = z - hw * Math.Sin(r);
        var zL = z + hw * Math.Sin(r);
        var corners = new (double dx, double dy, double dz)[]
        {
            (-hw, -h / 2.0, zL), (hw, -h / 2.0, zR), (hw, h / 2.0, zR), (-hw, h / 2.0, zL),
        };
        var quad = new Vec2[4];
        for (var i = 0; i < 4; i++)
        {
            var (dx, dy, dz) = corners[i];
            var s = PerspectiveScale(dz);
            quad[i] = new Vec2(px + dx * s, py + dy * s);
        }
        return quad;
    }

    /// <summary>
    /// 行带小四边形：已投影面板上取纵向 [t0,t1]、横向 [x0,x1]（0..1，题带/行距比例由调用方换算）。
    ///
    /// 为什么在投影后的四边形上插值、而不是先切世界行再投影：同一 dz 的投影对点是等比线性，两种次序在
    /// 左右列上逐点相等——但只有前者保持「顶点序=屏幕多边形」这条契约（原型 rowBandQuad 同式）。
    /// </summary>
    public static Vec2[] RowBandQuad(Vec2[] quad, double t0, double t1, double x0, double x1)
    {
        static Vec2 Lerp(Vec2 a, Vec2 b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        Vec2 Edge(double t, double x)
        {
            var left = Lerp(quad[0], quad[3], t);   // 左列 TL→BL
            var right = Lerp(quad[1], quad[2], t);  // 右列 TR→BR
            return Lerp(left, right, x);
        }
        return [Edge(t0, x0), Edge(t0, x1), Edge(t1, x1), Edge(t1, x0)];
    }

    /// <summary>
    /// 盘体切角比例（原型 chamferF=5%）。盘体（ChamferQuad）与题带（HeadBandQuad）**必须共用同一 f**——
    /// 各自写死一个数，两边一旦不同步，题带外沿就不再落在盘体边界上，又变回「四角溢出盘体」的老样子（任务 #20）。
    /// </summary>
    public const double ChamferF = 0.05;

    /// <summary>
    /// 切角八边形（M4/AW 的轮廓语言）：每个角用两个切点代替尖角。
    ///
    /// 为什么切角只用在描边、行带仍走原四边形：RowBandQuad 按四顶点参数化取行，换成八边形行带会塌成
/// 窄条——preview/holo-panels-preview.html 头注坑表与 AGENTS.md §3.5 同款记录，别再踩。f=0 原样返回（非切角档）。
    /// </summary>
    public static Vec2[] ChamferQuad(Vec2[] quad, double f)
    {
        if (f <= 0) return quad;
        static Vec2 Lerp(Vec2 a, Vec2 b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        return
        [
            Lerp(quad[0], quad[1], f), Lerp(quad[1], quad[0], f),
            Lerp(quad[1], quad[2], f), Lerp(quad[2], quad[1], f),
            Lerp(quad[2], quad[3], f), Lerp(quad[3], quad[2], f),
            Lerp(quad[3], quad[0], f), Lerp(quad[0], quad[3], f),
        ];
    }

    /// <summary>
    /// 题带六边形：与倒角盘体（ChamferQuad 同一 f）**逐点贴合**（任务 #20）。
    ///
    /// 「贴合」的定义就是逐点落在盘体边界上：左右外沿取盘体上缘的两个切点（Lerp(TL,TR,f)/Lerp(TR,TL,f)），
    /// 纵向两条侧边落在盘的左右边上，底边与切角下沿共用 CL/CR 两个切点——
    /// 于是题带与盘体之间既不留侧缝、也没有任何一点露到盘体之外（原来用 RowBandQuad 的直角四边形，
    /// 四角悬在切角之外、两侧各空 1.2%）。顶点序沿边界：A 左上外沿、B 右上外沿、C 右下、D 右上切点、
    /// E 左上切点、F 左下，再接回 A。
    ///
    /// 前提 f &lt; tHead（题带底边不能低于切角下沿，否则底角会越过切点、六边形自交）：现有档位恒成立
    /// （主盘题带 30/316≈0.095、最短的 12 项主盘也 ≈0.075，都大于 f=0.05），仍加 clamp 防御——
    /// 将来题带比例调小（或盘体切角调大）时退化成「整条题带」而不是画出一个翻折的多边形。
    /// </summary>
    public static Vec2[] HeadBandQuad(Vec2[] quad, double tHead, double f)
    {
        static Vec2 Lerp(Vec2 a, Vec2 b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        var fEff = Math.Min(Math.Max(f, 0.0), tHead);
        return
        [
            Lerp(quad[0], quad[1], fEff),          // A 左上外沿（盘体上缘 TL 侧切点）
            Lerp(quad[1], quad[0], fEff),          // B 右上外沿（TR 侧切点）
            Lerp(quad[1], quad[2], fEff),          // C 右下（盘体右缘 TR 侧切点）
            Lerp(quad[1], quad[2], tHead),         // D 右侧收口（右缘上、t=tHead 处）
            Lerp(quad[0], quad[3], tHead),         // E 左侧收口（左缘上、t=tHead 处）
            Lerp(quad[0], quad[3], fEff),          // F 左下（盘体左缘 TL 侧切点）
        ];
    }

    /// <summary>列数：>7 项走双列（原型 colsOf——一级 12 项双列是挑定依据）。</summary>
    public static int ColsOf(int count) => count > 7 ? 2 : 1;

    /// <summary>行数：向上取整。</summary>
    public static int RowsOf(int count) => (int)Math.Ceiling(count / (double)ColsOf(count));

    /// <summary>
    /// 点在多边形内（射线奇偶法，原型 hitPoly 同式）。分层窗口的命中根基——
    /// 顶点恰落在射线上的退化行为以原型实测为准不另修，改这里必须同步改 preview 页并让用户复验观感。
    /// </summary>
    public static bool HitPoly(double x, double y, Vec2[] poly)
    {
        var inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            var (xi, yi) = (poly[i].X, poly[i].Y);
            var (xj, yj) = (poly[j].X, poly[j].Y);
            if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi)
                inside = !inside;
        }
        return inside;
    }

    /// <summary>
    /// 子盘纵向夹取：贴悬停行高度、不越可用区上下留白（原型 Math.max(ch/2+10, Math.min(590-ch/2, rowY))
    /// 的参数化：栈高 600/留白 10 换成 areaTop/areaBottom，由 RadialWindow 传真实可用高）。
    /// </summary>
    public static double ClampPanelCenterY(double rowY, double panelH, double areaTop, double areaBottom)
        => Math.Max(areaTop + panelH / 2.0 + 10, Math.Min(areaBottom - panelH / 2.0 - 10, rowY));

    /// <summary>
    /// 条目 index 的行带（题带 headH 之上不算行；t 换算与原型逐式 t=(headH+i·rowH)/panelH）。
    /// 双列的列内缩 x0/x1 由调用方按原型 [col*0.5+0.02,(col+1)*0.5-0.02] 给。
    /// </summary>
    public static Vec2[] RowQuadAt(Vec2[] quad, double panelH, double headH, double rowH, int index, double x0, double x1)

        => RowBandQuad(quad, (headH + index * rowH) / panelH, (headH + (index + 1) * rowH) / panelH, x0, x1);

    /// <summary>四边形逐顶点线性插值（原型 lerpQuad 同式，r4a）：t=0 回 A、t=1 到 B——
    /// q3 生长动画的几何核；端点恒等由单测钉死。</summary>
    public static Vec2[] LerpQuad(Vec2[] a, Vec2[] b, double t)
    {
        var q = new Vec2[4];
        for (var i = 0; i < 4; i++)
            q[i] = new Vec2(a[i].X + (b[i].X - a[i].X) * t, a[i].Y + (b[i].Y - a[i].Y) * t);
        return q;
    }

    /// <summary>多层偏移落影四边形（原型 childShadowQuads 同式，r4a）：第 i 层整体右移 offsets[i]、
    /// 下移 offsets[i]×yFactor（原型 y×0.8）。同形同尺寸只平移——投影近似，纯矢量，不占位图 Effect 预算。</summary>
    public static Vec2[][] ShadowQuads(Vec2[] quad, double[] offsets, double yFactor)
    {
        var layers = new Vec2[offsets.Length][];
        for (var i = 0; i < offsets.Length; i++)
        {
            var o = offsets[i];
            var q = new Vec2[4];
            for (var j = 0; j < 4; j++)
                q[j] = new Vec2(quad[j].X + o, quad[j].Y + o * yFactor);
            layers[i] = q;
        }
        return layers;
    }
}
