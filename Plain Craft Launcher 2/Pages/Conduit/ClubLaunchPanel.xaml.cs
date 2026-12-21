using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PCL.Core.App;
using PCL.Core.Conduit;
using PCL.Core.UI.Theme;

namespace PCL;

public partial class ClubLaunchPanel : UserControl
{
    private static readonly Brush OnlineBrush = _Frozen("#2FA86A");
    private static readonly Brush OfflineBrush = _Frozen("#A0A0A8");
    private static readonly Brush CheckingBrush = _Frozen("#E0A93B");
    private static readonly BitmapImage ClubIcon = _LoadClubIcon();

    private bool _ready;
    private bool _entranceShown;
    private ServerChoice[] _serverChoices = [];
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly ClubServerStatusProbe _statusProbe = new();
    private CancellationTokenSource? _statusCancellation;
    private bool _statusRefreshRunning;

    public enum ServerState { None, Checking, Online, Offline }

    /// <summary>服务器卡片的视图模型。状态由后台探测更新，界面只做展示。</summary>
    public sealed class ServerChoice(ClubServer server, bool selected) : INotifyPropertyChanged
    {
        private ServerState _state = server.Id == "none" ? ServerState.None : ServerState.Checking;
        private ClubServerStatus? _status;
        private ImageSource? _favicon;
        private byte[]? _faviconBytes;

        public ClubServer Server => server;
        public string Id => server.Id;
        public string Name => server.Name;
        public ServerState State => _state;
        public ClubServerStatus? Status => _status;

        public bool Selected
        {
            get => selected;
            set { if (selected != value) { selected = value; _Raise(); } }
        }

        public ImageSource? Icon => server.Id == "none" ? null : _favicon ?? ClubIcon;
        public double IconOpacity => _state == ServerState.Offline && _favicon is null ? 0.45 : 1;
        public Visibility PlayGlyphVisibility => server.Id == "none" ? Visibility.Visible : Visibility.Collapsed;
        public Visibility StatusDotVisibility => _state == ServerState.None ? Visibility.Collapsed : Visibility.Visible;

        public Brush StatusBrush => _state switch
        {
            ServerState.Online => OnlineBrush,
            ServerState.Checking => CheckingBrush,
            _ => OfflineBrush
        };

        public string StatusText => _state switch
        {
            ServerState.None => "不自动连接服务器",
            ServerState.Checking => "正在检测…",
            ServerState.Offline => "暂时无法连接",
            _ => _status!.Latency is long ms and > 0
                ? $"{_status.OnlinePlayers}/{_status.MaxPlayers} 在线 · {ms} ms"
                : $"{_status.OnlinePlayers}/{_status.MaxPlayers} 在线"
        };

        public IReadOnlyList<MotdSpan> Motd => _state == ServerState.Online ? _status!.Motd : Array.Empty<MotdSpan>();
        public Visibility MotdVisibility => Motd.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public string Tooltip
        {
            get
            {
                if (server.Id == "none") return "只启动游戏，不自动进服。";
                var lines = new List<string> { $"{server.Name}（{server.Address}）" };
                if (_state == ServerState.Online)
                {
                    if (_status!.VersionName is { } version) lines.Add($"版本：{version}");
                    var motd = MotdText.ToPlainText(_status.Motd);
                    if (motd.Length > 0) lines.Add(motd);
                    if (_status.SampleNames.Count > 0) lines.Add("在线玩家（服务器返回，可能不全）：" + string.Join("、", _status.SampleNames));
                }
                else if (_state == ServerState.Offline) lines.Add("服务器无响应，后台自动重试。");
                lines.Add("服务器状态不代表账号有准入资格。");
                return string.Join("\n", lines);
            }
        }

