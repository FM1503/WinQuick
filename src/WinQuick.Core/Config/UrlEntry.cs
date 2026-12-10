namespace WinQuick.Core.Config;

/// <summary>
/// 队列「网页链接」条目的输入规范化与标签派生（纯函数，单测落点）。
/// 为什么放在 Core：校验规则（scheme 白名单、自动补 https://）是可判定的纯逻辑，
/// 按 AGENTS.md 的分工这类逻辑必须能脱离 UI 单测。
/// </summary>
public static class UrlEntry
{
    /// <summary>
    /// 规范化用户输入。规则：去首尾空白；没有「://」就补 https://（用户最常见的输入是裸域名）；
    /// 必须能解析为绝对 URI 且 scheme ∈ {http, https}（白名单：Process.Start+UseShellExecute
    /// 会把任意 scheme 交给系统协议处理器，file:/// 或更怪的协议不该从这条入口进来）、host 非空。
    /// 错误文案直接面向用户（中文）。
    /// </summary>
    public static bool TryNormalize(string? input, out string normalized, out string? error)
    {
        normalized = "";
        error = null;

        var trimmed = input?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            error = "请输入网址";
            return false;
        }

        // 只有完全没有「://」才补 https://；输入里本来带协议（哪怕是 ftp://、file:///）就原样交给校验，
        // 由白名单拒绝 —— 那样错误文案说的是用户真输入的东西，而不是我们补出来的那个。
        var candidate = trimmed.Contains("://", StringComparison.Ordinal)
            ? trimmed
            : "https://" + trimmed;

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
            !(uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
              uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) ||
            string.IsNullOrEmpty(uri.Host))
        {
            error = $"不是有效的 http/https 网址：{trimmed}";
            return false;
        }

        // 返回 AbsoluteUri 而不是原串：裸域名补出的尾斜杠等规范形态在这里统一收口，
        // 免得每个调用方各自拼一个看起来一样、实际不一样的 URL。
        normalized = uri.AbsoluteUri;
        return true;
    }

    /// <summary>展示标签：host（含端口，用 Authority）；取不到 host 回退完整 URL。</summary>
    public static string LabelFrom(string normalizedUrl)
    {
        return Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri) &&
               !string.IsNullOrEmpty(uri.Authority)
            ? uri.Authority
            : normalizedUrl;
    }
}