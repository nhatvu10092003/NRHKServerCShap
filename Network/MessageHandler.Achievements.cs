// ============================================================================
// Tệp: MessageHandler.Achievements.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối các lệnh mạng thành tựu và sổ sưu tầm thẻ (ACHIEVEMENT,
//            UPDATE_ACHIEVEMENT, RADA_CARD) tới AchievementService/CollectionService.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Achievements;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    /// <summary>
    /// Xử lý các lệnh thành tựu và sổ sưu tầm thẻ. Trả về false nếu lệnh không thuộc
    /// phạm vi xử lý để vòng điều phối chung tiếp tục với các nhánh khác.
    /// </summary>
    public bool HandleAchievementsCommand(Message message, byte command)
    {
        if (!IsAchievementsCommand(command))
        {
            return false;
        }
        if (message is null)
        {
            return true;
        }
        Player? player = _player ?? _session.Player;
        if (_session.User is null || player is null)
        {
            return true;
        }
        try
        {
            switch (command)
            {
                case Command.ACHIEVEMENT:
                    if (player.Zone is not null)
                    {
                        AchievementService.HandleClientRequest(player, message);
                    }
                    break;
                case Command.UPDATE_ACHIEVEMENT:
                    if (message.Reader.Available > 0)
                    {
                        if (player.Zone is not null)
                        {
                            AchievementService.HandleClientRequest(player, message);
                        }
                    }
                    else
                    {
                        AchievementService.SendAchievements(player);
                    }
                    break;
                case Command.RADA_CARD:
                    CollectionService.HandleClientAction(player, message);
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"MessageHandler.HandleAchievementsCommand command={command}", ex);
        }
        return true;
    }

    private static bool IsAchievementsCommand(byte command)
    {
        return command == Command.ACHIEVEMENT
            || command == Command.UPDATE_ACHIEVEMENT
            || command == Command.RADA_CARD;
    }
}
