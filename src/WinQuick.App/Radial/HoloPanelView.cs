using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using WinQuick.App.Design;
using WinQuick.App.Interop;
using WinQuick.Core.Config;
using WinQuick.Core.Design;
using WinQuick.Core.Geometry;
using WinQuick.Core.Motion;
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

    /// <summary>拖拽源行：与悬停同一组色相（蓝底白字），只把不透明度压到 70%——「被拿起来了、
    /// 还没落下」。同色相的确定性理由见 SetDragSource 注释（不新造视觉值，免回原型重挑）。</summary>
    private static readonly Brush DragSourceFill = Frozen(Color.FromArgb(0xB3, 0x4A, 0x9D, 0xEC));
    private static readonly Brush DragSourceText = HoverText;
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
    private readonly Func<bool> _motionOn;
    /// <summary>文字贴合开关（令牌 motion.holoTextFit，docs/changes/radial-holo-panels-textfit-impl.md）：
    /// 关=整条退回原来的水平排版（DrawRows 旧路径原样保留），不参与任何投影。
    /// 直接从 _motion 取、不再经构造参数：MotionTokens 本来就传进来了，多开一个入参只是多一条能传错的路
    /// （过渡期那个 textFit 参数让「开关真源」有两个，已在收口时删掉）。</summary>
    private bool TextFit => _motion.HoloTextFit;
    // 实时取、不缓存：运行期切动画开关在面板堆态立即生效（此前是构造期快照，要到下次重建才生效；r4d 审查 P2）。
    private bool MotionOn => _motionOn();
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

    /// <summary>测试接缝（InternalsVisibleTo）：主盘行层。层级是 Root→面→[body,rows]，
    /// 与测例里手写的 Children[0].Children[1] 是同一处——改名/调整嵌套时这里会先红。</summary>
    internal Canvas MainRowsForTest => _mainRows;

    /// <summary>测试接缝：三个盘的 body 层（标题字宿主在这里）。成品级包含回归要同时查标题与标签，
    /// 两者分居 body/rows，所以两个接缝都得给。</summary>
    internal (Canvas Main, Canvas Quick, Canvas Child) BodiesForTest => (_mainBody, _quickBody, _childBody);

    /// <summary>测试接缝：行数与行文字区间表长度（契约是后者 == 前者 + 1）。</summary>
    internal int RowFillCountForTest => _rowFills.Count;
    internal int RowTextRangeCountForTest => _rowTextStart.Count;
    private readonly Canvas _quickRows = new();
    private readonly Canvas _childRows = new();
    private readonly TranslateTransform _mainShiftT = new();
    private readonly TranslateTransform _quickShiftT = new();
    private readonly TranslateTransform _childShiftT = new();
    // r4c 入场/退场通道：每盘各自 scaleY（原型 .panel transform-origin 是盘自身——整堆缩放
    // 会把三块盘黏到窗口中心，「各自悬浮在空间」的读感就没了）。
    // 缩放轴心用显式 T(−c)·S·T(+c) 钉在盘心，**不用 RenderTransformOrigin**：面画布没有显式尺寸，
    // 而 Canvas 的期望尺寸是「子元素期望尺寸的累加」——它的包围盒跟盘的包围盒毫无关系，
    // 按 (0.5,0.5) 取原点会把缩放轴甩到任意远处（表现为盘从别处飞入/飞出）。
    private readonly TranslateTransform _mainC0 = new();
    private readonly TranslateTransform _mainC1 = new();
    private readonly TranslateTransform _quickC0 = new();
    private readonly TranslateTransform _quickC1 = new();
    private readonly TranslateTransform _childC0 = new();
    private readonly TranslateTransform _childC1 = new();
    private readonly ScaleTransform _mainEnterT = new(1, 1);
    private readonly ScaleTransform _quickEnterT = new(1, 1);
    private readonly ScaleTransform _childEnterT = new(1, 1);
    // 子盘生长（原型 morphChildPoly）：行带终形→子盘终形，逐顶点插值；到位后静置片刻再落盘体并摘钩
    private Polygon? _morphPoly;
    private bool _morphSettled;
    private Vec2[]? _morphFrom;
    private Vec2[]? _morphTo;
    private PanelSpec? _mSpec;
    private string? _mTitle;
    private bool _morphHooked;
    private long _morphT0;
    // c1（2026-11-26 挑定）：题带随生长逐帧跟随、标题字从进度 0.4 起线性淡入
    private Polygon? _morphHead;
    private List<TextBlock> _morphTitleGlyphs = [];
    private bool _morphTitleDrawn;
    private Vec2[] _morphHeadPoints = [];
    private double _morphProgress = 1.0;
    /// <summary>生长标题的排布缓存（L 级复审 P1）：逐帧重排只改各宿的矩阵，不新建元素——每帧新建/删除
    /// WPF 元素在分层窗口里是元素树变更，60 帧下来等于每帧一次小 Rebuild（M6 否决的贵路）。</summary>
    private string[] _morphTitleTexts = [];
    private double[] _morphTitleWidths = [];
    // 视差偏移（单位系）：渲染侧（×scale 进 TranslateTransform）与命中侧（进 PanelStackHit.Resolve
    // 偏移重载）消费同一份值——「看着哪个」与「点得中哪个」随盘移动也不脱钩（r4a 契约）。
    private Vec2 _mainShift;
    private Vec2 _quickShift;
    private Vec2 _childShift;
    /// <summary>视差偏移的来源指针位（整窗归一）。只在视图重建时被读：新视图按它把偏移补回原位，
    /// 免得松手之后整堆先跳回“居中”再等下一次 MouseMove 跳回去（用户可能根本不再动鼠标）。</summary>
    private bool _hasParallax;
    private double _parallaxNormX;
    private double _parallaxNormY;
    private readonly List<MenuItemSpec> _main = [];
    private readonly List<MenuItemSpec> _quick = [];
    // 原 menu.Items 索引：启动链 payload=[原索引(,子索引)] 由上层按索引树解析动作；
    // 拆分列表的行号≠原索引（快捷盘尤甚），映射必须在这里、渲染层不带语义（r2c-c1a1）
    private readonly List<int> _mainIdx = [];
    private readonly List<int> _quickIdx = [];
    private List<Polygon> _rowFills = [];
    private List<TextBlock> _rowTexts = [];
    /// <summary>第 i 行的文字在 _rowTexts 里的区间 [_rowTextStart[i], _rowTextStart[i+1])。
    /// 逐字投影后一行有 N 个 TextBlock，悬停换色按这个前缀和分行，不能假定「一行一个」。</summary>
    private List<int> _rowTextStart = [];
    private List<(PanelFace Face, int Index)> _rowMap = [];
    private PanelStackPlan _plan = null!;
    private int? _childParent;
    private (PanelFace Face, int Index)? _hover;

    /// <summary>编辑态（设置面板开着）下的拖拽源行。只在编辑态成立——非编辑态面板堆没有编辑语义，
    /// 这个字段保持 null，悬停观感与这一刀之前逐字相同。</summary>
    private (PanelFace Face, int Index)? _dragSource;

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
        MotionTokens motion, Func<bool> motionEnabled)
    {
        Root = root;
        _scale = windowHeight / StackHeightUnits;
        _motion = motion;
        _motionOn = motionEnabled;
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

    /// <summary>
    /// 视图离开视觉树时的最后一道防线（M6「不留常驻每帧钩子」）。
    ///
    /// 为什么需要它：`CompositionTarget.Rendering` 是**静态**事件——只要还挂着，回调就会对
    /// 已经脱离树的元素继续每帧跑（每帧都在改矩阵/可见性，等于把整棵孤儿树一直留在内存里）。
    /// 现有路径（ResetInteraction / Rebuild / FinishMorph）覆盖的都是**我们主动走**的那些；
    /// 「换 Content、关窗口、宿主重建」这类**由 WPF 发起**的拆离不经过任何视图方法——那就是旁路。
    /// 这里挂在根画布的 Unloaded 上，走同一条 <see cref="CancelMorph"/>，不新增机制：
    /// 视图若之后又被挂回树上（同实例重挂），OpenChild 仍会重新起生长。
    ///
    /// 已核过的现有覆盖（本轮复核，见 spec §8.2.6）：ApplyHoloCore 换视图前 `_holo?.ResetInteraction()`、
    /// 出面板堆 `_holo.ResetInteraction()`、Hide→FinishHide `ResetInteraction()`、
    /// OverlayController.Dispose 会 `_radial.Close()`——四条都在拆离**之前**主动走。
    /// 这条 Unloaded 只兜「WPF 自己拆」的残余，正常路径下幂等。
    /// </summary>
    private void OnRootUnloaded(object sender, RoutedEventArgs e) => CancelMorph();

    public static HoloPanelView Build(MenuSpec menu, double windowHeight, MotionTokens motion,
        Func<bool> motionEnabled, Canvas? reuse = null)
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
        // 拆离兜底（见 OnRootUnloaded）：先 -= 再 += 保证幂等（复用画布重挂时不会叠第二份）
        root.Unloaded -= view.OnRootUnloaded;
        root.Unloaded += view.OnRootUnloaded;
        return view;
    }

    /// <summary>装配盘面（r4b）：面=body+rows 两层画布+各自的视差平移变换；面叠放序=深度序
    /// Main→Quick→Child（Child 最近、在最上；落影只朝右下落在桌面上，不会压到左边的盘）。
    /// r4c 起 RenderTransform 是「绕盘心缩放+视差平移」的组合：子变换按序作用，
    /// 即 p'=((p−c)·S+c)+shift——缩放围绕盘心，视差平移不被缩放吞掉。</summary>
    private void AssembleFaces()
    {
        _mainFace.Children.Add(_mainBody);
        _mainFace.Children.Add(_mainRows);
        _mainFace.RenderTransform = new TransformGroup { Children = { _mainC0, _mainEnterT, _mainC1, _mainShiftT } };
        _quickFace.Children.Add(_quickBody);
        _quickFace.Children.Add(_quickRows);
        _quickFace.RenderTransform = new TransformGroup { Children = { _quickC0, _quickEnterT, _quickC1, _quickShiftT } };
        _childFace.Children.Add(_childBody);
        _childFace.Children.Add(_childRows);
        _childFace.RenderTransform = new TransformGroup { Children = { _childC0, _childEnterT, _childC1, _childShiftT } };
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

    /// <summary>
    /// 标出拖拽的源行。<paramref name="target"/> 为 null 表示撤掉。
    ///
    /// 为什么复用悬停的两支画笔（而不是新造一个「拖拽中」的颜色）：M4 白金常量表是逐值对照原型
    /// 并经用户实操确认的，随手加一色就得回原型重挑；而这里要表达的只是「这一行正在被拿起来」，
    /// 用同一组对比度足够的白字蓝底已经够辨识。**源行与悬停行重合时仍按悬停画**（见 ApplyHover）——
    /// 那时指针就压在源行上，两种强调叠在一起只会让底色变脏。
    /// </summary>
    public void SetDragSource((PanelFace Face, int Index)? target)
    {
        if (_dragSource == target) return;
        _dragSource = target;
        ApplyHover();
    }

    /// <summary>拖拽源行（测试接缝/诊断：窗口侧复位后据此核对视图真的放下了强调）。</summary>
    public (PanelFace Face, int Index)? DragSource => _dragSource;

    /// <summary>
    /// 某一行的**单位系行带多边形**（已含视差偏移与逐角投影，与命中/渲染同源）。
    /// 窗口侧要用行心：其「按下/松手落点」，它要「这一行的容器」——两边取同一份几何才不会
    /// 出现「判断说换位了、画面没换」这类半截行为。空数组=该面该行不存在。
    /// </summary>
    public Vec2[] RowBand(PanelFace face, int i) => RowQuadFor(face, i);

    /// <summary>展开指定主盘分组的子盘；重复展开同组不重建（防悬停抖动）。
    /// r4c 生长已接线：动效开=从主盘行带展开（见 StartMorph），关=瞬现（spec §2-6）。
    ///
    /// 这个入口是**用户主动展开**（点分组行）的那一条，生长动画是挑定的 c1 观感，不要为了别处
    /// 的需要往这里加开关：菜单重建之后的「恢复」走 <see cref="OpenChildImmediate"/>。</summary>
    public void OpenChild(int mainIndex)
    {
        if (mainIndex < 0 || mainIndex >= _main.Count)
            return;
        if (_main[mainIndex].Children.Count == 0)
            return;
        if (_childParent == mainIndex)
            return;
        _childParent = mainIndex;
        // C 生长接线：动效开且时长>0 才从行带生长；关=瞬现（spec §2-6 无障碍直接落定）
        Rebuild(MotionOn && _motion.HoloChildMorphMs > 0);
    }

    /// <summary>
    /// 不播生长、直接落定地展开子盘——**只给「菜单重建之后的恢复」用**。
    ///
    /// 为什么不复用 <see cref="OpenChild"/>：用户 2026-11-28 原话「选项拖拽调整松开后子盘会重新
    /// 打开一次，体验不好」。重排落盘会重建整份视图（全新实例、`_childParent` 从 null 起步），
    /// 走 OpenChild 就等于把 240ms 生长动画重放一遍——用户并没有在展开任何东西，他只是换了行序。
    /// 而 OpenChild 的生长是 c1 挑定的观感，不能为这条恢复路径改掉它，于是拆出这一条：
    /// 与 `MotionOn=false` 的瞬现同构（同一处 `Rebuild(morph:false)`），两处对「静态」的定义只有一份。
    /// </summary>
    public void OpenChildImmediate(int mainIndex)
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

    /// <summary>面上第 i 行的 MenuItemSpec（主盘/快捷盘）。子盘行要走
    /// <see cref="OpenChildSpec"/> 拿父项再下探——子盘行的父项由开态决定，不在这个签名里。</summary>
    public MenuItemSpec? RootItemAt(PanelFace face, int i) => face switch
    {
        PanelFace.Main => i >= 0 && i < _main.Count ? _main[i] : null,
        PanelFace.Quick => i >= 0 && i < _quick.Count ? _quick[i] : null,
        _ => null,
    };

    /// <summary>当前开着的子盘的父项（主盘行号 + 它的 MenuItemSpec）；未开或行号越界为 null。
    /// 重排重建后「子盘该重新开在谁身上」要按**记录下来的那一项本身**去找新下标——
    /// 按下标记会在 PersistMenu 之后悄悄错位（配置重解析，下标的新旧对应关系没有保证）。</summary>
    public (int MainIndex, MenuItemSpec Item)? OpenChildSpec =>
        _childParent is { } ci && ci >= 0 && ci < _main.Count ? (ci, _main[ci]) : null;

    /// <summary>子盘第 i 行对应的 MenuItemSpec（未开子盘为 null）。与 <see cref="OpenChildSpec"/> 配套：
    /// 「开着的子盘里拖了一行、重建后要不要继续开」靠父项+子项两级的记录值 identity 找回来。</summary>
    public MenuItemSpec? ChildItemAt(int i)
    {
        if (_childParent is not { } ci || ci < 0 || ci >= _main.Count) return null;
        var children = _main[ci].Children;
        return i >= 0 && i < children.Count ? children[i] : null;
    }

    public void ResetInteraction()
    {
        _childParent = null;
        _hover = null;
        // 拖拽源的强调必须跟着一起放下：菜单重建/停放/切形态之后那个下标已经指向别人了。
        _dragSource = null;
        StopParallax();
        Rebuild();
    }

    /// <summary>D 视差跟随（r4b）：normX/normY=整窗归一指针位（原型 frame() 取整个视口，
    /// RadialWindow 传窗口尺寸）。公式/方向/深度增益在 HoloMotion（r4a 单测钉死）；
    /// 动效关或 gain≤0 时本路不进。</summary>
    public void ApplyParallax(double normX, double normY)
    {
        if (!MotionOn || _motion.HoloParallaxGain <= 0)
            return;
        _hasParallax = true;
        _parallaxNormX = normX;
        _parallaxNormY = normY;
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
        // 指针位一并作废：偏移就是从指针算的，两者是同一对状态。留着指针而清掉偏移，
        // 下一次视图重建就会按「一个已经离窗的点」把偏移补回来——盘凭空歪着，且没有任何 MouseMove 纠正它。
        _hasParallax = false;
        _parallaxNormX = 0;
        _parallaxNormY = 0;
    }

    /// <summary>当前视差偏移及其来源指针位（整窗归一）；未生效时为 false（动效关 / gain≤0 / 从未移动过）。
    /// 重建视图时据此把偏移补回去——不重新读一次鼠标位置：光标可能已被别的东西夺走，
    /// 而这里要复现的是**用户此刻看到的那一帧**。</summary>
    internal bool TryGetParallax(out double normX, out double normY)
    {
        normX = _parallaxNormX;
        normY = _parallaxNormY;
        return _hasParallax;
    }

    /// <summary>入场预备帧（与轮盘 PrepareEntrance 同契约：必须在 Show 之前跑，否则首帧以终形闪一下——r1 教训）。
    /// 每盘 scaleY 从压缩值起、整堆透明度从 flicker 起始值起；动效关=直接落定。</summary>
    public void PrepareEntrance()
    {
        if (!MotionOn)
        {
            ResetAnimationState();
            return;
        }
        // 先清上一轮退场的 HoldEnd——通道一个都不能漏，漏哪个就在动画前先以终态闪一帧
        _mainEnterT.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        _quickEnterT.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        _childEnterT.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        Root.BeginAnimation(UIElement.OpacityProperty, null);
        _mainEnterT.ScaleY = _quickEnterT.ScaleY = _childEnterT.ScaleY = _motion.HoloEnterScaleYFrom;
        Root.Opacity = _motion.HoloEnterOpacityFrom;
    }

    /// <summary>A 浮现（原型 Q2）：各盘 scaleY→1（HoloEnterMs/HoloEnterEasing，盘自身为原点）+ 整堆透明度淡入。
    /// 透明度走一条连续曲线、与 scaleY 共用入场曲线，从**当前值**起步（与 PlayExit 同纪律）——
    /// r4a 的六帧离散两闪（EntranceOpacityFrames）用户判「闪烁观感不好」，任务 #24 删除（2026-11-25）。</summary>
    public void PlayEntrance()
    {
        if (!MotionOn)
        {
            ResetAnimationState();
            return;
        }
        var dur = TimeSpan.FromMilliseconds(_motion.HoloEnterMs);
        foreach (var st in new[] { _mainEnterT, _quickEnterT, _childEnterT })
            st.BeginAnimation(ScaleTransform.ScaleYProperty,
                MotionSplines.FromTo(st.ScaleY, 1.0, dur, _motion.HoloEnterEasing));
        // 原型 opacity 与 transform 用同一条 easing；从 Root.Opacity 起（不是写死 HoloEnterOpacityFrom），
        // 入场途中被再次唤出时不会先跳回起始暗度
        Root.BeginAnimation(UIElement.OpacityProperty,
            MotionSplines.FromTo(Root.Opacity, 1.0, dur, _motion.HoloEnterEasing));
    }

    /// <summary>B 收散（原型 vanishReplay）：scaleY→HoloExitScaleYTo（曲线 0.7,0,0.84,0）+ opacity→0。
    /// 两条通道曲线**不同**：原型只给 transform 指定曲线，opacity 走 CSS 默认 ease（令牌 HoloExitOpacityEasing；
    /// r4d 审查修复——两轴共用 (0.7,0,0.84,0) 会让盘一直亮着、最后猛地消失）。
    /// 两条通道都从**当前值**起步：入场途中被收起时不先跳回全亮再塌缩。
    /// 计时随形：控制器退场时长经 RadialWindow.CurrentExitMs 取值——写死轮盘 167ms 会把本动画掐掉六成。</summary>
    public void PlayExit()
    {
        if (!MotionOn)
            return;
        var dur = TimeSpan.FromMilliseconds(_motion.HoloExitMs);
        foreach (var st in new[] { _mainEnterT, _quickEnterT, _childEnterT })
            st.BeginAnimation(ScaleTransform.ScaleYProperty,
                MotionSplines.FromTo(st.ScaleY, _motion.HoloExitScaleYTo, dur, _motion.HoloExitEasing));
        Root.BeginAnimation(UIElement.OpacityProperty,
            MotionSplines.FromTo(Root.Opacity, 0.0, dur, _motion.HoloExitOpacityEasing));
    }

    /// <summary>把动画通道全部拉回静止（HoldEnd 残留教训与轮盘版同构：隐藏后必须调）。</summary>
    public void ResetAnimationState()
    {
        _mainEnterT.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        _quickEnterT.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        _childEnterT.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        Root.BeginAnimation(UIElement.OpacityProperty, null);
        _mainEnterT.ScaleY = _quickEnterT.ScaleY = _childEnterT.ScaleY = 1.0;
        Root.Opacity = 1.0;
    }

    /// <summary>本轮退场时长（0=动效关，控制器走立即收尾）。</summary>
    public int ExitMs => MotionOn ? _motion.HoloExitMs : 0;

    /// <summary>休眠：不透明度置 0（与轮盘 ResetForDormancy 同契约，见 OverlayLifecycle.PreShowOpacity）——
    /// 停放的窗口仍在持续渲染，留 1 就是把整盘终态一直提交着，挪回屏幕那一瞬先闪一帧（r4c 审查 P1，r4d 修复）。</summary>
    public void ResetForDormancy() => Root.Opacity = 0;

    /// <summary>生长的逐帧钩子是否挂着（M6：窗口隐藏/视图作废后不得残留；单测据此锁「必摘」）。</summary>
    internal bool IsMorphHooked => _morphHooked;

    // ---- c1 生长观测接缝（单测用；单位系顶点，与 Polygon.Points 同值——windowHeight=600 时 scale=1）----

    /// <summary>生长期间题带的多边形（同一时刻恒至多一块）。</summary>
    internal Polygon? MorphHeadForTest => _morphHead;

    /// <summary>题带当前顶点（单位系）。</summary>
    internal Vec2[] MorphHeadPointsForTest => _morphHeadPoints;

    /// <summary>生长期间标题字的宿 Canvas（每个字一个；α 落在宿上，单测读宿的 Opacity）。</summary>
    internal IReadOnlyList<TextBlock> MorphTitleGlyphsForTest => _morphTitleGlyphs;

    /// <summary>题带六边形的期望几何（纯函数，单测与视图走同一条公式——不是另抄一份）。</summary>
    internal static Vec2[] HeadBandForTest(Vec2[] quad, PanelSpec spec) => BuildMorphHead(quad, spec);

    /// <summary>终形题带（= DrawBody 会画的那一块）。</summary>
    internal Vec2[] StaticChildHeadForTest => _plan.Child is { } c ? BuildMorphHead(c.Outline(), c) : [];

    /// <summary>题带填充色（单测按它从 body 层里挑题带——描边宽度不够判别：落影也是 1）。</summary>
    internal static Brush HeadFillForTest => HeadFill;

    /// <summary>标题在局部系的排布参数（单测按同一公式算期望值——两处各算一份就会漂）。</summary>
    internal static (double LabelX0, double BaselineV, double LocalRight) TitleAnchorForTest(PanelSpec spec, Vec2[] head)
    {
        var (px, _, sinTheta) = LocalFrame(spec);
        return TitleAnchor(px, -spec.Width / 2.0, spec.Depth, sinTheta, spec.Height, head);
    }

    /// <summary>标题锚点公式的**唯一真源**：静态/生长/单测三处都走它。
    /// 返回 (起点局部 u、基线局部 v、右界局部 u)；只有给定 head 才可能落在盘外（生长中题带比盘窄）。</summary>
    private static (double LabelX0, double BaselineV, double LocalRight) TitleAnchor(
        double px, double halfWidth, double depth, double sinTheta, double height, Vec2[] head)
    {
        // 起点与右界都用与 DrawBody **同一式**（a1）：head[0].X+6 除以题带左缘的 s。
        // 刻意不换成精确反解：两式在终形题带上差约 0.9 单位，而落定帧必须与静态标题逐点重合
        // （0.9 单位肉眼可见，是「落定跳一下」的来源）。生长起点的盘外起点也随之得到（题带整条在盘外）。
        var sLeft = HoloTextFit.S(-halfWidth, depth, sinTheta);
        var labelX0 = (head[0].X + 6 - px) / sLeft;
        var localRight = (head[1].X - px) / sLeft;
        return (labelX0, -height / 2.0 + PanelSpec.HeadHeight / 2.0 + 1,
            Math.Max(localRight, labelX0));
    }

    /// <summary>body 层里「带字形的容器」个数（生长态/落定后各有多少份标题，单测据此锁「同帧摘宿」）。</summary>
    internal int ChildBodyGlyphHostCount =>
        _childBody.Children.OfType<Canvas>().Count(c => c.Children.OfType<TextBlock>().Any());

    /// <summary>body 层里（可见的）字形容器的字串拼接——与 DrawBody 静态标题逐字对比用。</summary>
    internal string ChildBodyGlyphText =>
        string.Concat(_childBody.Children.OfType<Canvas>()
            .Where(c => c.Children.OfType<TextBlock>().Any() && c.Visibility == Visibility.Visible)
            .SelectMany(c => c.Children.OfType<TextBlock>())
            .Select(t => t.Text));

    /// <summary>C 子盘生长（原型 morphChildPoly）：起点=主盘对应行终形（RowQuad 0.92..0.998，从该行右缘剥离），
    /// 终点=子盘 Outline，HoloChildMorphMs 内 easeOutCubic 逐顶点插值（LerpQuad/EaseOutCubic r4a 已钉）。
    /// rows 已先就位、生长多边形画在 body 层，落定后盘体垫到文字下——原型 placeBodyUnderRows 的索引手法
    /// 改为结构解决（r4b 双层画布）。到位后静置 HoloChildHoldMs 再落盘体并摘 CompositionTarget.Rendering 钩子
    /// （M6：不留常驻每帧钩子）。
    ///
    /// c1（用户 2026-11-26 挑定，原型 textfit-preview 的 c1 档）：题带与标题**生长期间就在场**——
    /// 题带对每帧插值四边形套 HeadBandQuad（与原型逐式）、标题字沿题带上缘逐字投影并从进度 0.4 起淡入。
    /// 之前是 c0：生长期间只有一块盘体，题带与标题要等落定（生长+静置 360ms）才一起出现。</summary>
    private void StartMorph(PanelSpec spec, string title)
    {
        // 起点要落在**此刻看得见的那条主盘行带**上：生长多边形挂在子盘面下、随子盘面视差偏移走，
        // 而行带随主盘面的偏移走——两者差 (mainShift−childShift)（最多约 5 个单位），不补就是起步瞬间的错位跳变。
        var dx = _mainShift.X - _childShift.X;
        var dy = _mainShift.Y - _childShift.Y;
        var rowQ = _plan.Main.RowQuad(_childParent!.Value, 0.92, 0.998);
        var from = new Vec2[4];
        for (var i = 0; i < 4; i++)
            from[i] = new Vec2(rowQ[i].X + dx, rowQ[i].Y + dy);
        _morphFrom = from;
        _morphTo = spec.Outline();
        _mSpec = spec;
        _mTitle = title;
        _morphSettled = false;
        var poly = new Polygon { Fill = PanelFill, Stroke = PanelStroke, StrokeThickness = 1.4 };
        // 起点同样过一遍倒角（见 SetMorphPoints）：起步那一帧就是切角轮廓，用户不会先看到「直角盘」
        // 等动画结束才变成倒角（任务 #21）
        foreach (var p in PanelLayout3D.ChamferQuad(from, PanelLayout3D.ChamferF))
            poly.Points.Add(S(p));
        _childBody.Children.Add(poly);
        _morphPoly = poly;

        // c1 题带：与盘体同层、压在盘体之上（盘体是底、题带是顶，与 DrawBody 的叠放序一致）。
        // 起步那一帧就画出来：t=0 时题带套在**主盘行带**上（宽度等于行带），与主盘行带重合，不会「凭空冒出」。
        var head = BuildMorphHead(from, spec);
        _morphHead = AddPolygon(_childBody, head, HeadFill, HeadStroke);
        _morphHeadPoints = head;

        // c1 标题：**每帧按当前题带重排**（L 级复审 P1 修复前的实现只在这里用 t=0 的 head 排一次，
        // 之后矩阵再不更新——字停在子盘左缘外原地不动，落定才跳进题带）。
        // 这里做的事：量一次字宽、把「宿 Canvas」一次性建好（到终形时需要的字数），
        // 之后每帧只重算排布、重置矩阵与显隐（见 ReflowMorphTitle）。
        var glyphs = HoloTextFit.Split(title);
        var widths = glyphs.Length <= MaxProjectedGlyphs ? MeasureWidths(title, TitleFontPx, TitleFontWeight, TitleFont) : null;
        if (widths is null)
            ReportTextFitFallback(title, "标题字宽测量失败，生长期间无标题字");
        else
        {
            _morphTitleTexts = glyphs;
            _morphTitleWidths = widths;
            var (mpx, mpy, _) = LocalFrame(spec);
            for (var i = 0; i < glyphs.Length; i++)
                _morphTitleGlyphs.Add(AddProjectedGlyph(_childBody, glyphs[i], default, TitleFontPx,
                    TitleLineHeight, TitleBrush, TitleFontWeight, TitleFont, 0, mpx, mpy));
        }
        _morphTitleDrawn = widths is not null;
        _morphProgress = 0.0;
        ReflowMorphTitle();   // 首帧就按 t=0 的题带排一次（不依赖下一帧回调）
        ApplyTitleAlpha(0.0);

        _morphT0 = Environment.TickCount64;
        if (!_morphHooked)
        {
            _morphHooked = true;
            CompositionTarget.Rendering += OnMorphFrame;
        }
    }

    private void OnMorphFrame(object? sender, EventArgs e) =>
        StepMorph(Environment.TickCount64 - _morphT0);

    /// <summary>生长推进一步（elapsedMs=自起步经过的毫秒）。把时间做成参数是为了可单测：
    /// 确定性地推到中途/到位/静置结束，不依赖渲染时钟（测试进程里 CompositionTarget.Rendering 不会走）。
    /// 到位后并不立刻换盘体：原型是 setTimeout(done,120)——终形先静置 HoloChildHoldMs 再落真盘体
    /// （「长出来、停一下、坐实」的节奏；立即替换会读成一次闪替）。
    ///
    /// progress 的两种取值是**有意分开**的（原型同构）：
    /// 一、几何用缓动后的 t（easeOutCubic）：盘形长到哪；
    /// 二、标题 α 用**线性原始进度**（titleAlphaAt 的入参是 g=min(1,raw)）——用缓动后的进度会把这 0.6
    ///   一段压成几帧，读成「一闪而出」。原型 render 里就是这个分工（growT 传给几何、raw 传给 α）。</summary>
    internal void StepMorph(double elapsedMs)
    {
        if (_morphPoly is null || _morphFrom is null || _morphTo is null)
            return;
        var morphMs = Math.Max(1, _motion.HoloChildMorphMs);
        // 进度按**实际时长**取（不是 morphMs）：HoloChildMorphMs=0（动效关除外的边界档）时上面兜底到 1，
        // 但进度必须立刻是 1，否则标题 α 会卡在 0，落定前那 120ms 的标题是隐形的
        var progress = elapsedMs / Math.Max(1, _motion.HoloChildMorphMs);
        SetMorphProgress(progress);
        var t = elapsedMs / morphMs;
        if (t >= 1.0)
        {
            // 到位：终形只钉一次（最后一帧插值可能停在 0.99），静置期间每帧空转
            if (!_morphSettled)
            {
                SetMorphPoints(_morphTo);
                _morphSettled = true;
            }
            if (elapsedMs >= morphMs + _motion.HoloChildHoldMs)
                FinishMorph();
            return;
        }
        SetMorphPoints(PanelLayout3D.LerpQuad(_morphFrom, _morphTo, HoloMotion.EaseOutCubic(t)));
    }

    /// <summary>
    /// 写生长多边形顶点。逐帧插值出来的是四边形，这里对它套一次 ChamferQuad(·, ChamferF) 再写 Points：
    /// 生长全程都是切角轮廓，而不是「动画期间直角、结束时才换倒角」（任务 #21）。
    /// 终形（t=1 的 _morphTo 经倒角）与 FinishMorph 落的盘体多边形逐点重合——换盘体那一帧不跳形。
    /// 同一帧顺带更新 c1 的题带（对同一个四边形套 HeadBandQuad）：题带与盘体同源、不会落后一帧。
    /// </summary>
    private void SetMorphPoints(Vec2[] quad)
    {
        if (_morphPoly is null)
            return;
        var chamfered = PanelLayout3D.ChamferQuad(quad, PanelLayout3D.ChamferF);
        var pts = new PointCollection(chamfered.Length);
        foreach (var p in chamfered)
            pts.Add(S(p));
        _morphPoly.Points = pts;

        if (_morphHead is not null && _mSpec is not null)
        {
            var headPts = BuildMorphHead(quad, _mSpec);
            SetPolygonPoints(_morphHead, headPts);
            _morphHeadPoints = headPts;
            // 题带变了 → 标题跟着重排（同一帧、同一个 head：几何与字严格同源，评审 P1 修复的正题）
            ReflowMorphTitle();
        }
    }

    /// <summary>标题字字号（单位系）与行高——生长态与静态态必须是同一组参数，否则逐字重合无从谈起。</summary>
    private const double TitleFontPx = 12.5;
    private const double TitleLineHeight = 1.3;
    /// <summary>字重不能在 const 里写（FontWeight 是结构体）：静态属性、只读一份。</summary>
    private static FontWeight TitleFontWeight => FontWeights.Bold;

    /// <summary>生长标题当前排布（单测口径）：文本、投影点、是否可见。与渲染路径共用
    /// <see cref="ReflowMorphTitle"/> 那次 Layout 的输入，不另算一份。</summary>
    internal IReadOnlyList<(string Text, GlyphPlacement Place, bool Visible)> MorphTitlePlacesForTest
        => _morphTitlePlaces;

    /// <summary>生长标题的逐字分配宽（视图 Layout 用的那一份；单测据此复算同一份排布）。</summary>
    internal double[] MorphTitleWidthsForTest => _morphTitleWidths;


    private List<(string Text, GlyphPlacement Place, bool Visible)> _morphTitlePlaces = [];

    /// <summary>
    /// 生长标题的局部排版（与静态 <see cref="DrawProjectedTitle"/> 同一套锚点公式）：
    ///   起点 = **当前题带** A 点 + 6（除以左缘的 s 换回局部量），基线 v = 题带中线 −h/2+HEAD/2+1。
    /// 修复前（L 级复审 P1）用的是**终形** spec 的 A 点 → labelX0 会落到子盘半宽之外（默认档约 −174 < −150）。
    /// 现在 A 点取当帧 head[0]、带宽取当帧 head——生长中题带比子盘窄，超出去的字局部右缘越界即跳过
    /// （<see cref="GlyphOverflow.Skip"/>：随带变宽逐字补出）。
    /// </summary>
    private void ReflowMorphTitle()
    {
        if (_mSpec is null || _morphTitleGlyphs.Count == 0 || _morphHeadPoints.Length < 2)
            return;
        var spec = _mSpec;
        var head = _morphHeadPoints;
        var (px, py, sinTheta) = LocalFrame(spec);
        // 锚点与右界都取**当帧题带**（A 点 + 6 起、B 点反投影为右界）。不能用 A→B 的屏上距离当带宽：
        // 那是上缘两个切点之间的 92% 盘宽，不是题带的横向进深。
        var (labelX0, baselineV, localRight) = TitleAnchor(px, -spec.Width / 2.0, spec.Depth, sinTheta, spec.Height, head);
        GlyphPlacement[] places;
        try
        {
            places = HoloTextFit.Layout(px, py, spec.Width, spec.Height, spec.Depth, sinTheta,
                labelX0, baselineV, _morphTitleTexts, _morphTitleWidths, iconSkip: 0,
                overflow: GlyphOverflow.Skip);   // 放不下的字由下面按题带宽度裁（不是按盘宽裁）
        }
        catch (ArgumentException)
        {
            // 基线越界属参数错（不是带宽问题）：这一帧不重排，保留上一帧位置（落定后 DrawBody 会重排）
            return;
        }
        // 带宽裁剪：字盒右缘越过**当前题带右界**的不画（随带变宽逐字补出）。
        // 为什么不用 Layout 的 maxLocalX：那条守卫还带「盘半宽」上界，而生长起点题带整条落在盘外，
        // 两者一起生效会把所有字都判越界；这里只认题带自己的右界。
        var shown = 0;
        while (shown < _morphTitleGlyphs.Count)
        {
            var lx = labelX0;
            for (var k = 0; k <= shown; k++) lx += _morphTitleWidths[k];
            if (lx > localRight) break;
            shown++;
        }
        // **按配对消费**（L 级复审 P2）：places 是 Layout 保留下来那批字的排布，长度可能小于字数，
        // 且第 k 个元素属于第 places[k].Index 个字——不许拿数组下标当字序（首字被跳过时整排会错一格）。
        var byGlyph = new GlyphPlacement?[_morphTitleGlyphs.Count];
        foreach (var p in places)
            if (p.Index >= 0 && p.Index < byGlyph.Length)
                byGlyph[p.Index] = p;
        _morphTitlePlaces = [];
        // 生长期间题带是插值四边形（起点是主盘行带、终点是子盘），每一帧的倾斜都在变——
        // 所以行带角必须逐帧重算，不能在建宿时钉死（钉死会在生长途中「字正着、带斜着」）。
        var titleBand = new[] { head[0], head[1], head[2], head[4] };
        var rowAngle = RowRotationAt(titleBand, px, py);
        for (var i = 0; i < _morphTitleGlyphs.Count; i++)
        {
            var host = (Canvas)_morphTitleGlyphs[i].Parent;
            var place = i < shown ? byGlyph[i] : null;
            if (place is { } p2)
            {
                ApplyGlyphPlacement(host, p2, rowAngle, px, py);
                host.Visibility = Visibility.Visible;
                _morphTitlePlaces.Add((_morphTitleTexts[i], p2, true));
            }
            else
            {
                host.Visibility = Visibility.Collapsed; // 当前题带放不下：等带变宽再出现
                _morphTitlePlaces.Add((_morphTitleTexts[i], default, false));
            }
        }
    }

    /// <summary>写进度（0..1，线性原始值）：标题 α 按它取。
    /// 题带几何**不**在这里重算——它与盘体同源，已经在 SetMorphPoints 里跟着插值四边形走了；
    /// 在这里再按进度重算一次等于把几何算两遍，两处一旦错开题带就会比盘体快/慢一帧。</summary>
    private void SetMorphProgress(double raw)
    {
        _morphProgress = Math.Clamp(raw, 0.0, 1.0);
        ApplyTitleAlpha(_morphProgress);
    }

    /// <summary>
    /// c1 标题 α：clamp((progress − 0.4)/0.6, 0, 1) 线性（原型 titleAlphaAt 的 c1 分支，单测钉端点）。
    /// 为什么从 0.4 起：题带还没长到能容下整行字时，字先出来会「浮在盘外」（原型 c2 档就是这个反例）。
    /// </summary>
    internal static double TitleAlphaAt(double progress) =>
        Math.Clamp((progress - 0.4) / 0.6, 0.0, 1.0);

    /// <summary>题带几何：对插值四边形套 HeadBandQuad（与静态盘体同一公式、同一 ChamferF），
    /// tHead 取该盘真实题带比例 HeadHeight/Height。</summary>
    private static Vec2[] BuildMorphHead(Vec2[] quad, PanelSpec spec) =>
        PanelLayout3D.HeadBandQuad(quad, PanelSpec.HeadHeight / spec.Height, PanelLayout3D.ChamferF);

    private void ApplyTitleAlpha(double progress)
    {
        var a = TitleAlphaAt(progress);
        foreach (var tb in _morphTitleGlyphs)
        {
            // α 落在**宿 Canvas**（带矩阵的那层）上而不是 TextBlock 上：宿是整块字盒，
            // 字盒与它一起淡才读成「整行字在出来」，而不是字先半透明、盒后跟上。
            if (tb.Parent is UIElement host)
                host.Opacity = a;
        }
    }

    /// <summary>写多边形的屏幕顶点（test 与生长共用；单位系→窗口系乘 scale 只在这一处）。</summary>
    private void SetPolygonPoints(Polygon poly, Vec2[] pts)
    {
        var pc = new PointCollection(pts.Length);
        foreach (var p in pts)
            pc.Add(S(p));
        poly.Points = pc;
    }

    /// <summary>生长落定：先摘掉生长多边形，再把真盘体（含倒角与落影）落进 _childBody
    /// （_childRows 仍在其上，双层结构保证叠放序）。终形多边形**必须摘**（r4c 自查）：
    /// 一、生长多边形带 1.4 描边、盘体是 1.0，留着会让描边在落定后反而变细（读成一次闪细）；
    /// 二、它没有落影、也不垫色，留在落影上面会遮住盘体投下的那几层。
    /// 形状不再构成理由——#21 起生长多边形本身就带倒角。</summary>
private void FinishMorph()
    {
        var poly = _morphPoly;
        var head = _morphHead;
        var titleHosts = TitleHosts(_morphTitleGlyphs);
        var spec = _mSpec;
        var title = _mTitle;
        CancelMorph();
        // c1：题带与标题宿先摘——真盘体的 DrawBody 会重画**同形**的题带与**同一批**标题字，
        // 留着就是两块题带（描边加倍）加两套标题（粗字叠影，L 级复审 P1）。三样在同一帧摘、
        // 同帧落盘体，用户看不到中间态。
        if (head is not null)
            _childBody.Children.Remove(head);
        foreach (var host in titleHosts)
            _childBody.Children.Remove(host);
        if (poly is not null)
            _childBody.Children.Remove(poly);
        if (spec is not null && title is not null)
            DrawBody(PanelFace.Child, spec, title);
    }

    /// <summary>标题字所在的宿 Canvas（AddProjectedGlyph 加进 _childBody 的那一层）。</summary>
    private static List<Canvas> TitleHosts(List<TextBlock> glyphs)
    {
        var hosts = new List<Canvas>(glyphs.Count);
        foreach (var g in glyphs)
            if (g.Parent is Canvas c)
                hosts.Add(c);
        return hosts;
    }

    /// <summary>在途生长作废（任何 Rebuild 都先走这）：摘钩清态；旧多边形由 Rebuild 的整盘 Clear 带走。
    /// c1 的题带与标题宿同理——它们都在 _childBody 里，整盘 Clear 一趟带走，这里只清引用。
    /// **FinishMorph 例外**：它不走整盘 Clear，所以必须自己把三样都从树上摘掉（见那里的注释）。</summary>
    private void CancelMorph()
    {
        if (_morphHooked)
        {
            _morphHooked = false;
            CompositionTarget.Rendering -= OnMorphFrame;
        }
        _morphPoly = null;
        _morphHead = null;
        _morphTitleGlyphs = [];
        _morphTitlePlaces = [];
        _morphTitleTexts = [];
        _morphTitleWidths = [];
        _morphTitleDrawn = false;
        _morphHeadPoints = [];
        _morphProgress = 1.0;
        _morphFrom = null;
        _morphTo = null;
        _morphSettled = false;
        _mSpec = null;
        _mTitle = null;
    }

    /// <summary>整建（≤30 元素+每盘三层落影；原型 renderChildFlat 同款做法。每帧重建是 M6
    /// 否决的贵路，动效阶段只做属性级更新——Rebuild 只在展开/收起/换肤时发生）。</summary>
    private void Rebuild(bool morphChild = false)
    {
        CancelMorph();
        _mainBody.Children.Clear();
        _mainRows.Children.Clear();
        _quickBody.Children.Clear();
        _quickRows.Children.Clear();
        _childBody.Children.Clear();
        _childRows.Children.Clear();
        _rowFills = [];
        _rowTexts = [];
        _rowTextStart = [];
        _rowMap = [];

        _plan = BuildPlan();
        SetFaceCenters();
        DrawPanel(PanelFace.Main, _plan.Main, _main, "SYSTEM MENU");
        if (_plan.Quick is { } quick)
            DrawPanel(PanelFace.Quick, quick, _quick, "QUICK");
        if (_plan.Child is { } child && _childParent is { } ci)
        {
            var items = AsList(_main[ci].Children);
            if (morphChild)
            {
                // rows 先就位，生长多边形从主盘行带展开，落定后盘体垫到文字下（原型 morphChildPoly）
                DrawRows(PanelFace.Child, child, items);
                StartMorph(child, _main[ci].Label);
            }
            else
                DrawPanel(PanelFace.Child, child, items, _main[ci].Label);
        }
        EndRowTextRanges();
        ApplyHover();
    }

    /// <summary>
    /// 三面画完之后补一次区间右端：`_rowTextStart` 必须比 `_rowFills` 多一个「末尾」，
    /// ApplyHover 才能按 [i, i+1) 取到第 i 行的字形。
    ///
    /// 为什么必须放在这里、而不是每个 DrawRows 末尾：DrawRows 是**每面调一次**的，
    /// 而 `_rowTextStart`/`_rowTexts`/`_rowFills` 都是**跨面共用**的全局列表。
    /// 每面各补一个哨兵，三面就多出三个条目，`_rowTextStart[i]` 从此整体错位——
    /// 表现是「悬停第 2 行、文字亮在第 1 行」（用户 2026-11-27 实拍，子盘排在最后、错得最多）。
    /// </summary>
    private void EndRowTextRanges()
    {
        _rowTextStart.Add(_rowTexts.Count);
        // 契约自检：区间表必须恰好是「行数 + 1」——多一项少一项都会让悬停换色落到别的行，
        // 而这是**静默**的（不报错、只是错行）。宁可在开发机上炸掉，也不要再让用户实拍发现。
        if (_rowTextStart.Count != _rowFills.Count + 1)
            throw new InvalidOperationException(
                $"行文字区间错位：_rowTextStart={_rowTextStart.Count} 项，_rowFills={_rowFills.Count} 行" +
                "（应为行数+1）——悬停换色会落到别的行。");
    }

    /// <summary>把三面的缩放轴心钉到各自盘心（随 Rebuild 刷新：子盘心随展开的分组走）。
    /// 面画布原点与 Root 原点重合（无 Left/Top），故盘心=计划坐标×scale。</summary>
    private void SetFaceCenters()
    {
        SetCenter(_mainC0, _mainC1, _plan.Main.CenterX, _plan.Main.CenterY);
        if (_plan.Quick is { } quick)
            SetCenter(_quickC0, _quickC1, quick.CenterX, quick.CenterY);
        if (_plan.Child is { } child)
            SetCenter(_childC0, _childC1, child.CenterX, child.CenterY);
    }

    private void SetCenter(TranslateTransform toCenter, TranslateTransform back, double xUnit, double yUnit)
    {
        var c = S(new Vec2(xUnit, yUnit));
        toCenter.X = -c.X;
        toCenter.Y = -c.Y;
        back.X = c.X;
        back.Y = c.Y;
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
        // 顺序有讲究：先左向收纳（#22，快捷盘贴左缘时越界），再做子盘右/下夹取（r4b 审查 P1，r4d 修复）——
        // 左移/右移都会改变子盘相对画布的位置，子盘的夹取必须按收纳后的整体位置重算。
        // 余量语义（b2 挑定，2026-11-26）：ChildReserve 是**上限**而非硬要求——计划层优先保缘距，
        // 放不下时裁掉余量（落影右/下缘部分出画，可接受观感），盘体尽量不动。
        var plan = PanelStackPlanBuilder.FitLeft(
            PanelStackPlanBuilder.Build(355, 300, 600, _main.Count, _quick.Count, child),
            StackHeightUnits, LeftReserve());
        var reserve = ChildReserve();
        _childReserveGranted = default;
        plan = PanelStackPlanBuilder.FitChild(plan, StackHeightUnits, reserve.X, reserve.Y,
            out var grantedRight, out var grantedBottom);
        _childReserveGranted = new Vec2(grantedRight, grantedBottom);
        return plan;
    }

    /// <summary>实际给到的子盘右/下余量（被 FitChild 裁过的值）。测试接缝：判「缘距没被吃掉」用。</summary>
    internal Vec2 ChildReserveGrantedForTest => _childReserveGranted;
    private Vec2 _childReserveGranted;

    /// <summary>整堆左侧要给视差留的余量（单位系）。视差把盘整体左移（指针在右时 X 取负），
    /// 主盘/快捷盘同处 z=0，满幅=0.5·gain·k(0)=0.5·gain；再留 2 个单位的描边安全边距。
    /// 与右/下同理：不随动效开关变——盘的位置不该取决于一个运行期开关。</summary>
    private double LeftReserve() => _motion.HoloParallaxGain * 0.5 + 2;

    /// <summary>子盘右/下要给「落影+视差」留出的余量**上限**（单位系）：最大落影偏移×子盘增益（纵向再乘 Y 系数），
    /// 加上指针走到边时的视差幅度。视差余量不随动效开关变——盘的位置不该取决于一个运行期开关。
    /// b2 起它是上限不是硬要求：FitChild 放不下时先裁它（裁到 0），再去动盘体。</summary>
    private Vec2 ChildReserve()
    {
        var offsets = _motion.HoloShadowOffsets;
        var shadow = offsets.Length > 0 ? offsets.Max() * _motion.HoloShadowChildGain : 0;
        var gain = _motion.HoloParallaxGain;
        var px = gain * HoloMotion.ParallaxGainAtDepth(PanelLayout3D.ChildDepth) * 0.5; // 满幅=(1−0.5)·gain·k
        var py = gain * 0.5 * 0.5;                                                       // Y 不乘 k（原型 translate(-dx·k, dy)）
        return new Vec2(shadow + px, shadow * _motion.HoloShadowYFactor + py);
    }

    private void DrawPanel(PanelFace face, PanelSpec spec, IReadOnlyList<MenuItemSpec> items,
        string title)
    {
        DrawBody(face, spec, title);
        DrawRows(face, spec, items);
    }

    /// <summary>盘体层（落影+倒角盘体+题带+标题字）。r4c 为子盘生长从 DrawPanel 拆出：
    /// body 要能在 rows 就位后「生长完再落到其下」，两层必须可分别调用。</summary>
    private void DrawBody(PanelFace face, PanelSpec spec, string title)
    {
        var body = face switch
        {
            PanelFace.Main => _mainBody,
            PanelFace.Quick => _quickBody,
            _ => _childBody,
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

        AddPolygon(body, PanelLayout3D.ChamferQuad(outline, PanelLayout3D.ChamferF), PanelFill, PanelStroke);
        // 题带（任务 #20）：与盘体同一 ChamferF 的六边形，外沿逐点落在倒角盘体边界上。
        // 原来用 RowBandQuad 的直角四边形（0.012..0.988 内缩），四角悬在切角之外、两侧各留 1.2% 缝。
        var head = PanelLayout3D.HeadBandQuad(outline, PanelSpec.HeadHeight / spec.Height, PanelLayout3D.ChamferF);
        AddPolygon(body, head, HeadFill, HeadStroke);
        // 标题字起点取题带左上外沿 A（与 HeadBandQuad 同式），不取 outline[0]——TL 是直角，标题会压在
        // 被切掉的角上、读起来像悬出盘外。
        //
        // 文字贴合（a1）：标题字从题带 A 点起在**局部系**逐字排布，再逐字投影。
        // baselineV 取题带中线 −h/2+HEAD/2+1 —— 必须减盘高半幅：局部系原点在盘心，
        // 只写 HEAD/2 会让标题沉到第 4 行附近（原型同款事故，用户实拍「标题沉进盘里」的根因）。
        if (!TextFit || !DrawProjectedTitle(body, face, spec, title, head))
            AddText(body, title, head[0].X + 6, head[0].Y + 3, 12.5,
                TitleBrush, FontWeights.Bold, TitleFont, 120);
    }

    /// <summary>行层（行填充+图标+标签+▸）：生长时 rows 先于 body 就位，两层拆分的目的就在这。
    ///
    /// 标签两条路径（令牌 motion.holoTextFit）：开=逐字投影贴合（a1，见 <see cref="AddProjectedLabel"/>），
    /// 关=原来的水平平贴（<see cref="AddFlatLabel"/>，整行原样保留作为无障碍/性能回退位）。
    /// 回退粒度是**整行**：投影路径在测量失败时也整行退回水平，绝不半行投影半行平贴（两截对不齐）。</summary>
    private void DrawRows(PanelFace face, PanelSpec spec, IReadOnlyList<MenuItemSpec> items)
    {
        var rows = face switch
        {
            PanelFace.Main => _mainRows,
            PanelFace.Quick => _quickRows,
            _ => _childRows,
        };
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
            _rowTextStart.Add(_rowTexts.Count);

            // 图标：真图标（ShellIcons，像素按 scale 取）缺位时 M4 圆形首字（原型 CSS 版语汇——
            // flat 档无图标是原型简化，产品按用户熟悉的 M4 完整版走，R3 令牌化时一并正源）
            var item = items[i];
            var iconPx = (int)(24 * _scale + 0.5);
            var bitmap = ShellIcons.GetScaled(item.IconPath, iconPx);
            var iconLeft = band[0].X + 8;
            // 图标位在行带实宽之外（局部 u < −w/2+8），横向尺度要按**图标自身那一处**取值：
            // 用行带左缘的 s 会让图标边缘与盘体边缘差出来（同一深度上 s 本就连续，这里按左缘取是它的左缘值）。
            // 图标本身是方块/圆，只有当倾角明显时才有可辨的横纵差——本刀不改图标形状，只让它跟着画到同一处。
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

            // 标签宽度按行带实宽算（任务 #23）：原来写死 150，长英文标签在双列/窄盘里被硬顶掉。
            // 右界取行带右侧两条边中较靠里的那条（右缘在倾角投影下上窄下宽），主盘分组行再让出 ▸ 的位置。
            var labelX = band[0].X + 38;
            var rightLimit = Math.Min(band[1].X, band[2].X)
                - (face == PanelFace.Main && item.Children.Count > 0 ? 24 : 8);
            var maxWidthUnit = Math.Max(40, rightLimit - labelX);
            // 只有主盘的分组项才有下一层：快捷盘/子盘再画指示就是死标
            var hasArrow = face == PanelFace.Main && item.Children.Count > 0;

            if (TextFit)
            {
                var projected = AddProjectedLabel(rows, face, spec, band, item, labelX, midY, hasArrow);
                if (projected is not null)
                {
                    // only the label glyphs are the row's text; the ▸ is drawn inside
                    // AddProjectedLabel but must NOT enter the hover colour set (see below)
                    foreach (var tb in projected.Where(t => t.Text != ArrowGlyph))
                        _rowTexts.Add(tb);
                    continue;
                }
            }
            var label = AddFlatLabel(rows, item, labelX, midY, maxWidthUnit);
            _rowTexts.Add(label);
            if (!hasArrow)
                continue;
            AddFlatArrow(rows, band, midY);
        }
        // 本面每行的文字区间已经 Add 完；**这里不能再补哨兵**——
        // _rowTextStart 是横跨三面的全局前缀和（_rowTexts.Count 连续累加），而 DrawRows 每面只画自己那几行。
        // 原先每面末尾补一个「末尾哨兵」，三面就多出三个条目，于是 _rowTextStart[i] 与 _rowFills[i] 错位：
        // 悬停第 2 行、文字却亮在第 1 行（用户 2026-11-27 实拍，子盘上最明显——它排在最后面）。
        // 区间右端的职责归 Rebuild：三面都画完之后补一次（EndRowTextRanges）。
    }

    /// <summary>水平平贴（现状路径，令牌关或测量失败时用）：整行一个 TextBlock + 水平 ▸。</summary>
    private TextBlock AddFlatLabel(Canvas rows, MenuItemSpec item, double labelX, double midY, double maxWidthUnit) =>
        AddText(rows, item.Label, labelX, midY - 11, 15,
            TextBrush, FontWeights.SemiBold, UiFont, maxWidthUnit);

    private void AddFlatArrow(Canvas rows, Vec2[] band, double midY) =>
        AddText(rows, "▸", band[1].X - 16, midY - 8, 11,
            SubBrush, FontWeights.Normal, UiFont, 12);

    // ================= 文字贴合（a1，原型 preview/textfit-preview.html） =================
    //
    // 结构是两阶段：**先在盘局部系排布**（原点=盘心、u∈[−w/2,w/2]、v∈[−h/2,h/2]），
    // **再逐字投影**（Core.HoloTextFit 的共享边构造）。为什么不是「整行一个 TextBlock 再斜切」：
    // 行高随 x 变、基线也随 x 转，整行一个仿射矩阵只能让一端贴住（原型 a2 档就是那个反例）。

    /// <summary>每盘逐字投影的数量上限（产品护栏，原型无此项）。超出的部分不投影、按水平续排。
    /// 为什么要有：分层窗口每帧都要把整棵树读回合成，逐字元素数随标签长度线性增长；
    /// 40 字已远超实际最长标签（实测最长是 `SPG16xx Firmware Downloader`，26 字），
    /// 所以这条只在菜单里塞了长段文本时才会触发——那时宁可后半截不贴合，也不让整盘掉帧。</summary>
    private const int MaxProjectedGlyphs = 40;

    /// <summary>标签字号（单位系）与行高倍数，与平贴路径的 15 号字一致。</summary>
    private const double LabelFontPx = 15;
    private const double LabelLineHeight = 1.3;

    /// <summary>行末「有下一层」的指示符（唯一一处字面量，避免比较时写坏字形）。</summary>
    private const string ArrowGlyph = "▸";

    /// <summary>
    /// 逐字投影排布一行标签（+ ▸）。返回这一行里**参与悬停换色**的 TextBlock；返回 null =
    /// 该行整体退回水平路径（测量失败/空标签），调用方据此走 <see cref="AddFlatLabel"/>。
    ///
    /// 行带几何 → 局部系（与 PanelLayer 的 RowQuad 同一参数化）：
    ///   行中心 v = midY 从屏幕反投影回局部：v = (midY − py)/s(lxMid)。
    /// 这里不自己解投影方程，而是用行带四边形本身反解：主盘/快捷盘/子盘都是单列（产品恒单列，任务 #23），
    /// 行带两条纵边的中点就是该行局部 v=0 的像，左右边的中点给出局部 u 区间。
    /// </summary>
    private List<TextBlock>? AddProjectedLabel(Canvas rows, PanelFace face, PanelSpec spec, Vec2[] band,
        MenuItemSpec item, double labelX, double midY, bool hasArrow)
    {
        if (string.IsNullOrEmpty(item.Label))
            return null;

        var glyphs = HoloTextFit.Split(item.Label);
        // 护栏：超过上限的部分不投影，整行退回水平（后半截水平续排会把一个标签劈成两种字距，
        // 比不贴合更糟；上限 40 已远超实际最长标签）
        if (glyphs.Length > MaxProjectedGlyphs)
        {
            ReportTextFitFallback(item.Label, $"字数 {glyphs.Length} 超过投影上限 {MaxProjectedGlyphs}，整行水平");
            return null;
        }

        var widths = MeasureWidths(item.Label, LabelFontPx, FontWeights.SemiBold, UiFont);
        if (widths is null)
        {
            ReportTextFitFallback(item.Label, "字宽测量失败，整行水平");
            return null;
        }

        var (px, py, sinTheta) = LocalFrame(spec);
        var w = spec.Width;
        var h = spec.Height;
        var hw = w / 2.0;

        // 局部行 v：行带中心 y 反投影（s 用盘心近似即 v；倾角下同一行的 y 不随 x 变，所以这步是精确的）
        var baselineV = (midY - py) / HoloTextFit.S(0, spec.Depth, sinTheta);
        // 标签起点局部 u：平贴路径的 labelX = band[0].X + 38，这里换成同一语义的局部量（−w/2 + inset）
        var labelX0 = labelX - px;
        // 行末让出 ▸ 的位置：与平贴路径同一视觉约定（右界内缩 24/8 单位），换算成局部量取右界
        var arrowInset = hasArrow ? 24 : 8;
        var rightEdgeScreen = Math.Min(band[1].X, band[2].X) - arrowInset;
        var localRight = (rightEdgeScreen - px) / HoloTextFit.S(hw, spec.Depth, sinTheta);
        if (localRight > hw)
            localRight = hw;

        // 行内按字累加；越出右界（或盘半宽）的字不画——与原 CharacterEllipsis 同语义，只是这里省略号也省了
        var keep = 0;
        var acc = labelX0;
        while (keep < glyphs.Length)
        {
            var next = acc + widths[keep];
            if (next > localRight || next > hw)
                break;
            acc = next;
            keep++;
        }
        if (keep <= 0)
            return null; // 连一个字都放不下：整行退回水平（那里由 MaxWidth 自己截断，行为与现状一致）
        if (keep < glyphs.Length)
        {
            var kept = new string[keep];
            Array.Copy(glyphs, kept, keep);
            glyphs = kept;
            Array.Resize(ref widths, keep);
        }

        GlyphPlacement[] places;
        try
        {
            places = HoloTextFit.Layout(px, py, w, h, spec.Depth, sinTheta, labelX0, baselineV,
                glyphs, widths, iconSkip: arrowInset);
        }
        catch (ArgumentException ex)
        {
            // 与原型的有意分歧（docs/changes/…-impl.md §口径差异）：原型在测量/越界时 throw，
            // 那是为了在自检里把问题打红；产品在用户桌面上，一行字摆不对**不许**让热键失灵，
            // 所以这里降级成「该行水平排布」并记一条，而不是把异常抛到 UI 线程。
            ReportTextFitFallback(item.Label, "投影排布失败：" + ex.Message);
            return null;
        }

        // 按配对消费：places[k] 属于第 places[k].Index 个字（Throw 档恒为 0..n−1，纪律与标题一致——
        // 本期若改为 Skip 档，这里不必再改一次；拿数组下标当字序是 P2 的根因）。
        var rowAngle = RowRotationAt(band, px, py);
        var result = new List<TextBlock>(places.Length);
        foreach (var p in places)
            result.Add(AddProjectedGlyph(rows, glyphs[p.Index], p, LabelFontPx, LabelLineHeight,
                TextBrush, FontWeights.SemiBold, UiFont, rowAngle, px, py));

        if (hasArrow)
        {
            // ▸ 钉在行末：该字单独按行末那一处的投影取值（与标签用同一套公式，视觉才连得上）
            var arrowLx = hw - arrowInset;
            var arrowG = HoloTextFit.Layout(px, py, w, h, spec.Depth, sinTheta,
                arrowLx, baselineV, ["▸"], [11], iconSkip: 0);
            result.Add(AddProjectedGlyph(rows, "▸", arrowG[0], 11, 1.3,
                SubBrush, FontWeights.Normal, UiFont, rowAngle, px, py));
        }
        return result;
    }

    /// <summary>
    /// 标题字沿题带上缘逐字投影（静态态与 c1 的生长态共用同一条路径）。返回 false = 退回水平标题。
    /// 起点/基线：题带 A 点起 + 6（与平贴同起点，除以左缘的 s 换回局部），基线 v 取题带中线。
    /// out glyphs = 参与投影的 TextBlock（调用方据此做 α/悬停等按字操作）。
    /// </summary>
    private bool DrawProjectedTitle(Canvas body, PanelFace face, PanelSpec spec, string title, Vec2[] head)
        => DrawProjectedTitle(body, face, spec, title, head, out _);

    private bool DrawProjectedTitle(Canvas body, PanelFace face, PanelSpec spec, string title, Vec2[] head,
        out List<TextBlock> glyphs)
    {
        glyphs = [];
        if (string.IsNullOrEmpty(title))
            return false;
        var glyphTexts = HoloTextFit.Split(title);
        if (glyphTexts.Length > MaxProjectedGlyphs)
        {
            ReportTextFitFallback(title, $"标题字数 {glyphTexts.Length} 超过投影上限 {MaxProjectedGlyphs}，水平");
            return false;
        }
        var widths = MeasureWidths(title, 12.5, FontWeights.Bold, TitleFont);
        if (widths is null)
        {
            ReportTextFitFallback(title, "标题字宽测量失败，水平");
            return false;
        }

        var (px, py, sinTheta) = LocalFrame(spec);
        // 静态与生长**同一条**锚点式（TitleAnchor）：落定帧要逐点重合，两处各抄一份公式就会差出来
        var (labelX0, baselineV, _) = TitleAnchor(px, -spec.Width / 2.0, spec.Depth, sinTheta, spec.Height, head);
        GlyphPlacement[] places;
        try
        {
            places = HoloTextFit.Layout(px, py, spec.Width, spec.Height, spec.Depth, sinTheta,
                labelX0, baselineV, glyphTexts, widths);
        }
        catch (ArgumentException ex)
        {
            ReportTextFitFallback(title, "标题投影排布失败：" + ex.Message);
            return false;
        }
        // 标题所在行带 = 这条题带自身的倾斜（head 顶点序 A,B,C,D,E,F：A→B 是上缘）。
        // 题带与行带同属已倾斜盘面，所以取 A→B / F→E 两条边的斜率矢量和，与 RowRotationAt 同一做法。
        var titleBand = new[] { head[0], head[1], head[2], head[4] };
        var rowAngle = RowRotationAt(titleBand, px, py);
        foreach (var p in places)
            glyphs.Add(AddProjectedGlyph(body, glyphTexts[p.Index], p, 12.5, 1.3,
                TitleBrush, FontWeights.Bold, TitleFont, rowAngle, px, py));
        return true;
    }

    /// <summary>盘心的屏幕坐标与 sinθ（文字投影与面板投影共用同一组参数，二处各算一份就会漂）。</summary>
    private static (double Px, double Py, double SinTheta) LocalFrame(PanelSpec spec) =>
        (spec.CenterX, spec.CenterY, Math.Sin(spec.TiltDeg * Math.PI / 180.0));

    /// <summary>
    /// 一个字：Canvas 宿（落点）+ TextBlock（自身居中对齐）+ 单矩阵变换。
    ///
    /// 变换写成**一个 Matrix** 而不是 Scale/Rotate/Translate 三件套：三件套是三个对象、作用次序
    /// 取决于挂接顺序（且 WPF 的连乘方向与本项目的直觉相反），改一处次序就会「字整体翻到另一边」。
    /// 单矩阵的另一条理由：它让单测能直接读四个量（M11/M12/M21/M22），逐项核对 a1 的四量。
    ///
    /// 宿主用 Width/Height 显式等于实测宽、内层 TextBlock 用居中 —— 这样矩阵只需把**中心点**映射到
    /// 投影后的 (X,Y)，不必再关心 Canvas 左上角语义（TextBlock 的自然尺寸与测量值在亚像素上会差一点，
    /// 用中心对齐就把这点差异吃掉了）。
    /// </summary>
    private TextBlock AddProjectedGlyph(Canvas into, string text, GlyphPlacement g, double pxUnit,
        double lineHeight, Brush brush, FontWeight weight, FontFamily family,
        double rowAngle, double px, double py)
    {
        var boxW = MeasureOne(text, pxUnit, weight, family) * _scale;
        var boxH = pxUnit * lineHeight * _scale;
        var tb = new TextBlock
        {
            Text = text,
            FontSize = pxUnit * _scale,
            Foreground = brush,
            FontWeight = weight,
            FontFamily = family,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.NoWrap,
        };
        var host = new Canvas
        {
            Width = boxW,
            Height = boxH,
            RenderTransform = new MatrixTransform(GlyphMatrix(g, rowAngle, px, py, boxW, boxH)),
        };
        host.Children.Add(tb);
        // 宿主**钉在原点**：位置全部交给矩阵（矩阵的平移量就是盒心的屏幕坐标）。
        // 曾经写成「SetLeft 摆到位 + 矩阵再摆一次」，盒心被加了两遍——
        // 实拍表现就是「标题横铺在盘右侧、标签散落到桌面」（如 scale=1 时「S」应落在 y≈276、实到 566）。
        Canvas.SetLeft(host, 0);
        Canvas.SetTop(host, 0);
        host.Tag = new GlyphBoxSize(boxW, boxH);
        into.Children.Add(host);
        return tb;
    }

    private readonly record struct GlyphBoxSize(double W, double H);

    /// <summary>字盒尺寸（建宿主时量的那一对值；重排落点必须用它，不能读 host.Width——布局前是 NaN）。</summary>
    private static (double W, double H) GlyphBox(Canvas host) =>
        host.Tag is GlyphBoxSize b ? (b.W, b.H) : (host.Width, host.Height);

    /// <summary>把已有字形宿主搬到新的排布位置（逐帧重排用：只改矩阵与落点，不重建元素）。
    /// 与 <see cref="AddProjectedGlyph"/> 的落点语义**逐句一致**——两处一旦不同，生长态与静态态就重合不上了。</summary>
    private void ApplyGlyphPlacement(Canvas host, GlyphPlacement g, double rowAngle, double px, double py)
    {
        // 落点必须在设 Width/Height **之前**算：Canvas 的 Width 是 Binding/布局值，未走过 Measure 时读它
        // 得到的是 NaN（实测：宿主刚建好时 host.Width 还是 0/NaN，落点会漂到半个字盒之外）。
        // 这里用建宿主时量出来的字盒尺寸（存在宿主的 Tag 上）——与 AddProjectedGlyph 用的是同一对量。
        var (boxW, boxH) = GlyphBox(host);
        host.RenderTransform = new MatrixTransform(GlyphMatrix(g, rowAngle, px, py, boxW, boxH));
        // 位置只由矩阵给（宿主恒在原点）——与 AddProjectedGlyph 同一条纪律，别在这里再摆一次
        Canvas.SetLeft(host, 0);
        Canvas.SetTop(host, 0);
    }

    /// <summary>
    /// 字形矩阵（宿主钉在画布原点，所以盒心坐标就是 (boxW/2, boxH/2)）：
    ///
    ///   p' = S(X,Y) + R(a_row + a_glyph) · S(SX·scale, SY·scale) · (p − 盒心)
    ///
    /// 展开成一个 Matrix（WPF 行向量约定，(x,y)·M）：
    ///   M11 = cos·SX·scale,  M12 = sin·SX·scale
    ///   M21 = −sin·SY·scale, M22 = cos·SY·scale
    ///   Offset = S(X,Y) − 盒心·M   ←「盒心落到 S(X,Y)」全部由这一项承担，Canvas.Left/Top 一律 0
    ///
    /// 三个坑，每一个都实际踩过：
    /// 一、**盒心只许位移一次**。曾经写成「Canvas.SetLeft 摆到 S(X,Y) 附近 + 矩阵再平移到 S(X,Y)」，
    ///     盒心被加了两遍——scale=1 时「SYSTEM MENU」每个字整体下移约 (X+Y)，实拍就是横铺到盘右侧。
    /// 二、**scale 只许乘一次**。X/Y 与宿主同处单位画布系，进 Matrix 只乘一次 _scale；
    ///     多处一份或少一份，窗口高不是 600 时（scale≠1）整片外飞。
    /// 三、**盘面在画布上的倾斜要消掉**（<see cref="RowRotationAt"/>）：HoloTextFit 的局部系是「未倾斜的盘」，
    ///     行带四边形却是已倾斜盘上的像。不消它，行带是斜的、字是正的（原型 a0 档的毛病）。
    ///
    /// 注意 SX 与 SY **不相等**：这正是 a1 与「整体缩放」的区别——字距随深度加密、字高按该处 s 走。
    /// </summary>
    private Matrix GlyphMatrix(GlyphPlacement g, double rowAngle, double px, double py,
        double boxW, double boxH)
    {
        _ = px;
        _ = py;
        var ang = rowAngle + g.AngleRad;   // 行带朝向 + 该字的扇张余量
        var ca = Math.Cos(ang);
        var sa = Math.Sin(ang);
        var sx = g.SX * _scale;
        var sy = g.SY * _scale;
        var halfW = boxW / 2.0;
        var halfH = boxH / 2.0;
        // 盒心经线性部分后落到哪；Offset 取它的补，使盒心恰好落在 S(X,Y)
        var linX = ca * sx * halfW - sa * sy * halfH;
        var linY = sa * sx * halfW + ca * sy * halfH;
        return new Matrix(ca * sx, sa * sx, -sa * sy, ca * sy,
            g.X * _scale - linX, g.Y * _scale - linY);
    }

    /// <summary>
    /// 行带在画布上的旋转角（弧度）= 规范化的上下缘斜率矢量的角平分线。
    ///
    /// 为什么需要它：<see cref="Core.Radial.HoloTextFit"/> 的局部系是「未倾斜的盘」——
    /// 它的 X 只含左右近大远小、不含盘体自身的翻转；而行带（PanelLayout3D.RowBandQuad）是已倾斜盘上的
    /// 四边形。两者差的就是这个角。不消掉它，字是正的、行带是斜的（原型 a0），
    /// 且宿主还会被 <see cref="S"/> 按倾斜位置再缩一次（实测 scale=1.17 时字盒横向多出 6%）。
    /// 定值单位系、与窗口高无关：它描述的是盘面朝向，不是大小。
    /// </summary>
    private static double RowRotationAt(Vec2[] band, double px, double py)
    {
        // 行带顶点序 TL,TR,BR,BL：上缘 TL→TR、下缘 BL→BR
        double aTop = Math.Atan2(band[1].Y - band[0].Y, band[1].X - band[0].X);
        double aBottom = Math.Atan2(band[2].Y - band[3].Y, band[2].X - band[3].X);
        // 两条斜率矢量和再归一化 = 角平分（与原型 bandSlopeDeg 同式）
        var vx = Math.Cos(aTop) + Math.Cos(aBottom);
        var vy = Math.Sin(aTop) + Math.Sin(aBottom);
        if (Math.Abs(vx) < 1e-12 && Math.Abs(vy) < 1e-12)
            return 0;
        return Math.Atan2(vy, vx);
    }

    /// <summary>
    /// 逐字实测宽（单位系，与 pxUnit 同尺度）。失败（0/NaN）返回 null —— 与原型的有意分歧：
    /// 原型抛 throw 供自检打红，产品必须降级（见调用处的注释）。
    ///
    /// 测量必须与 <see cref="AddText"/> / <see cref="AddProjectedGlyph"/> 的排版参数逐项一致
    /// （字号·s、字体、字重、pixelsPerDip 取当前 DPI）：测出来的是「排版器会用的那个宽」，
    /// 差一项就得到「字宽恰等于字号」这类保底值的签名。
    /// </summary>
    private double[]? MeasureWidths(string label, double pxUnit, FontWeight weight, FontFamily family)
    {
        var glyphs = HoloTextFit.Split(label);
        var widths = new double[glyphs.Length];
        for (var i = 0; i < glyphs.Length; i++)
        {
            var w = MeasureOne(glyphs[i], pxUnit, weight, family);
            if (!(w > 0) || double.IsNaN(w) || double.IsInfinity(w))
                return null;
            widths[i] = w;
        }
        return widths;
    }

    /// <summary>单字实测宽（单位系）：FormattedText 按 pxUnit·scale 排一次，再 ÷ scale 换回单位。</summary>
    private double MeasureOne(string text, double pxUnit, FontWeight weight, FontFamily family)
    {
        var dpi = VisualTreeHelper.GetDpi(this.Root);
        var ft = new FormattedText(
            text,
            System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal),
            pxUnit * _scale,
            Brushes.Black,
            dpi.PixelsPerDip);
        return ft.WidthIncludingTrailingWhitespace / _scale;
    }

    /// <summary>
    /// 记录一次「该标签没能投影」的原因。**不写探针文件、不刷新**：这里是绘制热路径，
    /// 每盘每行都会走到；探针的 Initialize/Flush 面向命令行探针，按条调会把绘制变成 I/O。
    /// 这条保留为 Debug 输出，便于现场排障时能看到「哪一行降级了、为什么」。
    /// </summary>
    private static void ReportTextFitFallback(string label, string reason) =>
        System.Diagnostics.Debug.WriteLine($"HoloTextFit 降级「{label}」：{reason}");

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
        // 逐字投影下一行是 N 个 TextBlock：换色要逐个走完，漏掉那一行就会「填色变了、字还是高亮前的颜色」。
        // 起点用行块前缀和（_rowTextStart[i]），不靠每行固定长度——按钮行有 ▸、普通行没有。
        for (var i = 0; i < _rowFills.Count; i++)
        {
            var on = _hover.HasValue && _rowMap[i] == _hover.Value;
            // 源行与悬停行重在一行时按悬停画：指针正压在它上面，两套强调叠起来只会让底色变脏，
            // 而「正在拖它」这件事指针本身就是提示（落点由跟着指针走的高亮给出）。
            var isSource = _dragSource.HasValue && _rowMap[i] == _dragSource.Value && !on;
            _rowFills[i].Fill = on ? HoverFill : isSource ? DragSourceFill : Brushes.Transparent;
            for (var t = _rowTextStart[i]; t < _rowTextStart[i + 1]; t++)
            {
                _rowTexts[t].Foreground = on ? HoverText : isSource ? DragSourceText : TextBrush;
                _rowTexts[t].FontWeight = on || isSource ? FontWeights.Bold : FontWeights.SemiBold;
            }
        }
    }

    private Point S(Vec2 v) => new(v.X * _scale, v.Y * _scale);

    private Polygon AddPolygon(Canvas into, Vec2[] pts, Brush fill, Brush? stroke,
        double strokeThickness = 1)
    {
        var poly = new Polygon { Fill = fill, Stroke = stroke, StrokeThickness = strokeThickness };
        SetPolygonPoints(poly, pts);
        into.Children.Add(poly);
        return poly;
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
