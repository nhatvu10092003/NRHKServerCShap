// ============================================================================
// Tệp: TelegramNotifier.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Gửi thông báo trạng thái máy chủ và số người chơi online tới Telegram
//            theo cấu hình trong Config/telegram.json, không lưu cứng thông tin xác thực.
// ============================================================================

using System.Net.Http;
using System.Text;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Server;

/// <summary>Gửi thông báo tới Telegram Bot API nếu cấu hình được bật.</summary>
public static class TelegramNotifier
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };
    private static readonly object Sync = new();
    private static Timer? _ccuTimer;

    public static void Start(ServerConfig config)
    {
        if (config is null)
        {
            return;
        }
        TelegramSection telegram = config.Telegram;
        if (!telegram.Enabled || !telegram.LogCcu || string.IsNullOrWhiteSpace(telegram.BotToken) || string.IsNullOrWhiteSpace(telegram.ChatId))
        {
            return;
        }
        lock (Sync)
        {
            _ccuTimer?.Dispose();
            _ccuTimer = new Timer(_ => _ = SendCcuAsync(config), null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
        }
    }

    public static void Stop()
    {
        lock (Sync)
        {
            _ccuTimer?.Dispose();
            _ccuTimer = null;
        }
    }

    public static async Task<bool> SendMessageAsync(ServerConfig config, string text)
    {
        TelegramSection telegram = config.Telegram;
        if (!telegram.Enabled || string.IsNullOrWhiteSpace(telegram.BotToken) || string.IsNullOrWhiteSpace(telegram.ChatId) || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        try
        {
            string url = $"https://api.telegram.org/bot{telegram.BotToken}/sendMessage";
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["chat_id"] = telegram.ChatId,
                ["text"] = text
            });
            using HttpResponseMessage response = await Http.PostAsync(url, content).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                Log.Warn($"TelegramNotifier: máy chủ Telegram trả mã {(int)response.StatusCode}");
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            Log.Warn($"TelegramNotifier: không gửi được thông báo ({ex.Message})");
            return false;
        }
    }

    public static async Task<bool> SendCcuAsync(ServerConfig config)
    {
        string time = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
        int sessions = SessionManager.AllSessions.Count;
        long players = SessionManager.GetOnlinePlayerCount();
        var builder = new StringBuilder();
        builder.Append(config.Server.Name).Append(" #").Append(config.Server.Id).Append(" - ").AppendLine(time);
        builder.Append("Tổng CCU: ").Append(sessions).Append(" phiên").AppendLine();
        builder.Append("- ").Append(players).Append(" người chơi online");
        return await SendMessageAsync(config, builder.ToString()).ConfigureAwait(false);
    }

    public static void SendCcuInBackground()
    {
        ServerConfig config = DragonBallServer.Current.Config;
        _ = Task.Run(() => SendCcuAsync(config));
    }
}
