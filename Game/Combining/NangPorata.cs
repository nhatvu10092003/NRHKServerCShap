// ============================================================================
// Tệp: NangPorata.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ nâng cấp Bông tai Porata lên cấp 2 bằng 9999 mảnh vỡ và 20 thỏi vàng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp Bông tai Porata lên cấp 2.</summary>
public sealed class NangPorata : Combine
{
    public const int Percent = 100;
    public static readonly int[] Require = { 0, 9999, 20, 50 };

    public NangPorata(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn bông tai Porata\n"
            + "Chọn mảnh bông tai để nâng cấp, số lượng 9999 cái\n"
            + "Sau đó chọn 'Nâng cấp'\n";
        Info2 = "Ta sẽ phù phép\n"
            + "Cho bông tai Porata của ngươi\n"
            + "thành cấp 2";
    }

    private bool CollectItems(out Item? porata, out Item? fragment, out Item? goldBar)
    {
        porata = null;
        fragment = null;
        goldBar = null;
        string text = $"Cần {Require[0]} bông tai Porata và {Require[1]} mảnh vỡ bông tai";
        if (ItemCombine.Count < 2)
        {
            Player.Service.DialogMessage(text);
            return false;
        }
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Id == ItemNames.BONG_TAI_PORATA)
            {
                porata = item;
            }
            if (item.Template.Id == ItemNames.MANH_VO_BONG_TAI)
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
            return false;
        }
        return true;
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
        if (!CollectItems(out Item? porata, out Item? fragment, out Item? goldBar)
            || porata is null || fragment is null)
        {
            return;
        }
        if (porata.Quantity < Require[0])
        {
            Player.Service.DialogMessage("Cần 1 Bông tai Porata");
            return;
        }
        if (fragment.Quantity < Require[1])
        {
            Player.Service.DialogMessage("Cần x9999 Mảnh vỡ bông tai");
            return;
        }
        if (AvailableGoldBars(goldBar) < Require[2])
        {
            Player.Service.DialogMessage($"Cần thêm {Require[2]} thỏi vàng");
            return;
        }
        string info = "|2|" + $"{porata.Template.Name} [+2]" + "\n"
            + $"Tỉ lệ thành công: {Percent}%" + "\n"
            + $"Cần {Require[1]} Mảnh vỡ bông tai" + "\n"
            + $"Cần {Require[2]} Thỏi vàng" + "\n"
            + "|7|" + $"Thất bại -{Require[3]} Mảnh vỡ bông tai";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, $"Nâng cấp\n{Utils.Utils.FormatNumber(Require[2])} thỏi vàng");
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        string text = $"Cần {Require[0]} bông tai Porata và {Require[1]} mảnh vỡ bông tai";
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
            if (item.Template.Id == ItemNames.BONG_TAI_PORATA)
            {
                porata = item;
            }
            if (item.Template.Id == ItemNames.MANH_VO_BONG_TAI)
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
        if (porata.Quantity < Require[0] || fragment.Quantity < Require[1])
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
        Player.Thoivang += Require[2];
        Player.RemoveItem(goldBarIndex, Require[2]);
        fragment.Quantity -= Require[1];
        var itemResult = new Item(ItemNames.BONG_TAI_PORATA_CAP_2) { Quantity = 1 };
        itemResult.AddItemOption(new ItemOption(72, 2));
        itemResult.IndexUI = porata.IndexUI;
        Player.ItemBag[itemResult.IndexUI] = itemResult;
        Result(2);
        if (fragment.Quantity <= 0)
        {
            Player.ItemBag[fragment.IndexUI] = null;
        }
        Player.Service.SetItemBag();
        Update();
    }
}
