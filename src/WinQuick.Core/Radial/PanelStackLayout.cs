using System.Linq;
using WinQuick.Core.Geometry;

namespace WinQuick.Core.Radial;

/// <summary>
/// 面板堆的面（命中语义）。层序=渲染层序：Child 最上。
/// Quick=分屏布局的快捷盘（单盘布局无此面）。
/// </summary>
public enum PanelFace
{
    Main,
    Quick,
    Child,
}

/// <summary>
/// 单个面板的布局规格。单位=像素、坐标由 App 传入（与原型 stack 本地系同构，产品分层窗口平移即可）。
///
/// SplitColumns 只对子盘为 true（>7 项双列是原型挑定版行为；主盘/快捷盘即使 12 项仍单列竖排——
/// 对应原型 layout a 的观察：buildFlat 主盘行带不做列切分）。
/// </summary>
public sealed record PanelSpec(
    double CenterX, double CenterY, double Width, int Count, double RowHeight, double Depth, double TiltDeg, bool SplitColumns)
{
    /// <summary>题带高（原型 HEAD=30）——挑定档初值，R3 令牌化后由 App 传真实值。</summary>
    public const double HeadHeight = 30;

    /// <summary>底部留白（原型高度公式尾 +14）。</summary>
    public const double BottomPad = 14;

    public int Columns => SplitColumns ? PanelLayout3D.ColsOf(Count) : 1;
    public int Rows => (int)Math.Ceiling(Count / (double)Columns);
    public double Height => HeadHeight + Rows * RowHeight + BottomPad;

    public Vec2[] Outline() => PanelLayout3D.PanelQuad(CenterX, CenterY, Width, Height, Depth, TiltDeg);

    /// <summary>
    /// 条目 index 的行带四边形。双列列序与原型 renderChildFlat 逐式：col=floor(i/rows)、row=i%rows；
    /// 单列（含非 SplitColumns 面板）row=index。
    /// </summary>
    public Vec2[] RowQuad(int index, double x0, double x1)
    {
        var row = Columns == 2 ? index % Rows : index;
        return PanelLayout3D.RowBandQuad(Outline(), (HeadHeight + row * RowHeight) / Height, (HeadHeight + (row + 1) * RowHeight) / Height, x0, x1);
    }
}

/// <summary>整盘计划：三面的规格快照（App 渲染层只消费，不自己算）。</summary>
public sealed record PanelStackPlan(PanelSpec Main, PanelSpec? Quick, PanelSpec? Child)
{
    /// <summary>主盘行带内缩（原型 buildFlat：0.02..0.98）。</summary>
    public Vec2[] MainRowQuad(int i) => Main.RowQuad(i, 0.02, 0.98);

    public Vec2[] QuickRowQuad(int i) => Quick!.RowQuad(i, 0.02, 0.98);

    /// <summary>子盘行带内缩（原型 renderChildFlat：双列 [col·0.5+0.02,(col+1)·0.5-0.02]，单列 [0.03,0.97]）。</summary>
    public Vec2[] ChildRowQuad(int i)
    {
        var c = Child!;
        if (c.Columns == 2)
        {
            var col = i / c.Rows;
            return c.RowQuad(i, col * 0.5 + 0.02, (col + 1) * 0.5 - 0.02);
        }
        return c.RowQuad(i, 0.03, 0.97);
    }
}

/// <summary>命中解析（纯函数）：点→(面,条目号)。渲染层序优先：Child→Quick→Main。</summary>
public static class PanelStackHit
{
    /// <summary>
    /// 题带/面板缝/底部留白都不落在任何行带 → null（原型语义：非行区不改悬停）。
    /// 为什么逐行 HitPoly 而不是解析式反投影：行数小（≤13），O(rows) 无压力，且与渲染用同一批多边形——
    /// 「点哪个中哪个」和「看到哪个」永远同源，这是 r1 之后所有回归事故（z 序遮挡）的反面教材。
    /// </summary>

    public static (PanelFace Face, int Index)? Resolve(double x, double y, PanelStackPlan plan) =>
        Resolve(x, y, plan, default, default, default);

