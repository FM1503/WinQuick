using System.Runtime.ExceptionServices;
using System.Threading;
using WinQuick.App.Hosting;
using WinQuick.App.Radial;
using WinQuick.Core.Config;

namespace WinQuick.Core.Tests;

/// <summary>
/// 「停放中的窗口必须是透明的」这条不变量的接缝级回归锁（r4c 复审 P1）。
///
/// 锁的是**控制器编排**，不是画布本身：<see cref="HoloPanelViewTests"/> 已经证明了
/// HoloPanelView.ResetForDormancy 会把自己压到 0，但漏掉一次**调用**（重建路径没接休眠）
/// 它一个字都测不出来 —— 这正是 r4d 只堵了 FinishHide/Prewarm/RebuildForMenu 三处、
/// 停放态换肤那条路仍然把整品终态留在窗口里的原因。
///
/// 为什么不给 OverlayController 造接口：它本身就能在 STA 线程上独立构造（窗口构造不做映射，
/// 不弹任何界面），驱动的是**真实**的 Show/Hide 编排，比桩可靠。选可见态靠的是窗口的
/// Visibility —— 都在测试线程上同步完成，不依赖 Dispatcher 泵消息。
/// </summary>
public class OverlayDormancyTests
{
    private const double Tolerance = 1e-6;

    /// <summary>两个单例进快捷盘即可 —— 面板堆只要有盘就会建画布，布局细节与这条不变量无关。</summary>
    private static MenuSpec Menu() => new("t", "t",
    [
        new MenuItemSpec { Label = "项一" },
        new MenuItemSpec { Label = "项二" },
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

    private static void Near(double expected, double actual, string what) =>
        Assert.True(Math.Abs(expected - actual) <= Tolerance, $"{what}：期望 {expected}，实际 {actual}");

    [Fact]
    public void 停放态换肤重建_面板堆仍是透明的_可见态重建则不透明()
    {
        OnSta(() =>
        {
            using var overlay = new OverlayController(Menu());

            // ---- 可见态：重建后必须是终态（这条同时是「不许把守卫写成无条件置 0」的判别位）----
            overlay.Show();
            Assert.True(overlay.IsVisible);
            overlay.RebuildForAppearance(RingForm.HoloPanels);
            Near(1.0, overlay.RadialContentOpacity, "可见态重建后");

            // ---- 停放态：先真正睡下去，再走换肤重建 ----
            overlay.ForceHideAndRebuild();
            Assert.False(overlay.IsVisible);
            Near(0.0, overlay.RadialContentOpacity, "刚睡下");

            // 面板堆分支每次重建都整树换新（ApplyHoloCore 不复用画布），新画布出厂不透明度是 1。
            // 不补 `if (!IsVisible) ResetForDormancy()` 的话，这一步之后读到的是 1，
            // 而窗口停在屏外仍在持续提交位图 —— 下次唤出的第一帧露出的就是这份终态。
            overlay.RebuildForAppearance(RingForm.HoloPanels);
            Near(0.0, overlay.RadialContentOpacity, "停放态重建面板堆后");

            // 停放态**切出**面板堆（holo → 轮盘）也走同一条重建：轮盘这边靠就地/复用画布天然是 0，
            // 但守卫必须对两条分支一视同仁 —— 单独验证，免得将来有人只给 holo 分支加了特判。
            overlay.RebuildForAppearance(RingForm.Pie);
            Near(0.0, overlay.RadialContentOpacity, "停放态切回轮盘后");
        });
    }
}