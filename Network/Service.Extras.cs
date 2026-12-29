// ============================================================================
// Tệp: Service.Extras.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xây dựng và gửi các gói tin cho vòng quay may mắn, sổ sưu tầm thẻ,
//            nội tại, ký gửi vật phẩm, hộp thoại nhập liệu và thông tin đệ tử.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Minigames;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Network;

public sealed partial class Service
{
    /// <summary>Gửi hộp thoại hội thoại NPC kèm ảnh đại diện.</summary>
    public void SendOpenUISay(short npcId, string say, short avatar)
    {
        using var message = new Message(Command.OPEN_UI_SAY);
        var writer = message.Writer;
        writer.WriteShort(npcId);
        writer.WriteUTF(say ?? string.Empty);
        writer.WriteShort(avatar);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi bộ đếm thời gian dạng thông báo (khuôn mẫu Service.messageTime).</summary>
    public void MessageTime(byte id, string text, short time)
    {
        using var message = new Message(Command.MESSAGE_TIME);
        var writer = message.Writer;
        writer.WriteByte(id);
        writer.WriteUTF(text ?? string.Empty);
        writer.WriteShort(time);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi hộp thoại nhập liệu gồm tiêu đề và danh sách ô nhập.</summary>
    public void SendOpenTextBox(string title, IReadOnlyList<InputField> fields)
    {
        using var message = new Message(Command.CLIENT_INPUT);
        var writer = message.Writer;
        writer.WriteUTF(title ?? string.Empty);
        writer.WriteByte(fields.Count);
        foreach (var field in fields)
        {
            writer.WriteUTF(field.Title ?? string.Empty);
            writer.WriteByte(field.Type);
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi lời nói của một đối tượng (đệ tử, ...) trong kênh bản đồ.</summary>
    public void SendChatById(int id, string text)
    {
        using var message = new Message(Command.CHAT_MAP);
        var writer = message.Writer;
        writer.WriteInt(id);
        writer.WriteUTF(text ?? string.Empty);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin vòng quay may mắn (ảnh các ô, loại giá, giá, vé).</summary>
    public void SendLuckyRoundShow(int[] images, byte typePrice, int price, short idTicket)
    {
        using var message = new Message(Command.LUCKY_ROUND);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteByte(images.Length);
        foreach (int image in images)
        {
            writer.WriteShort(image);
        }
        writer.WriteByte(typePrice);
        writer.WriteInt(price);
        writer.WriteShort(idTicket);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi kết quả vòng quay may mắn gồm số lượng phần thưởng và biểu tượng.</summary>
    public void SendLuckyRoundResult(byte quantity, IReadOnlyList<short> icons)
    {
        using var message = new Message(Command.LUCKY_ROUND);
        var writer = message.Writer;
        writer.WriteByte(1);
        writer.WriteByte(quantity);
        foreach (short icon in icons)
        {
            writer.WriteShort(icon);
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi toàn bộ sổ sưu tầm thẻ của nhân vật.</summary>
    public void SendCollectionBook(IReadOnlyList<CollectionBookCardView> cards)
    {
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteShort(cards.Count);
        foreach (var card in cards)
        {
            writer.WriteShort(card.Id);
            writer.WriteShort(card.Icon);
            writer.WriteByte(card.Rank);
            writer.WriteByte(card.Amount);
            writer.WriteByte(card.MaxAmount);
            writer.WriteByte(card.Type);
            if (card.Type == 0)
            {
                writer.WriteShort(card.TemplateId);
            }
            else
            {
                writer.WriteShort(card.Head);
                writer.WriteShort(card.Body);
                writer.WriteShort(card.Leg);
                writer.WriteShort(card.Bag);
            }
            writer.WriteUTF(card.Name ?? string.Empty);
            writer.WriteUTF(card.Info ?? string.Empty);
            writer.WriteByte(card.Level);
            writer.WriteBoolean(card.IsUse);
            writer.WriteByte(card.Options.Count);
            foreach (var option in card.Options)
            {
                var formatted = new ItemOption(option.Id, option.Param);
                int param = formatted.FormatParam();
                writer.WriteShort(formatted.Id);
                writer.WriteInt(param);
                writer.WriteByte(option.ActiveCard);
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi trạng thái bật/tắt sử dụng của một thẻ sưu tầm.</summary>
    public void SendUseCard(short id, bool isUse)
    {
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(1);
        writer.WriteShort(id);
        writer.WriteBoolean(isUse);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi cấp độ mới của một thẻ sưu tầm.</summary>
    public void SendCardLevel(short id, int level)
    {
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(2);
        writer.WriteShort(id);
        writer.WriteByte(level);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi tiến độ mảnh thẻ hiện tại của một thẻ sưu tầm.</summary>
    public void SendCardExp(short id, int amount, int maxAmount)
    {
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(3);
        writer.WriteShort(id);
        writer.WriteByte(amount);
        writer.WriteByte(maxAmount);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi hiệu ứng hào quang (aura) đang kích hoạt của nhân vật.</summary>
    public void SendIdAuraEff(int id, short effId)
    {
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(4);
        writer.WriteInt(id);
        writer.WriteShort(effId);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin nội tại hiện tại của nhân vật.</summary>
    public void SendSpecialSkillInfo(short icon, string info)
    {
        using var message = new Message(Command.SPEACIAL_SKILL);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteShort(icon);
        writer.WriteUTF(info ?? string.Empty);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi danh sách nội tại có thể mở theo hành tinh của nhân vật.</summary>
    public void SendSpecialSkillList(string menuName, IReadOnlyList<(short Icon, string Info)> skills)
    {
        using var message = new Message(Command.SPEACIAL_SKILL);
        var writer = message.Writer;
        writer.WriteByte(1);
        writer.WriteByte(1);
        writer.WriteUTF(menuName ?? string.Empty);
        writer.WriteByte(skills.Count);
        foreach (var skill in skills)
        {
            writer.WriteShort(skill.Icon);
            writer.WriteUTF(skill.Info ?? string.Empty);
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi giao diện sạp ký gửi vật phẩm gồm các tab và danh sách vật phẩm.</summary>
    public void SendConsignmentShop(IReadOnlyList<ConsignmentTabView> tabs)
    {
        using var message = new Message(Command.SHOP);
        var writer = message.Writer;
        writer.WriteByte(2);
        writer.WriteBoolean(false);
        writer.WriteByte(tabs.Count);
        foreach (var tab in tabs)
        {
            writer.WriteUTF(tab.Name ?? string.Empty);
            writer.WriteInt(tab.Items.Count);
            foreach (var item in tab.Items)
            {
                writer.WriteShort(item.TemplateId);
                writer.WriteInt(item.Id);
                writer.WriteInt(item.Price);
                writer.WriteInt(item.Quantity);
                writer.WriteByte(item.Status);
                writer.WriteBoolean(item.IsSeller);
                writer.WriteByte(item.Options.Count);
                foreach (var option in item.Options)
                {
                    writer.WriteShort(option.Id);
                    writer.WriteInt(option.Param);
                }
                writer.WriteBoolean(false);
                writer.WriteBoolean(false);
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin chi tiết đệ tử của nhân vật.</summary>
    public void SendPetInfo(DiscipleInfoView view)
    {
        using var message = new Message(Command.DISCIPLE_INFO);
        var writer = message.Writer;
        writer.WriteByte(2);
        writer.WriteShort(view.Head);
        writer.WriteByte(view.Items.Length);
        foreach (var item in view.Items)
        {
            if (item is null)
            {
                writer.WriteShort(-1);
                continue;
            }
            writer.WriteShort(item.Id);
            writer.WriteInt(item.Quantity);
            writer.WriteUTF(item.Info ?? string.Empty);
            writer.WriteUTF(item.Content ?? string.Empty);
            // Tương đương Item.getDisplayOptions của bản Java: vật phẩm không có
            // option nào thì gửi kèm option mặc định (73, 0).
            if (item.ItemOptions.Count == 0)
            {
                writer.WriteByte(1);
                writer.WriteShort(73);
                writer.WriteInt(0);
            }
            else
            {
                writer.WriteByte(item.ItemOptions.Count);
                foreach (var option in item.ItemOptions)
                {
                    var formatted = new ItemOption(option.Id, option.Param);
                    int param = formatted.FormatParam();
                    writer.WriteShort(formatted.Id);
                    writer.WriteInt(param);
                }
            }
        }
        writer.WriteLong(view.Hp);
        writer.WriteLong(view.HpFull);
        writer.WriteLong(view.Mp);
        writer.WriteLong(view.MpFull);
        writer.WriteLong(view.DamageFull);
        writer.WriteUTF("$" + (view.Name ?? string.Empty));
        writer.WriteUTF(view.StrLevel ?? string.Empty);
        writer.WriteLong(view.Power);
        writer.WriteLong(view.Potential);
        writer.WriteByte(view.DiscipleStatus);
        writer.WriteByte(view.PetBonus);
        writer.WriteShort(view.Stamina);
        writer.WriteShort(view.MaxStamina);
        writer.WriteByte(view.CriticalFull);
        writer.WriteShort(view.DefenseFull);
        writer.WriteByte(view.Skills.Count);
        foreach (var skill in view.Skills)
        {
            writer.WriteShort(skill.Id);
            if (skill.Id == -1)
            {
                writer.WriteUTF(skill.MoreInfo ?? string.Empty);
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi gói DISCIPLE_INFO dạng ngắn (0: xóa đệ tử, 1: vừa tạo đệ tử).</summary>
    public void SendPetInfoType(byte type)
    {
        using var message = new Message(Command.DISCIPLE_INFO);
        message.Writer.WriteByte(type);
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin điểm tích lũy TL (gói POWER_INFO).</summary>
    public void SendPowerInfo(string info, int point, int maxPoint, int seconds)
    {
        using var message = new Message(Command.POWER_INFO);
        var writer = message.Writer;
        writer.WriteUTF(info ?? string.Empty);
        writer.WriteShort((short)point);
        writer.WriteShort((short)maxPoint);
        writer.WriteShort((short)seconds);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi lời thoại ngắn của NPC tới máy khách (gói NPC_CHAT).</summary>
    public void SendNpcChat(short npcId, string text)
    {
        using var message = new Message(Command.NPC_CHAT);
        message.Writer.WriteShort(npcId);
        message.Writer.WriteUTF(text ?? string.Empty);
        message.Writer.Flush();
        SendMessage(message);
    }
}
