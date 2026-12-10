using System.Windows;
using System.Windows.Input;
using WinQuick.App.Diagnostics;
using WinQuick.App.Interop;
using WinQuick.Core.Config;

namespace WinQuick.App.Radial;

/// <summary>
/// 「添加网页链接」的单输入微对话框（队列条目的一个来源）。
///
/// ## 为什么不用输入框大弹窗/直接写 JSON
///
/// 队列「添加…」已经是一张选择界面；让用户为了加个网址换一条完全不同的流程（去手写
/// launch-queues.json）会把「添加」这件事拆成两套心智。这里只多一问：网址是什么。
///
/// ## 校验只在这里做一次
///
/// 规范化与白名单全在 <see cref="UrlEntry"/>（纯函数、可单测）；本窗只负责把它的判定
/// 翻译成可见的红字，**关闭与否**由判定决定 —— 输错了窗口不关，用户改一改就能重试。
/// </summary>
public partial class UrlEntryWindow : Window
{
    /// <summary>确定时已规范化的网址；取消时为 null。只读属性暴露给调用方。</summary>
    public string? NormalizedUrl { get; private set; }

    internal UrlEntryWindow()
    {
        InitializeComponent();

        SurfaceOps.Watch(this, SurfaceOwner.Panel);
        WindowDrag.Attach(this, TitleBar);

        // 打开即聚焦并全选：用户很可能直接粘贴（粘贴会替换掉全选内容）。
        Loaded += (_, _) =>
        {
            UrlBox.Focus();
            UrlBox.SelectAll();
        };

        // Esc 兜底：与 SystemLocationPicker 同一条规矩（Esc 是第一反应）。
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) DialogResult = false;
        };
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (!UrlEntry.TryNormalize(UrlBox.Text, out var normalized, out var error))
        {
            ErrorText.Text = error ?? "不是有效的网址";
            ErrorText.Visibility = Visibility.Visible;
            UrlBox.Focus();
            return;
        }

        NormalizedUrl = normalized;
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => DialogResult = false;
}