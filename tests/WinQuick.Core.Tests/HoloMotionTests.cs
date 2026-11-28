using WinQuick.Core.Design;
using WinQuick.Core.Geometry;
using WinQuick.Core.Motion;
using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// r4a 面板堆动效计划层回归锁：数值逐式钉死原型公式（与 PanelLayout3DTests 同纪律）。
/// r4d 审查修复补三条：视差 Y 不乘深度系数、浮现淡入走入场曲线、收散两通道曲线分离。
/// 任务 #24（2026-11-25）：浮现的离散两闪帧表（EntranceOpacityFrames）已删除，对应的两条单测一并删除——
/// 「闪烁观感不好」是用户判定的观感结论，平滑淡入由 HoloPanelView.PlayEntrance 一条 FromTo 承接，
/// 没有可判定的纯函数留在本层。
/// </summary>
public class HoloMotionTests
{
    private const double Eps = 1e-9;

    [Fact]
    public void ParallaxShift_CenterIsZero_AndSignConvention()
    {
        var c = HoloMotion.ParallaxShift(0.5, 0.5, 6.0, 55);
        Assert.Equal(0.0, c.X, Eps);
        Assert.Equal(0.0, c.Y, Eps);
        var sx = HoloMotion.ParallaxShift(1.0, 0.5, 6.0, 0.0);
        Assert.True(sx.X < 0);   // 指针偏右 → 场景左移（原型 -dx·k）；反号此线必红
        Assert.True(Math.Abs(sx.Y) < Eps);
        var sy = HoloMotion.ParallaxShift(0.5, 1.0, 6.0, 0.0);
        Assert.True(sy.Y > 0);   // 指针偏下 → 场景下移（原型 +dy）
    }

    [Fact]
    public void ParallaxShift_ChildLayerMovesMoreOnXOnly()
    {
        var main = HoloMotion.ParallaxShift(1.0, 0.5, 6.0, 0.0);
        var child = HoloMotion.ParallaxShift(1.0, 0.5, 6.0, PanelLayout3D.ChildDepth);
        var k = HoloMotion.ParallaxGainAtDepth(PanelLayout3D.ChildDepth);
        Assert.Equal(3.0, Math.Abs(main.X), Eps);   // 满幅= (1-0.5)×gain
        Assert.Equal(3.0 * k, Math.Abs(child.X), Eps);
        Assert.True(1.6 < k && k < 1.62); // z=55 → 1.611（原型注释「k≈1.61」）

        // 原型 translate(-dx·k, dy)：深度系数只作用 X。两轴都乘 k 时 child.Y 会是 1.5×1.61，这条必红。
        var mainY = HoloMotion.ParallaxShift(0.5, 1.0, 6.0, 0.0);
        var childY = HoloMotion.ParallaxShift(0.5, 1.0, 6.0, PanelLayout3D.ChildDepth);
        Assert.Equal(1.5, mainY.Y, Eps);          // 满幅=(1-0.5)×gain×0.5
        Assert.Equal(mainY.Y, childY.Y, Eps);
    }

    [Fact]
    public void EaseOutCubic_EndpointsAndMidpoint()
    {
        Assert.Equal(0.0, HoloMotion.EaseOutCubic(0.0), Eps);
        Assert.Equal(1.0, HoloMotion.EaseOutCubic(1.0), Eps);
        Assert.Equal(0.875, HoloMotion.EaseOutCubic(0.5), Eps);
    }

    [Fact]
    public void 收散两通道曲线不同_不透明度取CSS默认ease()
    {
        var motion = new MotionTokens();
        Assert.NotEqual(motion.HoloExitEasing, motion.HoloExitOpacityEasing);
        var css = CubicBezier.Parse("cubic-bezier(0.25,0.1,0.25,1)").Ease(0.5);
        Assert.Equal(css, CubicBezier.Parse(motion.HoloExitOpacityEasing).Ease(0.5), 1e-9);
        Assert.Equal(120, motion.HoloChildHoldMs); // 原型 morphChildPoly 到位后 setTimeout(done,120)
    }

    [Fact]
    public void LerpQuad_EndpointIdentity_AndMidpoint()
    {
        var a = PanelLayout3D.PanelQuad(0, 0, 100, 50, 0, 0);
        var b = PanelLayout3D.PanelQuad(10, 0, 200, 90, 55, 20);
        var t0 = PanelLayout3D.LerpQuad(a, b, 0.0);
        var t1 = PanelLayout3D.LerpQuad(a, b, 1.0);
        var m = PanelLayout3D.LerpQuad(a, b, 0.5);
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(a[i].X, t0[i].X, Eps);
            Assert.Equal(a[i].Y, t0[i].Y, Eps);
            Assert.Equal(b[i].X, t1[i].X, Eps);
            Assert.Equal(b[i].Y, t1[i].Y, Eps);
            Assert.Equal((a[i].X + b[i].X) / 2, m[i].X, Eps);
            Assert.Equal((a[i].Y + b[i].Y) / 2, m[i].Y, Eps);
        }
    }

    [Fact]
    public void ShadowQuads_ThreeLayers_OffsetsAndYFactor()
    {
        var quad = PanelLayout3D.PanelQuad(100, 100, 120, 60, 0, 14);
        var offsets = new double[] { 6, 12, 18 };
        var layers = PanelLayout3D.ShadowQuads(quad, offsets, 0.8);
        Assert.Equal(3, layers.Length);
        for (var l = 0; l < 3; l++)
            for (var i = 0; i < 4; i++)
            {
                Assert.Equal(quad[i].X + offsets[l], layers[l][i].X, Eps);
                Assert.Equal(quad[i].Y + offsets[l] * 0.8, layers[l][i].Y, Eps);
            }
    }

    [Fact]
    public void HitResolve_WithShifts_FollowsPanelMovement()
    {
        // 主盘整体下移 20 单位：行心不再命中（落题带缝），行心+偏移命中同一行——渲染与命中同偏移
        var plan = PanelStackPlanBuilder.Build(355, 300, 600, 8, 4, (13, 1));
        var mr = plan.MainRowQuad(0);
        var cx = (mr[0].X + mr[2].X) / 2;
        var cy = (mr[0].Y + mr[2].Y) / 2;
        var shift = new Vec2(0, 20);
        Assert.Null(PanelStackHit.Resolve(cx, cy, plan, shift, shift, shift));
        var hit = PanelStackHit.Resolve(cx, cy + 20, plan, shift, shift, shift);
        Assert.NotNull(hit);
        Assert.Equal(PanelFace.Main, hit!.Value.Face);
        Assert.Equal(0, hit.Value.Index);
        // 无偏移重载行为不变（旧回归锁的地基）
        Assert.Equal(hit.Value.Face, PanelStackHit.Resolve(cx, cy, plan)!.Value.Face);
    }
}
