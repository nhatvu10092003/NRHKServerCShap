// ============================================================================
// Tệp: DragonBallServer.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điểm khởi động trung tâm của máy chủ: nạp cấu hình, kết nối cơ sở dữ
//            liệu, nạp dữ liệu game, cấu hình bảo mật ma trận, khởi động cổng TCP và
//            các tác vụ định kỳ lưu dữ liệu, gửi xác nhận phiên.
// ============================================================================

using NgocRongHoanKy.Database;
using NgocRongHoanKy.Game.Rankings;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Security;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Server;

public sealed class DragonBallServer
{
    private static readonly object InstanceLock = new();
    private static DragonBallServer? _current;
    private Timer? _autoSaveTimer;
    private Timer? _confirmTimer;
    private Timer? _fastTopTimer;
    private Timer? _slowTopTimer;
    private Timer? _whisRewardTimer;
    private Timer? _dhvtResetTimer;
    private string _lastTopQuarter = string.Empty;

    public static DragonBallServer Current
    {
        get
        {
            if (_current is not null)
            {
                return _current;
            }
            lock (InstanceLock)
            {
                return _current ??= new DragonBallServer();
            }
        }
    }

    public ServerConfig Config { get; private set; } = new();
    public ServerData? Data { get; private set; }
    public GameServer? GameServer { get; private set; }
    public bool IsRunning { get; private set; }
    public DateTime StartedAt { get; private set; }

    public void Start(string? configDirectory = null)
    {
        if (IsRunning)
        {
            return;
        }
        Config = ServerConfig.Load(configDirectory);
        Database.Database.Initialize(Config);
        try
        {
            var security = new SecurityRepository();
            var securityData = security.FindById(1);
            // Mô-đun ma trận phải khớp với hằng số trong client Unity (security.json).
            long modPc = Config.Security.MatrixChallenge.PcMod > 0
                ? Config.Security.MatrixChallenge.PcMod
                : securityData is not null && securityData.ModPc > 0 ? securityData.ModPc : MatrixChallengeManager.DefaultModPc;
            long modMobile = Config.Security.MatrixChallenge.MobileMod > 0
                ? Config.Security.MatrixChallenge.MobileMod
                : MatrixChallengeManager.DefaultModMobile;
            MatrixChallengeManager.Configure(modPc, modMobile);
            if (securityData is not null && !string.IsNullOrWhiteSpace(securityData.VersionPc))
            {
                Config.Versions.ClientVersionPc = securityData.VersionPc.Trim();
            }
            Log.Info($"Cấu hình ma trận: PC MOD={modPc}, Mobile MOD={modMobile}");
        }
        catch (Exception ex)
        {
            Log.Warn($"Không đọc được cấu hình bảo mật từ cơ sở dữ liệu: {ex.Message}");
            MatrixChallengeManager.Configure(Config.Security.MatrixChallenge.PcMod, Config.Security.MatrixChallenge.MobileMod);
        }

        try
        {
            new PlayerRepository().SetOfflineAll();
        }
        catch (Exception ex)
        {
            Log.Warn($"Không đặt lại trạng thái offline: {ex.Message}");
        }

        try
        {
            Data = ServerData.Load(Config);
        }
        catch (Exception ex)
        {
            Log.Error("Không thể nạp dữ liệu game từ cơ sở dữ liệu. Máy chủ sẽ chạy ở chế độ thiếu dữ liệu.", ex);
            Data = null;
        }
        try
        {
            NgocRongHoanKy.Game.Social.ClanService.EnsureLoaded();
        }
        catch (Exception ex)
        {
            Log.Warn($"Không nạp được dữ liệu bang hội: {ex.Message}");
        }
        GameServer = new GameServer(Config);
        GameServer.Start();
        if (Config.Security.MultiLayerCrypto.Enabled)
        {
            MultiLayerCryptoSystem.BeginInitialize();
        }
        TelegramNotifier.Start(Config);
        StartedAt = DateTime.Now;
        IsRunning = true;

        int saveDelay = (int)Math.Clamp(Config.Server.AutoSaveDelayMs, 30000L, int.MaxValue);
        _autoSaveTimer = new Timer(_ => SessionManager.SaveAll(), null, saveDelay, saveDelay);
        _confirmTimer = new Timer(_ => SessionManager.SendConfirmToAll(), null, 60000, 60000);
        BlackDragonBallExpansion.StartSchedule();
        NgocRongHoanKy.Game.Extras.BabidiService.StartSchedule();
        StartRankingSchedules();

        Log.Success($"{Config.Server.Name} đã khởi động (phiên bản {Config.Game.DisplayServerVersion}).");
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }
        IsRunning = false;
        _autoSaveTimer?.Dispose();
        _confirmTimer?.Dispose();
        _fastTopTimer?.Dispose();
        _slowTopTimer?.Dispose();
        _whisRewardTimer?.Dispose();
        _dhvtResetTimer?.Dispose();
        TelegramNotifier.Stop();
        BlackDragonBallExpansion.Stop();
        NgocRongHoanKy.Game.Extras.BabidiService.Stop();
        try
        {
            SessionManager.CloseAll();
        }
        catch (Exception ex)
        {
            Log.Error("DragonBallServer.Stop đóng phiên", ex);
        }
        try
        {
            SessionManager.SaveAll();
        }
        catch (Exception ex)
        {
            Log.Error("DragonBallServer.Stop lưu dữ liệu", ex);
        }
        try
        {
            NgocRongHoanKy.Game.Social.ClanService.SaveAll();
        }
        catch (Exception ex)
        {
            Log.Error("DragonBallServer.Stop lưu bang hội", ex);
        }
        GameServer?.Stop();
        GameServer?.Dispose();
        Log.Info("Máy chủ đã dừng.");
    }

    private void StartRankingSchedules()
    {
        TopService.Initialize();
        _lastTopQuarter = CurrentTopQuarter();
        _fastTopTimer = new Timer(_ => UpdateFastRankings(), null, 30000, 30000);
        _slowTopTimer = new Timer(_ => UpdateSlowRankings(), null, 60000, 60000);
        _whisRewardTimer = new Timer(_ => TopRewardService.RewardWhis(), null,
            TimeSpan.FromMilliseconds(DelayUntilNext(23, 59)), TimeSpan.FromDays(1));
        _dhvtResetTimer = new Timer(_ => Dhvt23Service.ResetDaily(), null,
            TimeSpan.FromMilliseconds(DelayUntilNext(0, 0)), TimeSpan.FromDays(1));
    }

    private static void UpdateFastRankings()
    {
        TopService.Update(TopType.Raiti);
        TopService.Update(TopType.UsingGoldbar);
    }

    private void UpdateSlowRankings()
    {
        string quarter = CurrentTopQuarter();
        if (quarter == _lastTopQuarter)
        {
            return;
        }
        _lastTopQuarter = quarter;
        TopService.UpdateAll();
    }

    private static string CurrentTopQuarter()
    {
        DateTime now = DateTime.Now;
        return $"{now:yyyyMMddHH}{(now.Minute / 15) * 15:00}";
    }

    private static int DelayUntilNext(int hour, int minute)
    {
        DateTime now = DateTime.Now;
        DateTime next = now.Date.AddHours(hour).AddMinutes(minute);
        if (next <= now)
        {
            next = next.AddDays(1);
        }
        return (int)Math.Clamp((next - now).TotalMilliseconds, 1000, int.MaxValue);
    }
}
