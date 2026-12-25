// ============================================================================
// Tệp: TachVatPham.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ tách đeo lưng Ngọc Rồng hoặc Hào Quang Ám Lang vĩnh viễn thành mảnh đeo lưng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ tách vật phẩm đeo lưng/hào quang thành mảnh.</summary>
public sealed class TachVatPham : Combine
{
    private const int DeoLungNgocRongId = 2228;
    private const int HaoQuangAmLangId = 2230;
    private const int ManhDeoLungId = 2227;
    private const int HanSuDungOptionId = 93;

    public TachVatPham(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 1 Đeo lưng Ngọc rồng hoặc Hào Quang Ám Lang vĩnh viễn\n"
            + "Sau đó chọn 'Tách Đồ'";
        Info2 = "Ta sẽ phù phép\n"
            + "Biến cải trang thành mảnh đeo lưng";
    }

    private static bool IsValidItem(Item? item)
        => item is not null && (item.Template.Id == DeoLungNgocRongId || item.Template.Id == HaoQuangAmLangId);

    public override void Confirm()
    {
        if (ItemCombine.Count != 1)
        {
            Player.Service.DialogMessage("Số lượng trang bị không hợp lệ");
            return;
        }
        Item? item = GetSelectedItem(ItemCombine[0]);
        if (!IsValidItem(item) || item is null)
        {
            Player.Service.DialogMessage("Vật phẩm không hợp lệ");
            return;
        }
        if (HasOption(item, HanSuDungOptionId))
        {
            Player.Service.DialogMessage("Chỉ có thể tách cải trang vĩnh viễn");
            return;
        }
        string info = "Sau khi đồng ý, sẽ nhận được 1 Mảnh đeo lưng ";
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
        if (!IsValidItem(item) || item is null)
        {
            Player.Service.DialogMessage("Vật phẩm không hợp lệ");
            return;
        }
        if (HasOption(item, HanSuDungOptionId))
        {
            Player.Service.DialogMessage("Chỉ có thể tách cải trang vĩnh viễn");
            return;
        }
        Player.RemoveItem(item.IndexUI, 1);
        var fragment = new Item(ManhDeoLungId) { Quantity = 1 };
        fragment.SetDefaultOptions();
        Player.AddItem(fragment);
        Result(5, fragment.Template.IconId);
        Update();
    }
}
