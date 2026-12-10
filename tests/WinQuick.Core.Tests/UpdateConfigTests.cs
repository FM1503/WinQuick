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
}
