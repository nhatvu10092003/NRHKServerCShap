// ============================================================================
// Tệp: MabuEggService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý trứng Mabư: tạo trứng, đếm ngược thời gian nở, gửi gói tin
//            trạng thái, lưu/đọc bảng nr_mabu_egg, hủy trứng và mở trứng thành đệ tử.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Trạng thái trứng Mabư của nhân vật.</summary>
public sealed class MabuEggState
{
    public int PlayerId { get; set; }
    public long LastTimeCreate { get; set; }
    public long TimeDone { get; set; }

    public int GetSecondDone()
    {
        long remain = LastTimeCreate + TimeDone - JavaTime.CurrentTimeMillis();
        int seconds = (int)(remain / 1000);
        return seconds > 0 ? seconds : 0;
    }
}

/// <summary>Nghiệp vụ trứng Mabư theo đúng luồng máy chủ gốc.</summary>
public static class MabuEggService
{
    private const short MabuEggItemId = 50;

    /// <summary>Tạo trứng mới cho nhân vật, gửi gói tin và lưu vào cơ sở dữ liệu.</summary>
    public static void Create(Player player)
    {
        long currentTime = JavaTime.CurrentTimeMillis();
        var target = new DateTimeOffset(2025, 8, 2, 19, 0, 0, TimeSpan.FromHours(7));
        long timeUntilTarget = target.ToUnixTimeMilliseconds() - currentTime;
        long timeDone = timeUntilTarget < 0 ? 10000L : timeUntilTarget;
        player.MabuEgg = new MabuEggState
        {
            PlayerId = player.Id,
            LastTimeCreate = currentTime,
            TimeDone = timeDone
        };
        Send(player);
        Save(player);
    }

    /// <summary>Gửi gói DUAHAU hiển thị đồng hồ đếm ngược trứng Mabư.</summary>
    public static void Send(Player player)
    {
        MabuEggState? egg = player.MabuEgg;
        if (egg is null)
        {
            return;
        }
        using var message = new Message(Command.DUAHAU);
        var writer = message.Writer;
        writer.WriteShort(MabuEggItemId);
        writer.WriteByte(1);
        writer.WriteShort(4664);
        writer.WriteByte(0);
        writer.WriteInt(egg.GetSecondDone());
        writer.Flush();
        player.Service.SendMessage(message);
    }

    /// <summary>Nạp trứng Mabư của nhân vật từ bảng nr_mabu_egg.</summary>
    public static MabuEggState? Load(Player player)
    {
        try
        {
            var row = Database.Database.QueryFirst(
                "SELECT * FROM nr_mabu_egg WHERE player_id = @player_id ORDER BY id LIMIT 1",
                Database.Database.Param("@player_id", player.Id));
            if (row is null)
            {
                return null;
            }
            return new MabuEggState
            {
                PlayerId = UserData.ToInt(row.GetValueOrDefault("player_id")),
                LastTimeCreate = UserData.ToLong(row.GetValueOrDefault("last_time_create")),
                TimeDone = UserData.ToLong(row.GetValueOrDefault("time_done"))
            };
        }
        catch (Exception ex)
        {
            Log.Error("MabuEggService.Load", ex);
            return null;
        }
    }

    /// <summary>Lưu trạng thái trứng hiện tại vào bảng nr_mabu_egg.</summary>
    public static void Save(Player player)
    {
        MabuEggState? egg = player.MabuEgg;
        if (egg is null)
        {
            return;
        }
        try
        {
            var existing = Database.Database.QueryFirst(
                "SELECT id FROM nr_mabu_egg WHERE player_id = @player_id ORDER BY id LIMIT 1",
                Database.Database.Param("@player_id", player.Id));
            if (existing is not null)
            {
                Database.Database.Execute(
                    "UPDATE nr_mabu_egg SET last_time_create = @last_time_create, time_done = @time_done WHERE id = @id",
                    Database.Database.Param("@last_time_create", egg.LastTimeCreate),
                    Database.Database.Param("@time_done", egg.TimeDone),
                    Database.Database.Param("@id", UserData.ToInt(existing.GetValueOrDefault("id"))));
            }
            else
            {
                Database.Database.Execute(
                    "INSERT INTO nr_mabu_egg (player_id, last_time_create, time_done) VALUES (@player_id, @last_time_create, @time_done)",
                    Database.Database.Param("@player_id", player.Id),
                    Database.Database.Param("@last_time_create", egg.LastTimeCreate),
                    Database.Database.Param("@time_done", egg.TimeDone));
            }
        }
        catch (Exception ex)
        {
            Log.Error("MabuEggService.Save", ex);
        }
    }

