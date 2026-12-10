using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;
using WinQuick.App.Diagnostics;
using WinQuick.Core.Config;

namespace WinQuick.App.Config;

/// <param name="QueuesOk">
/// launch-queues.json 是否读取/解析成功。给默认值是为了不破坏既有的三参构造调用 ——
/// 那些调用点都不关心队列，把它们全部改成四参只会制造无谓的改动。
/// </param>
public sealed record ConfigReloadResult(
    bool ConfigOk,
    bool MenuOk,
    IReadOnlyList<string> Problems,
    bool QueuesOk = true)
{
    public bool AllOk => ConfigOk && MenuOk && QueuesOk;

    public string Summary => Problems.Count == 0
        ? "配置已生效"
        : string.Join("；", Problems.Take(3)) + (Problems.Count > 3 ? $"（共 {Problems.Count} 条）" : "");
}

/// <summary>
/// 配置的读写与热重载。
///
/// 三条刻意的行为：
///
/// 1. **配置出错绝不导致启动失败。** 手写 JSON 出错太容易了（少个逗号、多个括号）。
///    解析失败时保留上一份有效配置并报告问题 —— 让用户"改错了配置就再也打不开程序"
///    是最糟糕的失败方式。
///
/// 2. **首次运行写出一份带注释的默认配置**，而不是空模板。解析器支持 JSONC，
///    所以注释是可行的，而注释能让"这个字段是干什么的"直接在文件里看到，
///    不必去翻文档。menus.json 则直接序列化当前装配好的菜单 —— 用户拿到的是一份
///    填好真实路径、可以直接改的配置。
///
/// 3. **热重载带防抖。** 编辑器保存一个文件经常触发多次变更事件（先清空再写入），
///    不做防抖会读到写了一半的文件、报一堆假错误。
/// </summary>
public sealed class ConfigStore : IDisposable
{
    private const int ReloadDebounceMs = 400;

    private readonly DispatcherTimer _debounce;
    private FileSystemWatcher? _watcher;
    private bool _disposed;

