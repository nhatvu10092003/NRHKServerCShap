// ============================================================================
// Tệp: GameServer.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lắng nghe kết nối TCP trên cổng game, kiểm tra danh sách IP cho phép,
//            giới hạn số phiên mỗi IP và tiếp nhận phiên người chơi mới.
// ============================================================================

using System.Net;
using System.Net.Sockets;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Server;

public sealed class GameServer : IDisposable
{
    private readonly ServerConfig _config;
    private readonly HashSet<string> _whitelist;
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _acceptTask;
    private int _nextSessionId;

    public bool IsRunning { get; private set; }
    public int Port => _config.Server.Port;
    public string Host => _config.Server.Host;

    public GameServer(ServerConfig config)
    {
        _config = config;
        _whitelist = new HashSet<string>(
            config.Server.WhitelistIp.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);
    }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }
        var address = string.IsNullOrWhiteSpace(_config.Server.Host) || _config.Server.Host == "0.0.0.0"
            ? IPAddress.Any
            : IPAddress.Parse(_config.Server.Host);
        _listener = new TcpListener(address, _config.Server.Port);
        _listener.Start(_config.Server.Backlog);
        _cts = new CancellationTokenSource();
        IsRunning = true;
        _acceptTask = Task.Run(() => AcceptLoopAsync(_cts.Token));
        Log.Success($"Máy chủ TCP đang lắng nghe tại {_config.Server.Host}:{_config.Server.Port}");
    }

    private async Task AcceptLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && _listener is not null)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                Log.Error("GameServer.Accept", ex);
                continue;
            }

            try
            {
                string ip = (client.Client.RemoteEndPoint as IPEndPoint)?.Address.MapToIPv4().ToString() ?? "unknown";
                if (client.Client.RemoteEndPoint is IPEndPoint endpoint &&
                    endpoint.Address.IsIPv4MappedToIPv6)
                {
                    ip = endpoint.Address.MapToIPv4().ToString();
                }

                if (_config.Server.MaxSessionsPerIp > 0 &&
                    ServerStats.GetIpSessionCount(ip) >= _config.Server.MaxSessionsPerIp &&
                    !_whitelist.Contains(ip))
                {
                    Log.Warn($"Từ chối kết nối từ {ip}: vượt quá MaxSessionsPerIp={_config.Server.MaxSessionsPerIp}");
                    client.Close();
                    continue;
                }

                int id = Interlocked.Increment(ref _nextSessionId);
                var session = new Session(client, ip, id, _config);
                SessionManager.AddSession(session);
            }
            catch (Exception ex)
            {
                Log.Error("GameServer khởi tạo phiên", ex);
                try { client.Close(); } catch { }
            }
        }
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }
        IsRunning = false;
        try { _cts?.Cancel(); } catch { }
        try { _listener?.Stop(); } catch { }
        try { _acceptTask?.Wait(TimeSpan.FromSeconds(2)); } catch { }
        _listener = null;
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}
