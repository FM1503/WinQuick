using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using WinQuick.App.Radial;
using WinQuick.Core.Config;
using WinQuick.Core.Design;
using WinQuick.Core.Geometry;
using WinQuick.Core.Radial;
using WpfPoint = System.Windows.Point;

namespace WinQuick.Core.Tests;

/// <summary>
/// 面板堆视图的行为回归锁（r4b：视差与命中同源偏移、落影偏移；r4c：入场缩放轴心、子盘生长状态机；
/// r4d：生长钩子必摘、休眠透明、子盘不出画布）。
/// 锁的都是「点变换/状态推进」这类可判定的事，不靠看截图——观感归用户，几何与状态归这里；
/// 每条都留了「能红」的判别位，不是恒真。
/// 视图在 STA 线程上构造（WPF 元素的线程约定）。测试进程里没有渲染时钟，
/// 生长用 StepMorph 带时间参数确定性推进；窗口高取 600=StackHeightUnits，scale 恰为 1，坐标不换算。
/// 动画通道只锁「写死的基础值」（预备帧/复位/休眠），不读被时钟驱动的插值——那依赖渲染时钟。
/// </summary>
public class HoloPanelViewTests
{
    private const double WindowHeight = HoloPanelView.StackHeightUnits;
    private static readonly MotionTokens Motion = new();
    private static readonly Func<bool> On = () => true;
    private static readonly Func<bool> Off = () => false;

    /// <summary>两个分组进主盘、三个单例进快捷盘（分屏布局，见 HoloPanelView 构造）。</summary>
    private static MenuSpec Menu() => new("t", "t",
    [
        new MenuItemSpec
        {
            Label = "分组甲",
            Children = [new MenuItemSpec { Label = "子项一" }, new MenuItemSpec { Label = "子项二" }],
        },
        new MenuItemSpec { Label = "分组乙", Children = [new MenuItemSpec { Label = "子项三" }] },
        new MenuItemSpec { Label = "单例一" },
        new MenuItemSpec { Label = "单例二" },
        new MenuItemSpec { Label = "单例三" },
    ]);

