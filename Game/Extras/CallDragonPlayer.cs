// ============================================================================
// Tệp: CallDragonPlayer.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Bổ sung trạng thái gọi Rồng Thần và Ngọc Rồng Namek đang mang theo cho lớp Player.
// ============================================================================

using NgocRongHoanKy.Game.Extras;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    /// <summary>Lượt gọi Rồng Thần đang diễn ra của nhân vật (null khi không có).</summary>
    public CallDragonState? CallDragon { get; set; }

    /// <summary>
    /// Mã Ngọc Rồng Namek đang mang trên người (353..359), -1 nếu không mang viên nào.
    /// Hệ thống nhặt/trả Ngọc Rồng Namek trên bản đồ gán giá trị này khi nhân vật nhặt ngọc;
    /// mang Ngọc Rồng Namek 1 sao (353) tại làng Mori sẽ gọi được Rồng Thần Namek.
    /// </summary>
    public short NamekDragonBallId { get; set; } = -1;
}
