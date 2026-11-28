using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using WinQuick.App.Interop;
using WinQuick.Core.Config;
using WinQuick.Core.Design;
using WinQuick.Core.Geometry;
using WinQuick.Core.Radial;

namespace WinQuick.App.Radial;

/// <summary>
/// 全息面板堆呈现（docs/specs/radial-holo-panels.md）。与轮盘 RadialRingView 并列的独立路径——
/// RadialWindow 在顶层接缝分流（R2c：RebuildForSkin 入口/命中 switch/悬停计时），本类不画任何扇区。
///
/// 单位系=原型 stack 860×600（PanelStackPlan 的钉值体系），视图只乘 scale=窗口高/600。
/// 数学层（r2a，20 条回归锁）是唯一几何真源：这里不做任何「看着差不多」的坐标判断——
/// r2a 三轮教训（逐角投影当整体缩放/注释与代码打架）全源于私自换算，此规则是防复发。
///
/// 三条红线（均为用户决定或 spec 边界，勿「顺手改进」）：
/// 一、无任何连接线/关联标示（c/q 两轮实操整体否决）；
/// 二、不用 Effect/位图阴影（M0 实测分层窗口无 bitmap effect 预算）——悬浮感由
///     r4b 的纯矢量三层偏移多边形（原型 childShadowQuads 做法，用户裁决 2026-11-24）
///     加白盘×压暗桌面对比构成「离桌面」；
/// 三、编辑态/长按/拖拽不在本批（spec §2-5 后续单），分流层负责不进本类的编辑入口。
/// </summary>
public sealed class HoloPanelView
{
    public const double StackWidthUnits = 860;
    public const double StackHeightUnits = 600;

    /// <summary>M4 白金常量表——逐值对照 preview/holo-panels-preview.html 的 --m4 变量（R3 起并入 tokens/skins，
    /// 在那之前改任何一色都要回原型比对并经用户实操确认，不许自由发挥）。</summary>
    private static readonly Brush PanelFill = Frozen(Color.FromRgb(0xEE, 0xF1, 0xF5));
    private static readonly Brush PanelStroke = Frozen(Color.FromArgb(0xD9, 0xA9, 0xB4, 0xC3));
    private static readonly Brush HeadFill = Frozen(Color.FromArgb(0xD9, 0xCD, 0xD5, 0xE1));
    private static readonly Brush HeadStroke = Frozen(Color.FromRgb(0xB9, 0xC2, 0xCF));
    private static readonly Brush TextBrush = Frozen(Color.FromRgb(0x2F, 0x37, 0x43));
    private static readonly Brush TitleBrush = Frozen(Color.FromRgb(0x47, 0x50, 0x5E));
    private static readonly Brush SubBrush = Frozen(Color.FromRgb(0x7E, 0x88, 0x96));
    private static readonly Brush HoverFill = Frozen(Color.FromArgb(0xE0, 0x4A, 0x9D, 0xEC));
    private static readonly Brush HoverText = Frozen(Colors.White);
    private static readonly Brush IconCircle = Frozen(Color.FromRgb(0x8B, 0x93, 0xA3));

    private static readonly FontFamily UiFont = new("Microsoft YaHei UI, Segoe UI");
    private static readonly FontFamily TitleFont = new("Microsoft YaHei UI Light, Microsoft YaHei UI, Segoe UI");

