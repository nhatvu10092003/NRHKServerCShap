// ============================================================================
// Tệp: MobRuntime.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Thực thể quái đang hoạt động trong khu vực (khuôn mẫu Mob): chỉ số,
//            trạng thái, tấn công người chơi, chết, rơi vật phẩm và hồi sinh.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Tasks;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.World;

public sealed class MobRuntime
{
    private static int _allCountMob = -1000000000;
    private readonly object _mobLock = new();

    /// <summary>Mã quái giảm dần trên toàn máy chủ, giống bộ đếm allCountMob của máy chủ gốc.</summary>
    public static int NextMobId() => Interlocked.Decrement(ref _allCountMob) + 1;

    public Zone Zone { get; }
    public int MobId { get; set; }
    public byte TemplateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte Level { get; set; }
    public long Hp { get; set; }
    public long MaxHp { get; set; }
    public long HpDefault { get; set; }
    public short X { get; set; }
    public short Y { get; set; }

    /// <summary>0: đã chết, 4: đang đứng chiến đấu.</summary>
    public byte Status { get; set; } = 4;

    public byte LevelBoss { get; set; }
    public byte Sys { get; set; }
    public bool IsDisable { get; set; }
    public bool IsDontMove { get; set; }
    public bool IsFire { get; set; }
    public bool IsIce { get; set; }
    public bool IsWind { get; set; }
    public bool IsBoss { get; set; }
    public string BossClassName { get; set; } = string.Empty;
    public long Damage1 { get; set; }
    public long Damage2 { get; set; }
    public long DeadTime { get; set; }
    public long LastTimeAttack { get; set; }
    public int AttackDelay { get; set; } = 2000;
    public int Seconds { get; set; }
    public bool IsFreeze { get; set; }
    public bool IsSleep { get; set; }
    public bool IsBlind { get; set; }
    public bool IsHeld { get; set; }
    public HoldRuntime? Hold { get; set; }
    public bool IsChangeBody { get; set; }
    public short Body { get; set; } = -1;
    public int DameDown { get; set; }
    public int PercentDamage { get; set; }
    public int MobType { get; set; }
    public bool IsMobMe { get; set; }
    public int TimeLive { get; set; }

    public List<Player> ListPlayer { get; } = new();
    public List<ItemMapRuntime> Items { get; } = new();

    private sealed class MobItemTime
    {
        public int Id { get; set; }
        public int Icon { get; set; }
        public int Seconds { get; set; }
    }

    private readonly List<MobItemTime> _itemTimes = new();

    public MobRuntime(Zone zone, MobCoordinate coordinate)
    {
        Zone = zone;
        MobId = NextMobId();
        TemplateId = coordinate.TemplateId;
        X = coordinate.X;
        Y = coordinate.Y;
        var template = ServerData.Current?.GetMobTemplate(coordinate.TemplateId);
        Name = template?.Name ?? string.Empty;
        Level = template?.Level ?? (byte)Math.Clamp(coordinate.Level, 0, 255);
        HpDefault = coordinate.HpMax > 0 ? coordinate.HpMax : (template?.Hp ?? 1);
        if (HpDefault <= 0)
        {
            HpDefault = 1;
        }
        // Mộc nhân là mục tiêu tutorial, không được rơi về HP=1 từ template
        // vì sẽ bị nhánh bảo vệ đòn đầu biến sát thương 10 thành 0 (hiển thị Hụt).
        if (TemplateId == MobNames.MOC_NHAN && HpDefault < 100)
        {
            HpDefault = 100;
        }
        MobType = template?.Type ?? 0;
        PercentDamage = 100;
        SetDefault();
    }

    public MobRuntime(Zone zone, byte templateId, int mobId, short x, short y)
    {
        Zone = zone;
        MobId = mobId;
        TemplateId = templateId;
        X = x;
        Y = y;
        var template = ServerData.Current?.GetMobTemplate(templateId);
        Name = template?.Name ?? string.Empty;
        Level = template?.Level ?? 0;
        HpDefault = template?.Hp ?? 1;
        if (HpDefault <= 0)
        {
            HpDefault = 1;
        }
        if (TemplateId == MobNames.MOC_NHAN && HpDefault < 100)
        {
            HpDefault = 100;
        }
        Hp = MaxHp = HpDefault;
        MobType = template?.Type ?? 0;
        PercentDamage = 100;
    }

    public void SetDefault()
    {
        Status = 4;
        Hp = MaxHp = HpDefault;
        LevelBoss = 0;
        IsBoss = false;
        BossClassName = string.Empty;
        Sys = 0;
        Damage1 = Hp / 20;
        Damage2 = Damage1 - Damage1 / 10;
        if (TemplateId == 70)
        {
            // Hirudegarn: sát thương cố định như máy chủ gốc
            Damage1 = 5000;
            Damage2 = 5000;
        }
    }

