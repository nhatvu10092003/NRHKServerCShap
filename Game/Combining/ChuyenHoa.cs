// ============================================================================
// Tệp: ChuyenHoa.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ chuyển hóa trang bị (chỉ mở tab hướng dẫn theo thiết kế hiện hành).
// ============================================================================

using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ chuyển hóa trang bị.</summary>
public sealed class ChuyenHoa : Combine
{
    public const byte BangVang = 0;
    public const byte BangNgoc = 1;

    public ChuyenHoa(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn trang bị gốc\n"
            + "(Áo,quần,găng,giày hoặc rada)\n"
            + "từ cấp [+4] trở lên\n"
            + "Chọn tiếp trang bị mới\n"
            + "chưa nâng cấp cần nhập thể\n"
            + "sau đó chọn 'Nâng cấp'";
        Info2 = "Lưu ý trang bị mới phải hơn trang bị gốc 1 bậc";
    }

    public byte Type { get; set; } = BangVang;

    public override void Confirm()
    {
    }

    public override void DoCombine()
    {
    }
}
