// ============================================================================
// Tệp: Service.Items.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xây dựng và gửi các gói tin liên quan tới vật phẩm: sử dụng/hủy vật
//            phẩm, mua bán, rương đồ, cây đậu thần, thỏi vàng và làm mới vật phẩm.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Npcs;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Network;

public sealed partial class Service
{
    /// <summary>Gửi cập nhật số vàng trong ví (ME_UP_COIN_BAG).</summary>
    public void AddGoldCoin(long gold)
    {
        using var message = new Message(Command.ME_UP_COIN_BAG);
        message.Writer.WriteLong(gold);
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin một vật phẩm đang mặc của người chơi khác (REQUEST_ITEM_PLAYER).</summary>
    public void SendItemPlayer(byte slot, Item item)
    {
        if (item is null)
        {
            return;
        }
        using var message = new Message(Command.REQUEST_ITEM_PLAYER);
        var writer = message.Writer;
        writer.WriteByte(slot);
        writer.WriteInt(item.SaleCoin);
        writer.WriteByte(item.Template?.Type ?? 0);
        foreach (ItemOption option in item.ItemOptions)
        {
            var formatted = option.Clone();
            writer.WriteShort(formatted.Id);
            writer.WriteInt(formatted.FormatParam());
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thời gian hiệu lực của vật phẩm dạng biểu tượng (ITEM_TIME).</summary>
    public void SetItemTime(int iconId, int seconds)
    {
        if (seconds < 0)
        {
            seconds = 0;
        }
        using var message = new Message(Command.ITEM_TIME);
        message.Writer.WriteShort(iconId);
        message.Writer.WriteInt(seconds);
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi toàn bộ danh sách vật phẩm trong rương đồ (BOX, hành động 0).</summary>
    public void SetItemBox()
    {
        var player = _player;
        if (player is null)
        {
            return;
        }
        using var message = new Message(Command.BOX);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteByte(player.ItemBox.Length);
        foreach (var item in player.ItemBox)
        {
            if (item is null || item.IsNull())
            {
                writer.WriteShort(-1);
                continue;
            }
            writer.WriteShort(item.Id);
            writer.WriteInt(item.Quantity);
            writer.WriteUTF(item.Info ?? string.Empty);
            writer.WriteUTF(item.Content ?? string.Empty);
            IReadOnlyList<ItemOption> options = item.ItemOptions.Count > 0
                ? item.ItemOptions
                : new[] { new ItemOption(73, 0) };
            writer.WriteByte(options.Count);
            foreach (var option in options)
            {
                var formatted = option.Clone();
                writer.WriteShort(formatted.Id);
                writer.WriteInt(formatted.FormatParam());
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Yêu cầu máy khách mở giao diện rương đồ (BOX, hành động 1).</summary>
    public void ShowBox(bool isClan)
    {
        using var message = new Message(Command.BOX);
        message.Writer.WriteByte(1);
        message.Writer.WriteBoolean(isClan);
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi số thể lực hiện tại của nhân vật (STAMINA).</summary>
    public void SetStamina()
    {
        var player = _player;
        if (player is null)
        {
            return;
        }
        using var message = new Message(Command.STAMINA);
        message.Writer.WriteShort(player.Info.Stamina);
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi trạng thái bật/tắt tự động đánh quái (AUTOPLAY).</summary>
    public void AutoPlay(bool canAutoPlay)
    {
        using var message = new Message(Command.AUTOPLAY);
        message.Writer.WriteBoolean(canAutoPlay);
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi hộp thoại xác nhận sử dụng/hủy vật phẩm (USE_ITEM).</summary>
    public void UseItem(byte type, byte where, byte index, string info)
    {
        using var message = new Message(Command.USE_ITEM);
        var writer = message.Writer;
        writer.WriteByte(type);
        writer.WriteByte(where);
        writer.WriteByte(index);
        writer.WriteUTF(info ?? string.Empty);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin tiền tệ hiện tại sau khi mua bán (ITEM_BUY).</summary>
    public void Buy()
    {
        var player = _player;
        if (player is null)
        {
            return;
        }
        using var message = new Message(Command.ITEM_BUY);
        var writer = message.Writer;
        writer.WriteLong(player.Gold);
        writer.WriteInt(player.Diamond);
        writer.WriteInt(player.DiamondLock);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi lời hỏi xác nhận bán vật phẩm (ITEM_SALE).</summary>
    public void SendSalePrompt(byte type, short index, string question)
    {
        using var message = new Message(Command.ITEM_SALE);
        var writer = message.Writer;
        writer.WriteByte(type);
        writer.WriteShort(index);
        writer.WriteUTF(question ?? string.Empty);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi gói tin cây đậu thần (MAGIC_TREE).</summary>
    public void MagicTree(byte action, MagicTreeView tree)
    {
        using var message = new Message(Command.MAGIC_TREE);
        var writer = message.Writer;
        writer.WriteByte(action);
        if (action == 0)
        {
            writer.WriteShort(tree.Id);
            writer.WriteUTF(tree.Name ?? string.Empty);
            writer.WriteShort(tree.X);
            writer.WriteShort(tree.Y);
            writer.WriteByte(tree.Level);
            writer.WriteShort(tree.CurrPeas);
            writer.WriteShort(tree.MaxPeas);
            writer.WriteUTF(string.Empty);
            writer.WriteInt(tree.Seconds);
            writer.WriteByte(tree.CurrPeas);
            for (int i = 0; i < tree.CurrPeas; i++)
            {
                int x = (i % 2 == 0) ? 2 : 18;
                int y = 11 + (i * 4);
                if (tree.Level >= 7)
                {
                    if (i % 5 == 0)
                    {
                        x = 18;
                    }
                    else if (i % 2 == 0)
                    {
                        x = 2;
                    }
                    else
                    {
                        x = 34;
                    }
                }
                writer.WriteByte(x);
                writer.WriteByte(y);
            }
            writer.WriteBoolean(tree.IsUpgrade);
        }
        else if (action == 1)
        {
            IReadOnlyList<MenuEntry> menus = tree.Menus ?? Array.Empty<MenuEntry>();
            foreach (var menu in menus)
            {
                writer.WriteUTF(menu.Title ?? string.Empty);
            }
        }
        else if (action == 2)
        {
            writer.WriteShort(tree.CurrPeas);
            writer.WriteInt(tree.Seconds);
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi làm mới một vật phẩm cụ thể (REFRESH_ITEM).</summary>
    public void RefreshItem(byte type, Item item)
    {
        if (item is null)
        {
            return;
        }
        using var message = new Message(Command.REFRESH_ITEM);
        var writer = message.Writer;
        writer.WriteByte(type);
        writer.WriteByte(item.IndexUI);
        writer.WriteShort(item.Id);
        writer.WriteInt(item.Quantity);
        writer.WriteUTF(item.Info ?? string.Empty);
        writer.WriteUTF(item.Content ?? string.Empty);
        IReadOnlyList<ItemOption> options = item.ItemOptions.Count > 0
            ? item.ItemOptions
            : new[] { new ItemOption(73, 0) };
        writer.WriteByte(options.Count);
        foreach (var option in options)
        {
            var formatted = option.Clone();
            writer.WriteShort(formatted.Id);
            writer.WriteInt(formatted.FormatParam());
        }
        writer.Flush();
        SendMessage(message);
    }
}
