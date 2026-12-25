// ============================================================================
// Tệp: CallDragonState.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lưu trạng thái lượt gọi Rồng Thần (1 sao/Namek): trang điều ước, hội thoại xác nhận, gói tin xuất hiện/biến mất.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Một dòng điều ước trong hộp thoại của Rồng Thần.</summary>
public sealed class CallDragonWish
{
    /// <summary>Khóa menu gửi về máy khách (20004 để chọn ước, 20000 để xem trang kế).</summary>
    public int Key { get; }

    /// <summary>Nội dung hiển thị của dòng menu.</summary>
    public string Title { get; }

    /// <summary>Mã loại điều ước; -1 nếu dòng này chỉ dùng để chuyển trang.</summary>
    public int WishType { get; }

    /// <summary>Dòng này có phải một điều ước hợp lệ hay không.</summary>
    public bool HasWish => WishType >= 0;

    public CallDragonWish(int key, string title, int wishType = -1)
    {
        Key = key;
        Title = title;
        WishType = wishType;
    }
}

/// <summary>Trạng thái một lượt Rồng Thần đang hiện diện cho một nhân vật.</summary>
public sealed class CallDragonState
{
    public const string WishIntro = "Ta sẽ ban cho ngươi 1 điều ước, ngươi có 5 phút, hãy suy nghĩ thật kỹ trước khi quyết định";
    public const string ConfirmSay = "Ngươi có chắc muốn ước ?";
    public const string DenyTitle = "Từ chối";
    public const string MoreTitle = "Điều ước khác";
    public const string DoneSay = "Điều ước của ngươi đã thành sự thực\nHẹn gặp ngươi lần sau, ta đi ngủ đây, bái bai";

    /// <summary>Mã NPC dùng khi gửi hộp thoại (Rồng Thần).</summary>
    public short NpcId { get; init; } = (short)NpcNames.RONG_THIENG;

    /// <summary>Ảnh đại diện gửi kèm hộp thoại (0 giống bản gốc).</summary>
    public short Avatar { get; init; }

    /// <summary>True nếu là Rồng Thần Namek, false nếu là Rồng Thần 1 sao.</summary>
    public bool IsNamek { get; init; }

    /// <summary>Tọa độ X nơi rồng xuất hiện.</summary>
    public short X { get; init; }

    /// <summary>Tọa độ Y nơi rồng xuất hiện.</summary>
    public short Y { get; init; }

    /// <summary>Thời điểm triệu hồi (mili giây).</summary>
    public long CreatedAt { get; init; } = JavaTime.CurrentTimeMillis();

    /// <summary>Lời thoại mở đầu của rồng.</summary>
    public string Say { get; init; } = WishIntro;

    /// <summary>Các trang điều ước; mỗi trang là một danh sách dòng menu.</summary>
    public CallDragonWish[][] Pages { get; init; } = Array.Empty<CallDragonWish[]>();

    /// <summary>Trang điều ước đang hiển thị.</summary>
    public int PageIndex { get; private set; }

    /// <summary>Điều ước người chơi đã chọn để xác nhận.</summary>
    public CallDragonWish? Selected { get; private set; }

    /// <summary>Tạo trạng thái Rồng Thần 1 sao với hai trang điều ước.</summary>
    public static CallDragonState Create1Star(short x, short y)
    {
        return new CallDragonState
        {
            IsNamek = false,
            X = x,
            Y = y,
            Pages = new[]
            {
                new[]
                {
                    new CallDragonWish(CallDragonService.MenuSelect, "10\nĐá bảo vệ", CallDragonService.WishProtectStone),
                    new CallDragonWish(CallDragonService.MenuSelect, "20\nthỏi vàng", CallDragonService.WishGoldBar),
                    new CallDragonWish(CallDragonService.MenuSelect, "1500\nhồng ngọc", CallDragonService.WishHongNgoc),
                    new CallDragonWish(CallDragonService.MenuSelect, "Thêm\n2% chí\nmạng", CallDragonService.WishAddCritical),
                    new CallDragonWish(CallDragonService.MenuMore, MoreTitle)
                },
                new[]
                {
                    new CallDragonWish(CallDragonService.MenuSelect, "Avatar\nđẹp trai", CallDragonService.WishAvatarVip),
                    new CallDragonWish(CallDragonService.MenuSelect, "Đổi\nchiêu 2\nĐệ tử", CallDragonService.WishChangeSkill2),
                    new CallDragonWish(CallDragonService.MenuSelect, "Đổi\nchiêu 3\nĐệ tử", CallDragonService.WishChangeSkill3),
                    new CallDragonWish(CallDragonService.MenuMore, MoreTitle)
                }
            }
        };
    }

