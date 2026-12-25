// ============================================================================
// Tệp: BabidiService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý sự kiện hành tinh Babiđây: mở/đóng theo khung giờ, điểm
//            tích lũy TL, đổi phe, thôi miên và chuyển tầng của các phòng tàu.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Điểm tích lũy TL hiển thị trên giao diện người chơi.</summary>
public sealed class BabidiPoint
{
    public string Info { get; set; } = "TL";
    public int Point { get; set; }
    public int MaxPoint { get; set; }
    public int Seconds { get; set; }

    public BabidiPoint() { }

    public BabidiPoint(string info, int point, int maxPoint, int seconds)
    {
        Info = info;
        Point = point;
        MaxPoint = maxPoint;
        Seconds = seconds;
    }

    public void AddPoint(int point)
    {
        Point += point;
        if (Point < 0)
        {
            Point = 0;
        }
    }

    public bool IsMaxPoint() => Point >= MaxPoint;
}

/// <summary>Nghiệp vụ hành tinh Babiđây (khuôn mẫu BaseBabidi và các hàm liên quan ở Player).</summary>
public static class BabidiService
{
    private const int EventDurationMs = 3_600_000;
    private const long HypnosisIntervalMs = 30_000L;
    private const short TeamKaiosinFlag = 9;
    private const short TeamMabuFlag = 10;

    private static readonly int[] FloorMaps =
    {
        MapNames.CONG_PHI_THUYEN,
        MapNames.PHONG_CHO,
        MapNames.CUA_AI_1,
        MapNames.CUA_AI_3,
        MapNames.PHONG_CHI_HUY
    };

    private static readonly object Sync = new();
    private static readonly Dictionary<(int MapId, int ZoneId), long> LastHypnosis = new();
    private static Timer? _scheduleTimer;
    private static Timer? _closeTimer;
    private static bool _active;

    public static bool IsActive => _active;
    public static IReadOnlyList<int> Maps => FloorMaps;

    public static bool IsBabidiMap(int mapId)
    {
        foreach (int id in FloorMaps)
        {
            if (id == mapId)
            {
                return true;
            }
        }
        return false;
    }

