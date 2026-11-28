namespace WinQuick.Core.Radial;

/// <summary>一个字形在局部系里的落位结果（App 侧据此拼一个 MatrixTransform）。</summary>
/// <param name="X">字盒中心投影后的屏幕 x（单位系）。</param>
/// <param name="Y">字盒中心投影后的屏幕 y（单位系）。</param>
/// <param name="AngleRad">该处基线的旋转角（弧度；中位行 0、顶行正、底行负）。</param>
/// <param name="SX">水平缩放 = 共享边 X 差 ÷ 局部宽（a1 的「字距随深度加密」全在这里）。</param>
/// <param name="SY">垂直缩放 = 该处透视系数 s(lxMid)。</param>
/// <param name="Index">该排布属于输入的**第几个字**（0 基）。Skip 档跳过中间某些字时，返回数组比输入短、
/// 且下标不再等于原字序——任何按「返回数组下标 ↔ 原字」对位的消费方都会错格（L 级复审 P2）。
/// 所以这里把原字序随排布一起返回，消费方只许按它配对、不许拿数组下标当字序。</param>
public readonly record struct GlyphPlacement(int Index, double X, double Y, double AngleRad, double SX, double SY)
{
    /// <summary>不带字序的旧构造（Index 默认 −1：连续排布、调用方按顺序消费时用）。</summary>
    public GlyphPlacement(double x, double y, double angleRad, double sx, double sy)
        : this(-1, x, y, angleRad, sx, sy) { }
}

/// <summary>越界字的处理档（L 级复审 P1 修复）：标签 throw（契约）、标题 Skip（逐帧收敛）。</summary>
public enum GlyphOverflow
{
    /// <summary>越界即 throw——标签路径（调用方先裁字宽预算，越界即参数错）。</summary>
    Throw,

    /// <summary>越界字跳过不画、后续字继续排——标题路径（生长期间带宽每帧变）。</summary>
    Skip,
}

/// <summary>
/// 全息面板的文字贴合（原型 preview/textfit-preview.html 的 a1 档，docs/changes/radial-holo-panels-textfit-impl.md）。
///
/// 两阶段：**先在面板局部系排版**（从行带左缘 labelX0 起逐字累加实测字宽，得到每字局部区间 [lx0,lx1]），
/// **再逐字投影**（把局部区间两端投到屏幕，差就是屏幕字宽）。逐字单独做「平移+缩放+旋转」的流式布局必然错乱
/// —— 那是原型第一版被判负的根因；共享边构造保证相邻字既不重叠也不留缝。
///
/// 公式与原型逐式一致（原型是观感挑定版，两份实现不共享代码，观感一致全靠公式一致）：
///   z(lx) = z0 − lx·sinθ     ← 与 PanelLayout3D.PanelQuad 的 zR=z−hw·sin r 同式
///   s(lx) = 900/(900 − z)
///   X = px + lx·s,  Y = py + ly·s
///   ds/dlx = −sinθ·s²/900,  dX/dlx = s + lx·ds/dlx,  dY/dlx = ly·ds/dlx,  a = atan2(dY/dlx, dX/dlx)
///
/// 符号坑（原型 review R1 P1，别踩第二次）：z 必须**减** lx·sinθ，与 PanelQuad 的端点深度同式。
/// 写成加号时整盘的近端/远端尺度反号（左缘 0.9588、右缘 1.0395，方向是反的），观感表现为「字朝反方向扇」。
/// 所以本类的导数只从 <see cref="DSdLx"/> 取——任何地方要 ds/dlx 都调它，不许重抄公式。
/// </summary>
public static class HoloTextFit
{
    /// <summary>相机焦距：与 <see cref="PanelLayout3D.CameraFocal"/> 是同一个值，文字投影必须与面板投影共用。</summary>
    public const double CameraFocal = PanelLayout3D.CameraFocal;

    /// <summary>lx 处的透视系数 s(lx)。</summary>
    public static double S(double lx, double z0, double sinTheta) =>
        CameraFocal / (CameraFocal - (z0 - lx * sinTheta));

    /// <summary>
    /// ds/dlx 的**唯一真源**。负号不是笔误：sinθ&gt;0（tilt&gt;0）时 z 随 lx 增大而减小，s 随之减小。
    /// 反号会让「扇张」整体镜像（顶行的字反而朝下压），单测的方向判别会先红。
    /// </summary>
    public static double DSdLx(double lx, double z0, double sinTheta)
    {
        var s = S(lx, z0, sinTheta);
        return -sinTheta * s * s / CameraFocal;
    }

    /// <summary>画布 x 对 lx 的偏导（原型 hS，「水平推进比」）。</summary>
    public static double DXdLx(double lx, double z0, double sinTheta) =>
        S(lx, z0, sinTheta) + lx * DSdLx(lx, z0, sinTheta);

