// ============================================================================
// Tệp: BlackDragonBallExpansion.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý sự kiện Ngọc Rồng Sao Đen: mở bản đồ hành tinh lúc 20h mỗi
//            ngày, tạo khu vực đấu trường, sinh ngọc rồng sao đen, chia cờ hiệu,
//            đếm ngược giữ ngọc, trao thưởng bang hội và đưa người chơi về trạm.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.World;

public sealed partial class Zone
{
    public bool IsBlackDragonBallZone { get; set; }
    public int BlackDragonBallStar { get; set; }
    public int? MaxPlayersOverride { get; set; }
    public bool IsDoneNrd { get; set; }
    public ItemMapRuntime? BlackDragonBallItem { get; set; }
    public Player? BlackDragonBallHolding { get; set; }

    private readonly object _blackDragonBallSync = new();
    private long _blackDragonBallLastMove;
    private long _blackDragonBallLastCountdown;
    private long _blackDragonBallLastRemindLong;
    private long _blackDragonBallLastRemindShort;

    private static readonly int[] BlackDragonBallItems =
    {
        ItemNames.NGOC_RONG_1_SAO_DEN,
        ItemNames.NGOC_RONG_2_SAO_DEN,
        ItemNames.NGOC_RONG_3_SAO_DEN,
        ItemNames.NGOC_RONG_4_SAO_DEN,
        ItemNames.NGOC_RONG_5_SAO_DEN,
        ItemNames.NGOC_RONG_6_SAO_DEN,
        ItemNames.NGOC_RONG_7_SAO_DEN
    };

    private static readonly byte[] BlackDragonBallFlags = { 2, 3, 4, 5, 6, 7 };

    /// <summary>Khởi tạo khu vực sự kiện với viên Ngọc Rồng Sao Đen tương ứng.</summary>
    public void InitBlackDragonBall(int starIndex)
    {
        IsBlackDragonBallZone = true;
        BlackDragonBallStar = starIndex + 1;
        short itemId = (short)BlackDragonBallItems[Math.Clamp(starIndex, 0, BlackDragonBallItems.Length - 1)];
        var item = new Item(itemId) { Quantity = 1 };
        item.SetDefaultOptions();
        BlackDragonBallItem = new ItemMapRuntime(NextItemMapId())
        {
            Item = item,
            IsPickedUp = false,
            ThrowTime = JavaTime.CurrentTimeMillis(),
            PlayerId = -1,
            X = 0,
            Y = 0,
            CountDown = 30 * 60
        };
    }

    /// <summary>Danh sách vật phẩm hiển thị trong khu vực, bao gồm Ngọc Rồng Sao Đen chưa bị nhặt.</summary>
    public List<ItemMapRuntime> GetVisibleItemsSnapshot()
    {
        List<ItemMapRuntime> items = GetItemsSnapshot();
        items.AddRange(GetSatellitesSnapshot());
        ItemMapRuntime? special = BlackDragonBallItem;
        if (IsBlackDragonBallZone && special is not null && !special.IsPickedUp && !items.Contains(special))
        {
            items.Add(special);
        }
        return items;
    }

    /// <summary>Người chơi vừa vào khu vực sự kiện: chia cờ hiệu và đặt ngọc cạnh người đầu tiên.</summary>
    public void HandleBlackDragonBallEnter(Player player)
    {
        if (!IsBlackDragonBallZone || player is null)
        {
            return;
        }
        lock (_blackDragonBallSync)
        {
            ItemMapRuntime? special = BlackDragonBallItem;
            if (special is null)
            {
                return;
            }
            List<Player> list = GetPlayersSnapshot();
            byte flag = BlackDragonBallFlags[Utils.Utils.NextInt(BlackDragonBallFlags.Length)];
            if (list.Count <= 1)
            {
                flag = 1;
                SetBlackDragonBallPosition();
            }
            else
            {
                Player first = list[0];
                if (player.ClanRef is not null && first.ClanRef is not null && ReferenceEquals(player.ClanRef, first.ClanRef))
                {
                    flag = first.Flag;
                }
                else if (special.IsPickedUp)
                {
                    if (player.ClanRef is not null)
                    {
                        foreach (Player other in list)
                        {
                            if (ReferenceEquals(other, player))
                            {
                                continue;
                            }
                            if (other.ClanRef is not null && ReferenceEquals(other.ClanRef, player.ClanRef))
                            {
                                flag = other.Flag;
                                break;
                            }
                        }
                    }
                }
                else
                {
                    flag = (byte)Utils.Utils.NextInt(1, 8);
                }
            }
            SetBlackDragonBallFlag(player, flag);
        }
    }

