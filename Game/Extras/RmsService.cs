// ============================================================================
// Tệp: RmsService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lưu và tải dữ liệu RMS (bộ nhớ đệm phía máy khách) theo từng nhân vật
//            thông qua bảng nr_player_rms, phục vụ các lệnh SAVE_RMS và LOAD_RMS.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

public static class RmsService
{
    private const int MaxKeyLength = 128;
    private const int MaxDataLength = 512 * 1024;
    private static readonly object Sync = new();
    private static bool _tableReady;

    private static void EnsureTable()
    {
        if (_tableReady)
        {
            return;
        }
        lock (Sync)
        {
            if (_tableReady)
            {
                return;
            }
            Database.Database.Execute(
                "CREATE TABLE IF NOT EXISTS `nr_player_rms` ("
                + "`player_id` int NOT NULL, "
                + "`rms_key` varchar(128) NOT NULL, "
                + "`data` longblob NOT NULL, "
                + "PRIMARY KEY (`player_id`, `rms_key`)"
                + ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4");
            _tableReady = true;
        }
    }

    public static void HandleServerData(Player player, Message message)
    {
        if (player is null || message is null)
        {
            return;
        }
        try
        {
            var reader = message.Reader;
            if (reader.Available < 1)
            {
                return;
            }
            byte action = reader.ReadByte();
            if (action != 1 || reader.Available < 4)
            {
                return;
            }
            int id = reader.ReadInt();
            if (id < 0 || reader.Available < 2)
            {
                return;
            }
            int length = reader.ReadUnsignedShort();
            if (length <= 0 || length > MaxDataLength || reader.Available < length)
            {
                return;
            }
            byte[] data = new byte[length];
            reader.ReadFully(data);
            string key = "server_" + id;
            if (key.Length > MaxKeyLength)
            {
                return;
            }
            EnsureTable();
            Database.Database.Execute(
                "INSERT INTO `nr_player_rms` (`player_id`, `rms_key`, `data`) VALUES (@player_id, @rms_key, @data) "
                + "ON DUPLICATE KEY UPDATE `data` = VALUES(`data`)",
                Database.Database.Param("@player_id", player.Id),
                Database.Database.Param("@rms_key", key),
                Database.Database.Param("@data", data));
        }
        catch (Exception ex)
        {
            Log.Error("RmsService.HandleServerData", ex);
        }
    }

    public static void Save(Player player, FastDataInputStream reader)
    {
        if (player is null || reader.Available <= 0)
        {
            return;
        }
        string key = reader.ReadUTF() ?? string.Empty;
        if (reader.Available < 4)
        {
            return;
        }
        int length = reader.ReadInt();
        if (length < 0 || length > MaxDataLength)
        {
            return;
        }
        if (reader.Available < length)
        {
            length = reader.Available;
        }
        byte[] data = new byte[length];
        if (length > 0)
        {
            reader.ReadFully(data);
        }
        if (string.IsNullOrEmpty(key) || key.Length > MaxKeyLength)
        {
            return;
        }
        try
        {
            EnsureTable();
            Database.Database.Execute(
                "INSERT INTO `nr_player_rms` (`player_id`, `rms_key`, `data`) VALUES (@player_id, @rms_key, @data) "
                + "ON DUPLICATE KEY UPDATE `data` = VALUES(`data`)",
                Database.Database.Param("@player_id", player.Id),
                Database.Database.Param("@rms_key", key),
                Database.Database.Param("@data", data));
        }
        catch (Exception ex)
        {
            Log.Error("RmsService.Save", ex);
        }
    }

    public static void Load(Player player, FastDataInputStream reader)
    {
        if (player is null || reader.Available <= 0)
        {
            return;
        }
        string key = reader.ReadUTF() ?? string.Empty;
        if (string.IsNullOrEmpty(key) || key.Length > MaxKeyLength)
        {
            return;
        }
        byte[] data = Array.Empty<byte>();
        try
        {
            EnsureTable();
            var row = Database.Database.QueryFirst(
                "SELECT `data` FROM `nr_player_rms` WHERE `player_id` = @player_id AND `rms_key` = @rms_key",
                Database.Database.Param("@player_id", player.Id),
                Database.Database.Param("@rms_key", key));
            if (row is not null && row.GetValueOrDefault("data") is byte[] bytes)
            {
                data = bytes;
            }
        }
        catch (Exception ex)
        {
            Log.Error("RmsService.Load", ex);
        }
        using var message = Service.MessageSubCommand(Command.LOAD_RMS);
        if (message is null)
        {
            return;
        }
        message.Writer.WriteUTF(key);
        message.Writer.WriteInt(data.Length);
        if (data.Length > 0)
        {
            message.Writer.Write(data);
        }
        message.Writer.Flush();
        player.Service.SendMessage(message);
    }

    public static void ClearPlayer(Player player)
    {
        if (player is null)
        {
            return;
        }
        try
        {
            EnsureTable();
            Database.Database.Execute(
                "DELETE FROM `nr_player_rms` WHERE `player_id` = @player_id",
                Database.Database.Param("@player_id", player.Id));
        }
        catch (Exception ex)
        {
            Log.Error("RmsService.ClearPlayer", ex);
        }
    }
}
