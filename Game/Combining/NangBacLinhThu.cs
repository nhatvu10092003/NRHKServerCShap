// ============================================================================
// Tệp: NangBacLinhThu.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ dùng Thăng tinh thạch và Hồn linh thú để nâng bậc Linh thú bậc 1 cấp 7 lên bậc 2.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng bậc Linh thú bậc 1 lên bậc 2.</summary>
public sealed class NangBacLinhThu : Combine
{
    private const int RequireStone = 50;
    private const int RequireSoul = 100;
    private const double SuccessRate = 50d;

    public NangBacLinhThu(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn Linh thú bậc 1 cấp 7\n"
            + "và Thăng tinh thạch\n"
            + "và Hồn linh thú\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ nâng bậc linh thú giúp ngươi";
    }

    private void FindItems(out Item? pet, out Item? stone, out Item? soul)
    {
        pet = null;
        stone = null;
        soul = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Type == Item.TypePetBayBac1)
            {
                pet = item;
            }
            else if (item.Template.Id == ItemNames.THANG_TINH_THACH)
            {
                stone = item;
            }
            else if (item.Template.Id == ItemNames.HON_LINH_THU)
            {
                soul = item;
            }
        }
    }

    private static int GetLevel(Item item)
    {
        foreach (ItemOption op in item.ItemOptions)
        {
            if (op.Id == 72)
            {
                return op.Param;
            }
        }
        return 0;
    }

    public override void Confirm()
    {
        FindItems(out Item? pet, out Item? stone, out Item? soul);
        if (pet is null || GetLevel(pet) < 7)
        {
            ShowCancel("Cần 1 Linh thú bậc 1 cấp 7");
            return;
        }
        if (stone is null)
        {
            ShowCancel("Không tìm thấy Thăng tinh thạch");
            return;
        }
        if (soul is null)
        {
            ShowCancel("Không tìm thấy hồn linh thú");
            return;
        }
        string info = $"Cần Linh thú bậc 1 cấp 7, {RequireStone} Thăng tinh thạch và {RequireSoul} Hồn linh thú";
        bool ok = GetLevel(pet) >= 7
            && stone.Quantity >= RequireStone
            && soul.Quantity >= RequireSoul;
        Player.Menus.Clear();
        if (ok)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng bậc");
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        FindItems(out Item? pet, out Item? stone, out Item? soul);
        if (pet is null || stone is null || soul is null || GetLevel(pet) < 7
            || stone.Quantity < RequireStone || soul.Quantity < RequireSoul)
        {
            Player.Service.SendThongBao("Vật phẩm không đủ");
            return;
        }
        var keptOptions = new List<ItemOption>();
        foreach (ItemOption op in pet.ItemOptions)
        {
            int id = op.Id;
            if (id != 72 && (id < 227 || id > 233))
            {
                keptOptions.Add(new ItemOption(id, op.Param));
            }
        }
        Player.RemoveItem(stone.IndexUI, RequireStone);
        Player.RemoveItem(soul.IndexUI, RequireSoul);

        if (Roll(SuccessRate, 100d))
        {
            Player.RemoveItem(pet.IndexUI, 1);
            var newPet = new Item((short)(pet.Id + 4)) { Quantity = 1 };
            foreach (ItemOption op in keptOptions)
            {
                newPet.ItemOptions.Add(op);
            }
            Player.AddItem(newPet);
            Result(5, newPet.Template.IconId);
        }
        else
        {
            Result(3);
        }
        Update();
    }
}
