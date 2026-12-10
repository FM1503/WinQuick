using WinQuick.Core.Config;

namespace WinQuick.Core.Tests;

/// <summary>
/// 队列「网页链接」条目的输入规范化（PMX #8）。
/// 锁的是两件事：裸域名要补 https://（用户最常见的输入），以及 scheme 白名单 ——
/// 执行侧是 Process.Start + UseShellExecute，任意 scheme 都会交给系统协议处理器，
/// file:/// 之类不该从这条入口进来。
/// </summary>
public class UrlEntryTests
{
    [Fact]
    public void 裸域名_补https()
    {
        Assert.True(UrlEntry.TryNormalize("github.com", out var normalized, out var error));
        Assert.Null(error);
        Assert.StartsWith("https://github.com", normalized, StringComparison.Ordinal);
    }

    [Fact]
    public void 带scheme_原样规范化()
    {
        Assert.True(UrlEntry.TryNormalize("https://github.com/xxx", out var normalized, out _));
        Assert.Equal("https://github.com/xxx", normalized);
    }

    [Fact]
    public void scheme大小写不敏感()
    {
        Assert.True(UrlEntry.TryNormalize("HTTP://github.com", out var normalized, out _));
        Assert.StartsWith("http://github.com", normalized, StringComparison.Ordinal);
    }

    [Fact]
    public void 首尾空白被去()
    {
        Assert.True(UrlEntry.TryNormalize("  github.com/a  ", out var normalized, out _));
        Assert.StartsWith("https://github.com/a", normalized, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void 空输入_失败(string? input)
    {
        Assert.False(UrlEntry.TryNormalize(input, out _, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Theory]
    [InlineData("ftp://x")]
    [InlineData("file:///C:/x")]
    [InlineData("ht tp://x")]
    [InlineData("https://")]
    public void 非白名单或无host_失败(string input)
    {
        Assert.False(UrlEntry.TryNormalize(input, out var normalized, out var error));
        Assert.Equal("", normalized);
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void 带端口_可打开且标签含端口()
    {
        Assert.True(UrlEntry.TryNormalize("http://localhost:8080/a", out var normalized, out _));
        Assert.Equal("http://localhost:8080/a", normalized);
        Assert.Equal("localhost:8080", UrlEntry.LabelFrom(normalized));
    }

    [Fact]
    public void 标签取host()
    {
        Assert.True(UrlEntry.TryNormalize("https://github.com/xxx", out var normalized, out _));
        Assert.Equal("github.com", UrlEntry.LabelFrom(normalized));
    }

    [Fact]
    public void 标签对无法解析的输入_回退原串()
    {
        Assert.Equal("not a url", UrlEntry.LabelFrom("not a url"));
    }
}