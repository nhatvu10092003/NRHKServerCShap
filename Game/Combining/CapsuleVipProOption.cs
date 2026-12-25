// ============================================================================
// Tệp: CapsuleVipProOption.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ thay đổi chỉ số Capsule VIP PRO bằng 1 Đá thạch ma và 100 triệu vàng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ thay đổi chỉ số Capsule VIP PRO.</summary>
public sealed class CapsuleVipProOption : Combine
{
    private const long FeeGold = 100_000_000;
    private const int RequireStone = 1;
    private static readonly int[] OptionIds = { 77, 103, 50, 94, 5 };

    public CapsuleVipProOption(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn Capsule VIP PRO và Đá thạch ma\n"
            + "Sau đó chọn 'Mở chỉ số'";
        Info2 = "Thay đổi chỉ số Capsule VIP PRO";
    }

    private bool CollectItems(out Item? capsule, out Item? stone)
    {
        capsule = null;
        stone = null;
        if (ItemCombine.Count != 2)
        {
            Player.Service.DialogMessage("Cần Capsule VIP PRO và 1 Đá thạch ma");
            return false;
        }
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Id == ItemNames.CAPSULE_VIPPRO)
            {
                capsule = item;
            }
            if (item.Template.Id == ItemNames.DA_THACH_MA)
            {
                stone = item;
            }
        }
        if (capsule is null || stone is null)
        {
            Player.Service.DialogMessage("Cần Capsule VIP PRO và 1 Đá thạch ma");
            return false;
        }
        return true;
    }

    public override void Confirm()
    {
        if (!CollectItems(out _, out _))
        {
            return;
        }
        if (Player.Gold < FeeGold)
        {
            Player.Service.DialogMessage("Không đủ 100tr vàng");
            return;
        }
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Đồng ý");
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm("Thay đổi chỉ số Capsule VIP PRO");
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count != 2)
        {
            return;
        }
        if (!CollectItems(out Item? capsule, out Item? stone) || capsule is null || stone is null)
        {
            return;
        }
        if (stone.Quantity < RequireStone)
        {
            Player.Service.DialogMessage("Cần Capsule VIP PRO và 1 Đá thạch ma");
            return;
        }
        if (Player.Gold < FeeGold)
        {
            Player.Service.SendThongBao("Không đủ 100tr vàng");
            return;
        }
        Player.SubGold(FeeGold);
        Player.RemoveItem(stone.IndexUI, RequireStone);
        int optId = OptionIds[Utils.Utils.NextInt(OptionIds.Length)];
        int param = NextIntRange(1, 5);
        var option = new ItemOption(optId, param);
        if (capsule.ItemOptions.Count == 0)
        {
            AddOption(capsule, option);
        }
        else
        {
            capsule.ItemOptions[0] = option;
        }
        Player.Service.SetItemBag();
        Result(2);
        Update();
    }
}
