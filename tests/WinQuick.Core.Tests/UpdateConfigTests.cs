using WinQuick.App.Config;
using WinQuick.Core.Config;

namespace WinQuick.Core.Tests;

/// <summary>
/// updates 配置段的三条底线：旧配置缺段=默认开（升级不丢静默检查）、显式关闭能往返、
/// 渲染模板必须含该段（漏段=保存即重置 —— 皮肤字段踩过的坑，见 docs/changes/fix-skin-form-persistence.md）。
/// PMX #9 顺带收口同族缺陷 —— shellMenu 曾被模板硬编码 true、trimMemoryWhenIdle 曾被模板漏键，
/// 取消勾选/显式关闭都会在下次保存被静默重置。
/// </summary>
public class UpdateConfigTests
{
    [Fact]
    public void 旧配置缺段_默认开启静默检查()
    {
        var parsed = AppConfig.Parse("""{ "version": 1 }""");
        Assert.True(parsed.Updates.AutoCheck);
    }

    [Fact]
    public void 显式关闭_渲染解析往返保持()
    {
        var config = new AppConfig { Updates = new UpdateConfig { AutoCheck = false } };
        var round = AppConfig.Parse(ConfigStore.RenderConfig(config));
        Assert.False(round.Updates.AutoCheck);
    }

    [Fact]
    public void 渲染模板含_updates段_且默认渲染往返为开()
    {
        var round = AppConfig.Parse(ConfigStore.RenderConfig(new AppConfig()));
        Assert.True(round.Updates.AutoCheck);
    }

    [Fact]
    public void shellMenu_关闭态_渲染解析往返保持()
    {
        var config = new AppConfig { ShellMenu = false };
        var round = AppConfig.Parse(ConfigStore.RenderConfig(config));
        Assert.False(round.ShellMenu);
    }

    [Fact]
    public void trimMemoryWhenIdle_关闭态_渲染解析往返保持()
    {
        var config = new AppConfig { Behavior = new BehaviorConfig { TrimMemoryWhenIdle = false } };
        var round = AppConfig.Parse(ConfigStore.RenderConfig(config));
        Assert.False(round.Behavior.TrimMemoryWhenIdle);
    }

    [Fact]
    public void trimMemoryWhenIdle_默认渲染往返为开()
    {
        var round = AppConfig.Parse(ConfigStore.RenderConfig(new AppConfig()));
        Assert.True(round.Behavior.TrimMemoryWhenIdle);
    }

    // ---------------------------------------------------------------- 按键写入（v1.4.1 架构改造）
    //
    // 架构口径：**用户配置只能由用户操作变更，程序路径无权整份覆写。**
    // 设置面板/换肤只提交自己被点的那一个键，落盘时基底取磁盘最新值。
    // 下面几条锁的就是这条规则 —— 它们是纯函数测试，不需要文件系统。

    [Fact]
    public void 按键写入_未提及的键保留基底值()
    {
        var basis = new AppConfig
        {
            Hotkey = "Ctrl+Alt+Q",
            Updates = new UpdateConfig { AutoCheck = true },
            ShellMenu = false,
            Appearance = new AppearanceConfig { DimOpacity = 0.5 },
        };

        var (json, error, next) = ConfigStore.ApplyMutations(
            basis, [c => c with { Hotkey = "Ctrl+Shift+Z" }]);

        Assert.Null(error);
        Assert.NotNull(json);
        Assert.NotNull(next);
        Assert.Equal("Ctrl+Shift+Z", next.Hotkey);

        // 三个「没被提及」的键必须原样 —— 整份快照写回就是在这里丢掉它们的。
        Assert.True(next.Updates.AutoCheck);
        Assert.False(next.ShellMenu);
        Assert.Equal(0.5, next.Appearance.DimOpacity);
    }

    [Fact]
    public void 按键写入_多变更按序叠加()
    {
        var basis = new AppConfig { Updates = new UpdateConfig { AutoCheck = true }, ShellMenu = false };

        var (_, error, next) = ConfigStore.ApplyMutations(basis,
        [
            c => c with { Updates = c.Updates with { AutoCheck = false } },
            c => c with { ShellMenu = true },
        ]);

        Assert.Null(error);
        Assert.NotNull(next);
        Assert.False(next.Updates.AutoCheck);
        Assert.True(next.ShellMenu);
    }

    [Fact]
    public void 按键写入_非法合并整体拒绝()
    {
        // 单独看两条都合法（100 在 0–600、80 在 0–1200），合起来才违反「收起必须慢于展开」。
        // 校验放在叠加之后整体做，正是为了抓到这种情况。
        var basis = new AppConfig
        {
            Behavior = new BehaviorConfig { HoverOpenDelayMs = 100, HoverCloseDelayMs = 300 },
        };

        var (json, error, next) = ConfigStore.ApplyMutations(
            basis, [c => c with { Behavior = c.Behavior with { HoverCloseDelayMs = 80 } }]);

        Assert.Null(json);
        Assert.Null(next);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void 按键写入_渲染文本含注释与全部键()
    {
        var (json, error, _) = ConfigStore.ApplyMutations(
            new AppConfig(), [c => c with { ShellMenu = false }]);

        Assert.Null(error);
        Assert.NotNull(json);
        // 模板注释必须还在：这个文件是给人看的，设置类写入也走同一份渲染。
        Assert.Contains("// ", json);
        Assert.Contains("\"autoCheck\"", json);
        // 落下去的必须是叠加后的值，而不是基底那份的默认 true。
        var round = AppConfig.Parse(json);
        Assert.False(round.ShellMenu);
    }
}
