// ============================================================================
// Tệp: TreasureService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý hang kho báu của bang hội: mở phiên theo cấp độ, dựng khu
//            vùng riêng cho bốn bản đồ, sinh quái và tướng canh giữ, tính thưởng
//            khi phá hang, đếm ngược và đưa thành viên trở về khi kết thúc.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.World;

/// <summary>Phiên hang kho báu của một bang hội, gồm cấp độ, bộ đếm giờ và các khu vực.</summary>
public sealed class TreasureSession
{
    public const int DurationSeconds = 1800;
    public const int RewardSeconds = 60;
    public const byte MessageTimeId = 1;
    public const int MaxPlayers = 15;
    public const int MaxLevel = 110;

    public static readonly int[] Maps =
    {
        MapNames.DONG_HAI_TAC,
        MapNames.CANG_HAI_TAC,
        MapNames.HANG_BACH_TUOC,
        MapNames.DONG_KHO_BAU
    };

    public short Level { get; }
    public ClanInfo Clan { get; }
    public bool IsWinner { get; set; }
    public bool Running { get; set; } = true;
    public int CountDown { get; set; } = DurationSeconds;
    public int CountdownTimes { get; } = DurationSeconds;
    public Dictionary<int, Zone> Zones { get; } = new();

    public TreasureSession(int level, ClanInfo clan)
    {
        Level = (short)Math.Clamp(level, 1, MaxLevel);
        Clan = clan;
    }
}

/// <summary>Nghiệp vụ hang kho báu theo luồng máy chủ gốc.</summary>
public static class TreasureService
{
    private const string TreasureName = "Hang kho báu";
    private const string GeneralBlueName = "Trung úy Xanh lơ";
    private const int MinimumJoinDays = 2;
    private const int MinLevel = 1;

    private static readonly object Sync = new();
    private static readonly Dictionary<int, TreasureSession> Sessions = new();
    private static Timer? _timer;
    private static int _nextZoneId = 5000;

