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

namespace WinQuick.Core.Tests;

/// <summary>
/// 悬停换色的**行归属**回归（用户 2026-11-27 实拍：子盘上「悬停选项二、文字白/粗跑到选项一」）。
///
/// 根因：`_rowTextStart`（每行文字在 `_rowTexts` 里的区间前缀和）是**跨三面共用的全局表**，
/// 而 `DrawRows` 每面调用一次、每面末尾又各补一个「末尾哨兵」——三面多出三个条目，
/// 前缀和整体错位，`_rowTextStart[i]` 不再是第 i 行的区间。表现是**底色在正确行、文字在上一行**。
///
/// 为什么必须逐面逐行断言：单看主盘是对的（它排最前、错位量恰好小），
/// 只有「多面同时存在」时才错，而且子盘错得最多（它排在最后）。
/// </summary>
public class HoloPanelHoverTests
{
    public static TheoryData<double> Heights => new() { 432, 600, 702 };

    /// <summary>三组 + 单例：主盘 3 行、快捷盘若干行、子盘 4 行（子盘排在最后，是错位最严重的那一面）。</summary>
    private static MenuSpec Menu() => new("t", "t",
    [
        new MenuItemSpec
        {
            Label = "Alice",
            Children =
            [
                new MenuItemSpec { Label = "x1" }, new MenuItemSpec { Label = "y2" },
                new MenuItemSpec { Label = "z3" }, new MenuItemSpec { Label = "w4" },
            ],
        },
        new MenuItemSpec { Label = "B", Children = [new MenuItemSpec { Label = "b1" }] },
        new MenuItemSpec { Label = "Cy", Children = [new MenuItemSpec { Label = "c1" }] },
        new MenuItemSpec { Label = "QuickOne" },
        new MenuItemSpec { Label = "QuickTwo" },
    ]);

    private static MotionTokens MotionOn() => new() { HoloTextFit = true };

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

    private static Canvas RowsOf(HoloPanelView view, PanelFace face) =>
        (Canvas)((Canvas)view.Root.Children[(int)face]).Children[1];

    /// <summary>把 rows 层的字形宿按所属行带分组（按字形中心 y 归行），不依赖视图内部的索引表——
    /// 那张索引表正是被测对象，拿它当期望值等于自证。</summary>
    private static List<List<Canvas>> GroupByRow(Canvas rows, PanelStackPlan plan, PanelFace face, double scale)
    {
        var hosts = rows.Children.OfType<Canvas>()
            .Where(c => c.Children.OfType<TextBlock>().Any())
            .Where(c => ((TextBlock)c.Children[0]).Text != "\u25B8") // ▸ 不是行文字，另由专门一条断言看
            .ToList();
        var count = face switch
        {
            PanelFace.Main => plan.Main.Count,
            PanelFace.Quick => plan.Quick!.Count,
            _ => plan.Child!.Count,
        };
        var groups = new List<List<Canvas>>();
        for (var i = 0; i < count; i++)
        {
            var band = face switch
            {
                PanelFace.Main => plan.MainRowQuad(i),
                PanelFace.Quick => plan.QuickRowQuad(i),
                _ => plan.ChildRowQuad(i),
            };
            var top = band.Min(p => p.Y) * scale;
            var bottom = band.Max(p => p.Y) * scale;
            groups.Add(hosts.Where(c =>
            {
                var m = ((MatrixTransform)c.RenderTransform).Matrix;
                var center = m.Transform(new Point(c.Width / 2, c.Height / 2));
                return center.Y > top && center.Y < bottom;
            }).ToList());
        }
        return groups;
    }

    private static TextBlock GlyphOf(Canvas host) => (TextBlock)host.Children[0];

    private static bool IsHovered(TextBlock tb) =>
        ((SolidColorBrush)tb.Foreground).Color == Colors.White && tb.FontWeight == FontWeights.Bold;

