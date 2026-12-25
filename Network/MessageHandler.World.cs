// ============================================================================
// Tệp: MessageHandler.World.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối các lệnh mạng thuộc thế giới và di chuyển (đổi bản đồ, đổi khu
//            vực, di chuyển, kiểm tra di chuyển, dịch chuyển tới người chơi, tàu vũ trụ,
//            mở bảng khu vực, cập nhật chú thích bản đồ) tới phần xử lý của Player/Service.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    public bool HandleWorldCommand(Message message, byte command)
    {
        if (!IsWorldCommand(command))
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
            FastDataInputStream reader = message.Reader;
            switch (command)
            {
                case Command.MAP_CHANGE:
                    if (player.Zone is not null)
                    {
                        player.RequestChangeMap();
                    }
                    break;
                case Command.MAP_OFFLINE:
                    player.MapOffline();
                    break;
                case Command.MAP_TRASPORT:
                    if (player.Zone is not null)
                    {
                        player.MapTransport(message);
                    }
                    break;
                case Command.FINISH_LOADMAP:
                    if (player.Zone is not null)
                    {
                        player.FinishLoadMap();
                    }
                    break;
                case Command.ZONE_CHANGE:
                    if (player.Zone is not null)
                    {
                        player.RequestChangeZone(message);
                    }
                    break;
                case Command.PLAYER_MOVE:
                    if (player.Zone is not null)
                    {
                        player.Move(message);
                    }
                    break;
                case Command.CHECK_MOVE:
                    if (player.Zone is not null)
                    {
                        player.CheckMove(message);
                    }
                    break;
                case Command.GOTO_PLAYER:
                    if (player.Zone is not null)
                    {
                        player.GotoPlayer(message);
                    }
                    break;
                case Command.OPEN_UI_ZONE:
                    if (player.Zone is not null)
                    {
                        player.Service.OpenUIZone();
                    }
                    break;
                case Command.TRANSPORT:
                    player.TransportNow();
                    break;
                case Command.UPDATE_CAPTION:
                    if (reader.Available >= 1)
                    {
                        player.Service.UpdateCaption(reader.ReadByte());
                    }
                    break;
            }
            return true;
        }
        catch (EndOfStreamException)
        {
            return true;
        }
        catch (Exception ex)
        {
            Log.Error($"MessageHandler.HandleWorldCommand cmd={command}", ex);
            return true;
        }
    }

    private static bool IsWorldCommand(byte command)
    {
        switch (command)
        {
            case Command.MAP_CHANGE:
            case Command.MAP_OFFLINE:
            case Command.MAP_TRASPORT:
            case Command.FINISH_LOADMAP:
            case Command.ZONE_CHANGE:
            case Command.PLAYER_MOVE:
            case Command.CHECK_MOVE:
            case Command.GOTO_PLAYER:
            case Command.OPEN_UI_ZONE:
            case Command.TRANSPORT:
            case Command.UPDATE_CAPTION:
                return true;
            default:
                return false;
        }
    }
}
