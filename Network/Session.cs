// ============================================================================
// Tệp: Session.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý một kết nối TCP của người chơi: bắt tay trao đổi khóa, giải mã
//            và mã hóa gói tin XOR, đọc luồng lệnh, gom lô gói gửi, heartbeat và đóng kết nối.
// ============================================================================

using System.Collections.Concurrent;
using System.Numerics;
using System.Net.Sockets;
using System.Text;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed class Session : ISession
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly FastDataInputStream _input;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly BlockingCollection<Message> _sendQueue;
    private readonly byte[] _key = new byte[1];
    private byte _curRead;
    private byte _curWrite;
    private Task? _senderTask;
    private Task? _collectorTask;
    private Timer? _heartbeatTimer;
    private int _closed;
    private int _finalized;

    private volatile bool _isConnected;
    private volatile bool _isEnter;
    private bool _isClientInfoReady;
    private bool _matrixVerified;
    private long[][]? _matrixChallenge;
    private Security.EccChallenge? _eccAuth;
    private long _lastReceiveTime;
    private long _lastSendTime;

    public int Id { get; }
    public string Ip { get; }
    public Socket Socket => _client.Client;
    public bool IsConnected => _isConnected;
    public bool IsEnter => _isEnter;
    public User? User { get; set; }
    public Player? Player { get; set; }
    public IMessageHandler MessageHandler { get; private set; }
    public IService Service { get; private set; }

    // Gói tài nguyên luôn là x4; ZoomLevel phía client chỉ là mức zoom hiển thị.
    public byte ResourceZoomLevel => 4;

    public byte ZoomLevel { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int Device { get; private set; }
    public string? Version { get; private set; }
    public string? DeviceInfo { get; set; }
    public string? IpAddress => Ip;

    public long LastConfirm { get; set; } = JavaTime.CurrentTimeMillis();
    public long LastCreateSession { get; set; } = JavaTime.CurrentTimeMillis();
    public bool IsConfirm { get; set; }

    public Session(TcpClient client, string ip, int id, ServerConfig config)
    {
        _client = client;
        _client.NoDelay = true;
        _client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
        _client.ReceiveBufferSize = 65536;
        _client.SendBufferSize = 65536;
        _stream = client.GetStream();
        _input = new FastDataInputStream(_stream, leaveOpen: true);
        _sendQueue = new BlockingCollection<Message>(config.Server.SendQueueLimit);
        Id = id;
        Ip = ip;
        _lastReceiveTime = JavaTime.CurrentTimeMillis();
        _lastSendTime = _lastReceiveTime;

        ClientConfig = config;
        MessageHandler = new MessageHandler(this);
        MessageHandler.OnConnectOk();
        Service = new Service(this);

        _collectorTask = Task.Run(CollectLoopAsync);
        _heartbeatTimer = new Timer(_ => HeartbeatTick(), null,
            TimeSpan.FromSeconds(config.Server.HeartbeatIntervalSeconds),
            TimeSpan.FromSeconds(config.Server.HeartbeatIntervalSeconds));

        ServerStats.IncrementIp(Ip);
    }

    public ServerConfig ClientConfig { get; }

    public void SetHandler(IMessageHandler handler) => MessageHandler = handler;

    public void SetService(IService service) => Service = service;

    public void SendMessage(Message message)
    {
        if (message is null)
        {
            return;
        }
        byte[] payload;
        try
        {
            payload = message.GetData();
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        var queued = Message.FromOutboundPayload(message.Command, payload);
        _lastSendTime = JavaTime.CurrentTimeMillis();
        if (!_sendQueue.IsAddingCompleted)
        {
            try
            {
                if (_sendQueue.TryAdd(queued, 5000, _lifetime.Token))
                {
                    return;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }
        Log.Warn($"Hàng đợi gửi đầy hoặc phiên đã đóng, bỏ qua gói lệnh {message.Command}");
        queued.Dispose();
    }

    public void SendMessage(Message message, bool batch)
    {
        if (batch)
        {
            SendMessage(message);
        }
    }

    public void SetClientType(Message message)
    {
        if (_isClientInfoReady)
        {
            return;
        }

        var reader = message.Reader;
        byte requestedZoom = reader.ReadByte();
        Width = reader.ReadInt();
        Height = reader.ReadInt();
        Device = reader.ReadByte();
        Version = reader.ReadUTF() ?? string.Empty;

        if (requestedZoom < 1 || requestedZoom > 4 || reader.Available > 0)
        {
            Disconnect();
            return;
        }
        ZoomLevel = requestedZoom;

        bool isPc = Security.MatrixChallengeManager.IsPc(Device);
        string expected = isPc
            ? ClientConfig.Versions.ClientVersionPc
            : ClientConfig.Versions.ClientVersionMobile;

        if (!string.Equals(Version, expected, StringComparison.Ordinal))
        {
            if (Service is Service svc)
            {
                svc.DialogMessage(isPc
                    ? $"PC: Vui lòng tải phiên bản [{ClientConfig.Game.DisplayServerVersion}] tại {ClientConfig.Game.WebsiteUrl}"
                    : $"Mobile: Vui lòng tải phiên bản [{ClientConfig.Game.DisplayServerVersion}] tại {ClientConfig.Game.WebsiteUrl}");
            }
            return;
        }

        _isClientInfoReady = true;
        if (Service is Service service)
        {
            service.SetLinkListServer();
            service.SetResource();
            service.SendResVersion();
            service.SendValidDll();
        }

        SendMatrixChallenge();
    }

    public void SendMatrixChallenge()
    {
        if (!ClientConfig.Security.MatrixChallenge.Enabled)
        {
            _matrixVerified = true;
            SendEccChallenge();
            return;
        }

        _matrixVerified = false;
        _matrixChallenge = Security.MatrixChallengeManager.GenerateChallenge(Device, ClientConfig);
        using var ms = new Message(Command.MATRIX_CHALLENGE);
        var writer = ms.Writer;
        int size = ClientConfig.Security.MatrixChallenge.MatrixSize;
        writer.WriteInt(size);
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                writer.WriteInt((int)_matrixChallenge[i][j]);
            }
        }
        writer.Flush();
        SendMessage(ms);
    }

    public void HandleMatrixChallengeResponse(Message message)
    {
        if (_matrixVerified || _matrixChallenge is null)
        {
            return;
        }

        int size = ClientConfig.Security.MatrixChallenge.MatrixSize;
        var response = new long[size][];
        for (int i = 0; i < size; i++)
        {
            response[i] = new long[size];
            for (int j = 0; j < size; j++)
            {
                int highInt = message.Reader.ReadInt();
                int lowInt = message.Reader.ReadInt();
                long high = (uint)highInt;
                long low = (uint)lowInt;
                response[i][j] = (high << 32) | low;
            }
        }

        _matrixVerified = Security.MatrixChallengeManager.Verify(Device, _matrixChallenge, response, ClientConfig);
        if (_matrixVerified)
        {
            SendEccChallenge();
        }
        else
        {
            Log.Warn("Xác thực ma trận thất bại");
        }
    }

    public void SendEccChallenge()
    {
        _eccAuth = new Security.EccChallenge();
        using var ms = new Message(Command.SHOW_ADS);
        var writer = ms.Writer;
        _eccAuth.WriteChallenge(writer);
        writer.Flush();
        SendMessage(ms);
    }

    public bool IsMatrixVerified => _matrixVerified;

    public Security.MultiLayerVerificationResult? MultiLayerResult { get; set; }

    public void SendKey()
    {
        if (_isConnected)
        {
            return;
        }

        var config = ClientConfig;
        using var message = new Message(Command.GET_SESSION_ID);
        var writer = message.Writer;
        writer.WriteByte(_key.Length);
        writer.WriteByte(_key[0]);
        for (int i = 1; i < _key.Length; i++)
        {
            writer.WriteByte(_key[i] ^ _key[i - 1]);
        }
        string advertisedHost = config.Server.Host;
        if (string.IsNullOrWhiteSpace(advertisedHost) || advertisedHost == "0.0.0.0" || advertisedHost == "::")
        {
            string? clusterHost = config.Cluster.Servers
                .Select(s => s.Host)
                .FirstOrDefault(h => !string.IsNullOrWhiteSpace(h) && h != "0.0.0.0" && h != "::");
            advertisedHost = string.IsNullOrWhiteSpace(clusterHost) ? "127.0.0.1" : clusterHost;
        }
        writer.WriteUTF(advertisedHost);
        writer.WriteInt(config.Server.Port);
        writer.WriteBoolean(config.Server.Redirect);
        writer.WriteInt(config.Server.VoicePort);
        writer.Flush();
        DoSendMessage(message);

        _isConnected = true;
        _senderTask = Task.Run(SendLoopAsync);
        MessageHandler.SetService(Service);
    }

    public void SendPing()
    {
        using var message = new Message(Command.PING);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SetDeviceInfo(Message message)
    {
        try
        {
            DeviceInfo = message.Reader.ReadUTF();
        }
        catch (Exception)
        {
            // Bỏ qua gói tin thiếu dữ liệu
        }
    }

    public void GenerateKey(int size)
    {
        for (int i = 0; i < size; i++)
        {
            _key[i] = (byte)Random.Shared.Next(-128, 127);
        }
    }

    public void Enter()
    {
        if (_isEnter || Player is null || User is null)
        {
            return;
        }
        if (Player.Session is null)
        {
            Player.AttachSession(this);
        }
        if (Service is Service service)
        {
            service.SetChar(Player);
        }
        MessageHandler.SetChar(Player);
        _isEnter = true;
        Player.Enter();
    }

    public void SetEntered(bool value) => _isEnter = value;

    private void ShutdownTransport()
    {
        _isConnected = false;
        _isEnter = false;
        try { _lifetime.Cancel(); } catch (ObjectDisposedException) { }
        try { _heartbeatTimer?.Dispose(); } catch (Exception ex) { Log.Error("Session.ShutdownTimer", ex); }
        try { _sendQueue.CompleteAdding(); } catch (ObjectDisposedException) { }
        try { _client.Close(); } catch (Exception ex) { Log.Error("Session.ShutdownClient", ex); }
        try { _input.Dispose(); } catch { }
        try { _stream.Dispose(); } catch { }
    }

    private void FinalizeSession()
    {
        if (Interlocked.Exchange(ref _finalized, 1) == 1)
        {
            return;
        }
        try
        {
            ServerStats.DecrementIp(Ip);
            SessionManager.RemoveSession(this);
            if (User is not null)
            {
                SessionManager.AddUserLogin(User.Username);
            }
            if (Player is not null)
            {
                try { Player.Logout(); } catch { }
            }
            try { MessageHandler.OnDisconnected(); } catch { }
        }
        catch (Exception ex)
        {
            Log.Error("Session.Finalize", ex);
        }
    }

    public async Task DisconnectAsync()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 0)
        {
            ShutdownTransport();
        }
        if (_senderTask is not null)
        {
            try { await _senderTask.WaitAsync(TimeSpan.FromSeconds(2)); } catch { }
        }
        if (_collectorTask is not null)
        {
            try { await _collectorTask.WaitAsync(TimeSpan.FromSeconds(2)); } catch { }
        }
        FinalizeSession();
    }

    public void Disconnect()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
        {
            FinalizeSession();
            return;
        }
        ShutdownTransport();
        FinalizeSession();
    }

    public void Close() => _ = DisconnectAsync();

    private async Task CollectLoopAsync()
    {
        try
        {
            while (!_lifetime.IsCancellationRequested)
            {
                Message? message = ReadMessage();
                if (message is null)
                {
                    break;
                }
                if (message.Command == Command.GET_SESSION_ID && !_isConnected)
                {
                    GenerateKey(1);
                    SendKey();
                    message.Dispose();
                    continue;
                }

                try
                {
                    MessageHandler.OnMessage(message);
                }
                finally
                {
                    message.Dispose();
                }
            }
        }
        catch (Exception)
        {
            // Kết nối bị ngắt hoặc dữ liệu không hợp lệ
        }
        finally
        {
            Disconnect();
        }
    }

    private Message? ReadMessage()
    {
        int commandByte = _stream.ReadByte();
        if (commandByte < 0)
        {
            return null;
        }

        byte command = (byte)commandByte;
        if (_isConnected)
        {
            command = ReadKey(command);
        }

        var header = new byte[3];
        int headerRead = ReadFullyOrNull(header, 0, 3);
        if (headerRead == 0)
        {
            return null;
        }
        if (headerRead < 3)
        {
            return null;
        }

        int size;
        if (_isConnected)
        {
            byte b1 = ReadKey(header[0]);
            byte b2 = ReadKey(header[1]);
            byte b3 = ReadKey(header[2]);
            size = ((b1 & 0xFF) << 16) | ((b2 & 0xFF) << 8) | (b3 & 0xFF);
        }
        else
        {
            size = ((header[0] & 0xFF) << 16) | ((header[1] & 0xFF) << 8) | (header[2] & 0xFF);
        }

        if (size < 0 || size > 64 * 1024 * 1024)
        {
            return null;
        }

        _lastReceiveTime = JavaTime.CurrentTimeMillis();
        var data = new byte[size];
        if (size > 0)
        {
            int read = ReadFullyOrNull(data, 0, size);
            if (read < size)
            {
                return null;
            }
            if (_isConnected)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = ReadKey(data[i]);
                }
            }

            try
            {
                data = Convert.FromBase64String(Encoding.ASCII.GetString(data));
            }
            catch (FormatException)
            {
                // Dữ liệu không mã hóa Base64: giữ nguyên
            }
        }

        return new Message(command, data);
    }

    private int ReadFullyOrNull(byte[] buffer, int offset, int length)
    {
        int total = 0;
        while (total < length)
        {
            int read = _stream.Read(buffer, offset + total, length - total);
            if (read <= 0)
            {
                return total;
            }
            total += read;
        }
        return total;
    }

    private async Task SendLoopAsync()
    {
        try
        {
            var window = TimeSpan.FromMilliseconds(ClientConfig.Server.SendBatchWindowMs);
            int maxBatch = ClientConfig.Server.SendBatchMaxMessages;
            foreach (var first in _sendQueue.GetConsumingEnumerable(_lifetime.Token))
            {
                if (!_isConnected)
                {
                    first.Dispose();
                    continue;
                }

                var batch = new List<Message> { first };
                var start = Environment.TickCount64;
                while (Environment.TickCount64 - start < window.TotalMilliseconds && batch.Count < maxBatch)
                {
                    if (!_sendQueue.TryTake(out var next, 0))
                    {
                        break;
                    }
                    if (next.Command == Command.SUB_COMMAND)
                    {
                        DoSendMessage(next);
                        next.Dispose();
                    }
                    else
                    {
                        batch.Add(next);
                    }
                }

                if (batch.Count == 1)
                {
                    DoSendMessage(batch[0]);
                }
                else
                {
                    DoSendBatchMessage(batch);
                }
                foreach (var msg in batch)
                {
                    msg.Dispose();
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("Session.SendLoop", ex);
            Disconnect();
        }
    }

    private void DoSendBatchMessage(List<Message> messages)
    {
        using var batchMessage = new Message(Command.BATCH_MESSAGE);
        var writer = batchMessage.Writer;
        writer.WriteShort(messages.Count);
        foreach (var message in messages)
        {
            writer.WriteByte(message.Command);
            var data = message.GetData();
            writer.WriteInt(data.Length);
            if (data.Length > 0)
            {
                writer.Write(data, 0, data.Length);
            }
        }
        writer.Flush();
        DoSendMessage(batchMessage);
    }

    private void DoSendMessage(Message message)
    {
        var data = message.GetData();
        // Unity6 client bỏ qua giải mã Base64 cho GET_IMAGE_SOURCE, giống Session.java.
        bool skipBase64 = message.Command == Command.GET_IMAGE_SOURCE;
        if (data.Length > 0 && !skipBase64)
        {
            data = Encoding.ASCII.GetBytes(Convert.ToBase64String(data));
        }

        byte command = message.Command;
        byte commandOut = _isConnected ? WriteKey(command) : command;
        _stream.WriteByte(commandOut);

        int size = data.Length;
        if (_isConnected)
        {
            if (IsSpecialMessage(message.Command))
            {
                const int numBits = 28;
                for (int i = 0; i < numBits; i += 8)
                {
                    int bitsToSend = Math.Min(8, numBits - i);
                    byte value = (byte)(((size >> i) & ((1 << bitsToSend) - 1)) - 128);
                    _stream.WriteByte(WriteKey(value));
                }
            }
            else
            {
                byte b1 = (byte)((size >> 16) & 0xFF);
                byte b2 = (byte)((size >> 8) & 0xFF);
                byte b3 = (byte)(size & 0xFF);
                _stream.WriteByte(WriteKey(b1));
                _stream.WriteByte(WriteKey(b2));
                _stream.WriteByte(WriteKey(b3));
            }
        }
        else
        {
            _stream.WriteByte((byte)((size >> 16) & 0xFF));
            _stream.WriteByte((byte)((size >> 8) & 0xFF));
            _stream.WriteByte((byte)(size & 0xFF));
        }

        if (data.Length > 0)
        {
            if (_isConnected)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = WriteKey(data[i]);
                }
            }
            _stream.Write(data, 0, data.Length);
        }
        _stream.Flush();
    }

    private static bool IsSpecialMessage(byte command)
    {
        return command == Command.BACKGROUND_TEMPLATE
            || command == Command.GET_EFFDATA
            || command == Command.REQUEST_NPCTEMPLATE
            || command == Command.REQUEST_ICON
            || command == Command.UPDATE_DATA
            || command == Command.GET_IMG_BY_NAME
            || command == Command.MATRIX_CHALLENGE
            || command == Command.GET_IMAGE_SOURCE
            || command == 59
            || command == 60;
    }

    private byte ReadKey(byte value)
    {
        byte index = _curRead;
        _curRead = (byte)(index + 1);
        byte result = (byte)(_key[index] ^ value);
        if (_curRead >= _key.Length)
        {
            _curRead = (byte)(_curRead % _key.Length);
        }
        return result;
    }

    private byte WriteKey(byte value)
    {
        byte index = _curWrite;
        _curWrite = (byte)(index + 1);
        byte result = (byte)(_key[index] ^ value);
        if (_curWrite >= _key.Length)
        {
            _curWrite = (byte)(_curWrite % _key.Length);
        }
        return result;
    }

    private void HeartbeatTick()
    {
        if (Volatile.Read(ref _closed) == 1)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        if (now - _lastReceiveTime > ClientConfig.Server.TimeoutMs)
        {
            Disconnect();
            return;
        }
        if (now - _lastSendTime > ClientConfig.Server.PingIntervalMs)
        {
            SendPing();
        }
    }

    public void Login(Message message)
    {
        if (!_isClientInfoReady)
        {
            Disconnect();
            return;
        }
        if (!_matrixVerified && ClientConfig.Security.MatrixChallenge.Enabled)
        {
            if (Service is Service failedService)
            {
                failedService.DialogMessage("Xác thực thất bại");
            }
            return;
        }
        string username = message.Reader.ReadUTF() ?? string.Empty;
        long now = JavaTime.CurrentTimeMillis();
        long lastLogin = SessionManager.GetTimeUserLogin(username);
        long delay = 15000L;
        long remain = lastLogin + delay - now;
        if (remain > 0)
        {
            if (Service is Service waitService)
            {
                waitService.DialogMessage($"Vui lòng thử lại sau {Math.Max(1, (int)Math.Ceiling(remain / 1000.0))} giây");
            }
            return;
        }
        string version = message.Reader.ReadUTF() ?? string.Empty;
        string password = message.Reader.ReadUTF() ?? string.Empty;
        if (username.StartsWith("@guest.ingame_", StringComparison.Ordinal))
        {
            password = "a";
        }
        Version = version;

        var user = new User(username, password, this);
        int status = user.Login();
        var service = Service as Service;
        switch (status)
        {
            case 0:
                service?.DialogMessage("Tài khoản hoặc mật khẩu không chính xác!");
                return;
            case 2:
                service?.DialogMessage("Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên để biết thêm chi tiết.");
                return;
            case 3:
                Disconnect();
                return;
            case 5:
                service?.DialogMessage("Máy chủ đang tiến hành bảo trì, vui lòng quay lại sau.");
                return;
            case 6:
                service?.DialogMessage("Tài khoản không được chứa ký tự đặc biệt");
                return;
            case 7:
                service?.DialogMessage("Máy chủ chưa mở, vui lòng quay lại sau.");
                return;
            case 8:
                service?.DialogMessage("Máy chủ đang bảo trì, chỉ quản trị viên được phép truy cập.");
                return;
            case 4:
                if (user.LockTime is not null)
                {
                    long timeRemaining = (long)(user.LockTime.Value - DateTime.Now).TotalMilliseconds;
                    if (timeRemaining > 0)
                    {
                        service?.DialogMessage($"Tài khoản của bạn đã bị khóa trong {Utils.Utils.TimeAgo((int)(timeRemaining / 1000))}. Vui lòng liên hệ Admin để biết thêm chi tiết.");
                        return;
                    }
                }
                break;
        }

        User = user;
        SessionManager.AddUserLogin(username);
        service?.SendSmallVersion();
        service?.SendBGSmallVersion();
        service?.SendVersion();
    }

    public void CreateChar(Message message)
    {
        if (User is null)
        {
            return;
        }
        try
        {
            string name = message.Reader.ReadUTF() ?? string.Empty;
            byte gender = message.Reader.ReadByte();
            short hair = message.Reader.ReadByte();
            byte status = User.CreateChar(name, gender, hair);
            var service = Service as Service;
            switch (status)
            {
                case 0:
                    if (LoadChar())
                    {
                        Enter();
                    }
                    break;
                case 1:
                    service?.DialogMessage("Tên nhân vật từ 6 đến 15 ký tự.");
                    break;
                case 2:
                    service?.DialogMessage("Tên nhân vật không được có ký tự đặc biệt.");
                    break;
                case 3:
                    service?.DialogMessage("Có lỗi xảy ra.");
                    break;
                case 4:
                    service?.DialogMessage("Tên nhân vật đã tồn tại.");
                    break;
                case 5:
                    service?.DialogMessage("Tên nhân vật không được chứa các từ này.");
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error("Session.CreateChar", ex);
        }
    }

    public void FinishUpdate(Message message)
    {
        if (User is null)
        {
            return;
        }
        int? selectedPlayerId = null;
        bool eccPresent = false;
        if (_eccAuth is not null && message.Reader.Available > 16)
        {
            long savedPosition = message.Reader.SavePosition();
            try
            {
                var pointR = new Security.EccChallenge.Point(
                    ReadBigInt(message.Reader), ReadBigInt(message.Reader), false);
                var pointS = new Security.EccChallenge.Point(
                    ReadBigInt(message.Reader), ReadBigInt(message.Reader), false);
                bool eccOk = _eccAuth.Verify(pointR, pointS);
                Log.Info($"Session {Id} ECC verify: {(eccOk ? "OK" : "FAIL")}");
                eccPresent = true;
                if (message.Reader.Available == sizeof(int))
                {
                    selectedPlayerId = message.Reader.ReadInt();
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"Session {Id} ECC parse: {ex.Message}");
            }
            finally
            {
                message.Reader.RestorePosition(savedPosition);
            }
        }
        if (selectedPlayerId != null)
        {
            if (!LoadChar(selectedPlayerId.Value))
            {
                (Service as Service)?.DialogMessage("Nhân vật không tồn tại.");
                return;
            }
            if (Player is not null)
            {
                Enter();
            }
            return;
        }
        if (eccPresent)
        {
            var eccRepository = new Repositories.PlayerRepository();
            var eccCharacters = eccRepository.FindAllByUserId(User.Id);
            if (eccCharacters.Count > 0)
            {
                (Service as Service)?.SendCharList(eccCharacters);
            }
            else if (Service is Service createSvc)
            {
                createSvc.CreateChar();
            }
            return;
        }
        int available = message.Reader.Available;
        if (available == sizeof(int))
        {
            int playerId = message.Reader.ReadInt();
            if (!LoadChar(playerId))
            {
                (Service as Service)?.DialogMessage("Nhân vật không tồn tại.");
                return;
            }
            if (Player is not null)
            {
                Enter();
            }
            return;
        }
        if (available == 0)
        {
            var repository = new Repositories.PlayerRepository();
            var characters = repository.FindAllByUserId(User.Id);
            if (characters.Count > 0)
            {
                (Service as Service)?.SendCharList(characters);
            }
            else if (Service is Service createService)
            {
                createService.CreateChar();
            }
            return;
        }
        if (LoadChar())
        {
            if (Player is not null)
            {
                Enter();
            }
            else if (Service is Service service)
            {
                service.CreateChar();
            }
        }
    }

    private static BigInteger ReadBigInt(FastDataInputStream reader)
    {
        int length = reader.ReadInt();
        if (length <= 0)
        {
            return BigInteger.Zero;
        }
        byte[] bytes = new byte[length];
        reader.ReadFully(bytes);
        return new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
    }

    public bool LoadChar()
    {
        if (User is null)
        {
            return false;
        }
        var repository = new Repositories.PlayerRepository();
        var data = repository.FindByUserId(User.Id);
        return ApplyPlayerData(data);
    }

    public bool LoadChar(int playerId)
    {
        if (User is null)
        {
            return false;
        }
        var repository = new Repositories.PlayerRepository();
        var data = repository.FindById(playerId);
        if (data is null || data.UserId != User.Id)
        {
            return false;
        }
        return ApplyPlayerData(data);
    }

    private bool ApplyPlayerData(Models.PlayerData? data)
    {
        if (data is null)
        {
            Player = null;
            return true;
        }
        var player = Game.Players.Player.FromData(data);
        player.AttachSession(this);
        Player = player;
        return true;
    }

    public void UpdateUser(Message message)
    {
        try
        {
            string usernameInput = message.Reader.ReadUTF() ?? string.Empty;
            string password = message.Reader.ReadUTF() ?? string.Empty;
            string usernameAo = message.Reader.ReadUTF() ?? string.Empty;
            string username = usernameInput.ToLowerInvariant();
            var repository = new Repositories.UserRepository();
            var service = Service as Service;
            if (repository.FindByUsername(username) is null)
            {
                repository.UpdateUser(usernameAo, "a", username, password);
                service?.DialogMessage("Chúc mừng bạn đã kích hoạt tài khoản ảo thành công\nUsername: " + usernameInput + "\nPassword: " + password + "\nChúc bạn chơi game vui vẻ");
            }
            else
            {
                service?.DialogMessage("Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác.");
            }
        }
        catch (Exception ex)
        {
            Log.Error("Session.UpdateUser", ex);
            (Service as Service)?.DialogMessage("Có lỗi xảy ra khi kích hoạt tài khoản. Vui lòng thử lại.");
        }
    }

    public void GetImageSource(Message message)
    {
        try
        {
            byte action = message.Reader.ReadByte();
            if (action == 1 && Service is Service service)
            {
                service.SendImageSourceData();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Session.GetImageSource", ex);
        }
    }

    public void GuestLogin()
    {
        if (User is not null)
        {
            (Service as Service)?.DialogMessage(ClientConfig.Game.Features.GuestLoginMessage);
            return;
        }
        try
        {
            string usernameSet = "@guest.ingame_" + JavaTime.CurrentTimeMillis();
            var repository = new Repositories.UserRepository();
            repository.Register(usernameSet, "a");
            (Service as Service)?.PlayGuest(usernameSet);
        }
        catch (Exception ex)
        {
            Log.Error("Session.GuestLogin", ex);
            (Service as Service)?.DialogMessage("Có lỗi xảy ra khi tạo tài khoản. Vui lòng thử lại.");
        }
    }

    public override string ToString() => $"Client {Id}";
}



