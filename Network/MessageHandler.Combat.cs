// ============================================================================
// Tệp: MessageHandler.Combat.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối các lệnh mạng thuộc chiến đấu và vật phẩm trên đất (chọn kỹ năng,
//            đánh quái/người chơi, kỹ năng không cần chọn mục tiêu, thách đấu, hồi sinh,
//            về nhà, nhặt vật phẩm, chuyển vật phẩm hành trang/trang bị/rương, bảng kỹ năng nhanh).
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    public bool HandleCombatCommand(Message message, byte command)
    {
        if (!IsCombatCommand(command))
        {
            return false;
        }
        if (message is null || _session.User is null)
        {
            return true;
        }
        Player? player = _player ?? _session.Player;
        if (player is null)
        {
            return true;
        }
        try
        {
            FastDataInputStream reader = message.Reader;
            switch (command)
            {
                case Command.PLAYER_ATTACK_NPC:
                    if (player.Zone is not null)
                    {
                        player.AttackNpc(message);
                    }
                    break;
                case Command.PLAYER_ATTACK_PLAYER:
                    if (player.Zone is not null)
                    {
                        player.AttackPlayer(message);
                    }
                    break;
                case Command.PLAYER_ATTACK_N_P:
                case Command.PLAYER_ATTACK_P_N:
                    if (player.Zone is not null)
                    {
                        player.AttackNpcAndPlayer(message);
                    }
                    break;
                case Command.ME_THROW:
                    if (player.Zone is not null && reader.Available >= 1)
                    {
                        player.ThrowBagItem(reader.ReadByte());
                    }
                    break;
                case Command.PLAYER_VS_PLAYER:
                    if (player.Zone is not null)
                    {
                        player.PlayerVsPlayer(message);
                    }
                    break;
                case Command.SKILL_SELECT:
                    player.SelectSkill(message);
                    break;
                case Command.SKILL_NOT_FOCUS:
                    if (player.Zone is not null)
                    {
                        player.SkillNotFocus(message);
                    }
                    break;
                case Command.ME_LIVE:
                    player.WakeUpFromDead();
                    break;
                case Command.ME_BACK:
                    player.ReturnTownFromDead();
                    break;
                case Command.ITEMMAP_MYPICK:
                    if (player.Zone is not null)
                    {
                        player.PickItem(message);
                    }
                    break;
                case Command.GET_ITEM:
                    player.GetItem(message);
                    break;
                case Command.CHANGE_ONSKILL:
                    player.ChangeOnSkill(message);
                    break;
                case Command.USE_SKILL_MY_BUFF:
                    // Máy chủ gốc không có xử lý riêng cho lệnh này ở máy khách gửi lên
                    break;
            }
            return true;
        }
        catch (EndOfStreamException)
        {
            return true;
        }
        catch (Exception ex)
        {
            Log.Error($"MessageHandler.HandleCombatCommand cmd={command}", ex);
            return true;
        }
    }

    private static bool IsCombatCommand(byte command)
    {
        switch (command)
        {
            case Command.PLAYER_ATTACK_NPC:
            case Command.PLAYER_ATTACK_PLAYER:
            case Command.PLAYER_ATTACK_N_P:
            case Command.PLAYER_ATTACK_P_N:
            case Command.PLAYER_VS_PLAYER:
            case Command.ME_THROW:
            case Command.SKILL_SELECT:
            case Command.SKILL_NOT_FOCUS:
            case Command.ME_LIVE:
            case Command.ME_BACK:
            case Command.ITEMMAP_MYPICK:
            case Command.GET_ITEM:
            case Command.CHANGE_ONSKILL:
            case Command.USE_SKILL_MY_BUFF:
                return true;
            default:
                return false;
        }
    }
}