    /// <param name="directoryOverride">
    /// 配置目录。默认 %APPDATA%\WinQuick；探针会传一个临时目录，
    /// 好在不碰用户真实配置的前提下验证"配置写坏会怎样"。
    /// </param>
    public ConfigStore(string? directoryOverride = null)
    {
        _directory = directoryOverride ?? DefaultDirectory;

        _debounce = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(ReloadDebounceMs),
        };
        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            Reload();
        };
    }

    public static string DefaultDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinQuick");

    private readonly string _directory;

    public string Directory => _directory;
    public string ConfigPath => Path.Combine(_directory, "config.json");
    public string MenusPath => Path.Combine(_directory, "menus.json");
    public string QueuesPath => Path.Combine(_directory, "launch-queues.json");

    public AppConfig Config { get; private set; } = new();
    public MenuSpec Menu { get; private set; } = MenuSpec.BuiltInDefault;

    /// <summary>启动队列。没有这个文件时为空列表（不是错误）。</summary>
    public IReadOnlyList<LaunchQueueSpec> Queues { get; private set; } = [];
    public IReadOnlyList<string> LastProblems { get; private set; } = [];

    /// <summary>配置或菜单发生变化并已生效。UI 与热键需要据此重新应用。</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// 本次加载时是否新建了默认配置文件。
    /// 用来判断"要不要把配置里的开机自启意图写进注册表" —— 只在首次运行时写一次。
    ///
    /// 不能每次启动都按配置写注册表：用户也可能从托盘菜单切换自启，
    /// 那时注册表变了而配置没变，下次启动又会被配置覆盖回去 —— 表现为"关掉自启后又自己开了"。
    /// </summary>
    public bool DefaultsWereCreated { get; private set; }

    /// <summary>加载，必要时创建默认文件。返回本次加载的结果。</summary>
    public ConfigReloadResult LoadOrCreateDefaults()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);

            if (!File.Exists(ConfigPath))
            {
                File.WriteAllText(ConfigPath, DefaultConfigJson, Utf8NoBom);
                DefaultsWereCreated = true;
            }

            if (!File.Exists(MenusPath))
            {
                File.WriteAllText(MenusPath, BuildDefaultMenusJson(), Utf8NoBom);
                DefaultsWereCreated = true;
            }
        }
        catch (Exception ex)
        {
            CrashLog.Write("创建默认配置失败", ex);
            // 写不进去（目录只读、权限受限）也要能继续跑，只是每次启动都用内置默认值。
        }

        return Reload();
    }

    /// <summary>重新读取。失败时保留上一份有效值，只报告问题。</summary>
    public ConfigReloadResult Reload()
    {
        var problems = new List<string>();
        var configOk = true;
        var menuOk = true;
        var queuesOk = true;

        // ---- config.json ----
        try
        {
            var text = File.ReadAllText(ConfigPath);
            var parsed = AppConfig.Parse(text);
            var validation = parsed.Validate();

            if (validation.Count > 0)
            {
                configOk = false;
                problems.AddRange(validation.Select(p => "config.json: " + p));
            }
            else
            {
                Config = parsed;
            }
        }
        catch (Exception ex)
        {
            configOk = false;
            problems.Add($"config.json 解析失败：{ex.Message}（保留上一份有效配置）");
        }

        // ---- menus.json ----
        try
        {
            var text = File.ReadAllText(MenusPath);
            var file = MenuConfigFile.Parse(text);

            var wantedId = Config.ActiveMenu;
            var chosen = file.Menus.FirstOrDefault(m => m.Id == wantedId)
                         ?? file.Menus.FirstOrDefault();

            if (chosen is null)
            {
                menuOk = false;
                problems.Add("menus.json 里没有任何菜单（保留上一份有效菜单）");
            }
            else
            {
                var menuProblems = new List<string>(MenuConfigMapper.ValidateAngles(chosen));
                var (menu, mapProblems) = MenuConfigMapper.ToMenu(chosen);
                menuProblems.AddRange(mapProblems);

                if (menu is null || menuProblems.Count > 0)
                {
                    menuOk = false;
                    problems.AddRange(menuProblems.Select(p => "menus.json: " + p));
                }
                else
                {
                    Menu = menu;
                }
            }
        }
        catch (Exception ex)
        {
            menuOk = false;
            problems.Add($"menus.json 解析失败：{ex.Message}（保留上一份有效菜单）");
        }

        // ---- launch-queues.json ----
        //
        // 与 menus.json 的关键差别：**文件不存在不是问题**。队列是可选功能，
        // 大多数用户根本没有这个文件；若把它当成错误，这些人每次重载都会看到一条
        // 「launch-queues.json 解析失败」的提示，等于给可选功能强行收税。
        // 而映射出的 problems 只是「已保底加载但有毛病」，所以也不置 queuesOk=false ——
        // 只有整个文件读不出来/解析不了才保留上一份。
        try
        {
            if (File.Exists(QueuesPath))
            {
                var text = File.ReadAllText(QueuesPath);
                var file = LaunchQueueConfigFile.Parse(text);
                var (queues, mapProblems) = LaunchQueuesMapper.ToQueues(file);

                Queues = queues;
                problems.AddRange(mapProblems.Select(p => "launch-queues.json: " + p));
            }
            else
            {
                Queues = [];
            }
        }
        catch (Exception ex)
        {
            queuesOk = false;
            problems.Add($"launch-queues.json 解析失败：{ex.Message}（保留上一份有效队列）");
        }

        LastProblems = problems;

        if (problems.Count > 0)
            CrashLog.Write("配置有问题", new InvalidOperationException(string.Join("\n", problems)));

        Changed?.Invoke(this, EventArgs.Empty);
        return new ConfigReloadResult(configOk, menuOk, problems, queuesOk);
    }

    /// <summary>开始监视两个配置文件的变化。</summary>
    public void StartWatching()
    {
        if (_watcher is not null) return;

        try
        {
            _watcher = new FileSystemWatcher(Directory, "*.json")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };

            // 变更事件经常连续触发（编辑器先清空再写），所以只重置防抖计时器。
            _watcher.Changed += OnFileTouched;
            _watcher.Created += OnFileTouched;
            _watcher.Renamed += OnFileTouched;
        }
        catch (Exception ex)
        {
            // 监视失败不影响使用，只是改配置后需要重启程序。
            CrashLog.Write("启动配置监视失败", ex);
        }
    }

    private void OnFileTouched(object sender, FileSystemEventArgs e)
    {
        // 每次变更都重新开始计时，只有安静满 400ms 才真正重载。
        // 编辑器保存一个文件经常连续触发多次事件（先清空再写入），
        // 不防抖会读到写了一半的文件并报出一堆假错误。
        _debounce.Stop();
        _debounce.Start();
    }

    /// <summary>把当前菜单写成 menus.json（供设置界面导出用）。</summary>
    public string SerializeMenu(MenuSpec menu) =>
        JsonSerializer.Serialize(
            new MenuConfigFile { Version = 1, Menus = [ToConfig(menu)] },
            MenuJsonOptions);

    /// <summary>
    /// 写盘前的序列化：**只替换同名的那一份菜单，保留文件里其它菜单**。
    ///
    /// 原来这里与 <see cref="SerializeMenu"/> 一样只写当前这一份，于是
    /// "menus.json 里有两份菜单"的用户在任何一次界面上的增删之后都会丢掉另一份 ——
    /// 而且不会有任何提示。这是个既有的数据丢失路径，本功能会让它更常被走到
    /// （右键菜单每加一项都要写一次盘）。
    /// </summary>
    private string SerializeMenuPreservingOthers(MenuSpec menu)
    {
        try
        {
            if (!File.Exists(MenusPath)) return SerializeMenu(menu);

            var existing = MenuConfigFile.Parse(File.ReadAllText(MenusPath));
            var others = existing.Menus
                .Where(m => !string.Equals(m.Id, menu.Id, StringComparison.Ordinal))
                .ToList();

            if (others.Count == 0) return SerializeMenu(menu);

            return JsonSerializer.Serialize(
                new MenuConfigFile { Version = 1, Menus = [ToConfig(menu), .. others] },
                MenuJsonOptions);
        }
        catch
        {
            // 读不出来就按单份写 —— 不能因为"保留其它菜单"失败而让保存整个失败。
            return SerializeMenu(menu);
        }
    }

    private static readonly JsonSerializerOptions MenuJsonOptions = new()
    {
            PropertyNameCaseInsensitive = true,
            // 生成的 menus.json 是给人手写/编辑的，键名风格必须和文档、和 config.json 一致。
            // 不加这一行会输出 PascalCase（Version / Menus / Label），虽然大小写不敏感
            // 仍然能读回来，但两份配置文件的风格不一致会让人以为它们是两种格式。
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        // 不转义非 ASCII 字符：菜单里有中文标签，被转成 Unicode 转义序列之后
        // 手写编辑会非常难受（满屏六位码点，看不出哪个是哪个字）。
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static MenuConfigMenu ToConfig(MenuSpec menu) => new()
    {
        Id = menu.Id,
        Name = menu.Name,
        Items = menu.Items.Select(ToConfigItem).ToList(),
    };

    private static MenuConfigItem ToConfigItem(MenuItemSpec item) => new()
    {
        Label = item.Label,
        Icon = item.IconPath,
        Angle = item.AngleDegrees,
        Action = item.Action is null ? null : new MenuConfigAction
        {
            Type = item.Action.Type,
            Target = item.Action.Target,
            Args = item.Action.Arguments,
            WorkingDirectory = item.Action.WorkingDirectory,
        },
        Children = item.Children.Count > 0 ? item.Children.Select(ToConfigItem).ToList() : null,
    };

    private string BuildDefaultMenusJson() => SerializeMenu(Hosting.DefaultMenu.Build());

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// 渲染 config.json 的文本。
    ///
    /// 用"模板 + 插值"而不是直接序列化 <see cref="AppConfig"/>，是为了**保住注释**。
    /// 序列化会把注释全部丢掉，而这个文件是给人看的 —— 注释里写着每个字段的依据
    /// （比如悬停延迟为什么建议 200ms）。设置界面每次保存都会重写这个文件，
    /// 丢掉注释等于让用户失去唯一的说明来源。
    ///
    /// 代价：用户自己在 config.json 里加的注释会在设置界面保存后被覆盖。
    /// menus.json 不受影响 —— 设置界面不碰它。
    /// </summary>
    public static string RenderConfig(AppConfig config)
    {
        static string Str(string? value) => value is null ? "null" : $"\"{value}\"";
        static string Dec(double? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "null";
        static string Int(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "null";
        static string Bool(bool? value) => value is null ? "null" : (value.Value ? "true" : "false");

        return $$"""
            {
              // WinQuick 用户配置。
              //
              // 这里只放"用户会调"的旋钮。视觉基线（配色、半径、时长、缓动曲线）在
              // design/tokens.json 里，属于开发者的设计决定。
              // 下面各项写成 null 表示「沿用设计基线」，只有显式设了值才覆盖。
              //
              // 改完保存即可生效，无需重启。
              // 写错了也不会导致程序打不开 —— 会保留上一份有效配置并在托盘提示。

              "version": 1,

              // 全局热键。格式：修饰键+主键，例如 "Ctrl+Win+W"、"Alt+Space"。
              // 注意 Win+单字母 在 Windows 11 上大多被系统预留（Win+W 是小组件），
              // 叠加一个 Ctrl 通常就能绕开。
              "hotkey": {{Str(config.Hotkey)}},

              // RegisterHotKey 失败时是否允许降级到低级键盘钩子抢键。
              // 关掉它意味着热键被占用时直接报错，而不会去抢键 —— 抢键会影响系统原有功能。
              "allowHookFallback": {{Bool(config.AllowHookFallback)}},

              "appearance": {
                // 全屏遮罩的不透明度，0–0.95。数值越大屏幕压得越暗。
                "dimOpacity": {{Dec(config.Appearance.DimOpacity)}},

                // 悬停高亮色，#RRGGBB。
                "accentColor": {{Str(config.Appearance.AccentColor)}},

                // 调色盘「最近使用」的颜色（新的在前，最多 6 个）。
                "recentAccentColors": [{{string.Join(",",
                    config.Appearance.RecentAccentColors.Select(c => Str(c)))}}],

                // 皮肤 id 与盘面形态（null = 默认皮肤/饼形）。换肤面板的选择经
                // OnSkinChanged 落到这里 —— 模板漏了这两个键的话，换肤只活在
                // 内存里，重启就被读回默认。
                "skin": {{Str(config.Appearance.Skin)}},
                "form": {{Str(config.Appearance.Form)}}
              },

              "behavior": {
                // 悬停多久展开子菜单（毫秒）。
                // 实测依据：200ms 太快会误展开，250ms 时用户偏好五五开，400ms 更稳。
                // 设成 0 就是"立即展开" —— 允许，但指针划过时容易误触发。
                "hoverOpenDelayMs": {{Int(config.Behavior.HoverOpenDelayMs)}},

                // 离开多久收起子菜单（毫秒）。必须大于展开延迟，
                // 否则指针掠过扇区边缘时子菜单会闪。
                "hoverCloseDelayMs": {{Int(config.Behavior.HoverCloseDelayMs)}},

                // 是否播放动画。null = 跟随系统「在 Windows 中显示动画」的无障碍设置。
                "animationsEnabled": {{Bool(config.Behavior.AnimationsEnabled)}},

                // 覆盖层失去焦点时是否关闭。
                "hideOnFocusLoss": {{Bool(config.Behavior.HideOnFocusLoss)}},

                // 空闲时是否把工作集换出（省内存，代价是下次唤出略慢）。
                // 模板漏键的话每次保存都会丢掉用户的显式关闭，重启回默认开。
                "trimMemoryWhenIdle": {{Bool(config.Behavior.TrimMemoryWhenIdle)}}
              },

              // 文件右键菜单集成开关。不能硬编码 true：设置面板读的是 config.ShellMenu，
              // 写侧硬编码的话用户取消勾选永远存不下来、重启就复活（与 PMX #9 同族）。
              "shellMenu": {{Bool(config.ShellMenu)}},

              "startup": {
                // 是否开机自启。改这里不会立刻写入注册表 ——
                // 自启开关以托盘菜单和设置界面里的那个为准，避免两处状态不一致。
                "autoStart": {{Bool(config.Startup.AutoStart)}}
              },

              "updates": {
                // 启动后是否静默检查 GitHub Releases 更新（失败静默，绝不自动重启）。
                "autoCheck": {{Bool(config.Updates.AutoCheck)}}
              },

              // 使用哪一份菜单（menus.json 里的 id）。null = 用第一份。
              "activeMenu": {{Str(config.ActiveMenu)}}
            }
            """;
    }

    /// <summary>首次运行写出的那份配置内容（全部沿用设计基线）。</summary>
    public static string DefaultConfigJson => RenderConfig(new AppConfig());

    /// <summary>
    /// 右键菜单请求的落点。
    ///
    /// 刻意放在配置目录里：常驻实例本来就在监视这个目录的 *.json（400ms 防抖），
    /// 所以"另一个进程留下请求 → 常驻实例拾取"这条通路不需要任何新的 IPC 机制，
    /// 也不会多出一个需要维护生命周期的管道。
    /// </summary>
    public string AddRequestPath => Path.Combine(_directory, "request-add.json");

    private string AddRequestTempPath => AddRequestPath + ".tmp";

    /// <summary>
    /// 写下一条"把某路径加进某一级"的请求（由右键菜单启动的那个短命进程调用）。
    ///
    /// 先写临时文件再改名：改名的瞬间文件才是完整的，监视方不会读到半个 JSON。
    /// 临时文件后缀不是 .json，所以也不会额外触发一次目录变更事件。
    /// </summary>
    public bool TryWriteAddRequest(ShellAddRequest request, out string? error)
    {
        error = null;
        try
        {
            // 必须写全 System.IO.Directory：本类型自己也叫 Directory（属性名），
            // 只用 Directory 会被解析成那个字符串属性。
            System.IO.Directory.CreateDirectory(_directory);
            File.WriteAllText(AddRequestTempPath, JsonSerializer.Serialize(request), Utf8NoBom);
            File.Move(AddRequestTempPath, AddRequestPath, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            CrashLog.Write("写下右键菜单请求失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 取走待处理的请求（读取并删除）。没有或读不出来时返回 null。
    ///
    /// 读不出来必须**删掉**：坏文件留在那儿会让每次配置重载都重试一遍而永远失败 ——
    /// 那是一个不会自愈的死循环。
    /// </summary>
    public ShellAddRequest? TakeAddRequest()
    {
        try
        {
            if (!File.Exists(AddRequestPath)) return null;

            var json = File.ReadAllText(AddRequestPath);
            File.Delete(AddRequestPath);

            return JsonSerializer.Deserialize<ShellAddRequest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            });
        }
        catch (Exception ex)
        {
            CrashLog.Write("读取右键菜单请求失败", ex);
            try { File.Delete(AddRequestPath); } catch { /* 删不掉也就算了，下次再试 */ }
            return null;
        }
    }

    /// <summary>
    /// 把菜单写回 menus.json 并重新加载。
    /// 设置面板里增删菜单项走这里 —— 用户不必再手改 JSON。
    /// </summary>
    public bool SaveMenu(MenuSpec menu, out string? error)
    {
        error = null;
        try
        {
            System.IO.Directory.CreateDirectory(_directory);
            File.WriteAllText(MenusPath, SerializeMenuPreservingOthers(menu), Utf8NoBom);

            var result = Reload();
            if (!result.MenuOk && result.Problems.Count > 0) error = result.Summary;
            return result.MenuOk;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            CrashLog.Write("保存菜单失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 把整套启动队列写回 launch-queues.json（设置面板的「启动队列」分区调用）。
    ///
    /// 与 <see cref="SaveMenu"/> 的两点不同：
    /// 1. **原子写**（先写 .tmp 再改名）。这份文件在设置面板里是「每改一下写一次」的，
    ///    直接覆盖会让同时监听的 FileSystemWatcher 有机会读到写了一半的内容。
    ///    临时文件后缀不是 .json，不匹配监视器的 *.json 过滤，所以不会多触发一次目录事件
    ///    （同 <see cref="TryWriteAddRequest"/> 的理由）。
    /// 2. **写完不在这里回读文件**，而是直接把传入的这份赋给 <see cref="Queues"/>。
    ///    刚写下去的这份就是权威数据；回读文件只会重新引入「读与防抖重载赛跑」的问题
    ///    （重载还没发生，读到的仍是旧列表 —— 实测表现为面板里新建的队列消失、删除的还在）。
    ///    <see cref="Changed"/> 事件仍由 400ms 防抖热重载照常发出，托盘的「启动队列」
    ///    子菜单在那半秒内跟上，而面板的立即回拉从此拿到的是新数据。
    /// </summary>
    public bool SaveQueues(IReadOnlyList<LaunchQueueSpec> queues, out string? error)
    {
        error = null;
        var tempPath = QueuesPath + ".tmp";
        try
        {
            System.IO.Directory.CreateDirectory(_directory);
            File.WriteAllText(tempPath, LaunchQueuesMapper.Serialize(LaunchQueuesMapper.ToFile(queues)), Utf8NoBom);
            File.Move(tempPath, QueuesPath, overwrite: true);

            // 写成功之后立刻更新内存里的那份：调用方（设置面板）紧接着就会读 Queues，
            // 而防抖热重载要等 400ms 才来，中间这段窗口期里它必须已经是新的。
            Queues = queues;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            CrashLog.Write("保存启动队列失败", ex);

            // 失败的 .tmp 留在目录里没有意义（它不是 .json，不会触发热重载），顺手清掉。
            try { File.Delete(tempPath); } catch { /* 删不掉也就算了，下次写会覆盖 */ }
            return false;
        }
    }

    /// <summary>
    /// 把一串按键变更叠加到一份配置上，产出重写全文与校验结果（纯函数，单测落点）。
    ///
    /// 刻意不碰文件系统：这里回答的是「叠加后是什么」与「这份结果合不合法」，
    /// 而「拿哪份当基底、写到哪个文件」是调用方的事。分开之后这条规则才能在单测里
    /// 用几行断言锁住 —— 整份快照写回那套机制恰恰因为**没有可以断言的落点**，
    /// 才让「没打算改的键被覆写」藏了两轮（PMX #9）。
    ///
    /// 校验放在**叠加之后整体**做，而不是逐条：一条变更单独看合法、与另一条合起来
    /// 才越界（比如展开延迟与收起延迟必须保持先后）的情况只在这里才看得见。
    /// 失败时整体拒绝 —— 拒绝比只写一半更好，半份写入会让文件与内存各说各话。
    /// </summary>
    public static (string? NextJson, string? Error, AppConfig? Next) ApplyMutations(
        AppConfig basis, IReadOnlyList<Func<AppConfig, AppConfig>> mutations)
    {
        var next = basis;
        foreach (var mutation in mutations) next = mutation(next);

        var problems = next.Validate();
        if (problems.Count > 0) return (null, problems[0], null);

        return (RenderConfig(next), null, next);
    }

    /// <summary>
    /// 按键更新 config.json：基底取**磁盘最新值**（而不是内存缓存——文件可能刚被别的进程
    /// 或手改动过，内存永远滞后一拍，这正是整份快照写回丢键的根源）。这是设置类改动的
    /// 唯一写入口；一个操作只能动自己的键，谁也无权替别的键做主。
    /// 磁盘解析失败时退回内存最后一份有效配置作基底：坏文件不该把用户的设置操作整个堵死。
    /// </summary>
    public bool UpdateConfig(IReadOnlyList<Func<AppConfig, AppConfig>> mutations, out string? error)
    {
        error = null;
        try
        {
            // 基底只看文件。用 File.Exists 分开「不存在」与「存在但读不出来」两件事：
            // 前者意味着首启种子该由 LoadOrCreateDefaults 负责（这里顺手以内存值为底补一份
            // 完整文件即可）；后者才走下面的退回路径。
            var basis = Config;
            if (File.Exists(ConfigPath))
            {
                try
                {
                    basis = AppConfig.Parse(File.ReadAllText(ConfigPath));
                }
                catch (Exception ex)
                {
                    // 退回内存值继续写：这次写入本身会产出一份完整、合法的文件，
                    // 等于顺手修好了坏文件。但仍记日志 —— 否则「用户的坏配置被改写」
                    // 这件事在事后毫无痕迹可查。
                    CrashLog.Write("配置基底读取失败，退回内存值", ex);
                }
            }

            var (json, applyError, next) = ApplyMutations(basis, mutations);
            if (json is null || next is null)
            {
                error = applyError;
                return false;
            }

            System.IO.Directory.CreateDirectory(_directory);
            File.WriteAllText(ConfigPath, json, Utf8NoBom);

            // 与 SaveConfig 同一收尾口径：落盘后回读一次生效，内存与文件保持一致。
            var result = Reload();
            if (!result.AllOk) error = result.Summary;
            return result.ConfigOk;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            CrashLog.Write("按键保存配置失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 把配置整份写回文件。
    ///
    /// **设置链路不再走这里**（PMX #9 的架构结论）：整份快照写回意味着调用方持旧快照时
    /// 会覆写用户没打算改的键，这正是 v1.3.1 → v1.4.0 两轮丢失勾选的机制。
    /// 保留它只为两类不经过用户逐键操作的路径：首启种子与迁移。
    /// </summary>
    public bool SaveConfig(AppConfig config, out string? error)
    {
        error = null;
        try
        {
            System.IO.Directory.CreateDirectory(_directory);
            File.WriteAllText(ConfigPath, RenderConfig(config), Utf8NoBom);

            var result = Reload();
            if (!result.AllOk) error = result.Summary;
            return result.ConfigOk;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            CrashLog.Write("保存配置失败", ex);
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _debounce.Stop();
        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Changed -= OnFileTouched;
            _watcher.Created -= OnFileTouched;
            _watcher.Renamed -= OnFileTouched;
            _watcher.Dispose();
            _watcher = null;
        }
    }
}
