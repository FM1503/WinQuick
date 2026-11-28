using System;

namespace WinQuick.Core.Radial;

/// <summary>
/// 按下 → 抬起的最后一道判别：这次松手算「点击」还是「拖拽提交」。
///
/// 先按下就直接进拖拽的场景（编辑态下按下即拖、长按进编辑态）走的是同一条松手路径，
/// 而编辑态下**分组扇区要能点开子环**，否则编辑子项根本进不去。两条语义只能靠
/// 「指针挪了多少」区分（安卓 touch-slop 的做法）：按住在原地松手 = 点击，
/// 挪过阈值 = 用户真的在拖。提取成纯函数是为了让这条判别能单测钉死 ——
/// 曾经的无条件「是拖拽就提交」会让这里恒为拖拽，点击永远不可达。
/// </summary>
public static class PressReleaseGesture
{
    /// <summary>两点间的欧氏距离 —— 与长按取消用的是同一把尺子（DIP）。</summary>
    public static double Travel(double fromX, double fromY, double toX, double toY) =>
        Math.Sqrt((toX - fromX) * (toX - fromX) + (toY - fromY) * (toY - fromY));

    /// <summary>
    /// 这次松手是否算一次点击。<paramref name="travelDips"/> 为 null 表示拿不到抬起时的
    /// 指针位置 —— 那**不算点击**：宁可维持「拖拽提交」的旧行为，也不要凭空猜一个「原地松手」
    /// 去启动程序（点击通路里有叶项执行这条分支的兄弟，猜错代价是误启动）。
    /// </summary>
    public static bool IsClick(double? travelDips, double slopDips) =>
        travelDips is { } travel && travel <= slopDips;
}