    /// <summary>Người chơi rời khu vực sự kiện: trả ngọc về đất nếu đang giữ.</summary>
    public void OnBlackDragonBallLeave(Player player)
    {
        if (!IsBlackDragonBallZone || player is null)
        {
            return;
        }
        lock (_blackDragonBallSync)
        {
            if (player.ItemLoot is null)
            {
                return;
            }
            player.DropItemLoot();
            ItemMapRuntime? special = BlackDragonBallItem;
            if (special is not null)
            {
                special.IsPickedUp = false;
                BroadcastItemMapAdd(special);
                special.CountDown = 0;
            }
            BlackDragonBallHolding = null;
        }
    }

    /// <summary>Người đang giữ ngọc tử vong: thả ngọc lại vị trí cũ và mở khóa nhặt sau 3 giây.</summary>
    public void ResetBlackDragonBallOnHolderDeath()
    {
        if (!IsBlackDragonBallZone)
        {
            return;
        }
        lock (_blackDragonBallSync)
        {
            ItemMapRuntime? special = BlackDragonBallItem;
            if (special is null)
            {
                return;
            }
            special.IsPickedUp = false;
            BroadcastItemMapAdd(special);
            special.CountDown = 3;
            BlackDragonBallHolding = null;
        }
    }

    /// <summary>Người chơi nhặt được Ngọc Rồng Sao Đen: bắt đầu 5 phút giữ ngọc và chia lại cờ.</summary>
    public void HandleBlackDragonBallPicked(Player holder, ItemMapRuntime itemMap)
    {
        if (!IsBlackDragonBallZone)
        {
            return;
        }
        lock (_blackDragonBallSync)
        {
            itemMap.CountDown = 300;
            BlackDragonBallHolding = holder;
            SetBlackDragonBallFlagsForAll();
        }
    }

    private void SetBlackDragonBallFlag(Player player, byte flag)
    {
        player.Flag = flag;
        BroadcastToZone(() => Service.BuildFlagChangedPacket(player.Id, flag));
    }

    /// <summary>Chia cờ hiệu cho toàn bộ người chơi trong khu theo bang hội đang giữ ngọc.</summary>
    public void SetBlackDragonBallFlagsForAll()
    {
        if (!IsBlackDragonBallZone)
        {
            return;
        }
        lock (_blackDragonBallSync)
        {
            List<Player> list = GetPlayersSnapshot();
            int clanLoot = -1;
            var groupOrder = new List<int>();
            var groups = new Dictionary<int, List<Player>>();
            foreach (Player player in list)
            {
                int clanId = player.ClanRef is not null ? player.ClanId : -1;
                if (player.ItemLoot is not null)
                {
                    clanLoot = clanId;
                }
                if (!groups.TryGetValue(clanId, out List<Player>? group))
                {
                    group = new List<Player>();
                    groups[clanId] = group;
                    groupOrder.Add(clanId);
                }
                group.Add(player);
            }
            int flagIndex = 1;
            foreach (int key in groupOrder)
            {
                foreach (Player player in groups[key])
                {
                    byte flag;
                    if (key == -1)
                    {
                        flag = player.ItemLoot is not null ? (byte)8 : (byte)Utils.Utils.NextInt(1, 8);
                    }
                    else
                    {
                        flag = key == clanLoot ? (byte)8 : (byte)flagIndex;
                    }
                    SetBlackDragonBallFlag(player, flag);
                }
                flagIndex++;
                if (flagIndex >= 8)
                {
                    flagIndex = 1;
                }
            }
        }
    }

    private void SetBlackDragonBallPosition()
    {
        ItemMapRuntime? special = BlackDragonBallItem;
        if (special is null)
        {
            return;
        }
        List<Player> list = GetPlayersSnapshot();
        if (list.Count == 0)
        {
            return;
        }
        Player first = list[0];
        special.X = first.X;
        special.Y = first.Y;
        BroadcastItemMapRemove(special);
        BroadcastItemMapAdd(special);
    }

