// ============================================================================
// Tệp: CapsuleVipPro.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ ghép 1000 Sao biển, 100 Mảnh Capsule VIPPRO và 50 Thỏi vàng thành Capsule VIPPRO.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp Capsule VIP PRO.</summary>
public sealed class CapsuleVipPro : Combine
{
    private const int RequireStarfish = 1000;
    private const int RequireFragment = 100;
    private const int RequireGoldBar = 50;
    private const int Percent = 100;

    public CapsuleVipPro(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 1000 Sao biển, 100 Mảnh Capsule VIPPRO và 50 Thỏi vàng\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Nâng cấp Capsule VIP PRO";
    }

    private bool CollectItems(out Item? star, out Item? fragment, out Item? bar)
    {
        star = null;
        fragment = null;
        bar = null;
        if (ItemCombine.Count != 3)
        {
            Player.Service.DialogMessage("Cần đủ 1000 Sao biển, 50 Mảnh Capsule VIPPRO và 50 Thỏi vàng");
            return false;
        }
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Id == ItemNames._SAO_BIEN)
            {
                star = item;
            }
            if (item.Template.Id == ItemNames.MANH_CAPSULE_VIPPRO)
            {
                fragment = item;
            }
            if (item.Template.Id == ItemNames.THOI_VANG)
            {
                bar = item;
            }
        }
        if (star is null || fragment is null || bar is null
            || star.Quantity < RequireStarfish || fragment.Quantity < RequireFragment || bar.Quantity < RequireGoldBar)
        {
            Player.Service.DialogMessage("Cần đủ 1000 Sao biển, 50 Mảnh Capsule VIPPRO và 50 Thỏi vàng");
            return false;
        }
        return true;
    }

    public override void Confirm()
    {
        if (!CollectItems(out _, out _, out _))
        {
            return;
        }
        string text = $"Tỉ lệ thành công: {Percent}%";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Nâng cấp");
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(text);
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count != 3)
        {
            return;
        }
        if (!CollectItems(out Item? star, out Item? fragment, out Item? bar)
            || star is null || fragment is null || bar is null)
        {
            return;
        }
        Player.RemoveItem(star.IndexUI, RequireStarfish);
        Player.RemoveItem(fragment.IndexUI, RequireFragment);
        Player.RemoveItem(bar.IndexUI, RequireGoldBar);
        if (Roll(Percent, 100))
        {
            var vip = new Item(ItemNames.CAPSULE_VIPPRO) { Quantity = 1 };
            vip.SetDefaultOptions();
            Player.AddItem(vip);
            Result(2);
        }
        else
        {
            Result(3);
        }
        Player.Service.SetItemBag();
        Update();
    }
}
