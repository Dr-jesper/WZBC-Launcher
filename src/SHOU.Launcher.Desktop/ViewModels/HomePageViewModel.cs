using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using SHOU.Launcher.Core.Abstractions;

namespace SHOU.Launcher.Desktop.ViewModels;

/// <summary>One destination card. Icon instances are cached per favicon so refreshes keep record equality.</summary>
public sealed record ServerChoice(string Id, string Name, string Detail, string Status, string Motd = "", Bitmap? Icon = null, bool? Online = null)
{
    public bool IsLocal => Id == "none";
    public bool HasMotd => Motd.Length > 0;
    public bool HasIcon => Icon is not null;
    public bool ShowGlyph => Icon is null;
    public string Glyph => IsLocal ? "▶" : "◆";
    public IBrush StatusColor => Online switch { true => HomePageViewModel.OnlineBrush, false => HomePageViewModel.OfflineBrush, _ => HomePageViewModel.UnknownBrush };
}

public sealed partial class HomePageViewModel : PageViewModel
{
    private bool _showClubIntroduction;
    private bool _showClubServers;
    private bool _rotateHomeBackground = true;
    private double _windowOpacity = 1;
    public bool ShowClubIntroduction => _showClubIntroduction && !IsCustomHome;
    public bool ShowClubServers => _showClubServers && !IsCustomHome;
    public bool RotateHomeBackground => _rotateHomeBackground;
    public double WindowOpacity => _windowOpacity;
    public ObservableCollection<ServerChoice> Servers { get; } = [];
    private ServerChoice? _selectedServer;
    public ServerChoice? SelectedServer
    {
        get => _selectedServer;
        set { if (SetProperty(ref _selectedServer, value)) { OnPropertyChanged(nameof(DestinationSummary)); Owner.NotifyState(); } }
    }
    public string SelectedServerId => SelectedServer?.Id ?? "none";
    public string DestinationSummary => SelectedServerId == "none" ? "只启动游戏，不自动连接服务器。" : $"启动后前往 {SelectedServer?.Name}。";
    public string BrandName => Owner.Snapshot.Build.Name;
    public string ClubName => "潮涌核心社";
    public string SelectedInstanceName => Owner.Snapshot.Instances.FirstOrDefault(i => i.Id == Owner.Snapshot.SelectedInstanceId)?.Name ?? "尚未选择实例";
    public string OnlinePlayerSummary
    {
        get
        {
            var servers = Owner.Snapshot.Servers.Where(s => s.Id != "none").ToArray();
            var known = servers.Where(s => s.OnlinePlayers is not null).ToArray();
            // The entrances share the club gateway: do not count the same population three times.
            return known.Length == 0 ? "未知" : known.Max(s => s.OnlinePlayers ?? 0).ToString() + (known.Length < servers.Length ? "+" : "");
        }
    }
    internal static readonly IBrush OnlineBrush = new ImmutableSolidColorBrush(Color.Parse("#3FB950"));
    internal static readonly IBrush OfflineBrush = new ImmutableSolidColorBrush(Color.Parse("#D0473C"));
    internal static readonly IBrush UnknownBrush = new ImmutableSolidColorBrush(Color.Parse("#9A9A9A"));
    public IBrush OnlineDotColor => Owner.Snapshot.Servers.Any(s => s.Id != "none" && s.OnlinePlayers is not null) ? OnlineBrush : UnknownBrush;
    public string PlatformSummary => Owner.PlatformSummary;
    public string DataDirectory => Service.Paths.DataDirectory;
    public string CapabilitiesSummary => Service.Capabilities.Limitations.Count == 0 ? "平台基础能力已就绪。" : string.Join("\n", Service.Capabilities.Limitations);
    public AsyncRelayCommand RefreshServersCommand { get; }
    public AsyncRelayCommand OpenWikiCommand { get; }
    public AsyncRelayCommand OpenGuideCommand { get; }
    public AsyncRelayCommand OpenReleasesCommand { get; }
    public AsyncRelayCommand OpenDataDirectoryCommand { get; }

    public AsyncRelayCommand OpenSkinSiteCommand { get; }
    public AsyncRelayCommand OpenCampusMapCommand { get; }

