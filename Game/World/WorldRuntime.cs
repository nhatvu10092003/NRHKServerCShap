// ============================================================================
// Tệp: WorldRuntime.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Phần mở rộng của Zone cho thế giới động: danh sách quái, vật phẩm trên
//            đất, bộ đếm mã, hồi sinh, hết hạn đồ rơi và vòng cập nhật mỗi giây theo khu.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.World;

public sealed partial class Zone
{
    private const int RuntimeTickMs = 1000;
    private const int ItemExpireMs = 40000;
    private const int DragonBallNamecExpireMs = 1800000;
    private const int RespawnDelayMs = 5000;

    private readonly object _runtimeSync = new();
    private readonly List<MobRuntime> _mobs = new();
    private readonly List<ItemMapRuntime> _items = new();
    private readonly List<ItemMapRuntime> _satellites = new();
    private readonly List<MobRuntime> _waitForRespawn = new();
    private int _autoIncreaseItemId;
    private long _lastSatelliteUpdate;
    private Timer? _runtimeTimer;

    /// <summary>Khóa dùng chung cho danh sách quái/vật phẩm của khu vực.</summary>
    public object SyncRoot => _runtimeSync;

    /// <summary>Khu vực đã có quái siêu (levelBoss) hay chưa.</summary>
    public bool IsHadSuperMob { get; set; }

    /// <summary>Cấp mã vật phẩm trên đất kế tiếp (bắt đầu từ 0 như autoIncrease của máy chủ gốc).</summary>
    public int NextItemMapId() => Interlocked.Increment(ref _autoIncreaseItemId) - 1;

    public List<MobRuntime> GetMobsSnapshot()
    {
        lock (_runtimeSync)
        {
            return _mobs.ToList();
        }
    }

    public List<ItemMapRuntime> GetItemsSnapshot()
    {
        lock (_runtimeSync)
        {
            return _items.ToList();
        }
    }

    public List<ItemMapRuntime> GetSatellitesSnapshot()
    {
        lock (_runtimeSync)
        {
            return _satellites.ToList();
        }
    }

    public List<Player> GetPlayersSnapshot()
    {
        lock (_runtimeSync)
        {
            return Players.ToList();
        }
    }

    public List<MobRuntime> GetWaitForRespawnSnapshot()
    {
        lock (_runtimeSync)
        {
            return _waitForRespawn.ToList();
        }
    }

    /// <summary>Khởi tạo quái và bộ đếm giờ của khu vực một lần duy nhất (nạp lười).</summary>
    public void EnsureRuntime()
    {
        lock (_runtimeSync)
        {
            if (_runtimeTimer is not null)
            {
                return;
            }
            InitialMobs();
            _runtimeTimer = new Timer(_ => SafeTick(), null, RuntimeTickMs, RuntimeTickMs);
        }
    }

    /// <summary>Dừng bộ đếm giờ của khu vực khi khu vực tạm thời bị gỡ khỏi bản đồ.</summary>
    public void StopRuntime()
    {
        lock (_runtimeSync)
        {
            _runtimeTimer?.Dispose();
            _runtimeTimer = null;
        }
    }

    /// <summary>Sinh quái theo danh sách MobCoordinate của bản đồ (khuôn mẫu Zone.initial).</summary>
    public void InitialMobs()
    {
        var map = Map;
        if (map is null)
        {
            return;
        }
        if (Treasure is not null)
        {
            TreasureService.InitializeMobs(this, Treasure);
            return;
        }
        foreach (var coordinate in map.Mobs)
        {
            AddMob(new MobRuntime(this, coordinate));
        }
    }

    public void AddMob(MobRuntime mob)
    {
        lock (_runtimeSync)
        {
            if (!_mobs.Contains(mob))
            {
                _mobs.Add(mob);
            }
        }
    }

    public void RemoveMob(MobRuntime mob)
    {
        lock (_runtimeSync)
        {
            _mobs.Remove(mob);
            _waitForRespawn.Remove(mob);
        }
    }

    public MobRuntime? FindMobById(int mobId)
    {
        foreach (var mob in GetMobsSnapshot())
        {
            if (mob.MobId == mobId)
            {
                return mob;
            }
        }
        return null;
    }

    public MobRuntime? FindMobByTemplateId(int templateId, bool includeDead = false)
    {
        foreach (var mob in GetMobsSnapshot())
        {
            if (mob.TemplateId == templateId && (includeDead || !mob.IsDead()))
            {
                return mob;
            }
        }
        return null;
    }

