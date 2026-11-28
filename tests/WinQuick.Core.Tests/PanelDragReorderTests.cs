using WinQuick.Core.Config;
using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// 面板堆拖拽重排的判别锁（用户 2026-11-28：「SAO 形态不能像轮盘一样自由拖动调整选项顺序」）。
///
/// 锁三件事，每条都配了恒真陷阱的对照：
/// 一、哪些松手算重排（Quick 面/同行/异面/盘外一律空操作）；
/// 二、**下标空间**：Main 的 from/to 是原菜单下标（显示序 ≠ 菜单序，主盘只装分组），
///     Child 的 parent 是父项的原菜单下标、from/to 是组内序号；
/// 三、语义与 MenuEditor.Move 的**插入**对齐——「拖到目标行 = 移到目标行的位置」。
///     最后一条用「应用计划后的最终顺序」断言，并与交换语义对照（换成交换，这条必红）。
/// </summary>
public class PanelDragReorderTests
{
    /// <summary>主盘显示序 → 原菜单下标：0 / 3 是分组，1 / 2 是散项（不在主盘上）。
    /// 这个错位是「显示行号 ≠ 菜单下标」的最小反例。</summary>
    private static readonly int[] MainMap = [0, 3];

    private static MenuSpec Menu() => new("t", "t",
    [
        new MenuItemSpec { Label = "甲", Children = [C("a1"), C("a2"), C("a3"), C("a4")] },
        C("散一"),
        C("散二"),
        new MenuItemSpec { Label = "乙", Children = [C("b1"), C("b2")] },
    ]);

    private static MenuItemSpec C(string label) => new() { Label = label, Action = MenuAction.Launch("a.exe") };

    [Fact]
    public void Quick面永不可拖()
    {
        Assert.False(PanelDragReorder.CanDrag(PanelFace.Quick));
        // 对照：另外两面可拖，否则这条恒真
        Assert.True(PanelDragReorder.CanDrag(PanelFace.Main));
        Assert.True(PanelDragReorder.CanDrag(PanelFace.Child));

        var plan = PanelDragReorder.Plan(true, (PanelFace.Quick, 0), (PanelFace.Quick, 1), -1, 1, 2);
        Assert.Null(plan);
    }

    [Fact]
    public void 目标与源同一行_是空操作()
    {
        var plan = PanelDragReorder.Plan(true, (PanelFace.Main, 1), (PanelFace.Main, 1), -1, 3, 3);
        Assert.Null(plan);
    }

    [Fact]
    public void 不同面_是空操作()
    {
        Assert.Null(PanelDragReorder.Plan(true, (PanelFace.Main, 0), (PanelFace.Child, 2), 0, 0, 2));
        Assert.Null(PanelDragReorder.Plan(true, (PanelFace.Child, 2), (PanelFace.Main, 0), 0, 2, 0));
    }

    [Fact]
    public void 松手在盘外或没进入拖拽态_是空操作()
    {
        Assert.Null(PanelDragReorder.Plan(true, (PanelFace.Main, 0), null, -1, 0, 3));
        Assert.Null(PanelDragReorder.Plan(false, (PanelFace.Main, 0), (PanelFace.Main, 1), -1, 0, 3));
        Assert.Null(PanelDragReorder.Plan(true, null, (PanelFace.Main, 1), -1, 0, 3));
    }

    [Fact]
    public void 主盘行_按原菜单下标回传且父项为根()
    {
        var plan = PanelDragReorder.Plan(true, (PanelFace.Main, 0), (PanelFace.Main, 1), -1,
            MainMap[0], MainMap[1]);
        Assert.Equal((-1, 0, 3), plan);

        // 对照：若把显示行号直接当菜单下标用，会得到 (-1, 0, 1) —— 那是「拖到散一」，
        // 与用户拖的目标行（乙，原下标 3）不是同一项。
        Assert.NotEqual((-1, 0, 1), plan);
    }

    [Fact]
    public void 子盘行_父项是分组自己的原菜单下标_行走组内序号()
    {
        var plan = PanelDragReorder.Plan(true, (PanelFace.Child, 0), (PanelFace.Child, 3), parentIndex: 3,
            sourceMenuIndex: 0, targetMenuIndex: 3);
        Assert.Equal((3, 0, 3), plan);
    }

    [Fact]
    public void DisplayRowOf_找不到返回负一而不是就近取()
    {
        Assert.Equal(0, PanelDragReorder.DisplayRowOf(MainMap, 0));
        Assert.Equal(1, PanelDragReorder.DisplayRowOf(MainMap, 3));
        Assert.Equal(-1, PanelDragReorder.DisplayRowOf(MainMap, 1)); // 散项不在主盘上
        Assert.Equal(-1, PanelDragReorder.DisplayRowOf([], 0));
    }

    /// <summary>
    /// 「拖到目标行 = 移到目标行的位置」：应用计划后，被拖项落在目标行原来的位置上，
    /// 其余项保持相对顺序（插入语义），而不是与被拖目标互换。
    /// </summary>
    [Fact]
    public void 应用计划后_主盘顺序是插入而不是交换()
    {
        var menu = Menu();

        // 主盘把「甲」(0) 拖到「乙」那一行(显示行 1 → 原下标 3)
        var plan = PanelDragReorder.Plan(true, (PanelFace.Main, 0), (PanelFace.Main, 1), -1,
            MainMap[0], MainMap[1])!.Value;
        var (moved, error) = MenuEditor.Move(menu, plan.ParentIndex, plan.From, plan.To);

        Assert.Null(error);
        Assert.Equal(["散一", "散二", "乙", "甲"], moved.Items.Select(i => i.Label));

        // 对照：交换语义给出的是「甲↔乙 对调」，散项位置不动 —— 与上面必然不同。
        var swap = menu.Items.ToList();
        (swap[0], swap[3]) = (swap[3], swap[0]);
        Assert.NotEqual(swap.Select(i => i.Label), moved.Items.Select(i => i.Label));
    }

    /// <summary>子盘行同理：组内顺序按插入挪动，父项不动、其它分组不受影响。</summary>
    [Fact]
    public void 应用计划后_子盘顺序是插入且只动这一组()
    {
        var menu = Menu();
        var plan = PanelDragReorder.Plan(true, (PanelFace.Child, 0), (PanelFace.Child, 2), parentIndex: 0,
            sourceMenuIndex: 0, targetMenuIndex: 2)!.Value;
        var (moved, error) = MenuEditor.Move(menu, plan.ParentIndex, plan.From, plan.To);

        Assert.Null(error);
        Assert.Equal(["a2", "a3", "a1", "a4"], moved.Items[0].Children.Select(c => c.Label));
        Assert.Equal(["b1", "b2"], moved.Items[3].Children.Select(c => c.Label));
        Assert.Equal(menu.Items.Count, moved.Items.Count);
    }

    /// <summary>拖到相邻行（显示行 1 → 0，即子盘第 2 行拖到第 1 行）：插入后它排在原第 1 行前面。</summary>
    [Fact]
    public void 往上拖一行_落在目标行前面的位置()
    {
        var menu = Menu();
        var plan = PanelDragReorder.Plan(true, (PanelFace.Child, 1), (PanelFace.Child, 0), parentIndex: 0,
            sourceMenuIndex: 1, targetMenuIndex: 0)!.Value;
        var (moved, error) = MenuEditor.Move(menu, plan.ParentIndex, plan.From, plan.To);

        Assert.Null(error);
        Assert.Equal(["a2", "a1", "a3", "a4"], moved.Items[0].Children.Select(c => c.Label));
    }
}