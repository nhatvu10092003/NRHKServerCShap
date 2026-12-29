// ============================================================================
// Tệp: Dhvt23Service.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Tổ chức giải Đại Hội Võ Thuật lần thứ 23: giữ chỗ, đếm ngược,
//            sinh đối thủ theo vòng, xử lý thắng/thua và đặt lại dữ liệu mỗi ngày.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;
using Db = NgocRongHoanKy.Database.Database;

namespace NgocRongHoanKy.Game.World;

public static class Dhvt23Service
{
    private sealed record BossSpec(string Name, short Head, short Body, short Leg,
        long Hp, long Mp, long Damage, int PercentDamage);

    private static readonly BossSpec[] Bosses =
    {
        new("Sói Hẹc Quyn", 394, 395, 396, 50_000_000, 20_000, 5_000, 5),
        new("Ở Dơ", 400, 401, 402, 100_000_000, 20_000, 10_000, 5),
        new("Xinbato", 359, 360, 361, 150_000_000, 20_000, 20_000, 5),
        new("ChaPa", 362, 363, 364, 200_000_000, 20_000, 25_000, 5),
        new("PonPut", 365, 366, 367, 250_000_000, 20_000, 30_000, 5),
        new("ChanXu", 371, 372, 373, 300_000_000, 20_000, 35_000, 5),
        new("TauPayPay", 92, 93, 94, 350_000_000, 20_000, 40_000, 10),
        new("Yamcha", 374, 375, 376, 400_000_000, 20_000, 15_000, 10),
        new("JackyChun", 356, 357, 358, 450_000_000, 20_000, 50_000, 10),
        new("ThienXinHang", 368, 369, 370, 500_000_000, 20_000, 20, 10),
        new("LiuLiu", 397, 398, 399, 550_000_000, 20_000, 55_000, 10),
        new("Bardock", 1018, 1019, 1020, 700_000_000, 20_000, 20, 10)
    };

    private sealed class Session
    {
        public Player Player { get; init; } = null!;
        public int Round { get; set; }
        public int TimeWait { get; set; } = 15;
        public int TimeMs { get; set; } = 180_000;
        public Player? Boss { get; set; }
        public long LastTickMs { get; set; }
        public bool Ended { get; set; }
    }

    private const long EntryGold = 500_000_000L;

    private static readonly object Sync = new();
    private static readonly Dictionary<int, Session> Sessions = new();
    private static Timer? _timer;

    public static long GetGold(int times) => EntryGold;

    public static bool IsInSession(Player player)
    {
        if (player is null)
        {
            return false;
        }
        lock (Sync)
        {
            return Sessions.ContainsKey(player.Id);
        }
    }

    public static void Start(Player player)
    {
        if (player is null)
        {
            return;
        }
        if (player.Session?.User is not null && player.Session.User.Activated == 0)
        {
            player.Service.SendThongBao("Bạn cần kích hoạt thành viên để sử dụng tính năng này");
            return;
        }
        lock (Sync)
        {
            if (Sessions.ContainsKey(player.Id))
            {
                return;
            }
        }
        long gold = GetGold(player.TimesOfDhvt23);
        if (player.Gold < gold)
        {
            player.Service.SendThongBao("Bạn không đủ vàng để tham gia");
            return;
        }
        TMap? map = ServerData.Current?.GetMap(MapNames.DAI_HOI_VO_THUAT_3);
        if (map is null)
        {
            return;
        }
        int zoneCount = Math.Max(1, map.ZoneNumber);
        int zoneId = 0;
        for (int i = 0; i < zoneCount; i++)
        {
            Zone candidate = ZoneManager.GetZone(map, i);
            if (candidate.Players.Count == 0)
            {
                zoneId = i;
                break;
            }
        }

        player.TimesOfDhvt23++;
        player.SubGold(gold);
        int round = player.RoundDhvt23;
        var session = new Session
        {
            Player = player,
            Round = round,
            LastTickMs = JavaTime.CurrentTimeMillis()
        };
        lock (Sync)
        {
            Sessions[player.Id] = session;
        }
        player.TeleportToMap(MapNames.DAI_HOI_VO_THUAT_3, 300, 264, zoneId);
        player.Service.SendThongBao("Đại hội võ thuật lần thứ 23 bắt đầu!");
        EnsureTimer();
    }

    private static void EnsureTimer()
    {
        lock (Sync)
        {
            _timer ??= new Timer(_ => Tick(), null, 500, 500);
        }
    }

    private static void Tick()
    {
        long now = JavaTime.CurrentTimeMillis();
        List<Session> snapshot;
        lock (Sync)
        {
            snapshot = Sessions.Values.ToList();
        }
        foreach (Session session in snapshot)
        {
            try
            {
                TickSession(session, now);
            }
            catch (Exception ex)
            {
                Log.Error($"Dhvt23Service.Tick(player={session.Player.Id})", ex);
            }
        }
    }