    public void SetLevelBoss()
    {
        LevelBoss = 0;
        IsBoss = false;
        BossClassName = string.Empty;
        if (Zone.IsHadSuperMob)
        {
            return;
        }
        if (Zone.Map is not null && Zone.Map.IsBarrack())
        {
            return;
        }
        if (Level >= 7 && Utils.Utils.NextInt(10) == 0)
        {
            LevelBoss = 1;
            IsBoss = true;
            BossClassName = Name;
            Zone.IsHadSuperMob = true;
        }
    }

    /// <summary>Thêm hoặc làm mới hiệu ứng thời gian trên quái (khuôn mẫu Mob.addItemTime).</summary>
    public void AddItemTime(int id, int icon, int seconds)
    {
        lock (_itemTimes)
        {
            foreach (var item in _itemTimes)
            {
                if (item.Id == id)
                {
                    item.Seconds = seconds;
                    return;
                }
            }
            _itemTimes.Add(new MobItemTime { Id = id, Icon = icon, Seconds = seconds });
        }
    }

    public void SetTimeForItemtime(int id, int seconds)
    {
        lock (_itemTimes)
        {
            foreach (var item in _itemTimes)
            {
                if (item.Id == id)
                {
                    item.Seconds = seconds;
                    break;
                }
            }
        }
    }

    public bool HasItemTime(int id)
    {
        lock (_itemTimes)
        {
            foreach (var item in _itemTimes)
            {
                if (item.Id == id)
                {
                    return true;
                }
            }
        }
        return false;
    }

    public void Respawn()
    {
        Status = 4;
        Items.Clear();
        SetLevelBoss();
        Hp = MaxHp;
    }

    public void SetBody(short body)
    {
        Body = body;
        IsChangeBody = true;
    }

    public void ClearBody() => IsChangeBody = false;

    public void ClearEffect()
    {
        SetTimeForItemtime(ItemTimeNames.THOI_MIEN, 0);
        SetTimeForItemtime(ItemTimeNames.DICH_CHUYEN_TUC_THOI, 0);
        SetTimeForItemtime(ItemTimeNames.SOCOLA, 0);
        Hold?.Close();
    }

    public void AddChar(Player player)
    {
        lock (_mobLock)
        {
            if (!ListPlayer.Contains(player))
            {
                ListPlayer.Add(player);
            }
        }
    }

    public List<Player> GetChars()
    {
        var list = new List<Player>();
        lock (_mobLock)
        {
            foreach (var player in ListPlayer)
            {
                if (player.IsDeadFlag || !ReferenceEquals(player.Zone, Zone))
                {
                    continue;
                }
                if (Utils.Utils.GetDistance(X, Y, player.X, player.Y) < 500)
                {
                    list.Add(player);
                }
            }
        }
        return list;
    }

    public bool IsDead() => Status == 0;

    public bool MeCantAttack() => !IsFreeze && !IsSleep && !IsHeld && !IsBlind;

    /// <summary>Vòng cập nhật mỗi giây của quái: đếm thời gian hiệu ứng và tự tấn công người chơi.</summary>
    public void Update()
    {
        if (Seconds > 0)
        {
            Seconds--;
            if (Seconds == 0)
            {
                IsFreeze = false;
            }
        }
        lock (_itemTimes)
        {
            List<MobItemTime>? expired = null;
            foreach (var item in _itemTimes)
            {
                item.Seconds--;
                if (item.Seconds > 0)
                {
                    continue;
                }
                switch (item.Id)
                {
                    case ItemTimeNames.THOI_MIEN:
                        IsSleep = false;
                        Zone.BroadcastSetEffect(MobId, SkillHold.RemoveEffect, SkillHold.Monster, 41);
                        break;
                    case ItemTimeNames.DICH_CHUYEN_TUC_THOI:
                        IsBlind = false;
                        Zone.BroadcastSetEffect(MobId, SkillHold.RemoveEffect, SkillHold.Monster, 40);
                        break;
                    case ItemTimeNames.SOCOLA:
                        ClearBody();
                        Zone.BroadcastChangeBodyMob(this, 0);
                        break;
                }
                (expired ??= new List<MobItemTime>()).Add(item);
            }
            if (expired is not null)
            {
                foreach (var item in expired)
                {
                    _itemTimes.Remove(item);
                }
            }
        }
        if (Status == 4 && LevelBoss == 0)
        {
            long now = JavaTime.CurrentTimeMillis();
            if (now - LastTimeAttack > AttackDelay)
            {
                LastTimeAttack = now;
                if (Zone.GetPlayersSnapshot().Count > 0 && TemplateId != MobNames.MOC_NHAN && MeCantAttack())
                {
                    Attack((Player?)null);
                }
            }
        }
    }