    /// <summary>画布 y 对 lx 的偏导（同一行内基线斜率的来源；中位行 ly=0 时恒为 0）。</summary>
    public static double DYdLx(double lx, double ly, double z0, double sinTheta) =>
        ly * DSdLx(lx, z0, sinTheta);

    /// <summary>该点基线的旋转角 = atan2(dY/dlx, dX/dlx)。</summary>
    public static double AngleAt(double lx, double ly, double z0, double sinTheta) =>
        Math.Atan2(DYdLx(lx, ly, z0, sinTheta), DXdLx(lx, z0, sinTheta));

    /// <summary>局部点 (lx,ly) → 屏幕点（单位系）。</summary>
    public static (double X, double Y) Project(double px, double py, double lx, double ly, double z0, double sinTheta)
    {
        var s = S(lx, z0, sinTheta);
        return (px + lx * s, py + ly * s);
    }

    /// <summary>
    /// 逐字排布（阶段 1 布局 + 阶段 2 投影）：从左缘 labelX0 起按实测字宽逐字累加出局部区间，
    /// 每字输出共享边构造的四量：
    ///   lx0/lx1 = 该字局部左右边（前字的 lx1 就是后字的 lx0 → 相邻字投影后首尾相接）
    ///   X       = X(lx0) 与 X(lx1) 的中点
    ///   SX      = (X(lx1) − X(lx0)) / 局部宽
    ///   SY      = s(lxMid)
    ///   Angle   = AngleAt(lxMid, baselineV)
    ///
    /// 测量失败与越界一律 throw（口径与原型一致）：产品侧不许静默保底——「字宽恰等于字号」是本项目
    /// 测量类 bug 的惯犯签名，静默的那一次没人看得见。调用方（App）负责把测量失败降级成「该行退回水平排布」。
    /// **标题模式**（<paramref name="overflow"/>=<see cref="GlyphOverflow.Skip"/>）是唯一例外：生长期间题带
    /// 每帧都在变宽，窄带放不下后面的字是正常状态，按「跳过、随带变宽逐字补出」处理（见该重载的注释）。
    /// </summary>
    /// <param name="px">盘心屏幕 x（单位系）。</param>
    /// <param name="py">盘心屏幕 y（单位系）。</param>
    /// <param name="w">盘宽（局部系，与 PanelSpec.Width 同单位）。</param>
    /// <param name="h">盘高（局部系；本函数只用于判 baselineV 不越盘高/2，越界即参数错）。</param>
    /// <param name="z0">盘深（0=主盘/快捷盘，PanelLayout3D.ChildDepth=子盘）。</param>
    /// <param name="sinTheta">sin(倾角)。</param>
    /// <param name="labelX0">标签起点（局部 u，=行带左缘 + inset）。</param>
    /// <param name="baselineV">基线所在行的局部 v（=字形纵向中心所在行）。</param>
    /// <param name="glyphs">逐字（已拆成单字；拆字由 <see cref="Split"/> 提供，代理对不许拆开）。</param>
    /// <param name="glyphWidths">逐字实测宽（局部单位），与 <paramref name="glyphs"/> 一一对应。</param>
    /// <param name="iconSkip">行末让出的距离（▸ 占位，局部单位）；本函数不消费它，仅作契约声明。</param>
    public static GlyphPlacement[] Layout(double px, double py, double w, double h, double z0, double sinTheta,
        double labelX0, double baselineV, string[] glyphs, double[] glyphWidths, double iconSkip = 0)
        => Layout(px, py, w, h, z0, sinTheta, labelX0, baselineV, glyphs, glyphWidths, iconSkip,
            GlyphOverflow.Throw);

    /// <summary>
    /// 越界档（L 级复审 P1 修复后新增）：<see cref="GlyphOverflow.Throw"/> = 标签路径（原行为，
    /// 调用方负责先把放不下的字裁掉再进来）；<see cref="GlyphOverflow.Skip"/> = **标题模式**——
    /// 起点或字盒落在盘体之外的字**跳过不画**（返回的数组比输入短），后续字继续排。
    ///
    /// 为什么标题要单独一档、而不是让标签也 Skip：标签是「一行文字的宽度预算」，越界意味着这条预算算错了，
    /// 静默跳过会让一行字中间少几个字而没人发现（本项目「字宽恰等于字号」这类保底值的惯犯签名）——
    /// 标签侧宁可 throw 让调用方降级并记账。标题则相反：生长期间题带的横向范围每帧都在变
    /// （起点是主盘行带、终点是子盘），**窄带放不下后面的字是正常状态**，正确的读法是「随带变宽逐字补出」。
    /// 所以两档不是风格差异，是两种语义：标签=契约、标题=逐帧收敛。
    /// </summary>
    /// <param name="maxLocalX">可选右界（局部量，≤ 盘半宽）：字盒右缘越出它即按 <paramref name="overflow"/> 处理。
    /// 生长标题用它把字限制在**当前帧题带**的宽度内（题带比盘窄），标签路径不传。</param>
    public static GlyphPlacement[] Layout(double px, double py, double w, double h, double z0, double sinTheta,
        double labelX0, double baselineV, string[] glyphs, double[] glyphWidths, double iconSkip,
        GlyphOverflow overflow, double? maxLocalX = null)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        ArgumentNullException.ThrowIfNull(glyphWidths);
        if (glyphWidths.Length != glyphs.Length)
            throw new ArgumentException(
                $"字宽个数 {glyphWidths.Length} 与字数 {glyphs.Length} 不一致（逐字宽必须一一对应）");
        _ = iconSkip; // 让出量由调用方在选字宽时预留；投影本身不关心行末标记

