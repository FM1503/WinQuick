namespace WinQuick.Core.Radial;

/// <summary>
/// 面板堆拖拽重排的**判别纯逻辑**（用户 2026-11-28 诉求：「SAO 形态不能像轮盘一样自由拖动调整选项顺序」）。
///
/// 为什么抽成纯函数：这里全是「哪一面能拖、松开算不算一次重排、显示下标怎么换回菜单下标」的
/// 可判定问题，而视图层拿不到可复现的指针——写成纯函数才能在单测里把每条反例钉死
/// （Quick 面不可拖、同行松手是空操作、子盘父项下标是**原菜单下标**而非显示下标）。
///
/// 下标有两个空间，混用一项就是「拖动的是一项、改的是另一项」：
/// - **显示下标**：视图里某一面第 i 行（主盘 = 有子项的行，快捷盘 = 叶行，子盘 = 当前组内序号）；
/// - **原菜单下标**：<c>menu.Items</c> 里的位置，重排请求（<see cref="WinQuick.Core.Config.MenuEditor"/>）
///   只认这一个。
/// 「拖到目标行 = 移到目标行的位置」依赖 <c>MenuEditor.Move</c> 的**插入**语义（RemoveAt+Insert，
/// to 是移除之后的下标）——所以这里原样回传目标行下标，不替它减一。
/// </summary>
public static class PanelDragReorder
{
    /// <summary>该面能不能拖拽重排。快捷盘里全是叶项、且没有顺序语义可言（不分组的散项），
    /// 与主盘/子盘共用一套行几何会让「拖到哪一行」变成两套含义，所以整体不提供。</summary>
    public static bool CanDrag(PanelFace face) => face is PanelFace.Main or PanelFace.Child;

    /// <summary>
    /// 松手时的重排计划。<paramref name="released"/> 是松手落点命中的行（盘外/缝上为 null）。
    ///
    /// 返回 null 表示**什么都不做**：不是拖拽态、落点异面、落在盘外、或目标就是源行。
    /// 与轮盘的 CommitDrag 同一套空操作约定（from&lt;0 / to&lt;0 / from==to 都不发请求）——
    /// 两个形态对「没挪动」的反应必须一致，否则用户从轮盘切到面板堆会觉得手感变了。
    /// </summary>
    /// <param name="parentIndex">子盘行重排时的父项**原菜单下标**（由调用方经主盘映射得到）。</param>
    /// <param name="sourceMenuIndex">源行的原菜单下标（调用方按 <paramref name="source"/>.Face 查表）。</param>
    /// <param name="targetMenuIndex">目标行的原菜单下标（同上）。</param>
    public static (int ParentIndex, int From, int To)? Plan(
        bool dragging,
        (PanelFace Face, int Index)? source,
        (PanelFace Face, int Index)? released,
        int parentIndex,
        int sourceMenuIndex,
        int targetMenuIndex)
    {
        if (!dragging) return null;
        if (source is not { } src || released is not { } dst) return null;
        if (src.Face != dst.Face) return null;
        if (!CanDrag(src.Face)) return null;
        if (dst.Index == src.Index) return null;

        return (src.Face == PanelFace.Child ? parentIndex : -1, sourceMenuIndex, targetMenuIndex);
    }

    /// <summary>
    /// 原菜单下标 → 主盘显示行号；不在主盘上返回 -1。
    ///
    /// 两处要用：①重建后「按记录的原下标重新展开子盘」；②子盘重排时把父项换成显示下标。
    /// 为什么找不到就返回 -1 而不是就近取一个：主盘的成员由「是否有子项」决定，
    /// 顺序一变某个分组可能正好掉出主盘（例如被改成了叶项），就近取会把子盘开在别人的分组上。
    /// </summary>
    public static int DisplayRowOf(IReadOnlyList<int> mainMap, int menuIndex)
    {
        for (var i = 0; i < mainMap.Count; i++)
            if (mainMap[i] == menuIndex) return i;
        return -1;
    }
}