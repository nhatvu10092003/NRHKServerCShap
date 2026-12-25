// ============================================================================
// Tệp: ItemOptionTemplate.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mẫu chỉ số vật phẩm (bảng nr_item_option_template) gồm mã, tên và nhóm
//            chỉ số dùng để hiển thị mô tả thuộc tính trong giao thức máy chủ.
// ============================================================================

namespace NgocRongHoanKy.Game.Items;

public sealed class ItemOptionTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }
}