    public HomePageViewModel(MainWindowViewModel owner) : base(owner, "社团首页", "把校园搬进方块里")
    {
        RefreshServersCommand = AsyncCommand(RefreshServerStatusAsync, () => !IsServerRefreshing);
        OpenWikiCommand = Open("https://wzbcmc.cn/");
        OpenGuideCommand = Open("https://wzbcmc.cn/servers.html");
        OpenSkinSiteCommand = Open("https://skin.wzbcmc.cn/");
        OpenCampusMapCommand = Open("https://wzbcmc.cn/campus-maps/2d/");
        OpenReleasesCommand = AsyncCommand(OpenUpdatesAsync);
        OpenDataDirectoryCommand = AsyncCommand(() => Owner.RunControlAsync("打开数据目录", ct => Owner.ExternalLauncher.OpenDirectoryAsync(Service.Paths.DataDirectory, ct)));
        InitializeCommunityCommands();
    }
    private AsyncRelayCommand Open(string url) => AsyncCommand(() => Owner.RunControlAsync("打开链接", ct => Owner.ExternalLauncher.OpenUriAsync(new Uri(url), ct)));
    public void SetPresentation(bool showIntroduction, bool showServers, bool rotateBackground = true, double opacity = 1)
    {
        SetProperty(ref _showClubIntroduction, showIntroduction, nameof(ShowClubIntroduction));
        SetProperty(ref _showClubServers, showServers, nameof(ShowClubServers));
        SetProperty(ref _rotateHomeBackground, rotateBackground, nameof(RotateHomeBackground));
        SetProperty(ref _windowOpacity, Math.Clamp(double.IsFinite(opacity) ? opacity : 1, 0.25, 1), nameof(WindowOpacity));
    }
    public override void Refresh(LauncherSnapshot snapshot)
    {
        var selectedId = SelectedServerId;
        var choices = new List<ServerChoice> { new("none", "只启动游戏", "不自动入服", "本地启动") };
        foreach (var server in snapshot.Servers.Where(s => s.Id != "none"))
            choices.Add(new(server.Id, server.Name, server.Address, StatusLine(server), server.Motd?.Trim() ?? "", ServerIcon(server),
                server.OnlinePlayers is not null ? true : server.Status == "状态暂不可用" ? false : null));
        if (!Servers.SequenceEqual(choices)) { Servers.Clear(); foreach (var choice in choices) Servers.Add(choice); }
        _selectedServer = Servers.FirstOrDefault(s => s.Id == selectedId) ?? Servers[0];
        OnPropertyChanged(nameof(SelectedServer));
        OnPropertyChanged(nameof(DestinationSummary));
        OnPropertyChanged(nameof(BrandName));
        OnPropertyChanged(nameof(SelectedInstanceName));
        OnPropertyChanged(nameof(OnlinePlayerSummary));
        OnPropertyChanged(nameof(OnlineDotColor));
        OnPropertyChanged(nameof(ServerStatusSummary));
        OnPropertyChanged(nameof(PlatformSummary));
        OnPropertyChanged(nameof(CapabilitiesSummary));
        base.Refresh(snapshot);
    }
    private static string StatusLine(ClubServer server)
    {
        if (server.OnlinePlayers is not { } online) return server.Status;
        var players = server.MaximumPlayers is { } maximum ? $"{online}/{maximum} 人在线" : $"{online} 人在线";
        var latency = server.PingMilliseconds ?? server.ResponseMilliseconds;
        return latency is { } ms ? $"{players} · {ms} ms" : players;
    }
    private readonly Dictionary<string, (string Key, Bitmap Image)> serverIcons = [];
    private Bitmap? ServerIcon(ClubServer server)
    {
        if (server.IconPng is not { Length: > 0 } png) return serverIcons.TryGetValue(server.Id, out var kept) ? kept.Image : null;
        var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png));
        if (serverIcons.TryGetValue(server.Id, out var cached) && cached.Key == key) return cached.Image;
        try
        {
            using var stream = new MemoryStream(png, false);
            var image = Bitmap.DecodeToWidth(stream, 64);
            serverIcons[server.Id] = (key, image);
            return image;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or NotSupportedException) { return null; }
    }
}
