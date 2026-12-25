// ============================================================================
// Tệp: SessionManager.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý tập hợp phiên kết nối đang hoạt động, thời điểm đăng nhập của
//            tài khoản và các thao tác tìm kiếm, gửi tin toàn máy chủ, lưu dữ liệu.
// ============================================================================

using System.Collections.Concurrent;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public static class SessionManager
{
    private static readonly ConcurrentDictionary<int, Session> Sessions = new();
    private static readonly ConcurrentDictionary<string, long> UserLoginTimes = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object UserLoginLock = new();

    public static byte CountFireworks { get; set; }

    public static IReadOnlyCollection<Session> AllSessions => Sessions.Values.ToArray();

    public static void AddSession(Session session) => Sessions[session.Id] = session;

    public static void RemoveSession(Session session) => Sessions.TryRemove(session.Id, out _);

    public static void AddUserLogin(string username)
    {
        lock (UserLoginLock)
        {
            UserLoginTimes[username] = JavaTime.CurrentTimeMillis();
        }
    }

    public static long GetTimeUserLogin(string username)
    {
        lock (UserLoginLock)
        {
            return UserLoginTimes.TryGetValue(username, out var time) ? time : 0L;
        }
    }

    public static long GetOnlinePlayerCount() =>
        Sessions.Values.Count(IsValidSession);

    public static bool IsValidSession(Session session) =>
        session is { IsEnter: true, Player: not null } && session.IsConnected;

    public static List<User> FindUser(string username)
    {
        var result = new List<User>();
        foreach (var session in Sessions.Values)
        {
            if (session.User is not null && session.IsConnected &&
                string.Equals(session.User.Username, username, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(session.User);
            }
        }
        return result;
    }

    public static List<User> FindUserById(int id)
    {
        var result = new List<User>();
        foreach (var session in Sessions.Values)
        {
            if (session.User is not null && session.IsConnected && session.User.Id == id)
            {
                result.Add(session.User);
            }
        }
        return result;
    }

    public static List<Player> FindPlayer(string name)
    {
        var result = new List<Player>();
        foreach (var session in Sessions.Values)
        {
            if (session.IsConnected && session.Player is not null &&
                string.Equals(session.Player.Name, name, StringComparison.Ordinal))
            {
                result.Add(session.Player);
            }
        }
        return result;
    }

    public static Player? FindFirstPlayer(string name) => FindPlayer(name).FirstOrDefault();

    public static Player? FindChar(int id)
    {
        foreach (var session in Sessions.Values)
        {
            if (IsValidSession(session) && session.Player!.Id == id)
            {
                return session.Player;
            }
        }
        return null;
    }

    public static bool IsDeviceInvalid(string device)
    {
        int count = Sessions.Values.Count(s => s.IsConnected &&
            string.Equals(s.DeviceInfo, device, StringComparison.Ordinal));
        return count > DragonBallServer.Current.Config.Server.MaxSessionsPerIp;
    }

    public static void SendMessage(Message message)
    {
        foreach (var session in Sessions.Values)
        {
            if (IsValidSession(session))
            {
                session.SendMessage(message);
            }
        }
    }

    public static void ChatVip(string text)
    {
        foreach (var player in GetPlayers())
        {
            player.Service.ChatVip(text);
        }
    }

    public static List<Player> GetPlayers()
    {
        var players = new List<Player>();
        foreach (var session in Sessions.Values)
        {
            if (IsValidSession(session))
            {
                players.Add(session.Player!);
            }
        }
        return players;
    }

    public static void ServerMessage(string text)
    {
        foreach (var player in GetPlayers())
        {
            player.Service.SendThongBao(text);
        }
    }

    public static void AddNotificationAll(string text)
    {
        foreach (var player in GetPlayers())
        {
            player.Service.DialogMessage(text);
        }
    }

    public static void AddBigMessageAll(string text)
    {
        foreach (var player in GetPlayers())
        {
            player.Service.AddBigMessage(player.PetAvatar, text, 0, null, null);
        }
    }

    public static void SaveAll()
    {
        Log.Info("Đang lưu dữ liệu toàn bộ người chơi...");
        long now = JavaTime.CurrentTimeMillis();
        foreach (var player in GetPlayers())
        {
            if (now - player.LastSaveData >= 15 * 60 * 1000)
            {
                player.SaveData();
            }
        }
    }

    public static void SendConfirmToAll()
    {
        long now = JavaTime.CurrentTimeMillis();
        foreach (var session in Sessions.Values)
        {
            if (IsValidSession(session) && now - session.LastCreateSession >= 5 * 60 * 1000)
            {
                session.LastCreateSession = now;
                (session.Service as Service)?.SendConfirm();
            }
        }
    }

    public static void CloseAll()
    {
        foreach (var session in Sessions.Values)
        {
            if (IsValidSession(session))
            {
                session.Disconnect();
            }
        }
    }
}