    /// <summary>Mở hộp thoại nhập cấp độ hang kho báu (mã 609).</summary>
    public static void HandleSelectLevel(Player player, short npcTemplateId, short avatar)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            player.Service.SendThongBao("Hãy tham gia bang hội để tham gia phó bản");
            return;
        }
        ResetDailyAttempts(clan);
        if (clan.RemainingTimesCanEnterTreasure <= 0)
        {
            player.Service.SendThongBao("Bang của bạn đã hết lượt tham gia");
            return;
        }
        if (player.GetItemInBag(ItemNames.BAN_DO_KHO_BAU) is null)
        {
            player.Service.SendThongBao("Không tìm thấy bản đồ kho báu");
            return;
        }
        if (!HasEnoughJoinDays(clan, player))
        {
            player.Service.SendOpenUISay(npcTemplateId,
                "Chỉ những thành viên gia nhập bang hội tối thiểu 2 ngày mới có thể tham gia", avatar);
            return;
        }
        ClientInputService.ShowTreasureInput(player);
    }

    /// <summary>Xác nhận vào hang kho báu với cấp độ đã chọn (mã 610).</summary>
    public static void HandleConfirmEnter(Player player, short npcTemplateId, short avatar, int level)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return;
        }
        if (!HasEnoughJoinDays(clan, player))
        {
            player.Service.SendOpenUISay(npcTemplateId,
                "Chỉ những thành viên gia nhập bang hội tối thiểu 2 ngày mới có thể tham gia", avatar);
            return;
        }
        TreasureSession? treasure = clan.Treasure;
        if (treasure is null)
        {
            if (clan.RemainingTimesCanEnterTreasure <= 0)
            {
                return;
            }
            clan.LastTimeEnterTreasure = JavaTime.CurrentTimeMillis();
            clan.RemainingTimesCanEnterTreasure--;
            Item? item = player.GetItemInBag(ItemNames.BAN_DO_KHO_BAU);
            if (item is null)
            {
                player.Service.SendThongBao("Không tìm thấy bản đồ kho báu");
                return;
            }
            if (level < MinLevel || level > TreasureSession.MaxLevel)
            {
                return;
            }
            treasure = Create(level, clan);
            if (treasure is null)
            {
                return;
            }
            clan.Treasure = treasure;
            int bagIndex = player.GetIndexBagById(item.Id);
            if (bagIndex >= 0)
            {
                player.RemoveItem(bagIndex, 1);
            }
        }
        else if (treasure.IsWinner)
        {
            player.Service.SendThongBao("Động kho báu đang trong quá trình sập, không thể tham gia");
            return;
        }
        if (treasure is not null)
        {
            player.Transport(MapNames.DONG_HAI_TAC, 1, 4);
        }
    }

    /// <summary>Đặt lại số lượt vào hang trong ngày cho bang hội.</summary>
    private static void ResetDailyAttempts(ClanInfo clan)
    {
        long now = JavaTime.CurrentTimeMillis();
        if (clan.LastTimeEnterTreasure < 0)
        {
            clan.RemainingTimesCanEnterTreasure = 5;
            return;
        }
        DateTime last = JavaTime.FromMillis(clan.LastTimeEnterTreasure).Date;
        DateTime today = JavaTime.FromMillis(now).Date;
        if (last != today)
        {
            clan.RemainingTimesCanEnterTreasure = 5;
        }
    }

    private static bool HasEnoughJoinDays(ClanInfo clan, Player player)
    {
        ClanMemberInfo? member = clan.GetMember(player.Id);
        return member is not null && member.GetNumberOfDaysJoinClan() >= MinimumJoinDays;
    }

    /// <summary>Tạo phiên hang kho báu mới và dựng khu vực riêng cho từng bản đồ.</summary>
    public static TreasureSession? Create(int level, ClanInfo clan)
    {
        if (clan is null || level < MinLevel || level > TreasureSession.MaxLevel)
        {
            return null;
        }
        int zoneBase;
        lock (Sync)
        {
            zoneBase = Interlocked.Increment(ref _nextZoneId) * 100;
        }
        var session = new TreasureSession(level, clan);
        foreach (int mapId in TreasureSession.Maps)
        {
            TMap? map = ServerData.Current?.GetMap(mapId);
            if (map is null)
            {
                continue;
            }
            Zone zone = ZoneManager.GetZone(map, zoneBase + session.Zones.Count);
            zone.Treasure = session;
            zone.MaxPlayersOverride = TreasureSession.MaxPlayers;
            session.Zones[mapId] = zone;
        }
        if (session.Zones.Count == 0)
        {
            return null;
        }
        // Khởi tạo quái nền trước khi sinh thêm quái/tướng để tránh đệ quy EnsureRuntime.
        foreach (Zone zone in session.Zones.Values)
        {
            zone.EnsureRuntime();
        }
        InitializeExtras(session);
        lock (Sync)
        {
            Sessions[clan.Id] = session;
        }
        EnsureTimer();
        return session;
    }

    /// <summary>Sinh quái nền cho hang kho báu theo cấp độ (khuôn mẫu ZTreasure.initial2).</summary>
    public static void InitializeMobs(Zone zone, TreasureSession session)
    {
        TMap? map = zone.Map;
        if (map is null)
        {
            return;
        }
        int factor = ComputeMobFactor(session.Level);
        foreach (MobCoordinate coordinate in map.Mobs)
        {
            var mob = new MobRuntime(zone, coordinate);
            int templateId = coordinate.TemplateId;
            long hp = templateId switch
            {
                MobNames.LINH_DOC_NHAN => 34200L * factor,
                MobNames.LINH_DOC_NHAN_2 => 34400L * factor,
                MobNames.SOI_XAM => 34600L * factor,
                MobNames.ROBOT_BAO_VE => 300000L * factor,
                _ => 40000L * factor
            };
            mob.HpDefault = hp;
            mob.SetDefault();
            zone.AddMob(mob);
        }
    }

    private static int ComputeMobFactor(int level)
    {
        int factor = level * ((level + 10) / 20);
        return factor < 1 ? 1 : factor;
    }

    private static void InitializeExtras(TreasureSession session)
    {
        int factor = ComputeMobFactor(session.Level);
        if (session.Zones.TryGetValue(MapNames.CANG_HAI_TAC, out Zone? port))
        {
            var robot = new MobRuntime(port, (byte)MobNames.ROBOT_BAO_VE, MobRuntime.NextMobId(), 550, 336);
            robot.HpDefault = 300000L * factor;
            robot.SetDefault();
            port.AddMob(robot);
        }
        if (session.Zones.TryGetValue(MapNames.HANG_BACH_TUOC, out Zone? octopus))
        {
            var boss = new MobRuntime(octopus, (byte)MobNames.VUA_BACH_TUOC, MobRuntime.NextMobId(), 739, 576);
            boss.HpDefault = 400000L * factor;
            boss.SetDefault();
            octopus.AddMob(boss);
        }
        if (session.Zones.TryGetValue(MapNames.DONG_KHO_BAU, out Zone? cave))
        {
            int bossFactor = session.Level * ((session.Level + 10) / 10);
            if (bossFactor < 1)
            {
                bossFactor = 1;
            }
            long hp = 1000000L * bossFactor;
            BossManager.SpawnTreasureBoss(cave, GeneralBlueName, 135, 136, 137,
                hp, 100000, 5, 100, 10, 20, 138, 456,
                new[] { (0, 7), (1, 7), (6, 3) });
        }
    }

    /// <summary>Xác định khu vực hang kho báu của người chơi theo bản đồ hiện tại.</summary>
    public static Zone? ResolveZone(TMap map, Player player)
    {
        TreasureSession? session = player.ClanRef?.Treasure;
        if (session is null || !session.Running)
        {
            return null;
        }
        return session.Zones.TryGetValue(map.MapId, out Zone? zone) ? zone : null;
    }

    /// <summary>Tìm khu vực hang kho báu đích khi đi qua điểm chuyển bản đồ.</summary>
    public static bool TryGetChangeMapZone(Zone currentZone, int mapId, out Zone? target)
    {
        target = null;
        TreasureSession? session = currentZone.Treasure;
        if (session is null || !session.Running)
        {
            return false;
        }
        return session.Zones.TryGetValue(mapId, out target);
    }

    /// <summary>Gửi bộ đếm giờ hang kho báu khi người chơi vào khu vực.</summary>
    public static void OnEnterZone(Player player, Zone zone)
    {
        if (!player.IsHuman || zone.Treasure is not { } session)
        {
            return;
        }
        int countDown;
        lock (session)
        {
            countDown = Math.Max(0, session.CountDown);
        }
        player.Service.MessageTime(TreasureSession.MessageTimeId, TreasureName, (short)countDown);
    }

    /// <summary>Tắt bộ đếm giờ hang kho báu khi người chơi rời khu vực.</summary>
    public static void OnLeaveZone(Player player, Zone zone)
    {
        if (!player.IsHuman || zone.Treasure is null)
        {
            return;
        }
        player.Service.MessageTime(TreasureSession.MessageTimeId, TreasureName, 0);
    }

    /// <summary>Gây sát thương bẫy ở Động Hải Tặc mỗi giây (khuôn mẫu PirateCave.trapped).</summary>
    public static void HandleTrap(Zone zone, long now)
    {
        TreasureSession? session = zone.Treasure;
        if (session is null)
        {
            return;
        }
        int subHp = session.Level * 2500;
        foreach (Player player in zone.GetPlayersSnapshot())
        {
            if (player.IsBot && !player.IsDisciple)
            {
                continue;
            }
            if (player.IsDeadFlag || player.Info.Hp <= 0)
            {
                continue;
            }
            if (player.X < 264 || player.X > 1008 || player.Y < 936 || player.Y > 1032)
            {
                continue;
            }
            player.Info.Hp -= subHp;
            player.Service.AttackPlayer(player, subHp, false, 49);
            if (player.Info.Hp <= 0)
            {
                player.StartDie();
            }
        }
    }

    /// <summary>Rơi Ngọc Rồng 5 đến 7 sao khi hạ tướng canh giữ động kho báu.</summary>
    public static void OnBossKilled(Player bot, Player? killer)
    {
        if (bot is null || bot.Zone is null || killer is null)
        {
            return;
        }
        Zone zone = bot.Zone;
        int itemId = Utils.Utils.NextInt(ItemNames.NGOC_RONG_5_SAO, ItemNames.NGOC_RONG_7_SAO + 1);
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        item.Quantity = 1;
        var itemMap = new ItemMapRuntime(zone.NextItemMapId())
        {
            Item = item,
            X = bot.X,
            Y = zone.Map?.CollisionLand(bot.X, bot.Y) ?? bot.Y,
            PlayerId = Math.Abs(killer.Id),
            ThrowTime = JavaTime.CurrentTimeMillis()
        };
        zone.AddItemMap(itemMap);
        zone.BroadcastItemMapAdd(itemMap);
    }

    private static void EnsureTimer()
    {
        lock (Sync)
        {
            _timer ??= new Timer(_ =>
            {
                try
                {
                    Tick();
                }
                catch (Exception ex)
                {
                    Log.Error("TreasureService.Tick", ex);
                }
            }, null, 1000, 1000);
        }
    }

    private static void Tick()
    {
        List<TreasureSession> snapshot;
        lock (Sync)
        {
            snapshot = Sessions.Values.ToList();
        }
        foreach (TreasureSession session in snapshot)
        {
            bool running;
            int countDown;
            lock (session)
            {
                running = session.Running;
                countDown = session.CountDown;
            }
            if (!running)
            {
                continue;
            }
            if (countDown < 60 && countDown > 0 && countDown % 10 == 0)
            {
                BroadcastServerMessage(session,
                    $"Cái hang này sắp sập rồi, chúng ta phải rời khỏi đây ngay {countDown} giây nữa");
            }
            if (!session.IsWinner)
            {
                CheckWin(session);
            }
            int next;
            lock (session)
            {
                session.CountDown--;
                next = session.CountDown;
            }
            if (next <= 0)
            {
                Close(session);
            }
        }
    }

    private static void CheckWin(TreasureSession session)
    {
        if (session.IsWinner)
        {
            return;
        }
        if (!session.Zones.TryGetValue(MapNames.DONG_KHO_BAU, out Zone? cave))
        {
            return;
        }
        if (cave.HasAliveMob() || cave.HasBoss())
        {
            return;
        }
        AddBonusPoint(session);
        session.IsWinner = true;
        lock (session)
        {
            session.CountDown = TreasureSession.RewardSeconds;
        }
        UpdateMessageTimeForMember(session);
    }

    private static void AddBonusPoint(TreasureSession session)
    {
        ClanInfo? clan = session.Clan;
        if (clan is null)
        {
            return;
        }
        int countDown;
        lock (session)
        {
            countDown = session.CountDown;
        }
        int time = session.CountdownTimes - countDown;
        int m = time / 60;
        if (m == 0)
        {
            m = 1;
        }
        int point = (session.Level / m) * 5;
        if (point == 0)
        {
            point = 1;
        }
        bool changed = false;
        foreach (Zone zone in session.Zones.Values.ToList())
        {
            foreach (Player player in zone.GetPlayersSnapshot())
            {
                if (!player.IsHuman)
                {
                    continue;
                }
                ClanMemberInfo? member = clan.GetMember(player.Id);
                if (member is null)
                {
                    continue;
                }
                clan.ClanPoint += point;
                member.ClanPoint += point;
                member.CurrClanPoint += point;
                changed = true;
                try
                {
                    player.Service.SendThongBao(
                        $"Bạn nhận được {Utils.Utils.CurrencyFormat(point)} Capsule bang");
                }
                catch (Exception ex)
                {
                    Log.Error("TreasureService.AddBonusPoint", ex);
                }
            }
        }
        if (changed)
        {
            ClanService.PersistClan(clan);
            ClanService.BroadcastClanInfo(clan);
        }
    }

    private static void BroadcastServerMessage(TreasureSession session, string text)
    {
        foreach (Zone zone in session.Zones.Values.ToList())
        {
            foreach (Player player in zone.GetPlayersSnapshot())
            {
                if (!player.IsHuman)
                {
                    continue;
                }
                try
                {
                    player.Service.SendThongBao(text);
                }
                catch (Exception ex)
                {
                    Log.Error("TreasureService.BroadcastServerMessage", ex);
                }
            }
        }
    }

    private static void UpdateMessageTimeForMember(TreasureSession session)
    {
        int countDown;
        lock (session)
        {
            countDown = Math.Max(0, session.CountDown);
        }
        foreach (Zone zone in session.Zones.Values.ToList())
        {
            foreach (Player player in zone.GetPlayersSnapshot())
            {
                if (!player.IsHuman)
                {
                    continue;
                }
                try
                {
                    player.Service.MessageTime(TreasureSession.MessageTimeId, TreasureName, (short)countDown);
                }
                catch (Exception ex)
                {
                    Log.Error("TreasureService.UpdateMessageTimeForMember", ex);
                }
            }
        }
    }

    private static void Close(TreasureSession session)
    {
        lock (Sync)
        {
            if (!session.Running)
            {
                return;
            }
            session.Running = false;
            lock (session)
            {
                session.CountDown = 0;
            }
        }
        ClanInfo clan = session.Clan;
        if (ReferenceEquals(clan.Treasure, session))
        {
            clan.Treasure = null;
        }
        List<Zone> zones;
        lock (session)
        {
            zones = session.Zones.Values.ToList();
        }
        foreach (Zone zone in zones)
        {
            foreach (Player player in zone.GetPlayersSnapshot())
            {
                if (!player.IsHuman)
                {
                    continue;
                }
                try
                {
                    player.TeleportToMap(MapNames.DAO_KAME, 100, 336);
                }
                catch (Exception ex)
                {
                    Log.Error("TreasureService.Close", ex);
                }
            }
            BossManager.DespawnBosses(zone);
            ZoneManager.RemoveZone(zone.MapId, zone.ZoneId);
            zone.Treasure = null;
            zone.StopRuntime();
        }
        lock (session)
        {
            session.Zones.Clear();
        }
        lock (Sync)
        {
            if (Sessions.TryGetValue(clan.Id, out TreasureSession? current) && ReferenceEquals(current, session))
            {
                Sessions.Remove(clan.Id);
            }
        }
    }
}