    /// <summary>Cập nhật mỗi giây cho khu vực sự kiện: di chuyển ngọc, đếm ngược và nhắc giữ ngọc.</summary>
    public void UpdateBlackDragonBall(long now)
    {
        if (!IsBlackDragonBallZone || IsDoneNrd)
        {
            return;
        }
        lock (_blackDragonBallSync)
        {
            ItemMapRuntime? special = BlackDragonBallItem;
            if (special is null)
            {
                return;
            }
            if (now - _blackDragonBallLastMove >= 10000)
            {
                _blackDragonBallLastMove = now;
                if (!special.IsPickedUp)
                {
                    SetBlackDragonBallPosition();
                }
            }
            if (now - _blackDragonBallLastCountdown >= 1000)
            {
                _blackDragonBallLastCountdown = now;
                if (special.CountDown > 0)
                {
                    special.CountDown--;
                }
                if (special.IsPickedUp && special.CountDown <= 0)
                {
                    CloseBlackDragonBall();
                    return;
                }
            }
            if (now - _blackDragonBallLastRemindLong >= 10000)
            {
                _blackDragonBallLastRemindLong = now;
                if (special.IsPickedUp && special.CountDown > 10 && BlackDragonBallHolding is not null)
                {
                    BlackDragonBallHolding.Service.SendThongBao(
                        $"Cố giữ ngọc thêm {special.CountDown} giây nữa sẽ thắng");
                }
            }
            if (now - _blackDragonBallLastRemindShort >= 2000)
            {
                _blackDragonBallLastRemindShort = now;
                if (special.IsPickedUp && special.CountDown <= 10 && BlackDragonBallHolding is not null)
                {
                    BlackDragonBallHolding.Service.SendThongBao(
                        $"Cố giữ ngọc thêm {special.CountDown} giây nữa sẽ thắng");
                }
            }
        }
    }

    /// <summary>Kết thúc cuộc chiến trong khu: trao thưởng bang hội và đưa người chơi về trạm tàu.</summary>
    public void CloseBlackDragonBall()
    {
        if (!IsBlackDragonBallZone)
        {
            return;
        }
        lock (_blackDragonBallSync)
        {
            if (IsDoneNrd)
            {
                return;
            }
            IsDoneNrd = true;
            Player? holder = BlackDragonBallHolding;
            if (holder is not null)
            {
                holder.Service.SendThongBao(
                    $"Chúc mừng bạn đã dành được Ngọc rồng {BlackDragonBallStar} sao đen cho bang");
                ClanInfo? clan = holder.ClanRef
                    ?? (holder.ClanId >= 0 ? ClanService.FindClanById(holder.ClanId) : null);
                if (clan is not null)
                {
                    clan.AwardBlackDragonBall(BlackDragonBallStar, holder.Id);
                    ClanService.PersistClan(clan);
                    foreach (ClanMemberInfo member in clan.GetMembersSnapshot())
                    {
                        ClanService.PersistMember(member);
                    }
                }
            }
            BlackDragonBallHolding = null;
            const string endText = "Trò chơi tìm ngọc đã kết thúc. Hẹn gặp bạn vào 20h tối mai";
            foreach (Player player in GetPlayersSnapshot())
            {
                player.Service.SendThongBao(endText);
            }
            _ = Task.Delay(2000).ContinueWith(_ => TeleportPlayersAfterBlackDragonBallClose());
        }
    }

    private void TeleportPlayersAfterBlackDragonBallClose()
    {
        try
        {
            foreach (Player player in GetPlayersSnapshot())
            {
                if (!ReferenceEquals(player.Zone, this))
                {
                    continue;
                }
                int mapId = player.Gender switch
                {
                    0 => MapNames.TRAM_TAU_VU_TRU,
                    1 => MapNames.TRAM_TAU_VU_TRU_2,
                    _ => MapNames.TRAM_TAU_VU_TRU_3
                };
                player.TeleportToMap(mapId, 100, 336);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Zone.TeleportPlayersAfterBlackDragonBallClose", ex);
        }
    }
}

/// <summary>Lịch và vòng đời sự kiện Ngọc Rồng Sao Đen toàn máy chủ.</summary>
public static class BlackDragonBallExpansion
{
    private static readonly object Sync = new();

