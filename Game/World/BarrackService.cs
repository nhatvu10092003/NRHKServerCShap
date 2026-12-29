// ============================================================================
// Tệp: BarrackService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý doanh trại Trại Độc Nhãn của bang hội: mở phiên, tạo khu
//            riêng cho từng bang, sinh tướng giữ ngọc, tính thắng thua, rơi ngọc
//            rồng và đưa thành viên về nhà khi hết giờ.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.Tasks;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.World;

public static class BarrackService
{
    private const int SessionDurationSeconds = 1800;
    private const int RewardDurationSeconds = 300;
    private const int MinOriginalDamage = 300;
    private const int MinClanMembers = 5;
    private const byte MessageTimeBarrack = 0;

    private static readonly int[] BarrackMaps = { 53, 58, 59, 60, 61, 62, 55, 56, 54, 57 };

    private static readonly object Sync = new();
    private static readonly Dictionary<int, BarrackSession> Sessions = new();
    private static Timer? _timer;
    private static int _nextZoneId = 1000;

    private sealed class BarrackSession
    {
        public int ClanId { get; init; }
        public string OpenMemberName { get; init; } = string.Empty;
        public long OpenedAtMs { get; init; } = JavaTime.CurrentTimeMillis();
        public int CountDown { get; set; } = SessionDurationSeconds;
        public bool Running { get; set; } = true;
        public bool IsWinner { get; set; }
        public bool Rewarded { get; set; }
        public Dictionary<int, Zone> Zones { get; } = new();
    }

    public static bool HandleMenu(Player player, int key)
    {
        if (key == 601)
        {
            player.Service.SendOpenUISay((short)NpcNames.LINH_CANH,
                "1) Trại độc nhãn là nơi các ngươi không nên vào vì những tướng tá rất mạnh. Hahaha\b" +
                "2) Trong trại độc nhãn, mỗi vị tướng đều giữ ngọc rồng từ 4 sao đến 7 sao, tùy lúc\n" +
                "3) Nếu ngươi thích chết thì cứ việc vào. Nhưng ta chỉ cho vào mỗi ngày một lần thôi, để ngươi khỏi phải chết nhiều, hahaha.\b" +
                "4) Các vị tướng trong doanh trại rất mạnh nhé, các ngươi không đơn giản có thể đánh bại họ bằng cách bình thường như đánh quái được đâu\n" +
                "5) Muốn vào, ngươi phải đi cùng một người đồng đội cùng bang (phải đứng gần ngươi). Nhưng ta khuyên là nên đi 3-4 người cùng.\b" +
                "6) Mỗi lần vào, ngươi chỉ có 30 phút để đánh. Sau 30 phút mà ngươi vẫn không thắng, ta sẽ cho máy bay trở ngươi về nhà.",
                player.PetAvatar);
            return true;
        }
        if (key == 602)
        {
            EnterBarrack(player);
            return true;
        }
        return false;
    }

