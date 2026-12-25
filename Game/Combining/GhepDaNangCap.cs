// ============================================================================
// Tệp: GhepDaNangCap.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ ghép 4 viên đá nâng cấp cùng cấp thành 1 viên đá nâng cấp cấp cao hơn.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ ghép đá nâng cấp.</summary>
public sealed class GhepDaNangCap : Combine
{
    public GhepDaNangCap(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 7 viên đá nâng cấp cùng level\n"
            + "Sau đó chọn 'Làm phép'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho 7 viên Đá nâng cấp\n"
            + "thành 1 viên Đá nâng cấp có cấp cao hơn";
    }

    public override void Confirm()
    {
        Item? item = ItemCombine.Count == 1 ? GetSelectedItem(ItemCombine[0]) : null;
        if (item is null || item.Id < 2199 || item.Id > 2204)
        {
            Player.Service.DialogMessage("Cần 4 viên Đá nâng cấp cùng cấp");
            return;
        }
        string name1 = item.Template.Name;
        string name2 = ServerData.Current?.GetItemTemplate(item.Id + 1)?.Name ?? name1;
        string receive = "|2|Con có muốn biến 4 " + name1 + " thành\n1 viên " + name2;
        string require = "Cần 4 " + name1;
        bool error = false;
        if (item.Quantity < 4)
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
        if (item is null || item.Id < 2199 || item.Id > 2204)
        {
            Player.Service.DialogMessage("Cần 4 viên Đá nâng cấp cùng cấp");
            return;
        }
        Player.RemoveItem(item.IndexUI, 4);
        var itemResult = new Item((short)(item.Id + 1)) { Quantity = 1 };
        Result(5, itemResult.Template.IconId);
        Player.AddItem(itemResult);
        Update();
    }
}