    private static readonly int[] Maps =
    {
        MapNames.HANH_TINH_M_2,
        MapNames.HANH_TINH_POLARIS,
        MapNames.HANH_TINH_CRETACEOUS,
        MapNames.HANH_TINH_MONMAASU
    };

    private static readonly int[] ZoneCounts = { 5, 5, 3, 30 };

    private static readonly string[] MapNamesText =
    {
        "Hành tinh M-2",
        "Hành tinh Polaris",
        "Hành tinh Cretaceous",
        "Hành tinh Monmaasu"
    };

    private const int MaxPlayersPerZone = 30;
    private const long EventDurationMs = 60 * 60 * 1000L;

    private static readonly Dictionary<int, List<Zone>> ZonesByMap = new();
    private static Timer? _scheduleTimer;
    private static Timer? _eventTimer;
    private static long _eventEndMs;
    private static volatile bool _active;

    public static bool IsActive => _active;

    public static bool IsBlackDragonBallMap(int mapId)
        => mapId is MapNames.HANH_TINH_M_2 or MapNames.HANH_TINH_POLARIS
            or MapNames.HANH_TINH_CRETACEOUS or MapNames.HANH_TINH_MONMAASU;

    public static int GetZoneCount(int mapId)
    {
        for (int i = 0; i < Maps.Length; i++)
        {
            if (Maps[i] == mapId)
            {
                return ZoneCounts[i];
            }
        }
        return 0;
    }

    /// <summary>Bắt đầu lịch mở sự kiện lúc 20h mỗi ngày.</summary>
    public static void StartSchedule()
    {
        DateTime next = DateTime.Today.AddHours(20);
        if (DateTime.Now > next)
        {
            next = next.AddDays(1);
        }
        TimeSpan due = next - DateTime.Now;
        if (due < TimeSpan.Zero)
        {
            due = TimeSpan.Zero;
        }
        lock (Sync)
        {
            _scheduleTimer?.Dispose();
            _scheduleTimer = new Timer(_ =>
            {
                try
                {
                    StartEvent();
                }
                catch (Exception ex)
                {
                    Log.Error("BlackDragonBallExpansion.StartEvent", ex);
                }
            }, null, due, TimeSpan.FromDays(1));
        }
        Log.Info($"Ngọc Rồng Sao Đen sẽ mở lúc {next:HH:mm dd/MM/yyyy}");
    }

    /// <summary>Dừng lịch và vòng đếm của sự kiện khi máy chủ tắt.</summary>
    public static void Stop()
    {
        Timer? schedule;
        Timer? eventTimer;
        lock (Sync)
        {
            schedule = _scheduleTimer;
            eventTimer = _eventTimer;
            _scheduleTimer = null;
            _eventTimer = null;
            _active = false;
            ZonesByMap.Clear();
        }
        schedule?.Dispose();
        eventTimer?.Dispose();
    }

    /// <summary>Mở sự kiện: tạo khu vực cho 4 hành tinh và đặt thời hạn 1 giờ.</summary>
    public static void StartEvent()
    {
        lock (Sync)
        {
            if (_active)
            {
                return;
            }
            ZonesByMap.Clear();
            for (int i = 0; i < Maps.Length; i++)
            {
                int mapId = Maps[i];
                TMap? map = ServerData.Current?.GetMap(mapId);
                if (map is null)
                {
                    continue;
                }
                var zones = new List<Zone>();
                for (int j = 0; j < ZoneCounts[i]; j++)
                {
                    var zone = new Zone(mapId, j)
                    {
                        Map = map,
                        MaxPlayersOverride = MaxPlayersPerZone
                    };
                    zone.InitBlackDragonBall(i);
                    zones.Add(zone);
                }
                ZonesByMap[mapId] = zones;
            }
            _eventEndMs = JavaTime.CurrentTimeMillis() + EventDurationMs;
            _active = true;
            _eventTimer?.Dispose();
            _eventTimer = new Timer(_ => SafeEventTick(), null, 1000, 1000);
        }
        Log.Info("Open NRSĐ");
    }

