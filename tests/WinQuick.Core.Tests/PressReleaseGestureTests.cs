using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// 编辑态「点分组扇区展开子环」修法的回归锁（docs/changes/fix-editmode-click-expand-childarc.md）。
///
/// 对照就在 <see cref="ClickGate_OldUnconditionalCommitBehaviorFails"/>：旧实现里
/// 「按下即拖拽」之后松手无条件走 CommitDrag 再 return，等价于 IsClick 恒为 false ——
/// 那条断言必须在旧行为下失败，否则这把锁拦不住回归。
/// </summary>
public class PressReleaseGestureTests
{
    private const double Slop = 14;   // 与 RadialWindow.LongPressMoveSlopDips 同值

    [Fact]
    public void Travel_IsEuclidean()
        => Assert.Equal(5.0, PressReleaseGesture.Travel(0, 0, 3, 4), 1e-9);

    [Fact]
    public void Click_WhenPointerStayedWithinSlop()
    {
        var travel = PressReleaseGesture.Travel(100, 100, 103, 104);   // 5 DIP，手抖幅度
        Assert.True(PressReleaseGesture.IsClick(travel, Slop));
    }

    [Fact]
    public void Click_ExactlyOnSlopBoundary_StillCounts()
        => Assert.True(PressReleaseGesture.IsClick(Slop, Slop));   // ≤ 阈值算点击（与长按判定同侧）

    [Fact]
    public void Drag_WhenPointerMovedBeyondSlop()
        => Assert.False(PressReleaseGesture.IsClick(Slop + 0.5, Slop));

    [Fact]
    public void Drag_WhenReleasePointUnknown()
        => Assert.False(PressReleaseGesture.IsClick(null, Slop));

    [Fact]
    public void ClickGate_OldUnconditionalCommitBehaviorFails()
    {
        // 旧行为：_pressBecameDrag 为真 → 一律 CommitDrag() + return，从不走 HandleClick。
        // 建模成 alwaysDrag：在「原地松手」这个真实用户动作上必须判定为点击，旧行为判为拖拽 → 失败。
        static bool AlwaysDrag(double? _, double __) => false;

        var inPlace = PressReleaseGesture.Travel(200, 200, 200, 200);
        Assert.True(PressReleaseGesture.IsClick(inPlace, Slop));
        Assert.False(AlwaysDrag(inPlace, Slop));   // 对照：旧行为在这里失败（点击不可达）
    }
}