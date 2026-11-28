using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using WinQuick.App.Radial;
using WinQuick.Core.Config;
using WinQuick.Core.Design;
using WinQuick.Core.Radial;

namespace WinQuick.Core.Tests;

/// <summary>
/// 「重排落盘之后的子盘恢复」这条链的判别锁（用户 2026-11-28：「选项拖拽调整松开后子盘会重新打开一次，
/// 体验不好」）。锁三件事，每件都留了能红的判别位：
///
/// 一、**恢复是静态的**：重建之后子盘就位，但视图上没有生长钩子（动画没被重放）；
/// 二、**交互式展开没被改掉**：用户点分组行仍走生长（c1 挑定的观感，不能为恢复路径让步）；
/// 三、**按记录值找回行号**：重建前的凭据记的是父项本身，而重排之后主盘行号整体移位——
///     按下标找会指到别人身上（主盘显示行号 ≠ 菜单下标：散项不进主盘）。
///
/// 视图开子盘的入口本身在 HoloPanelViewTests（两条路径同令牌下钩子有/无）；
/// 这里锁的是 RadialWindow 侧怎么把凭据落到新视图上。真实拖拽手势的头尾（按下/过阈值/松手）
/// 要真窗口与真实鼠标，那不是单测能判定的（AGENTS.md §1：手感归用户）。
/// </summary>
public class HoloReorderRestoreTests
{
    /// <summary>两个分组 + 一个散项：散项不进主盘，于是主盘显示行号（0=甲,1=乙）与菜单下标（0,2）错开——
    /// 这是「按下标猜会指错组」的最小反例。</summary>
    private static MenuSpec Menu() => new("t", "t",
    [
        new MenuItemSpec
        {
            Label = "分组甲",
            Children = [new MenuItemSpec { Label = "甲一" }, new MenuItemSpec { Label = "甲二" }],
        },
        new MenuItemSpec { Label = "单例一" },
        new MenuItemSpec
        {
            Label = "分组乙",
            Children = [new MenuItemSpec { Label = "乙一" }, new MenuItemSpec { Label = "乙二" }],
        },
    ]);

    /// <summary>「分组乙」组内 0→1 重排之后的菜单（乙二在前、乙一在后）。Id 必须换：
    /// MenuSpec 是 record，等值构造出来的是同一个实例，而面板堆分支按引用判「菜单变了」（见 MainRowsSwapped）。</summary>
    private static MenuSpec MovedMenu()
    {
        var source = Menu();
        return new MenuSpec("t2", "t",
        [
            source.Items[0],
            source.Items[1],
            new MenuItemSpec { Label = "分组乙", Children = [source.Items[2].Children[1], source.Items[2].Children[0]] },
        ]);
    }

    /// <summary>
    /// 主盘两行对调（分组乙在前）。为什么既换 Id 又换引用：MenuSpec 是 record，
    /// <c>with</c>/等值构造出来的是**同一个实例**，而 ApplyMenuCore 的面板堆分支按引用判「菜单变了」——
    /// 用等值的「新」菜单测，重建根本不会发生（这条在第一次写测例时真踩到了）。
    /// </summary>
    private static MenuSpec MainRowsSwapped()
    {
        var source = Menu();
        return new MenuSpec("t2", "t", [source.Items[2], source.Items[1], source.Items[0]]);
    }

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

    /// <summary>起一个面板堆态的窗口。形态必须在构造时就定：只有这样构造期就建好面板堆树，
    /// 单测才拿得到 `_holo`（产品里形态由配置在 RebuildForSkin 里落定，构造时恒为轮盘）。</summary>
    private static RadialWindow Panels(MenuSpec menu) => new(menu, RingForm.HoloPanels);

