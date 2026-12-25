// ============================================================================
// Tệp: NhapNgoc.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ nhập 7 viên Ngọc Rồng cùng sao thành 1 viên Ngọc Rồng cấp cao hơn.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nhập Ngọc Rồng.</summary>
public sealed class NhapNgoc : Combine
{
    public NhapNgoc(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 7 viên ngọc cùng sao\n"
            + "Sau đó chọn 'Làm phép'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho 7 viên Ngọc Rồng\n"
            + "thành 1 viên Ngọc Rồng cấp cao";
    }

    public override void Confirm()
    {
        Item? item = ItemCombine.Count == 1 ? GetSelectedItem(ItemCombine[0]) : null;
        if (item is null || item.Id <= 14 || item.Id > 20)
        {
            Player.Service.DialogMessage("Cần 7 viên Ngọc Rồng từ 2 sao trở lên");
            return;
        }
        string name1 = item.Template.Name;
        string name2 = ServerData.Current?.GetItemTemplate(item.Id - 1)?.Name ?? name1;
        string receive = "|2|Con có muốn biến 7 " + name1 + " thành\n1 viên " + name2;
        string require = "Cần 7 " + name1;
        bool error = false;
        if (item.Quantity < 7)
        {
            require = "|7|" + require;
            error = true;
        }
        else
        {
            require = "|1|" + require;
        }
        string info = receive + "\n" + require;
        Player.Menus.Clear();
        if (!error)
        {
            AddMenu(CommandMenu.COMBINE, "Làm phép");
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        Item? item = ItemCombine.Count == 1 ? GetSelectedItem(ItemCombine[0]) : null;
        if (item is null || item.Id <= 14 || item.Id > 20)
        {
            Player.Service.DialogMessage("Cần 7 viên Ngọc Rồng từ 2 sao trở lên");
            return;
        }
        Player.RemoveItem(item.IndexUI, 7);
        var itemResult = new Item((short)(item.Id - 1)) { Quantity = 1 };
        Result(5, itemResult.Template.IconId);
        Player.AddItem(itemResult);
        Update();
    }
}