    private static Brush Frozen(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private readonly double _scale;
    private readonly MotionTokens _motion;
    private readonly bool _motionEnabled;
    /// <summary>落影色=原型 childShadowQuads 的 rgba(8,12,20,α)，单层 α 走令牌（三层叠加近似高斯）。</summary>
    private readonly Brush _shadowFill;
    // r4b 分盘双层：body（落影+盘体+题带+标题字）在下，rows（行填充+图标+标签+▸）在上——
    // r4c 子盘「生长」时盘体要在文字已就位后再落到其下，不动 Children 索引（原型 placeBodyUnderRows
    // 的教训改成结构解决）。
    private readonly Canvas _mainFace = new();
    private readonly Canvas _quickFace = new();
    private readonly Canvas _childFace = new();
    private readonly Canvas _mainBody = new();
    private readonly Canvas _quickBody = new();
    private readonly Canvas _childBody = new();
    private readonly Canvas _mainRows = new();
    private readonly Canvas _quickRows = new();
    private readonly Canvas _childRows = new();
    private readonly TranslateTransform _mainShiftT = new();
    private readonly TranslateTransform _quickShiftT = new();
    private readonly TranslateTransform _childShiftT = new();
    // 视差偏移（单位系）：渲染侧（×scale 进 TranslateTransform）与命中侧（进 PanelStackHit.Resolve
    // 偏移重载）消费同一份值——「看着哪个」与「点得中哪个」随盘移动也不脱钩（r4a 契约）。
    private Vec2 _mainShift;
    private Vec2 _quickShift;
    private Vec2 _childShift;
    private readonly List<MenuItemSpec> _main = [];
    private readonly List<MenuItemSpec> _quick = [];
    // 原 menu.Items 索引：启动链 payload=[原索引(,子索引)] 由上层按索引树解析动作；
    // 拆分列表的行号≠原索引（快捷盘尤甚），映射必须在这里、渲染层不带语义（r2c-c1a1）
    private readonly List<int> _mainIdx = [];
    private readonly List<int> _quickIdx = [];
    private List<Polygon> _rowFills = [];
    private List<TextBlock> _rowTexts = [];
    private List<(PanelFace Face, int Index)> _rowMap = [];
    private PanelStackPlan _plan = null!;
    private int? _childParent;
    private (PanelFace Face, int Index)? _hover;

    public Canvas Root { get; }

    public PanelStackPlan Plan => _plan;
    public double Scale => _scale;
    public bool IsChildOpen => _childParent is not null;
    public int? ChildParentIndex => _childParent;
    public int MainItemCount => _main.Count;
    public int QuickItemCount => _quick.Count;

    /// <summary>面上第 i 条目回 menu.Items 的原索引。Child 面不可调用（子项索引=组内序号，
    /// 父索引经 ChildParentIndex+Main 映射，见 RadialWindow.HandleHoloClick）——误用即抛，
    /// 防「全脸通用映射」的想当然接线（r2c-c1b/c1a1 审查 P2 处置；参数名归因同步改正）。</summary>
    public int MenuIndex(PanelFace face, int i) => face switch
    {
        PanelFace.Main => _mainIdx[i],
        PanelFace.Quick => _quickIdx[i],
        _ => throw new ArgumentOutOfRangeException(nameof(face)),
    };

    private HoloPanelView(Canvas root, MenuSpec menu, double windowHeight,
        MotionTokens motion, bool motionEnabled)
    {
        Root = root;
        _scale = windowHeight / StackHeightUnits;
        _motion = motion;
        _motionEnabled = motionEnabled;
        _shadowFill = Frozen(Color.FromArgb(
            (byte)Math.Round(Math.Clamp(motion.HoloShadowLayerAlpha, 0.0, 1.0) * 255.0), 8, 12, 20));
        // 分屏布局（原型 layout b=用户挑定版）：分组进主盘、未分组进快捷盘，顺序保持 menus.json 原序
        for (var i = 0; i < menu.Items.Count; i++)
        {
            var item = menu.Items[i];
            if (item.Children.Count > 0)
            {
                _main.Add(item);
                _mainIdx.Add(i);
            }
            else
            {
                _quick.Add(item);
                _quickIdx.Add(i);
            }
        }
    }

    public static HoloPanelView Build(MenuSpec menu, double windowHeight, MotionTokens motion,
        bool motionEnabled, Canvas? reuse = null)
    {
        var root = reuse ?? new Canvas();
        root.Children.Clear();
        root.Width = StackWidthUnits * windowHeight / StackHeightUnits;
        root.Height = windowHeight;
        // Transparent 才可命中（与轮盘同契约）：盘外区域也收得到指针
        root.Background = Brushes.Transparent;
        var view = new HoloPanelView(root, menu, windowHeight, motion, motionEnabled);
        view.AssembleFaces();
        view.Rebuild();
        return view;
    }

    /// <summary>装配盘面（r4b）：面=body+rows 两层画布+各自的视差平移变换；面叠放序=深度序
    /// Main→Quick→Child（子盘的落影压在主盘上，正是「浮在上层」的语义）。</summary>
    private void AssembleFaces()
    {
        _mainFace.Children.Add(_mainBody);
        _mainFace.Children.Add(_mainRows);
        _mainFace.RenderTransform = _mainShiftT;
        _quickFace.Children.Add(_quickBody);
        _quickFace.Children.Add(_quickRows);
        _quickFace.RenderTransform = _quickShiftT;
        _childFace.Children.Add(_childBody);
        _childFace.Children.Add(_childRows);
        _childFace.RenderTransform = _childShiftT;
        Root.Children.Add(_mainFace);
        Root.Children.Add(_quickFace);
        Root.Children.Add(_childFace);
    }

    /// <summary>屏幕点→单位系（先减该面视差偏移）→计划层命中。渲染不做第二次几何判断。</summary>
    public (PanelFace Face, int Index)? HitTest(Point screen) =>
        PanelStackHit.Resolve(screen.X / _scale, screen.Y / _scale, _plan, _mainShift, _quickShift, _childShift);

    public void SetHover((PanelFace Face, int Index)? target)
    {
        _hover = target;
        ApplyHover();
    }

    /// <summary>展开指定主盘分组的子盘；重复展开同组不重建（防悬停抖动）。
    /// r4c 的生长动画在这里接线（先 rows 后 body）；本批仍是瞬现。</summary>
    public void OpenChild(int mainIndex)
    {
        if (mainIndex < 0 || mainIndex >= _main.Count)
            return;
        if (_main[mainIndex].Children.Count == 0)
            return;
        if (_childParent == mainIndex)
            return;
        _childParent = mainIndex;
        Rebuild();
    }

    public void CloseChild()
    {
        if (_childParent is null)
            return;
        _childParent = null;
        Rebuild();
    }

    public MenuItemSpec? ItemAt((PanelFace Face, int Index) hit) => hit.Face switch
    {
        PanelFace.Main => _main[hit.Index],
        PanelFace.Quick => _quick[hit.Index],
        PanelFace.Child => _childParent is { } p ? _main[p].Children[hit.Index] : null,
        _ => null,
    };

    public void ResetInteraction()
    {
        _childParent = null;
        _hover = null;
        StopParallax();
        Rebuild();
    }

    /// <summary>D 视差跟随（r4b）：normX/normY=整窗归一指针位（原型 frame() 取整个视口，
    /// RadialWindow 传窗口尺寸）。公式/方向/深度增益在 HoloMotion（r4a 单测钉死）；
    /// 动效关或 gain≤0 时本路不进。</summary>
    public void ApplyParallax(double normX, double normY)
    {
        if (!_motionEnabled || _motion.HoloParallaxGain <= 0)
            return;
        var gain = _motion.HoloParallaxGain;
        var sm = HoloMotion.ParallaxShift(normX, normY, gain, 0);
        _mainShift = new Vec2(sm.X, sm.Y);
        _quickShift = _mainShift; // 快捷盘与主盘同为 z=0 深度（PanelStackPlanBuilder 钉值），偏移同值
        var sc = HoloMotion.ParallaxShift(normX, normY, gain, PanelLayout3D.ChildDepth);
        _childShift = new Vec2(sc.X, sc.Y);
        _mainShiftT.X = _mainShift.X * _scale;
        _mainShiftT.Y = _mainShift.Y * _scale;
        _quickShiftT.X = _quickShift.X * _scale;
        _quickShiftT.Y = _quickShift.Y * _scale;
        _childShiftT.X = _childShift.X * _scale;
        _childShiftT.Y = _childShift.Y * _scale;
    }

    /// <summary>视差偏移清零：指针离窗/覆盖层收起都要调——跨唤出路径留着旧偏移，
    /// 下次首帧指针与盘面就错位（渲染与命中的落值同源，见 HitTest）。</summary>
    public void StopParallax()
    {
        _mainShift = default;
        _quickShift = default;
        _childShift = default;
        _mainShiftT.X = 0;
        _mainShiftT.Y = 0;
        _quickShiftT.X = 0;
        _quickShiftT.Y = 0;
        _childShiftT.X = 0;
        _childShiftT.Y = 0;
    }

    /// <summary>整建（≤30 元素+每盘三层落影；原型 renderChildFlat 同款做法。每帧重建是 M6
    /// 否决的贵路，动效阶段只做属性级更新——Rebuild 只在展开/收起/换肤时发生）。</summary>
    private void Rebuild()
    {
        _mainBody.Children.Clear();
        _mainRows.Children.Clear();
        _quickBody.Children.Clear();
        _quickRows.Children.Clear();
        _childBody.Children.Clear();
        _childRows.Children.Clear();
        _rowFills = [];
        _rowTexts = [];
        _rowMap = [];

        _plan = BuildPlan();
        DrawPanel(PanelFace.Main, _plan.Main, _main, "SYSTEM MENU");
        if (_plan.Quick is { } quick)
            DrawPanel(PanelFace.Quick, quick, _quick, "QUICK");
        if (_plan.Child is { } child && _childParent is { } ci)
            DrawPanel(PanelFace.Child, child, AsList(_main[ci].Children), _main[ci].Label);
        ApplyHover();
    }

    private static List<MenuItemSpec> AsList(IReadOnlyList<MenuItemSpec> src)
    {
        var list = new List<MenuItemSpec>(src.Count);
        foreach (var item in src)
            list.Add(item);
        return list;
    }

    private PanelStackPlan BuildPlan()
    {
        (int Count, int MainRow)? child = null;
        if (_childParent is { } ci)
            child = (_main[ci].Children.Count, ci);
        return PanelStackPlanBuilder.Build(355, 300, 600, _main.Count, _quick.Count, child);
    }

    private void DrawPanel(PanelFace face, PanelSpec spec, IReadOnlyList<MenuItemSpec> items,
        string title)
    {
        var body = face switch
        {
            PanelFace.Main => _mainBody,
            PanelFace.Quick => _quickBody,
            _ => _childBody,
        };
        var rows = face switch
        {
            PanelFace.Main => _mainRows,
            PanelFace.Quick => _quickRows,
            _ => _childRows,
        };

        var outline = spec.Outline();

        // C 矢量三层落影（r4b，用户裁决 2026-11-24）：同形四边形逐层右下偏移、三层半透明
        // 叠加近似高斯投影——原型 childShadowQuads 同款画法（纯 Polygon，不违反 M0
        // 「无位图 Effect 预算」结论）。子盘（z=ChildDepth 近层）偏移再乘子盘增益：越近的盘
        // 投得越大，深度从影子就能读出来。
        var srcOffsets = _motion.HoloShadowOffsets;
        var layerGain = face == PanelFace.Child ? _motion.HoloShadowChildGain : 1.0;
        var offsets = new double[srcOffsets.Length];
        for (var i = 0; i < srcOffsets.Length; i++)
            offsets[i] = srcOffsets[i] * layerGain;
        foreach (var shadow in PanelLayout3D.ShadowQuads(outline, offsets, _motion.HoloShadowYFactor))
            AddPolygon(body, shadow, _shadowFill, null);

        AddPolygon(body, PanelLayout3D.ChamferQuad(outline, 0.05), PanelFill, PanelStroke);
        // 题带：原型 headBand 取头高比例 0.012..0.988 内缩
        var head = PanelLayout3D.RowBandQuad(outline, 0,
            PanelSpec.HeadHeight / spec.Height, 0.012, 0.988);
        AddPolygon(body, head, HeadFill, HeadStroke);
        AddText(body, title, outline[0].X + 6, outline[0].Y + 3, 12.5,
            TitleBrush, FontWeights.Bold, TitleFont, 120);

        for (var i = 0; i < items.Count && i < spec.Count; i++)
        {
            var band = RowQuadFor(face, i);
            var midY = (band[0].Y + band[1].Y + band[2].Y + band[3].Y) / 4;

            var fill = new Polygon { Fill = Brushes.Transparent, Stroke = null, StrokeThickness = 0 };
            foreach (var p in band)
                fill.Points.Add(S(p));
            rows.Children.Add(fill);
            _rowFills.Add(fill);
            _rowMap.Add((face, i));

            // 图标：真图标（ShellIcons，像素按 scale 取）缺位时 M4 圆形首字（原型 CSS 版语汇——
            // flat 档无图标是原型简化，产品按用户熟悉的 M4 完整版走，R3 令牌化时一并正源）
            var item = items[i];
            var iconPx = (int)(24 * _scale + 0.5);
            var bitmap = ShellIcons.GetScaled(item.IconPath, iconPx);
            var iconLeft = band[0].X + 8;
            if (bitmap is not null)
            {
                var img = new Image
                {
                    Source = bitmap,
                    Width = 24 * _scale,
                    Height = 24 * _scale,
                };
                var pos = S(new Vec2(iconLeft, midY - 12));
                Canvas.SetLeft(img, pos.X);
                Canvas.SetTop(img, pos.Y);
                rows.Children.Add(img);
            }
            else
            {
                var circle = new Ellipse { Width = 24 * _scale, Height = 24 * _scale, Fill = IconCircle };
                var pos = S(new Vec2(iconLeft, midY - 12));
                Canvas.SetLeft(circle, pos.X);
                Canvas.SetTop(circle, pos.Y);
                rows.Children.Add(circle);
                var initial = item.Label.Length > 0 ? item.Label[..1] : "?";
                AddText(rows, initial, iconLeft + 6, midY - 9, 12,
                    HoverText, FontWeights.SemiBold, UiFont, 14);
            }

            var labelX = band[0].X + 38;
            var label = AddText(rows, item.Label, labelX, midY - 11, 15,
                TextBrush, FontWeights.SemiBold, UiFont, 150);
            _rowTexts.Add(label);

            // 只有主盘的分组项才有下一层：快捷盘/子盘再画指示就是死标
            if (face == PanelFace.Main && item.Children.Count > 0)
                AddText(rows, "▸", band[1].X - 16, midY - 8, 11,
                    SubBrush, FontWeights.Normal, UiFont, 12);
        }
    }

    private Vec2[] RowQuadFor(PanelFace face, int i) => face switch
    {
        PanelFace.Main => _plan.MainRowQuad(i),
        PanelFace.Quick => _plan.QuickRowQuad(i),
        PanelFace.Child => _plan.ChildRowQuad(i),
        _ => [],
    };

    /// <summary>悬停只改属性、不重建——整建会换掉指针下的元素，悬停高频下表现为闪烁。</summary>
    private void ApplyHover()
    {
        for (var i = 0; i < _rowFills.Count; i++)
        {
            var on = _hover.HasValue && _rowMap[i] == _hover.Value;
            _rowFills[i].Fill = on ? HoverFill : Brushes.Transparent;
            _rowTexts[i].Foreground = on ? HoverText : TextBrush;
            _rowTexts[i].FontWeight = on ? FontWeights.Bold : FontWeights.SemiBold;
        }
    }

    private Point S(Vec2 v) => new(v.X * _scale, v.Y * _scale);

    private void AddPolygon(Canvas into, Vec2[] pts, Brush fill, Brush? stroke,
        double strokeThickness = 1)
    {
        var poly = new Polygon { Fill = fill, Stroke = stroke, StrokeThickness = strokeThickness };
        foreach (var p in pts)
            poly.Points.Add(S(p));
        into.Children.Add(poly);
    }

    /// <summary>文字尺寸与坐标都按单位系传入、这里统一乘 scale：乘一处，不散落到各调用点。</summary>
    private TextBlock AddText(Canvas into, string text, double xUnit, double yUnit, double pxUnit,
        Brush brush, FontWeight weight, FontFamily family, double maxWidthUnit)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = pxUnit * _scale,
            Foreground = brush,
            FontWeight = weight,
            FontFamily = family,
            MaxWidth = maxWidthUnit * _scale,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Canvas.SetLeft(tb, xUnit * _scale);
        Canvas.SetTop(tb, yUnit * _scale);
        into.Children.Add(tb);
        return tb;
    }
}
