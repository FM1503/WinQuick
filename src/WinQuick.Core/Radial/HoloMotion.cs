using System;

namespace WinQuick.Core.Radial;

/// <summary>
/// 全息面板堆动效的纯函数计划层（docs/specs/radial-holo-panels.md §2-2，r4a）。
/// 公式逐式对照 preview/holo-panels-preview.html 的 entrancePanels / vanishReplay /
/// frame / morphChildPoly——原型是观感挑定版，R4b/R4c 的 App 侧只许消费本类结果，
/// 不许在帧回调里另算一套坐标（PanelLayout3D 同款纪律）。
/// r4d（审查修复）两处回到原型原文：视差 Y 不乘深度系数、浮现的 panel 淡入走入场曲线
/// （收散的不透明度曲线在令牌 holoExitOpacityEasing，由 App 侧消费）。
/// 任务 #24（2026-11-25）：原型浮现的离散两闪帧表已删除（用户判闪烁观感不好），
/// 入场透明度改由 App 侧从当前值平滑淡入——本类不再有透明度计划函数。
/// </summary>
public static class HoloMotion
{
    /// <summary>深度→视差增益 k=1+z/90（原型 frame() 同式：子盘 z=55 → ≈1.61，位移最大）。只作用于 X。</summary>
    public static double ParallaxGainAtDepth(double z) => 1.0 + z / 90.0;

    /// <summary>
    /// 视差位移（原型 frame() 同式）：dx=(mx-0.5)·gain、dy=(my-0.5)·gain·0.5，
    /// 原型是 translate(-dx·k, dy)——**只有 X 乘深度系数 k，Y 不乘**（r4a 曾两轴都乘，r4d 审查修复）。
    /// X 通道取负：场景逆行才读得出「跟随」，写反等于盘面追着鼠标跑（单测钉死方向）。
    /// </summary>
    public static (double X, double Y) ParallaxShift(double normX, double normY, double gain, double z)
    {
        var k = ParallaxGainAtDepth(z);
        var dx = (normX - 0.5) * gain;
        var dy = (normY - 0.5) * gain * 0.5;
        return (-dx * k, dy);
    }

    /// <summary>生长缓动 1-(1-t)³（原型 morphChildPoly 同曲线）：起步快、收得稳。</summary>
    public static double EaseOutCubic(double t) => 1.0 - Math.Pow(1.0 - t, 3.0);
}