    /// <summary>Quái tự tấn công người chơi gần nhất (khuôn mẫu Mob.attack(Player)).</summary>
    public void Attack(Player? target)
    {
        try
        {
            if (target is null)
            {
                var chars = GetChars();
                if (chars.Count > 0)
                {
                    target = chars[Utils.Utils.NextInt(chars.Count)];
                }
                else if (MaxHp >= 6000)
                {
                    int closest = -1;
                    foreach (var enemy in Zone.GetPlayersSnapshot())
                    {
                        if (enemy.IsDeadFlag || enemy.IsInvisible || enemy.IsVoHinh
                            || enemy.CheckEffectOfSatellite(344) > 0)
                        {
                            continue;
                        }
                        int distance = Utils.Utils.GetDistance(X, Y, enemy.X, enemy.Y);
                        if (distance > 60)
                        {
                            continue;
                        }
                        if (closest == -1 || distance < closest)
                        {
                            closest = distance;
                            target = enemy;
                        }
                    }
                }
            }
            if (target is null || !ReferenceEquals(target.Zone, Zone))
            {
                return;
            }

            bool isMiss = Utils.Utils.NextInt(100) < (target.Info.PercentMiss + 5);
            long dameHp = Utils.Utils.NextLong(Damage2, Damage1);
            if (IsChangeBody)
            {
                dameHp -= Utils.Utils.PercentOf(dameHp, DameDown);
            }
            dameHp -= target.Info.DefenseFull;
            if (dameHp <= 0)
            {
                dameHp = 1;
            }
            if (target.CheckEffectOfSatellite(344) > 0)
            {
                dameHp -= dameHp / 5;
            }
            if (target.IsBuaDaTrau)
            {
                dameHp /= 2;
            }
            if (target.Master?.IsBuaDeTu == true)
            {
                dameHp /= 2;
            }
            if (target.IsGiapXen)
            {
                dameHp /= 2;
            }
            dameHp -= Utils.Utils.PercentOf(dameHp, target.Info.GetOption(94));
            if (target.Info.GetOption(157) > 0)
            {
                long percentMp = target.Info.MpFull > 0 ? target.Info.Mp * 100 / target.Info.MpFull : 0;
                if (percentMp < 20)
                {
                    dameHp -= Utils.Utils.PercentOf(dameHp, target.Info.GetOption(157));
                }
            }
            if (target.Master?.IsBuaManhMe == true)
            {
                dameHp /= 2;
            }
            if (LevelBoss != 0)
            {
                dameHp = target.Info.HpFull / 10;
            }
            if (Zone.Map is not null && Zone.Map.IsNguHanhSon())
            {
                dameHp = target.Info.Hp / 20;
            }
            if (target.IsBuaBatTu)
            {
                if (target.Info.Hp == 1)
                {
                    isMiss = true;
                }
                if (dameHp >= target.Info.Hp)
                {
                    dameHp = target.Info.Hp - 1;
                }
            }
            dameHp = target.Injure(null, this, dameHp);
            if (target.LimitDame != -1)
            {
                isMiss = true;
            }
            if (target.IsMiniDisciple && Zone.Map?.IsMapPet() == true)
            {
                isMiss = true;
            }
            if (dameHp > 0)
            {
                dameHp = target.Injure(null, this, dameHp);
                long reactDame = Utils.Utils.PercentOf(dameHp, target.Info.GetOption(97));
                if (reactDame >= Hp)
                {
                    reactDame = Hp - 1;
                }
                if (reactDame > 0)
                {
                    if (Hp > 1)
                    {
                        Hp -= reactDame;
                        Zone.BroadcastAttackNpc(this, reactDame, false, 36);
                    }
                    else if (Hp == 1)
                    {
                        Zone.BroadcastAttackNpc(this, -1, false, 36);
                    }
                }
            }
            if (!isMiss && target.IsProtected)
            {
                dameHp = 1;
                if (dameHp >= target.Info.Hp)
                {
                    isMiss = true;
                }
            }
            int dameMp = 0;
            if (!isMiss)
            {
                lock (Zone.SyncRoot)
                {
                    if (IsDead() || target.IsDeadFlag)
                    {
                        return;
                    }
                    target.Info.Hp -= dameHp;
                    target.Info.Mp -= dameMp;
                    AttackNotify(target, dameHp, dameMp);
                    if (target.Info.Hp <= 0)
                    {
                        target.Info.Hp = 0;
                        target.Killed(null);
                        target.StartDie();
                    }
                }
            }
            else
            {
                Zone.BroadcastAttackNpc(this, -1, false, unchecked((byte)-1));
            }
        }
        catch (Exception ex)
        {
            Log.Error("MobRuntime.Attack", ex);
        }
    }

