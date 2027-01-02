// ============================================================================
// Tệp: ItemTemplate.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mẫu vật phẩm (bảng nr_item) gồm thuộc tính hiển thị, yêu cầu sức mạnh,
//            giá bán, hình ảnh và các chỉ số mặc định của trang bị.
// ============================================================================

using NgocRongHoanKy.Constants;

namespace NgocRongHoanKy.Game.Items;

public sealed class ItemTemplate
{
    private static readonly HashSet<int> StackableTypes = new() { 12, 14, 6, 7, 8, 15, 29, 30 };
    private static readonly HashSet<int> StackableIds = new()
    {
        457, 193, 211, 361, 521, 400, 401, 402, 403, 404, 759, 342, 343, 344, 345
    };

    public short Id { get; set; }
    public int Type { get; set; }
    public int Gender { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public byte Level { get; set; }
    public long Require { get; set; }
    public int ResalePrice { get; set; } = -1;
    public int BuyGem { get; set; }
    public short IconId { get; set; }
    public short Part { get; set; }
    public bool IsUpToUpFlag { get; set; }
    public int Head { get; set; } = -1;
    public int Body { get; set; } = -1;
    public int Leg { get; set; } = -1;
    public int MountId { get; set; } = -1;
    public bool Lock { get; set; }
    public List<ItemOption> Options { get; set; } = new();

    public bool IsUpToUp() => IsUpToUpFlag || StackableTypes.Contains(Type) || StackableIds.Contains(Id);

    public bool IsDeTu()
    {
        // Bản Java có nhánh đầu trả về false cho 547/548 nhưng nhánh sau vẫn trả true.
        if (Id == ItemNames.CAI_TRANG_BAT_GIOI || Id == ItemNames.CAI_TRANG_TON_NGO_KHONG_DT)
        {
            return true;
        }
        return Id == ItemNames.CAI_TRANG_BAT_GIOI
            || Id == ItemNames.CAI_TRANG_TON_NGO_KHONG_DT
            || Id == ItemNames.CAI_TRANG_UUB
            || Id == 2254
            || Type == 36
            || Id == ItemNames.HO_MAP_VANG_942
            || Id == ItemNames.NGOC_THAN_LONG;
    }

    public bool IsSuPhu() => Id == ItemNames.CAI_TRANG_TON_NGO_KHONG_TD
        || Id == ItemNames.CAI_TRANG_TON_NGO_KHONG_NM
        || Id == ItemNames.CAI_TRANG_TON_NGO_KHONG_XD;

    public bool IsAoThanLinh() => Id == ItemNames.AO_THAN_LINH || Id == ItemNames.AO_THAN_NAMEC || Id == ItemNames.AO_THAN_XAYDA;
    public bool IsQuanThanLinh() => Id == ItemNames.QUAN_THAN_LINH || Id == ItemNames.QUAN_THAN_NAMEC || Id == ItemNames.QUAN_THAN_XAYDA;
    public bool IsGangThanLinh() => Id == ItemNames.GANG_THAN_LINH || Id == ItemNames.GANG_THAN_NAMEC || Id == ItemNames.GANG_THAN_XAYDA;
    public bool IsGiayThanLinh() => Id == ItemNames.GIAY_THAN_LINH || Id == ItemNames.GIAY_THAN_NAMEC || Id == ItemNames.GIAY_THAN_XAYDA;
    public bool IsNhanThanLinh() => Id == ItemNames.NHAN_THAN_LINH;
    public bool IsThanLinh() => IsAoThanLinh() || IsQuanThanLinh() || IsGangThanLinh() || IsGiayThanLinh() || IsNhanThanLinh();

    public bool IsAoHuyDiet() => Id == ItemNames.AO_HUY_DIET_TD || Id == ItemNames.AO_HUY_DIET_NM || Id == ItemNames.AO_HUY_DIET_XD;
    public bool IsQuanHuyDiet() => Id == ItemNames.QUAN_HUY_DIET_TD || Id == ItemNames.QUAN_HUY_DIET_NM || Id == ItemNames.QUAN_HUY_DIET_XD;
    public bool IsGangHuyDiet() => Id == ItemNames.GANG_HUY_DIET_TD || Id == ItemNames.GANG_HUY_DIET_NM || Id == ItemNames.GANG_HUY_DIET_XD;
    public bool IsGiayHuyDiet() => Id == ItemNames.GIAY_HUY_DIET_TD || Id == ItemNames.GIAY_HUY_DIET_NM || Id == ItemNames.GIAY_HUY_DIET_XD;
    public bool IsNhanHuyDiet() => Id == ItemNames.NHAN_HUY_DIET;
    public bool IsHuyDiet() => IsAoHuyDiet() || IsQuanHuyDiet() || IsGangHuyDiet() || IsGiayHuyDiet() || IsNhanHuyDiet();

    public bool IsFood() => Id == ItemNames.BANH_PUDDING || Id == ItemNames.XUC_XICH || Id == ItemNames.KEM_DAU
        || Id == ItemNames.MI_LY || Id == ItemNames.SUSHI;
}