    public static int GetFloor(Player player)
    {
        int mapId = player.Zone?.MapId ?? player.MapId;
        for (int i = 0; i < FloorMaps.Length; i++)
        {
            if (FloorMaps[i] == mapId)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Bắt đầu lịch mở sự kiện lúc 12h mỗi ngày, kéo dài 1 giờ.</summary>
    public static void StartSchedule()
    {
        DateTime next = DateTime.Today.AddHours(12);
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
                    OpenEvent();
                }
                catch (Exception ex)
                {
                    Log.Error("BabidiService.OpenEvent", ex);
                }
            }, null, due, TimeSpan.FromDays(1));
        }
    }

    public static void Stop()
    {
        lock (Sync)
        {
            _scheduleTimer?.Dispose();
            _scheduleTimer = null;
            _closeTimer?.Dispose();
            _closeTimer = null;
        }
        CloseEvent();
    }

    private static void OpenEvent()
    {
        lock (Sync)
        {
            _active = true;
            _closeTimer?.Dispose();
            _closeTimer = new Timer(_ => CloseEvent(), null, EventDurationMs, Timeout.Infinite);
        }
    }

    private static void CloseEvent()
    {
        bool wasActive;
        lock (Sync)
        {
            wasActive = _active;
            _active = false;
        }
        if (!wasActive)
        {
            return;
        }
        foreach (int mapId in FloorMaps)
        {
            var map = ServerData.Current?.GetMap(mapId);
            if (map is null)
            {
                continue;
            }
            int zoneCount = Math.Max(1, map.ZoneNumber);
            for (int zoneId = 0; zoneId < zoneCount; zoneId++)
            {
                var zone = ZoneManager.FindZone(mapId, zoneId);
                if (zone is null)
                {
                    continue;
                }
                foreach (var player in zone.GetPlayersSnapshot())
                {
                    if (player.IsBot)
                    {
                        continue;
                    }
                    try
                    {
                        player.Service.ServerMessage2("Trận chiến đã kết thúc");
                        player.GoHome();
                    }
                    catch (Exception ex)
                    {
                        Log.Error("BabidiService.CloseEvent", ex);
                    }
                }
            }
        }
    }

    /// <summary>Đưa người chơi vào hành tinh Babiđây từ NPC Ôsin lúc 12h.</summary>
    public static void Enter(Player player)
    {
        if (!_active)
        {
            return;
        }
        player.TeleportToMap(MapNames.CONG_PHI_THUYEN, 200, 336);
        var zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        CountTeams(zone, out int teamKaiosin, out int teamMabu);
        int weightKaiosin = 1 + Math.Abs(teamMabu);
        int weightMabu = 1 + Math.Abs(teamKaiosin);
        bool joinMabu = Utils.Utils.NextInt(0, weightKaiosin + weightMabu) >= weightKaiosin;
        byte flag = (byte)(joinMabu ? TeamMabuFlag : TeamKaiosinFlag);
        player.Flag = flag;
        BroadcastFlag(player, flag);
        player.AccumulatedPoint = new BabidiPoint("TL", 0, 10, 5);
        player.Service.SendPowerInfo(player.AccumulatedPoint.Info, player.AccumulatedPoint.Point,
            player.AccumulatedPoint.MaxPoint, player.AccumulatedPoint.Seconds);
    }

    /// <summary>Cộng/trừ điểm tích lũy TL; đủ điểm sẽ hiện lời mời xuống tầng.</summary>
    public static void AddAccumulatedPoint(Player player, int point)
    {
        if (player.AccumulatedPoint is null)
        {
            return;
        }
        player.AccumulatedPoint.AddPoint(point);
        player.Service.SendPowerInfo(player.AccumulatedPoint.Info, player.AccumulatedPoint.Point,
            player.AccumulatedPoint.MaxPoint, player.AccumulatedPoint.Seconds);
        int floor = GetFloor(player);
        if (player.AccumulatedPoint.IsMaxPoint() && floor + 1 < FloorMaps.Length)
        {
            ShowMenuDownToNextFloor(player);
        }
    }

    /// <summary>Người chơi hạ người chơi khác trong hành tinh Babiđây thì đổi điểm TL.</summary>
    public static void HandlePlayerKill(Player killer, Player victim)
    {
        if (killer.IsBot || victim.IsBot)
        {
            return;
        }
        var map = killer.Zone?.Map;
        if (map is null || !map.IsBaseBabidi() || killer.Flag == victim.Flag)
        {
            return;
        }
        AddAccumulatedPoint(killer, 5);
        AddAccumulatedPoint(victim, -5);
    }

    public static void ShowMenuDownToNextFloor(Player player)
    {
        player.Menus.Clear();
        player.Menus.Add(new MenuEntry(459, "OK", null));
        string say = "Mau đi với ta xuống tầng tiếp theo";
        short avatar = (short)(player.Flag == TeamKaiosinFlag ? 4390 : 4388);
        player.Service.SendOpenUIConfirm(5, say, avatar, "OK");
    }

    /// <summary>Xử lý menu 459: đủ điểm TL thì sang tầng kế tiếp.</summary>
    public static void ConfirmDownToNextFloor(Player player)
    {
        if (!_active || player.AccumulatedPoint is null || !player.AccumulatedPoint.IsMaxPoint())
        {
            return;
        }
        player.AccumulatedPoint.Point = 0;
        player.Service.SendPowerInfo(player.AccumulatedPoint.Info, player.AccumulatedPoint.Point,
            player.AccumulatedPoint.MaxPoint, player.AccumulatedPoint.Seconds);
        int floor = GetFloor(player);
        if (floor < 0)
        {
            return;
        }
        floor++;
        if (floor >= FloorMaps.Length)
        {
            floor = 0;
        }
        player.TeleportToMap(FloorMaps[floor], player.X, 100);
    }

    public static void ShowNextFloorMenuIfReady(Player player)
    {
        if (player.AccumulatedPoint is null || !player.AccumulatedPoint.IsMaxPoint())
        {
            return;
        }
        int floor = GetFloor(player);
        if (floor >= 0 && floor + 1 < FloorMaps.Length)
        {
            ShowMenuDownToNextFloor(player);
        }
    }

    /// <summary>Kiểm tra và gỡ phù hộ khi người chơi rời khỏi bản đồ được phù hộ.</summary>
    public static void TickPlayer(Player player)
    {
        if (player.IsBot || player.MapPhuHo == -1 || player.Zone?.Map is null)
        {
            return;
        }
        TMap map = player.Zone.Map;
        bool lost = false;
        if (player.MapPhuHo == 113)
        {
            lost = map.MapId != 113 && map.MapId != MapNames.DAU_TRUONG;
        }
        else if (player.MapPhuHo == 114)
        {
            lost = !map.IsBaseBabidi();
        }
        else if (map.MapId != player.MapPhuHo)
        {
            lost = true;
        }
        if (!lost)
        {
            return;
        }
        player.MapPhuHo = -1;
        player.PercentPhuHo = -1;
        player.Service.ServerMessage2("Bạn vừa mất phù hộ");
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        player.Service.SetItemBody();
        player.Service.LoadPoint();
        player.BroadcastLoadBody();
    }

    /// <summary>Thôi miên định kỳ mỗi 30 giây: đổi phe ngẫu nhiên cho người chơi trong khu.</summary>
    public static void TickZone(Zone zone, long now)
    {
        if (!_active || zone.Map is null || !zone.Map.IsBaseBabidi())
        {
            return;
        }
        var key = (zone.MapId, zone.ZoneId);
        long last;
        lock (Sync)
        {
            if (!LastHypnosis.TryGetValue(key, out last))
            {
                LastHypnosis[key] = now;
                return;
            }
            if (now - last < HypnosisIntervalMs)
            {
                return;
            }
            LastHypnosis[key] = now;
        }
        CountTeams(zone, out int teamKaiosin, out int teamMabu);
        int weight0 = 1 + Math.Abs(teamKaiosin);
        int weight1 = 1 + Math.Abs(teamMabu);
        int roll = Utils.Utils.NextInt(0, weight0 + weight1);
        bool toMabu = roll < weight0;
        var candidates = new List<Player>();
        foreach (var other in zone.GetPlayersSnapshot())
        {
            if (other.IsBot)
            {
                continue;
            }
            byte expectedFlag = (byte)(toMabu ? TeamKaiosinFlag : TeamMabuFlag);
            if (other.Flag == expectedFlag)
            {
                candidates.Add(other);
            }
        }
        if (candidates.Count == 0)
        {
            return;
        }
        Player chosen = candidates[Utils.Utils.NextInt(0, candidates.Count)];
        byte newFlag = (byte)(toMabu ? TeamMabuFlag : TeamKaiosinFlag);
        chosen.Flag = newFlag;
        BroadcastFlag(chosen, newFlag);
        if (toMabu)
        {
            chosen.Service.ServerMessage2("Bạn bị Babiđây thôi miên");
            zone.BroadcastToZone(() =>
            {
                var msg = ServiceBuildNpcChat(46, $"Úm bala xì bùa {chosen.Name}");
                return msg;
            });
        }
        else
        {
            chosen.Service.ServerMessage2("Bạn được Ôsin giải bùa mê");
            zone.BroadcastToZone(() =>
            {
                var msg = ServiceBuildNpcChat(44, $"Úm bala xì bùa, hóa giải cho {chosen.Name}");
                return msg;
            });
        }
    }

    private static NgocRongHoanKy.Network.Message ServiceBuildNpcChat(short npcId, string text)
    {
        var message = new NgocRongHoanKy.Network.Message(Command.NPC_CHAT);
        message.Writer.WriteShort(npcId);
        message.Writer.WriteUTF(text);
        message.Writer.Flush();
        return message;
    }

    public static void CountTeams(Zone zone, out int teamKaiosin, out int teamMabu)
    {
        teamKaiosin = 0;
        teamMabu = 0;
        foreach (var other in zone.GetPlayersSnapshot())
        {
            if (other.Flag == TeamKaiosinFlag)
            {
                teamKaiosin++;
            }
            else if (other.Flag == TeamMabuFlag)
            {
                teamMabu++;
            }
        }
    }

    public static void BroadcastFlag(Player player, byte flag)
    {
        Zone? zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        zone.BroadcastToZone(() => NgocRongHoanKy.Network.Service.BuildFlagChangedPacket(player.Id, flag));
    }
}
