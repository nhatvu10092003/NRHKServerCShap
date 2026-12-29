// ============================================================================
// Tệp: CuuSatService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý cừu sát (truy đuổi một người chơi): thiết lập mục tiêu, phát
//            gói tin tập trung cho người truy đuổi và hủy cừu sát.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Combat;

public static class CuuSatService
{
    public static void Add(Player player, int targetId)
    {
        if (player is null || player.IsBot || targetId < 0 || targetId == player.Id)
        {
            return;
        }
        var zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        Player? target = zone.FindCharById(targetId);
        if (target is null)
        {
            return;
        }
        player.KillCharId = targetId;
        using (var focus = new Message(Command.ME_CUU_SAT))
        {
            focus.Writer.WriteInt(targetId);
            focus.Writer.Flush();
            player.Service.SendMessage(focus);
        }
        zone.BroadcastToZone(() =>
        {
            var msg = new Message(Command.ADD_CUU_SAT);
            msg.Writer.WriteInt(player.Id);
            msg.Writer.Flush();
            return msg;
        }, player);
    }

    public static void Clear(Player player, Message? message)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        var zone = player.Zone;
        player.KillCharId = -1;
        if (zone is null)
        {
            return;
        }
        zone.BroadcastToZone(() =>
        {
            var msg = new Message(Command.CLEAR_CUU_SAT);
            msg.Writer.WriteInt(player.Id);
            msg.Writer.Flush();
            return msg;
        });
    }
}