    /// <summary>Đóng sự kiện và kết thúc các khu vực còn lại.</summary>
    public static void CloseEvent()
    {
        List<Zone> zones = new();
        lock (Sync)
        {
            if (!_active)
            {
                return;
            }
            _active = false;
            _eventTimer?.Dispose();
            _eventTimer = null;
            foreach (List<Zone> list in ZonesByMap.Values)
            {
                zones.AddRange(list);
            }
            ZonesByMap.Clear();
        }
        foreach (Zone zone in zones)
        {
            try
            {
                zone.CloseBlackDragonBall();
            }
            catch (Exception ex)
            {
                Log.Error("BlackDragonBallExpansion.CloseEvent", ex);
            }
        }
        Log.Info("Đóng NRSĐ");
    }

    private static void SafeEventTick()
    {
        try
        {
            List<Zone> zones = new();
            bool shouldClose = false;
            long now = JavaTime.CurrentTimeMillis();
            lock (Sync)
            {
                if (!_active)
                {
                    return;
                }
                if (now >= _eventEndMs)
                {
                    shouldClose = true;
                }
                foreach (List<Zone> list in ZonesByMap.Values)
                {
                    zones.AddRange(list);
                }
            }
            if (shouldClose)
            {
                CloseEvent();
                return;
            }
            foreach (Zone zone in zones)
            {
                zone.UpdateBlackDragonBall(now);
            }
        }
        catch (Exception ex)
        {
            Log.Error("BlackDragonBallExpansion.SafeEventTick", ex);
        }
    }

    /// <summary>Danh sách hành tinh đang mở để NPC Rồng Omega đưa người chơi tham gia.</summary>
    public static List<(int MapId, string Name)> GetJoinableMaps()
    {
        var result = new List<(int MapId, string Name)>();
        lock (Sync)
        {
            if (!_active)
            {
                return result;
            }
            for (int i = 0; i < Maps.Length; i++)
            {
                if (ZonesByMap.TryGetValue(Maps[i], out List<Zone>? zones) && zones.Count > 0)
                {
                    result.Add((Maps[i], MapNamesText[i]));
                }
            }
        }
        return result;
    }

    /// <summary>Chọn khu vực sự kiện theo mã khu hoặc khu ít người nhất.</summary>
    public static Zone? ResolveZone(TMap map, int zoneId, int preferredZoneId)
    {
        lock (Sync)
        {
            if (!_active || !ZonesByMap.TryGetValue(map.MapId, out List<Zone>? zones) || zones.Count == 0)
            {
                return null;
            }
            if (zoneId >= 0 && zoneId < zones.Count)
            {
                return zones[zoneId];
            }
            Zone? best = null;
            for (int i = 0; i < zones.Count; i++)
            {
                Zone candidate = zones[i];
                if (candidate.IsFull)
                {
                    continue;
                }
                if (best is null || candidate.Players.Count < best.Players.Count)
                {
                    best = candidate;
                }
            }
            return best ?? zones[Math.Clamp(preferredZoneId, 0, zones.Count - 1)];
        }
    }

    /// <summary>Đưa người chơi vào khu vực sự kiện khi đăng nhập hoặc chuyển bản đồ.</summary>
    public static bool TryJoin(TMap map, Player player, out Zone? joined)
    {
        joined = null;
        lock (Sync)
        {
            if (!_active || !ZonesByMap.TryGetValue(map.MapId, out List<Zone>? zones) || zones.Count == 0)
            {
                return false;
            }
            int preferred = Math.Clamp(player.LastZoneId, 0, zones.Count - 1);
            Zone? chosen = null;
            for (int i = 0; i < zones.Count; i++)
            {
                int id = (preferred + i) % zones.Count;
                Zone zone = zones[id];
                if (!zone.IsFull && !zone.Players.Contains(player))
                {
                    chosen = zone;
                    break;
                }
            }
            chosen ??= zones[preferred];
            if (!chosen.Players.Contains(player))
            {
                chosen.Players.Add(player);
            }
            player.Zone = chosen;
            player.LastZoneId = chosen.ZoneId;
            joined = chosen;
            return true;
        }
    }
}