    /// <summary>视差偏移版命中（r4a）：每面先减去该面在单位系的偏移，再按 Child→Quick→Main
    /// 渲染同序解析。渲染与命中必须消费同一份偏移——「看到哪个」与「点得中哪个」在盘面
    /// 随鼠标平移时依然重合（r1 z 序遮挡事故的反面教材）。</summary>
    public static (PanelFace Face, int Index)? Resolve(double x, double y, PanelStackPlan plan,
        Vec2 mainShift, Vec2 quickShift, Vec2 childShift)
    {
        if (plan.Child is { } child)
        {
            for (var i = 0; i < child.Count; i++)
                if (PanelLayout3D.HitPoly(x - childShift.X, y - childShift.Y, plan.ChildRowQuad(i)))
                    return (PanelFace.Child, i);
        }
        if (plan.Quick is { } quick)
        {
            for (var i = 0; i < quick.Count; i++)
                if (PanelLayout3D.HitPoly(x - quickShift.X, y - quickShift.Y, plan.QuickRowQuad(i)))
                    return (PanelFace.Quick, i);
        }
        for (var i = 0; i < plan.Main.Count; i++)
            if (PanelLayout3D.HitPoly(x - mainShift.X, y - mainShift.Y, plan.MainRowQuad(i)))
                return (PanelFace.Main, i);
        return null;
    }
}

/// <summary>
/// 整盘计划构建器。几何数值逐项对照原型 buildFlat/renderChildFlat：

/// MW=320、RH=34、CW=300、CRH=30、快捷盘宽 190、主盘↔快捷盘缘距 18（原型 QUICK_X=82）、子盘缘隙 8、子盘 z=55、
/// 主盘倾角 +14（快捷盘取其半）、子盘倾角 -16、上下留白 10。
/// 这些是「用户挑定档的原型初值」——R3 令牌化后由 App 传入，默认值必须保持与原型一致。
/// </summary>
public static class PanelStackPlanBuilder
{
    public const double MainWidth = 320;
    public const double MainRowHeight = 34;
    public const double ChildWidth = 300;
    public const double NarrowWidth = 190;
    public const double ChildRowHeight = 30;

    /// <summary>
    /// 主盘↔子盘的**名义缘距**（单位系，沿局部 x 量）。用户 2026-11-26 挑定档 b2（8 单位），
    /// 推翻了本刀之前按原型挑定的 40——观感是「近乎贴边」：切角最近处约 −5.9（负=重叠），
    /// 盘面真的切进去了，只剩落影还盖着，正是用户要的那一档。
    /// 落影余量不够时由 <see cref="FitChild"/> 裁余量、不裁缘距；缘距被压是在「连画布都装不下」时
    /// 的最后一档兜底（详见 FitChild 注释）。
    /// </summary>
    public const double PanelGap = 8;
public const double EdgeGap = 18; // 原型代码为准：QUICK_X=82→右缘 177、主盘左缘 195→缘距 18；原型注释「留 23px/172」是过时手记（r2a-fix2 根因二：注释与代码打架时以代码为准并回填注释）
    public const double AreaPad = 10;

    /// <summary>画布宽（原型 stack 860×600 的 860；与 App 的 HoloPanelView.StackWidthUnits 同值）——FitChild 的右界。</summary>
    public const double StackWidthUnits = 860;

    /// <summary>
    /// 由条数与悬停行生成计划。mainCenterX/centerY/areaH 由 App 传（原型：355/300/600）。
    /// child=(子盘条目数, 主盘行号)：null=未展开。子盘心 x=主盘右缘+PanelGap+盘宽半；

    /// 子盘心 y=悬停行中心经 ClampPanelCenterY 夹取；行中心 y 取主盘右缘 TR..BR 插值（原型
    /// from0=行带右缘中点；「左右缘同 t 等高」是误判——逐角投影下不等高，r2a-fix2 根因修正）。
    /// </summary>
    public static PanelStackPlan Build(
        double mainCenterX, double centerY, double areaH,
        int mainCount, int quickCount = 0, (int Count, int MainRow)? child = null)
    {
        var main = new PanelSpec(mainCenterX, centerY, MainWidth, mainCount, MainRowHeight, 0, PanelLayout3D.MainTiltDeg, false);

        // QQ: quick needs draw-time margin
        PanelSpec? quick = null;
        if (quickCount > 0)
        {
            var qx = mainCenterX - (MainWidth + NarrowWidth) / 2 - EdgeGap;
            quick = new PanelSpec(qx, centerY, NarrowWidth, quickCount, MainRowHeight, 0, PanelLayout3D.MainTiltDeg / 2, false);
        }

        PanelSpec? childSpec = null;
        if (child is { } c)
        {
            // 恒单列（任务 #23）：挑定档原型是「>7 项走双列」，但真实菜单是长英文标签
            //（「SPG16xx Firmware Downloader」），双列把每列的标签空间压到约 100 单位——截断正是
            // 任务 #23 报的「显示不全」（用户 2026-11-25 验收＝无截断）。所以计划层不再启用双列：
            // 高盘走 Height 的既有公式（14 项→30+14·30+14=464<600），纵向由 ClampPanelCenterY 夹住。
            // RowQuad/ChildRowQuad 的双列通用能力保留（列序映射有单测），只是计划层不再产出双列。
            const double cw = ChildWidth;
            var ch = PanelSpec.HeadHeight + c.Count * ChildRowHeight + PanelSpec.BottomPad;
            var t = (PanelSpec.HeadHeight + (c.MainRow + 0.5) * MainRowHeight) / main.Height;

            var mo = main.Outline(); // 行中心 y=主盘右缘 TR..BR 按 t 插值（原型 from0 取行带右缘中点；
            var rowY = mo[1].Y + (mo[2].Y - mo[1].Y) * t; // tilt≠0 左右缘同 t 不等高，朴素中心式会漂 ~3px——r2a-fix2 根因三）
            var cy = PanelLayout3D.ClampPanelCenterY(rowY, ch, 0, areaH);
            var px = mainCenterX + MainWidth / 2 + PanelGap + cw / 2;
            childSpec = new PanelSpec(px, cy, cw, c.Count, ChildRowHeight, PanelLayout3D.ChildDepth, PanelLayout3D.ChildTiltDeg, SplitColumns: false);
        }

        return new PanelStackPlan(main, quick, childSpec);
    }

