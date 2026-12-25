// ============================================================================
// Tệp: Service.Social.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xây dựng và gửi các gói tin nghiệp vụ xã hội: trò chuyện thế giới,
//            bạn bè, kẻ thù, giao dịch, đổi cờ, bang hội và hộp thoại xác nhận.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Network;

public sealed partial class Service
{
    public static Message BuildChatTheGioiPacket(Player sender, string text, byte type)
    {
        var message = new Message(Command.CHAT_THEGIOI_SERVER);
        var writer = message.Writer;
        writer.WriteUTF(sender.Name);
        writer.WriteUTF("|5|" + text);
        writer.WriteInt(sender.Id);
        writer.WriteShort(sender.Head);
        writer.WriteShort(sender.Body);
        writer.WriteShort(sender.Bag);
        writer.WriteShort(sender.Leg);
        writer.WriteByte(type);
        writer.Flush();
        return message;
    }

    public static Message BuildFlagChangedPacket(int playerId, byte flag)
    {
        var message = new Message(Command.CHANGE_FLAG);
        var writer = message.Writer;
        writer.WriteByte(1);
        writer.WriteInt(playerId);
        writer.WriteByte(flag);
        writer.Flush();
        return message;
    }

    public void SendGoldDelta(long delta)
    {
        using var message = new Message(Command.ME_UP_COIN_BAG);
        message.Writer.WriteLong(delta);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void UpdateBox(int index, int quantity)
    {
        using var message = new Message(Command.BOX);
        message.Writer.WriteByte(2);
        message.Writer.WriteByte(index);
        message.Writer.WriteInt(quantity);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendFriendList(List<Friend> friends)
    {
        using var message = new Message(Command.FRIEND);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteByte(friends.Count);
        foreach (var friend in friends)
        {
            Player? onlinePlayer = SessionManager.FindChar(friend.Id);
            bool isOnline = onlinePlayer is not null;
            if (onlinePlayer is not null)
            {
                friend.Head = onlinePlayer.Head;
                friend.Body = onlinePlayer.Body;
                friend.Bag = onlinePlayer.Bag;
                friend.Leg = onlinePlayer.Leg;
                friend.Power = onlinePlayer.Info.Power;
            }
            writer.WriteInt(friend.Id);
            writer.WriteShort(friend.Head);
            writer.WriteShort(friend.Body);
            writer.WriteShort(friend.Leg);
            writer.WriteByte(friend.Bag);
            writer.WriteUTF(friend.Name);
            writer.WriteBoolean(isOnline);
            writer.WriteUTF(Utils.Utils.FormatNumber(friend.Power));
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendFriendRemove(int id)
    {
        using var message = new Message(Command.FRIEND);
        message.Writer.WriteByte(2);
        message.Writer.WriteInt(id);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendEnemyList(List<Friend> enemies)
    {
        using var message = new Message(Command.ENEMY_LIST);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteByte(enemies.Count);
        foreach (var enemy in enemies)
        {
            Player? onlinePlayer = SessionManager.FindChar(enemy.Id);
            bool isOnline = onlinePlayer is not null;
            if (onlinePlayer is not null)
            {
                enemy.Head = onlinePlayer.Head;
                enemy.Body = onlinePlayer.Body;
                enemy.Bag = onlinePlayer.Bag;
                enemy.Leg = onlinePlayer.Leg;
                enemy.Power = onlinePlayer.Info.Power;
            }
            writer.WriteInt(enemy.Id);
            writer.WriteShort(enemy.Head);
            writer.WriteShort(enemy.Body);
            writer.WriteShort(enemy.Leg);
            writer.WriteShort(enemy.Bag);
            writer.WriteUTF(enemy.Name);
            writer.WriteUTF(Utils.Utils.FormatNumber(enemy.Power));
            writer.WriteBoolean(isOnline);
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendTradeInvite(Player from)
    {
        using var message = new Message(Command.GIAO_DICH);
        message.Writer.WriteByte(0);
        message.Writer.WriteInt(from.Id);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendTradeStart(Player other)
    {
        using var message = new Message(Command.GIAO_DICH);
        message.Writer.WriteByte(1);
        message.Writer.WriteInt(other.Id);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendTradeRejectItem(int index)
    {
        using var message = new Message(Command.GIAO_DICH);
        message.Writer.WriteByte(2);
        message.Writer.WriteByte(index);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendTradeLockInfo(TradeOfferSnapshot snapshot)
    {
        using var message = new Message(Command.GIAO_DICH);
        var writer = message.Writer;
        writer.WriteByte(6);
        writer.WriteInt((int)snapshot.Gold);
        writer.WriteByte(snapshot.Items.Count);
        foreach (var line in snapshot.Items)
        {
            writer.WriteShort(line.ItemId);
            writer.WriteInt(line.Quantity);
            writer.WriteByte(line.Options.Count);
            foreach (var option in line.Options)
            {
                writer.WriteShort(option.Id);
                writer.WriteInt(option.Param);
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendTradeClose()
    {
        using var message = new Message(Command.GIAO_DICH);
        message.Writer.WriteByte(7);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendChangeFlagList(List<ItemTemplate> flags)
    {
        using var message = new Message(Command.CHANGE_FLAG);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteByte(flags.Count);
        foreach (var template in flags)
        {
            writer.WriteShort(template.Id);
            writer.WriteByte(template.Options.Count);
            foreach (var option in template.Options)
            {
                writer.WriteShort(option.Id);
                writer.WriteInt(option.Param);
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendChangeFlagQuery(byte flagType, short iconId)
    {
        using var message = new Message(Command.CHANGE_FLAG);
        message.Writer.WriteByte(2);
        message.Writer.WriteByte(flagType);
        message.Writer.WriteShort(iconId);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendClanImage(ClanImageInfo image)
    {
        using var message = new Message(Command.CLAN_IMAGE);
        var writer = message.Writer;
        writer.WriteByte(image.Id);
        writer.WriteByte(image.ImageIds.Length);
        foreach (short imageId in image.ImageIds)
        {
            writer.WriteShort(imageId);
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendClanSearch(List<ClanInfo> clans)
    {
        using var message = new Message(Command.CLAN_SEARCH);
        var writer = message.Writer;
        writer.WriteByte(clans.Count);
        foreach (var clan in clans)
        {
            writer.WriteInt(clan.Id);
            writer.WriteUTF(clan.Name);
            writer.WriteUTF(clan.Slogan);
            writer.WriteByte(clan.ImgId);
            writer.WriteUTF(Utils.Utils.FormatNumber(clan.PowerPoint));
            writer.WriteUTF(clan.LeaderName);
            writer.WriteByte(clan.GetNumberMember());
            writer.WriteByte(clan.MaxMember);
            writer.WriteUTF(clan.GetStrCreateTime());
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendClanInfo(Player player)
    {
        ClanInfo? clan = player.ClanRef;
        using var message = new Message(Command.CLAN_INFO);
        var writer = message.Writer;
        writer.WriteInt(player.ClanId);
        if (player.ClanId != -1)
        {
            if (clan is null)
            {
                return;
            }
            List<ClanMemberInfo> members = clan.GetMembersSnapshot();
            ClanMemberInfo? self = members.FirstOrDefault(m => m.PlayerId == player.Id);
            writer.WriteUTF(clan.Name);
            writer.WriteUTF(clan.Slogan);
            writer.WriteByte(clan.ImgId);
            writer.WriteUTF(Utils.Utils.FormatNumber(clan.PowerPoint));
            writer.WriteUTF(clan.LeaderName);
            writer.WriteByte(clan.GetNumberMember());
            writer.WriteByte(clan.MaxMember);
            writer.WriteByte(self?.Role ?? 0);
            writer.WriteInt(clan.ClanPoint);
            writer.WriteByte(clan.Level);
            foreach (var member in members)
            {
                writer.WriteInt(member.PlayerId);
                writer.WriteShort(member.Head);
                writer.WriteShort(member.Leg);
                writer.WriteShort(member.Body);
                writer.WriteUTF(member.Name);
                writer.WriteByte(member.Role);
                writer.WriteUTF(Utils.Utils.FormatNumber(member.PowerPoint));
                writer.WriteInt(member.Donate);
                writer.WriteInt(member.ReceiveDonate);
                writer.WriteInt(member.ClanPoint);
                writer.WriteInt(member.CurrClanPoint);
                writer.WriteUTF(member.GetStrJoinTime());
            }
            List<ClanMessageInfo> messages = clan.GetMessagesSnapshot();
            writer.WriteByte(messages.Count);
            foreach (var clanMessage in messages)
            {
                WriteClanMessage(writer, clanMessage);
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    public static void WriteClanMessage(FastDataOutputStream writer, ClanMessageInfo message)
    {
        writer.WriteByte(message.Type);
        writer.WriteInt(message.Id);
        writer.WriteInt(message.PlayerId);
        writer.WriteUTF(message.PlayerName);
        writer.WriteByte(message.Role);
        writer.WriteInt(message.Time);
        if (message.Type == 0)
        {
            writer.WriteUTF(message.Chat);
            writer.WriteByte(message.Color);
        }
        else if (message.Type == 1)
        {
            writer.WriteByte(message.Receive);
            writer.WriteByte(message.MaxCap);
            writer.WriteBoolean(message.IsNewMessage);
        }
    }

    public void SendClanMessageTo(ClanMessageInfo message)
    {
        using var packet = new Message(Command.CLAN_MESSAGE);
        WriteClanMessage(packet.Writer, message);
        packet.Writer.Flush();
        SendMessage(packet);
    }

    public void SendClanMemberList(ClanInfo clan)
    {
        List<ClanMemberInfo> members = clan.GetMembersSnapshot();
        using var message = new Message(Command.CLAN_MEMBER);
        var writer = message.Writer;
        writer.WriteByte(members.Count);
        foreach (var member in members)
        {
            writer.WriteInt(member.PlayerId);
            writer.WriteShort(member.Head);
            writer.WriteShort(member.Leg);
            writer.WriteShort(member.Body);
            writer.WriteUTF(member.Name);
            writer.WriteByte(member.Role);
            writer.WriteUTF(Utils.Utils.FormatNumber(member.PowerPoint));
            writer.WriteInt(member.Donate);
            writer.WriteInt(member.ReceiveDonate);
            writer.WriteInt(member.ClanPoint);
            writer.WriteUTF(member.GetStrJoinTime());
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendClanUpdate(byte type, ClanMemberInfo? member, int deleteId)
    {
        using var message = new Message(Command.CLAN_UPDATE);
        var writer = message.Writer;
        writer.WriteByte(type);
        if (type == 0 || type == 2)
        {
            if (member is null)
            {
                return;
            }
            writer.WriteInt(member.PlayerId);
            writer.WriteShort(member.Head);
            writer.WriteShort(member.Leg);
            writer.WriteShort(member.Body);
            writer.WriteUTF(member.Name);
            writer.WriteByte(member.Role);
            writer.WriteUTF(Utils.Utils.FormatNumber(member.PowerPoint));
            writer.WriteInt(member.Donate);
            writer.WriteInt(member.ReceiveDonate);
            writer.WriteInt(member.ClanPoint);
            writer.WriteUTF(member.GetStrJoinTime());
        }
        else if (type == 1)
        {
            writer.WriteInt(deleteId);
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendCreateClanInfo(byte action, Player player)
    {
        using var message = new Message(Command.CLAN_CREATE_INFO);
        var writer = message.Writer;
        writer.WriteByte(action);
        if (action == 1 || action == 3)
        {
            List<ClanImageInfo> list = ServerData.Current?.ClanImages.Where(c => c.IsSale).ToList() ?? new List<ClanImageInfo>();
            writer.WriteByte(list.Count);
            foreach (var image in list)
            {
                writer.WriteByte(image.Id);
                writer.WriteUTF(image.Name);
                writer.WriteInt(image.Gold);
                writer.WriteInt(image.Gem);
            }
        }
        else if (action == 4)
        {
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            writer.WriteByte(clan.ImgId);
            writer.WriteUTF(clan.Slogan);
        }
        writer.Flush();
        SendMessage(message);
    }

    public void SendClanInvite(string inviteText, int clanId, int code)
    {
        using var message = new Message(Command.CLAN_INVITE);
        message.Writer.WriteUTF(inviteText);
        message.Writer.WriteInt(clanId);
        message.Writer.WriteInt(code);
        message.Writer.Flush();
        SendMessage(message);
    }

    public void SendOpenUIConfirm(short npcId, string say, short avatar, params string[] menus)
    {
        using var message = new Message(Command.OPEN_UI_CONFIRM);
        var writer = message.Writer;
        writer.WriteShort(npcId);
        writer.WriteUTF(say);
        writer.WriteByte(menus.Length);
        foreach (string label in menus)
        {
            writer.WriteUTF(label);
        }
        writer.WriteShort(avatar);
        writer.Flush();
        SendMessage(message);
    }

    public void SendUpdateBagOf(Player target)
    {
        using var message = new Message(Command.UPDATE_BAG);
        message.Writer.WriteInt(target.Id);
        message.Writer.WriteByte(target.Bag);
        message.Writer.Flush();
        SendMessage(message);
    }
}
