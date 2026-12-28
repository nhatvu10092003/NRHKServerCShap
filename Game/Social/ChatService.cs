// ============================================================================
// Tệp: ChatService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý trò chuyện toàn máy chủ (thế giới) và trò chuyện riêng giữa
//            hai nhân vật theo đúng giao thức và điều kiện của máy chủ.
// ============================================================================

using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Social;

public static class ChatService
{
    private const long ChatGlobalCost = 200_000_000L;
    private const long ChatGlobalMinPower = 1_000_000_000L;
    private const long ChatGlobalCooldownMs = 60_000L;

    public static void ChatGlobal(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.Session?.User is null)
            {
                return;
            }
            if (player.Session.User.Activated == 0)
            {
                player.Service.SendThongBao("Bạn cần kích hoạt thành viên để sử dụng tính năng này");
                return;
            }
            if (player.Info.Power < ChatGlobalMinPower)
            {
                player.Service.SendThongBao("Bạn cần đạt 1 tỷ sức mạnh");
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            long elapsed = now - player.LastTimeChatGlobal;
            if (elapsed < ChatGlobalCooldownMs)
            {
                long remain = 60 - (elapsed / 1000);
                player.Service.SendThongBao($"Vu lòng thử lại sau {remain} giây");
                return;
            }
            player.LastTimeChatGlobal = now;
            string text = reader.ReadUTF() ?? string.Empty;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            if (text.Length > 100)
            {
                return;
            }
            text = text.Replace("\n", " ");
            if (player.Gold < ChatGlobalCost)
            {
                player.Service.SendThongBao("Bạn không đủ vàng để thực hiện");
                return;
            }
            player.SocialSubGold(ChatGlobalCost);
            BroadcastChat(player, text, 0);
        }
        catch (EndOfStreamException)
        {
            // Gói tin thiếu dữ liệu
        }
        catch (Exception ex)
        {
            Log.Error("ChatService.ChatGlobal", ex);
        }
    }

    public static void ChatPlayer(Player player, FastDataInputStream reader)
    {
        try
        {
            int id = reader.ReadInt();
            string text = reader.ReadUTF() ?? string.Empty;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            if (text.Length > 100)
            {
                return;
            }
            text = text.Replace("\n", " ");
            Player? target = SessionManager.FindChar(id);
            if (target is not null)
            {
                ChatPrivateTo(player, target, text);
            }
        }
        catch (EndOfStreamException)
        {
            // Gói tin thiếu dữ liệu
        }
        catch (Exception ex)
        {
            Log.Error("ChatService.ChatPlayer", ex);
        }
    }

    /// <summary>Trò chuyện riêng theo tên nhân vật (lệnh CHAT_PRIVATE).</summary>
    public static void ChatPrivate(Player player, FastDataInputStream reader)
    {
        try
        {
            string targetName = reader.ReadUTF() ?? string.Empty;
            string text = reader.ReadUTF() ?? string.Empty;
            if (string.IsNullOrEmpty(targetName) || string.IsNullOrEmpty(text))
            {
                return;
            }
            Player? target = SessionManager.FindFirstPlayer(targetName.Trim());
            if (target is null)
            {
                player.Service.SendThongBao("Người chơi này không online");
                return;
            }
            ChatPrivateTo(player, target, text);
        }
        catch (EndOfStreamException)
        {
            // Gói tin thiếu dữ liệu
        }
        catch (Exception ex)
        {
            Log.Error("ChatService.ChatPrivate", ex);
        }
    }

    public static void ChatPrivateTo(Player sender, Player target, string text)
    {
        try
        {
            if (sender.Session?.User is null)
            {
                return;
            }
            if (sender.Session.User.Activated == 0)
            {
                sender.Service.SendThongBao("Bạn cần kích hoạt thành viên để sử dụng tính năng này");
                return;
            }
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            if (text.Length > 100)
            {
                return;
            }
            text = text.Replace("\n", " ");
            SendToPlayer(target, Service.BuildChatTheGioiPacket(sender, text, 1));
            SendToPlayer(sender, Service.BuildChatTheGioiPacket(sender, text, 1));
        }
        catch (Exception ex)
        {
            Log.Error("ChatService.ChatPrivateTo", ex);
        }
    }

    private static void BroadcastChat(Player sender, string text, byte type)
    {
        foreach (var target in SessionManager.GetPlayers())
        {
            SendToPlayer(target, Service.BuildChatTheGioiPacket(sender, text, type));
        }
    }

    private static void SendToPlayer(Player target, Message message)
    {
        Session? session = target.Session;
        if (session is not null && session.IsConnected)
        {
            session.SendMessage(message);
        }
        else
        {
            message.Dispose();
        }
    }
}
