// ============================================================================
// Tệp: BaiSuService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý quan hệ bái sư giữa hai người chơi: lưu cặp sư đồ trong
//            bảng nr_baisu, gửi lời mời, xác nhận và hủy liên kết khi xóa bạn.
// ============================================================================

using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Social;

public static class BaiSuService
{
    private const short ConfirmNpcId = 5;

    /// <summary>Gửi lời mời bái sư từ người chơi tới người chơi khác trong cùng khu vực.</summary>
    public static void Action(Player player1, Player player2)
    {
        if (player1 is null || player2 is null || ReferenceEquals(player1, player2))
        {
            return;
        }
        bool isFriend1 = player1.Friends.Any(f => f.Id == player2.Id);
        bool isFriend2 = player2.Friends.Any(f => f.Id == player1.Id);
        if (!(isFriend1 && isFriend2))
        {
            player1.Service.SendThongBao("Hai người chưa kết bạn với nhau");
            return;
        }
        if (player1.BaiSuId != -1)
        {
            if (player1.BaiSuId == player2.Id)
            {
                player1.Service.SendThongBao("2 Bạn đã là sư đồ với nhau rồi");
            }
            else
            {
                player1.Service.SendThongBao("Bạn đã có sư - đệ rồi");
            }
            return;
        }
        if (player2.BaiSuId != -1)
        {
            return;
        }
        player1.Service.SendThongBao("Đã gửi lời mời rồi , hãy chờ đối phương đồng ý");
        player2.Menus.Clear();
        player2.Menus.Add(new MenuEntry(303, "Đồng ý", player1.Id));
        player2.Menus.Add(new MenuEntry(-1, "Từ chối", null));
        string text = $"{player1.Name} muốn bái bạn làm sư phụ\nbạn có đồng ý không ?\n" +
                      "Khi cả 2 là sư đồ với nhau và train với nhau sẽ được tăng TNSM";
        player2.Service.SendOpenUIConfirm(ConfirmNpcId, text, player2.GetPetAvatar(),
            player2.Menus.Select(m => m.Title).ToArray());
    }

    /// <summary>Chấp nhận lời mời bái sư và lưu quan hệ vào cơ sở dữ liệu.</summary>
    public static void Accept(Player acceptor, Player inviter)
    {
        if (acceptor is null || inviter is null || ReferenceEquals(acceptor, inviter))
        {
            return;
        }
        acceptor.BaiSuId = inviter.Id;
        inviter.BaiSuId = acceptor.Id;
        Insert(acceptor.Id, inviter.Id);
        acceptor.Service.DialogMessage($"Bạn và {inviter.Name} đã trở thành sư đồ với nhau");
        inviter.Service.DialogMessage($"Bạn và {acceptor.Name} đã trở thành sư đồ với nhau");
    }

    /// <summary>Đọc mã nhân vật sư đồ của người chơi từ bảng nr_baisu.</summary>
    public static int LoadPartnerId(int playerId)
    {
        try
        {
            var row = Database.Database.QueryFirst(
                "SELECT player1, player2 FROM nr_baisu WHERE player1 = @player_id OR player2 = @player_id LIMIT 1",
                Database.Database.Param("@player_id", playerId));
            if (row is null)
            {
                return -1;
            }
            int p1 = UserData.ToInt(row.GetValueOrDefault("player1"));
            int p2 = UserData.ToInt(row.GetValueOrDefault("player2"));
            return p1 == playerId ? p2 : p1;
        }
        catch (Exception ex)
        {
            Log.Error("BaiSuService.LoadPartnerId", ex);
            return -1;
        }
    }

    /// <summary>Hủy quan hệ bái sư khi một trong hai người xóa bạn.</summary>
    public static void UnlinkIfPartner(Player player, int friendId)
    {
        if (player.BaiSuId != friendId)
        {
            return;
        }
        Delete(friendId);
        Delete(player.Id);
        player.BaiSuId = -1;
        Player? partner = SessionManager.FindChar(friendId);
        if (partner is not null)
        {
            partner.BaiSuId = -1;
        }
    }

    private static void Insert(int player1Id, int player2Id)
    {
        try
        {
            Database.Database.Execute(
                "INSERT INTO nr_baisu (player1, player2) VALUES (@player1, @player2)",
                Database.Database.Param("@player1", player1Id),
                Database.Database.Param("@player2", player2Id));
        }
        catch (Exception ex)
        {
            Log.Error("BaiSuService.Insert", ex);
        }
    }

    private static void Delete(int playerId)
    {
        try
        {
            Database.Database.Execute(
                "DELETE FROM nr_baisu WHERE player1 = @player_id OR player2 = @player_id",
                Database.Database.Param("@player_id", playerId));
        }
        catch (Exception ex)
        {
            Log.Error("BaiSuService.Delete", ex);
        }
    }
}