    /// <summary>Quái phụ thể (mobMe) của người chơi tấn công mục tiêu là người chơi hoặc quái.</summary>
    public void Attack(Player owner, object obj)
    {
        try
        {
            var skill = owner.Select;
            if (skill is null)
            {
                return;
            }
            int skillId = skill.Template.Id;
            if (skillId != SkillIds.ChieuDamDemon && skillId != SkillIds.ChieuMasenko && skillId != SkillIds.LienHoan
                && skillId != SkillIds.ChieuDamDragon && skillId != SkillIds.ChieuKamejoko && skillId != SkillIds.KaioKen
                && skillId != SkillIds.ChieuDamGalick && skillId != SkillIds.ChieuAntomic)
            {
                return;
            }
            long dame = Utils.Utils.PercentOf(owner.Info.DamageFull, PercentDamage);
            if (owner.Info.IsSetPikkoroDaimao)
            {
                dame += Utils.Utils.PercentOf(dame, 100);
            }
            if (obj is Player target)
            {
                if (target.IsDeadFlag)
                {
                    return;
                }
                lock (Zone.SyncRoot)
                {
                    if (target.LimitDame != -1)
                    {
                        return;
                    }
                    if (target.IsProtected && dame >= target.Info.Hp)
                    {
                        dame = target.Info.Hp - 1;
                    }
                    dame = target.Injure(null, this, dame);
                    target.Info.Hp -= dame;
                    if (target.Info.Hp <= 0)
                    {
                        target.Info.Hp = 0;
                        owner.KillPlayer(target);
                        target.Killed(owner);
                        target.StartDie();
                    }
                    owner.Service.MobMeUpdate(owner, target, dame, unchecked((byte)-1), 2);
                }
            }
            else if (obj is MobRuntime mobTarget)
            {
                if (mobTarget.Zone.Map is null || mobTarget.IsDead())
                {
                    return;
                }
                if (mobTarget.TemplateId == MobNames.HIRUDEGARN)
                {
                    return;
                }
                if (mobTarget.TemplateId == MobNames.MOC_NHAN)
                {
                    dame = 10;
                }
                lock (Zone.SyncRoot)
                {
                    mobTarget.Hp -= dame;
                    if (mobTarget.Hp <= 0)
                    {
                        mobTarget.StartDie(dame, false, owner);
                    }
                    owner.Service.MobMeUpdate(owner, mobTarget, dame, unchecked((byte)-1), 3);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("MobRuntime.Attack(owner)", ex);
        }
    }

    /// <summary>Gửi NPC_ATTACK_ME cho nạn nhân và NPC_ATTACK_PLAYER cho những người còn lại trong khu vực.</summary>
    public void AttackNotify(Player victim, long dameHp, int dameMp)
    {
        victim.Service.MobAttackPlayer(this, victim, dameHp, dameMp);
        Zone.BroadcastToZone(() => Service.BuildNpcAttackPlayerMessage(MobId, victim.Id, victim.Info.Hp, dameMp), victim);
    }

    /// <summary>Quái chết: rơi đồ, phát gói NPC_DIE và đưa vào danh sách chờ hồi sinh.</summary>
    public void StartDie(long dame, bool isCrit, Player? killer)
    {
        try
        {
            killer?.KillMob(this);
            if (killer is not null)
            {
                BoMongService.OnKillMob(killer, this);
            }
            if (TemplateId != MobNames.MOC_NHAN)
            {
                ThrowItem(killer);
            }
            lock (_mobLock)
            {
                ListPlayer.Clear();
            }
            Status = 0;
            Hp = 0;
            if (LevelBoss == 1)
            {
                Zone.IsHadSuperMob = false;
            }
            ClearBody();
            ClearEffect();
            DeadTime = JavaTime.CurrentTimeMillis();
            List<ItemMapRuntime> deathItems = Items.ToList();
            Zone.BroadcastMobDie(this, dame, isCrit, deathItems);
            if (killer is not null && (killer.IsBuaThuHut || killer.IsAutoPlay))
            {
                foreach (var itemMap in deathItems)
                {
                    if (!itemMap.IsPickedUp)
                    {
                        killer.PickItemRuntime(itemMap, 10);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("MobRuntime.StartDie", ex);
        }
        finally
        {
            Zone.AddWaitForRespawn(this);
        }
    }

    /// <summary>Rơi vật phẩm khi quái chết (khuôn mẫu Mob.throwItem).</summary>
    public void ThrowItem(Player? killer)
    {
        try
        {
            if (killer is null || killer.IsBot || Zone.Map is null)
            {
                return;
            }
            var map = Zone.Map;
            var service = killer.Service;

            // Hirudegarn rơi áo thần linh
            if (TemplateId == 70)
            {
                if (Utils.Utils.IsTrue(5, 100))
                {
                    int[] aoThan = { ItemNames.AO_THAN_LINH, ItemNames.AO_THAN_NAMEC, ItemNames.AO_THAN_XAYDA };
                    var itemReward = new Item((short)aoThan[Utils.Utils.NextInt(aoThan.Length)]);
                    itemReward.SetDefaultOptions();
                    var itemMapReward = new ItemMapRuntime(Zone.NextItemMapId())
                    {
                        Item = itemReward,
                        PlayerId = Math.Abs(killer.Id),
                        X = X,
                        Y = Y
                    };
                    Zone.AddItemMap(itemMapReward);
                    Zone.BroadcastItemMapAdd(itemMapReward);
                }
                return;
            }

            // Vật phẩm nhiệm vụ
            if (killer.TaskMain is not null)
            {
                int itemTask = -1;
                int gender = Math.Clamp((int)killer.Gender, 0, 2);
                if (killer.TaskMain.Id == 2 && killer.TaskMain.Index == 0)
                {
                    int mobTemplateId = new[] { MobNames.KHUNG_LONG, MobNames.LON_LOI, MobNames.QUY_DAT }[gender];
                    if (TemplateId == mobTemplateId)
                    {
                        itemTask = ItemNames.DUI_GA;
                    }
                }
                if (killer.TaskMain.Id == 8 && killer.TaskMain.Index == 1)
                {
                    int mobTemplateId = new[] { MobNames.PHI_LONG_ME, MobNames.QUY_BAY_ME, MobNames.THAN_LAN_ME }[gender];
                    if (TemplateId == mobTemplateId)
                    {
                        if (Utils.Utils.NextInt(2) == 0)
                        {
                            itemTask = ItemNames.NGOC_RONG_7_SAO;
                            killer.TaskNext();
                        }
                        else
                        {
                            service.SendThongBao(TaskText.TASK_8_1[gender]);
                        }
                    }
                }
                if (killer.TaskMain.Id == 14 && killer.TaskMain.Index == 1)
                {
                    int mobTemplateId = new[] { MobNames.OC_MUON_HON, MobNames.OC_SEN, MobNames.HEO_XAYDA_ME }[gender];
                    if (TemplateId == mobTemplateId)
                    {
                        if (Utils.Utils.NextInt(10) == 0)
                        {
                            itemTask = ItemNames.TRUYEN_TRANH;
                            service.SendThongBao("Bạn đã tìm thấy cuốn truyện rồi, hãy click đôi vào đối tượng để lấy");
                        }
                        else
                        {
                            service.SendThongBao(TaskText.TASK_14_1[gender]);
                        }
                    }
                }
                if (itemTask != -1)
                {
                    var item = new Item((short)itemTask);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, true);
                }
            }

            // Bản đồ 1, 8, 15 luôn rơi đùi gà nướng
            if (map.MapId == 1 || map.MapId == 8 || map.MapId == 15)
            {
                var item = new Item(ItemNames.DUI_GA_NUONG);
                item.SetDefaultOptions();
                item.Quantity = 1;
                DropFromMob(killer, item, true);
            }

            // Bùa may rơi capsule kĩ bi ở các bản đồ tương lai
            if (killer.IsMayDo && map.IsFuture() && Utils.Utils.NextInt(20) == 0)
            {
                var capsule = new Item((short)ItemNames.VIEN_CAPSULE_KI_BI);
                capsule.SetDefaultOptions();
                capsule.Quantity = 1;
                DropFromMob(killer, capsule, false);
                if (killer.TaskMain is not null && killer.TaskMain.Id == 26 && killer.TaskMain.Index == 0)
                {
                    killer.UpdateTaskCount(1);
                }
            }

            if (map.MapId == 183 || map.MapId == 184)
            {
                int rateRandom = HasActiveTitle(killer, ItemNames.DANH_HIEU_THIEN_TU) ? 3 : 1;
                if (Utils.Utils.IsTrue(rateRandom, 3000))
                {
                    var item = new Item(ItemNames.MA_QUAI);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
                if (Utils.Utils.IsTrue(rateRandom, 30000))
                {
                    var item = new Item(ItemNames.TINH_THE);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
            }

            if (map.IsMapThoiKhong())
            {
                if (Utils.Utils.IsTrue(1, 3000))
                {
                    var item = new Item(ItemNames.HON_LINH_THU);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
                if (Utils.Utils.IsTrue(1, 25000))
                {
                    var item = new Item(ItemNames.THANG_TINH_THACH);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
            }

            if (map.IsMapPet())
            {
                DropPetCostume(killer, DropRateRepository.Current.PetFinal4s, 4, 4);
                DropPetCostume(killer, DropRateRepository.Current.PetFinal5s, 5, 5);
                DropPetCostume(killer, DropRateRepository.Current.PetFinal6s, 6, 6);
                DropPetCostume(killer, DropRateRepository.Current.PetFinal7s, 7, 7);
                DropPetCostume(killer, DropRateRepository.Current.PetFinal8s, 8, 8);
                if (Utils.Utils.IsTrue(1, DropRateRepository.Current.PetDivine))
                {
                    var item = new Item((short)RollWeighted(DoThanLinhItems));
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
                if (Utils.Utils.IsTrue(1, DropRateRepository.Current.PetDestroy))
                {
                    int[][] huyDiet =
                    {
                        new[] { ItemNames.AO_HUY_DIET_TD, ItemNames.QUAN_HUY_DIET_TD, ItemNames.GANG_HUY_DIET_TD, ItemNames.GIAY_HUY_DIET_TD, ItemNames.NHAN_HUY_DIET },
                        new[] { ItemNames.AO_HUY_DIET_NM, ItemNames.QUAN_HUY_DIET_NM, ItemNames.GANG_HUY_DIET_NM, ItemNames.GIAY_HUY_DIET_NM, ItemNames.NHAN_HUY_DIET },
                        new[] { ItemNames.AO_HUY_DIET_XD, ItemNames.QUAN_HUY_DIET_XD, ItemNames.GANG_HUY_DIET_XD, ItemNames.GIAY_HUY_DIET_XD, ItemNames.NHAN_HUY_DIET }
                    };
                    int[] arr = huyDiet[Math.Clamp((int)killer.Gender, 0, huyDiet.Length - 1)];
                    var item = new Item((short)arr[Utils.Utils.NextInt(arr.Length)]);
                    item.SetDefaultOptions();
                    item.AddItemOption(new ItemOption(30, 0));
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
            }

            if (killer.IsSetThanLinh && Utils.Utils.NextInt(50) < killer.GetCountItemLevel(13))
            {
                var food = new Item((short)RollWeighted(FoodItems));
                food.AddItemOption(new ItemOption(30, 0));
                food.Quantity = 1;
                DropFromMob(killer, food, false);
            }

            if (killer.IsDoSaoPhaLe && Utils.Utils.NextInt(100) == 0)
            {
                var item = new Item((short)SaoPhaLeItems[Utils.Utils.NextInt(SaoPhaLeItems.Length)]);
                item.SetDefaultOptions();
                item.Quantity = 1;
                DropFromMob(killer, item, false);
            }

            if (map.IsNappa() || map.IsCold() || map.IsFuture())
            {
                if (Utils.Utils.IsTrue(5, 100))
                {
                    var item = new Item((short)Utils.Utils.NextInt(828, 842));
                    DropFromMob(killer, item, false);
                }
                if (Utils.Utils.NextInt(200) == 0)
                {
                    var item = new Item((short)RollWeighted(MobNappaColdFutureItems));
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
            }

            if (map.IsMapDeTu())
            {
                if (Utils.Utils.IsTrue(killer.HasItemTime(ItemTimeNames.BUA_MA_THUAT) ? 4 : 1, 200))
                {
                    var item = new Item((short)Utils.Utils.NextInt(2275, 2278));
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropFromMob(killer, item, false);
                }
            }

            if (map.IsCold())
            {
                int rd = CheckColdDrop();
                if (rd != -1)
                {
                    var item = new Item((short)rd);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    if (rd <= 281)
                    {
                        if (Utils.Utils.IsTrue(95, 100))
                        {
                            AddRandomOption(item, 1, 3);
                        }
                        else
                        {
                            AddRandomOption(item, 2, 5);
                        }
                    }
                    else
                    {
                        SessionManager.ChatVip($"{killer.Name} vừa nhặt được {item.Template.Name} tại {map.Name}");
                        Log.Info($"{killer.Name} vừa nhặt được {item.Template.Name} tại {map.Name}");
                    }
                    DropFromMob(killer, item, false);
                }
            }

            if (map.MapId == MapNames.BAI_BIEN_NGAY_HE)
            {
                if (Utils.Utils.IsTrue(10, 100) && killer.ItemDrop[3] < 100)
                {
                    var item = new Item((short)ItemNames._SAO_BIEN);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropItemAt(killer, item, killer.X, killer.Y, false);
                    killer.ItemDrop[3]++;
                }
                if (Utils.Utils.IsTrue(10, 100) && killer.ItemDrop[4] < 10)
                {
                    var item = new Item((short)ItemNames.MANH_CAPSULE_VIPPRO);
                    item.SetDefaultOptions();
                    item.Quantity = 1;
                    DropItemAt(killer, item, killer.X, killer.Y, false);
                    killer.ItemDrop[4]++;
                }
            }

            Item? reward = null;
            if (!map.IsMapDeTu())
            {
                // MOB: GOLD 7, ITEM 7, EQUIP 2, CARD 2, GEM 0.01 (nhân 100)
                if (Utils.Utils.NextInt(1801) < 700)
                {
                    long gold1 = (long)Level * 100;
                    long gold2 = gold1 - (gold1 / Utils.Utils.NextInt(1, 4));
                    long gold = Utils.Utils.NextLong(gold2, gold1);
                    if (killer.Info.GetOption(155) > 0)
                    {
                        gold += gold * killer.Info.GetOption(155) / 100;
                    }
                    int rewardRate = IsBoss ? ConfigValue.Rates.BossRewardRate : ConfigValue.Rates.MobRewardRate;
                    if (rewardRate > 0)
                    {
                        gold = gold * rewardRate / 100;
                    }
                    if (gold <= 0)
                    {
                        gold = 1;
                    }
                    int goldId = CombatService.GetItemGoldByQuantity(gold);
                    reward = new Item((short)goldId);
                    reward.SetDefaultOptions();
                    reward.Quantity = (int)Math.Min(gold, int.MaxValue);
                }

                if (map.MapId == 156 || map.MapId == 157)
                {
                    if (Utils.Utils.NextInt(100) == 0)
                    {
                        var item = new Item(ItemNames.MANH_VO_BONG_TAI);
                        item.AddItemOption(new ItemOption(30, 0));
                        item.Quantity = 1;
                        item.IsLock = true;
                        DropFromMob(killer, item, false);
                        killer.ItemDrop[0]++;
                        return;
                    }
                }
                else if (map.MapId == 158)
                {
                    int rate = killer.HasItemTime(ItemTimeNames.X3MVBTC3) ? 100 : 300;
                    if (Utils.Utils.NextInt(rate) == 0)
                    {
                        var item = new Item(ItemNames.MANH_VO_BONG_TAI_CAP_3);
                        item.AddItemOption(new ItemOption(30, 0));
                        item.Quantity = 1;
                        item.IsLock = true;
                        DropFromMob(killer, item, false);
                        killer.ItemDrop[5]++;
                        return;
                    }
                    if (Utils.Utils.NextInt(1000) == 0)
                    {
                        var item = new Item(ItemNames.MANH_HON_BONG_TAI);
                        item.Quantity = 1;
                        DropFromMob(killer, item, false);
                        killer.ItemDrop[1]++;
                        return;
                    }
                }

                if (Utils.Utils.NextInt(100) == 5)
                {
                    int[] danArr = { 220, 221, 222, 223, 224 };
                    reward = new Item((short)danArr[Utils.Utils.NextInt(danArr.Length)]);
                    reward.Quantity = 1;
                    DropFromMob(killer, reward, false);
                    killer.ItemDrop[2]++;
                    return;
                }
            }

            if (reward is not null)
            {
                DropFromMob(killer, reward, false);
            }
        }
        catch (Exception ex)
        {
            Log.Error("MobRuntime.ThrowItem", ex);
        }
    }

    private static bool HasActiveTitle(Player player, int templateId)
    {
        if (player.ItemBody is null)
        {
            return false;
        }
        foreach (var item in player.ItemBody)
        {
            if (item is not null && item.Template is not null
                && item.Template.Type == Item.TypeDanhHieu && item.Id == templateId)
            {
                return true;
            }
        }
        return false;
    }

    private void DropPetCostume(Player killer, int rate, int minStar, int maxStar)
    {
        if (rate <= 0 || !Utils.Utils.IsTrue(1, rate))
        {
            return;
        }
        var item = new Item((short)RollWeighted(DoCuoiItems));
        item.SetDefaultOptions();
        AddRandomOption(item, minStar, maxStar);
        item.Quantity = 1;
        DropFromMob(killer, item, false);
    }

    private static void AddRandomOption(Item item, int minStar, int maxStar)
    {
        foreach (var option in item.ItemOptions)
        {
            option.Param += option.Param * Utils.Utils.NextInt(0, 16) / 100;
        }
        if (maxStar > 0)
        {
            item.AddItemOption(new ItemOption(107, Utils.Utils.NextInt(minStar, maxStar + 1)));
        }
    }

    private static int CheckColdDrop()
    {
        var rates = DropRateRepository.Current;
        if (rates.MobRate > 0 && Utils.Utils.NextInt(1, rates.MobRate + 1) == 1)
        {
            if (Utils.Utils.IsTrue(rates.TilePhoiMob, 100))
            {
                return DoThanLinhPhoiItems[Utils.Utils.NextInt(DoThanLinhPhoiItems.Length)];
            }
            return DoThanLinhVipItems[Utils.Utils.NextInt(DoThanLinhVipItems.Length)];
        }
        if (Utils.Utils.NextInt(1, 4001) == 1)
        {
            return RollWeighted(DoCuoiItems);
        }
        return -1;
    }

    private static int RollWeighted((int Id, int Weight)[] items)
    {
        int total = 0;
        foreach (var entry in items)
        {
            total += entry.Weight;
        }
        int roll = Utils.Utils.NextInt(total);
        foreach (var entry in items)
        {
            if (roll < entry.Weight)
            {
                return entry.Id;
            }
            roll -= entry.Weight;
        }
        return items[^1].Id;
    }

    private static readonly (int Id, int Weight)[] DoCuoiItems =
    {
        (ItemNames.AO_LUONG_LONG, 10),
        (ItemNames.QUAN_LUONG_LONG, 20),
        (ItemNames.GANG_LUONG_LONG, 20),
        (ItemNames.GIAY_LUONG_LONG, 20),
        (ItemNames.AO_JEAN_CALIC, 10),
        (ItemNames.QUAN_JEAN_CALIC, 20),
        (ItemNames.GANG_JEAN_CALIC, 20),
        (ItemNames.GIAY_JEAN_CALIC, 20),
        (ItemNames.AO_VANG_ZEALOT, 10),
        (ItemNames.QUAN_VANG_ZEALOT, 20),
        (ItemNames.GANG_VANG_ZEALOT, 20),
        (ItemNames.GIAY_VANG_ZEALOT, 20),
        (ItemNames.RADA_CAP_12, 20)
    };

    private static readonly (int Id, int Weight)[] DoThanLinhItems =
    {
        (ItemNames.AO_THAN_LINH, 10),
        (ItemNames.AO_THAN_NAMEC, 10),
        (ItemNames.AO_THAN_XAYDA, 10),
        (ItemNames.QUAN_THAN_LINH, 10),
        (ItemNames.QUAN_THAN_NAMEC, 10),
        (ItemNames.QUAN_THAN_XAYDA, 2),
        (ItemNames.GANG_THAN_LINH, 2),
        (ItemNames.GANG_THAN_NAMEC, 2),
        (ItemNames.GANG_THAN_XAYDA, 2),
        (ItemNames.GIAY_THAN_LINH, 10),
        (ItemNames.GIAY_THAN_NAMEC, 4),
        (ItemNames.GIAY_THAN_XAYDA, 10),
        (ItemNames.NHAN_THAN_LINH, 1)
    };

    private static readonly (int Id, int Weight)[] FoodItems =
    {
        (ItemNames.BANH_PUDDING, 8),
        (ItemNames.XUC_XICH, 9),
        (ItemNames.KEM_DAU, 7),
        (ItemNames.MI_LY, 10),
        (ItemNames.SUSHI, 5)
    };

    private static readonly (int Id, int Weight)[] MobNappaColdFutureItems =
    {
        (ItemNames.NGOC_RONG_5_SAO, 1),
        (ItemNames.NGOC_RONG_6_SAO, 1),
        (ItemNames.NGOC_RONG_7_SAO, 1),
        (ItemNames.DA_LUC_BAO, 1),
        (ItemNames.DA_RUBY, 1),
        (ItemNames.DA_SAPHIA, 1),
        (ItemNames.DA_THACH_ANH_TIM, 1),
        (ItemNames.DA_TITAN, 1)
    };

    private static readonly int[] SaoPhaLeItems =
    {
        ItemNames.SAO_PHA_LE_964,
        ItemNames.SAO_PHA_LE_965,
        ItemNames.SAO_PHA_LE_DAME_TO_HP,
        ItemNames.SAO_PHA_LE_DAME_TO_MP,
        ItemNames.SAO_PHA_LE_PST,
        ItemNames.SAO_PHA_LE_TNSM,
        ItemNames.SAO_PHA_LE_VANG,
        ItemNames.SAO_PHA_LE_XG_CAN_CHIET,
        ItemNames.SAO_PHA_LE_XG_CHUONG
    };

    private static readonly int[] DoThanLinhPhoiItems =
    {
        ItemNames.AO_THAN_LINH,
        ItemNames.AO_THAN_NAMEC,
        ItemNames.AO_THAN_XAYDA,
        ItemNames.QUAN_THAN_LINH,
        ItemNames.QUAN_THAN_NAMEC,
        ItemNames.GIAY_THAN_LINH,
        ItemNames.GIAY_THAN_NAMEC,
        ItemNames.GIAY_THAN_XAYDA
    };

    private static readonly int[] DoThanLinhVipItems =
    {
        ItemNames.QUAN_THAN_XAYDA,
        ItemNames.GANG_THAN_LINH,
        ItemNames.GANG_THAN_NAMEC,
        ItemNames.GANG_THAN_XAYDA,
        ItemNames.NHAN_THAN_LINH
    };

    private static class ConfigValue
    {
        public static RateSection Rates => DragonBallServer.Current.Config.Rates;
    }

    private void DropFromMob(Player killer, Item item, bool broadcast)
    {
        short x = (short)(X + Utils.Utils.NextInt(-30, 31));
        short y = Zone.Map?.CollisionLand(x, Y) ?? Y;
        DropItemAt(killer, item, x, y, broadcast);
    }

    private void DropItemAt(Player killer, Item item, short x, short y, bool broadcast)
    {
        var itemMap = new ItemMapRuntime(Zone.NextItemMapId())
        {
            Item = item,
            PlayerId = Math.Abs(killer.Id),
            IsPickedUp = false,
            X = x,
            Y = y,
            IsThrowFromMob = true,
            KillerIsHuman = killer.IsHuman,
            MobLevel = Level,
            ThrowTime = JavaTime.CurrentTimeMillis()
        };
        lock (_mobLock)
        {
            Items.Add(itemMap);
        }
        Zone.AddItemMap(itemMap);
        if (broadcast)
        {
            Zone.BroadcastItemMapAdd(itemMap);
        }
    }
}
