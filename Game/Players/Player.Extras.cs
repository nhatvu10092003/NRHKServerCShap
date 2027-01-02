// ============================================================================
// Tệp: Player.Extras.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Bổ sung cho nhân vật trạng thái hộp thoại nhập liệu đang chờ, khóa
//            thao tác đặc biệt, kiểm tra hành trang đầy, tìm thỏi vàng giao dịch
//            được và xử lý yêu cầu thu hoạch cây đậu.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

/// <summary>Một ô nhập liệu trong hộp thoại gửi từ máy chủ.</summary>
public sealed class InputField
{
    public const byte InputTypeNumeric = 0;
    public const byte InputTypeAny = 1;
    public const byte InputTypePassword = 2;

    public string Title { get; set; } = string.Empty;
    public byte Type { get; set; } = InputTypeAny;
    public string Text { get; set; } = string.Empty;

    public InputField()
    {
    }

    public InputField(string title, byte type = InputTypeAny)
    {
        Title = title;
        Type = type;
    }
}

/// <summary>Hộp thoại nhập liệu đang chờ máy khách trả lời.</summary>
public sealed class PendingInputDialog
{
    public byte Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public List<InputField> Fields { get; set; } = new();

    public string GetText(int index) =>
        index >= 0 && index < Fields.Count ? Fields[index].Text : string.Empty;

    public string GetText() => GetText(0);

    public long GetLong()
    {
        string text = GetText();
        return long.TryParse(text, out long value) ? value : 0L;
    }

    public int GetInt() => (int)GetLong();

    public short GetShort() => (short)GetLong();

    public byte GetByte() => (byte)GetLong();
}

public sealed partial class Player
{
    private const int OptionCantTrade = 30;

    private readonly object _extrasActionLock = new();

    /// <summary>Khóa tuần tự hóa thao tác đặc biệt của nhân vật (giftcode, ...).</summary>
    public object ExtrasActionLock => _extrasActionLock;

    /// <summary>Hộp thoại nhập liệu đang chờ phản hồi từ máy khách.</summary>
    public PendingInputDialog? PendingInput { get; set; }

    /// <summary>Mốc thời gian dùng giftcode gần nhất (mili-giây).</summary>
    public long LastTimeUseGiftCode { get; set; }

    /// <summary>Mã nhân vật đang bị báo cáo cùng tên hiển thị tại thời điểm mở hộp thoại.</summary>
    public int PlayerReportedId { get; set; } = -1;

    public string PlayerReportedName { get; set; } = string.Empty;

    /// <summary>Mã xác nhận hiện tại của hộp thoại báo cáo.</summary>
    public string ReportCaptcha { get; set; } = string.Empty;

    /// <summary>Hành trang đã đầy hay chưa.</summary>
    public bool IsBagFull() => GetSlotNullInBag() == 0;

    /// <summary>Tìm thỏi vàng có thể giao dịch (không có chỉ số 30).</summary>
    public Item? GetThoiVangCanTrade()
    {
        var bag = ItemBag;
        if (bag is null)
        {
            return null;
        }
        for (int i = 0; i < bag.Length; i++)
        {
            var item = bag[i];
            if (item is null || item.Id != ItemNames.THOI_VANG)
            {
                continue;
            }
            bool cantTrade = false;
            foreach (var option in item.ItemOptions)
            {
                if (option.Id == OptionCantTrade)
                {
                    cantTrade = true;
                    break;
                }
            }
            if (!cantTrade)
            {
                item.IndexUI = i;
                return item;
            }
        }
        return null;
    }

    /// <summary>
    /// Yêu cầu thu hoạch đậu thần. Phần thu hoạch thực tế thuộc mô-đun Cây Đậu nên
    /// ở đây chỉ ghi nhận yêu cầu hợp lệ (cây không trong trạng thái nâng cấp).
    /// </summary>
    public void RequestPean()
    {
        var magicTree = MagicTree;
        if (magicTree is null || magicTree.Upgrade != 0)
        {
            return;
        }
        bool hasBean = false;
        var bag = ItemBag;
        if (bag is not null)
        {
            foreach (var item in bag)
            {
                if (item is not null && item.Template.Type == 6)
                {
                    hasBean = true;
                    break;
                }
            }
        }
        Log.Debug($"RequestPean: {Name} yêu cầu thu hoạch cây đậu cấp {magicTree.Level}, có đậu thần: {hasBean}");
    }
}