    public bool HasAliveMob()
    {
        foreach (var mob in GetMobsSnapshot())
        {
            if (!mob.IsDead())
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Khu vực có boss (nhân vật bot) đang tồn tại hay không (khuôn mẫu getListChar(TYPE_BOSS)).</summary>
    public bool HasBoss()
    {
        foreach (var player in GetPlayersSnapshot())
        {
            if (player.IsBot && !player.IsDeadFlag)
            {
                return true;
            }
        }
        return false;
    }

    public ItemMapRuntime? FindItemMapById(int id)
    {
        ItemMapRuntime? special = BlackDragonBallItem;
        if (IsBlackDragonBallZone && special is not null && special.Id == id)
        {
            return special;
        }
        foreach (var item in GetItemsSnapshot())
        {
            if (item.Id == id)
            {
                return item;
            }
        }
        return null;
    }

    public Player? FindCharById(int id)
    {
        foreach (var player in GetPlayersSnapshot())
        {
            if (player.Id == id)
            {
                return player;
            }
        }
        return null;
    }

    public void AddItemMap(ItemMapRuntime item)
    {
        lock (_runtimeSync)
        {
            if (item.Item.Template.Type == 22)
            {
                if (!_satellites.Contains(item))
                {
                    _satellites.Add(item);
                }
            }
            else if (!_items.Contains(item))
            {
                _items.Add(item);
            }
        }
    }

    public void RemoveItemMap(ItemMapRuntime item, bool isUpdate)
    {
        lock (_runtimeSync)
        {
            _items.Remove(item);
            _satellites.Remove(item);
        }
        if (isUpdate)
        {
            BroadcastItemMapRemove(item);
        }
    }

    public void AddWaitForRespawn(MobRuntime mob)
    {
        lock (_runtimeSync)
        {
            if (!_waitForRespawn.Contains(mob))
            {
                _waitForRespawn.Add(mob);
            }
        }
    }

    /// <summary>Thêm người chơi vào khu vực và gửi thông tin nhân vật giữa những người trong khu.</summary>
    public void RuntimeAddPlayer(Player player)
    {
        lock (_runtimeSync)
        {
            if (!Players.Contains(player))
            {
                Players.Add(player);
            }
        }
        player.Zone = this;
        player.LastZoneId = ZoneId;
        EnsureRuntime();
        foreach (var other in GetPlayersSnapshot())
        {
            if (ReferenceEquals(other, player))
            {
                continue;
            }
            if (other.Session is not null)
            {
                other.Session.SendMessage(Service.BuildPlayerAddMessage(player));
            }
            if (player.Session is not null)
            {
                player.Session.SendMessage(Service.BuildPlayerAddMessage(other));
            }
        }
    }

    /// <summary>Gỡ người chơi khỏi khu vực và báo PLAYER_REMOVE cho những người còn lại.</summary>
    public void RuntimeRemovePlayer(Player player)
    {
        if (IsBlackDragonBallZone)
        {
            OnBlackDragonBallLeave(player);
        }
        lock (_runtimeSync)
        {
            Players.Remove(player);
        }
        player.Zone = null;
        foreach (var other in GetPlayersSnapshot())
        {
            if (ReferenceEquals(other, player))
            {
                continue;
            }
            other.Service.PlayerRemove(player);
        }
    }

    /// <summary>Gửi một gói tin tới mọi người trong khu vực; mỗi người nhận một bản gói riêng.</summary>
    public void BroadcastToZone(Func<Message> build, Player? except = null)
    {
        foreach (var player in GetPlayersSnapshot())
        {
            if (ReferenceEquals(player, except))
            {
                continue;
            }
            var session = player.Session;
            if (session is null || !session.IsConnected)
            {
                continue;
            }
            try
            {
                var message = build();
                message.Writer.Flush();
                session.SendMessage(message);
            }
            catch (Exception ex)
            {
                Log.Error("Zone.BroadcastToZone", ex);
            }
        }
    }

    public void BroadcastItemMapAdd(ItemMapRuntime item) =>
        BroadcastToZone(() => Service.BuildItemMapAddMessage(item));

    public void BroadcastItemMapRemove(ItemMapRuntime item) =>
        BroadcastToZone(() => Service.BuildItemMapRemoveMessage(item));

    public void BroadcastAttackNpc(MobRuntime mob, long dame, bool isCrit, byte eff) =>
        BroadcastToZone(() => Service.BuildAttackNpcMessage(mob, dame, isCrit, eff));

    public void BroadcastMobDie(MobRuntime mob, long dame, bool isCrit, List<ItemMapRuntime> items) =>
        BroadcastToZone(() => Service.BuildMobDieMessage(mob, dame, isCrit, items));

    public void BroadcastMobLive(MobRuntime mob) =>
        BroadcastToZone(() => Service.BuildMobLiveMessage(mob));

    public void BroadcastSetEffect(int id, byte status, byte type, short effId) =>
        BroadcastToZone(() => Service.BuildSetEffectMessage(id, status, type, effId));

    public void BroadcastSetEffect(int id, byte status, byte type, short effId, int holderId) =>
        BroadcastToZone(() => Service.BuildSetEffectMessage(id, status, type, effId, holderId));

    public void BroadcastChangeBodyMob(MobRuntime mob, byte type) =>
        BroadcastToZone(() => Service.BuildChangeBodyMobMessage(mob, type));

    public void BroadcastPlayerDie(Player victim) =>
        BroadcastToZone(() => Service.BuildPlayerDieMessage(victim));

    public void BroadcastTypePk(Player player) =>
        BroadcastToZone(() => Service.BuildUpdateTypePkMessage(player));

    public void BroadcastNpcHide(byte npcId, bool isHide) =>
        BroadcastToZone(() => Service.BuildNpcHideMessage(npcId, isHide));

    public void BroadcastReturnPointMap(Player player) =>
        BroadcastToZone(() => Service.BuildReturnPointMapMessage(player), player);

    public void BroadcastSetPosition(Player player, byte type) =>
        BroadcastToZone(() => Service.BuildSetPositionMessage(player, type));

    public void BroadcastAttackPlayer(Player target, long dameHit, bool isCrit, byte eff) =>
        BroadcastToZone(() => Service.BuildAttackPlayerMessage(target, dameHit, isCrit, eff));

    public void BroadcastMobMeUpdate(Player player, object? target, long dame, byte skillId, byte type) =>
        BroadcastToZone(() => Service.BuildMobMeUpdateMessage(player, target, dame, skillId, type));

    private void SafeTick()
    {
        try
        {
            Tick();
        }
        catch (Exception ex)
        {
            Log.Error($"Zone.Tick map={MapId} zone={ZoneId}", ex);
        }
    }

    /// <summary>Cập nhật khu vực mỗi giây: quái, hồi sinh và thời hạn vật phẩm trên đất.</summary>
    public void Tick()
    {
        long now = JavaTime.CurrentTimeMillis();
        foreach (var mob in GetMobsSnapshot())
        {
            if (mob.Status == 4)
            {
                mob.Update();
            }
        }

        // Hồi sinh quái đã chết sau 5 giây; khu doanh trại và hang kho báu không hồi sinh
        var respawnReady = new List<MobRuntime>();
        bool isBarrack = Map is not null && Map.IsBarrack();
        bool noRespawn = isBarrack || IsTreasureZone;
        lock (_runtimeSync)
        {
            if (!noRespawn)
            {
                foreach (var mob in _waitForRespawn)
                {
                    if (now - mob.DeadTime >= RespawnDelayMs)
                    {
                        respawnReady.Add(mob);
                    }
                }
                foreach (var mob in respawnReady)
                {
                    _waitForRespawn.Remove(mob);
                }
            }
        }
        foreach (var mob in respawnReady)
        {
            mob.Respawn();
            BroadcastMobLive(mob);
        }

        // Xóa vật phẩm trên đất khi hết thời hạn (Ngọc Rồng Namec giữ lâu hơn)
        foreach (var item in GetItemsSnapshot())
        {
            long expire = item.IsDragonBallNamec ? DragonBallNamecExpireMs : ItemExpireMs;
            if (now - item.ThrowTime > expire)
            {
                RemoveItemMap(item, true);
            }
        }
        foreach (var satellite in GetSatellitesSnapshot())
        {
            if (now - satellite.ThrowTime >= DragonBallNamecExpireMs)
            {
                satellite.IsPickedUp = true;
                RemoveItemMap(satellite, true);
            }
        }
        if (now - _lastSatelliteUpdate >= 10000)
        {
            _lastSatelliteUpdate = now;
            UpdateSatellite(now);
        }

        foreach (var player in GetPlayersSnapshot())
        {
            player.TickEffects();
            MabuEggService.Tick(player, now);
            BabidiService.TickPlayer(player);
            BoMongService.Tick(player, now);
            player.CheckTaskPowerThresholds();
        }
        MiniDiscipleService.Tick(this, now);
        DiscipleBotService.Tick(this, now);
        BabidiService.TickZone(this, now);
        BossManager.TickZone(this, now);
        if (IsTreasureZone && MapId == MapNames.DONG_HAI_TAC)
        {
            TreasureService.HandleTrap(this, now);
        }
    }

    /// <summary>Hồi HP/MP định kỳ cho chủ vệ tinh và đồng bang trong bán kính (khuôn mẫu Zone.updateSatellite).</summary>
    private void UpdateSatellite(long now)
    {
        _ = now;
        var players = GetPlayersSnapshot();
        foreach (var satellite in GetSatellitesSnapshot())
        {
            var owner = satellite.Owner;
            if (owner is null)
            {
                continue;
            }
            if (owner.ClanRef is not null)
            {
                foreach (var member in players)
                {
                    if (member.IsDeadFlag || member.ClanRef is null || !ReferenceEquals(member.ClanRef, owner.ClanRef))
                    {
                        continue;
                    }
                    ApplySatelliteEffect(satellite, member);
                }
            }
            else if (owner.Session is not null)
            {
                ApplySatelliteEffect(satellite, owner);
            }
        }
    }

    private static void ApplySatelliteEffect(ItemMapRuntime satellite, Player player)
    {
        int distance = Utils.Utils.GetDistance(satellite.X, satellite.Y, player.X, player.Y);
        if (distance >= satellite.R)
        {
            return;
        }
        if (satellite.Item.Template.Id == 342)
        {
            player.Info.Recovery(PlayerInfo.MpType, 5);
        }
        else if (satellite.Item.Template.Id == 345)
        {
            player.Info.Recovery(PlayerInfo.HpType, 5);
        }
    }
}
