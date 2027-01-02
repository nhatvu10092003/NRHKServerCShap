// ============================================================================
// Tệp: ZoneManager.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý khu vực (zone) theo từng bản đồ, cho phép người chơi vào,
//            rời khu vực và duyệt danh sách người chơi trong khu vực.
// ============================================================================

namespace NgocRongHoanKy.Game.World;

public sealed partial class Zone
{
    public int MapId { get; }
    public int ZoneId { get; }
    public TMap? Map { get; set; }
    public List<Players.Player> Players { get; } = new();
    public bool IsBarrackZone { get; set; }
    public TreasureSession? Treasure { get; set; }
    public bool IsTreasureZone => Treasure is not null;

    public Zone(int mapId, int zoneId)
    {
        MapId = mapId;
        ZoneId = zoneId;
    }

    public bool IsFull => Map is not null && Players.Count >= (MaxPlayersOverride ?? Map.MaxPlayersPerZone);
}

public static class ZoneManager
{
    private static readonly object Sync = new();
    private static readonly Dictionary<(int MapId, int ZoneId), Zone> Zones = new();

    public static Zone? FindZone(int mapId, int zoneId)
    {
        lock (Sync)
        {
            return Zones.TryGetValue((mapId, zoneId), out var zone) ? zone : null;
        }
    }

    public static Zone GetZone(TMap map, int zoneId)
    {
        lock (Sync)
        {
            var key = (map.MapId, zoneId);
            if (!Zones.TryGetValue(key, out var zone))
            {
                zone = new Zone(map.MapId, zoneId) { Map = map };
                Zones[key] = zone;
            }
            zone.Map = map;
            return zone;
        }
    }

    public static Zone Join(TMap map, Players.Player player)
    {
        int preferred = Math.Clamp(player.LastZoneId, 0, Math.Max(0, map.ZoneNumber - 1));
        Zone? chosen = null;
        lock (Sync)
        {
            for (int i = 0; i < Math.Max(1, map.ZoneNumber); i++)
            {
                int id = (preferred + i) % Math.Max(1, map.ZoneNumber);
                var zone = GetZone(map, id);
                if (!zone.IsFull && !zone.Players.Contains(player))
                {
                    chosen = zone;
                    break;
                }
            }
            chosen ??= GetZone(map, preferred);
            if (!chosen.Players.Contains(player))
            {
                chosen.Players.Add(player);
            }
        }
        player.Zone = chosen;
        player.LastZoneId = chosen.ZoneId;
        return chosen;
    }

    public static void Leave(Players.Player player)
    {
        var zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        lock (Sync)
        {
            zone.Players.Remove(player);
        }
        player.Zone = null;
    }

    public static void RemoveZone(int mapId, int zoneId)
    {
        Zone? zone;
        lock (Sync)
        {
            if (!Zones.Remove((mapId, zoneId), out zone))
            {
                return;
            }
        }
        foreach (var player in zone.GetPlayersSnapshot())
        {
            if (ReferenceEquals(player.Zone, zone))
            {
                player.Zone = null;
            }
        }
    }
}
