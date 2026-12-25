// ============================================================================
// Tệp: Combine.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lớp cơ sở cho toàn bộ nghiệp vụ ghép vật phẩm (COMBINNE), gồm gửi tab, cập nhật, kết quả, hộp thoại xác nhận và các hàm hỗ trợ vật phẩm.
// ============================================================================

using System.Globalization;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Lớp cơ sở cho tất cả nghiệp vụ ghép vật phẩm.</summary>
public abstract class Combine
{
    private readonly List<byte> _itemCombine = new();

    protected Combine(Player player)
    {
        Player = player;
    }

    protected Player Player { get; }

    protected string Info { get; set; } = string.Empty;

    protected string Info2 { get; set; } = string.Empty;

    public short NpcId { get; set; } = NpcNames.CON_MEO;

    public short NpcAvatar { get; set; }

    /// <summary>Số lần thực hiện đối với các nghiệp vụ hỗ trợ ghép nhiều lần.</summary>
    public int Count { get; set; } = 1;

    public IReadOnlyList<byte> ItemCombine => _itemCombine;

    public void SetItemCombine(IEnumerable<byte> items)
    {
        _itemCombine.Clear();
        _itemCombine.AddRange(items);
    }

    public virtual void ShowTab() => SendCombine(0, -1, -1);

    protected void Update() => SendCombine(1, -1, -1);

    protected void Result(byte type, short icon1 = -1, short icon2 = -1) => SendCombine(type, icon1, icon2);

    public abstract void Confirm();

    public abstract void DoCombine();

    public void ShowCancel(string text)
    {
        Player.Menus.Clear();
        Player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Từ chối"));
        SendOpenUiConfirm(text);
    }

    protected void SendOpenUiConfirm(string text)
    {
        Player.Service.SendOpenUIConfirm(
            NpcId,
            text,
            NpcAvatar,
            Player.Menus.Select(m => m.Title).ToArray());
    }

    protected void AddMenu(int key, string title, object? payload = null)
        => Player.Menus.Add(new MenuEntry(key, title, payload));

    private void SendCombine(byte type, short icon1, short icon2)
    {
        using var message = new Message(Command.COMBINNE);
        FastDataOutputStream writer = message.Writer;
        writer.WriteByte(type);
        if (type == 0)
        {
            writer.WriteUTF(Info);
            writer.WriteUTF(Info2);
        }
        if (type == 1)
        {
            writer.WriteByte(_itemCombine.Count);
            foreach (byte index in _itemCombine)
            {
                writer.WriteByte(index);
            }
        }
        if (type >= 4)
        {
            writer.WriteShort(icon1);
        }
        if (type == 6)
        {
            writer.WriteShort(icon2);
        }
        writer.Flush();
        Player.Service.SendMessage(message);
    }

    /// <summary>Lấy danh sách vật phẩm trong hành trang theo các chỉ số đã chọn.</summary>
    protected List<Item> GetSelectedItems()
    {
        var items = new List<Item>(_itemCombine.Count);
        foreach (byte index in _itemCombine)
        {
            if (index >= 0 && index < Player.ItemBag.Length)
            {
                Item? item = Player.ItemBag[index];
                if (item is not null)
                {
                    items.Add(item);
                }
            }
        }
        return items;
    }

    protected Item? GetSelectedItem(int index)
    {
        if (index < 0 || index >= Player.ItemBag.Length)
        {
            return null;
        }
        return Player.ItemBag[index];
    }

    protected static ItemOption? GetOption(Item item, int optionId)
    {
        foreach (ItemOption option in item.ItemOptions)
        {
            if (option.Id == optionId)
            {
                return option;
            }
        }
        return null;
    }

    protected static bool HasOption(Item item, int optionId) => GetOption(item, optionId) is not null;

    protected static int FindOptionParam(Item item, int optionId)
    {
        foreach (ItemOption option in item.ItemOptions)
        {
            if (option.Id == optionId)
            {
                return option.Param;
            }
        }
        return -1;
    }

    protected static int FindOptionIndex(Item item, int optionId)
    {
        for (int i = 0; i < item.ItemOptions.Count; i++)
        {
            if (item.ItemOptions[i].Id == optionId)
            {
                return i;
            }
        }
        return -1;
    }