    /// <summary>
    /// 让子盘连同「落影+视差」余量留在画布内（r4d 审查修复）。双列子盘（&gt;7 项）按投影右缘到 873，
    /// 超出 860 的画布约 13 个单位：盘体被窗口右缘裁掉一截，三层落影的右侧整段落到窗外；
    /// 贴着底行的子盘下缘同理（纵向夹取用的是未投影的半高，没算近大远小的放大）。
    /// 原型落影档的 childGap 是 −10，正是为了让子盘连影子不越界。这里不写死间距，
    /// 而是「放不下才挪刚好够的量」——单列子盘本来就放得下，位置不变。
    /// 余量由 App 按令牌算（最大落影偏移×子盘增益 + 视差幅度），计划层不认识令牌。
    /// 投影相对盘心（PanelQuad：px+dx·s），挪多少盘缘就挪多少，一次到位、不必迭代。
    ///
    /// 返回额（out 参数）是**这套几何下实际能给的余量**——被夹到「盘体全进画布」或「缘距下限」时，
    /// 传入的 reserve 已经给不满了（子盘右缘/落影右缘部分出画，可接受观感）。
    /// 不给 out 的话调用方无从知道「余量被削了」，会把越界误当成 bug 去追。
    ///
    /// 横向与纵向是**两种优先级**（b2 挑定后的取舍，2026-11-26）：
    /// 横向——**先保缘距、后裁余量**。旧序是「余量一起算进越界量、直接挪盘」，与 PanelGap=8 叠起来
    ///   会把缘距整段吃掉（子盘被推到贴着主盘，用户挑的「近乎贴边」就成了「没了边」）。现在的阶梯：
    ///   一、余量够：不动；二、余量不够但盘体放得下：只裁传入的 reserve（裁到 0 为止），盘体一个单位都不挪；
    ///   三、连盘体都放不下：才挪盘体自身越界的那部分。左移还多一条下限——子盘投影左缘不得越过
    ///   主盘投影右缘 − <see cref="PanelGap"/>：再往左就是把子盘压进主盘，那比「缘距略窄」更糟。
    /// 纵向——**余量优先**：子盘上下没有相邻的盘，上移只消掉自身的越界，不会碰任何缘距；
    ///   反过来若按横向那套「余量让位」，贴底行的子盘会带着 23 单位的落影整段落到画布外。
    ///   所以纵向仍是旧序：余量不够就上移刚好够，阶梯与 b2 之前一致。
    /// </summary>
    public static PanelStackPlan FitChild(PanelStackPlan plan, double areaH,
        double reserveRight = 0, double reserveBottom = 0) =>
        FitChild(plan, areaH, reserveRight, reserveBottom, out _, out _);

