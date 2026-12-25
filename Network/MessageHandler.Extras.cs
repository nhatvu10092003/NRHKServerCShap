// ============================================================================
// Tệp: MessageHandler.Extras.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối các lệnh mở rộng (vòng quay may mắn, thẻ radar/sổ sưu tầm,
//            nội tại, đậu thần, kí gửi, nhập liệu máy khách, trạng thái và thông
//            tin đệ tử) tới các dịch vụ tương ứng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Minigames;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    /// <summary>
    /// Xử lý các lệnh mở rộng. Trả về true nếu lệnh thuộc phạm vi được xử lý.
    /// </summary>
    public bool HandleExtrasCommand(Message message, byte command)
    {
        if (message is null)
        {
            return false;
        }
        if (_session.User is null)
        {
            return false;
        }
        try
        {
            var player = _player ?? _session.Player;
            switch (command)
            {
                case Command.LUCKY_ROUND:
                    if (player is not null && player.Zone is not null)
                    {
                        LuckyRoundService.Handle(player, message);
                    }
                    return true;
                case Command.RADA_CARD:
                    if (player is not null)
                    {
                        CrackBallService.HandleCard(player, message);
                    }
                    return true;
                case Command.SPEACIAL_SKILL:
                    if (player is not null)
                    {
                        SpecialSkillService.Handle(player, message);
                    }
                    return true;
                case Command.REQUEST_PEAN:
                    if (player is not null && player.Zone is not null)
                    {
                        player.RequestPean();
                    }
                    return true;
                case Command.KIGUI:
                    if (player is not null && player.Zone is not null)
                    {
                        ConsignmentService.Instance.Handle(player, message);
                    }
                    return true;
                case Command.CLIENT_INPUT:
                    if (player is not null)
                    {
                        ClientInputService.Handle(player, message);
                    }
                    return true;
                case Command.PET_STATUS:
                    if (player is not null)
                    {
                        DiscipleService.HandlePetStatus(player, message);
                    }
                    return true;
                case Command.DISCIPLE_INFO:
                    if (player is not null)
                    {
                        DiscipleService.HandleDiscipleInfo(player, message);
                    }
                    return true;
                default:
                    return false;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"MessageHandler.HandleExtrasCommand cmd={command}", ex);
            return IsExtrasCommand(command);
        }
    }

    private static bool IsExtrasCommand(byte command)
    {
        switch (command)
        {
            case Command.LUCKY_ROUND:
            case Command.RADA_CARD:
            case Command.SPEACIAL_SKILL:
            case Command.REQUEST_PEAN:
            case Command.KIGUI:
            case Command.CLIENT_INPUT:
            case Command.PET_STATUS:
            case Command.DISCIPLE_INFO:
                return true;
            default:
                return false;
        }
    }
}
