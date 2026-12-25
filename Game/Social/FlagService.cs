// ============================================================================
// Tệp: FlagService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý nghiệp vụ đổi cờ hiệu nhân vật: xem danh sách cờ, đổi cờ theo
//            thời gian chờ và đồng bộ cờ mới tới những người chơi cùng khu vực.
// ============================================================================

using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Social;

public static class FlagService
{
    private const long ChangeFlagCooldownMs = 60_000L;
    private static readonly object Sync = new();
    private static List<ItemTemplate>? _flags;

    public static List<ItemTemplate> GetFlags()
    {
        lock (Sync)
        {
            if (_flags is not null)
            {
                return _flags;
            }
            _flags = ServerData.Current?.SortedItemTemplates.Where(t => t.Type == 28).ToList()
                ?? new List<ItemTemplate>();
            return _flags;
        }
    }

    public static void HandleChangeFlag(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.Zone is null)
            {
                return;
            }
            byte action = reader.ReadByte();
            byte flagType = 0;
            if (action != 0)
            {
                flagType = reader.ReadByte();
            }
            if (action == 0)
            {
                player.Service.SendChangeFlagList(GetFlags());
            }
            else if (action == 1)
            {
                TMap? map = player.Zone?.Map ?? player.Map;
                if (map is not null && (map.IsBaseBabidi() || map.IsBlackDragonBall()))
                {
                    player.Service.SendThongBao("Không thể thực hiện");
                    return;
                }
                long now = JavaTime.CurrentTimeMillis();
                if (now - player.LastTimeChangeFlag <= ChangeFlagCooldownMs)
                {
                    long remain = ((ChangeFlagCooldownMs + player.LastTimeChangeFlag) - now) / 1000;
                    player.Service.SendThongBao($"Chưa thể đổi cờ lúc này,chờ {remain} giây nữa");
                    return;
                }
                List<ItemTemplate> flags = GetFlags();
                if (flagType < flags.Count && player.Flag != flagType)
                {
                    player.Flag = flagType;
                    player.LastTimeChangeFlag = now;
                    BroadcastFlag(player, flagType);
                }
            }
            else if (action == 2)
            {
                List<ItemTemplate> flags = GetFlags();
                if (flagType < flags.Count)
                {
                    player.Service.SendChangeFlagQuery(flagType, flags[flagType].IconId);
                }
            }
        }
        catch (EndOfStreamException)
        {
            // Gói tin thiếu dữ liệu
        }
        catch (Exception ex)
        {
            Log.Error("FlagService.HandleChangeFlag", ex);
        }
    }

    private static void BroadcastFlag(Player player, byte flag)
    {
        Zone? zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        foreach (var other in zone.Players.ToList())
        {
            Session? session = other.Session;
            if (session is null || !session.IsConnected)
            {
                continue;
            }
            session.SendMessage(Service.BuildFlagChangedPacket(player.Id, flag));
        }
    }
}
