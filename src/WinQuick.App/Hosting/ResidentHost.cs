using System.IO;
using System.Windows;
using System.Windows.Threading;
using WinQuick.App.Diagnostics;
using WinQuick.App.Design;
using WinQuick.App.Radial;
using WinQuick.App.Tray;
using WinQuick.App.Actions;
using WinQuick.App.Config;
using WinQuick.App.Interop;
using WinQuick.App.Settings;
using WinQuick.Core.Config;
using WinQuick.Core.Geometry;
using WinQuick.Core.Hotkey;
using WinQuick.Core.Interaction;

namespace WinQuick.App.Hosting;

/// <summary>
/// 常驻模式的装配：把热键、覆盖层、托盘、会话监听接在一起。
///
/// 启动顺序是有讲究的：
/// 1. 单实例检查放最前 —— 重复启动不该白做一遍预热再退出
/// 2. 覆盖层预热在注册热键之前 —— 保证第一次按下热键就已经是热的
/// 3. 热键最后注册 —— 它是唯一会立刻引入用户可见行为的环节
/// </summary>
public sealed class ResidentHost : IDisposable
{
    /// <summary>
    /// 钩子健康自检间隔。Win7+ 上钩子回调超时会被系统**静默摘掉**且不通知应用，
    /// 所以只能靠周期性重装来兜底。5 秒一次，检查本身是零成本的。
    /// </summary>
    private static readonly TimeSpan HookHealthInterval = TimeSpan.FromSeconds(5);

    private readonly SingleInstance _singleInstance = new();
    private readonly ConfigStore _config = new();
    private readonly ConfigReloadResult _initialLoad;

    /// <summary>配置写盘的去抖计时器。设置面板每拖一格滑块都会触发一次改动，
    /// 逐个写盘既无必要也伤磁盘。</summary>
    private readonly DispatcherTimer _saveDebounce;

    /// <summary>上一次已知的菜单内容签名，用来判断菜单是否**真的**变了。</summary>
    private string _menuSignature = "";

    /// <summary>启动队列执行器。它按自己的节奏在后台线程跑，这里只负责接线与提示。</summary>
    private readonly LaunchQueueRunner _queueRunner = new();

    /// <summary>上一次已知的队列内容签名，理由同 <see cref="_menuSignature"/>。</summary>
    private string _queueSignature = "";
    private MenuSpec _menu;
    private readonly HotkeyManager _hotkeys;
    private readonly OverlayController _overlay;
    private readonly SessionWatcher _session;
    private readonly SystemThemeWatcher _systemTheme;
    private readonly TrayHost _tray;

    /// <summary>更新检查器。「关于与更新」分区与启动静默检查共用一份（含已下载状态）。</summary>
    private readonly Updates.UpdateChecker _updater = new();
    private readonly DispatcherTimer _hookHealthTimer;

    private bool _disposed;