    protected static void PutOption(Item item, int index, ItemOption option)
    {
        if (index >= 0 && index < item.ItemOptions.Count)
        {
            item.ItemOptions[index] = option;
        }
        else
        {
            item.ItemOptions.Add(option);
        }
    }

    /// <summary>Thêm chỉ số mới vào vật phẩm, đồng thời cập nhật trạng thái khóa nếu là chỉ số khóa (30).</summary>
    protected static void AddOption(Item item, ItemOption option)
    {
        if (option.Id == 30)
        {
            item.IsLock = true;
        }
        item.AddItemOption(option);
    }

    protected static bool IsDoKH(Item item)
    {
        foreach (ItemOption option in item.ItemOptions)
        {
            int id = option.Id;
            if ((id >= 127 && id <= 135) || id == 224 || id == 225)
            {
                return true;
            }
        }
        return false;
    }

    protected static bool IsDoTL(Item item)
    {
        if (item.IsLock)
        {
            return false;
        }
        return item.Id == ItemNames.AO_THAN_XAYDA || item.Id == ItemNames.AO_THAN_NAMEC
            || item.Id == ItemNames.AO_THAN_LINH || item.Id == ItemNames.QUAN_THAN_XAYDA
            || item.Id == ItemNames.QUAN_THAN_NAMEC || item.Id == ItemNames.QUAN_THAN_LINH
            || item.Id == ItemNames.GIAY_THAN_LINH || item.Id == ItemNames.GIAY_THAN_XAYDA
            || item.Id == ItemNames.GIAY_THAN_NAMEC || item.Id == ItemNames.GANG_THAN_XAYDA
            || item.Id == ItemNames.GANG_THAN_NAMEC || item.Id == ItemNames.GANG_THAN_LINH
            || item.Id == ItemNames.NHAN_THAN_LINH;
    }

    protected static bool IsDoTLKH(Item item) => IsDoTL(item) && IsDoKH(item);

    protected static bool IsDeTu(ItemTemplate template)
    {
        if (template.Id == ItemNames.CAI_TRANG_BAT_GIOI || template.Id == ItemNames.CAI_TRANG_TON_NGO_KHONG_DT)
        {
            return false;
        }
        return template.Id == ItemNames.CAI_TRANG_UUB
            || template.Id == 2254
            || template.Type == 36
            || template.Id == ItemNames.HO_MAP_VANG_942
            || template.Id == ItemNames.NGOC_THAN_LONG;
    }

    /// <summary>Định dạng dòng chỉ số theo mẫu tên chỉ số trong dữ liệu game.</summary>
    protected static string OptionString(int optionId, int param)
    {
        List<ItemOptionTemplate>? templates = ServerData.Current?.ItemOptionTemplates;
        ItemOptionTemplate? template = null;
        if (templates is not null)
        {
            if (optionId >= 0 && optionId < templates.Count && templates[optionId].Id == optionId)
            {
                template = templates[optionId];
            }
            else
            {
                foreach (ItemOptionTemplate item in templates)
                {
                    if (item.Id == optionId)
                    {
                        template = item;
                        break;
                    }
                }
            }
        }
        string name = template?.Name ?? string.Empty;
        if (string.IsNullOrEmpty(name))
        {
            return "+" + param;
        }
        return name.Replace("#", param.ToString());
    }

    protected static string OptionString(ItemOption option) => OptionString(option.Id, option.Param);

    /// <summary>Bản sao bộ sinh tỉ lệ thành công theo tỉ lệ phần trăm (from/to).</summary>
    protected static bool Roll(double from, double to)
    {
        if (from >= to)
        {
            return true;
        }
        while (from < 10 && from != 0)
        {
            from *= 10;
            to *= 10;
        }
        long fromLong = (long)from;
        long toLong = (long)to;
        if (toLong <= 0)
        {
            return false;
        }
        return Random.Shared.NextInt64(toLong) <= fromLong;
    }

    /// <summary>Sinh số ngẫu nhiên trong khoảng [min, max] (bao gồm cả hai đầu).</summary>
    protected static int NextIntRange(int min, int max)
    {
        if (min >= max)
        {
            return max;
        }
        return Utils.Utils.NextInt(min, max + 1);
    }

    /// <summary>Hiển thị tỉ lệ phần trăm dạng số thập phân có phần .0 với số nguyên.</summary>
    protected static string PercentText(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        if (!text.Contains('.') && !text.Contains('E'))
        {
            text += ".0";
        }
        return text;
    }
}