    private static void TickSession(Session s, long now)
    {
        if (s.Ended)
        {
            return;
        }
        Player player = s.Player;
        if (!player.IsOnline || player.Zone is null || player.Zone.MapId != MapNames.DAI_HOI_VO_THUAT_3)
        {
            Finish(s, false);
            return;
        }
        if (now - s.LastTickMs < 1000)
        {
            return;
        }
        s.LastTickMs = now;

        if (s.TimeWait > 0)
        {
            s.TimeWait--;
            switch (s.TimeWait)
            {
                case 13:
                    SpawnBoss(s);
                    break;
                case 11:
                    Notify(s, $"Trận đấu giữa {player.Name} vs {s.Boss?.Name} sắp diễn ra");
                    break;
                case 7:
                    Notify(s, "Xin quý vị khán giả cho 1 tràng pháo tay cổ vũ cho 2 đấu thủ nào");
                    break;
                case 4:
                    Notify(s, "Mọi người hãy ổn định chỗ ngồi, trận đấu sẽ bắt đầu sau 3 giây nữa");
                    break;
                case 3:
                    Notify(s, "Trận đấu bắt đầu");
                    break;
                case 2:
                    player.Move(300, 264);
                    s.Boss?.Move(475, 264);
                    break;
                case 1:
                    if (s.Boss is not null)
                    {
                        player.SetTypePk(3);
                        s.Boss.SetTypePk(3);
                        player.TestCharId = s.Boss.Id;
                        s.Boss.TestCharId = player.Id;
                        s.TimeMs = 181_000;
                    }
                    break;
            }
            return;
        }

        if (s.TimeMs > 0)
        {
            s.TimeMs -= 1000;
            if (s.TimeMs <= 0)
            {
                Finish(s, false);
            }
            return;
        }
        Finish(s, false);
    }

    private static void SpawnBoss(Session s)
    {
        if (s.Round >= Bosses.Length)
        {
            Finish(s, true);
            return;
        }
        Player player = s.Player;
        player.Info.Hp = player.Info.HpFull;
        player.Info.Mp = player.Info.MpFull;
        player.Service.LoadPoint();
        BossSpec spec = Bosses[s.Round];
        long damage = Math.Max(spec.Damage, player.Info.HpFull * spec.PercentDamage / 100);
        if (BossManager.SpawnDhvtBoss(player, spec.Name, spec.Head, spec.Body, spec.Leg,
                spec.Hp, spec.Mp, damage, 5, out Player? boss))
        {
            s.Boss = boss;
            boss?.Move(475, 264);
            player.Move(300, 264);
        }
    }

    private static void Notify(Session s, string text)
    {
        if (!s.Ended && s.Player.IsOnline)
        {
            s.Player.Service.AddBigMessage(s.Player.PetAvatar, text, 0, null, null);
        }
    }

    public static void OnBossDefeated(Player bot, Player? killer)
    {
        Session? s = null;
        lock (Sync)
        {
            foreach (Session session in Sessions.Values)
            {
                if (ReferenceEquals(session.Boss, bot))
                {
                    s = session;
                    break;
                }
            }
        }
        if (s is null || s.Ended || killer is null || killer.Id != s.Player.Id)
        {
            return;
        }
        s.Boss = null;
        s.Round++;
        s.Player.RoundDhvt23 = (byte)Math.Clamp(s.Round, 0, byte.MaxValue);
        if (s.Round < Bosses.Length)
        {
            s.TimeWait = 15;
            s.TimeMs = 180_000;
            s.LastTickMs = JavaTime.CurrentTimeMillis();
            s.Player.Info.Hp = s.Player.Info.HpFull;
            s.Player.Info.Mp = s.Player.Info.MpFull;
            s.Player.Service.LoadPoint();
            s.Player.SaveData();
            return;
        }
        Finish(s, true);
    }

    public static void OnPlayerDefeated(Player bot, Player victim)
    {
        Session? s = null;
        lock (Sync)
        {
            if (Sessions.TryGetValue(victim.Id, out Session? found) && ReferenceEquals(found.Boss, bot))
            {
                s = found;
            }
        }
        if (s is null)
        {
            return;
        }
        Finish(s, false);
    }

    private static void Finish(Session s, bool champion)
    {
        if (s.Ended)
        {
            return;
        }
        s.Ended = true;
        lock (Sync)
        {
            Sessions.Remove(s.Player.Id);
        }
        Player player = s.Player;
        Player? boss = s.Boss;
        s.Boss = null;
        if (boss is not null)
        {
            BossManager.DespawnDhvtBoss(boss);
        }
        player.TestCharId = -1;
        player.ClearPk();
        if (champion)
        {
            player.Service.SendThongBao("Bạn đã vô địch đại hội võ thuật lần thứ 23");
        }
        if (player.IsOnline)
        {
            player.SaveData();
        }
    }

    /// <summary>Đặt lại dữ liệu Đại Hội Võ Thuật 23 của toàn bộ người chơi vào 0h mỗi ngày.</summary>
    public static void ResetDaily()
    {
        try
        {
            Db.Execute("UPDATE nr_player SET dataDHVT23 = '[0,0,0,0]'");
        }
        catch (Exception ex)
        {
            Log.Error("Dhvt23Service.ResetDaily(nr_player)", ex);
        }
        try
        {
            Db.Execute("UPDATE nr_top_dhvt_sieu_hang_1 SET is_reward = 0");
        }
        catch (Exception ex)
        {
            Log.Error("Dhvt23Service.ResetDaily(nr_top_dhvt_sieu_hang_1)", ex);
        }
        foreach (Player player in SessionManager.GetPlayers())
        {
            player.RoundDhvt23 = 0;
            player.TimesOfDhvt23 = 0;
            player.IsGetChest = false;
            player.CountDhvtSieuHang = 1;
        }
        List<Session> active;
        lock (Sync)
        {
            active = Sessions.Values.ToList();
        }
        foreach (Session session in active)
        {
            Finish(session, false);
        }
    }
}