    public ResidentHost()
    {
        _hotkeys = new HotkeyManager();
        // 先读配置。首次运行会写出一份带注释的 config.json，
        // 以及一份由当前装配结果序列化出来的 menus.json（填好真实路径，可直接改）。
        _initialLoad = _config.LoadOrCreateDefaults();
        _menu = _config.Menu;

        _overlay = new OverlayController(_menu);
        _overlay.ApplyDimOpacity(_config.Config.Appearance.DimOpacity);
        _session = new SessionWatcher();
        _systemTheme = new SystemThemeWatcher();
        // 「跟随系统」皮肤在系统切明暗/强调色时即时重应用（spec §5）。
        // 只有当前皮肤就是 system 时才动 —— 别的皮肤不该被系统主题打断。
        _systemTheme.ThemeChanged += (_, _) =>
        {
            if (TokenStore.CurrentSkinId != SystemSkin.Id) return;
            RunOnUi(() =>
            {
                TokenStore.ApplySkin(SystemSkin.Id);
                // 轮盘把令牌缓存在自己身上，必须显式重建（同 OnSkinChanged）；
                // 形态从配置取，与 ApplyConfiguredAppearance 同一条路径。
                _overlay.RebuildForAppearance(RingForms.Parse(_config.Config.Appearance.Form));
            });
        };
        _tray = new TrayHost(_overlay);

        // 托盘「设置…」的回调在这条装配线上注入：托盘自己不认识设置窗口，
        // 而漏掉这行时菜单项是静默空操作（OpenSettings?.Invoke() 对 null），
        // 既不弹窗也不进崩溃日志 —— 用户看到的就是「点了没反应」。
        // OpenSettings 带可选参数（气泡直达「关于」），方法组不能转 Action —— 用 lambda 显式接线。
        _tray.OpenSettings = () => OpenSettings();

        _hotkeys.Pressed += (_, _) => _overlay.Toggle();
        _overlay.ItemActivated += OnItemActivated;
        _overlay.AddItemRequested += OnAddItemRequested;
        _overlay.SectorEditRequested += OnSectorEditRequested;
        _overlay.AddGroupRequested += OnAddGroupRequested;
        _overlay.ReorderRequested += OnReorderRequested;
        _overlay.ExitRequested += (_, _) => Application.Current.Shutdown(0);
        _overlay.SettingsMutated += (_, mutation) => OnSettingsMutated(mutation);
        _overlay.SkinChanged += (_, e) => OnSkinChanged(e.SkinId, e.Form);
        _overlay.SetHotkeyProbe(spec => _hotkeys.ProbeTemporarily(spec));
        _overlay.SetSettingsSource(_config.Config);

        // 设置面板「启动队列」分区的取数与保存。
        // · 取数直接交 ConfigStore.Queues：那是热重载之后的那一份，与托盘菜单、执行器看到的是同一份；
        // · 保存成功后 SaveQueues 会**就地**把 ConfigStore.Queues 换成刚写下去的这份，分区紧接着
        //   的回拉拿到的就是新数据。原来靠 400ms 防抖热重载，中间那半秒回拉拿到的是旧列表 ——
        //   实测表现为新建的队列消失、删除的还在；这里不需要再做通知；
        // · 保存失败用托盘气泡说明原因（与「无法保存菜单」同一套提示方式），返回 false 让调用方不刷新。
        _overlay.SetQueueEditorBinding(
            () => _config.Queues,
            queues =>
            {
                if (_config.SaveQueues(queues, out var error)) return true;

                _tray.ShowBalloon("WinQuick 无法保存启动队列", error ?? "未知原因");
                return false;
            });

        // 「关于与更新」分区的检查与重启：面板不认识 UpdateChecker（宿主的职责），
        // 经 OverlayController 转发接缝注入 —— 与 SetHotkeyProbe 同一套模式。
        // 检查返回给面板的是一句状态文案；重启只在下载就绪后由用户显式点击。
        _overlay.SetUpdateHooks(
            async () =>
            {
                var info = await _updater.CheckAsync();
                if (info is null)
                    return _updater.IsSupported ? "已是最新版本" : "（开发目录运行，不支持在线更新）";
                var ok = await _updater.DownloadAsync(info);
                return ok
                    ? $"新版本 {info.TargetFullRelease.Version} 已就绪，可立即更新"
                    : $"发现新版本 {info.TargetFullRelease.Version}，下载失败（稍后再试）";
            },
            () =>
            {
                // 更新重启前必须**同步冲刷**待落盘的改动：Velopack 的 ApplyUpdatesAndRestart
                // 会直接结束本进程去安装，WPF 的 OnExit（Dispose 里那次 PersistSettings）根本不会跑。
                // 不在这里冲刷，去抖窗内最后 500ms 的设置（典型就是「勾上自动检查更新 → 立即更新」）
                // 会随旧进程一起消失 —— 升级重启后又回到未勾选，用户看到的正是「更新后勾选丢了」。
                _saveDebounce?.Stop();
                PersistSettings();

                if (_updater.CachedTarget is { } target) _updater.ApplyAndRestart(target);
            });

        ActionExecutor.Completed += OnActionCompleted;

        _queueRunner.Started += queue => RunOnUi(() =>
            _tray.ShowBalloon("WinQuick 启动队列", $"开始执行「{queue.Name}」：{queue.Items.Count} 项"));
        _queueRunner.Finished += OnQueueFinished;
        _queueRunner.Stopped += (queue, executed) => RunOnUi(() =>
            _tray.ShowBalloon("启动队列已停止", $"「{queue.Name}」已停止，之前完成了 {executed} 项"));

        _session.SessionLocked += (_, _) => _overlay.Hide();
        _session.SessionUnlocked += OnSessionUnlocked;

        _hookHealthTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = HookHealthInterval,
        };
        _hookHealthTimer.Tick += (_, _) =>
        {
            CheckHookHealth();
            EnsureShellMenuInstalled();
        };

