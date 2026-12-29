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
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Minigames;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Rankings;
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
                case Command.TOP:
                    if (player is not null)
                    {
                        TopService.HandleRequest(player, message);
                    }
                    return true;
                case Command.FUSION:
                    if (player is not null && message.Reader.Available >= 1)
                    {
                        player.ApplyFusionFromClient(message.Reader.ReadByte());
                    }
                    return true;
                case Command.THACHDAU:
                    if (player is not null && message.Reader.Available >= 4)
                    {
                        DuelService.ChallengeFromTop(player, message.Reader.ReadInt());
                    }
                    return true;
                case Command.QUAYSO:
                    if (player is not null)
                    {
                        QuaySoService.HandleRequest(player);
                    }
                    return true;
                case Command.SERVER_DATA:
                    if (player is not null)
                    {
                        RmsService.HandleServerData(player, message);
                    }
                    return true;
                case Command.GET_IMAGE_SOURCE2:
                    return true;
                case Command.CHECK_CONTROLLER:
                case Command.CHECK_MAP:
                    return true;
                case Command.MOB_CAPCHA:
                    return true;
                case Command.USER_INFO:
                    if (player is not null)
                    {
                        // Thông tin cá nhân do máy khách gửi lên chỉ được bỏ qua, không lưu hoặc ghi log.
                        using var reply = new Message(Command.USER_INFO);
                        reply.Writer.WriteByte(0);
                        reply.Writer.Flush();
                        _session.SendMessage(reply);
                    }
                    return true;
                case Command.LOCK_INVENTORY:
                    return true;
                case Command.SLOT_MACHINE:
                    if (player is not null)
                    {
                        SlotMachineService.Handle(player, message);
                    }
                    return true;
                case Command.ADD_CUU_SAT:
                    if (player is not null && message.Reader.Available >= 4)
                    {
                        CuuSatService.Add(player, message.Reader.ReadInt());
                    }
                    return true;
                case Command.CLEAR_CUU_SAT:
                    if (player is not null)
                    {
                        CuuSatService.Clear(player, message);
                    }
                    return true;
                case Command.PARTY_INVITE:
                case Command.PARTY_ACCEPT:
                case Command.PARTY_CANCEL:
                case Command.PARTY_OUT:
                case Command.PLEASE_INPUT_PARTY:
                case Command.ACCEPT_PLEASE_PARTY:
                case Command.CLAN_PARTY:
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
            case Command.TOP:
            case Command.FUSION:
            case Command.THACHDAU:
            case Command.QUAYSO:
            case Command.SERVER_DATA:
            case Command.GET_IMAGE_SOURCE2:
            case Command.CHECK_CONTROLLER:
            case Command.CHECK_MAP:
            case Command.MOB_CAPCHA:
            case Command.USER_INFO:
            case Command.LOCK_INVENTORY:
            case Command.SLOT_MACHINE:
            case Command.ADD_CUU_SAT:
            case Command.CLEAR_CUU_SAT:
            case Command.PARTY_INVITE:
            case Command.PARTY_ACCEPT:
            case Command.PARTY_CANCEL:
            case Command.PARTY_OUT:
            case Command.PLEASE_INPUT_PARTY:
            case Command.ACCEPT_PLEASE_PARTY:
            case Command.CLAN_PARTY:
                return true;
            default:
                return false;
        }
    }
}