    public static void OpenLinhCanhMenu(Player player, short npcTemplateId, short avatar)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            player.Service.SendOpenUISay(npcTemplateId, "Chỉ tếp các bang hội, miễn tiếp khách vãng lai", avatar);
            return;
        }
        if (player.TaskMain.Id == 17)
        {
            TaskService.UpdateTask(player, 18);
        }
        if (clan.GetNumberMember() < MinClanMembers)
        {
            player.Service.SendOpenUISay(npcTemplateId,
                "Doanh trại chỉ dành cho bang hội có tối thiểu 5 thành viên", avatar);
            return;
        }
        player.Menus.Clear();
        string text;
        var session = GetSessionForToday(clan.Id);
        if (session is not null)
        {
            if (!session.Running)
            {
                string opened = DateTimeOffset.FromUnixTimeMilliseconds(session.OpenedAtMs)
                    .ToLocalTime().ToString("HH'h'mm");
                player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "OK", null));
                text = $"Bang hội của ngươi ngày hôm nay đã vào 1 lần rồi (thành viên {session.OpenMemberName}) lúc {opened}\n" +
                       "Nên ngươi không thể vào được nữa.\nHãy chờ ngày mai để có thể vào miễn phí.";
            }
            else
            {
                text = $"Bang hội của ngươi đang đánh trại độc nhãn\nThời gian còn lại là {session.CountDown / 60} phút. Ngươi có muốn tham gia không?";
                player.Menus.Add(new MenuEntry(602, "Tham gia", null));
                player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Không", null));
            }
        }
        else
        {
            text = "Hôm nay bang hội của ngươi chưa vào doanh trại lần nào. Ngươi có muốn vào không?\n" +
                   "Để vào ta khuyên ngươi nên có 3-4 người cùng bang đi cùng.";
            player.Menus.Add(new MenuEntry(602, "Vào\n(miễn phí)", null));
            player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Không", null));
        }
        player.Menus.Add(new MenuEntry(601, "Hướng\ndẫn\nthêm", null));
        player.Service.SendOpenUIConfirm(npcTemplateId, text, avatar,
            player.Menus.Select(m => m.Title).ToArray());
    }

    public static void OpenDocNhanMenu(Player player, short npcTemplateId, short avatar)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return;
        }
        BarrackSession? session;
        lock (Sync)
        {
            Sessions.TryGetValue(clan.Id, out session);
        }
        if (session is null || !session.Running)
        {
            return;
        }
        string text;
        if (session.IsWinner)
        {
            ClaimWin(session);
            text = "Ta chịu thua, nhưng các ngươi đừng có mong lấy được ngọc của ta\n" +
                   "ta đã giấu ngọc 4 sao và đống ngọc 7 sao trong doanh trại này...\n" +
                   "Các ngươi chỉ có 5 phút để tìm, đố các ngươi tìm ra hahaha";
        }
        else
        {
            text = "Các ngươi không thể thắng được bọn ta, hahaha";
        }
        player.Service.SendOpenUISay(npcTemplateId, text, avatar);
    }

    private static BarrackSession? GetSessionForToday(int clanId)
    {
        lock (Sync)
        {
            if (!Sessions.TryGetValue(clanId, out BarrackSession? session))
            {
                return null;
            }
            DateTime opened = DateTimeOffset.FromUnixTimeMilliseconds(session.OpenedAtMs).LocalDateTime;
            if (!session.Running && opened.Date != DateTime.Now.Date)
            {
                Sessions.Remove(clanId);
                return null;
            }
            return session;
        }
    }

    private static void EnterBarrack(Player player)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return;
        }
        if (player.Info.OriginalDamage < MinOriginalDamage)
        {
            player.Service.SendThongBao("Phải nâng sức đánh gốc lớn hơn 300");
            return;
        }
        BarrackSession? session = GetSessionForToday(clan.Id);
        if (session is null)
        {
            session = CreateSession(player, clan);
            if (session is null)
            {
                return;
            }
            var members = new List<Player>();
            int maxHp = 8000;
            int maxDamage = MinOriginalDamage;
            foreach (ClanMemberInfo member in clan.GetMembersSnapshot())
            {
                Player? online = SessionManager.FindChar(member.PlayerId);
                if (online is null || online.Zone is null || online.Zone != player.Zone)
                {
                    continue;
                }
                if (online.Info.OriginalDamage >= MinOriginalDamage)
                {
                    members.Add(online);
                }
                if (online.Info.HpFull > maxHp && online.Info.DamageFull >= MinOriginalDamage)
                {
                    maxHp = (int)Math.Min(int.MaxValue, online.Info.HpFull);
                    maxDamage = (int)Math.Min(int.MaxValue, online.Info.DamageFull);
                }
            }
            ConfigureSession(session, maxHp, maxDamage);
            foreach (Player member in members)
            {
                EnterMap(session, 53, member);
            }
            return;
        }
        if (!session.Running)
        {
            return;
        }
        if (!session.Zones.TryGetValue(53, out Zone? firstZone))
        {
            return;
        }
        player.TeleportToMap(53, 35, 432, firstZone.ZoneId);
    }

    private static BarrackSession? CreateSession(Player player, ClanInfo clan)
    {
        int zoneBase;
        lock (Sync)
        {
            if (Sessions.TryGetValue(clan.Id, out BarrackSession? existing))
            {
                DateTime opened = DateTimeOffset.FromUnixTimeMilliseconds(existing.OpenedAtMs).LocalDateTime;
                if (existing.Running || opened.Date == DateTime.Now.Date)
                {
                    return existing;
                }
                Sessions.Remove(clan.Id);
                RemoveZones(existing);
            }
            zoneBase = Interlocked.Increment(ref _nextZoneId) * 100;
            var session = new BarrackSession
            {
                ClanId = clan.Id,
                OpenMemberName = player.Name,
                CountDown = SessionDurationSeconds
            };
            for (int i = 0; i < BarrackMaps.Length; i++)
            {
                int mapId = BarrackMaps[i];
                TMap? map = ServerData.Current?.GetMap(mapId);
                if (map is null)
                {
                    continue;
                }
                Zone zone = ZoneManager.GetZone(map, zoneBase + i);
                zone.IsBarrackZone = true;
                zone.EnsureRuntime();
                session.Zones[mapId] = zone;
            }
            Sessions[clan.Id] = session;
            EnsureTimer();
            return session;
        }
    }

    private static void ConfigureSession(BarrackSession session, int maxHp, int maxDamage)
    {
        foreach (var pair in session.Zones)
        {
            int mapId = pair.Key;
            Zone zone = pair.Value;
            foreach (MobRuntime mob in zone.GetMobsSnapshot())
            {
                mob.MaxHp = (long)maxDamage * 10;
                mob.Hp = mob.MaxHp;
                mob.Damage1 = maxHp / 10;
                mob.Damage2 = mob.Damage1 - mob.Damage1 / 10;
            }
            switch (mapId)
            {
                case 59:
                    SpawnBoss(session, mapId, "Trung úy Trắng", 141, 142, 143,
                        maxDamage, maxHp, 20, 5, 927, 384, 3, (0, 7), (1, 7), (6, 3));
                    break;
                case 62:
                    SpawnBoss(session, mapId, "Trung úy Xanh lơ", 135, 136, 137,
                        maxDamage, maxHp, 20, 5, 843, 384, 3, (0, 7), (1, 7), (6, 3));
                    break;
                case 55:
                    SpawnBoss(session, mapId, "Trung úy Thép", 129, 130, 131,
                        maxDamage, maxHp, 50, 5, 456, 288, 3, (0, 7), (1, 7));
                    break;
                case 54:
                    SpawnBoss(session, mapId, "Ninja áo tím", 123, 124, 125,
                        maxDamage, (int)Math.Min(int.MaxValue, maxHp * 10L), 30, 5, 300, 312, 3, (0, 7), (1, 7));
                    break;
                case 57:
                    for (int r = 0; r < 4; r++)
                    {
                        SpawnBoss(session, mapId, "Robot vệ sĩ " + (r + 1), 138, 139, 140,
                            maxDamage, maxHp, 10, 5, (short)(350 + r * 90), 384, 3, (1, 7));
                    }
                    break;
            }
        }
    }

    private static void SpawnBoss(BarrackSession session, int mapId, string name,
        short head, short body, short leg, int maxDamage, int maxHp,
        int percentMiss, int crit, short x, short y, int defense,
        params (int TemplateId, int Point)[] skills)
    {
        if (!session.Zones.TryGetValue(mapId, out Zone? zone))
        {
            return;
        }
        long hp = (long)maxDamage * 100;
        long damage = Math.Max(1, maxHp / 20);
        BossManager.SpawnBarrackBoss(zone, name, head, body, leg, hp, 1_000_000, damage,
            defense, crit, percentMiss, x, y, skills);
    }

    private static void EnterMap(BarrackSession session, int mapId, Player player)
    {
        if (!session.Zones.TryGetValue(mapId, out Zone? zone))
        {
            return;
        }
        short x = 35;
        short y = 432;
        if (player.TaskMain.Id == 17)
        {
            TaskService.UpdateTask(player, 18);
        }
        player.TeleportToMap(mapId, x, y, zone.ZoneId);
        player.Service.MessageTime(MessageTimeBarrack, "Trại độc nhãn", (short)Math.Max(0, session.CountDown));
    }

    public static bool TryGetChangeMapZone(Zone currentZone, int mapId, out Zone? target)
    {
        target = null;
        if (!currentZone.IsBarrackZone)
        {
            return false;
        }
        lock (Sync)
        {
            foreach (BarrackSession session in Sessions.Values)
            {
                if (!session.Running)
                {
                    continue;
                }
                bool inSession = session.Zones.Values.Any(z => ReferenceEquals(z, currentZone));
                if (!inSession)
                {
                    continue;
                }
                return session.Zones.TryGetValue(mapId, out target);
            }
        }
        return false;
    }

    public static void OnBossKilled(Player bot, Player? killer)
    {
        if (bot.Zone is null || killer is null || killer.Zone is null)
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
            PlayerId = killer.Id,
            IsBarrack = true,
            ThrowTime = JavaTime.CurrentTimeMillis()
        };
        zone.AddItemMap(itemMap);
        zone.BroadcastItemMapAdd(itemMap);
    }

    public static void Tick()
    {
        List<(BarrackSession Session, List<Player> Players)> snapshot = new();
        lock (Sync)
        {
            foreach (BarrackSession session in Sessions.Values)
            {
                if (!session.Running)
                {
                    continue;
                }
                session.CountDown--;
                var players = new List<Player>();
                foreach (Zone zone in session.Zones.Values)
                {
                    players.AddRange(zone.GetPlayersSnapshot().Where(p => p.IsHuman));
                }
                snapshot.Add((session, players));
            }
        }
        foreach (var (session, players) in snapshot)
        {
            if (!session.IsWinner)
            {
                CheckWin(session);
            }
            if (session.Rewarded)
            {
                foreach (Player player in players)
                {
                    player.Service.MessageTime(MessageTimeBarrack, "Trại độc nhãn", (short)Math.Max(0, session.CountDown));
                }
            }
            if (session.CountDown <= 0)
            {
                Close(session);
                continue;
            }
            if (!session.Running)
            {
                continue;
            }
            foreach (Player player in players)
            {
                if (player.Zone is null || !player.Zone.IsBarrackZone)
                {
                    continue;
                }
                player.Service.MessageTime(MessageTimeBarrack, "Trại độc nhãn", (short)Math.Max(0, session.CountDown));
            }
        }
    }

    private static void CheckWin(BarrackSession session)
    {
        if (!session.Zones.TryGetValue(57, out Zone? lastZone))
        {
            return;
        }
        if (lastZone.HasAliveMob())
        {
            return;
        }
        foreach (Player p in lastZone.GetPlayersSnapshot())
        {
            if (p.IsBot && !p.IsDeadFlag)
            {
                return;
            }
        }
        session.IsWinner = true;
        foreach (Zone zone in session.Zones.Values)
        {
            foreach (Player p in zone.GetPlayersSnapshot())
            {
                if (p.IsHuman)
                {
                    p.Service.ServerMessage2("Mau đi tìm Độc Nhãn");
                }
            }
        }
    }

    private static void ClaimWin(BarrackSession session)
    {
        if (session.Rewarded)
        {
            return;
        }
        session.Rewarded = true;
        session.CountDown = RewardDurationSeconds;
        foreach (Zone zone in session.Zones.Values)
        {
            foreach (Player p in zone.GetPlayersSnapshot())
            {
                if (p.IsHuman)
                {
                    p.Service.ServerMessage2("Trại Độc Nhãn đã bị tiêu diệt, bạn có 5 phút để tìm kiếm viên ngọc 4 sao trước khi phi thuyền đến đón");
                    p.Service.MessageTime(MessageTimeBarrack, "Trại độc nhãn", (short)session.CountDown);
                }
            }
            var item = new Item((short)ItemNames.NGOC_RONG_7_SAO);
            item.SetDefaultOptions();
            item.Quantity = 1;
            TMap? map = zone.Map;
            short x = (short)Utils.Utils.NextInt(50, Math.Max(51, (map?.Width ?? 200) - 50));
            short y = map?.CollisionLand(x, 120) ?? 120;
            var itemMap = new ItemMapRuntime(zone.NextItemMapId())
            {
                Item = item,
                X = x,
                Y = y,
                PlayerId = -1,
                IsBarrack = true,
                ThrowTime = JavaTime.CurrentTimeMillis()
            };
            zone.AddItemMap(itemMap);
            zone.BroadcastItemMapAdd(itemMap);
        }
    }

    private static void Close(BarrackSession session)
    {
        lock (Sync)
        {
            if (!session.Running)
            {
                return;
            }
            session.Running = false;
            session.CountDown = 0;
        }
        foreach (Zone zone in session.Zones.Values)
        {
            foreach (Player p in zone.GetPlayersSnapshot())
            {
                if (!p.IsHuman)
                {
                    continue;
                }
                try
                {
                    p.Service.MessageTime(MessageTimeBarrack, "Trại độc nhãn", 0);
                    p.Service.SendThongBao("Đã hết thời gian, bạn sẽ được đưa về nhà");
                    p.GoHome();
                }
                catch (Exception ex)
                {
                    Log.Error("BarrackService.Close", ex);
                }
            }
        }
        RemoveZones(session);
    }

    private static void RemoveZones(BarrackSession session)
    {
        foreach (KeyValuePair<int, Zone> pair in session.Zones.ToList())
        {
            ZoneManager.RemoveZone(pair.Key, pair.Value.ZoneId);
        }
        session.Zones.Clear();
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
                    Log.Error("BarrackService.Tick", ex);
                }
            }, null, 1000, 1000);
        }
    }
}
