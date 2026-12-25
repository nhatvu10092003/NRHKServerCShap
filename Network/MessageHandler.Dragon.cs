// ============================================================================
// Tệp: MessageHandler.Dragon.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối lệnh CALL_DRAGON và chuyển tiếp các khóa menu hộp thoại Rồng Thần tới CallDragonService.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    /// <summary>
    /// Xử lý lệnh thuộc tính năng gọi Rồng Thần. CALL_DRAGON chỉ là lệnh máy chủ gửi
    /// xuống máy khách nên nếu máy khách gửi lên thì bỏ qua và trả về true.
    /// </summary>
    public bool HandleDragonCommand(Message message, byte command)
    {
        if (message is null)
        {
            return false;
        }
        return command == Command.CALL_DRAGON;
    }

    /// <summary>
    /// Chuyển tiếp khóa menu của Rồng Thần (20000/20001/20002/20004/20006/20008) tới
    /// CallDragonService; gọi trước switch trong NpcMenuService.Confirm để xử lý trước.
    /// </summary>
    public static bool HandleMenuKey(Player player, int key, object? payload)
    {
        return CallDragonService.HandleMenu(player, key, payload);
    }
}
