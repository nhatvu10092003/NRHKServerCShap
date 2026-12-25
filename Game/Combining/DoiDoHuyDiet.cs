// ============================================================================
// Tệp: DoiDoHuyDiet.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ đổi trang bị Thần Linh thành trang bị Hủy Diệt với chi phí 500 triệu vàng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ đổi đồ Hủy Diệt.</summary>
public sealed class DoiDoHuyDiet : Combine
{
    private const long GoldRequire = 500_000_000;

    public DoiDoHuyDiet(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 1 món đồ Thần Linh\n"
            + "Sau đó chọn 'Đổi Đồ'";
        Info2 = "Ta sẽ phù phép\n"
            + "Biến đồ Thần Linh thành Đồ hủy diệt";
    }

    private static short GetTempId(Item item)
    {
        int[] ao = { 650, 652, 654 };
        int[] quan = { 651, 653, 655 };
        int[] gang = { 657, 659, 661 };
        int[] giay = { 658, 660, 662 };
        int gender = item.Template.Gender;
        if (gender < 0 || gender > 2)
        {
            gender = 0;
        }
        switch (item.Template.Type)
        {
            case 0: return (short)ao[gender];
            case 1: return (short)quan[gender];
            case 2: return (short)gang[gender];
            case 3: return (short)giay[gender];
            case 4: return 656;
            default: return -1;
        }
    }

    public override void Confirm()
    {
        if (ItemCombine.Count != 1)
        {
            Player.Service.DialogMessage("Số lượng trang bị không hợp lệ");
            return;
        }
        Item? item = GetSelectedItem(ItemCombine[0]);
        if (item is null || item.Template.Type >= 5 || item.Template.Level != 13)
        {
            Player.Service.DialogMessage("Vật phẩm không hợp lệ");
            return;
        }
        if (IsDoKH(item))
        {
            Player.Service.DialogMessage("Không thể cường hóa đồ Thần Linh Kích Hoạt");
            return;
        }
        string info = "Sau khi cường hóa, sẽ nhận được 1 trang bị Hủy Diệt ";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Đồng ý\n500tr vàng");
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count != 1)
        {
            Player.Service.DialogMessage("Số lượng trang bị không hợp lệ");
            return;
        }
        Item? item = GetSelectedItem(ItemCombine[0]);
        if (item is null || item.Template.Type >= 5 || item.Template.Level != 13)
        {
            Player.Service.DialogMessage("Vật phẩm không hợp lệ");
            return;
        }
        if (IsDoTLKH(item))
        {
            Player.Service.DialogMessage("Không thể cường hóa đồ Thần Linh Kích Hoạt");
            return;
        }
        if (Player.Gold < GoldRequire)
        {
            Player.Service.SendThongBao("Bạn không đủ vàng");
            return;
        }
        Player.AddGold(-GoldRequire);
        int index = ItemCombine[0];
        var newItem = new Item(GetTempId(item)) { Quantity = 1 };
        newItem.SetDefaultOptions();
        int[] optionBonus = { 77, 103, 50, newItem.Template.Gender == 2 ? 94 : 5 };
        AddOption(newItem, new ItemOption(optionBonus[Utils.Utils.NextInt(optionBonus.Length)], NextIntRange(1, 5)));
        AddOption(newItem, new ItemOption(30, 0));
        newItem.IndexUI = index;
        Player.ItemBag[index] = newItem;
        Player.Service.RefreshItem(1, newItem);
        Update();
        Result(2);
    }
}