        _saveDebounce = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(500),
        };
        _saveDebounce.Tick += (_, _) =>
        {
            _saveDebounce.Stop();
            PersistSettings();
        };
    }

    /// <summary>本进程是否是首个实例。false 时调用方应当直接退出。</summary>
    public bool IsFirstInstance => _singleInstance.IsFirstInstance;

    public void Start()
    {
        _singleInstance.ListenForActivation(() =>
            Application.Current.Dispatcher.BeginInvoke(() => _overlay.Show()));

        // 皮肤与形态要在**预热之前**装上：预热会真的渲染一次轮盘，
        // 那一次就该是用户配置的样子（否则第一次唤出会先看到默认皮肤再跳变）。
        ApplyConfiguredAppearance();

        _overlay.Prewarm();

        // 事件驱动地重申置顶：只在「别人抢到前台」时动手，平时一次 SetWindowPos 都不发。
        // 无条件定时重申会让分层窗口持续重新合成 —— 那是闪烁的来源。
        _overlay.StartZOrderWatching();

        var hotkey = ResolveHotkey();
        var result = _hotkeys.Apply(hotkey, _config.Config.AllowHookFallback);
        WarnIfHotkeyDegraded(result);

        // 开机自启只在首次运行时按配置写一次。之后注册表就是事实来源 ——
        // 每次启动都按配置覆盖的话，用户从托盘关掉自启后，下次启动又会被配置打开。
        if (_config.DefaultsWereCreated) AutoStart.SetEnabled(_config.Config.Startup.AutoStart);

        // 自启路径自愈：从旧 publish 目录迁到 Velopack 安装目录后，Run 项仍指旧位置。
        AutoStart.RepairStalePath();

        _menuSignature = _config.SerializeMenu(_menu);

        // 右键菜单项与当前菜单对齐。启动时做一次：程序可能被移动过，
        // 而注册表里还留着指向旧路径的命令（那种菜单项点了毫无反应）。
        SyncShellMenu();

        // 启动我们的那次右键点击可能留下了请求（没有实例在跑时就是这条路径）。
        ApplyPendingShellRequest();

        _config.StartWatching();
        _config.Changed += OnConfigChanged;

        // 启动静默检查更新：延迟 15 秒避开开机高负载（与启动队列同一考量）。
        // 检查/下载全程静默，仅下载完成时气泡提示；重启永远由用户显式触发。
        if (_config.Config.Updates.AutoCheck)
        {
            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(15)).ConfigureAwait(false);
                RunOnUi(() => _ = CheckForUpdatesQuietly());
            });
        }

        // 首次加载就有问题时也要提示 —— 但注意此时订阅的改动事件已经生效，
        // 后续每次热重载都会独立提示，不会漏报。
        if (!_initialLoad.AllOk) ReportConfigProblems(_initialLoad);

        // 托盘里的「启动队列」子菜单按当前配置建一次；之后由 OnConfigChanged 在签名变化时重建。
        RefreshQueueMenu();

        _hookHealthTimer.Start();
    }

    /// <summary>
    /// 热键注册失败或降级到钩子时给出明确反馈。
    /// 这一步不能省：热键是这个工具唯一的入口，用户遇到 1409 却没有任何提示的话，
    /// 会以为程序坏了。托盘气泡 + 崩溃日志双写。
    /// </summary>
    private void WarnIfHotkeyDegraded(HotkeyApplyResult result)
    {
        if (!result.Success)
        {
            CrashLog.Write("热键注册失败", new InvalidOperationException(result.Message));
            _tray.ShowBalloon("WinQuick", "热键注册失败。" + result.Message);
            return;
        }

        if (result.NeedsLiveVerification)
        {
            // 钩子装上了不等于按键能到达 —— 系统层消费的组合会静默无效。
            // 所以这里只提示"需要确认"，不谎报成功。
            CrashLog.Write("热键降级到钩子", new InvalidOperationException(result.Message));
            _tray.ShowBalloon("WinQuick",
                $"已改用键盘钩子接管 {_hotkeys.Current}。请按一次确认有效；" +
                "若无效，说明该组合被系统占用，需要换一个。");
        }
    }

    /// <summary>
    /// 某个项被点击（任意一层）。参数是它在菜单树里的**完整路径**。
    ///
    /// 顺序是刻意的：**先收界面，再执行动作**。
    /// 反过来的话，新启动的程序窗口会先冒出来、再被覆盖层挡住一下，观感像闪屏。
    /// 而且 Hide() 会立刻把前台焦点还给用户原来的窗口，这是「按下就立刻响应」的前提。
    /// </summary>
    private void OnItemActivated(object? sender, IReadOnlyList<int> steps)
    {
        var item = MenuLevels.Resolve(_menu, steps);
        if (item is null) return;

        if (item.HasChildren)
        {
            // 有子菜单的项被"执行"了 —— 说明点击分派把它当成了叶子。
            // 明确报出来而不是静默什么都不做。
            //
            // 旧实现只有两级（`Items[父].Children[子]`），三级的分组项点下去
            // 就会走到这里弹「还没有配置动作」（它的 Action 是 null）——
            // 换成整条路径之后那条路不存在了，这里只剩真正的异常情况。
            _tray.ShowBalloon("WinQuick", $"「{item.Label}」有子菜单，应展开而不是执行。");
            return;
        }

        _overlay.Hide();

        // 启动队列是一条独立的流程（它有自己的执行器、状态与停止语义），不能交给
        // ActionExecutor 当成"启动一个东西"：那样队列里的间隔、合并与停止都无处安放。
        if (item.Action is { Type: "queue" })
        {
            RunQueue(item.Action.Target);
            return;
        }

        // ActionExecutor 内部走线程池，这里不会阻塞 —— 覆盖层的关闭路径必须立刻返回。
        ActionExecutor.Execute(item);
    }

    /// <summary>
    /// 菜单项里的「启动队列」：按 id 找一套队列交给 <see cref="_queueRunner"/>。
    ///
    /// **按 id 而不是按名称匹配**：id 是 launch-queues.json 里的稳定标识，名称随时可改；
    /// 按名称匹配的话，用户改一次名字，菜单里那一项就会悄无声息地失效。
    ///
    /// **target 允许为空**：内置的默认菜单项引用"第一套"，而新建装机时用户还没有已知的 id
    /// 可写。空 target 的语义就是"第一套"，与托盘「启动队列」子菜单在没有任何队列时
    /// 什么都不展示是一致的。
    ///
    /// 找不到时**必须出声**：菜单项还在，点击却毫无反应，用户会以为程序坏了。
    /// </summary>
    private void RunQueue(string target)
    {
        var queue = string.IsNullOrWhiteSpace(target)
            ? _config.Queues.FirstOrDefault()
            : _config.Queues.FirstOrDefault(q =>
                string.Equals(q.Id, target, StringComparison.Ordinal));

        if (queue is not null)
        {
            _queueRunner.Start(queue);
            return;
        }

        _tray.ShowBalloon("WinQuick 启动队列", _config.Queues.Count == 0
            ? "还没有配置任何队列。"
            : $"找不到队列「{target}」——它可能已被改名或删除。");
    }

    /// <summary>
    /// 用户点了环里的「＋」：弹文件浏览器，把选中的程序加进那一级。
    ///
    /// 关键是**加完不关闭覆盖层**。用户是在菜单里就地编辑，加完应当立刻看见新扇区长出来；
    /// 关掉的话他要重新按热键、再找一遍位置，等于把"就地"这个好处丢掉了。
    ///
    /// 写盘会触发热重载 → 走既有的"内容变了才重建轮盘"那条路径，
    /// 重建保留位置（见 RebuildForMenu），所以轮盘不会跳到光标处。
    /// </summary>
    private void OnAddItemRequested(object? sender, int parentIndex)
    {
        // 上限与索引合法性都在 MenuEditor 里判（那里还有单测），这里不重复一遍 ——
        // 校验写在两处，迟早会有一处忘了改。
        // 名称与动作由选择界面给出（系统位置走 shell、文件走 launch；名称取程序的版本信息，
        // 与内置默认菜单同源：跟随系统语言，且不必用户自己想名字）。
        var item = _overlay.PickMenuItemForAdd();
        if (item is null) return;          // 用户取消

        var (updated, error) = MenuEditor.Add(_menu, parentIndex, item);
        if (error is not null)
        {
            _tray.ShowBalloon("WinQuick 无法添加", error);
            return;
        }

        // 加进子环的项，重建之后要把子弧重新展开 —— 否则用户看不到刚加的东西，
        // 会以为没加上。第一层不需要（它本来就全在屏幕上）。
        _reopenChildArcAfterRebuild = parentIndex;

        PersistMenu(updated);
    }

    /// <summary>
    /// 拖拽重排：把某一层里的项挪到新位置。
    ///
    /// 排列就是菜单里的数组顺序，扇区角度由项数均匀分配 —— 所以"改排列"只是挪数组，
    /// 不新增任何字段，menus.json 里的顺序也始终等于盘面上的顺序。
    /// </summary>
    private void OnReorderRequested(object? sender, (int ParentIndex, int From, int To) request)
    {
        var (updated, error) = MenuEditor.Move(_menu, request.ParentIndex, request.From, request.To);
        if (error is not null)
        {
            _tray.ShowBalloon("WinQuick 无法调整顺序", error);
            return;
        }

        // 顺序没变时 Move 会原样返回，这里就不写盘 —— 一次没挪动的拖拽不该产生一次写盘。
        if (ReferenceEquals(updated, _menu)) return;

        // 子层重排后重建，把子弧重新展开：用户正在看的就是它，收起会让人以为操作没生效。
        if (request.ParentIndex >= 0) _reopenChildArcAfterRebuild = request.ParentIndex;

        PersistMenu(updated);
    }

    /// <summary>
    /// 新建一个分组。分两步：名称已经在轮盘的面板里问过了，这里再让用户选**第一项**。
    ///
    /// 为什么必须有第一项：空分组会渲染成一个既无子项、又无动作的扇区，
    /// 点它什么都不发生、悬停也不展开东西，而用户看不出为什么。
    /// 两步之间用户取消选程序，就整个放弃 —— 不留一个残缺的分组。
    /// </summary>
    private void OnAddGroupRequested(object? sender, (int ParentIndex, string Label) request)
    {
        var firstChild = _overlay.PickMenuItemForAdd();
        if (firstChild is null) return;    // 用户取消

        // **ParentIndex 必须传下去**：子环的「＋」建的是"那个父项里面"的分组。
        // 第一版这里无视它、一律建到第一层 —— 子环面板那时候不提供这个选项，
        // 所以没暴露；现在提供了，无视它就是把分组建到错的地方。
        var (updated, error) = MenuEditor.AddGroup(
            _menu, request.Label, firstChild, request.ParentIndex);
        if (error is not null)
        {
            _tray.ShowBalloon("WinQuick 无法新建分组", error);
            return;
        }

        // 建在子环里的话，重建之后把那个子弧重新展开 ——
        // 用户刚建的分组就在里面，收起来会让人以为没建成。
        if (request.ParentIndex >= 0) _reopenChildArcAfterRebuild = request.ParentIndex;

        PersistMenu(updated);
    }

    /// <summary>
    /// 扇区编辑面板上的改名 / 移除。
    ///
    /// 与「＋」一样：改完不关闭覆盖层，让用户当场看到结果 ——
    /// 改完一项名称却发现整个菜单没了，是这类就地编辑最差的一种反馈。
    /// </summary>
    private void OnSectorEditRequested(
        object? sender, (int RootIndex, int ChildIndex, Radial.SectorEditAction Action, string? Label) request)
    {
        var (updated, error) = request.Action switch
        {
            Radial.SectorEditAction.Remove =>
                MenuEditor.Remove(_menu, request.RootIndex, request.ChildIndex),
            Radial.SectorEditAction.Rename =>
                MenuEditor.Rename(_menu, request.RootIndex, request.ChildIndex, request.Label),
            _ => (_menu, "未知的编辑动作。"),
        };

        if (error is not null)
        {
            _tray.ShowBalloon("WinQuick 无法修改菜单", error);
            return;
        }

        // 移除子项后重建：如果那一项变成没有子项的叶子，子弧本来也展不开了；
        // 还有子项时把子弧重新展开，用户能看见"少了一个、剩下的还在"。
        if (request.ChildIndex >= 0) _reopenChildArcAfterRebuild = request.RootIndex;

        PersistMenu(updated);
    }

    /// <summary>重建轮盘之后要重新展开的子弧父项；-1 表示不用。</summary>
    private int _reopenChildArcAfterRebuild = -1;

    /// <summary>
    /// 自愈：注册项被外部删掉就补回来。
    ///
    /// 为什么需要它：注册项只在启动、菜单变化、开关变化时写一次，而它是**别人地盘上的东西** ——
    /// 其它右键菜单工具、清理软件、或任何"重置关联"的操作都可能把它删掉，
    /// 而那时程序不会有任何察觉，用户只看到"菜单项莫名其妙没了"。
    /// 这正是本功能第一次上线后遇到的状况（删掉它的恰好是我自己的探针）。
    ///
    /// 代价是每 5 秒一次 OpenSubKey —— 可以忽略。做成自愈比做成"记得别删"可靠。
    /// </summary>
    private void EnsureShellMenuInstalled()
    {
        if (!_config.Config.ShellMenu) return;

        var (installed, _) = Interop.ShellContextMenu.Query();
        if (installed) return;

        var exe = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(exe)) SyncShellMenu();
    }

    /// <summary>上一次写进注册表时的"开关 + 程序路径"，用来判断要不要重写。</summary>
    private string _shellMenuSignature = "";

    /// <summary>
    /// 把右键菜单项对齐到当前菜单。
    ///
    /// 注册表方式是**纯数据**，Explorer 不会替我们算目的地列表 ——
    /// 所以菜单一变就得整棵重写。反过来这也是它的好处：没有常驻在 Explorer 里的代码，
    /// 我们崩了也不会把资源管理器带崩。
    /// </summary>
    private void SyncShellMenu()
    {
        if (!_config.Config.ShellMenu)
        {
            var (removed, removeError) = Interop.ShellContextMenu.Uninstall();
            if (!removed)
                _tray.ShowBalloon("WinQuick 无法移除右键菜单项", removeError ?? "未知原因");
            return;
        }

        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe)) return;

        var (wasInstalled, registeredExe) = Interop.ShellContextMenu.Query();
        var exeMoved = wasInstalled
                       && !string.Equals(registeredExe, exe, StringComparison.OrdinalIgnoreCase);

        var (ok, error, note) = Interop.ShellContextMenu.Install(_menu, exe);
        if (!ok)
        {
            _tray.ShowBalloon("WinQuick 无法加入右键菜单", error ?? "未知原因");
            return;
        }

        _shellMenuSignature = $"{_config.Config.ShellMenu}|{exe}";

        if (note is not null) _tray.ShowBalloon("WinQuick 右键菜单", note);

        // 只在"第一次出现"和"指向变了"这两种情况下提示 ——
        // 每次启动都弹一遍的话，用户会把它当成噪音而不再读。
        if (!wasInstalled)
        {
            _tray.ShowBalloon("WinQuick 已加入文件右键菜单",
                "在右键菜单里找「WinQuick → 添加」。\n" +
                "Win11 的紧凑菜单不接受这种注册方式，请点「显示更多选项」或按 Shift+F10。");
        }
        else if (exeMoved)
        {
            _tray.ShowBalloon("WinQuick 右键菜单已更新", "程序位置变了，菜单命令已指向新位置。");
        }
    }

    /// <summary>
    /// 消费一条待处理的右键菜单请求。
    ///
    /// 取走即删除，所以重入是安全的：本方法会经由"保存菜单 → 重载 → Changed"再次被调到，
    /// 而那时文件已经不在了。不需要额外的重入标志。
    /// </summary>
    private void ApplyPendingShellRequest()
    {
        if (_config.TakeAddRequest() is not { } request) return;
        AddPathToLevel(request.Path, request.Value);
    }

    /// <summary>
    /// 把某个路径加进指定目的地。右键菜单与托盘都把落地动作收敛到这里 ——
    /// 分成两份的话，"菜单满了怎么办""分组改名了怎么办"这类规则迟早会分叉。
    /// </summary>
    private void AddPathToLevel(string path, string targetValue)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            _tray.ShowBalloon("WinQuick 无法添加", "没有拿到文件路径。");
            return;
        }

        // 文件夹也算：右键菜单对文件与文件夹都注册了。
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            _tray.ShowBalloon("WinQuick 无法添加", $"找不到「{path}」。");
            return;
        }

        if (!ShellTargets.TryResolve(_menu, targetValue, out var parentIndex, out var resolveError))
        {
            _tray.ShowBalloon("WinQuick 无法添加", resolveError ?? "无法确定要加到哪里。");
            return;
        }

        var item = new MenuItemSpec
        {
            Label = ShellNames.Get(path),
            IconPath = path,
            Action = MenuAction.Launch(path),
        };

        var (updated, error) = MenuEditor.Add(_menu, parentIndex, item);
        if (error is not null)
        {
            _tray.ShowBalloon("WinQuick 无法添加", error);
            return;
        }

        _reopenChildArcAfterRebuild = parentIndex;
        PersistMenu(updated);

        _tray.ShowBalloon("已添加到 WinQuick",
            $"「{item.Label}」→ {ShellTargets.Describe(updated, parentIndex)}");
    }

    /// <summary>
    /// 动作失败必须让用户看见。
    /// 静默失败会被当成"程序坏了"，而这恰恰是最容易发生的事（路径不存在、权限不足）。
    /// </summary>
    private void OnActionCompleted(MenuItemSpec item, ActionResult result)
    {
        if (result.Success) return;
        _tray.ShowBalloon("WinQuick 无法执行", $"「{item.Label}」{result.Message}");
    }

    /// <summary>
    /// 队列跑完的汇总提示。
    ///
    /// 逐项不弹气球（见 <see cref="ActionExecutor.ExecuteSync"/>），所有信息压在这一条里：
    /// 一次启动十个程序，用户只想知道「全起来了没有、哪几个没起来」。
    /// 失败时只点出第一条 —— 气球正文显示不了几行，列全了反而谁也看不清。
    /// </summary>
    private void OnQueueFinished(
        LaunchQueueSpec queue, int ok, IReadOnlyList<(string Label, string Message)>? failures)
    {
        if (failures is null)
        {
            RunOnUi(() =>
            {
                if (ok == 0)
                {
                    _tray.ShowBalloon("启动队列", $"「{queue.Name}」是空队列，没有执行任何项");
                }
                else
                {
                    _tray.ShowBalloon("启动队列完成", $"「{queue.Name}」：{ok} 项全部启动");
                }
            });
            return;
        }

        var first = failures[0];
        RunOnUi(() => _tray.ShowBalloon("启动队列完成",
            $"「{queue.Name}」：{ok} 成功 / {failures.Count} 跳过。第一条：{first.Label}（{first.Message}）"));
    }

    /// <summary>
    /// 把队列事件搬到 UI 线程。队列执行器的事件在后台线程上触发，
    /// 而托盘气泡与菜单都是 UI 对象 —— 模式照抄 <see cref="ActionExecutor.Report"/>。
    /// </summary>
    private static void RunOnUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;

        if (dispatcher.CheckAccess()) action();
        else dispatcher.BeginInvoke(action);
    }

    /// <summary>按当前配置重建托盘的「启动队列」子菜单。点击即「启动（或停止）那一套」。</summary>
    private void RefreshQueueMenu()
    {
        _tray.SetLaunchQueues(_config.Queues, queue => _queueRunner.Start(queue));
        _queueSignature = LaunchQueuesMapper.Serialize(LaunchQueuesMapper.ToFile(_config.Queues));
    }

    /// <summary>热键来自配置；配置里没写或解析失败时用默认热键。</summary>
    private HotkeySpec ResolveHotkey()
    {
        if (string.IsNullOrWhiteSpace(_config.Config.Hotkey)) return HotkeySpec.Default;

        return HotkeySpec.TryParse(_config.Config.Hotkey, out var spec, out var error) && spec is not null
            ? spec
            : HotkeySpec.Default;
    }

    /// <summary>
    /// 配置热重载。
    ///
    /// 菜单变了要**重建轮盘窗口**（视觉树是构造时用菜单建立的）；
    /// 热键变了要重新注册。两者都失败也要保留上一份可用状态 ——
    /// 手写 JSON 出错太容易，不能让"改错配置"变成"程序不能用"。
    /// </summary>
    private void OnConfigChanged(object? sender, EventArgs e)
    {
        var problems = _config.LastProblems;

        // 热重载后配置已是新值，设置面板的创建基底（_settings）必须跟上 ——
        // 否则手改配置或外部改动后，下一次打开面板仍按旧值建，
        // 面板的任何保存都会把旧值写回去（PMX #9 的掩盖面之二）。
        _overlay.SetSettingsSource(_config.Config);

        // 请求也可能是**由这次重载带来的**：常驻实例在监视配置目录，
        // 右键菜单那个短命进程把请求写进目录后，正是靠这次重载把它送进来。
        ApplyPendingShellRequest();

        // 菜单：仅在**内容**真的换了才重建窗口。
        //
        // 不能比引用：配置热重载每次都会解析出一个新的 MenuSpec 实例，
        // 而设置面板里的任何改动都会写一次配置、触发一次热重载 ——
        // 按引用比较会导致"调一下遮罩深浅就重建整个轮盘窗口"，
        // 预览被打断、还白付一次重建成本。
        var signature = _config.SerializeMenu(_config.Menu);
        if (!string.Equals(signature, _menuSignature, StringComparison.Ordinal))
        {
            _menuSignature = signature;
            _menu = _config.Menu;

            // 这里刻意**不关**设置面板：菜单变更正是面板里的操作引起的，
            // 重建轮盘恰好让用户立刻看到新项 —— 关掉面板反而把预览打断。
            // 面板是独立窗口，重建轮盘不影响它。Show() 里也判了"面板开着就不夺焦点"。
            _overlay.RebuildForMenu(_menu);

            if (_reopenChildArcAfterRebuild >= 0)
            {
                if (_overlay.IsVisible) _overlay.ReopenChildArc(_reopenChildArcAfterRebuild);
                _reopenChildArcAfterRebuild = -1;
            }

            // 菜单变了，右键菜单里那串目的地也就过时了，重写一次。
            SyncShellMenu();
        }

        // 队列：同样是「内容真的变了才重建」。
        //
        // 热重载每次设置面板的改动都会来一遍，而无差别重建托盘菜单没有必要 ——
        // 更要紧的是，重建会把子菜单里的 MenuItem 全部换成新实例，
        // 若用户恰好开着托盘菜单，那一份会被换成另一批对象而变得不响应。
        // 序列化后比较顺便也把「只是格式/顺序上的重写」这类噪音排除掉了。
        var queueSignature = LaunchQueuesMapper.Serialize(LaunchQueuesMapper.ToFile(_config.Queues));
        if (!string.Equals(queueSignature, _queueSignature, StringComparison.Ordinal))
        {
            RefreshQueueMenu();
        }

        // 开关或程序路径变了也要重写（后者关系到注册表里那条命令指向何处）。
        var shellSignature = $"{_config.Config.ShellMenu}|{Environment.ProcessPath}";
        if (shellSignature != _shellMenuSignature)
        {
            _shellMenuSignature = shellSignature;
            SyncShellMenu();
        }

        // 设置面板改的东西也要能在别处（比如手动改 config.json）生效。
        _overlay.ApplyRuntimeStyle(_config.Config);

        // 热键：仅在配置里的值变了才重新注册，避免无谓地注销再注册。
        var wanted = ResolveHotkey();
        if (wanted != _hotkeys.Current)
        {
            var result = _hotkeys.Apply(wanted, _config.Config.AllowHookFallback);
            WarnIfHotkeyDegraded(result);
        }

        if (problems.Count > 0) ReportConfigProblems(new ConfigReloadResult(true, true, problems));
    }

    private void ReportConfigProblems(ConfigReloadResult result)
    {
        _tray.ShowBalloon("WinQuick 配置有问题",
            result.Summary + "。已保留上一份有效配置，程序继续运行。");
    }

    /// <summary>
    /// 打开设置（托盘菜单与重复启动都会调用）。
    ///
    /// 设置面板开在**覆盖层会话里**，所以先把覆盖层唤出来。
    /// 这样面板与轮盘同时在场：拖遮罩滑块、改高亮色、调悬停延迟，
    /// 都能立刻在旁边的轮盘上看到效果 —— 独立对话框做不到这一点。
    /// </summary>
    public void OpenSettings(bool jumpToAbout = false)
    {
        _overlay.SetSettingsSource(_config.Config);

        // 面板开在覆盖层会话里，所以先把覆盖层唤出来。
        // 从托盘打开时用户可能不在轮盘界面，这一步让他看到完整上下文。
        if (!_overlay.IsVisible) _overlay.Show();
        _overlay.OpenSettings(jumpToAbout);
    }

    /// <summary>启动后的静默更新检查。任何失败都无声跳过（spec §3.4：更新是增强不是主功能）。</summary>
    private async System.Threading.Tasks.Task CheckForUpdatesQuietly()
    {
        try
        {
            var info = await _updater.CheckAsync();
            if (info is null) return;
            var ok = await _updater.DownloadAsync(info);
            if (ok)
                _tray.ShowBalloon("WinQuick 更新",
                    $"新版本 {info.TargetFullRelease.Version} 已就绪，点此打开「关于」重启更新",
                    onClick: () => OpenSettings(jumpToAbout: true));
        }
        catch
        {
            // 静默：断网/限流/解析失败都不打扰。
        }
    }

    /// <summary>
    /// 设置面板里的改动。先**立刻应用**外观（这是"改动即预览"的关键），
    /// 再**去抖写盘** —— 拖一次滑块会触发很多次改动，逐个写盘既无必要也伤磁盘。
    ///
    /// 排进队列的是**变更**而不是快照：落盘时基底取磁盘最新值（<see cref="ConfigStore.UpdateConfig"/>），
    /// 所以面板打开期间换肤、托盘改自启、手改 config.json 动过的键都不会被这里覆写回去。
    ///
    /// 预览用的 <see cref="_live"/> 是「磁盘值 + 已排队变更」的叠加态，不写盘；
    /// 落盘成功后清空，下一次预览重新从磁盘最新值长出来。
    /// </summary>
    private void OnSettingsMutated(Func<AppConfig, AppConfig> mutation)
    {
        _live = mutation(_live ?? _config.Config);
        _overlay.SetSettingsSource(_live);
        _overlay.ApplyRuntimeStyle(_live);

        _pendingMutations.Add(mutation);
        _saveDebounce.Stop();
        _saveDebounce.Start();
    }

    /// <summary>
    /// 皮肤面板里选了皮肤/形态。
    ///
    /// 顺序是刻意的：**先换令牌、再重建轮盘、最后排队落盘**。
    /// · 换令牌（<see cref="TokenStore.ApplySkin"/>）会顺手重装应用资源，面板自己的配色也跟着变；
    /// · 重建轮盘走的是"复用画布"那条路径（实测零像素变化）—— 用户在面板上一个个点过去，
    ///   每次都必须立刻看到，且不能闪；
    /// · 落盘走与设置面板同一条去抖（500ms），免得连点时写十几次盘。
    /// </summary>
    public void OnSkinChanged(string skinId, RingForm form)
    {
        var problem = TokenStore.ApplySkin(skinId);

        // 应用的令牌要能立刻影响运行中的窗口：菜单重建/子弧这些路径读的是
        // TokenStore.Current，而轮盘把令牌缓存在自己身上，所以必须显式重建。
        _overlay.RebuildForAppearance(form);

        // 落盘与设置面板走**同一条队列**：外观的两键作为一条 mutation 入队即可。
        // 以前这里是「以 _pendingSettings 或 _config.Config 为基底拼一份快照」——
        // 正是整份快照写回的残留形态：基底一旦拿错（去抖窗内 _pendingSettings 还不是最新），
        // 窗口里的勾选就被这份换肤快照静默覆盖（PMX #9 的根因）。
        // 现在基底由落盘处统一取磁盘最新值，这里不再需要关心谁先谁后。
        OnSettingsMutated(c => c with
        {
            Appearance = c.Appearance with { Skin = skinId, Form = RingForms.IdOf(form) },
        });

        if (problem is not null)
            CrashLog.Write("皮肤回退", new InvalidOperationException(problem));
    }

    /// <summary>
    /// 启动时把配置里记着的皮肤与形态装上。
    ///
    /// 必须在建轮盘**之前**装皮肤（窗口构造时会抓一份令牌），
    /// 形态则在轮盘建好之后用一次重建落定。
    /// </summary>
    private void ApplyConfiguredAppearance()
    {
        var appearance = _config.Config.Appearance;

        var problem = TokenStore.ApplySkin(appearance.Skin);
        if (problem is not null)
            CrashLog.Write("皮肤回退", new InvalidOperationException(problem));

        _overlay.RebuildForAppearance(RingForms.Parse(appearance.Form));
    }

    /// <summary>
    /// 待落盘的按键变更（按提交顺序）。存变更而不是快照，落盘时基底取磁盘最新值 ——
    /// 队列里的每一项只负责它自己的键，谁也无权替别的键做主。
    /// </summary>
    private readonly List<Func<AppConfig, AppConfig>> _pendingMutations = [];

    /// <summary>
    /// 未落盘变更叠加出的最新预览态（null = 没有未落盘的改动）。
    /// 只用于即时预览（设置面板基底、轮盘的运行期样式），不参与落盘。
    /// </summary>
    private AppConfig? _live;

    /// <summary>
    /// 设置面板里改了菜单：写回 menus.json。
    /// 写盘会触发热重载，进而走既有的"内容变了才重建轮盘"那条路径 ——
    /// 所以这里不必额外重建，用户改完立刻就能在轮盘上看到。
    /// </summary>
    private void PersistMenu(MenuSpec menu)
    {
        if (!_config.SaveMenu(menu, out var error))
        {
            _tray.ShowBalloon("WinQuick 无法保存菜单", error ?? "未知原因");
            return;
        }

        _menu = menu;
    }

    /// <summary>
    /// 把排队的变更落到 config.json。
    ///
    /// 三条刻意的地方：
    /// 1. **基底取磁盘最新值**（UpdateConfig 内部做的事），不用 _config.Config ——
    ///    内存永远滞后一拍，整份快照写回丢键的根源就是拿滞后值当基底。
    /// 2. 开机自启仍由**注册表**当事实来源（托盘菜单与设置面板的开关都直写注册表），
    ///    配置里的 autoStart 只是首启种子。各 handler 只提交自己被点的那一下，
    ///    所以这里也不需要再替任何键做主 —— 这正是按键写入带来的好处。
    /// 3. 失败用托盘气泡报原因：校验失败的呈报已从面板挪到这里（面板只负责「提交换取」）。
    /// </summary>
    private void PersistSettings()
    {
        if (_pendingMutations.Count == 0) return;

        // 先取一份本地的再清空：UpdateConfig → Reload 会同步触发 Changed，
        // 若此时队列还留着旧项，宿主自己的重入路径会再写一遍。
        var mutations = _pendingMutations.ToArray();
        _pendingMutations.Clear();
        _live = null;

        if (!_config.UpdateConfig(mutations, out var error))
        {
            _tray.ShowBalloon("WinQuick 无法保存设置", error ?? "未知原因");
        }
    }

    private void CheckHookHealth()
    {
        if (_hotkeys.ReinstallHookIfLost())
        {
            // 系统不会告诉我们钩子被摘掉了，只能自己发现 —— 记下来便于排查
            // "热键偶尔失灵"这类难复现的问题。
            CrashLog.Write("键盘钩子被系统摘掉，已重装",
                new InvalidOperationException($"第 {_hotkeys.HookInstallCount} 次安装"));
        }
    }

    private void OnSessionUnlocked(object? sender, EventArgs e)
    {
        // 解锁后必须强制收敛：锁屏期间可能残留着显示中的覆盖层，
        // 而且锁屏时按下的修饰键会在钩子的状态机里留下"卡住"的假状态。
        _overlay.ForceHideAndRebuild();
        _hotkeys.ReinstallHookIfLost();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _hookHealthTimer.Stop();
        _saveDebounce.Stop();
        PersistSettings();
        _config.Changed -= OnConfigChanged;
        _config.Dispose();
        ActionExecutor.Completed -= OnActionCompleted;
        _hotkeys.Dispose();
        _session.Dispose();
        _systemTheme.Dispose();
        _tray.Dispose();
        _overlay.Dispose();
        _singleInstance.Dispose();
    }
}
