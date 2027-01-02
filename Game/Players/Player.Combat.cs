// ============================================================================
// Tệp: Player.Combat.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Phần mở rộng của Player cho chiến đấu: trạng thái chiến đấu, chọn kỹ năng,
//            đánh quái/người chơi, kỹ năng không cần chọn mục tiêu, nhặt vật phẩm trên đất,
//            ngất/kiệt sức, hồi sinh, về nhà và chuyển vật phẩm giữa hành trang/trang bị/rương.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Achievements;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    public Skill? Select { get; set; }
    public byte StatusMe { get; set; } = 1;
    public bool IsDeadFlag { get; set; }
    public bool IsSkillSpecial { get; set; }
    public bool IsCritFirstHit { get; set; }
    public bool IsFreeze { get; set; }
    public bool IsSleep { get; set; }
    public bool IsHeld { get; set; }
    public bool IsBlind { get; set; }
    public bool IsStone { get; set; }
    public bool IsChocolate { get; set; }
    public bool IsNhapThe { get; set; }
    public bool IsMask { get; set; }
    public int DameDown { get; set; }
    public bool IsCharge { get; set; }
    public bool IsRecoveryEnergy { get; set; }
    public bool IsProtected { get; set; }
    public bool IsHuytSao { get; set; }
    public bool IsMonkey { get; set; }
    public bool IsBoss { get; set; }
    public bool IsMiniDisciple { get; set; }
    public bool IsCold { get; set; }
    public bool IsUnaffectedCold { get; set; }
    public bool IsVoHinh { get; set; }
    public bool IsHaveEquipInvisible { get; set; }
    public bool IsHaveEquipTransformIntoStone { get; set; }
    public bool IsHaveEquipTransformIntoChocolate { get; set; }
    public bool IsHaveEquipTeleportFlag { get; set; }
    public bool IsHaveEquipSelfExplosion { get; set; }
    public bool IsHaveEquipXinbato { get; set; }
    public bool IsHaveEquipBuiBui { get; set; }
    public bool IsHaveEquipBulma { get; set; }
    public bool IsHaveEquipMiNuong { get; set; }
    public bool IsInvisible { get; set; }
    public bool InVisible { get; set; }
    private readonly object _ambientSync = new();
    private readonly List<Effects.AmbientEffectState> _ambientEffects = new();
    private long _lastFiveSecondsTick = JavaTime.CurrentTimeMillis();
    private long _lastThirtySecondsTick = JavaTime.CurrentTimeMillis();
    private const int DistanceEffect = 150;
    public int HpPercent { get; set; }
    public int TimeIsMonkey { get; set; }
    public int PercentDamageBonus { get; set; }
    public long LimitDame { get; set; } = -1;
    public long PercentDame { get; set; } = -1;
    public bool CanReactDame { get; set; } = true;
    public Player? Master { get; set; }
    public byte TypeDisciple { get; set; }
    public bool IsBuaTriTue => HasActiveAmulet(ItemNames.BUA_TRI_TUE) || HasActiveAmulet(ItemNames.BUA_TRI_TUE_X3)
        || HasActiveAmulet(ItemNames.BUA_TRI_TUE_X4) || HasActiveAmulet(ItemNames.BUA_TRI_TUE_BANG_HOI);
    public bool IsBuaManhMe => HasActiveAmulet(ItemNames.BUA_MANH_ME);
    public bool IsBuaDaTrau => HasActiveAmulet(ItemNames.BUA_DA_TRAU);
    public bool IsBuaOaiHung => HasActiveAmulet(ItemNames.BUA_OAI_HUNG);
    public bool IsBuaBatTu => HasActiveAmulet(ItemNames.BUA_BAT_TU);
    public bool IsBuaDeoDai => HasActiveAmulet(ItemNames.BUA_DEO_DAI);
    public bool IsBuaThuHut => HasActiveAmulet(ItemNames.BUA_THU_HUT);
    public bool IsBuaDeTu => HasActiveAmulet(ItemNames.BUA_DE_TU);
    public byte DameSTC { get; set; }
    public SpecialSkillState? GetSpecialSkill() => SpecialSkillService.LoadState(this);
    public int FreezSeconds { get; set; }
    public int Seconds { get; set; }
    public long LastWakeUp { get; set; }
    public long LastAttack { get; set; }
    public long LastRecoveryTick { get; set; }
    public MobRuntime? MobMe { get; set; }
    public HoldRuntime? Hold { get; set; }
    public byte PkCommand { get; set; }
    public int BetAmount { get; set; }
    private short _headBeforeMonkey = -1;
    private readonly Dictionary<int, long> _duelInvites = new();

    internal void AddDuelInvite(int playerId, long waitMs)
    {
        long now = JavaTime.CurrentTimeMillis();
        PruneDuelInvites(now);
        _duelInvites[playerId] = now + waitMs;
    }

    internal bool HasDuelInvite(int playerId)
    {
        long now = JavaTime.CurrentTimeMillis();
        PruneDuelInvites(now);
        return _duelInvites.ContainsKey(playerId);
    }

    internal void RemoveDuelInvite(int playerId)
    {
        _duelInvites.Remove(playerId);
    }

    private void PruneDuelInvites(long now)
    {
        if (_duelInvites.Count == 0)
        {
            return;
        }
        List<int>? expired = null;
        foreach (var pair in _duelInvites)
        {
            if (now > pair.Value)
            {
                expired ??= new List<int>();
                expired.Add(pair.Key);
            }
        }
        if (expired is null)
        {
            return;
        }
        foreach (int key in expired)
        {
            _duelInvites.Remove(key);
        }
    }

    public Skill? GetSkill(int templateId)
    {
        foreach (var skill in Skills)
        {
            if (skill.Template.Id == templateId)
            {
                return skill;
            }
        }
        return null;
    }

    public void SetMonkey(bool flag)
    {
        if (IsMonkey == flag)
        {
            return;
        }
        IsMonkey = flag;
        if (flag)
        {
            _headBeforeMonkey = Head;
        }
        else if (_headBeforeMonkey >= 0)
        {
            Head = _headBeforeMonkey;
            _headBeforeMonkey = -1;
        }
    }

    public bool CanHuytSao(Player target)
    {
        return Flag == 0 || target.Flag == 0 || Flag == target.Flag;
    }

    public void TimeOutIsMonkey()
    {
        SetMonkey(false);
        TimeIsMonkey = 0;
        UpdateSkin();
        Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
        Service.LoadPoint();
        if (Zone is not null)
        {
            BroadcastLoadBody();
            Service.UpdateBody(0, this);
        }
    }

    public void RecoveryWithNotify(byte type, int percent)
    {
        long preHp = Info.Hp;
        long preMp = Info.Mp;
        Info.Recovery(type, percent);
        if (type == PlayerInfo.All)
        {
            if (Info.Hp != preHp)
            {
                Service.LoadHP();
                BroadcastLoadBody();
            }
            if (Info.Mp != preMp)
            {
                Service.LoadMP();
            }
        }
        else if (type == PlayerInfo.HpType)
        {
            if (Info.Hp != preHp)
            {
                Service.LoadHP();
            }
            BroadcastLoadBody();
        }
        else if (type == PlayerInfo.MpType)
        {
            if (Info.Mp != preMp)
            {
                Service.LoadMP();
            }
        }
    }

    /// <summary>Cập nhật hiệu ứng định kỳ mỗi giây (khuôn mẫu Player.updateEveryOneSeconds).</summary>
    public void TickEffects()
    {
        try
        {
            long now = JavaTime.CurrentTimeMillis();
            if (!IsDeadFlag && IsHuman)
            {
                if (IsRecoveryEnergy && Info.Hp >= Info.HpFull && Info.Mp >= Info.MpFull)
                {
                    StopRecoveryEnergy();
                }
                else if (IsRecoveryEnergy && now - LastRecoveryTick >= 1000)
                {
                    LastRecoveryTick = now;
                    RecoveryWithNotify(PlayerInfo.All, Select?.Damage ?? 10);
                    IsCritFirstHit = true;
                }
            }
            TimePlayed++;
            if (IsMonkey)
            {
                if (TimeIsMonkey > 0)
                {
                    TimeIsMonkey--;
                }
                if (TimeIsMonkey == 0)
                {
                    TimeOutIsMonkey();
                }
            }
            UpdateTimeLiveMobMe();
            if (FreezSeconds > 0)
            {
                FreezSeconds--;
                if (FreezSeconds == 0)
                {
                    IsFreeze = false;
                }
            }
            UpdateItemTimeExpiry(now);
            UpdateAmulet();
            UpdateAmbientEffect();
            CheckInvisible();
            UpdateAutoTaskProgress();
            UpdateSpecialSkillCooldown(now);
            if (!IsDeadFlag && Info.GetOption(162) > 0 && Zone is not null)
            {
                foreach (var other in Zone.GetPlayersSnapshot())
                {
                    if (other.IsDeadFlag)
                    {
                        continue;
                    }
                    int distance = Utils.Utils.GetDistance(X, Y, other.X, other.Y);
                    if (distance < DistanceEffect)
                    {
                        other.RecoveryWithNotify(PlayerInfo.MpType, Info.GetOption(162));
                    }
                }
            }
            if (CallDragon is not null && now - CallDragon.CreatedAt >= 300000)
            {
                CallDragon.Close(this);
            }
            ClampMapPosition();
            if (now - _lastFiveSecondsTick >= 5000)
            {
                _lastFiveSecondsTick = now;
                TickFiveSeconds();
            }
            if (now - _lastThirtySecondsTick >= 30000)
            {
                _lastThirtySecondsTick = now;
                TickThirtySeconds();
            }
            UpdateResetDay(now);
        }
        catch (Exception ex)
        {
            Log.Error("Player.TickEffects", ex);
        }
    }

    /// <summary>Đặt lại trừ điểm hoạt động và vật phẩm có thời hạn khi sang ngày mới.</summary>
    private void UpdateResetDay(long now)
    {
        if (!IsHuman)
        {
            return;
        }
        if (ResetTime is null)
        {
            ResetTime = DateTime.Now;
            return;
        }
        int day = Utils.Utils.GetCountDay(ResetTime.Value);
        if (day <= 0)
        {
            return;
        }
        ResetTime = DateTime.Now;
        if (Info.ActivePoint > 0)
        {
            Info.ActivePoint--;
            Service.UpdateActivePoint();
        }
        bool isUpdateBag = false;
        for (int i = 0; i < ItemBag.Length; i++)
        {
            Item? item = ItemBag[i];
            if (item is null)
            {
                continue;
            }
            foreach (ItemOption option in item.ItemOptions)
            {
                if (option is null || option.Id != 93)
                {
                    continue;
                }
                option.Param -= day;
                if (option.Param <= 0)
                {
                    ItemBag[i] = null;
                }
                isUpdateBag = true;
                break;
            }
        }
        if (isUpdateBag)
        {
            Service.SetItemBag();
        }
        bool isUpdateBox = false;
        for (int i = 0; i < ItemBox.Length; i++)
        {
            Item? item = ItemBox[i];
            if (item is null)
            {
                continue;
            }
            foreach (ItemOption option in item.ItemOptions)
            {
                if (option is null || option.Id != 93)
                {
                    continue;
                }
                option.Param -= day;
                if (option.Param <= 0)
                {
                    ItemBox[i] = null;
                }
                isUpdateBox = true;
                break;
            }
        }
        if (isUpdateBox)
        {
            Service.SetItemBox();
        }
        _ = now;
    }

    private void UpdateAutoTaskProgress()
    {
        try
        {
            if (TaskMain.Id == 7 && TaskMain.Index == 0 && Info.Power >= 16000)
            {
                TaskNext();
            }
            if (TaskMain.Id == 8 && TaskMain.Index == 0 && Info.Power >= 40000)
            {
                TaskNext();
            }
            if (TaskMain.Id == 14 && TaskMain.Index == 0 && Info.Power >= 200000)
            {
                TaskNext();
            }
            if (TaskMain.Id == 15 && TaskMain.Index == 0 && Info.Power >= 500000)
            {
                TaskNext();
            }
            if (TaskMain.Id == 20 && TaskMain.Index == 0 && Info.Power >= 600000000)
            {
                TaskNext();
            }
            if (TaskMain.Id == 21 && TaskMain.Index == 0 && Info.Power >= 2000000000)
            {
                TaskNext();
            }
            if (TaskMain.Id == 12 && TaskMain.Index == 0 && ClanRef is not null)
            {
                TaskNext();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.UpdateAutoTaskProgress", ex);
        }
    }

    private void UpdateSpecialSkillCooldown(long now)
    {
        var special = GetSpecialSkill();
        if (special is null)
        {
            return;
        }
        int targetSkillId = special.Id switch
        {
            4 => SkillIds.TuPhatNo,
            6 => SkillIds.HuytSao,
            14 => SkillIds.QuaCauKenhKhi,
            23 => SkillIds.TriThuong,
            24 => SkillIds.Makankosappo,
            25 => SkillIds.DeTrung,
            28 => SkillIds.KhienNangLuong,
            13 => SkillIds.ThaiDuongHaSan,
            _ => -1
        };
        if (targetSkillId == -1)
        {
            return;
        }
        foreach (var skill in Skills)
        {
            if (skill.Template.Id != targetSkillId)
            {
                continue;
            }
            if (skill.IsCooldown(now) && skill.CoolDown > 0)
            {
                long percent = (now - skill.LastTimeUseThisSkill) * 100 / skill.CoolDown;
                if (percent + special.Param >= 100)
                {
                    skill.LastTimeUseThisSkill = now - skill.CoolDown;
                    Service.UpdateCoolDown(Skills);
                }
            }
            break;
        }
    }

    private void ClampMapPosition()
    {
        var map = Zone?.Map;
        if (map is null)
        {
            return;
        }
        bool flag = false;
        if (X < 24)
        {
            X = 24;
            flag = true;
        }
        if (X > map.Width - 24)
        {
            X = (short)(map.Width - 24);
            flag = true;
        }
        if (Y < 0)
        {
            Y = 24;
            flag = true;
        }
        if (Y > map.Height - 24)
        {
            Y = map.CollisionLand(X, 24);
            flag = true;
        }
        if (flag)
        {
            Zone!.BroadcastSetPosition(this, 0);
        }
    }

    public List<Effects.AmbientEffectState> GetAmbientEffectsSnapshot()
    {
        lock (_ambientSync)
        {
            return _ambientEffects.ToList();
        }
    }

    public bool AddAmbientEffect(Effects.AmbientEffectState effect)
    {
        lock (_ambientSync)
        {
            for (int i = 0; i < _ambientEffects.Count; i++)
            {
                if (_ambientEffects[i].Id == effect.Id)
                {
                    _ambientEffects[i] = effect;
                    return false;
                }
            }
            _ambientEffects.Add(effect);
            return true;
        }
    }

    public void UpdateAmbientEffect()
    {
        List<Effects.AmbientEffectState>? expired = null;
        lock (_ambientSync)
        {
            if (_ambientEffects.Count == 0)
            {
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            foreach (var effect in _ambientEffects)
            {
                if (now - effect.Time >= effect.Maintain)
                {
                    expired ??= new List<Effects.AmbientEffectState>();
                    expired.Add(effect);
                }
            }
            if (expired is null)
            {
                return;
            }
            _ambientEffects.RemoveAll(expired.Contains);
        }
        if (expired.Any(effect => effect.Id == 24))
        {
            BroadcastChat(Id, "Nhẹ lại rồi");
        }
        Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
        Service.LoadPoint();
    }

    public void ClearAmbientEffect()
    {
        bool changed = false;
        lock (_ambientSync)
        {
            if (_ambientEffects.Count > 0)
            {
                _ambientEffects.Clear();
                changed = true;
            }
        }
        if (changed)
        {
            Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
            Service.LoadPoint();
        }
    }

    public void RemoveAmbientEffect(Effects.AmbientEffectState effect)
    {
        lock (_ambientSync)
        {
            _ambientEffects.Remove(effect);
        }
    }

    /// <summary>Cập nhật trạng thái tàng hình theo trang bị và thời điểm tấn công gần nhất.</summary>
    public void CheckInvisible()
    {
        if (Info.GetOption(105) == 0)
        {
            InVisible = false;
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        if (now - LastAttack >= 3000)
        {
            InVisible = true;
        }
        else if (now - LastAttack < 3000 && InVisible)
        {
            InVisible = false;
        }
    }

    /// <summary>Gửi lại toàn bộ thông tin nhân vật cho những người chơi cùng khu vực.</summary>
    public void BroadcastLoadAll()
    {
        var zone = Zone;
        if (zone is null)
        {
            return;
        }
        foreach (var other in zone.GetPlayersSnapshot())
        {
            if (other is null || ReferenceEquals(other, this))
            {
                continue;
            }
            other.Service.PlayerLoadAll(this);
        }
    }

    /// <summary>Hiệu ứng môi trường định kỳ 5 giây: hút máu, Xinbatô, Bui Bui, Bunma, Mi Nương, tàng hình.</summary>
    private void TickFiveSeconds()
    {
        try
        {
            if (IsDeadFlag)
            {
                return;
            }
            var zone = Zone;
            if (zone is null)
            {
                return;
            }
            int option8 = Info.GetOption(8);
            var players = zone.GetPlayersSnapshot();
            if (players.Count > 1)
            {
                string[] chats2 =
                {
                    "Tránh ra đi Xinbatô ơi",
                    "Phân tâm quá",
                    "Nực quá",
                    "Bực bội quá",
                    "Im đi ông Xinbatô ơi"
                };
                if (option8 > 0)
                {
                    RecoveryWithNotify(PlayerInfo.All, option8);
                }
                foreach (var other in players)
                {
                    if (other.IsDeadFlag)
                    {
                        continue;
                    }
                    int distance = Utils.Utils.GetDistance(X, Y, other.X, other.Y);
                    if (distance >= DistanceEffect)
                    {
                        continue;
                    }
                    bool isUpdate = false;
                    if (!ReferenceEquals(other, this))
                    {
                        if (option8 > 0)
                        {
                            long hpLoss = Utils.Utils.PercentOf(other.Info.HpFull, option8);
                            long mpLoss = Utils.Utils.PercentOf(other.Info.MpFull, option8);
                            other.Info.Hp -= hpLoss;
                            other.Info.Mp -= mpLoss;
                            if (other.Info.Hp <= 0)
                            {
                                other.Info.Hp = 1;
                            }
                            if (other.Info.Mp <= 0)
                            {
                                other.Info.Mp = 1;
                            }
                            other.Service.LoadPoint();
                            other.BroadcastLoadBody();
                        }
                        if (IsHaveEquipXinbato)
                        {
                            if (!other.IsAnDanh && !other.HasItemTime(ItemTimeNames.KHANG_XINBATO))
                            {
                                var ambient = new Effects.AmbientEffectState(111, Info.GetOption(111), 5000);
                                if (other.AddAmbientEffect(ambient))
                                {
                                    isUpdate = true;
                                }
                                other.BroadcastChat(other.Id, chats2[Utils.Utils.NextInt(chats2.Length)]);
                            }
                        }
                        else if (IsHaveEquipBuiBui)
                        {
                            var ambient = new Effects.AmbientEffectState(24, -95, 5000);
                            if (other.AddAmbientEffect(ambient))
                            {
                                isUpdate = true;
                            }
                            other.BroadcastChat(other.Id, "Nặng quá");
                        }
                        else if (Info.GetOption(162) > 0)
                        {
                            other.BroadcastChat(other.Id, "Cute");
                        }
                    }
                    if (IsHaveEquipBulma || IsHaveEquipMiNuong)
                    {
                        var ambient = new Effects.AmbientEffectState(117, Info.GetOption(117), 5000);
                        if (other.AddAmbientEffect(ambient))
                        {
                            isUpdate = true;
                        }
                        string chat = IsHaveEquipMiNuong ? "Bắn tim...biu biu" : "Wow, Sexy quá";
                        if (!ReferenceEquals(other, this))
                        {
                            other.BroadcastChat(other.Id, chat);
                        }
                    }
                    if (isUpdate)
                    {
                        other.Info.SetInfo(other.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, other);
                        other.Service.LoadPoint();
                    }
                }
            }
            if (IsHaveEquipInvisible)
            {
                IsInvisible = true;
                BroadcastLoadAll();
                _ = Task.Delay(1000).ContinueWith(_ =>
                {
                    try
                    {
                        if (Zone is not null)
                        {
                            IsInvisible = false;
                            BroadcastLoadAll();
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Player.TickFiveSeconds.Invisible", ex);
                    }
                });
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.TickFiveSeconds", ex);
        }
    }

    /// <summary>Hiệu ứng định kỳ 30 giây: hồi HP/KI tự động và hóa socola/đá quanh người.</summary>
    private void TickThirtySeconds()
    {
        try
        {
            if (IsDeadFlag)
            {
                return;
            }
            int option80 = Info.GetOption(80);
            int option27 = Info.GetOption(27);
            int option81 = Info.GetOption(81);
            int option28 = Info.GetOption(28);
            if (option80 > 0)
            {
                RecoveryWithNotify(PlayerInfo.HpType, option80);
            }
            if (option27 > 0)
            {
                Info.Recovery(PlayerInfo.HpType, option27);
            }
            if (option81 > 0)
            {
                RecoveryWithNotify(PlayerInfo.MpType, option81);
            }
            if (option28 > 0)
            {
                Info.Recovery(PlayerInfo.MpType, option28);
            }
            if (!IsHaveEquipTransformIntoChocolate && !IsHaveEquipTransformIntoStone)
            {
                return;
            }
            var zone = Zone;
            if (zone is null)
            {
                return;
            }
            var players = zone.GetPlayersSnapshot();
            if (players.Count <= 1)
            {
                return;
            }
            if (IsHaveEquipTransformIntoStone)
            {
                BroadcastChat(Id, "Phẹt");
            }
            foreach (var other in players)
            {
                if (other.IsDeadFlag || ReferenceEquals(other, this))
                {
                    continue;
                }
                int distance = Utils.Utils.GetDistance(X, Y, other.X, other.Y);
                if (distance >= DistanceEffect)
                {
                    continue;
                }
                if (IsHaveEquipTransformIntoChocolate)
                {
                    other.TransformIntoChocolate(0, 5);
                }
                if (IsHaveEquipTransformIntoStone && !other.HasItemTime(ItemTimeNames.KHANG_DRABULA))
                {
                    other.TransformIntoStone(5);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.TickThirtySeconds", ex);
        }
    }

    private void UpdateTimeLiveMobMe()
    {
        var mobMe = MobMe;
        if (mobMe is null)
        {
            return;
        }
        if (mobMe.TimeLive > 0 && !Info.IsSetPikkoroDaimao)
        {
            mobMe.TimeLive--;
        }
        if (mobMe.TimeLive == 0)
        {
            Service.MobMeUpdate(this, null, -1, unchecked((byte)-1), 7);
            MobMe = null;
        }
    }

    /// <summary>Tự phát nổ sau 3 giây (khuôn mẫu Player.explode).</summary>
    public void Explode(int distance)
    {
        Seconds = 3000;
        IsCharge = true;
        _ = Task.Delay(3000).ContinueWith(t =>
        {
            try
            {
                if (!IsDeadFlag && Zone is not null)
                {
                    RunExplode(distance);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Player.Explode", ex);
            }
            finally
            {
                IsCharge = false;
                Seconds = 0;
            }
        });
    }

    private void RunExplode(int distance)
    {
        var zone = Zone;
        if (zone is null)
        {
            return;
        }
        long hpFull = Info.HpFull;
        var targets = new List<Player>();
        foreach (var other in zone.GetPlayersSnapshot())
        {
            if (other is null || ReferenceEquals(other, this))
            {
                continue;
            }
            if (!MeCanAttackOtherPlayer(other))
            {
                continue;
            }
            int d = Utils.Utils.GetDistance(X, Y, other.X, other.Y);
            if (d < distance)
            {
                targets.Add(other);
            }
        }
        foreach (var target in targets)
        {
            lock (zone.SyncRoot)
            {
                if (target.IsDeadFlag)
                {
                    continue;
                }
                long dame = hpFull;
                dame += dame * Info.OptionTuSat / 100;
                if (target.IsBoss)
                {
                    dame = IsMonkey ? dame / 3 : dame / 2;
                }
                dame -= Utils.Utils.PercentOf(dame, target.Info.GetOption(94));
                if (target.IsProtected)
                {
                    if (dame >= target.Info.HpFull)
                    {
                        target.SetTimeForItemTime(ItemTimeNames.KHIEN_NANG_LUONG, 0);
                        target.Service.SendThongBao("Khiên năng lượng đã vỡ");
                    }
                    dame = 1;
                }
                target.Info.Hp -= dame;
                zone.BroadcastAttackPlayer(target, dame, false, unchecked((byte)-1));
                if (target.Info.Hp <= 0)
                {
                    target.Info.Hp = 0;
                    BossManager.HandlePlayerDeath(this, target);
                    BabidiService.HandlePlayerKill(this, target);
                    target.StartDie();
                }
            }
        }
        foreach (var mob in zone.GetMobsSnapshot())
        {
            if (mob.IsDead())
            {
                continue;
            }
            int d = Utils.Utils.GetDistance(X, Y, mob.X, mob.Y);
            if (d >= distance)
            {
                continue;
            }
            if (mob.TemplateId == MobNames.HIRUDEGARN || zone.Map?.IsMapPet() == true)
            {
                continue;
            }
            lock (zone.SyncRoot)
            {
                if (mob.IsDead())
                {
                    continue;
                }
                mob.Hp -= hpFull;
                zone.BroadcastAttackNpc(mob, hpFull, false, unchecked((byte)-1));
                if (mob.Hp <= 0)
                {
                    mob.StartDie(hpFull, false, this);
                }
            }
        }
        StartDie();
    }

    /// <summary>Ghi nhận hạ quái: thành tựu, tiến độ nhiệm vụ theo loại quái (khuôn mẫu Player.kill).</summary>
    public void KillMob(MobRuntime mob)
    {
        if (mob is null)
        {
            return;
        }
        if (mob.TemplateId == MobNames.MOC_NHAN)
        {
            AchievementService.AddProgress(this, 7, 1);
        }
        if (mob.MobType == 4)
        {
            AchievementService.AddProgress(this, 6, 1);
        }
        if (mob.LevelBoss != 0)
        {
            AchievementService.AddProgress(this, 12, 1);
        }
        if (TaskMain is null)
        {
            return;
        }
        int templateId = mob.TemplateId;
        int index = TaskMain.Index;
        int gender = Math.Clamp((int)Gender, 0, 2);
        switch (TaskMain.Id)
        {
            case 1:
                if (index == 0 && templateId == MobNames.MOC_NHAN)
                {
                    UpdateTaskCount(1);
                }
                break;
            case 6:
                if (index <= 2)
                {
                    int[][] mobTask =
                    {
                        new[] { MobNames.KHUNG_LONG_ME, MobNames.LON_LOI_ME, MobNames.QUY_DAT_ME },
                        new[] { MobNames.LON_LOI_ME, MobNames.QUY_DAT_ME, MobNames.KHUNG_LONG_ME },
                        new[] { MobNames.QUY_DAT_ME, MobNames.KHUNG_LONG_ME, MobNames.LON_LOI_ME }
                    };
                    if (templateId == mobTask[gender][index])
                    {
                        UpdateTaskCount(1);
                    }
                }
                break;
            case 7:
                if (index == 1)
                {
                    int[] mobs = { MobNames.THAN_LAN_BAY, MobNames.PHI_LONG, MobNames.QUY_BAY };
                    if (templateId == mobs[gender])
                    {
                        UpdateTaskCount(1);
                    }
                }
                break;
            case 13:
                {
                    int[] mobs = { MobNames.HEO_RUNG, MobNames.HEO_DA_XANH, MobNames.HEO_XAYDA };
                    if (index >= 0 && index < 3 && templateId == mobs[index])
                    {
                        UpdateTaskCount(1);
                    }
                }
                break;
            case 15:
                {
                    int[] mobs = { MobNames.BULON, MobNames.UKULELE, MobNames.QUY_MAP };
                    if (index > 0 && index < 4 && templateId == mobs[index - 1])
                    {
                        UpdateTaskCount(1);
                    }
                }
                break;
            case 16:
                {
                    int[] mobs = { MobNames.TAMBOURINE, MobNames.DRUM, MobNames.AKKUMAN };
                    if (index >= 0 && index < 3 && templateId == mobs[index])
                    {
                        UpdateTaskCount(1);
                    }
                }
                break;
            case 18:
                {
                    int[] mobs = { MobNames.NAPPA, MobNames.SOLDIER, MobNames.APPULE, MobNames.RASPBERRY, MobNames.THAN_LAN_XANH };
                    if (index >= 0 && index < 5 && templateId == mobs[index])
                    {
                        UpdateTaskCount(1);
                    }
                }
                break;
            case 22:
                if (index == 4 && templateId == MobNames.XEN_CON_CAP_3)
                {
                    UpdateTaskCount(1);
                }
                break;
            case 24:
                if (index == 4 && templateId == MobNames.XEN_CON_CAP__5)
                {
                    UpdateTaskCount(1);
                }
                break;
            case 25:
                if (index == 4 && templateId == MobNames.XEN_CON_CAP__8)
                {
                    UpdateTaskCount(1);
                }
                break;
            case 29:
                if (index == 3 && templateId == 80)
                {
                    UpdateTaskCount(1);
                }
                if (index == 4 && templateId == 81)
                {
                    UpdateTaskCount(1);
                }
                break;
        }
    }

    /// <summary>Ghi nhận hạ người chơi khác: thêm kẻ thù và gỡ kẻ thù khi đấu thử (khuôn mẫu Player.kill).</summary>
    public void KillPlayer(Player victim)
    {
        if (victim is null || ReferenceEquals(this, victim))
        {
            return;
        }
        if (!IsAnDanh && IsHuman && victim.IsHuman)
        {
            FriendService.AddEnemy(victim, this);
        }
        if (IsHuman && victim.IsHuman)
        {
            if (TestCharId == victim.Id && victim.TestCharId == Id && BetAmount == 0)
            {
                FriendService.RemoveEnemy(this, victim);
            }
        }
    }

    /// <summary>Chủ thể bị hạ đánh rơi vàng tại chỗ nằm (khuôn mẫu Player.killed).</summary>
    public void Killed(Player? killer)
    {
        _ = killer;
        ThrowItem();
    }

    /// <summary>Đánh rơi số vàng theo cấp tại vị trí nhân vật (khuôn mẫu Player.throwItem).</summary>
    public void ThrowItem()
    {
        if (!IsHuman || Zone is null || Zone.Map is null)
        {
            return;
        }
        long gold = Info.Level * 1000L;
        if (gold > Gold)
        {
            gold = Gold;
        }
        if (gold <= 0)
        {
            return;
        }
        int itemId = CombatService.GetItemGoldByQuantity(gold);
        AddGold(-gold);
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        item.Quantity = (int)Math.Min(gold, int.MaxValue);
        short x = X;
        short y = Zone.Map.CollisionLand(x, Y);
        var itemMap = new ItemMapRuntime(Zone.NextItemMapId())
        {
            Item = item,
            X = x,
            Y = y,
            PlayerId = Id,
            ThrowTime = JavaTime.CurrentTimeMillis()
        };
        Zone.AddItemMap(itemMap);
        Zone.BroadcastItemMapAdd(itemMap);
    }

    /// <summary>Đếm số vệ tinh cùng loại của bản thân/đồng bang trong bán kính ảnh hưởng.</summary>
    public int CheckEffectOfSatellite(int itemId)
    {
        if (IsDisciple && Master is not null)
        {
            return Master.CheckEffectOfSatellite(itemId);
        }
        int number = 0;
        var zone = Zone;
        if (zone is null)
        {
            return number;
        }
        foreach (var satellite in zone.GetSatellitesSnapshot())
        {
            if (satellite.Item.Template.Id != itemId)
            {
                continue;
            }
            int distance = Utils.Utils.GetDistance(X, Y, satellite.X, satellite.Y);
            if (distance < satellite.R)
            {
                bool sameOwner = satellite.Owner is not null && satellite.Owner.Id == Id;
                bool sameClan = satellite.Owner?.ClanRef is not null && ClanRef is not null
                    && ReferenceEquals(satellite.Owner.ClanRef, ClanRef);
                if (sameOwner || sameClan)
                {
                    number++;
                }
            }
        }
        return number;
    }

    /// <summary>Tính sát thương thực nhận sau khi áp dụng bùa bất tử (khuôn mẫu Player.injure).</summary>
    public long Injure(Player? attacker, MobRuntime? mob, long dameInput)
    {
        if (dameInput <= 0)
        {
            return -1;
        }
        long dame = dameInput;
        if (IsBuaBatTu)
        {
            if (Info.Hp <= 1)
            {
                return 0;
            }
            if (dame >= Info.Hp)
            {
                dame = Info.Hp - 1;
            }
        }
        return dame;
    }

    /// <summary>Nhân vật có thể ra đòn hay không (khuôn mẫu Player.meCanAttack).</summary>
    public bool MeCanAttack()
    {
        return !IsDeadFlag && !IsFreeze && !IsSleep && !IsHeld && Select is not null && !IsStone;
    }

    /// <summary>Điều kiện tấn công người chơi khác theo cờ PK (khuôn mẫu Player.isMeCanAttackOtherPlayer).</summary>
    public bool MeCanAttackOtherPlayer(Player target)
    {
        if (target is null || target.IsMiniDisciple)
        {
            return false;
        }
        var select = Select;
        if (select is null || select.Template.Type == 2)
        {
            return false;
        }
        if (select.Template.Type == 4 && target.StatusMe != 14 && target.StatusMe != 5)
        {
            return false;
        }
        bool isLang = IsLangMap();
        bool pkAllowed = (TypePk == 3 && target.TypePk == 3)
            || TypePk == 5 || target.TypePk == 5
            || (TypePk == 1 && target.TypePk == 1)
            || (TypePk == 4 && target.TypePk == 4)
            || (TestCharId >= 0 && TestCharId == target.Id)
            || (KillCharId >= 0 && KillCharId == target.Id && !isLang)
            || (target.KillCharId >= 0 && target.KillCharId == Id && !isLang)
            || (Flag == 8 && target.Flag != 0)
            || (Flag != 0 && target.Flag == 8)
            || (Flag != target.Flag && Flag != 0 && target.Flag != 0);
        return pkAllowed && target.StatusMe != 14 && target.StatusMe != 5;
    }

    public bool IsLangMap()
    {
        int mapId = Zone?.MapId ?? MapId;
        return mapId is 1 or 10 or 17 or 22 or 27 or 32 or 38 or 43 or 48 or 72;
    }

    public void SetTypePk(byte typePk)
    {
        TypePk = typePk;
        if (Zone is not null)
        {
            Zone.BroadcastTypePk(this);
        }
        else
        {
            Service.UpdateTypePk(this);
        }
    }

    public void ClearPk()
    {
        TestCharId = -1;
        SetTypePk(0);
    }

    public void SetTypeTrainning(int typeTrainning)
    {
        TypeTrainning = typeTrainning;
    }

    /// <summary>Chọn kỹ năng từ gói SKILL_SELECT (khuôn mẫu Player.selectSkill).</summary>
    public void SelectSkill(Message message)
    {
        try
        {
            var reader = message.Reader;
            if (reader.Available < 2)
            {
                return;
            }
            short id = reader.ReadShort();
            SelectSkill(id);
        }
        catch (Exception ex)
        {
            Log.Error("Player.SelectSkill", ex);
        }
    }

    public void SelectSkill(short id)
    {
        if (IsCharge || IsSkillSpecial)
        {
            return;
        }
        foreach (var skill in Skills)
        {
            if (skill.Template.Id == id && skill.Point > 0 && skill.Id >= 0)
            {
                Select = skill;
                return;
            }
        }
    }

    /// <summary>Nhân vật tấn công quái từ gói PLAYER_ATTACK_NPC (khuôn mẫu Player.attackNpc).</summary>
    public void AttackNpc(Message message)
    {
        try
        {
            if (!MeCanAttack())
            {
                return;
            }
            if (IsRecoveryEnergy)
            {
                StopRecoveryEnergy();
            }
            var reader = message.Reader;
            if (reader.Available <= 0)
            {
                return;
            }
            var zone = Zone;
            if (zone is null)
            {
                return;
            }
            while (reader.Available >= 8)
            {
                int id = reader.ReadInt();
                int tempId = reader.ReadInt();
                if (id == 0)
                {
                    // Tấn công quái phụ thể (mobMe) của người chơi khác
                    var owner = zone.FindCharById(tempId);
                    if (owner is not null && MeCanAttackOtherPlayer(owner))
                    {
                        var mobMe = owner.MobMe;
                        if (mobMe is not null && !mobMe.IsDead())
                        {
                            Hold?.Close();
                            IsHeld = false;
                            CombatService.AttackNpc(zone, this, mobMe, true);
                            if (mobMe.Hp <= 0)
                            {
                                Service.MobMeUpdate(owner, null, -1, (byte)255, (byte)6);
                                owner.MobMe = null;
                            }
                        }
                    }
                    continue;
                }
                var mob = zone.FindMobById(id);
                if (mob is null)
                {
                    mob = zone.FindMobByTemplateId(tempId, false);
                }
                if (mob is null || mob.Status != 4 || mob.IsDead())
                {
                    continue;
                }
                Hold?.Close();
                IsHeld = false;
                CombatService.AttackNpc(zone, this, mob, false);
            }
            ConsumeTrailingDirection(reader);
        }
        catch (Exception ex)
        {
            Log.Error("Player.AttackNpc", ex);
        }
    }

    /// <summary>Nhân vật tấn công người chơi khác (khuôn mẫu Player.attackPlayer).</summary>
    public void AttackPlayer(Message message)
    {
        try
        {
            if (!MeCanAttack())
            {
                return;
            }
            if (IsRecoveryEnergy)
            {
                StopRecoveryEnergy();
            }
            var reader = message.Reader;
            if (reader.Available <= 0)
            {
                return;
            }
            var zone = Zone;
            if (zone is null)
            {
                return;
            }
            while (reader.Available >= 4)
            {
                int id = reader.ReadInt();
                if (id == Id || id < 0)
                {
                    continue;
                }
                AttackPlayerById(zone, id);
            }
            ConsumeTrailingDirection(reader);
        }
        catch (Exception ex)
        {
            Log.Error("Player.AttackPlayer", ex);
        }
    }

    /// <summary>Tấn công cả quái và người chơi trong một gói tin (PLAYER_ATTACK_N_P / PLAYER_ATTACK_P_N).</summary>
    public void AttackNpcAndPlayer(Message message)
    {
        try
        {
            if (!MeCanAttack())
            {
                return;
            }
            if (IsRecoveryEnergy)
            {
                StopRecoveryEnergy();
            }
            var reader = message.Reader;
            if (reader.Available < 1)
            {
                return;
            }
            var zone = Zone;
            if (zone is null)
            {
                return;
            }
            int mobCount = reader.ReadByte();
            var mobIds = new List<int>(mobCount);
            for (int i = 0; i < mobCount && reader.Available >= 4; i++)
            {
                mobIds.Add(reader.ReadInt());
            }
            foreach (int mobId in mobIds)
            {
                AttackMobById(zone, mobId);
            }
            while (reader.Available >= 5)
            {
                int charId = reader.ReadInt();
                if (charId <= 0 || charId == Id)
                {
                    continue;
                }
                AttackPlayerById(zone, charId);
            }
            ConsumeTrailingDirection(reader);
        }
        catch (Exception ex)
        {
            Log.Error("Player.AttackNpcAndPlayer", ex);
        }
    }

    private void AttackMobById(Zone zone, int mobId)
    {
        if (mobId <= 0)
        {
            return;
        }
        var mob = zone.FindMobById(mobId);
        if (mob is null)
        {
            mob = zone.FindMobByTemplateId(mobId, false);
        }
        if (mob is null || mob.Status != 4 || mob.IsDead())
        {
            return;
        }
        Hold?.Close();
        IsHeld = false;
        CombatService.AttackNpc(zone, this, mob, false);
    }

    private void AttackPlayerById(Zone zone, int charId)
    {
        var target = zone.FindCharById(charId);
        if (target is null || ReferenceEquals(target, this))
        {
            return;
        }
        var select = Select;
        if (MeCanAttackOtherPlayer(target) || (select is not null && select.Template.Id == SkillIds.TriThuong))
        {
            Hold?.Close();
            IsHeld = false;
            CombatService.AttackPlayer(zone, this, target);
        }
    }

    private static void ConsumeTrailingDirection(FastDataInputStream reader)
    {
        if (reader.Available >= 1)
        {
            reader.ReadByte();
        }
    }

    /// <summary>Ném một vật phẩm trong hành trang xuống đất (lệnh ME_THROW).</summary>
    public void ThrowBagItem(byte index)
    {
        try
        {
            if (IsDeadFlag || Zone?.Map is null)
            {
                return;
            }
            if (index < 0 || index >= ItemBag.Length)
            {
                return;
            }
            var item = ItemBag[index];
            if (item is null || item.IsNull())
            {
                return;
            }
            item.IndexUI = index;
            ItemBag[index] = null;
            short x = X;
            short y = Zone.Map.CollisionLand(x, Y);
            var itemMap = new ItemMapRuntime(Zone.NextItemMapId())
            {
                Item = item,
                X = x,
                Y = y,
                PlayerId = Id,
                ThrowTime = JavaTime.CurrentTimeMillis()
            };
            Zone.AddItemMap(itemMap);
            Service.ThrowItem(this, itemMap);
            Service.UpdateBag(index, 0);
            SaveData();
        }
        catch (Exception ex)
        {
            Log.Error("Player.ThrowBagItem", ex);
        }
    }

    /// <summary>Thách đấu người chơi khác từ gói PLAYER_VS_PLAYER (khuôn mẫu Player.playerVsPlayer).</summary>
    public void PlayerVsPlayer(Message message)
    {
        DuelService.HandlePlayerVsPlayer(this, message);
    }

    /// <summary>Kết quả thách đấu: 0 thắng do đối thủ kiệt sức, 1 thua do kiệt sức, 2 đối thủ bỏ chạy, 3 bỏ chạy.</summary>
    public void ResultPk(byte type)
    {
        switch (PkCommand)
        {
            case Constants.CommandPk.THACH_DAU:
                if (type == 0)
                {
                    long gold = BetAmount * 2L;
                    gold -= gold / 10;
                    AddGold(gold);
                    Service.SendThongBao($"Đối thủ đã kiệt sức, bạn thắng được {gold} vàng");
                }
                else if (type == 1)
                {
                    Service.SendThongBao("Bạn đã thua vì kiệt sức");
                }
                else if (type == 2)
                {
                    long gold = BetAmount * 2L;
                    gold -= gold / 10;
                    AddGold(gold);
                    Service.SendThongBao($"Đối thủ đã bỏ chạy, bạn thắng được {gold} vàng");
                }
                else if (type == 3)
                {
                    Service.SendThongBao("Bạn đã thua vì bỏ chạy");
                }
                break;
            case Constants.CommandPk.TRA_THU:
                if (type == 3)
                {
                    Service.SendThongBao("Bạn đã bị xử thua");
                }
                break;
        }
        PkCommand = Constants.CommandPk.NORMAL;
        if (type == 0 || type == 2)
        {
            AchievementService.AddProgress(this, 3, 1);
        }
    }

    /// <summary>Xử lý gói SKILL_NOT_FOCUS: kỹ năng không cần chọn mục tiêu (khuôn mẫu Player.skillNotFocus).</summary>
    public void SkillNotFocus(Message message)
    {
        try
        {
            if (message.Reader.Available < 1)
            {
                return;
            }
            SkillNotFocus(message.Reader.ReadByte());
        }
        catch (Exception ex)
        {
            Log.Error("Player.SkillNotFocus(Message)", ex);
        }
    }

    public void SkillNotFocus(byte type)
    {
        try
        {
            if (!IsRecoveryEnergy)
            {
                if (!MeCanAttack())
                {
                    return;
                }
            }
            else if (IsDeadFlag)
            {
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            if (type == 2)
            {
                if (!IsRecoveryEnergy)
                {
                    return;
                }
                if (Info.Hp >= Info.HpFull && Info.Mp >= Info.MpFull)
                {
                    StopRecoveryEnergy();
                }
                else if (now - LastRecoveryTick >= 1000)
                {
                    LastRecoveryTick = now;
                    Info.Recovery(PlayerInfo.All, Select?.Damage ?? 10);
                    IsCritFirstHit = true;
                }
                long percent = Info.HpFull > 0 ? Info.Hp * 100L / Info.HpFull : 0L;
                if (Info.Mp >= Info.MpFull && percent >= 100)
                {
                    StopRecoveryEnergy();
                }
                BroadcastChat(Id, $"Phục hồi năng lượng {percent}%");
                return;
            }
            if (type == 3)
            {
                StopRecoveryEnergy();
                return;
            }
            var select = Select;
            if (select is null || select.Point <= 0 || select.Id < 0)
            {
                return;
            }
            if (select.Template.Type != 3
                && select.Template.Id != SkillIds.QuaCauKenhKhi
                && select.Template.Id != SkillIds.Makankosappo)
            {
                return;
            }
            if (select.IsCooldown(now))
            {
                return;
            }
            if (IsRecoveryEnergy)
            {
                StopRecoveryEnergy();
            }
            var mobs = new List<MobRuntime>();
            var players = new List<Player>();
            long manaUse = select.ManaUse;
            if (select.Template.ManaUseType == 1)
            {
                manaUse = Utils.Utils.PercentOf(Info.MpFull, manaUse);
            }
            if (Info.Mp < manaUse)
            {
                Service.SendThongBao("Không đủ KI để sử dụng");
                return;
            }
            var zone = Zone;
            if (type == 1 && select.Template.Id == SkillIds.TaiTaoNangLuong)
            {
                IsRecoveryEnergy = true;
                LastRecoveryTick = now;
                select.LastTimeUseThisSkill = now;
                Service.SkillNotFocus(1, Id, select.Id, mobs, players, 0);
                return;
            }
            if (type == 0 && select.Template.Id == SkillIds.ThaiDuongHaSan)
            {
                Info.Mp -= manaUse;
                int freezeSeconds = (select.Damage / 1000) * (Info.IsSetThienXinHang ? 2 : 1);
                int distance = Utils.Utils.GetDistance(0, 0, select.Dx, select.Dy);
                if (zone is not null)
                {
                    foreach (var other in zone.GetPlayersSnapshot())
                    {
                        if (ReferenceEquals(other, this) || other.IsDeadFlag)
                        {
                            continue;
                        }
                        if (!MeCanAttackOtherPlayer(other))
                        {
                            continue;
                        }
                        if (other.Info.IsKhangTDHS)
                        {
                            BroadcastChat(other.Id, "Vô dụng thôi, HAHAHAHAHHA");
                            continue;
                        }
                        int d = Utils.Utils.GetDistance(X, Y, other.X, other.Y);
                        if (d >= distance)
                        {
                            continue;
                        }
                        other.IsFreeze = true;
                        int freez = freezeSeconds - (freezeSeconds * Info.GetOption(175) / 100);
                        other.FreezSeconds = Math.Max(1, freez);
                        BroadcastChat(other.Id, "Chói mắt quá");
                        players.Add(other);
                    }
                    foreach (var mob in zone.GetMobsSnapshot())
                    {
                        int d = Utils.Utils.GetDistance(X, Y, mob.X, mob.Y);
                        if (d >= distance)
                        {
                            continue;
                        }
                        mob.IsFreeze = true;
                        mob.Seconds = freezeSeconds;
                        mobs.Add(mob);
                    }
                }
                select.LastTimeUseThisSkill = now;
                Service.SkillNotFocus(0, Id, select.Id, mobs, players, 0);
                return;
            }
            if (type == 4 && (select.Template.Id == SkillIds.QuaCauKenhKhi || select.Template.Id == SkillIds.Makankosappo))
            {
                Info.Mp -= manaUse;
                Seconds = 3000;
                IsCharge = true;
                IsSkillSpecial = true;
                _ = Task.Delay(3000).ContinueWith(t =>
                {
                    try
                    {
                        IsCharge = false;
                    }
                    catch
                    {
                    }
                });
                _ = Task.Delay(4000).ContinueWith(t =>
                {
                    try
                    {
                        IsSkillSpecial = false;
                        Seconds = 0;
                    }
                    catch
                    {
                    }
                });
            }
            if (type == 6 && select.Template.Id == SkillIds.BienHinh)
            {
                IsCharge = true;
                Seconds = 3000;
                _ = Task.Delay(3000).ContinueWith(t =>
                {
                    try
                    {
                        if (!IsDeadFlag && Zone is not null)
                        {
                            SetMonkey(true);
                            int level = GetSkill(SkillIds.BienHinh)?.Point ?? 1;
                            TimeIsMonkey = (55 + 10 * level) * (Info.IsSetCaDic ? 5 : 1);
                            UpdateSkin();
                            Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
                            Service.LoadPoint();
                            RecoveryWithNotify(PlayerInfo.All, 50);
                            BroadcastLoadBody();
                            Service.UpdateBody(0, this);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Player.SkillNotFocus.BienHinh", ex);
                    }
                    finally
                    {
                        IsCharge = false;
                        Seconds = 0;
                    }
                });
            }
            if (type == 7 && select.Template.Id == SkillIds.TuPhatNo)
            {
                int distance = Utils.Utils.GetDistance(0, 0, select.Dx, select.Dy);
                Explode(distance);
            }
            if (type == 8 && select.Template.Id == SkillIds.DeTrung)
            {
                Info.Mp -= manaUse;
                select.LastTimeUseThisSkill = now;
                int[] arr = { 8, 11, 32, 25, 43, 49, 50 };
                int level = GetSkill(SkillIds.DeTrung)?.Point ?? 1;
                level = Math.Clamp(level, 1, arr.Length);
                int templateId = arr[level - 1];
                long hp = Info.HpFull * level;
                if (zone is not null)
                {
                    var mob = new MobRuntime(zone, (byte)templateId, Id, X, (short)(Y - 40))
                    {
                        Hp = hp,
                        MaxHp = hp,
                        Status = 4,
                        Sys = 0,
                        IsMobMe = true,
                        LevelBoss = 0,
                        TimeLive = 55 + 10 * level,
                        PercentDamage = select.Damage
                    };
                    MobMe = mob;
                    Service.MobMeUpdate(this, null, -1, unchecked((byte)-1), 0);
                }
            }
            if (type == 9 && select.Template.Id == SkillIds.KhienNangLuong)
            {
                Info.Mp -= manaUse;
                int seconds = 15 + (select.Point - 1) * 5;
                IsProtected = true;
                AddItemTime(ItemTimeNames.KHIEN_NANG_LUONG, 3784, seconds);
                Service.SetEffect(Id, SkillHold.AddEffect, SkillHold.Character, 33);
            }
            if (type == 10 && select.Template.Id == SkillIds.HuytSao)
            {
                IsCritFirstHit = true;
                int distance = Utils.Utils.GetDistance(0, 0, select.Dx, select.Dy);
                Info.Mp -= manaUse;
                if (zone is not null)
                {
                    foreach (var target in zone.GetPlayersSnapshot())
                    {
                        if (target is null || target.IsDeadFlag || target.IsBoss || target.IsMiniDisciple
                            || !target.IsHuman || !CanHuytSao(target))
                        {
                            continue;
                        }
                        int d = Utils.Utils.GetDistance(X, Y, target.X, target.Y);
                        if (d >= distance)
                        {
                            continue;
                        }
                        target.AddItemTime(ItemTimeNames.HUYT_SAO, 3781, 30);
                        target.IsHuytSao = true;
                        target.HpPercent = select.Damage;
                        target.Info.SetInfo(target.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, target);
                        target.RecoveryWithNotify(PlayerInfo.HpType, 50);
                        target.Service.LoadPoint();
                        target.BroadcastLoadBody();
                        Service.SetEffect(target.Id, SkillHold.AddEffect, SkillHold.Character, 39);
                        target.Hold?.Close();
                    }
                }
            }
            select.LastTimeUseThisSkill = now;
            Service.SkillNotFocus(type, Id, select.Id, mobs, players, (short)(type == 4 || type == 7 ? Seconds : 0));
        }
        catch (Exception ex)
        {
            Log.Error("Player.SkillNotFocus", ex);
        }
    }

    /// <summary>Dừng trạng thái tái tạo năng lượng (khuôn mẫu Player.stopRecoveryEnery).</summary>
    public void StopRecoveryEnergy()
    {
        IsRecoveryEnergy = false;
        if (Zone is not null)
        {
            Service.SkillNotFocus(3, Id, Select?.Id ?? (short)-1, Array.Empty<MobRuntime>(), Array.Empty<Player>(), 0);
        }
    }

    /// <summary>Nhân vật kiệt sức (khuôn mẫu Player.setDie / StartDie).</summary>
    public void StartDie()
    {
        try
        {
            if (IsDeadFlag && StatusMe == 5)
            {
                return;
            }
            DuelService.ResolveOnDeath(this);
            if (ItemLoot is not null)
            {
                DropItemLoot();
                if (Zone is { IsBlackDragonBallZone: true } blackDragonZone)
                {
                    blackDragonZone.ResetBlackDragonBallOnHolderDeath();
                }
            }
            if (MobMe is not null)
            {
                MobMe.TimeLive = 0;
            }
            if (IsMonkey)
            {
                TimeOutIsMonkey();
            }
            if (Hold is not null)
            {
                Hold.Close();
            }
            if (IsRecoveryEnergy)
            {
                StopRecoveryEnergy();
            }
            if (PhuX > 0)
            {
                PhuX = 0;
                Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
                Service.LoadPoint();
            }
            StatusMe = 5;
            IsDeadFlag = true;
            if (IsDisciple)
            {
                DiscipleDeadTime = JavaTime.CurrentTimeMillis();
            }
            Info.Hp = 0;
            IsFreeze = false;
            IsSleep = false;
            IsHeld = false;
            IsBlind = false;
            IsStone = false;
            IsCharge = false;
            IsRecoveryEnergy = false;
            IsSkillSpecial = false;
            IsCritFirstHit = false;
            Seconds = 0;
            FreezSeconds = 0;
            ClearEffect();
            Zone?.BroadcastPlayerDie(this);
            using var ms = new Message(Command.ME_DIE);
            ms.Writer.WriteByte(TypePk);
            ms.Writer.WriteShort(X);
            ms.Writer.WriteShort(Y);
            ms.Writer.WriteLong(Info.Power);
            ms.Writer.Flush();
            Service.SendMessage(ms);
        }
        catch (Exception ex)
        {
            Log.Error("Player.StartDie", ex);
        }
    }

    /// <summary>Hồi sinh tại chỗ bằng vàng từ gói ME_LIVE (khuôn mẫu Player.wakeUpFromDead).</summary>
    public void WakeUpFromDead()
    {
        try
        {
            if (!IsDeadFlag)
            {
                return;
            }
            var map = Zone?.Map;
            if (map is null)
            {
                return;
            }
            const long normalCost = 20_000_000L;
            const long blackDragonCost = 100_000_000L;
            if (map.IsDauTruong())
            {
                Service.SendThongBao("Không thể thực hiện");
                return;
            }
            bool isBlackDragonBall = map.IsBlackDragonBall();
            long cost = isBlackDragonBall ? blackDragonCost : normalCost;
            if (Gold < cost)
            {
                Service.SendThongBao(isBlackDragonBall ? "Hồi sinh trong đây cần 100tr vàng" : "Không đủ vàng để thực hiện.");
                return;
            }
            Gold -= cost;
            StatusMe = 1;
            Info.Hp = Info.HpFull;
            Info.Mp = Info.MpFull;
            IsDeadFlag = false;
            IsFreeze = false;
            IsSleep = false;
            IsHeld = false;
            IsBlind = false;
            LastWakeUp = JavaTime.CurrentTimeMillis();
            Service.PlayerLive(this);
            Service.PlayerLoadLive(this);
        }
        catch (Exception ex)
        {
            Log.Error("Player.WakeUpFromDead", ex);
        }
    }

    /// <summary>Hồi sinh đồng đội bằng kỹ năng cứu thương (khuôn mẫu Player.revival).</summary>
    public void Revival(int percent)
    {
        if (IsDeadFlag)
        {
            StatusMe = 1;
            IsDeadFlag = false;
            Service.PlayerLive(this);
            Service.PlayerLoadLive(this);
        }
        RecoveryWithNotify(PlayerInfo.All, percent);
    }

    /// <summary>Về nhà sau khi kiệt sức từ gói ME_BACK (khuôn mẫu Player.returnTownFromDead).</summary>
    public void ReturnTownFromDead()
    {
        try
        {
            if (!IsDeadFlag)
            {
                return;
            }
            int mapId = Gender switch
            {
                0 => MapNames.NHA_GOHAN,
                1 => MapNames.NHA_MOORI,
                _ => MapNames.NHA_BROLY
            };
            bool isBabidi = Zone?.Map?.IsBaseBabidi() == true;
            if (isBabidi)
            {
                mapId = MapNames.CONG_PHI_THUYEN;
            }
            Info.Hp = isBabidi ? Info.HpFull : 1;
            Info.Mp = isBabidi ? Info.MpFull : 1;
            IsDeadFlag = false;
            StatusMe = 1;
            IsFreeze = false;
            IsSleep = false;
            IsHeld = false;
            IsBlind = false;
            Service.PlayerLive(this);
            Service.LoadInfo();
            TeleportToMap(mapId, isBabidi ? (short)200 : (short)100, 336);
        }
        catch (Exception ex)
        {
            Log.Error("Player.ReturnTownFromDead", ex);
        }
    }

    /// <summary>Nhặt vật phẩm trên đất từ gói ITEMMAP_MYPICK (khuôn mẫu Player.pickItem).</summary>
    public void PickItem(Message message)
    {
        try
        {
            if (IsDeadFlag)
            {
                return;
            }
            var reader = message.Reader;
            if (reader.Available < 2)
            {
                return;
            }
            short itemMapId = reader.ReadShort();
            var zone = Zone;
            if (zone is null)
            {
                return;
            }
            var itemMap = zone.FindItemMapById(itemMapId);
            long now = JavaTime.CurrentTimeMillis();
            if (now - LastPickup < 500)
            {
                return;
            }
            LastPickup = now;
            if (itemMap is null)
            {
                return;
            }
            int distance = Utils.Utils.GetDistance(X, Y, itemMap.X, itemMap.Y);
            PickItemRuntime(itemMap, distance);
        }
        catch (Exception ex)
        {
            Log.Error("Player.PickItem", ex);
        }
    }

    /// <summary>Nhặt một vật phẩm cụ thể trên đất (khuôn mẫu Player.pickItem(ItemMap, int)).</summary>
    public void PickItemRuntime(ItemMapRuntime itemMap, int distance)
    {
        if (itemMap is null)
        {
            return;
        }
        lock (itemMap.Sync)
        {
            try
            {
                if (itemMap.IsPickedUp || distance >= 100)
                {
                    return;
                }
                var zone = Zone;
                if (zone?.Map is null)
                {
                    return;
                }
                var item = itemMap.Item;
                if (item is null)
                {
                    return;
                }
                long now = JavaTime.CurrentTimeMillis();
                if (itemMap.PlayerId != -1)
                {
                    if (itemMap.PlayerId != Id && (item.Template.Type == 8 || now - itemMap.ThrowTime < 10000))
                    {
                        Service.SendThongBao("Vật phẩm của người khác");
                        return;
                    }
                }
                bool isBlackDragon = IsBlackDragonBallId(item.Id);
                bool isNamek = IsDragonBallNamecId(item.Id);
                if (isBlackDragon && zone.Map.IsBlackDragonBall())
                {
                    if (zone.IsDoneNrd)
                    {
                        Service.SendThongBao("Cuộc chiến đã kết thúc , hãy quay lại vào ngày mai");
                        return;
                    }
                    if (BlackDragonBallExpansion.IsActive && itemMap.CountDown > 0)
                    {
                        Service.SendThongBao($"Chưa thể nhặt lúc này, hãy đợi {itemMap.CountDown} giây nữa");
                        return;
                    }
                }
                if (isNamek)
                {
                    if (NamekDragonBallId == -1)
                    {
                        NamekDragonBallId = item.Id;
                        TypePk = 5;
                        CallDragonService.RegisterNamekDragonBallPickup(this, item.Id);
                    }
                    else
                    {
                        Service.ServerMessage2("Bạn đã mang ngọc rồng trên người");
                        return;
                    }
                }
                if (item.Id == ItemNames.HOA_THACH_NGOC_RONG)
                {
                    Service.ServerMessage2("Không thể nhặt vật phẩm này");
                    return;
                }
                itemMap.IsPickedUp = true;
                string text = item.Quantity == 1 ? $"Bạn nhặt được {item.Template.Name}" : string.Empty;
                if (item.Id == ItemNames.DUI_GA && TaskMain is not null && TaskMain.Id == 2 && TaskMain.Index == 0)
                {
                    UpdateTaskCount(1);
                }
                if (isBlackDragon || isNamek)
                {
                    if (Session?.User is not null && Session.User.Activated == 0)
                    {
                        Service.SendThongBao("Bạn cần kích hoạt thành viên để sử dụng tính năng này");
                        itemMap.IsPickedUp = false;
                        return;
                    }
                    ItemLoot = item;
                    UpdateBag();
                    if (zone.Map.IsBlackDragonBall() && zone.IsBlackDragonBallZone)
                    {
                        zone.HandleBlackDragonBallPicked(this, itemMap);
                    }
                }
                else if (item.Id == ItemNames.DUA_BE)
                {
                    itemMap.IsPickedUp = false;
                    if (TaskMain is not null && TaskMain.Id == 3 && TaskMain.Index == 1)
                    {
                        text = "Wow, một đứa bé dễ thương";
                        TaskNext();
                        UpdateSkin();
                        Service.SetItemBag();
                        Service.SetItemBody();
                        BroadcastLoadBody();
                    }
                    else
                    {
                        return;
                    }
                }
                else if (item.Id == ItemNames.DUI_GA_NUONG)
                {
                    Info.Recovery(PlayerInfo.All, 100);
                    Service.SendThongBao($"Bạn vừa ăn {item.Template.Name}");
                }
                else if (item.Id == ItemNames.CA_CHUA || item.Id == ItemNames.SOCOLA)
                {
                    Info.Recovery(PlayerInfo.HpType, 100);
                    Service.SendThongBao($"Bạn vừa ăn {item.Template.Name}");
                }
                else if (item.Id == ItemNames.CA_ROT)
                {
                    Info.Recovery(PlayerInfo.MpType, 100);
                    Service.SendThongBao($"Bạn vừa ăn {item.Template.Name}");
                }
                else
                {
                    if (item.Id == ItemNames.TRUYEN_TRANH && TaskMain is not null && TaskMain.Id == 14 && TaskMain.Index == 1)
                    {
                        TaskNext();
                        text = "Bạn nhặt được Truyện tranh tập 2";
                    }
                    // Tùy chọn 107 (mở rộng ô) khi vật phẩm rơi từ quái cùng cấp
                    if (item.Template.Type <= 4 && itemMap.PlayerId == Id && itemMap.IsThrowFromMob
                        && Math.Abs(itemMap.MobLevel - Info.Level) < 4 && Utils.Utils.NextInt(10) == 0)
                    {
                        int r = Utils.Utils.NextInt(15);
                        int hole = r == 0 ? 3 : (r < 5 ? 2 : 1);
                        item.AddItemOption(new ItemOption(107, hole));
                    }
                    switch (item.Template.Type)
                    {
                        case 9:
                            Gold += item.Quantity;
                            text = string.Empty;
                            break;
                        case 10:
                            Diamond += item.Quantity;
                            text = string.Empty;
                            break;
                        case 34:
                            DiamondLock += item.Quantity;
                            text = string.Empty;
                            break;
                        default:
                            if (GetSlotNullInBag() == 0)
                            {
                                itemMap.IsPickedUp = false;
                                Service.SendThongBao("Hành trang đã đầy");
                                return;
                            }
                            if (!AddItem(item))
                            {
                                itemMap.IsPickedUp = false;
                                Service.SendThongBao("Hành trang đã đầy");
                                return;
                            }
                            break;
                    }
                }
                Service.PickItem(itemMap, this, text);
                  // Client chỉ xóa vật phẩm khỏi màn hình khi nhận ITEMMAP_REMOVE (-21).
                  // Runtime đã xóa item nhưng không broadcast sẽ để lại vật phẩm ma trên client.
                  zone.RemoveItemMap(itemMap, true);
            }
            catch (Exception ex)
            {
                Log.Error("Player.PickItemRuntime", ex);
            }
        }
    }

    /// <summary>Xử lý gói CHANGE_ONSKILL: cập nhật bảng kỹ năng nhanh (khuôn mẫu Player.changeOnSkill).</summary>
    public void ChangeOnSkill(Message message)
    {
        try
        {
            if (IsDeadFlag)
            {
                return;
            }
            var reader = message.Reader;
            int len = Math.Min(reader.Available, Shortcut.Length);
            for (int i = 0; i < len; i++)
            {
                byte b = reader.ReadByte();
                Shortcut[i] = b == 255 ? -1 : b;
            }
            if (Service is not null && Shortcut is not null)
            {
                var shortcutData = new byte[10];
                for (int i = 0; i < 10 && i < Shortcut.Length; i++)
                {
                    shortcutData[i] = (byte)Shortcut[i];
                }
                Service.ChangeOnSkill(shortcutData);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.ChangeOnSkill", ex);
        }
    }

    /// <summary>Xử lý gói GET_ITEM: chuyển vật phẩm giữa hành trang, trang bị và rương (khuôn mẫu Player.getItem).</summary>
    public void GetItem(Message message)
    {
        try
        {
            var reader = message.Reader;
            if (reader.Available < 2)
            {
                return;
            }
            byte type = reader.ReadByte();
            byte index = reader.ReadByte();
            switch (type)
            {
                case 4: // BAG_BODY: mặc trang bị từ hành trang
                    ItemBagToBody(index);
                    break;
                case 5: // BODY_BAG: tháo trang bị vào hành trang
                    ItemBodyToBag(index);
                    break;
                case 3: // BODY_BOX: cất trang bị vào rương
                    ItemBodyToBox(index);
                    break;
                case 2: // BOX_BODY: mặc trang bị từ rương
                    ItemBoxToBody(index);
                    break;
                case 1: // BAG_BOX: cất vật phẩm từ hành trang vào rương
                    ItemBagToBox(index);
                    break;
                case 0: // BOX_BAG: lấy vật phẩm từ rương ra hành trang
                    ItemBoxToBag(index);
                    break;
                case 6: // BAG_PET: mặc trang bị từ hành trang cho đệ tử
                    DiscipleService.ItemBagToPet(this, index);
                    break;
                case 7: // PET_BAG: tháo trang bị của đệ tử vào hành trang
                    DiscipleService.ItemPetToBag(this, index);
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.GetItem", ex);
        }
    }

    private static bool IsHomeMap(int mapId) => mapId is MapNames.NHA_GOHAN or MapNames.NHA_MOORI or MapNames.NHA_BROLY;

    private static int ResolveBodySlot(int templateType)
    {
        return templateType switch
        {
            32 => 6,
            23 or 24 => 7,
            11 => 8,
            37 => 9,
            18 => 10,
            19 or 21 or 38 => 11,
            17 => 12,
            26 => 13,
            35 => 14,
            _ => templateType
        };
    }

    private void ItemBagToBody(int index)
    {
        if (IsDeadFlag)
        {
            return;
        }
        if (index < 0 || index >= ItemBag.Length)
        {
            return;
        }
        var item = ItemBag[index];
        if (item is null)
        {
            return;
        }
        var template = item.Template;
        if (template.Gender <= 2 && template.Gender != Gender)
        {
            Service.SendThongBao("Bạn không thể sử dụng trang bị này");
            return;
        }
        if (template.Require > Info.Power)
        {
            Service.SendThongBao("Sức mạnh không đạt yêu cầu.");
            return;
        }
        int bodyIndex = ResolveBodySlot(template.Type);
        if (bodyIndex < 0 || bodyIndex >= ItemBody.Length)
        {
            return;
        }
        if (bodyIndex == 5)
        {
            LastXChuong = JavaTime.CurrentTimeMillis();
        }
        var old = ItemBody[bodyIndex];
        var equipped = item.Clone();
        equipped.IndexUI = bodyIndex;
        ItemBody[bodyIndex] = equipped;
        if (old is not null)
        {
            var oldClone = old.Clone();
            oldClone.IndexUI = index;
            ItemBag[index] = oldClone;
        }
        else
        {
            ItemBag[index] = null;
            SortBag(index, false);
        }
        RefreshEquip(true, false);
        Service.UpdateBagPlayer(this);
    }

    private void ItemBodyToBag(int index)
    {
        if (IsDeadFlag)
        {
            return;
        }
        if (index < 0 || index >= ItemBody.Length)
        {
            return;
        }
        var item = ItemBody[index];
        if (item is null)
        {
            return;
        }
        if (GetSlotNullInBag() == 0)
        {
            Service.ServerMessage2("Hành trang đã đầy");
            return;
        }
        for (int i = 0; i < ItemBag.Length; i++)
        {
            if (ItemBag[i] is not null)
            {
                continue;
            }
            var clone = item.Clone();
            clone.IndexUI = i;
            ItemBag[i] = clone;
            ItemBody[index] = null;
            RefreshEquip(true, false);
            Service.UpdateBagPlayer(this);
            return;
        }
    }

    private void ItemBodyToBox(int index)
    {
        if (IsDeadFlag)
        {
            return;
        }
        if (index < 0 || index >= ItemBody.Length)
        {
            return;
        }
        if (Map is null || !IsHomeMap(Map.MapId))
        {
            return;
        }
        var item = ItemBody[index];
        if (item is null)
        {
            return;
        }
        if (GetSlotNullInBox() == 0)
        {
            Service.ServerMessage2("Rương đồ đã đầy");
            return;
        }
        for (int i = 0; i < ItemBox.Length; i++)
        {
            if (ItemBox[i] is not null)
            {
                continue;
            }
            var clone = item.Clone();
            clone.IndexUI = i;
            ItemBox[i] = clone;
            ItemBody[index] = null;
            RefreshEquip(false, true);
            Service.UpdateBagPlayer(this);
            return;
        }
    }

    private void ItemBoxToBody(int index)
    {
        if (IsDeadFlag)
        {
            return;
        }
        if (index < 0 || index >= ItemBox.Length)
        {
            return;
        }
        if (Map is null || !IsHomeMap(Map.MapId))
        {
            return;
        }
        var item = ItemBox[index];
        if (item is null)
        {
            return;
        }
        var template = item.Template;
        if (template.Gender <= 2 && template.Gender != Gender)
        {
            Service.SendThongBao("Bạn không thể sử dụng trang bị này");
            return;
        }
        if (template.Require > Info.Power)
        {
            Service.SendThongBao("Sức mạnh không đạt yêu cầu.");
            return;
        }
        int bodyIndex = ResolveBodySlot(template.Type);
        if (bodyIndex < 0 || bodyIndex >= ItemBody.Length)
        {
            return;
        }
        if (bodyIndex == 5)
        {
            LastXChuong = JavaTime.CurrentTimeMillis();
        }
        var old = ItemBody[bodyIndex];
        var equipped = item.Clone();
        equipped.IndexUI = bodyIndex;
        ItemBody[bodyIndex] = equipped;
        if (old is not null)
        {
            var oldClone = old.Clone();
            oldClone.IndexUI = index;
            ItemBox[index] = oldClone;
        }
        else
        {
            ItemBox[index] = null;
            SortBox(index, false);
        }
        RefreshEquip(false, true);
        Service.UpdateBagPlayer(this);
    }

    private void ItemBagToBox(int index)
    {
        if (IsDeadFlag)
        {
            return;
        }
        if (index < 0 || index >= ItemBag.Length)
        {
            return;
        }
        if (Map is null || !IsHomeMap(Map.MapId))
        {
            return;
        }
        var item = ItemBag[index];
        if (item is null)
        {
            return;
        }
        if (item.Id == ItemNames.MANH_VO_BONG_TAI || item.Id == ItemNames.THOI_VANG)
        {
            Service.DialogMessage("Không thể cất vật phẩm này");
            return;
        }
        if (GetSlotNullInBox() == 0)
        {
            Service.ServerMessage2("Rương đồ đã đầy");
            return;
        }
        int quantityMax = GetMaxItemQuantity();
        int having = GetQuantityInBoxById(item.Id);
        int quantityCanAdd = Math.Min(item.Quantity, Math.Max(0, quantityMax - having));
        if (quantityCanAdd <= 0)
        {
            return;
        }
        bool added = false;
        if (item.Template.IsUpToUp())
        {
            int boxIndex = GetIndexBoxById(item.Id);
            if (boxIndex != -1 && ItemBox[boxIndex] is not null)
            {
                ItemBox[boxIndex]!.Quantity += quantityCanAdd;
                item.Quantity -= quantityCanAdd;
                if (item.Quantity <= 0)
                {
                    ItemBag[index] = null;
                    SortBag(index, false);
                }
                added = true;
            }
        }
        if (!added)
        {
            for (int i = 0; i < ItemBox.Length; i++)
            {
                if (ItemBox[i] is not null)
                {
                    continue;
                }
                var clone = item.Clone();
                clone.IndexUI = i;
                clone.Quantity = quantityCanAdd;
                ItemBox[i] = clone;
                item.Quantity -= quantityCanAdd;
                if (item.Quantity <= 0)
                {
                    ItemBag[index] = null;
                    SortBag(index, false);
                }
                break;
            }
        }
        Service.SetItemBag();
        Service.SetItemBox();
    }

    private void ItemBoxToBag(int index)
    {
        if (IsDeadFlag)
        {
            return;
        }
        if (index < 0 || index >= ItemBox.Length)
        {
            return;
        }
        if (Map is null || !IsHomeMap(Map.MapId))
        {
            return;
        }
        var item = ItemBox[index];
        if (item is null)
        {
            return;
        }
        if (GetSlotNullInBag() == 0)
        {
            Service.ServerMessage2("Hành trang đã đầy");
            return;
        }
        int quantityMax = GetMaxItemQuantity();
        int having = GetQuantityInBagById(item.Id);
        int quantityCanAdd = Math.Min(item.Quantity, Math.Max(0, quantityMax - having));
        if (quantityCanAdd <= 0)
        {
            return;
        }
        bool added = false;
        if (item.Template.IsUpToUp())
        {
            int bagIndex = GetIndexBagById(item.Id);
            if (bagIndex != -1 && ItemBag[bagIndex] is not null)
            {
                ItemBag[bagIndex]!.Quantity += quantityCanAdd;
                item.Quantity -= quantityCanAdd;
                if (item.Quantity <= 0)
                {
                    ItemBox[index] = null;
                    SortBox(index, false);
                }
                added = true;
            }
        }
        if (!added)
        {
            for (int i = 0; i < ItemBag.Length; i++)
            {
                if (ItemBag[i] is not null)
                {
                    continue;
                }
                var clone = item.Clone();
                clone.IndexUI = i;
                clone.Quantity = quantityCanAdd;
                ItemBag[i] = clone;
                item.Quantity -= quantityCanAdd;
                if (item.Quantity <= 0)
                {
                    ItemBox[index] = null;
                    SortBox(index, false);
                }
                break;
            }
        }
        if (TaskMain is not null && TaskMain.Id == 0 && TaskMain.Index == 3)
        {
            TaskNext();
        }
        Service.SetItemBag();
        Service.SetItemBox();
    }

    /// <summary>Phát trò chuyện trong khu vực theo mã người nói (khuôn mẫu MapService.chat).</summary>
    public void BroadcastChat(int speakerId, string text)
    {
        var zone = Zone;
        if (zone is null)
        {
            return;
        }
        zone.BroadcastToZone(() =>
        {
            var ms = new Message(Command.CHAT_MAP);
            ms.Writer.WriteInt(speakerId);
            ms.Writer.WriteUTF(text);
            ms.Writer.Flush();
            return ms;
        });
    }
}
