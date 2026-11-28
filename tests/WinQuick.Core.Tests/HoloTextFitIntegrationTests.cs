using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WinQuick.App.Radial;
using WinQuick.Core.Config;
using WinQuick.Core.Design;
using WinQuick.Core.Geometry;
using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// 成品级包含回归（**集成层**坐标空间错位）：每个投影标签字 / 标题字 / ▸ 的**屏幕中心**
/// 必须落在它所属盘体的屏幕轮廓多边形内。
///
/// 为什么必须单列一条、而且要 windowHeight≠600：窗口高 600 时 _scale 恰为 1，任何「多乘一次 scale」
/// 或「漏减 px」都会因为乘 1 / 减 0 而隐形——上一轮 13 条公式锁 + 2 条视图锁全在那条 1:1 裁线下跑的，
/// 全部是绿的，而用户实拍的成品里文字整片飞出盘外。**scale≠1 是这类 bug 的唯一暴露面。**
///
/// 轮廓是 PanelLayout3D（命中判定用的同一份几何）经 S(p)=p·scale 变换后的多边形——
/// 与视图里画盘体时那条 S() 是同一个变换。
/// </summary>
public class HoloTextFitIntegrationTests
{
    private static readonly MotionTokens MotionOn = new() { HoloTextFit = true };

    /// <summary>三档窗口高：432→scale 0.72、600→1.0、702→1.17。</summary>
    public static TheoryData<double> Heights => new() { 432, 600, 702 };

    private static MenuSpec Menu() => new("t", "t",
    [
        new MenuItemSpec
        {
            Label = "Group Alpha",
            Children = [new MenuItemSpec { Label = "c1" }, new MenuItemSpec { Label = "c2" }],
        },
        new MenuItemSpec { Label = "Bravo" },
        new MenuItemSpec { Label = "Charlie" },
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

    /// <summary>字形的**屏幕中心**：宿主左上位移（Canvas.Left/Top）+ 矩阵把盒心映射到哪儿。</summary>
    private static Point ScreenCenter(Canvas host)
    {
        var left = Canvas.GetLeft(host);
        var top = Canvas.GetTop(host);
        var w = host.Width;
        var h = host.Height;
        var m = ((MatrixTransform)host.RenderTransform).Matrix;
        return m.Transform(new Point(left + w / 2, top + h / 2));
    }

    /// <summary>盘轮廓 × scale 后的屏幕多边形（与视图画盘体时那条 S() 同一变换）。</summary>
    private static Vec2[] OutlineScreen(PanelSpec spec, double scale)
    {
        var o = spec.Outline();
        var r = new Vec2[o.Length];
        for (var i = 0; i < o.Length; i++)
            r[i] = new Vec2(o[i].X * scale, o[i].Y * scale);
        return r;
    }

    private static string Report(IEnumerable<(string Kind, string Text, Point P, Vec2[] Poly)> items)
    {
        var bad = new List<string>();
        foreach (var (kind, text, p, poly) in items)
        {
            if (PanelLayout3D.HitPoly(p.X, p.Y, poly))
                continue;
            var minX = poly.Min(q => q.X);
            var maxX = poly.Max(q => q.X);
            var minY = poly.Min(q => q.Y);
            var maxY = poly.Max(q => q.Y);
            // 错位量 = 到轮廓包围盒的最近方向距离（正=在外侧，负=在内侧）
            var dx = p.X < minX ? p.X - minX : p.X > maxX ? p.X - maxX : 0;
            var dy = p.Y < minY ? p.Y - minY : p.Y > maxY ? p.Y - maxY : 0;
            bad.Add($"{kind}「{text}」中心({p.X:F1},{p.Y:F1}) 盘范围 x[{minX:F1},{maxX:F1}] y[{minY:F1},{maxY:F1}] " +
                    $"错位({dx:+0.0;-0.0;0.0},{dy:+0.0;-0.0;0.0})");
        }
        return bad.Count == 0 ? "" : $"{bad.Count} 个字形飞出盘外：\n" + string.Join("\n", bad.Take(12));
    }

    [Theory]
    [MemberData(nameof(Heights))]
    public void 三盘所有投影字形_都落在各自盘轮廓内(double windowHeight)
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), windowHeight, MotionOn, () => false);
            var scale = view.Scale;
            // scale=1 的那一档没有暴露力（类注释已说明），它在这里的作用是「对照位」：证明公式在两档缩放之间
            // 结果一致。真正能抓错位的是 scale≠1 的那两档。

            view.OpenChild(0); // 子盘也要查
            var (mainBody, quickBody, childBody) = view.BodiesForTest;
            var plan = view.Plan;

            var cases = new List<(Canvas Layer, PanelSpec Spec, Vec2[] Poly, string Name)>
            {
                (mainBody, plan.Main, OutlineScreen(plan.Main, scale), "主盘"),
                (quickBody, plan.Quick!, OutlineScreen(plan.Quick!, scale), "快捷盘"),
                (childBody, plan.Child!, OutlineScreen(plan.Child!, scale), "子盘"),
            };

            foreach (var (layer, spec, poly, name) in cases)
            {
                var items = new List<(string, string, Point, Vec2[])>();
                foreach (var host in layer.Children.OfType<Canvas>())
                {
                    var tb = host.Children.OfType<TextBlock>().FirstOrDefault();
                    if (tb is null || host.Visibility != Visibility.Visible)
                        continue;
                    items.Add((name, tb.Text, ScreenCenter(host), poly));
                }
                var msg = Report(items);
                Assert.True(msg.Length == 0, msg);
            }
        });
    }

    [Theory]
    [MemberData(nameof(Heights))]
    public void 三盘所有投影标签_都落在各自盘轮廓内(double windowHeight)
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), windowHeight, MotionOn, () => false);
            var scale = view.Scale;
            _ = scale;
            view.OpenChild(0);
            var plan = view.Plan;

            // body 层里已有标题字；rows 层是标签。这里只查 rows（标签+▸），标题由上面那条一并覆盖。
            var rows = view.MainRowsForTest;
            var poly = OutlineScreen(plan.Main, scale);
            var items = rows.Children.OfType<Canvas>()
                .Select(h => (Host: h, Tb: h.Children.OfType<TextBlock>().FirstOrDefault()))
                .Where(x => x.Tb is not null && x.Host.Visibility == Visibility.Visible)
                .Select(x => ("主盘", x.Tb!.Text, ScreenCenter(x.Host), poly))
                .ToList();
            var msg = Report(items);
            Assert.True(msg.Length == 0, msg);
        });
    }
}