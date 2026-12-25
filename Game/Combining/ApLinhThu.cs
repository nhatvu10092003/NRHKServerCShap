// ============================================================================
// Tệp: ApLinhThu.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ ấp Quả trứng linh thú bằng Hồn linh thú để nhận được linh thú ngẫu nhiên.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ ấp trứng linh thú.</summary>
public sealed class ApLinhThu : Combine
{
    private const int RequireSoul = 200;
    private static readonly int[] PetIds = { ItemNames.DREAMLET, ItemNames.FIRENIX, ItemNames.BONG_BAY, ItemNames.GHOST };
    private static readonly int[] OptionIds = { 77, 103, 50, 95, 96 };

    public ApLinhThu(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn Quả trứng linh thú\n"
            + $"và {RequireSoul} Hồn linh thú\n"
            + "Sau đó chọn 'Ấp'";
        Info2 = "Ta sẽ ấp trứng giúp ngươi";
    }

    private void FindItems(out Item? egg, out Item? soul)
    {
        egg = null;
        soul = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Id == ItemNames.QUA_TRUNG_LINH_THU)
            {
                egg = item;
            }
            else if (item.Template.Id == ItemNames.HON_LINH_THU)
            {
                soul = item;
            }
        }
    }

    public override void Confirm()
    {
        FindItems(out Item? egg, out Item? soul);
        string info = $"Cần 1 Quả trứng linh thú và {RequireSoul} Hồn linh thú";
        bool ok = egg is not null && egg.Quantity >= 1
            && soul is not null && soul.Quantity >= RequireSoul;
        Player.Menus.Clear();
        if (ok)
        {
            AddMenu(CommandMenu.COMBINE, "Ấp");
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        FindItems(out Item? egg, out Item? soul);
        if (egg is null || soul is null || soul.Quantity < RequireSoul)
        {
            Player.Service.SendThongBao("Vật phẩm không đủ");
            return;
        }
        Player.RemoveItem(egg.IndexUI, 1);
        Player.RemoveItem(soul.IndexUI, RequireSoul);

        int petId = PetIds[Utils.Utils.NextInt(PetIds.Length)];
        var pet = new Item((short)petId) { Quantity = 1 };
        foreach (int optId in OptionIds)
        {
            int param = NextIntRange(1, 10);
            pet.ItemOptions.Add(new ItemOption(optId, param));
        }
        Result(5, pet.Template.IconId);
        Player.AddItem(pet);
        Update();
    }
}
