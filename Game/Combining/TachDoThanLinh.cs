// ============================================================================
// Tệp: TachDoThanLinh.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ tách trang bị Thần Linh thành 1 viên đá nâng cấp Level 3.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ tách đồ Thần Linh.</summary>
public sealed class TachDoThanLinh : Combine
{
    public TachDoThanLinh(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 1 món đồ Thần Linh\n"
            + "Sau đó chọn 'Tách Đồ'";
        Info2 = "Ta sẽ phù phép\n"
            + "Biến đồ Thần Linh thành Đá nâng cấp";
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
        string info = "Sau khi đồng ý, sẽ nhận được 1 viên Đá nâng cấp Level 3 ";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Đồng ý");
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
        Player.RemoveItem(item.IndexUI, 1);
        var stone = new Item(2201) { Quantity = 1 };
        stone.SetDefaultOptions();
        Player.AddItem(stone);
        Result(5, stone.Template.IconId);
        Update();
    }
}
