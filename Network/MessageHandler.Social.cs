// ============================================================================
// Tệp: MessageHandler.Social.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối các lệnh mạng thuộc hệ thống xã hội (trò chuyện, bạn bè,
//            kẻ thù, giao dịch, đổi cờ, bang hội) tới các dịch vụ tương ứng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    public bool HandleSocialCommand(Message message, byte command)
    {
        if (!IsSocialCommand(command))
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
                case Command.CHAT_THEGIOI_CLIENT:
                    ChatService.ChatGlobal(player, reader);
                    break;
                case Command.CHAT_PLAYER:
                    ChatService.ChatPlayer(player, reader);
                    break;
                case Command.CHAT_PRIVATE:
                    ChatService.ChatPrivate(player, reader);
                    break;
                case Command.CHANGE_FLAG:
                    FlagService.HandleChangeFlag(player, reader);
                    break;
                case Command.FRIEND:
                    FriendService.HandleFriend(player, reader);
                    break;
                case Command.FRIEND_INVITE:
                    FriendService.HandleFriendInvite(player, reader);
                    break;
                case Command.FRIEND_ADD:
                    FriendService.HandleFriendAdd(player, reader);
                    break;
                case Command.ENEMY_LIST:
                    FriendService.HandleEnemy(player, reader);
                    break;
                case Command.GIAO_DICH:
                    TradeService.Handle(player, reader);
                    break;
                case Command.TRADE_INVITE:
                    TradeService.HandleShortcut(player, reader, 0);
                    break;
                case Command.TRADE_INVITE_ACCEPT:
                    TradeService.HandleShortcut(player, reader, 1);
                    break;
                case Command.TRADE_INVITE_CANCEL:
                    TradeService.HandleShortcut(player, reader, 3);
                    break;
                case Command.TRADE_LOCK_ITEM:
                    TradeService.HandleShortcut(player, reader, 5);
                    break;
                case Command.TRADE_ACCEPT:
                    TradeService.HandleShortcut(player, reader, 7);
                    break;
                case Command.CLAN_IMAGE:
                    ClanService.HandleClanImage(player, reader);
                    break;
                case Command.CLAN_SEARCH:
                    ClanService.HandleSearchClan(player, reader);
                    break;
                case Command.CLAN_MEMBER:
                    ClanService.HandleViewClanMember(player, reader);
                    break;
                case Command.CLAN_CREATE_INFO:
                case Command.CREATE_CLAN:
                    ClanService.HandleCreateClan(player, reader);
                    break;
                case Command.CLAN_MESSAGE:
                    ClanService.HandleClanMessage(player, reader);
                    break;
                case Command.CLAN_INVITE:
                    ClanService.HandleClanInvite(player, reader);
                    break;
                case Command.CLAN_DONATE:
                    ClanService.HandleClanDonate(player, reader);
                    break;
                case Command.CLAN_REMOTE:
                    ClanService.HandleClanRemote(player, reader);
                    break;
                case Command.CLAN_JOIN:
                    ClanService.HandleJoinClan(player, reader);
                    break;
                case Command.CLAN_LEAVE:
                    ClanService.RequestLeaveClan(player);
                    break;
                case Command.CLAN_INFO:
                    ClanService.HandleClanInfo(player);
                    break;
                case Command.CLAN_UPDATE:
                case Command.SAVE_RMS:
                case Command.CLIENT_OK:
                    // Các lệnh chỉ gửi từ máy chủ hoặc đã tắt ở phía máy khách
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
            Log.Error("MessageHandler.HandleSocialCommand", ex);
            return true;
        }
    }

    private static bool IsSocialCommand(byte command)
    {
        switch (command)
        {
            case Command.CHAT_THEGIOI_CLIENT:
            case Command.CHAT_PLAYER:
            case Command.CHAT_PRIVATE:
            case Command.CHANGE_FLAG:
            case Command.FRIEND:
            case Command.FRIEND_INVITE:
            case Command.FRIEND_ADD:
            case Command.ENEMY_LIST:
            case Command.GIAO_DICH:
            case Command.TRADE_INVITE:
            case Command.TRADE_INVITE_ACCEPT:
            case Command.TRADE_INVITE_CANCEL:
            case Command.TRADE_LOCK_ITEM:
            case Command.TRADE_ACCEPT:
            case Command.CLAN_IMAGE:
            case Command.CLAN_SEARCH:
            case Command.CLAN_MEMBER:
            case Command.CLAN_CREATE_INFO:
            case Command.CLAN_MESSAGE:
            case Command.CLAN_INVITE:
            case Command.CLAN_DONATE:
            case Command.CLAN_REMOTE:
            case Command.CLAN_JOIN:
            case Command.CLAN_LEAVE:
            case Command.CREATE_CLAN:
            case Command.CLAN_UPDATE:
            case Command.CLAN_INFO:
            case Command.SAVE_RMS:
            case Command.CLIENT_OK:
                return true;
            default:
                return false;
        }
    }
}
