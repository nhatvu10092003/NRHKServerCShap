// ============================================================================
// Tệp: XoaChiSoLinhThu.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ dùng Đá GALLERY để xóa toàn bộ chỉ số nâng cấp của Linh thú bậc 2.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ xóa chỉ số Linh thú bậc 2.</summary>
public sealed class XoaChiSoLinhThu : Combine
{
    private const int StoneId = ItemNames.DA_GALLERY;
    private static readonly int[] RemoveOptionIds = { 234, 235, 236, 107, 102 };
    private static readonly int[] StatOptionIds = { 234, 235, 236 };

    public XoaChiSoLinhThu(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn Linh thú bậc 2\n"
            + "và Đá GALLERY\n"
            + "Sau đó chọn 'Xóa chỉ số'";
        Info2 = "Ta sẽ xóa chỉ số linh thú giúp ngươi";
    }

    private void FindItems(out Item? pet, out Item? stone)
    {
        pet = null;
        stone = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Type == Item.TypePetBayBac2)
            {
                pet = item;
            }
            else if (item.Template.Id == StoneId)
            {
                stone = item;
            }
        }
    }

    private static bool HasStatOption(Item pet)
    {
        foreach (int id in StatOptionIds)
        {
            if (GetOption(pet, id) is not null)
            {
                return true;
            }
        }
        return false;
    }

    public override void Confirm()
    {
        FindItems(out Item? pet, out Item? stone);
        if (pet is null)
        {
            ShowCancel("Không tìm thấy Linh thú bậc 2");
            return;
        }
        if (stone is null)
        {
            ShowCancel("Không tìm thấy Đá gallery");
            return;
        }
        if (!HasStatOption(pet))
        {
            ShowCancel("Linh thú không có chỉ số cần xóa");
            return;
        }
        string info = "Cần Linh thú bậc 2 và Đá gallery";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Xóa chỉ số");
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        FindItems(out Item? pet, out Item? stone);
        if (pet is null || stone is null || stone.Quantity < 1 || !HasStatOption(pet))
        {
            Player.Service.SendThongBao("Vật phẩm không đủ hoặc không có chỉ số cần xóa");
            return;
        }
        Player.RemoveItem(stone.IndexUI, 1);
        foreach (int id in RemoveOptionIds)
        {
            int index = pet.ItemOptions.FindIndex(o => o.Id == id);
            if (index >= 0)
            {
                pet.ItemOptions.RemoveAt(index);
            }
        }
        Player.Service.RefreshItem(1, pet);
        Result(2);
        Update();
    }
}