    private static void OnSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null)
            ExceptionDispatchInfo.Capture(error).Throw();
    }

    /// <summary>第 faceIndex 个盘面（0=Main 1=Quick 2=Child）的组合变换与其中的入场缩放。</summary>
    private static (TransformGroup Group, ScaleTransform Scale) Face(HoloPanelView view, int faceIndex)
    {
        var group = (TransformGroup)((Canvas)view.Root.Children[faceIndex]).RenderTransform;
        return (group, group.Children.OfType<ScaleTransform>().Single());
    }

    /// <summary>子盘的 body 层（面=body+rows 两层，Children[0] 是 body）。</summary>
    private static Canvas ChildBody(HoloPanelView view) =>
        (Canvas)((Canvas)view.Root.Children[2]).Children[0];

    /// <summary>生长多边形：带 1.4 描边的那一块（c1 起 body 层同时有题带，题带描边是 1）。
    /// 按描边挑而不是按「第一块」——第一块的语义在 c1 之后已经变了。</summary>
    private static Polygon MorphBodyPolygon(HoloPanelView view) =>
        ChildBody(view).Children.OfType<Polygon>().Single(p => p.StrokeThickness == 1.4);

    /// <summary>子盘右/下要给「落影+视差」留的余量**上限**（与 HoloPanelView.ChildReserve 同式，独立再算一遍）。
    /// b2 起它是上限不是硬要求：FitChild 放不下时先裁它。</summary>
    private static (double Right, double Bottom) ChildReserve()
    {
        var shadow = Motion.HoloShadowOffsets.Max() * Motion.HoloShadowChildGain;
        var k = HoloMotion.ParallaxGainAtDepth(PanelLayout3D.ChildDepth);
        return (shadow + Motion.HoloParallaxGain * k * 0.5, shadow * Motion.HoloShadowYFactor + Motion.HoloParallaxGain * 0.5 * 0.5);
    }

    /// <summary>浮点近等：容差 1e-3（逐字矩阵的合成序在前几次布局前可能有 1e-7 级差异，1e-6 会间歇报红），
    /// 失败时把「差多少」打出来（对不上时先看这个数是不是整块字盒偏移）。</summary>
    private static void Near(double expected, double actual)
    {
        if (Math.Abs(expected - actual) > 1e-3)
            throw new Xunit.Sdk.XunitException(
                $"期望 {expected:F6}，实际 {actual:F6}，差 {actual - expected:F6}");
    }

    [Fact]
    public void 入场缩放绕盘自身中心_而非窗口中心或画布包围盒()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            // 主盘/快捷盘的盘心 y 都恰好是 300（=窗口中线），判别不了「窗口中心」——
            // 所以另备一个子盘开着的视图：子盘心贴着被点的行，y≠300，轴心取窗口中心就会偏。
            var instant = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            instant.OpenChild(0);
            var cases = new[]
            {
                (View: view, Index: 0, Spec: view.Plan.Main),
                (View: view, Index: 1, Spec: view.Plan.Quick!),
                (View: instant, Index: 2, Spec: instant.Plan.Child!),
            };
            foreach (var (owner, index, spec) in cases)
            {
                var (group, scale) = Face(owner, index);
                scale.ScaleY = 0.02;
                var c = new WpfPoint(spec.CenterX, spec.CenterY);
                var moved = group.Value.Transform(c);
                Near(c.X, moved.X);
                Near(c.Y, moved.Y); // 盘心是不动点。轴心若取自画布包围盒（Canvas 期望尺寸是子元素累加，跟盘无关）或窗口中心，这里会偏
                var above = group.Value.Transform(new WpfPoint(c.X, c.Y - 100));
                Near(c.Y - 2, above.Y); // 判别位：盘心上方 100px 压到 2px——变换没生效或轴心错都会红
                Near(c.X, above.X);    // 只压纵向，横向不动
            }
        });
    }

    [Fact]
    public void 视差平移与入场缩放叠加_平移量不被缩放吞掉()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            var c = new WpfPoint(view.Plan.Main.CenterX, view.Plan.Main.CenterY);
            view.ApplyParallax(0.9, 0.5);
            var dx = HoloMotion.ParallaxShift(0.9, 0.5, Motion.HoloParallaxGain, 0).X;
            Assert.True(dx < 0, "指针在右侧时主盘应左移（判别位：dx 不能是 0）");
            var (group, scale) = Face(view, 0);
            var shifted = group.Value.Transform(c);
            Near(c.X + dx, shifted.X);
            Near(c.Y, shifted.Y);
            scale.ScaleY = 0.02;
            var shrunk = group.Value.Transform(c);
            Near(c.X + dx, shrunk.X); // 缩放绕盘心，平移原样保留。若平移排在缩放之前，这里会被乘成 0.02 倍
            Near(c.Y, shrunk.Y);
        });
    }

    [Fact]
    public void 视差偏移后_命中按同一份偏移解析()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            var band = view.Plan.MainRowQuad(0);
            // 主盘首行左缘中点再往左 1px：无偏移时落在行外
            var justOutside = new WpfPoint((band[0].X + band[3].X) / 2 - 1, (band[0].Y + band[3].Y) / 2);
            Assert.Null(view.HitTest(justOutside)); // 对照位：无偏移时确实不中（否则拦不住「命中没接偏移」）
            view.ApplyParallax(0.9, 0.5);            // 主盘左移 2.4px，这个点已在行内
            var hit = view.HitTest(justOutside);
            Assert.NotNull(hit);
            Assert.Equal(PanelFace.Main, hit!.Value.Face);
            Assert.Equal(0, hit!.Value.Index);
        });
    }

    [Fact]
    public void 命中偏移_各面取各的_子盘不被主盘的偏移代替()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            var band = view.Plan.ChildRowQuad(0);
            // 判据：探针在子盘行带**左缘外 1px**（纵向取左缘中点）。子盘自己的视差偏移（≈3.87）
            // 够把它拉回行内，主盘的偏移（2.4）不够——命中的若是子盘，说明各面取的是自己的偏移。
            // #23 起子盘宽 300、被右缘夹回后左缘（517）贴着主盘右缘（521），这一侧容不下
            // 「既在子盘外、又在两面之外」的点，所以这里不要求无偏移时命中为 null；
            // 「两种偏移差 1.4」的判别由下面「拉回子盘行内」这一条来承担
            var leftX = band.Min(p => p.X);
            var probe = new WpfPoint(leftX - 1.0, (band[0].Y + band[3].Y) / 2);
            Assert.False(PanelLayout3D.HitPoly(probe.X, probe.Y, band)); // 探针确实在子盘面外
            view.ApplyParallax(0.9, 0.5);
            var hit = view.HitTest(probe);
            Assert.NotNull(hit);
            Assert.Equal(PanelFace.Child, hit!.Value.Face);
            Assert.Equal(0, hit!.Value.Index);
        });
    }

    [Fact]
    public void 落影偏移_主盘按原值_子盘乘近层增益()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            var mainBody = (Canvas)((Canvas)view.Root.Children[0]).Children[0];
            var mainFirst = mainBody.Children.OfType<Polygon>().First(); // body 层画的第一块就是第一层落影
            var mo = view.Plan.Main.Outline();
            var o0 = Motion.HoloShadowOffsets[0];
            Near(mo[0].X + o0, mainFirst.Points[0].X);
            Near(mo[0].Y + o0 * Motion.HoloShadowYFactor, mainFirst.Points[0].Y);

            view.OpenChild(0);
            var childFirst = ChildBody(view).Children.OfType<Polygon>().First();
            var co = view.Plan.Child!.Outline();
            var oc = o0 * Motion.HoloShadowChildGain; // 判别位：子盘近、影子更远——去掉 ×1.5 这组必红
            Near(co[2].X + oc, childFirst.Points[2].X);
            Near(co[2].Y + oc * Motion.HoloShadowYFactor, childFirst.Points[2].Y);
        });
    }

    [Fact]
    public void 子盘盘体留在画布内_余量不足时先裁余量不裁缘距()
    {
        OnSta(() =>
        {
            var big = new MenuSpec("t", "t",
            [
                new MenuItemSpec
                {
                    Label = "大组",
                    Children = Enumerable.Range(1, 13).Select(i => new MenuItemSpec { Label = "子项" + i }).ToList(),
                },
                new MenuItemSpec { Label = "单例" },
            ]);
            var view = HoloPanelView.Build(big, WindowHeight, Motion, motionEnabled: Off);
            view.OpenChild(0);
            var child = view.Plan.Child!;
            // #23：13 项也走单列（宽 300；面板边距由左向收纳把整堆右移补足，宽度不缩）
            Assert.Equal(1, child.Columns);
            Assert.Equal(PanelStackPlanBuilder.ChildWidth, child.Width);
            var outline = child.Outline();
            var (right, bottom) = ChildReserve();
            var granted = view.ChildReserveGrantedForTest;
            // b2（2026-11-26 挑定）：盘体进画布 + **余量按实际给**（旧期望「盘体+满额余量全在画布内」随 PanelGap=8 失效）
            Assert.True(outline.Max(p => p.X) <= HoloPanelView.StackWidthUnits + 1e-9);
            Assert.True(outline.Max(p => p.Y) <= HoloPanelView.StackHeightUnits + 1e-9);
            Assert.True(outline.Max(p => p.X) + granted.X <= HoloPanelView.StackWidthUnits + 1e-9);
            Assert.True(outline.Max(p => p.Y) + granted.Y <= HoloPanelView.StackHeightUnits + 1e-9);
            // 判别位：余量确实被裁过（不裁就通不过上面两条，裁了就一定 < 上限——两端都钉住）
            Assert.True(granted.X < right - 1 || granted.Y < bottom - 1);

            // 缘距没被吃掉：子盘左缘与主盘右缘（同一 y）之差仍是 b2 挑定的 8 单位名义值经透视后的画布距离
            var main = view.Plan.Main.Outline();
            var mainRight = main[1].X;                 // 主盘 TR
            var childLeft = outline[0].X;              // 子盘 TL
            // 名义 8 单位在两个不同倾角/深度的盘缘上放大不同（主盘右缘 s、子盘左缘 s），实测 ≈ 8.5；
            // 这里只钉「落在 b2 的量级」（≤ 12，远小于 40 档的 44.3），两端都是「缘距被夹没」的判别位
            Assert.True(childLeft - mainRight < 14,
                $"缘距实测 {childLeft - mainRight:F2}（b2 应为个位数～十几，40 档是 44.3）");
            Assert.True(childLeft - mainRight > 6,
                $"缘距实测 {childLeft - mainRight:F2}（被夹到贴边/压进主盘，b2 的 8 单位没保住）");

            // 小菜单（2 组 + 3 单例）的子盘：与计划层原始输出相对主盘的位置一致（左向收纳会整堆平移，
            // 所以钉的是相对位置而不是绝对坐标）
            var small = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            small.OpenChild(0);
            var rawSmall = PanelStackPlanBuilder.Build(355, 300, 600, 2, 3, (2, 0));
            // 两管道的构成不同：视图是 FitLeft → FitChild（先整堆右移、再按新位置夹右缘），
            // 单独 FitChild 少了右移，夹回量不同。这里按视图的真实管道独立复算，钉住「与计划层逐位一致」
            var (sr, sb) = ChildReserve();
            var viaLeft = PanelStackPlanBuilder.FitLeft(rawSmall, WindowHeight, Motion.HoloParallaxGain * 0.5 + 2);
            var rawFit = PanelStackPlanBuilder.FitChild(viaLeft, WindowHeight, sr, sb);
            Assert.Equal(rawFit.Child!.CenterX - rawFit.Main.CenterX,
                small.Plan.Child!.CenterX - small.Plan.Main.CenterX, 1e-6);
            Assert.Equal(rawFit.Child.CenterY - rawFit.Main.CenterY,
                small.Plan.Child.CenterY - small.Plan.Main.CenterY, 1e-6);
        });
    }

    [Fact]
    public void 快捷盘左缘_连同视差余量留在画布内()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            // 与 HoloPanelView.LeftReserve 同式（独立再算一遍）：满幅视差 + 2 单位安全边距
            var reserveLeft = Motion.HoloParallaxGain * 0.5 + 2;
            var m = view.Plan.Main;
            var q = view.Plan.Quick!;
            // 判别位：不做左向收纳时快捷盘左缘本就在画布外（tilt=7° 左缘更近、投影放大）
            var raw = PanelStackPlanBuilder.Build(355, 300, 600, 2, 3);
            Assert.True(raw.Quick!.Outline().Min(p => p.X) < 0);
            Assert.True(q.Outline().Min(p => p.X) >= reserveLeft - 1e-9);
            // 整堆右移、缘距不变：主盘与快捷盘的间距仍是挑定档的 MW/2+EdgeGap+NW/2
            Assert.Equal(PanelStackPlanBuilder.MainWidth / 2 + PanelStackPlanBuilder.EdgeGap + PanelStackPlanBuilder.NarrowWidth / 2,
                m.CenterX - q.CenterX, 1e-9);
            Assert.True(m.CenterX > raw.Main.CenterX);
        });
    }

    // ============ 重建后的子盘恢复是「静态」的（用户 2026-11-28：「松开后子盘会重新打开一次」）============

    /// <summary>
    /// 静态开子盘：子盘就位、但**不挂生长钩子**——重排落盘后会重建整份视图，
    /// 恢复若走 OpenChild 就把 240ms 生长动画重放一遍，用户读成「子盘又打开了一次」。
    ///
    /// 判别位是 IsMorphHooked：动效开（On）+ 时长&gt;0 的同一份令牌下，OpenChild 必挂（见上一条生长测例），
    /// 所以这里为 false 只能来自静态路径；把 OpenChildImmediate 改成转调 OpenChild，这条立刻红。
    /// </summary>
    [Fact]
    public void 静态开子盘_子盘就位但不播生长()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            Assert.False(view.IsChildOpen);

            view.OpenChildImmediate(1); // 分组乙（行号 1，菜单原下标 1）
            Assert.True(view.IsChildOpen);
            Assert.Equal(1, view.ChildParentIndex);
            Assert.False(view.IsMorphHooked);
            // 子盘整块已落定：盘体在 body 层（三层落影+倒角盘体+题带），没有 1.4 描边的生长多边形
            var after = ChildBody(view).Children.OfType<Polygon>().ToList();
            Assert.Equal(Motion.HoloShadowOffsets.Length + 2, after.Count);
            Assert.DoesNotContain(after, p => p.StrokeThickness == 1.4);
            // 行也在：子盘的第一行是分组乙的唯一子项
            Assert.Equal("子项三", view.ChildItemAt(0)?.Label);
        });
    }

    /// <summary>
    /// 静态开子盘不改掉**交互式**展开：用户点分组行仍要有生长（挑定的 c1 观感）。
    /// 这条与上一条成对——没有它，把 OpenChild 一起改成静态也照样绿。
    /// </summary>
    [Fact]
    public void 交互式开子盘_仍请求生长_静态入口不改它()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            Assert.True(view.IsMorphHooked);
            Assert.True(view.MorphHeadForTest is not null);
        });
    }

    /// <summary>
    /// 静态开子盘在**动效关**时与交互式那一条同构（瞬现）：两条路在 MotionOn=false 下都落成同一件事，
    /// 静态路径不能因为「不播生长」而顺手改了无障碍下的落定行为。
    /// </summary>
    [Fact]
    public void 静态开子盘_动效关时与交互式同构()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            view.OpenChildImmediate(0);
            Assert.True(view.IsChildOpen);
            Assert.False(view.IsMorphHooked);
            Assert.DoesNotContain(ChildBody(view).Children.OfType<Polygon>(), p => p.StrokeThickness == 1.4);
        });
    }

    /// <summary>
    /// 视差偏移与它的来源指针位是同一对状态：重建视图要靠后者把前者补回去（见 RadialWindow.ApplyHoloCore）。
    /// 指针离窗 / 覆盖层收起时两者必须一起清零——只清偏移会留下一个「已经不在盘上的点」，
    /// 下一次重建按它把偏移补回来，盘就凭空歪着，且没有 MouseMove 会纠正。
    /// </summary>
    [Fact]
    public void 视差状态_偏移与指针位一起成立_清零后不再报告()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            Assert.False(view.TryGetParallax(out _, out _)); // 从未移动过：不该把一张居中的盘按默认指针位摆歪

            view.ApplyParallax(0.8, 0.3);
            Assert.True(view.TryGetParallax(out var x, out var y));
            Near(0.8, x);
            Near(0.3, y);

            view.StopParallax();
            Assert.False(view.TryGetParallax(out _, out _)); // 判别位：只清偏移不清指针位，这条会红

            // 对照：动效关时 ApplyParallax 本就不进，也不该报告「有偏移」
            var off = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            off.ApplyParallax(0.8, 0.3);
            Assert.False(off.TryGetParallax(out _, out _));
        });
    }

    [Fact]
    public void 子盘生长_中途按缓动插值_到位后静置_落定不留生长多边形()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            // 生长中：body 层是「生长盘体（描边 1.4）+ c1 题带（描边 1）」两块；rows 已先就位在另一层
            var grow = MorphBodyPolygon(view);
            Assert.Equal(1.4, grow.StrokeThickness);
            Assert.True(view.IsMorphHooked);

            var from = view.Plan.Main.RowQuad(0, 0.92, 0.998);
            var to = view.Plan.Child!.Outline();
            view.StepMorph(Motion.HoloChildMorphMs / 2);
            // #21：逐帧插值之后套倒角——多边形是 8 个切点，不是 4 个整轮廓角
            Assert.Equal(8, grow.Points.Count);
            // 缓动锁死：半程处是 0.875 而不是 0.5（换成线性 t 必红）。
            // 取右侧切点（ChamferQuad[2]=Lerp(TR,BR,f)）做判别位：它的 x 落在 [TR,BR] 的 x 区间内，
            // 不会被切角改变（上/下缘的切点 x 会被往内拉）
            var mid = PanelLayout3D.LerpQuad(from, to, 0.875);
            var ch = PanelLayout3D.ChamferQuad(mid, PanelLayout3D.ChamferF);
            Near(ch[2].X, grow.Points[2].X);

            view.StepMorph(Motion.HoloChildMorphMs); // 到位：终形钉死，但静置期内不换盘体
            var toCh = PanelLayout3D.ChamferQuad(to, PanelLayout3D.ChamferF);
            Near(toCh[0].X, grow.Points[0].X);
            Near(toCh[2].X, grow.Points[2].X);
            view.StepMorph(Motion.HoloChildMorphMs + Motion.HoloChildHoldMs - 1);
            Assert.True(view.IsMorphHooked);
            Assert.Contains(ChildBody(view).Children.Cast<UIElement>(), o => ReferenceEquals(o, grow));

            view.StepMorph(Motion.HoloChildMorphMs + Motion.HoloChildHoldMs); // 静置结束：落盘体、摘多边形、摘钩
            var after = ChildBody(view).Children.OfType<Polygon>().ToList();
            Assert.Equal(Motion.HoloShadowOffsets.Length + 2, after.Count); // 三层落影+倒角盘体+题带
            Assert.DoesNotContain(after, p => p.StrokeThickness == 1.4);    // 判别位：生长多边形的专属描边不得残留
            // 盘体确已落下（标题字在 body 层）。文字贴合后标题是**逐字**的：每个字装在一个
            // Canvas 宿里（宿带矩阵、字在里面），所以这里找的是「有字形的容器」，不是直接 TextBlock
            Assert.Contains(ChildBody(view).Children.Cast<UIElement>(),
                o => o is TextBlock || (o is Canvas c && c.Children.OfType<TextBlock>().Any()));
            Assert.False(view.IsMorphHooked);
            Assert.Equal(Motion.HoloExitMs, view.ExitMs);
        });
    }

    [Fact]
    public void 生长起点对齐此刻可见的主盘行带()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.ApplyParallax(0.9, 0.8); // 主盘与子盘的视差偏移不同（子盘近、走得更多）
            view.OpenChild(0);
            var main = HoloMotion.ParallaxShift(0.9, 0.8, Motion.HoloParallaxGain, 0);
            var child = HoloMotion.ParallaxShift(0.9, 0.8, Motion.HoloParallaxGain, PanelLayout3D.ChildDepth);
            Assert.True(Math.Abs(main.X - child.X) > 1); // 判别位：两面偏移确实不同，下面的补偿才有意义
            var rowQ = view.Plan.Main.RowQuad(0, 0.92, 0.998);
            var grow = MorphBodyPolygon(view); // c1 起 body 层还有题带，按描边挑生长盘体
            // 多边形挂在子盘面下（随 child 偏移），补偿 (main−child) 之后屏上位置才与主盘行带重合。
            // #21 起多边形画的是套过倒角的切点（8 个），起点行带同样按同一 f 计算
            var rowC = PanelLayout3D.ChamferQuad(rowQ, PanelLayout3D.ChamferF);
            Assert.Equal(rowC.Length, grow.Points.Count);
            for (var i = 0; i < rowC.Length; i++)
            {
                Near(rowC[i].X + main.X - child.X, grow.Points[i].X);
                Near(rowC[i].Y + main.Y - child.Y, grow.Points[i].Y);
            }
        });
    }

    [Fact]
    public void 生长钩子_落定或作废后必摘除()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            Assert.False(view.IsMorphHooked);
            view.OpenChild(0);
            Assert.True(view.IsMorphHooked);
            view.ResetInteraction(); // 覆盖层收起：子盘关、在途生长作废
            Assert.False(view.IsMorphHooked);

            view.OpenChild(0);
            view.CloseChild(); // 右键关闭
            Assert.False(view.IsMorphHooked);

            view.OpenChild(0);
            view.OpenChild(1); // 生长中换分组：旧的作废、新的从新行带起（全程至多一个生长多边形）
            Assert.True(view.IsMorphHooked);
            Assert.Single(ChildBody(view).Children.OfType<Polygon>(), p => p.StrokeThickness == 1.4);
            Assert.Single(ChildBody(view).Children.OfType<Polygon>(), p => p.StrokeThickness == 1.0
                && ReferenceEquals(p, view.MorphHeadForTest)); // c1：题带也至多一块（作废的那块随整盘 Clear 带走）
            view.StepMorph(Motion.HoloChildMorphMs + Motion.HoloChildHoldMs);
            Assert.False(view.IsMorphHooked);
        });
    }

    [Fact]
    public void 文字贴合_标签逐字落在行带内_悬停换色覆盖整行()
    {
        OnSta(() =>
        {
            // 主盘只吃分组项：下面两个分组 → 2 行；快捷盘的单例不进这一层。
            // 两组各带**不同标签**的子项：MenuItemSpec 是 record，两组子项完全相同时值相等，
            // 主盘的成对列表会把其中一组去重掉（踩过一次，表现为「只有一行」）。
            var one = "子项一";   // 子项一
            var two = "子项二";   // 子项二
            var three = "子项三"; // 子项三
            var groupA = "AB";                   // 纯字母：逐字容器可直接按字符拼回校验
            var groupB = "CD";
            var menu = new MenuSpec("t", "t",
            [
                new MenuItemSpec { Label = groupA, Children = [new MenuItemSpec { Label = one }, new MenuItemSpec { Label = two }] },
                new MenuItemSpec { Label = groupB, Children = [new MenuItemSpec { Label = three }] },
                new MenuItemSpec { Label = "X" }, // 单例 → 快捷盘，不进主盘 rows
            ]);
            var view = HoloPanelView.Build(menu, WindowHeight, Motion, motionEnabled: Off);
            var rows = view.MainRowsForTest; // 主盘 rows 层（Root→面→[body,rows]）

            var glyphHosts = rows.Children.OfType<Canvas>()
                .Where(c => c.Children.OfType<TextBlock>().Any()).ToList();
            // 行 0 = "AB"（2 字 + ▸）；行 1 = "CD"（2 字 + ▸）
            Assert.Equal("AB▸", string.Concat(glyphHosts.Take(3).Select(c => ((TextBlock)c.Children[0]).Text)));
            Assert.Equal("CD▸", string.Concat(glyphHosts.Skip(3).Select(c => ((TextBlock)c.Children[0]).Text)));

            // 每个字盒中心必须落在它那一行的投影行带内——「贴合」的最小判据。水平路径做不到这条：
            // 行带是斜的（左右缘不同高），水平字的右端会跑到带外。
            foreach (var (band, slice, row) in new[]
            {
                (view.Plan.MainRowQuad(0), glyphHosts.Take(3).ToList(), 0),
                (view.Plan.MainRowQuad(1), glyphHosts.Skip(3).ToList(), 1),
            })
            {
                Assert.Equal(3, slice.Count);
                for (var i = 0; i < slice.Count; i++)
                {
                    var c = slice[i];
                    var m = ((MatrixTransform)c.RenderTransform).Matrix;
                    var center = m.Transform(new WpfPoint(c.Width / 2, c.Height / 2)); // 变换后盒心 = 投影点
                    Assert.True(PanelLayout3D.HitPoly(center.X, center.Y, band),
                        $"第 {row} 行第 {i} 个字盒中心 ({center.X:F2},{center.Y:F2}) 不在行带内");
                }
            }

            // 悬停：该行**标签字形**全部换色——逐字之后漏掉某个字，那一行就会「底色亮了、字还暗着」。
            // ▸ 不参与（它是行内标记、不是行文字；见 HoloPanelHoverTests 的专项断言）。
            view.SetHover((PanelFace.Main, 0));
            var labelGlyphs = glyphHosts.Take(3).ToList(); // "AB" 的两个字 + 第二行？按行 0 = AB
            Assert.All(labelGlyphs.Take(2), c =>
                Assert.Equal(Colors.White, ((SolidColorBrush)((TextBlock)c.Children[0]).Foreground).Color));
            var arrow = (TextBlock)glyphHosts[2].Children[0];
            Assert.Equal("\u25B8", arrow.Text);
            Assert.NotEqual(Colors.White, ((SolidColorBrush)arrow.Foreground).Color); // ▸ 不跟着白
            // 对照位：没悬停的另一行不变（否则「全都白」也能通过上面那条）
            Assert.All(glyphHosts.Skip(3), c => Assert.NotEqual(Colors.White, ((SolidColorBrush)((TextBlock)c.Children[0]).Foreground).Color));
            view.SetHover(null);
            Assert.All(glyphHosts, c => Assert.NotEqual(Colors.White, ((SolidColorBrush)((TextBlock)c.Children[0]).Foreground).Color));
        });
    }

    [Fact]
    public void 文字贴合开关关闭_整行退回单个水平文本块()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion with { HoloTextFit = false }, motionEnabled: Off);
            var rows = (Canvas)((Canvas)view.Root.Children[0]).Children[1];
            // 关掉之后：每行的标签是一个 TextBlock（不是逐字容器），行数=条目数
            Assert.DoesNotContain(rows.Children.OfType<Canvas>(), c => c.Children.OfType<TextBlock>().Any());
            var labels = rows.Children.OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains("分组甲", labels);
            // 对照位：同样构造但开关打开时走的是逐字路径
            var on = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            var onRows = (Canvas)((Canvas)on.Root.Children[0]).Children[1];
            Assert.Contains(onRows.Children.OfType<Canvas>(), c => c.Children.OfType<TextBlock>().Any());
        });
    }

    [Fact]
    public void 动画通道_预备帧写起始值_复位回静止_休眠置透明()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            var (_, mainScale) = Face(view, 0);
            Near(1.0, mainScale.ScaleY);
            Near(1.0, view.Root.Opacity);

            view.PrepareEntrance();
            Near(Motion.HoloEnterScaleYFrom, mainScale.ScaleY);
            Near(Motion.HoloEnterOpacityFrom, view.Root.Opacity);

            view.ResetAnimationState();
            Near(1.0, mainScale.ScaleY);
            Near(1.0, view.Root.Opacity);

            view.ResetForDormancy(); // 休眠必须透明：停放窗口仍在渲染，留 1 就会在下次挪回屏幕时先闪一帧终态
            Near(0.0, view.Root.Opacity);
        });
    }

    // ================= c1（用户 2026-11-26 挑定）：生长题带逐帧跟随 + 标题淡入 =================

    /// <summary>c1 ①：生长中途的题带顶点 == 对**同一插值四边形**套 HeadBandQuad。
    /// 期望值走产品同一条公式（HoloPanelView.HeadBandForTest → BuildMorphHead），不另抄一份数学。</summary>
    [Fact]
    public void 生长题带_逐帧跟随插值四边形_六顶点等于公式值()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            var spec = view.Plan.Child!;
            Assert.NotNull(view.MorphHeadForTest); // 生长期间题带就在场（c0 是「落定才出现」）
            Assert.Equal(6, view.MorphHeadForTest!.Points.Count); // 六边形，不是直角行带四边形

            // t=0.6（原始进度）：原型自检的第 ④ 条就是这个点
            var raw = 0.6;
            view.StepMorph(Motion.HoloChildMorphMs * raw);
            var from = view.Plan.Main.RowQuad(0, 0.92, 0.998);
            var to = spec.Outline();
            // 几何用缓动后的进度（与 StepMorph 同式）：t=0.6 → e=0.936
            var eased = HoloMotion.EaseOutCubic(raw);
            var quad = PanelLayout3D.LerpQuad(from, to, eased);
            var want = HoloPanelView.HeadBandForTest(quad, spec);
            var got = view.MorphHeadPointsForTest;
            Assert.Equal(6, got.Length);
            for (var i = 0; i < 6; i++)
            {
                Near(want[i].X, got[i].X);
                Near(want[i].Y, got[i].Y);
            }
            // 判别位一：题带没跟着长的话，它会停在终形（=to 的题带）→ 与 want 差出可见距离
            var finalHead = view.StaticChildHeadForTest;
            Assert.True(Math.Abs(finalHead[0].X - got[0].X) > 1,
                "t=0.6 的题带应与终形有可见差（否则这条钉不住「跟着长」）");
            // 判别位二：题带顶点必须真的以六边形的方式落在**插值盘体**的上缘内侧，而不是随便一个六边形
            Assert.True(got[3].Y > got[0].Y, "题带底边在顶边之下（D 点在 A 点下方）");
        });
    }

    /// <summary>c1 ②：标题 α = clamp((progress − 0.4)/0.6, 0, 1) 线性；端点 α(0.4)=0、α(1)=1。</summary>
    [Fact]
    public void 生长标题_从进度04线性淡入_落定全亮()
    {
        OnSta(() =>
        {
            // 纯函数端点（原型 titleAlphaAt 的 c1 分支）
            Near(0.0, HoloPanelView.TitleAlphaAt(0.0));
            Near(0.0, HoloPanelView.TitleAlphaAt(0.4));
            Near(1.0 / 6.0, HoloPanelView.TitleAlphaAt(0.5));
            Near(1.0, HoloPanelView.TitleAlphaAt(1.0));
            Near(1.0, HoloPanelView.TitleAlphaAt(1.5)); // 越界 clamp

            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            var glyphs = view.MorphTitleGlyphsForTest;
            Assert.NotEmpty(glyphs); // 标题字在生长期间就在场（每个字一个 TextBlock，装在带矩阵的宿里）
            Near(0.0, HostOf(glyphs[0]).Opacity); // 起步 α=0

            view.StepMorph(Motion.HoloChildMorphMs * 0.4); // 恰好 0.4：还是 0
            Near(0.0, HostOf(glyphs[0]).Opacity);
            view.StepMorph(Motion.HoloChildMorphMs * 0.7); // (0.7−0.4)/0.6 = 0.5
            Near(0.5, HostOf(glyphs[0]).Opacity);
            // 每个字同步：不许「第一个字亮了、后面的还没」
            Assert.All(glyphs, g => Near(0.5, HostOf(g).Opacity));

            view.StepMorph(Motion.HoloChildMorphMs); // 到位（静置期内）：α=1
            Near(1.0, HostOf(glyphs[0]).Opacity);
        });
    }

    /// <summary>c1 ③：FinishMorph 换静态盘体时题带**逐点重合**——终帧题带顶点 == DrawBody 画的题带顶点。
    /// 两条能红路径：一、FinishMorph 忘了摘生长题带（body 层两块题带，描边加倍）；
    /// 二、生长题带用别的 tHead/chamfer（换盘体那一帧题带跳一下）。</summary>
    [Fact]
    public void 生长落定_题带与静态盘体逐点重合_不留两块()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            var spec = view.Plan.Child!;
            view.StepMorph(Motion.HoloChildMorphMs); // 到位：终形钉死
            var lastMorphHead = view.MorphHeadPointsForTest.ToArray();
            var final = view.StaticChildHeadForTest;
            Assert.Equal(6, lastMorphHead.Length);
            for (var i = 0; i < 6; i++)
            {
                Near(final[i].X, lastMorphHead[i].X);
                Near(final[i].Y, lastMorphHead[i].Y);
            }

            view.StepMorph(Motion.HoloChildMorphMs + Motion.HoloChildHoldMs); // 落定
            Assert.Null(view.MorphHeadForTest);
            var body = ChildBody(view);
            // 落定后 body 层：三层落影 + 倒角盘体 + 题带（=5 块多边形）。按**填充色**挑题带
            //（HeadFill）：描边宽度不够判别——落影的 StrokeThickness 也是 1（Stroke 为 null）
            var polys = body.Children.OfType<Polygon>().ToList();
            Assert.Equal(Motion.HoloShadowOffsets.Length + 2, polys.Count);
            var staticHead = Assert.Single(polys, p => p.Fill == HoloPanelView.HeadFillForTest);
            // 落下的那块题带顶点 == 终帧题带顶点（逐点重合、无跳变）
            Assert.Equal(6, staticHead.Points.Count);
            for (var i = 0; i < 6; i++)
            {
                Near(final[i].X, staticHead.Points[i].X);
                Near(final[i].Y, staticHead.Points[i].Y);
            }
        });
    }

    /// <summary>字所在的宿 Canvas（α 落在它上面）。</summary>
    private static UIElement HostOf(TextBlock glyph) => (UIElement)glyph.Parent;

    // ================= c1 两条 P1 的修复锁（L 级复审 2026-11-26） =================

    /// <summary>
    /// 一、标题**逐帧重排**：任意时刻**每个可见字**的排布点 == 用**当帧题带**（A 点锚 + 6、右界取 B 点）
    /// 算出来的位置；且同一字在 t=0.6 与 t=0 的位置不同（修复前只按 t=0 的题带排一次 → 必红）。
    ///
    /// 位置读的是**排布结果本身**（<see cref="HoloPanelView.MorphTitlePlacesForTest"/>，与渲染同一次 Layout 的产物），
    /// 不从 WPF 元素几何反推——宿主 (Left,Top) 与矩阵 Offset 同源，相加会把落点算两遍。
    /// </summary>
    [Fact]
    public void 生长标题_逐帧按当前题带重排_不是停在t0()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            var spec = view.Plan.Child!;
            var sinTheta = Math.Sin(spec.TiltDeg * Math.PI / 180);
            var hw = spec.Width / 2.0;
            var sLeft = HoloTextFit.S(-hw, spec.Depth, sinTheta);
            var texts = view.MorphTitleGlyphsForTest.Select(g => g.Text).ToArray();
            Assert.NotEmpty(texts);
            // 逐字**分配**宽：视图的 Layout 用的是自己量出来的那一份（含 CJK 整像素取整的内嵌余量），
            // 测试侧再量一次的 FormattedText 会差半个单位——差半个单位，共享边就把下一个字推出去一格。
            var widths = view.MorphTitleWidthsForTest;

            // t=0：题带 = 主盘那条行带，整条落在子盘左侧（右界也在左缘之外）——窄带里一个字都放不下
            var places0 = view.MorphTitlePlacesForTest;
            Assert.Equal(texts.Length, places0.Count);
            var head0 = view.MorphHeadPointsForTest.ToArray();
            var start0 = (head0[0].X + 6 - spec.CenterX) / sLeft;
            Assert.True(start0 < -hw, $"t=0 起点 {start0:F1} 应在子盘左缘 {-hw:F1} 之外（主盘行带整条在左侧）");

            view.StepMorph(Motion.HoloChildMorphMs * 0.6);
            var head = view.MorphHeadPointsForTest;
            // 起点/右界由**当帧题带**的 A、B 点反推（产品同一条 TitleAnchor）；带宽按题带而不是按盘算
            var (labelX0, baselineV, localRight) = HoloPanelView.TitleAnchorForTest(spec, head);
            // 期望值与视图同一条链：先全量投影（_layout 的盘宽守卫），再按**题带右界**裁
            var all = HoloTextFit.Layout(spec.CenterX, spec.CenterY, spec.Width, spec.Height, spec.Depth,
                sinTheta, labelX0, baselineV, texts, widths, iconSkip: 0, overflow: GlyphOverflow.Skip);
            var keep = 0;
            var acc = labelX0;
            while (keep < all.Length)
            {
                acc += widths[keep];
                if (acc > localRight) break;
                keep++;
            }
            var want = all.Take(keep).ToArray();
            Assert.True(want.Length >= 1,
                $"t=0.6 题带至少容得下一个字 | lx={labelX0:F3} right={localRight:F3} hw={hw:F2} w={string.Join(",", widths)} A={head[0].X:F2}");

            var places = view.MorphTitlePlacesForTest;
            Assert.Equal(want.Length, places.Count(p => p.Visible));
            for (var i = 0; i < places.Count; i++)
            {
                if (!places[i].Visible)
                {
                    Assert.True(i >= want.Length, $"第 {i} 字可见但当前题带放不下它（放不下就该 Collapsed）");
                    continue;
                }
                Near(want[i].X, places[i].Place.X);
                Near(want[i].Y, places[i].Place.Y);
                // 每个可见字的投影点都落在当帧题带多边形内（「浮在盘外」的直接判据）
                Assert.True(PanelLayout3D.HitPoly(places[i].Place.X, places[i].Place.Y, head),
                    $"字「{places[i].Text}」中心 ({places[i].Place.X:F2},{places[i].Place.Y:F2}) 不在当帧题带内");
            }

            // 判别位：同一字在两帧位置不同（修复前它永远停在 t=0 的排布上，这条必红）。
            // 首字在 t=0 放不下（题带在盘外），所以拿「t=0.6 的首字」与「t=0 算出来的同一式位置」比。
            var firstWantAt0 = HoloTextFit.Layout(spec.CenterX, spec.CenterY, spec.Width, spec.Height, spec.Depth,
                sinTheta, start0, baselineV, [texts[0]], [widths[0]], iconSkip: 0, overflow: GlyphOverflow.Skip);
            var firstAt06 = places[0].Place;
            Assert.True(firstWantAt0.Length == 0 || Math.Abs(firstAt06.X - firstWantAt0[0].X) > 1,
                "首字在 t=0.6 的位置与 t=0 的题带位置几乎重合——标题没跟着重排");
            Assert.True(localRight > labelX0, $"当帧题带右界 {localRight:F2} 应宽于起点 {labelX0:F2}（t=0.6 已长开）");
        });
    }

    /// <summary>
    /// P2 对位锁（L 级复审）：Skip 档跳过**中间某个字**时，保留下来的排布必须继续与**正确的那个字形**配对。
    /// 旧实现按 `places[i] ↔ glyph i` 对位（数组下标当字序）——首字被跳时整排错一格、末字丢。
    ///
    /// 构造：标题「分组甲」，题带起点**在盘内**（避开「整行在盘左外 → 整行不出」那一档），
    /// 宽度只够第一个字 → Layout 跳过 2 号字（"组"）、保留 0 号（"分"）与之后的 3 号（"甲"）时，
    /// 每个可见字的位置必须等于**它自己**那一格（按 Index 反查），而不是按数组下标顺推。
    /// </summary>
    [Fact]
    public void 生长标题跳过中间字时_保留字与字形按配对对应()
    {
        OnSta(() =>
        {
            // 纯 Core 层：用产品真实的标题排布参数（子盘 spec + 题带中线基线）造样例
            var spec = PanelStackPlanBuilder.Build(355, 300, 600, 2, 3, (2, 0)).Child!;
            var sinTheta = Math.Sin(spec.TiltDeg * Math.PI / 180);
            var hw = spec.Width / 2.0;
            var texts = new[] { "分", "组", "甲" };
            var widths = new[] { 12.5, 12.5, 12.5 };

            // 造一个「起点在盘内、但中间某个字放不下」的题带：这里直接问 Layout（Skip 档），
            // 断言返回的每个排布都带着它**自己的**字序，且排布点 == 该字序那一格。
            var labelX0 = -100.0;                       // 盘内，且留得出「1 号越界、2 号仍落回盘内」的窗口
            var baselineV = -spec.Height / 2 + PanelSpec.HeadHeight / 2 + 1;
            // 样例（**跳过中间字**）：起点 −100、盘半宽 150、三字宽 = 12.5 / 240 / 4。
            //   0 号 −100…−87.5 留下；1 号 −87.5…152.5 右缘越 150 → 出局（推进到 152.5）；
            //   2 号起点已过线 → 也出局。于是只剩 0 号：**恰好是「中间被跳、末字也丢」的那一档**。
            // 这正是 P2 的现场：旧式 places[i]↔glyph[i] 把 places[0] 当第 0 字还侥幸对，一旦前面
            // 多出可见字就整排错格。锁的内容是「不论跳过谁，保留字的 Index 必须与它自己的格子一致」。
            var wideSecond = new[] { widths[0], 240.0, 4.0 };  // 240 出局；推进后第三个只用 4 宽 → 仍在盘内
            var places = HoloTextFit.Layout(spec.CenterX, spec.CenterY, spec.Width, spec.Height, spec.Depth,
                sinTheta, labelX0, baselineV, texts, wideSecond, iconSkip: 0, overflow: GlyphOverflow.Skip);
            // 判别位一：返回比输入短（样例确实丢了字）
            Assert.True(places.Length < texts.Length, "这个样例必须真的跳过某个字（否则锁不到东西）");
                        Assert.DoesNotContain(places, p => p.Index == 1);   // 中间那个确实被跳过
            Assert.Contains(places, p => p.Index == 0);         // 首字保留（旧实现「首字被跳则整排错格」的现场）
            Assert.All(places, p => Assert.True(p.Index is 0 or 2, $"被保留的是第 {p.Index} 字"));

            // 判别位二：每个保留字的排布点 == 按**它自己的字序**从起点累加算出来的那一格
            foreach (var p in places)
            {
                var lx0 = labelX0;
                for (var k = 0; k < p.Index; k++) lx0 += wideSecond[k];
                var lxMid = lx0 + wideSecond[p.Index] / 2;
                var (xc, _) = HoloTextFit.Project(spec.CenterX, spec.CenterY, lxMid, baselineV, spec.Depth, sinTheta);
                Near(xc, p.X);
            }

            // 判别位三：**旧式下标对位会错格**。再给一个「首字出局、后面两字留下」的样例：
            // 起点在盘左之外一个字宽处 → 0 号出局、1/2 号落在盘内。此时返回数组的**下标 0** 是「组」，
            // 拿它去对 glyph[0]（"分"）就整排错一格——按 Index 配对才对得上。
            var skipFirst = new[] { widths[0], widths[1], widths[2] };
            var firstOut = HoloTextFit.Layout(spec.CenterX, spec.CenterY, spec.Width, spec.Height, spec.Depth,
                sinTheta, -hw - widths[0] + 1, baselineV, texts, skipFirst, iconSkip: 0, overflow: GlyphOverflow.Skip);
            Assert.DoesNotContain(firstOut, p => p.Index == 0);   // 首字出局（这正是 P2 的现场）
            Assert.True(firstOut.Length >= 1, "尾字应留下");
            Assert.Equal(1, firstOut[0].Index);                    // 返回数组第 0 个元素属于**第 1 个字**
            Assert.NotEqual(0, firstOut[0].Index);                 // 旧式 places[i]↔glyph[i] 在这里必然错
        });
    }

    /// <summary>P2 附带：根画布 Unloaded（WPF 自己拆树，不经过任何视图方法）也必须摘掉生长钩子。
    /// 旧实现只靠「我们主动走」的路径（ResetInteraction/Rebuild/FinishMorph），拆离旁路会漏。</summary>
    [Fact]
    public void 根画布Unloaded_生长钩子被摘除()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            Assert.True(view.IsMorphHooked);          // 判别位：先确认钩子真的挂上了
            view.Root.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            Assert.False(view.IsMorphHooked);         // 拆离后不再每帧回调
        });
    }

    /// <summary>二、落定**同帧摘宿**：静置期与落定后 body 层只有 DrawBody 那一份标题
    ///（修复前 FinishMorph 不摘生长标题宿，落定后两份粗字叠着）。</summary>
    [Fact]
    public void 落定同帧摘掉生长标题宿_只剩一份()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            var titleCount = view.MorphTitleGlyphsForTest.Count;
            Assert.True(titleCount > 0);
            // 生长中：body 层的字形容器 = 生长标题这一份
            Assert.Equal(titleCount, view.ChildBodyGlyphHostCount);

            view.StepMorph(Motion.HoloChildMorphMs + Motion.HoloChildHoldMs - 1); // 静置末期：仍是一份
            Assert.Equal(titleCount, view.ChildBodyGlyphHostCount);

            view.StepMorph(Motion.HoloChildMorphMs + Motion.HoloChildHoldMs); // 落定
            // 落定后：只剩 DrawBody 的静态标题（字数 == 标题字数，不是 2×）
            Assert.Equal(titleCount, view.ChildBodyGlyphHostCount);
            Assert.Equal("分组甲", view.ChildBodyGlyphText); // 判别位：双份时是「分组甲分组甲」
        });
    }

    /// <summary>三、落定帧**逐字无跳变**：生长到位的最后一帧与 DrawBody 落的静态标题，逐字文本与投影点一致。</summary>
    [Fact]
    public void 落定帧_逐字位置与静态标题重合()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: On);
            view.OpenChild(0);
            var spec = view.Plan.Child!;
            view.StepMorph(Motion.HoloChildMorphMs); // 到位：终形钉死，静置期仍在生长态
            var lastMorphHead = view.MorphHeadPointsForTest.ToArray();
            var morphPlaces = view.MorphTitlePlacesForTest;
            Assert.Equal("分组甲", string.Concat(morphPlaces.Select(p => p.Text)));
            Assert.All(morphPlaces, p => Assert.True(p.Visible, "终形题带能容下整行，三个字都应可见"));

            view.StepMorph(Motion.HoloChildMorphMs + Motion.HoloChildHoldMs); // 落定：换静态盘体
            var staticHosts = ChildBody(view).Children.OfType<Canvas>()
                .Where(c => c.Children.OfType<TextBlock>().Any())
                .ToList();
            Assert.Equal(3, staticHosts.Count); // 三个字各一份（双份会是 6）

            // 期望位置：同一个终形题带 + 产品同一条锚点公式
            var (labelX0, baselineV, localRight) = HoloPanelView.TitleAnchorForTest(spec, lastMorphHead);
            var texts = staticHosts.Select(h => ((TextBlock)h.Children[0]).Text).ToArray();
            var widths = staticHosts.Select(h => GlyphWidth(view, (TextBlock)h.Children[0])).ToArray();
            var want = HoloTextFit.Layout(spec.CenterX, spec.CenterY, spec.Width, spec.Height, spec.Depth,
                Math.Sin(spec.TiltDeg * Math.PI / 180), labelX0, baselineV, texts, widths,
                iconSkip: 0, overflow: GlyphOverflow.Skip, maxLocalX: localRight);
            Assert.Equal(3, want.Length);
            for (var i = 0; i < want.Length; i++)
            {
                // 一、静态宿主的**盒心屏幕位置** == 生长末帧的排布点（同一个终形题带 → 逐字零跳变）。
                // 静态侧读「矩阵对盒心的映射」、生长侧读 Layout 的投影点——两边都是渲染真正用到的量。
                // 不许再读矩阵 Offset：宿主恒在原点，Offset 里含了「盒心补正」那一项，不再是位置本身
                // （曾经按 Offset 判定，正好把「盒心位移两次」的 bug 判成通过）。
                var (cx, cy) = GlyphCenter(staticHosts[i]);
                Near(morphPlaces[i].Place.X, cx / view.Scale);
                Near(morphPlaces[i].Place.Y, cy / view.Scale);
                // 二、与静态路径同一条锚点式算出来的期望值也重合（两边同式 → 逐字相等）
                Near(want[i].X, cx / view.Scale);
                Near(want[i].Y, cy / view.Scale);
            }
        });
    }

    /// <summary>字形宿的盒心（面板坐标）= 矩阵对「宿主原点 + 盒心」的映射。
    /// 宿主恒被钉在 (0,0)，所以盒心在宿主系里就是 (boxW/2, boxH/2)，矩阵把**它**送到投影点。</summary>
    private static (double X, double Y) GlyphCenter(Canvas host)
    {
        var m = ((MatrixTransform)host.RenderTransform).Matrix;
        var p = m.Transform(new WpfPoint(host.Width / 2, host.Height / 2));
        return (p.X, p.Y);
    }
    /// <summary>该字在单位系里的实测宽（与视图测量同参数：字号 12.5、Bold、TitleFont）。</summary>
    private static double GlyphWidth(HoloPanelView view, TextBlock glyph)
    {
        var ft = new FormattedText(
            glyph.Text,
            System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(glyph.FontFamily, FontStyles.Normal, glyph.FontWeight, FontStretches.Normal),
            12.5 * view.Scale,
            Brushes.Black,
            VisualTreeHelper.GetDpi(view.Root).PixelsPerDip);
        return ft.WidthIncludingTrailingWhitespace / view.Scale;
    }

    [Fact]
    public void 关动效时_子盘瞬现不生长_视差守卫生效且退场时长为零()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), WindowHeight, Motion, motionEnabled: Off);
            view.OpenChild(0);
            var polys = ChildBody(view).Children.OfType<Polygon>().ToList();
            Assert.Equal(Motion.HoloShadowOffsets.Length + 2, polys.Count); // 没有生长多边形，直接是完整盘体
            Assert.DoesNotContain(polys, p => p.StrokeThickness == 1.4);
            Assert.False(view.IsMorphHooked);
            Assert.Equal(0, view.ExitMs);
            view.ApplyParallax(0.9, 0.5);
            var band = view.Plan.MainRowQuad(0);
            var justOutside = new WpfPoint((band[0].X + band[3].X) / 2 - 1, (band[0].Y + band[3].Y) / 2);
            // 判别位：动效关时视差守卫必须拦住。拦不住的话盘会左移 2.4px，这个行带左缘外 1px 的点就会命中
            //（动效开的那条「视差偏移后_命中…」正是靠同一个点命中才通过的）。
            Assert.Null(view.HitTest(justOutside));
        });
    }
}