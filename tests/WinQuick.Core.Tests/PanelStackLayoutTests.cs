using WinQuick.Core.Geometry;
using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// 整盘计划与命中解析的回归锁：数值逐项对照原型 buildFlat/renderChildFlat 的布局段。
/// 分工：PanelLayout3DTests 锁单面板公式，本类锁「三面板怎么摆 + 点谁中谁」——
/// R2b/R2c 渲染与分流只允许消费本层结果，观感对不上时先用这些数值定位谁漂了。
///
/// r2a-fix2 根因留档：一、上一版钉值把逐角投影当整体缩放（tilt≠0 左右缘同 t 不等高）；
/// 二、快捷盘缘距抄了原型过时注释（23），原型代码实为 18——代码与注释打架以代码为准；
/// 三、Builder 行心从朴素中心式改为原型同款右缘 TR..BR 插值。
/// </summary>
public class PanelStackLayoutTests
{
    private const double Eps = 1e-6;

    private static void Near(double expected, double actual) =>
        Assert.True(Math.Abs(expected - actual) <= 1e-6, $"期望 {expected}，实际 {actual}");

    [Fact]
    public void MainPanel_PrototypeGeometry()
    {
        var plan = PanelStackPlanBuilder.Build(355, 300, 600, mainCount: 8);
        Assert.Equal(316, plan.Main.Height, Eps);
        Assert.Equal(8, plan.Main.Rows);
        // 行带顶边 y 用左缘 TL..BL 插值钉死（RowQuad 取 x0=0 时精确落在左缘）
        var q = plan.Main.Outline();
        var t = (PanelSpec.HeadHeight + 34) / 316.0;
        var band = plan.Main.RowQuad(1, 0.0, 1.0);
        Assert.Equal(q[0].Y + (q[3].Y - q[0].Y) * t, band[0].Y, Eps);

        // 倾角反号真防线（r2a-fix3/reviewer P1；fix5 起注释只写公式不抄数字）：缘点 y=300−94·s(±tilt)，
        // s=900/(900∓160·sin MainTiltDeg)→tilt>0 左缘 s 大、y 更小；MainTiltDeg 反号两缘互换、此线必红
        Assert.True(band[1].Y > band[0].Y);
    }