    /// <summary>
    /// 子行重排：子盘在用户松手之后**原地回来**，且**不播生长**。
    ///
    /// 判别位三重：IsMorphHooked（恢复退化成 OpenChild 就红）、子盘父项（找错分组就红）、
    /// 子行顺序（顺序没跟上就红）。
    /// </summary>
    [Fact]
    public void 重排后子盘恢复_静态就位且仍指向原分组()
    {
        OnSta(() =>
        {
            var radial = Panels(Menu());
            // 用户先点开「分组乙」（主盘显示行 1、菜单下标 2）
            radial.HoloViewForTest!.OpenChild(1);
            Assert.True(radial.HoloViewForTest!.IsChildOpen);

            radial.RebuildForMenuWithReopenForTest(MovedMenu(), parentIndex: 2);

            var view = radial.HoloViewForTest!;
            Assert.True(view.IsChildOpen);
            Assert.False(view.IsMorphHooked);                        // 用户没在展开任何东西：不许重放生长
            Assert.Equal("分组乙", view.OpenChildSpec?.Item.Label);  // 判别位：按下标找或找错组会红
            Assert.Equal("乙二", view.ChildItemAt(0)?.Label);        // 顺序是重排之后的
        });
    }

    /// <summary>
    /// 用户主动点开子盘仍有生长——恢复路径改成静态不能顺手把交互式的也改了。
    /// 没有这一条，把 OpenChild 一起改成静态照样全绿。
    /// </summary>
    [Fact]
    public void 用户点开子盘_仍走生长()
    {
        OnSta(() =>
        {
            var radial = Panels(Menu());
            radial.HoloViewForTest!.OpenChild(0);
            Assert.True(radial.HoloViewForTest!.IsMorphHooked);
        });
    }

    /// <summary>
    /// 菜单内容真变更（热重载）之后子盘同样静态恢复——这是 fix-holo-settings-child-keep.md 登记的
    /// 「菜单内容真变更时的重建仍会收起子盘」那条已知限制被关掉的锁。改名＝同一分组、内容真变。
    /// </summary>
    [Fact]
    public void 菜单真变更_子盘静态保持_旧已知限制已关()
    {
        OnSta(() =>
        {
            var radial = Panels(Menu());
            radial.HoloViewForTest!.OpenChild(0);

            var source = Menu();
            radial.ApplyMenu(new MenuSpec("t2", "t",
            [
                new MenuItemSpec { Label = "改过名", Children = source.Items[0].Children },
                source.Items[1],
                source.Items[2],
            ]));

            var view = radial.HoloViewForTest!;
            Assert.True(view.IsChildOpen);
            Assert.False(view.IsMorphHooked);
            Assert.Equal("改过名", view.OpenChildSpec?.Item.Label);
        });
    }

    /// <summary>换肤走同一条重建：子盘静态保持。皮肤面板是高频操作，每点一档就重建一次。</summary>
    [Fact]
    public void 换肤重建_子盘静态保持()
    {
        OnSta(() =>
        {
            var radial = Panels(Menu());
            radial.HoloViewForTest!.OpenChild(1);

            radial.RebuildForSkin(RingForm.HoloPanels);

            var view = radial.HoloViewForTest!;
            Assert.True(view.IsChildOpen);
            Assert.False(view.IsMorphHooked);
            Assert.Equal("分组乙", view.OpenChildSpec?.Item.Label);
        });
    }

    /// <summary>
    /// 重排旗标在**轮盘形态**被调用时不得改动轮盘那条路径（本单顺带修掉的既有小 bug）：
    /// 用户是在面板堆里拖的行，与轮盘此刻显示哪一层无关。原来的写法 `_path.SwitchBranch +
    /// ExpandChildArcForPath` 会静默把路径改成「展开那一组」——不重建、无动画，所以连截图都看不出，
    /// 直到用户下次唤出轮盘才发现它先展开着某一组。
    ///
    /// 判别位：轮盘视图里「环 2」在调用前后必须一模一样（IsChildArcVisible 由路径决定）。
    /// </summary>
    [Fact]
    public void 轮盘形态下_重排重开旗标不改轮盘路径()
    {
        OnSta(() =>
        {
            var radial = new RadialWindow(Menu()); // 默认形态＝轮盘
            Assert.False(radial.IsChildArcVisible);

            radial.RebuildForMenuWithReopenForTest(Menu(), parentIndex: 0);

            Assert.False(radial.IsChildArcVisible);
        });
    }
}