    /// <summary>Xóa trứng khỏi cơ sở dữ liệu và gửi gói hiệu ứng MABU cho máy khách.</summary>
    public static void Destroy(Player player)
    {
        try
        {
            using (var message = new Message(Command.MABU))
            {
                message.Writer.WriteByte(101);
                message.Writer.Flush();
                player.Service.SendMessage(message);
            }
        }
        catch (Exception ex)
        {
            Log.Error("MabuEggService.Destroy packet", ex);
        }
        Delete(player);
        player.MabuEgg = null;
    }

    /// <summary>Xóa bản ghi trứng của nhân vật trong bảng nr_mabu_egg.</summary>
    public static void Delete(Player player)
    {
        try
        {
            Database.Database.Execute(
                "DELETE FROM nr_mabu_egg WHERE player_id = @player_id",
                Database.Database.Param("@player_id", player.Id));
        }
        catch (Exception ex)
        {
            Log.Error("MabuEggService.Delete", ex);
        }
    }

    /// <summary>Mở trứng: kiểm tra trang bị đệ tử, hủy trứng, chờ 3 giây rồi về nhà và tạo đệ tử.</summary>
    public static async void Open(Player player, int gender)
    {
        if (player.MabuEgg is null)
        {
            return;
        }
        if (DiscipleService.HasDiscipleEquipment(player))
        {
            player.Service.DialogMessage("Hãy tháo trang bị của đệ tử");
            return;
        }
        try
        {
            await Task.Delay(100);
            Destroy(player);
            await Task.Delay(3000);
            if (!player.IsOnline)
            {
                return;
            }
            player.TeleportToMap(player.Gender * 7, 100, 336);
            if (player.MyDisciple is not null || DiscipleService.LoadDisciple(player.Id) is not null)
            {
                DiscipleService.DeleteDisciple(player);
            }
            DiscipleService.CreateMabuDisciple(player);
            player.Service.SendPetInfoType(2);
            if (player.MyDisciple is { IsDisciple: true } mabu)
            {
                DiscipleBotService.LeaveBotZone(mabu);
            }
            player.MabuEgg = null;
        }
        catch (Exception ex)
        {
            Log.Error("MabuEggService.Open", ex);
        }
    }

    /// <summary>Xử lý lựa chọn menu mở/hủy trứng (mã 1185, 1186).</summary>
    public static bool HandleMenu(Player player, int key)
    {
        switch (key)
        {
            case 1185:
                Open(player, 0);
                return true;
            case 1186:
                if (player.MabuEgg is not null)
                {
                    Destroy(player);
                }
                return true;
            default:
                return false;
        }
    }

    /// <summary>Gửi lại gói trứng mỗi giây khi nhân vật đang ở nhà theo hệ.</summary>
    public static void Tick(Player player, long now)
    {
        if (player.MabuEgg is null || player.IsBot)
        {
            return;
        }
        if (player.Zone is null || player.Zone.MapId != 21 + player.Gender)
        {
            return;
        }
        Send(player);
    }

    /// <summary>Lưu trứng khi nhân vật lưu dữ liệu.</summary>
    public static void SaveIfPresent(Player player)
    {
        if (player.MabuEgg is not null)
        {
            Save(player);
        }
    }
}