    [Fact]
    public void QuickPanel_PrototypeEdgeGap18()
    {
        // 原型代码：QUICK_X=82 → 右缘 177；缘距回归 23 必红。
        // 取 20 项：快捷盘纵向放得下，Build 的原始位置不被任何夹取移动，钉的是挑定档常量本身
        //（12 项时快捷盘高 452、中心 300 下缘 526 会碰到底边留白——纵向夹取是另一件事，见 FitLeft 两测）
        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, quickCount: 20);
        Assert.NotNull(plan.Quick);
        Assert.Equal(82, plan.Quick!.CenterX, Eps);
        Assert.Equal(177, plan.Quick.CenterX + PanelStackPlanBuilder.NarrowWidth / 2, Eps);
        Assert.Equal(20, plan.Quick.Count);
    }

    [Fact]
    public void ChildToolPanel_SizePositionRow1()
    {
        // 「工具」13 项——计划层恒单列（#23）：行数=13，ch=30+13·30+14=434；
        // x 随 b2（用户 2026-11-26 挑定 PanelGap 40→8）重算：355+160+8+300/2=673（原来是 705）。
        // 行心 y=主盘右缘 TR..BR 按 (HEAD+(i+0.5)RH)/mH 插值
        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));
        var c = plan.Child!;
        Assert.Equal(1, c.Columns);
        Assert.Equal(13, c.Rows);
        Assert.Equal(434, c.Height, Eps);
        Assert.Equal(673, c.CenterX, Eps);

        // 行心公式链（fix5：手抄小数退役，公式可复算、终值以断言为准）：
        // sR=900/(900+160·sin14°)、TR.Y=300−158·sR、t=(30+51)/316、Δy=316·sR、行心=TR.Y+t·Δy=300−77·sR=226.175
        // b2=217 允许域 [0+217+10, 600−217−10]=[227,373]：226.175 低于下限 227，被抬到 227（双列档 ch=254 时域是 [137,463]、
        // 原值不被夹——这条期望随 #23 恒单列重算，不是放宽）。纵向与 PanelGap 无关，b2 不改这一条。
        Assert.Equal(227, c.CenterY, 0.01); // r2a-fix3 独立钉值替换同式交叉=自洽循环（reviewer P2）
    }

    [Fact]
    public void ChildPanel_ClampsInSmallerArea()
    {
        // areaH=400：单列 13 项 ch=434，单侧半高 217＞可用半区 200，允许域为空；
        // ClampPanelCenterY 是 Max(下限, Min(上限, rowY))——下限 0+217+10=227 最后取胜
        //（盘高已超出可用高时以贴着可用区底边为准）；原双列档 ch=254 时上限是 263，这条旧期望随 #23 恒单列重算
        var plan = PanelStackPlanBuilder.Build(355, 300, 400, 8, 4, (13, 7));
        Assert.Equal(227, plan.Child!.CenterY, Eps);
    }

    [Fact]
    public void ChildPanel_IsAlwaysSingleColumn()
    {
        // #23：计划层不再产出双列（真实菜单是长英文标签，双列每列只剩约 100 单位 → 截断）。
        // 双列的列序映射能力仍在 RowQuad/ChildRowQuad 层（见 PanelSpec.TwoColumnRowQuad_IndexMapping）
        foreach (var count in new[] { 8, 13, 14 })
        {
            var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (count, 1));
            Assert.Equal(1, plan.Child!.Columns);
            Assert.True(plan.Child.SplitColumns == false);
            // 判别位：14 项走单列时高 464（双列会是 254），行带逐行下移
            Assert.Equal(PanelSpec.HeadHeight + count * PanelStackPlanBuilder.ChildRowHeight + PanelSpec.BottomPad, plan.Child.Height, Eps);
            Assert.True(plan.ChildRowQuad(1)[0].Y > plan.ChildRowQuad(0)[0].Y);
        }
    }

    [Fact]
    public void Hit_LayerOrderChildWinsOnOverlap()
    {
        // 人工重叠面：层序与渲染同序 Child→Quick→Main，反了必红
        var main = new PanelSpec(0, 0, 400, 4, 50, 0, 0, false);
        var child = new PanelSpec(0, 0, 400, 2, 50, 0, 0, false);
        var plan = new PanelStackPlan(main, null, child);
        var hit = PanelStackHit.Resolve(0, 0, plan);
        Assert.NotNull(hit);
        Assert.Equal(PanelFace.Child, hit!.Value.Face);
        Assert.Equal(0, hit.Value.Index);
    }

    [Fact]
    public void Hit_MainRowInsideAndHeadBandNull()
    {
        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));
        var mr = plan.MainRowQuad(0);
        var cx = (mr[0].X + mr[2].X) / 2;
        var cy = (mr[0].Y + mr[2].Y) / 2;
        var hit = PanelStackHit.Resolve(cx, cy, plan);
        Assert.NotNull(hit);
        Assert.Equal(PanelFace.Main, hit!.Value.Face);
        Assert.Equal(0, hit.Value.Index);
        // 题带点不属任何行带 → null（原型语义：非行区不改悬停）
        Assert.True(PanelStackHit.Resolve(355, 150, plan) is null);
    }

    private static double QuadMax(Vec2[] quad, bool x)
    {
        var m = double.NegativeInfinity;
        foreach (var p in quad)
            m = Math.Max(m, x ? p.X : p.Y);
        return m;
    }

    [Fact]
    public void FitChild_单列子盘盘体留在画布内_余量不够时先裁余量()
    {
        // 产品余量上限（与 HoloPanelView.ChildReserve 同式）：最大落影 18×1.5、纵向再乘 0.8；视差 X=6×k×0.5、Y=6×0.5×0.5
        var k = HoloMotion.ParallaxGainAtDepth(PanelLayout3D.ChildDepth);
        var reserveRight = 18 * 1.5 + 6 * k * 0.5;
        var reserveBottom = 18 * 1.5 * 0.8 + 6 * 0.5 * 0.5;
        // b2 起 PanelGap=8：13 项单列子盘的名义右缘收窄，投影右缘不再越出 860（旧期望「本来就越界」随 b2 失效）
        var raw = PanelStackPlanBuilder.Build(355, 300, 600, 3, 2, (13, 0));
        Assert.Equal(1, raw.Child!.Columns);
        Assert.True(QuadMax(raw.Child.Outline(), true) <= 860, "b2 新几何：盘体本身已放进画布");

        var fit = PanelStackPlanBuilder.FitChild(raw, 600, reserveRight, reserveBottom,
            out var grantedRight, out var grantedBottom);
        // 一、盘体一个单位都不挪——缘距整段保留（b2 的「近乎贴边」不许被夹没）
        Assert.Equal(raw.Child.CenterX, fit.Child!.CenterX, Eps);
        // 二、余量按实际剩余空间给，给不满就是给不满（不是越界）
        Assert.True(QuadMax(fit.Child.Outline(), true) + grantedRight <= 860 + 1e-9);
        Assert.True(QuadMax(fit.Child.Outline(), false) + grantedBottom <= 600 + 1e-9);
        Assert.True(grantedRight <= reserveRight + 1e-9);
        Assert.True(grantedBottom <= reserveBottom + 1e-9);
        Assert.True(grantedRight < reserveRight - 1, "判别位：这个档位余量本来就要被裁（不裁也能通过的写法是恒真）");
        // 只裁余量、不改尺寸与列数
        Assert.Equal(raw.Child.Height, fit.Child.Height);
        Assert.Equal(raw.Child.Columns, fit.Child.Columns);
    }

    [Fact]
    public void FitChild_放得下则原样返回_底行子盘上移留余量()
    {
        // 3 项子盘（b2 下投影右缘 ≈828）纵向本就放得下——原样返回，一个单位都不动（旧期望的「右移 44.8」随 b2 失效）
        var single = PanelStackPlanBuilder.Build(355, 300, 600, 3, 2, (3, 0));
        Assert.True(single.Child!.Outline().Max(p => p.X) <= 860); // b2 新几何的判别位：盘体本身就在画布内
        var same = PanelStackPlanBuilder.FitChild(single, 600, 31.83, 23.1);
        Assert.Same(single, same);

        // 子盘贴着主盘末行：下缘按投影超出 600（纵向夹取用的是未投影的半高）。b2 只改横向，这一条与 40 档同结论
        var low = PanelStackPlanBuilder.Build(355, 300, 600, 12, 2, (13, 11));
        Assert.True(QuadMax(low.Child!.Outline(), false) > 600); // 判别位：不修本来就出界
        var fit = PanelStackPlanBuilder.FitChild(low, 600, 31.83, 23.1);
        Assert.True(QuadMax(fit.Child!.Outline(), false) + 23.1 <= 600 + 1e-9,
            "纵向仍是旧序（余量一起算）：贴底行的子盘要连落影余量一起上移");
        Assert.True(fit.Child.CenterY < low.Child.CenterY);
    }

    /// <summary>#23：计划层恒单列，但 RowQuad/ChildRowQuad 的双列列序映射能力保留（原型 renderChildFlat 逐式
    /// col=floor(i/rows)、row=i%rows）。这里直接构造双列 PanelSpec 钉住它，免得「计划层不再产出双列」
    /// 顺手把这条通用能力删掉。</summary>
    [Fact]
    public void PanelSpec_TwoColumnRowQuad_IndexMapping()
    {
        var spec = new PanelSpec(0, 0, 300, 13, 30, 0, 0, SplitColumns: true);
        Assert.Equal(2, spec.Columns);
        Assert.Equal(7, spec.Rows);
        var plan = new PanelStackPlan(new PanelSpec(0, 0, 320, 1, 34, 0, 0, false), null, spec);
        var a = plan.ChildRowQuad(1);   // col0 row1
        var b = plan.ChildRowQuad(8);   // col1 row1
        var row0 = plan.ChildRowQuad(7); // col1 row0
        Assert.True(b[0].X - a[0].X > 100);     // 右列比左列右移半盘宽
        Assert.True(b[0].Y > row0[0].Y + 5);    // 同列下一行在下方
        // 单列构造时列序退化为行号（计划层走的就是这条）
        var single = new PanelSpec(0, 0, 300, 13, 30, 0, 0, SplitColumns: false);
        Assert.Equal(1, single.Columns);
        Assert.Equal(13, single.Rows);
    }

    [Fact]
    public void FitChild_无子盘时原样返回()
    {
        var none = PanelStackPlanBuilder.Build(355, 300, 600, 3, 2);
        Assert.Same(none, PanelStackPlanBuilder.FitChild(none, 600, 31.83, 23.1));
    }

    // ================= b2（用户 2026-11-26 挑定）：缘距 8 + 先保缘距、后裁余量 =================

    /// <summary>同一 y 上量到的两缘 x 差（画布单位）。</summary>
    private static double GapAtY(PanelStackPlan plan, double y)
    {
        var main = plan.Main.Outline();
        var child = plan.Child!.Outline();
        static double EdgeAtY(Vec2 top, Vec2 bottom, double y) =>
            top.X + (bottom.X - top.X) * (y - top.Y) / (bottom.Y - top.Y);
        var mainRight = EdgeAtY(main[1], main[2], y);  // 主盘右缘 TR→BR
        var childLeft = EdgeAtY(child[0], child[3], y); // 子盘左缘 TL→BL
        return childLeft - mainRight;
    }

    /// <summary>子盘左缘中点所在 y 上的实测缘距。</summary>
    private static double GapAt(PanelStackPlan plan)
    {
        var child = plan.Child!.Outline();
        return GapAtY(plan, (child[0].Y + child[3].Y) / 2);
    }

    [Fact]
    public void FitChild_b2_名义缘距8_放得下时盘体不动_实测缘距个位数()
    {
        // 默认参数 main=8 / quick=4 / child=10（真实菜单「苹控」10 项），第 6 行展开（原型 CHILD_ROW=6）
        var raw = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (10, 6));
        // (a) 名义缘距：PanelGap=40→8 后，量在子盘自己 y 上的差 ≈12.3（与 40 档同在那一 y 上的差只差 8×透视比；
        //     40 档的 44.29 是量在主盘 y 上的值——两个 y 不同，数值不能直接相减，所以这里钉 b2 自己的量级）
        Assert.Equal(8, PanelStackPlanBuilder.PanelGap, Eps);
        var gap = GapAt(raw);
        Assert.True(Math.Abs(gap - 12.3) <= 1,
            $"b2 实测缘距 {gap:F3}（子盘 y 上应 ≈12.3±1；40 档在同一 y 上是 ≈20）");

        // 产品余量（与 HoloPanelView.ChildReserve 同式）
        var k = HoloMotion.ParallaxGainAtDepth(PanelLayout3D.ChildDepth);
        var reserveRight = 18 * 1.5 + 6 * k * 0.5;
        var reserveBottom = 18 * 1.5 * 0.8 + 6 * 0.5 * 0.5;
        var fit = PanelStackPlanBuilder.FitChild(raw, 600, reserveRight, reserveBottom,
            out var grantedRight, out var grantedBottom);

        // (b1) 只用计划的坐标算，不掺余量：盘体本来就在画布内（b2 收紧后单列子盘不再越界）
        Assert.True(QuadMax(raw.Child!.Outline(), true) <= 860);
        // (b2) 余量充裕时**不裁**：给一个放得下的余量（这里取 0 以外的可行值也算——用「实际剩余」反推）
        var room = 860 - QuadMax(raw.Child.Outline(), true);
        var fitRoomy = PanelStackPlanBuilder.FitChild(raw, 600, room - 0.5, 0,
            out var roomyRight, out _);
        Assert.Same(raw, fitRoomy);                       // 连坐标都没动
        Near(room - 0.5, roomyRight);
        // (b3) 余量不足时裁余量、不裁缘距：**横向**盘体一个单位都不挪、缘距原样；
        // 纵向仍是旧序（余量一起算）——第 6 行展开的子盘贴底下缘，会连落影余量一起上移（y 允许变）
        Assert.Equal(raw.Child.CenterX, fit.Child!.CenterX, Eps);
        Near(gap, GapAt(fit)); // 横向缘距不随纵向平移改变（两盘左右缘都是竖直线）
        Assert.True(grantedRight < reserveRight, "横向余量确实被裁（判别位：不裁的话这条恒假）");
        Assert.True(QuadMax(fit.Child.Outline(), true) + grantedRight <= 860 + 1e-9);
        Assert.True(QuadMax(fit.Child.Outline(), false) + grantedBottom <= 600 + 1e-9);

        // (c) 对照：**旧序**（余量一起算进越界量、直接挪盘）会把这个档位的缘距夹掉一大截。
        // 旧式 overX = 盘体右缘 + 满额余量 − 860 —— 正好是 grantedRight 被裁掉的那一段
        var oldMove = QuadMax(raw.Child.Outline(), true) + reserveRight - 860;
        Assert.True(oldMove > 10, $"对照位：旧序会左移 {oldMove:F2} 单位");
        // 旧序的实际读出：把盘左移 oldMove 后同一 y 上的缘距（必明显小于 b2）
        var oldSeq = raw with { Child = raw.Child with { CenterX = raw.Child.CenterX - oldMove } };
        Assert.True(GapAt(oldSeq) < gap - 8,
            $"旧序缘距 {GapAt(oldSeq):F2} 应比 b2 的 {gap:F2} 小一截（判别位：新序真的把缘距保住了）");
    }

    [Fact]
    public void FitChild_盘体也放不下时_挪盘但缘距不越过名义值()
    {
        // 人为把子盘推到画布外很远（宽子盘 + 大 AreaH 不够）：盘体越界量与缘距下限两条阶梯都要生效
        var raw = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (10, 6));
        var pushed = raw with { Child = raw.Child! with { CenterX = raw.Child.CenterX + 60 } };
        Assert.True(QuadMax(pushed.Child!.Outline(), true) > 860);
        var fit = PanelStackPlanBuilder.FitChild(pushed, 600, 31.83, 0, out var grantedRight, out _);
        // 盘体回到画布内
        Assert.True(QuadMax(fit.Child!.Outline(), true) <= 860 + 1e-9);
        // 缘距没被夹穿（≥ 名义 8 单位再乘两缘透视差，这里只钉下限）
        Assert.True(GapAt(fit) > 0, $"缘距被夹成 {GapAt(fit):F2}（盘面相压）");
        Assert.True(grantedRight >= -1e-9);
    }

    [Fact]
    public void FitLeft_快捷盘左缘越界时整堆右移_缘距与纵向不变()
    {
        // 任务 #22：默认参数（355,300,600,main=8,quick=4）下快捷盘左缘投影 ≈ −13.6（tilt=7° 左缘更近、放大 ~1.3%）
        var raw = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4);
        var reserve = 6 * 0.5 + 2; // 与 HoloPanelView.LeftReserve 同式：满幅视差 + 2 安全边距
        var minRaw = raw.Quick!.Outline().Min(p => p.X);
        Assert.True(minRaw < 0);              // 对照检查：不修就是出画布
        Assert.True(minRaw < reserve);        // 对照检查：连视差余量都不够

        var fit = PanelStackPlanBuilder.FitLeft(raw, 600, reserve);
        var shortfall = reserve - minRaw;
        Assert.True(fit.Quick!.Outline().Min(p => p.X) >= reserve - 1e-9);
        // 整堆平移：主盘与快捷盘同量右移（缘距 18 原样保持），纵向一个都不动
        Assert.Equal(raw.Main.CenterX + shortfall, fit.Main.CenterX, 1e-9);
        Assert.Equal(raw.Quick.CenterX + shortfall, fit.Quick.CenterX, 1e-9);
        Assert.Equal(raw.Main.CenterY, fit.Main.CenterY, Eps);
        Assert.Equal(raw.Quick.CenterY, fit.Quick.CenterY, Eps);
        Assert.Equal(PanelStackPlanBuilder.MainWidth / 2 + PanelStackPlanBuilder.EdgeGap + PanelStackPlanBuilder.NarrowWidth / 2,
            fit.Main.CenterX - fit.Quick.CenterX, 1e-9);
        // 判别位：位置是真的变了，不是「原样返回」
        Assert.True(fit.Main.CenterX > raw.Main.CenterX + 10);
    }

    [Fact]
    public void FitLeft_放得下则原样返回_无快捷盘不适用_子盘跟随平移()
    {
        // 「放得下」判据：快捷盘的 min X ≥ reserveLeft，即整条左缘（含视差满幅）停在画布内。
        // 默认 355/quick=4 的左缘在 −14.2（越界档）——要放得下得把 reserveLeft 取到 −14.24 以下
        var fits = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4);
        var minX = fits.Quick!.Outline().Min(p => p.X);
        Assert.True(minX < 0);                                     // 判别位：默认位置本就出画布
        Assert.Same(fits, PanelStackPlanBuilder.FitLeft(fits, 600, minX - 0.01));

        // 无快捷盘（单盘布局）：左侧收纳不适用
        var noQuick = PanelStackPlanBuilder.Build(355, 300, 600, 8);
        Assert.Same(noQuick, PanelStackPlanBuilder.FitLeft(noQuick, 600, 5));

        // 子盘跟着整堆一起右移，再按右移后的新位置做一次夹取。
        // b2 起横向是「先保缘距」：盘体本来就在画布内，FitChild 不再为余量挪它——所以整堆右移后
        // 子盘横向净位移恰好 = shift（旧的横向旧序会先右移 shift、再被横向余量推回，白跑一趟）。
        // 纵向仍是旧序（余量一起算、不碰缘距）：这条也一并钉住，免得把「横向让位」误扩成纵向。
        var withChild = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (3, 1));
        var reserveLeft = 6 * 0.5 + 2;
        var moved = PanelStackPlanBuilder.FitLeft(withChild, 600, reserveLeft);
        Assert.NotNull(moved.Child);
        var shift = moved.Main.CenterX - withChild.Main.CenterX;
        Assert.True(shift > 10);
        Assert.Equal(shift, moved.Quick!.CenterX - withChild.Quick!.CenterX, 1e-6);
        // 判别位：b2 下未右移时子盘盘体本身就在画布内（右移后更在里面）——收纳不会把盘推出右缘，
        // 也不会再被横向余量夹取往回推
        Assert.True(withChild.Child!.Outline().Max(p => p.X) <= 860);
        // 横向：整堆右移 shift 后子盘右缘会真出画布（840.98→860.22），FitChild 只把它压回 860——
        // 净位移 = shift − 越界量，仍然远大于 0（旧期望里那个「被余量推回 19 个单位」的来源已不存在）
        var shiftChild = moved.Child!.CenterX - withChild.Child.CenterX;
        Assert.True(shiftChild > shift / 2, $"子盘净位移 {shiftChild:F3} 应接近整堆右移量 {shift:F3}");
        Assert.True(shiftChild <= shift + 1e-6, "子盘不会比整堆走得更多");
        Assert.True(moved.Child.Outline().Max(p => p.X) <= 860 + 1e-9);
        Assert.Equal(withChild.Child.CenterY, moved.Child.CenterY, Eps); // 余量 0 → 纵向不挪
    }
}