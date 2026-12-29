// ============================================================================
// Tệp: QuaySoService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý yêu cầu lấy số dự thưởng của người chơi (QUAYSO) và gửi lại
//            số hiện tại theo đúng giao thức máy khách.
// ============================================================================

using System.Collections.Concurrent;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;

namespace NgocRongHoanKy.Game.Minigames;

public static class QuaySoService
{
    private static readonly ConcurrentDictionary<int, string> Numbers = new();

    public static void HandleRequest(Player player)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        string number = Numbers.GetOrAdd(player.Id, _ => GenerateNumber());
        using var message = new Message(Command.QUAYSO);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteUTF(number);
        writer.Flush();
        player.Service.SendMessage(message);
    }

    private static string GenerateNumber()
    {
        int value = Utils.Utils.NextInt(100000, 1000000);
        return value.ToString();
    }
}