        var hw = w / 2.0;
        if (Math.Abs(baselineV) > h / 2.0)
            throw new ArgumentException($"基线 v={baselineV:F3} 越出盘高半幅 {h / 2.0:F3}（局部系原点在盘心）");

        var result = new List<GlyphPlacement>(glyphs.Length);
        var lx = labelX0;
        for (var i = 0; i < glyphs.Length; i++)
        {
            var gw = glyphWidths[i];
            if (!(gw > 0) || double.IsNaN(gw) || double.IsInfinity(gw))
                throw new ArgumentException(
                    $"字「{glyphs[i]}」宽 {gw} 无效（必须 >0 的有限值）—— 测量失败不许静默保底");

            var lx0 = lx;
            var lx1 = lx + gw;
            // 左缘守卫（L 级复审 P1）：局部右缘越出半宽在两种档里都是「这个字放不下」；
            // 左缘 < −hw 只在标题模式里出现（起点由题带 A 点反算，生长中 A 点会落到盘外），
            // 标签路径的 labelX0 由调用方保证在盘内，越界即参数错，仍要 throw。
            // 左缘：标签模式（无 maxLocalX）仍守盘左缘；标题模式（有 maxLocalX）**不**守——
            // 生长起点的题带整条落在盘外（子盘左侧），那时「在盘外」是正常的，真正该丢的是排到带之外的字。
            var leftOut = lx0 < -hw;
            var rightOut = lx1 > hw || (maxLocalX is { } cap && lx1 > cap);
            if (leftOut || rightOut)
            {
                // 标签档：越界是参数错，必抛（调用方先裁字宽预算，不许静默丢字）
                if (overflow == GlyphOverflow.Throw)
                    throw new ArgumentException(
                        leftOut
                            ? $"字「{glyphs[i]}」局部左缘 {lx0:F3} 越出盘左缘 {(-hw):F3}（第 {i} 字、宽 {gw:F3}）"
                            : $"字「{glyphs[i]}」局部右缘 {lx1:F3} 越出盘半宽 {hw:F3}（第 {i} 字、宽 {gw:F3}）");
                // 标题档：整行都排到盘左之外（生长起点的题带在子盘左侧）→ 这一帧整行不出，
                // 不是「一个字一个字跳过」——否则带变宽时会出现「盘外那几个字先冒出来」的错位。
                if (leftOut && lx1 <= -hw)
                    return [];
                // 起点在盘内、但本字右缘越出盘/带：跳过它，随带变宽逐字补出
                lx = lx1;
                continue;
            }

            var lxMid = (lx0 + lx1) / 2.0;
            var (x0, _) = Project(px, py, lx0, baselineV, z0, sinTheta);
            var (x1, _) = Project(px, py, lx1, baselineV, z0, sinTheta);
            var (xc, yc) = Project(px, py, lxMid, baselineV, z0, sinTheta);
            result.Add(new GlyphPlacement(
                i, xc, yc,
                AngleAt(lxMid, baselineV, z0, sinTheta),
                (x1 - x0) / gw,
                S(lxMid, z0, sinTheta)));
            lx = lx1;
        }
        return result.ToArray();
    }

    /// <summary>
    /// 拆成单字（代理对不拆）。为什么不用 string[i]：UTF-16 下 emoji 与部分罕见字是代理对，
    /// 按 char 拆会把一个显示为一个字的东西拆成两个「半个字」，两个都测不出宽、又都画成豆腐块。
    /// </summary>
    public static string[] Split(string label)
    {
        var list = new List<string>(label.Length);
        var i = 0;
        while (i < label.Length)
        {
            var len = i + 1 < label.Length && char.IsSurrogatePair(label[i], label[i + 1]) ? 2 : 1;
            list.Add(label.Substring(i, len));
            i += len;
        }
        return list.ToArray();
    }

    /// <summary>整行标签在局部系里的总宽（排版用；越界判定仍以 <see cref="Layout"/> 的逐字守卫为准）。</summary>
    public static double TotalWidth(ReadOnlySpan<double> glyphWidths)
    {
        var sum = 0.0;
        foreach (var w in glyphWidths)
            sum += w;
        return sum;
    }
}