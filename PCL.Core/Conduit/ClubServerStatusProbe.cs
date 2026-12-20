using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PCL.Core.Link.McPing;
using PCL.Core.Link.McPing.Model;
using PCL.Core.Minecraft;

namespace PCL.Core.Conduit;

/// <summary>社团服务器状态探测结果。</summary>
public sealed record ClubServerStatus(
    string ServerId,
    string Address,
    int? OnlinePlayers,
    int? MaxPlayers,
    long? Latency)
{
    public IReadOnlyList<string> SampleNames { get; init; } = Array.Empty<string>();

    /// <summary>已解析的 MOTD 样式片段；未知或离线时为空。</summary>
    public IReadOnlyList<MotdSpan> Motd { get; init; } = Array.Empty<MotdSpan>();

    /// <summary>已校验的 PNG 图标字节；服务器未提供或格式无效时为 null。</summary>
    public byte[]? FaviconPng { get; init; }

    /// <summary>服务器报告的版本名（可能含代理名称）。</summary>
    public string? VersionName { get; init; }

    public bool IsKnown => OnlinePlayers.HasValue && MaxPlayers.HasValue;

    public string PlayerSummary => ServerId == "none"
        ? string.Empty
        : IsKnown ? $"在线人数：{OnlinePlayers}/{MaxPlayers}" : "在线人数：未知";

    public static ClubServerStatus Unknown(ClubServer server)
        => new(server.Id, server.Address, null, null, null);

    public static ClubServerStatus FromResult(ClubServer server, McPingResult result)
    {
        var players = result.Players;
        if (players is null || players.Online < 0 || players.Max < 0)
            return Unknown(server);

        var status = new ClubServerStatus(server.Id, server.Address, players.Online, players.Max, result.Latency)
        {
            SampleNames = _GetSampleNames(players.Samples),
            Motd = result.RawDescription is { } raw ? MotdText.Parse(raw) : MotdText.ParseLegacy(result.Description),
            FaviconPng = ServerFavicon.TryDecode(result.Favicon),
            VersionName = string.IsNullOrWhiteSpace(result.Version?.Name) ? null : result.Version.Name.Trim()
        };
        return status;
    }

    private static IReadOnlyList<string> _GetSampleNames(IReadOnlyList<McPingPlayerSampleResult>? samples)
    {
        if (samples is not { Count: > 0 }) return Array.Empty<string>();

        var names = new List<string>();
        var ids = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var fallbackNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var sample in samples)
        {
            var name = sample.Name?.Trim() ?? string.Empty;
            var id = _NormalizePlayerId(sample.Id);
            if (id.Length > 0)
            {
                if (ids.TryGetValue(id, out var existingIndex))
                {
                    if (names[existingIndex].Length == 0 && name.Length > 0)
                        names[existingIndex] = name;
                    continue;
                }

                ids[id] = names.Count;
                names.Add(name);
            }
            else if (name.Length > 0 && fallbackNames.Add(name))
            {
                names.Add(name);
            }
        }

        var uniqueNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return names.Where(name => name.Length > 0 && uniqueNames.Add(name)).ToArray();
    }

    private static string _NormalizePlayerId(string? id)
    {
        if (!Guid.TryParse(id, out var guid) || guid == Guid.Empty)
            return string.Empty;
        return guid.ToString("N");
    }
}

/// <summary>
/// 查询社团公开服务器状态。存在 SRV 记录时 TCP 连接 SRV target，握手包仍写入原始主机名，
/// 让 Velocity 等 forced-host 配置收到正确的握手主机名。
/// </summary>
public sealed class ClubServerStatusProbe
{
    public const int DefaultPort = 25565;
    /// <summary>社团入口经 frp 等内网穿透转发，首包往返常在 0.5 秒以上，留足余量。</summary>
    public const int DefaultTimeoutMilliseconds = 6000;

    private readonly int _timeoutMilliseconds;
    private readonly Func<string, CancellationToken, Task<ServerAddressResolver.StatusEndpoint>> _resolveAddress;
    private readonly Func<string, string, int, int, IMcPingService> _createPing;

    /// <param name="timeoutMilliseconds">单次查询（含 DNS）的总超时。</param>
    /// <param name="resolveAddress">解析状态端点；默认查询 SRV 并连接其 target。</param>
    /// <param name="createPing">按（握手主机、连接主机、端口、超时）创建探测服务。</param>
    public ClubServerStatusProbe(
        int timeoutMilliseconds = DefaultTimeoutMilliseconds,
        Func<string, CancellationToken, Task<ServerAddressResolver.StatusEndpoint>>? resolveAddress = null,
        Func<string, string, int, int, IMcPingService>? createPing = null)
    {
        if (timeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(timeoutMilliseconds));
        _timeoutMilliseconds = timeoutMilliseconds;
        _resolveAddress = resolveAddress ?? ServerAddressResolver.GetStatusEndpointAsync;
        _createPing = createPing ?? ((handshakeHost, connectHost, port, timeout) =>
            McPingServiceFactory.CreateServiceByHost(handshakeHost, connectHost, port, timeout));
    }

    /// <summary>查询单个服务器；无地址的 none 入口不会发起网络请求。</summary>
    public async Task<ClubServerStatus> QueryAsync(ClubServer server, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(server);
        if (server.Id == "none" || string.IsNullOrWhiteSpace(server.Address))
            return ClubServerStatus.Unknown(server);

        cancellationToken.ThrowIfCancellationRequested();
        using var timeoutCancellation = new CancellationTokenSource(_timeoutMilliseconds);
        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, timeoutCancellation.Token);
        var probeToken = linkedCancellation.Token;
        try
        {
            var endpoint = await _resolveAddress(server.Address, probeToken).ConfigureAwait(false);
            probeToken.ThrowIfCancellationRequested();
            // Connect to the SRV target (the original host may not even have an A record),
            // but keep the original host in the handshake so forced-host routing still works.
            using var ping = _createPing(endpoint.HandshakeHost, endpoint.ConnectHost, endpoint.Port, _timeoutMilliseconds);
            // The home status card only needs the status response.  Modern proxies may close
            // immediately after status and do not promise a pong; keep the existing full ping
            // behavior for injected/legacy implementations used by other callers and tests.
            var result = ping is McPingService modernPing
                ? await modernPing.PingStatusOnlyAsync(probeToken).ConfigureAwait(false)
                : await ping.PingAsync(probeToken).ConfigureAwait(false);
            probeToken.ThrowIfCancellationRequested();
            return result is null ? ClubServerStatus.Unknown(server) : ClubServerStatus.FromResult(server, result);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ClubServerStatus.Unknown(server);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // A status card should remain usable when one public endpoint is down.
            return ClubServerStatus.Unknown(server);
        }
    }

    /// <summary>并行查询给定服务器，不合并重复主机名，也不查询 none 入口。</summary>
    public async Task<IReadOnlyList<ClubServerStatus>> QueryManyAsync(
        IEnumerable<ClubServer> servers,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(servers);
        var targets = servers.Where(server => server is not null &&
                                              server.Id != "none" &&
                                              !string.IsNullOrWhiteSpace(server.Address)).ToArray();
        cancellationToken.ThrowIfCancellationRequested();
        return await Task.WhenAll(targets.Select(server => QueryAsync(server, cancellationToken)))
            .ConfigureAwait(false);
    }
}
