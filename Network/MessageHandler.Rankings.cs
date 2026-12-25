// ============================================================================
// Tệp: MessageHandler.Rankings.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Hàm hỗ trợ xử lý menu và gói tin bảng xếp hạng cho MessageHandler
// ============================================================================

using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Rankings;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    // Phía máy chủ không có lệnh máy khách riêng cho bảng xếp hạng:
    // Command.TOP chỉ được máy chủ gửi xuống máy khách trong TopService.Show,
    // còn thao tác xem bảng xếp hạng đi qua phím menu NPC.
    // Vì vậy phần này chỉ cung cấp hàm tĩnh để tầng menu/điều phối gọi vào.

    /// <summary>
    /// Chuyển tiếp phím menu NPC đến dịch vụ bảng xếp hạng.
    /// </summary>
    public static bool HandleRankingsMenu(Player player, int key) => TopService.HandleMenu(player, key);

    /// <summary>
    /// Gửi gói tin bảng xếp hạng theo loại chỉ định cho người chơi.
    /// </summary>
    public static void SendRankings(Player player, TopType type) => TopService.Show(player, type);
}