    /// <summary>Tạo trạng thái Rồng Thần Namek với một trang điều ước bang hội.</summary>
    public static CallDragonState CreateNamek(short x, short y)
    {
        return new CallDragonState
        {
            IsNamek = true,
            X = x,
            Y = y,
            Pages = new[]
            {
                new[]
                {
                    new CallDragonWish(CallDragonService.MenuSelect, "Tăng\n5% HP,KI\ncả bang hội", CallDragonService.NamekWishHpKi),
                    new CallDragonWish(CallDragonService.MenuSelect, "Tăng\n5% sức đánh\ncả bang hội", CallDragonService.NamekWishDamage),
                    new CallDragonWish(CallDragonService.MenuSelect, "Tăng\n10% TNSM\nđệ và sp", CallDragonService.NamekWishX2Tnsm),
                    new CallDragonWish(CallDragonService.MenuSelect, "Ngẫu nhiên\n10-20\nthỏi vàng", CallDragonService.NamekWishGoldBar)
                }
            }
        };
    }

    /// <summary>Mở trang điều ước hiện tại lên hộp thoại xác nhận.</summary>
    public void Show(Player player)
    {
        if (Pages.Length == 0)
        {
            return;
        }
        if (PageIndex < 0 || PageIndex >= Pages.Length)
        {
            PageIndex = 0;
        }
        player.Menus.Clear();
        foreach (CallDragonWish wish in Pages[PageIndex])
        {
            player.Menus.Add(new MenuEntry(wish.Key, wish.Title, wish.HasWish ? (object?)wish.WishType : null));
        }
        player.Service.SendOpenUIConfirm(NpcId, Say, Avatar, player.Menus.Select(m => m.Title).ToArray());
    }

    /// <summary>Chuyển sang trang điều ước kế tiếp rồi hiển thị lại.</summary>
    public void More(Player player)
    {
        if (Pages.Length <= 1)
        {
            PageIndex = 0;
        }
        else
        {
            PageIndex++;
            if (PageIndex >= Pages.Length)
            {
                PageIndex = 0;
            }
        }
        Show(player);
    }

    /// <summary>Hỏi lại cho chắc chắn trước khi thực hiện điều ước đã chọn.</summary>
    public void Confirm(Player player, CallDragonWish wish)
    {
        Selected = wish;
        player.Menus.Clear();
        player.Menus.Add(new MenuEntry(CallDragonService.MenuAccept, wish.Title, wish.WishType));
        player.Menus.Add(new MenuEntry(CallDragonService.MenuDeny, DenyTitle));
        player.Service.SendOpenUIConfirm(NpcId, ConfirmSay, Avatar, player.Menus.Select(m => m.Title).ToArray());
    }

    /// <summary>Từ chối xác nhận, quay lại danh sách điều ước.</summary>
    public void Deny(Player player)
    {
        Selected = null;
        Show(player);
    }

    /// <summary>Thông báo điều ước không thực hiện được và mở lại danh sách điều ước.</summary>
    public void Back(Player player, string text)
    {
        player.Service.SendThongBao(text);
        Selected = null;
        Show(player);
    }

    /// <summary>Tìm điều ước theo mã loại trong toàn bộ các trang.</summary>
    public CallDragonWish? FindWish(int wishType)
    {
        foreach (CallDragonWish[] page in Pages)
        {
            foreach (CallDragonWish wish in page)
            {
                if (wish.HasWish && wish.WishType == wishType)
                {
                    return wish;
                }
            }
        }
        return null;
    }

    /// <summary>Gửi gói CALL_DRAGON (byte 0) để rồng xuất hiện với toàn máy chủ.</summary>
    public void AppearDragon(Player player)
    {
        Zone? zone = player.Zone;
        TMap? map = zone?.Map ?? player.Map;
        int mapId = map?.MapId ?? zone?.MapId ?? player.MapId;
        short bgId = (short)(map?.BgId ?? 0);
        byte zoneId = (byte)(zone?.ZoneId ?? 0);

        Message message = new(Command.CALL_DRAGON);
        FastDataOutputStream writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteShort(mapId);
        writer.WriteShort(bgId);
        writer.WriteByte(zoneId);
        writer.WriteInt(player.Id);
        writer.WriteUTF(player.Name);
        writer.WriteShort(X);
        writer.WriteShort(Y);
        writer.WriteBoolean(IsNamek);
        writer.Flush();
        SessionManager.SendMessage(message);
    }

    /// <summary>Gửi gói CALL_DRAGON (byte 1) để rồng biến mất và xóa trạng thái của nhân vật.</summary>
    public void Close(Player player)
    {
        player.CallDragon = null;
        Message message = new(Command.CALL_DRAGON);
        message.Writer.WriteByte(1);
        message.Writer.Flush();
        SessionManager.SendMessage(message);
    }
}
