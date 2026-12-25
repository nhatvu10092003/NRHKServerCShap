// ============================================================================
// Tệp: NangPorata3.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ nâng cấp Bông tai Porata cấp 2 lên cấp 3 bằng 1000 mảnh vỡ cấp 3 và 20 thỏi vàng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp Bông tai Porata lên cấp 3.</summary>
public sealed class NangPorata3 : Combine
{
    public const int Percent = 50;
    public static readonly int[] Require = { 1, 1000, 20, 100 };

    public NangPorata3(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn bông tai Porata cấp 2\n"
            + "Chọn mảnh vỡ bông tai cấp 3 số lượng 1000 cái\n"
            + "Sau đó chọn 'Nâng cấp'\n";
        Info2 = "Ta sẽ phù phép\n"
            + "Cho bông tai Porata của ngươi\n"
            + "thành cấp 3";
    }

    private int AvailableGoldBars(Item? goldBar)
    {
        if (goldBar is not null)
        {
            return goldBar.Quantity;
        }
        int indexGoldBar = Player.GetIndexBagById(ItemNames.THOI_VANG);
        if (indexGoldBar >= 0)
        {
            Item? item = Player.ItemBag[indexGoldBar];
            if (item is not null)
            {
                return item.Quantity;
            }
        }
        return 0;
    }

    public override void Confirm()
    {
        string text = $"Cần {Require[0]} bông tai Porata cấp 2 và {Require[1]} mảnh vỡ bông tai cấp 3";
        if (ItemCombine.Count < 2)
        {
            Player.Service.DialogMessage(text);
            return;
        }
        Item? porata = null;
        Item? fragment = null;
        Item? goldBar = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Id == ItemNames.BONG_TAI_PORATA_CAP_2)
            {
                porata = item;
            }
            if (item.Template.Id == ItemNames.MANH_VO_BONG_TAI_CAP_3)
            {
                fragment = item;
            }
            if (item.Template.Id == ItemNames.THOI_VANG)
            {
                goldBar = item;
            }
        }
        if (porata is null || fragment is null)
        {
            Player.Service.DialogMessage(text);
            return;
        }
        if (fragment.Quantity < Require[1])
        {
            Player.Service.DialogMessage("Cần x1000 Mảnh vỡ bông tai cấp 3");
            return;
        }
        if (porata.ItemOptions.Count < 2)
        {
            Player.Service.DialogMessage("Bông tai cấp 2 cần phải mở chỉ số trước");
            return;
        }
        if (AvailableGoldBars(goldBar) < Require[2])
        {
            Player.Service.DialogMessage($"Cần thêm {Require[2]} thỏi vàng");
            return;
        }
        string info = "|2|" + $"{porata.Template.Name} [+3]" + "\n"
            + $"Tỉ lệ thành công: {Percent}%" + "\n"
            + $"Cần {Require[1]} Mảnh vỡ bông tai cấp 3" + "\n"
            + $"Cần {Require[2]} Thỏi vàng" + "\n"
            + "|7|" + $"Thất bại -{Require[3]} Mảnh vỡ bông tai cấp 3";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, $"Nâng cấp\n{Utils.Utils.FormatNumber(Require[2])} thỏi vàng");
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        string text = $"Cần {Require[0]} bông tai Porata cấp 2 và {Require[1]} mảnh vỡ bông tai cấp 3";
        if (ItemCombine.Count < 2)
        {
            Player.Service.DialogMessage(text);
            return;
        }
        Item? porata = null;
        Item? fragment = null;
        Item? goldBar = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Id == ItemNames.BONG_TAI_PORATA_CAP_2)
            {
                porata = item;
            }
            if (item.Template.Id == ItemNames.MANH_VO_BONG_TAI_CAP_3)
            {
                fragment = item;
            }
            if (item.Template.Id == ItemNames.THOI_VANG)
            {
                goldBar = item;
            }
        }
        if (porata is null || fragment is null)
        {
            Player.Service.DialogMessage(text);
            return;
        }
        if (fragment.Quantity < Require[1])
        {
            Player.Service.DialogMessage(text);
            return;
        }
        Item? goldBarToUse = null;
        int goldBarIndex = -1;
        if (goldBar is not null && goldBar.Quantity >= Require[2])
        {
            goldBarToUse = goldBar;
            goldBarIndex = goldBar.IndexUI;
        }
        else
        {
            goldBarIndex = Player.GetIndexBagById(ItemNames.THOI_VANG);
            if (goldBarIndex >= 0)
            {
                goldBarToUse = Player.ItemBag[goldBarIndex];
            }
        }
        if (goldBarToUse is null || goldBarToUse.Quantity < Require[2])
        {
            Player.Service.ServerMessage2("Không đủ thỏi vàng");
            return;
        }
        Player.RemoveItem(goldBarIndex, Require[2]);
        if (Utils.Utils.NextInt(100) < Percent)
        {
            fragment.Quantity -= Require[1];
            var itemResult = new Item(ItemNames.BONG_TAI_PORATA_CAP_3) { Quantity = 1 };
            foreach (ItemOption option in porata.ItemOptions)
            {
                int param = option.Id == 72 ? 3 : option.Param;
                itemResult.AddItemOption(new ItemOption(option.Id, param));
            }
            itemResult.IndexUI = porata.IndexUI;
            Player.ItemBag[itemResult.IndexUI] = itemResult;
            Result(2);
        }
        else
        {
            fragment.Quantity -= Require[3];
            Result(3);
        }
        if (fragment.Quantity <= 0)
        {
            Player.ItemBag[fragment.IndexUI] = null;
        }
        Player.Service.SetItemBag();
        Update();
    }
}