    /// <summary>
    /// 逐面逐行：悬停第 i 行 → 该行**每一个**标签字形都变成 HoverText+Bold，**其余每一行一个都不许变**。
    /// 旧实现（每面各补哨兵 → 前缀和错位）在这里必红：子盘 i=1 会点亮 i=0 的字。
    /// </summary>
    [Theory]
    [MemberData(nameof(Heights))]
    public void 逐面逐行_悬停点亮且只点亮该行(double windowHeight)
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), windowHeight, MotionOn(), () => false);
            view.OpenChild(0);   // 子盘在场——用户报的就是这一面
            var scale = view.Scale;
            var plan = view.Plan;

            foreach (var face in new[] { PanelFace.Main, PanelFace.Quick, PanelFace.Child })
            {
                var rows = RowsOf(view, face);
                var perRow = GroupByRow(rows, plan, face, scale);
                Assert.All(perRow, g => Assert.NotEmpty(g)); // 判别位：每行都得有字，否则下面的断言是空的

                for (var hovered = 0; hovered < perRow.Count; hovered++)
                {
                    view.SetHover((face, hovered));

                    // 一、悬停行：全部字形变白加粗
                    foreach (var host in perRow[hovered])
                        Assert.True(IsHovered(GlyphOf(host)),
                            $"{face}[{hovered}] 的字「{GlyphOf(host).Text}」没被点亮");

                    // 二、其余行：一个都不许点亮（旧实现在这里会报出「悬停 2、亮了 1」）
                    for (var other = 0; other < perRow.Count; other++)
                    {
                        if (other == hovered)
                            continue;
                        foreach (var host in perRow[other])
                            Assert.False(IsHovered(GlyphOf(host)),
                                $"悬停 {face}[{hovered}] 时，{face}[{other}] 的字「{GlyphOf(host).Text}」被点亮了（错行）");
                    }
                }

                view.SetHover(null);
                foreach (var host in perRow.SelectMany(g => g))
                    Assert.False(IsHovered(GlyphOf(host)), "清空悬停后必须全部复原");
            }
        });
    }

    /// <summary>
    /// 契约：每行文字区间表必须恰好是「行数 + 1」。这条防**再次漂移**——
    /// 前缀和一旦多/少条目，上一条会报「错行」，而这条直接指出是哪张表失衡。
    /// </summary>
    [Theory]
    [MemberData(nameof(Heights))]
    public void 行文字区间表条目数_恒为行数加一(double windowHeight)
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), windowHeight, MotionOn(), () => false);
            view.OpenChild(0);
            Assert.Equal(view.RowFillCountForTest + 1, view.RowTextRangeCountForTest);
            // 判别位：三面都在场时旧实现多出 2~3 个条目（每面各补一次哨兵）
            Assert.True(view.RowFillCountForTest >= 3, "需要三面都有行才能暴露「每面各补哨兵」的漂移");
        });
    }

    /// <summary>▸ 是行内标记、不是行文字：不该进悬停换色集合。</summary>
    [Fact]
    public void 悬停变色集合_不含指示符Arrow()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), 600, MotionOn(), () => false);
            var rows = view.MainRowsForTest;
            var arrow = rows.Children.OfType<Canvas>()
                .Select(c => c.Children.OfType<TextBlock>().FirstOrDefault())
                .First(t => t is not null && t.Text == "\u25B8");
            view.SetHover((PanelFace.Main, 0));
            Assert.NotEqual(Colors.White, ((SolidColorBrush)arrow.Foreground).Color);
        });
    }

    /// <summary>行填充矩形与行仍一一对应（同一次改动动过 _rowFills / _rowMap，顺手锁住）。</summary>
    [Fact]
    public void 行填充矩形与行一一对应_悬停只点亮一行()
    {
        OnSta(() =>
        {
            var view = HoloPanelView.Build(Menu(), 600, MotionOn(), () => false);
            var fills = view.MainRowsForTest.Children.OfType<Polygon>().ToList();
            Assert.Equal(view.Plan.Main.Count, fills.Count);
            for (var i = 0; i < view.Plan.Main.Count; i++)
            {
                view.SetHover((PanelFace.Main, i));
                var lit = fills.Select(p => !ReferenceEquals(p.Fill, Brushes.Transparent)).ToList();
                Assert.Single(lit, x => x);
                Assert.Equal(i, lit.IndexOf(true));
            }
        });
    }
}