        /// <summary>在 UI 线程调用；图标须已在后台线程解码并冻结。</summary>
        public void Apply(ClubServerStatus status, ImageSource? decodedIcon)
        {
            _status = status;
            _state = status.IsKnown ? ServerState.Online : ServerState.Offline;
            if (status.IsKnown)
            {
                // 图标内容未变时保留原对象，避免每次刷新闪烁
                if (status.FaviconPng is null) { _favicon = null; _faviconBytes = null; }
                else if (_faviconBytes is null || !_faviconBytes.AsSpan().SequenceEqual(status.FaviconPng))
                {
                    _favicon = decodedIcon;
                    _faviconBytes = decodedIcon is null ? null : status.FaviconPng;
                }
            }
            _RaiseAll();
        }

        /// <summary>手动刷新时把离线卡片切回“检测中”。</summary>
        public void MarkChecking()
        {
            if (_state != ServerState.Offline) return;
            _state = ServerState.Checking;
            _RaiseAll();
        }

        /// <summary>主题切换后重新计算 MOTD 颜色。</summary>
        public void RefreshMotd() => _Raise(nameof(Motd));

        public event PropertyChangedEventHandler? PropertyChanged;
        private void _Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        private void _RaiseAll() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    public ClubLaunchPanel()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            IntroCard.Visibility = Config.Preference.Homepage.ClubIntro ? Visibility.Visible : Visibility.Collapsed;
            ServersCard.Visibility = Config.Preference.Homepage.ClubServers ? Visibility.Visible : Visibility.Collapsed;
            var selected = ClubCatalog.FindServer(Config.System.ClubServer);
            if (_serverChoices.Length == 0)
            {
                _serverChoices = ClubCatalog.Servers.Select(s => new ServerChoice(s, s.Id == selected.Id)).ToArray();
                Servers.ItemsSource = _serverChoices;
            }
            UpdateDestination(selected);
            UpdateBadge();
            _ready = true;
            ApplyGlass();
            ThemeService.ColorModeChanged += _OnColorModeChanged;
            ThemeService.ColorThemeChanged += _OnColorThemeChanged;
            if (Config.Preference.Homepage.ClubIntro || Config.Preference.Homepage.ClubServers) StartStatusRefresh();
            if (!_entranceShown)
            {
                _entranceShown = true;
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(_PlayEntrance));
            }
        };
        _statusTimer.Tick += (_, _) => _ = RefreshServerStatusesAsync();
        Unloaded += (_, _) =>
        {
            _ready = false;
            ThemeService.ColorModeChanged -= _OnColorModeChanged;
            ThemeService.ColorThemeChanged -= _OnColorThemeChanged;
            StopStatusRefresh();
        };
    }

    private void _OnColorModeChanged(bool isDarkMode, ColorTheme theme)
        => Dispatcher.BeginInvoke(new Action(() =>
        {
            ApplyGlass();
            foreach (var choice in _serverChoices) choice.RefreshMotd();
        }));

    private void _OnColorThemeChanged(ColorTheme theme)
        => Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ApplyGlass));

    /// <summary>
    ///     Liquid-glass surfaces for the club cards. The tint comes from the active
    ///     palette's card background, so every theme keeps its own hue; only the
    ///     alpha drops to let the campus backdrop through. Alphas are chosen so
    ///     body text keeps at least the contrast MOTD colours are tuned for.
    ///     Plain frozen brushes only: no live blur, so software rendering stays fast.
    /// </summary>
    internal void ApplyGlass()
    {
        var dark = ThemeService.IsDarkMode;
        var tint = (TryFindResource("ColorBrushTransparentBackground") as SolidColorBrush)?.Color
                   ?? (dark ? Color.FromRgb(0x1F, 0x16, 0x24) : Color.FromRgb(0xFB, 0xFB, 0xFB));
        var accent = (TryFindResource("ColorBrush8") as SolidColorBrush)?.Color ?? Color.FromRgb(0xF3, 0xE8, 0xF8);
        Color WithAlpha(Color c, double a) => Color.FromArgb((byte)Math.Round(a * 255), c.R, c.G, c.B);
        var white = Colors.White;

        // Card brushes stay unfrozen: MyCard animates its background between themes.
        // Outer cards are a light veil; tiles add a second thin layer, so the two
        // stacked still leave the campus lines and colours clearly visible.
        var cardColor = WithAlpha(tint, dark ? 0.36 : 0.32);
        foreach (var card in new[] { IntroCard, ServersCard })
        {
            card.BackgroundBrush = new SolidColorBrush(cardColor);
            // MyCard's drop shadow fills its whole interior with a solid colour
            // (7 % idle, 40 % on hover). Under glass that reads as an opaque
            // backing plate, so the club cards use the rim overlay instead.
            card.MainChrome.Visibility = Visibility.Collapsed;
        }

        Resources["ClubGlassTile"] = _FreezeBrush(new SolidColorBrush(WithAlpha(tint, dark ? 0.46 : 0.44)));
        Resources["ClubGlassTileHover"] = _FreezeBrush(new SolidColorBrush(WithAlpha(white, dark ? 0.08 : 0.26)));
        Resources["ClubGlassBadge"] = _FreezeBrush(new SolidColorBrush(WithAlpha(accent, dark ? 0.40 : 0.55)));
        Resources["ClubGlassEdge"] = _FreezeBrush(new LinearGradientBrush(new GradientStopCollection
        {
            new(WithAlpha(white, dark ? 0.38 : 0.95), 0),
            new(WithAlpha(white, dark ? 0.12 : 0.40), 0.4),
            new(WithAlpha(white, dark ? 0.08 : 0.28), 1)
        }, 90));
        Resources["ClubGlassSheen"] = _FreezeBrush(new LinearGradientBrush(new GradientStopCollection
        {
            new(WithAlpha(white, dark ? 0.10 : 0.34), 0),
            new(WithAlpha(white, dark ? 0.02 : 0.06), 0.42),
            new(WithAlpha(white, 0), 0.6)
        }, 90));
        Resources["ClubGlassOutline"] = _FreezeBrush(new SolidColorBrush(dark ? Color.FromArgb(0x55, 0, 0, 0) : Color.FromArgb(0x1A, 0x2A, 0x10, 0x3A)));
    }

    private static T _FreezeBrush<T>(T brush) where T : Brush
    {
        brush.Freeze();
        return brush;
    }

    private void Server_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready || sender is not RadioButton { Tag: string id }) return;
        var server = ClubCatalog.FindServer(id);
        foreach (var choice in _serverChoices) choice.Selected = choice.Id == server.Id;
        Config.System.ClubServer = server.Id;
        UpdateDestination(server);
        UpdateBadge();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        foreach (var choice in _serverChoices) choice.MarkChecking();
        UpdateBadge();
        _ = RefreshServerStatusesAsync(force: true);
    }

    private void UpdateDestination(ClubServer server) => DestinationHint.Text = server.Id == "none"
        ? "只启动游戏，不自动入服"
        : $"启动后自动进入 {server.Name}";

    /// <summary>顶部徽章：选中服务器时显示其人数；只启动游戏时显示社团总在线（两条模组服线路共享玩家，只计一次）。</summary>
    private void UpdateBadge()
    {
        var selected = _serverChoices.FirstOrDefault(c => c.Selected);
        if (selected is null || selected.Id == "none")
        {
            ClubOnlineLabel.Text = "社团在线";
            var known = _serverChoices.Where(c => c.State == ServerState.Online).Select(c => c.Status!).ToArray();
            var checking = _serverChoices.Any(c => c.State == ServerState.Checking);
            if (known.Length == 0)
            {
                _SetBadge(checking ? "…" : "—", "", checking ? CheckingBrush : OfflineBrush,
                    checking ? "正在读取各服务器状态。" : "暂时无法读取社团服务器状态。");
                return;
            }
            var modded = known.Where(s => s.ServerId is "modded" or "modded-alt").Select(s => s.OnlinePlayers!.Value).DefaultIfEmpty(0).Max();
            var others = known.Where(s => s.ServerId is not ("modded" or "modded-alt")).Sum(s => s.OnlinePlayers!.Value);
            _SetBadge((modded + others).ToString(), "", OnlineBrush,
                "各服在线人数合计；模组服双线路同服，只算一次。");
            return;
        }

        ClubOnlineLabel.Text = "所选入口在线";
        switch (selected.State)
        {
            case ServerState.Online:
                var status = selected.Status!;
                _SetBadge(status.OnlinePlayers!.Value.ToString(), "/" + status.MaxPlayers, OnlineBrush, selected.Tooltip);
                break;
            case ServerState.Checking:
                _SetBadge("…", "", CheckingBrush, "正在读取所选服务器状态。");
                break;
            default:
                _SetBadge("离线", "", OfflineBrush, "所选服务器暂时连不上，后台自动重试。");
                break;
        }
    }

    private void _SetBadge(string count, string max, Brush dot, string tooltip)
    {
        ClubOnlineCount.Text = count;
        ClubOnlineCount.FontSize = count.Length > 3 && !char.IsDigit(count[0]) ? 16 : 20;
        ClubOnlineMax.Text = max;
        ClubOnlineMax.Visibility = string.IsNullOrEmpty(max) ? Visibility.Collapsed : Visibility.Visible;
        ClubOnlineDot.Fill = dot;
        ClubOnlineBadge.ToolTip = tooltip;
    }

    private void StartStatusRefresh()
    {
        StopStatusRefresh();
        _statusCancellation = new CancellationTokenSource();
        _statusTimer.Start();
        _ = RefreshServerStatusesAsync();
    }

    private void StopStatusRefresh()
    {
        _statusTimer.Stop();
        _statusCancellation?.Cancel();
        _statusCancellation?.Dispose();
        _statusCancellation = null;
    }

    /// <summary>后台并行探测全部服务器；网络与图标解码都不在 UI 线程上进行。</summary>
    private async Task RefreshServerStatusesAsync(bool force = false)
    {
        if (!_ready || _statusRefreshRunning || _statusCancellation is not { } cancellation) return;
        _statusRefreshRunning = true;
        if (force) RefreshButton.IsEnabled = false;
        var token = cancellation.Token;
        try
        {
            var servers = _serverChoices.Select(c => c.Server).ToArray();
            var results = await Task.Run(async () =>
            {
                var statuses = await _statusProbe.QueryManyAsync(servers, token).ConfigureAwait(false);
                return statuses.Select(s => (Status: s, Icon: (ImageSource?)ClubMotd.DecodeIcon(s.FaviconPng))).ToArray();
            }, token);
            if (!_ready || token.IsCancellationRequested) return;
            foreach (var (status, icon) in results)
                _serverChoices.FirstOrDefault(c => c.Id == status.ServerId)?.Apply(status, icon);
            UpdateBadge();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            ModBase.Log(ex, "[Conduit] 社团服务器状态刷新失败", ModBase.LogLevel.Debug);
        }
        finally
        {
            _statusRefreshRunning = false;
            RefreshButton.IsEnabled = true;
        }
    }

    /// <summary>卡片依次淡入上移，只播放一次。</summary>
    private void _PlayEntrance()
    {
        var delay = 0;
        foreach (var choice in _serverChoices)
        {
            if (Servers.ItemContainerGenerator.ContainerFromItem(choice) is not FrameworkElement container) continue;
            var translate = new TranslateTransform(0, 10);
            container.RenderTransform = translate;
            container.Opacity = 0;
            var begin = TimeSpan.FromMilliseconds(delay);
            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            container.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { BeginTime = begin });
            translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(320)) { BeginTime = begin, EasingFunction = ease });
            delay += 60;
        }
    }

    private void ShowHistory_Click(object sender, MouseButtonEventArgs e)
        => ClubUpdates.ShowHistory();

    private static Brush _Frozen(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static BitmapImage _LoadClubIcon()
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri("pack://application:,,,/Plain Craft Launcher 2;component/Images/Wzbc/club-logo.png");
        image.DecodePixelWidth = 64;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
