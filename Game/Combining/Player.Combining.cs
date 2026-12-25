// ============================================================================
// Tệp: Player.Combining.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Bổ sung trạng thái nghiệp vụ ghép vật phẩm đang mở cho lớp Player.
// ============================================================================

using NgocRongHoanKy.Game.Combining;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    /// <summary>Nghiệp vụ ghép vật phẩm đang hoạt động của người chơi (nếu có).</summary>
    internal Combine? CombineState { get; set; }

    internal void ResetCombineState()
    {
        CombineState = null;
    }
}