    /// <inheritdoc cref="FitChild(PanelStackPlan,double,double,double)"/>
    /// <param name="grantedRight">右向余量实际给到多少（= 盘体右缘到画布右界的剩余空间，≤ reserveRight）。</param>
    /// <param name="grantedBottom">下向余量实际给到多少（≤ reserveBottom）。</param>
    public static PanelStackPlan FitChild(PanelStackPlan plan, double areaH,
        double reserveRight, double reserveBottom, out double grantedRight, out double grantedBottom)
    {
        grantedRight = reserveRight;
        grantedBottom = reserveBottom;
        if (plan.Child is not { } child)
            return plan;
        var outline = child.Outline();
        var maxX = outline.Max(p => p.X);
        var maxY = outline.Max(p => p.Y);
        var bodyOverX = maxX - StackWidthUnits;   // 盘体自身横向越界量（>0 才真出画布）
        // 横向：盘体放得下就只裁余量（裁到 0 为止），盘体一个单位都不挪——缘距原样保留
        grantedRight = Math.Max(0, Math.Min(reserveRight, StackWidthUnits - maxX));
        var moveX = Math.Max(0, bodyOverX);
        if (moveX > 0)
        {
            var mainRight = plan.Main.Outline().Max(p => p.X);
            var rightIdx = 0;
            for (var i = 1; i < outline.Length; i++)
                if (outline[i].X > outline[rightIdx].X)
                    rightIdx = i;
            var gapLimit = outline[rightIdx].X - (mainRight - PanelGap); // 这个右缘点能左移的上限
            // 缘距下限优先于「完全放得下」：宁可让盘体右缘（不带落影）留一点在画布外，
            // 也不把子盘压进主盘。实测默认档（3 项/13 项子盘）都够用，这一步只在极端时生效。
            if (moveX > gapLimit)
                moveX = Math.Max(0, gapLimit);
        }
        // 纵向：余量一起算进越界量（旧序）——子盘上下没有相邻盘，上移不碰任何缘距
        var moveY = Math.Max(0, maxY + reserveBottom - areaH);
        if (moveX <= 0 && moveY <= 0)
            return plan; // 一、装得下
        grantedRight = Math.Max(0, StackWidthUnits - (maxX - moveX));
        grantedBottom = Math.Max(0, areaH - (maxY - moveY));
        return plan with
        {
            Child = child with
            {
                CenterX = child.CenterX - moveX,
                CenterY = child.CenterY - moveY,
            },
        };
    }

    /// <summary>
    /// 整堆左向收纳（任务 #22）：快捷盘贴着主盘左侧，按挑定档的位置算，左缘投影本来就落在画布外
    /// （tilt=7° 使左缘更近、再放大 ~1.3%，左缘约 −14 单位），窗口直接把快捷盘左边一整条裁掉。
    /// 与 FitChild 同一思路——**放不下才挪刚好够**：挑定的 qx/EdgeGap 常量一个都不动，只在越界时
    /// 把三面整体右移 shortfall，主盘与快捷盘之间、子盘与主盘之间的缘距原样保持。
    ///
    /// 子盘跟着一起平移：它本来的右/下夹取是按旧的整体位置定的，右移后「放得下」的判定要重新算——
    /// 所以返回值一律再过一遍 FitChild（右移 shrink 之后 overX 恰好变小 shrink，不会被误判成放得下）。
    /// 余量（视差+安全边距）由 App 按令牌算：计划层不认识令牌。
    /// </summary>
    public static PanelStackPlan FitLeft(PanelStackPlan plan, double areaH, double reserveLeft = 0)
    {
        if (plan.Quick is not { } quick)
            return plan;
        // 视差会把盘整体左移，所以「看得见」的左界要比 0 再往右让出满幅——与右/下同理
        var shortfall = reserveLeft - quick.Outline().Min(p => p.X);
        if (shortfall <= 0)
            return plan;
        var moved = plan with
        {
            Main = plan.Main with { CenterX = plan.Main.CenterX + shortfall },
            Quick = quick with { CenterX = quick.CenterX + shortfall },
            Child = plan.Child is { } child ? child with { CenterX = child.CenterX + shortfall } : null,
        };
        // 右缘被推出去的情况交给现有的右向夹取消化（它们按新的整体位置重算）。
        // FitChild 的横向只收「盘体不进画布」、纵向收「盘体+余量不进画布」——本来横向就在画布里的子盘
        // 横向**一个单位都不挪**：这里若按「横向余量不足」去挪，整堆右移多少就把子盘往回推多少，收纳白干。
        return FitChildVertical(moved, areaH, 0);
    }

    /// <summary>FitLeft 专用：整堆右移后重算子盘位置。**横向回到「盘体进画布」这条**（整堆右移量为正时
        /// 子盘更靠右，可能真出画布——实测 3 项档右缘 840.98→860.22）；既不放任越界、也不按「余量不足」
        /// 往回推。纵向照 FitChild 的原样（余量一起算）。</summary>
        private static PanelStackPlan FitChildVertical(PanelStackPlan plan, double areaH, double reserveBottom)
        {
            if (plan.Child is not { } child)
                return plan;
            var outline = child.Outline();
            var moveX = Math.Max(0, outline.Max(p => p.X) - StackWidthUnits);
            var moveY = Math.Max(0, outline.Max(p => p.Y) + reserveBottom - areaH);
            if (moveX <= 0 && moveY <= 0)
                return plan;
            return plan with
            {
                Child = child with { CenterX = child.CenterX - moveX, CenterY = child.CenterY - moveY },
            };
        }
}

