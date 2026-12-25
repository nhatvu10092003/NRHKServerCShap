// ============================================================================
// Tệp: MessageHandler.Combining.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối lệnh COMBINNE từ máy khách tới nghiệp vụ ghép vật phẩm đang mở của người chơi.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combining;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    /// <summary>
    /// Xử lý lệnh COMBINNE (chọn vật phẩm để ghép). Trả về false nếu lệnh không thuộc
    /// phạm vi xử lý để vòng điều phối chung tiếp tục với các nhánh khác.
    /// </summary>
    public bool HandleCombiningCommand(Message message, byte command)
    {
        if (command != Command.COMBINNE)
        {
            return false;
        }
        if (message is null || _session.User is null)
        {
            return true;
        }
        Player? player = _player ?? _session.Player;
        if (player is null)
        {
            return true;
        }
        try
        {
            if (player.IsDead() || player.IsTrading)
            {
                return true;
            }
            Combine? combine = player.CombineState;
            if (combine is null)
            {
                return true;
            }
            FastDataInputStream reader = message.Reader;
            byte action = reader.ReadByte();
            if (action == 1)
            {
                var items = new List<byte>();
                int size = reader.ReadByte();
                for (int i = 0; i < size; i++)
                {
                    int index = reader.ReadByte();
                    if (index < 0 || index >= player.ItemBag.Length)
                    {
                        continue;
                    }
                    if (player.ItemBag[index] is not null && !items.Contains((byte)index))
                    {
                        items.Add((byte)index);
                    }
                }
                combine.SetItemCombine(items);
                combine.Confirm();
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("MessageHandler.HandleCombiningCommand", ex);
        }
        return true;
    }
}
