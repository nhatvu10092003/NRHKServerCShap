// ============================================================================
// Tệp: DiscipleBotService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý vòng đời và trí tuệ nhân tạo của đệ tử đi theo sư phụ trong
//            thế giới: nạp từ cơ sở dữ liệu, vào/rời khu vực, học kỹ năng, cộng
//            tiềm năng, tấn công mục tiêu, hợp thể Porata và lưu trạng thái.
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Trạng thái runtime của một đệ tử đang sống trong thế giới.</summary>
public sealed class DiscipleBotState
{
    public Player Bot { get; set; } = null!;
    public List<Player> Targets { get; } = new();
    public long LastHalfSecond { get; set; }
    public long LastOneSecond { get; set; }
    public long LastOneMinute { get; set; }
    public long LastFiveSeconds { get; set; }
    public long LastAi { get; set; }
}

/// <summary>Nghiệp vụ đệ tử bot (tương đương Disciple.java của máy chủ gốc).</summary>
public static class DiscipleBotService
{
    private static readonly object Sync = new();
    private static readonly Dictionary<int, DiscipleBotState> States = new();

    private static DiscipleBotState? FindState(Player owner)
    {
        lock (Sync)
        {
            if (States.TryGetValue(owner.Id, out var state))
            {
                if (ReferenceEquals(state.Bot, owner.MyDisciple))
                {
                    return state;
                }
                States.Remove(owner.Id);
            }
            if (owner.MyDisciple is { IsDisciple: true } bot)
            {
                state = new DiscipleBotState { Bot = bot };
                States[owner.Id] = state;
                return state;
            }
            return null;
        }
    }

    private static void RemoveState(Player owner)
    {
        lock (Sync)
        {
            States.Remove(owner.Id);
        }
    }

    /// <summary>Nạp đệ tử từ cơ sở dữ liệu thành bot đang sống nếu chưa có.</summary>
    public static Player? EnsureLive(Player owner)
    {
        if (owner is null || !owner.IsHuman)
        {
            return null;
        }
        if (owner.MyDisciple is { IsDisciple: true } existing)
        {
            FindState(owner);
            return existing;
        }
        DiscipleRecord? record = DiscipleService.LoadDisciple(owner.Id);
        if (record is null)
        {
            return null;
        }
        Player bot = CreateBot(owner, record);
        owner.MyDisciple = bot;
        var state = new DiscipleBotState { Bot = bot };
        lock (Sync)
        {
            States[owner.Id] = state;
        }
        return bot;
    }

    /// <summary>Khôi phục đệ tử khi nhân vật đăng nhập và gửi PET_INFO tương ứng.</summary>
    public static void RestoreOnLogin(Player owner)
    {
        Player? bot = EnsureLive(owner);
        if (bot is not null)
        {
            bot.Master = owner;
            bot.MapId = owner.MapId;
            bot.X = owner.X;
            bot.Y = owner.Y;
            owner.Service.SendPetInfoType(1);
        }
        else
        {
            owner.Service.SendPetInfoType(0);
        }
    }

    private static Player CreateBot(Player owner, DiscipleRecord record)
    {
        int classId = record.Planet == 3 ? owner.ClassId : record.Planet;
        var bot = new Player
        {
            Id = -owner.Id,
            Name = record.Name,
            Gender = record.Planet,
            ClassId = (byte)classId,
            IsBot = true,
            IsDisciple = true,
            Master = owner,
            TypeDisciple = record.Type,
            SkillOpened = record.SkillOpened,
            PetBonus = record.Bonus,
            DiscipleStatus = record.Status,
            TestCharId = -1,
            KillCharId = -1,
            MapId = owner.MapId,
            X = owner.X,
            Y = owner.Y,
            LastAttack = 0
        };
        bot.ItemBody = DiscipleService.BuildItemBody(record.Items);
        bot.ItemBag = new Item?[20];
        bot.ItemBox = new Item?[20];
        var info = record.Info ?? new PlayerInfo(classId);
        bot.Info = info;
        info.ApplyCharLevelPercent(ServerData.Current?.Powers ?? new List<long>());
        info.SetInfo(bot.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
        if (info.PercentMiss <= 0)
        {
            info.PercentMiss = 10;
        }
        bot.Info.SetMaxStamina();
        if (bot.Info.Stamina <= 0)
        {
            bot.Info.Stamina = bot.Info.MaxStamina;
        }
        bot.Skills = new List<Skill>();
        foreach (var entry in DiscipleService.ParseSkillEntries(record.SkillJson))
        {
            if (entry.Id <= 0)
            {
                continue;
            }
            Skill? skill = ServerData.Current?.FindSkill(classId, entry.Id, entry.Level)
                ?? DiscipleService.FindAnySkill(entry.Id, entry.Level);
            if (skill is null)
            {
                continue;
            }
            Skill clone = skill.Clone();
            clone.LastTimeUseThisSkill = entry.LastTime;
            ApplySkillCooldown(clone, entry.Id);
            bot.Skills.Add(clone);
        }
        bot.Select = bot.Skills.FirstOrDefault(s => s.Point > 0 && s.Id >= 0 && s.Template.IsAttackSkill())
            ?? bot.Skills.FirstOrDefault();
        bot.UpdateSkin();
        return bot;
    }

    private static void ApplySkillCooldown(Skill skill, int templateId)
    {
        if (templateId is 0 or 2 or 4)
        {
            skill.CoolDown = 700;
        }
        else if (templateId is 1 or 3 or 5)
        {
            skill.CoolDown = 1300;
        }
    }

    /// <summary>Lưu trạng thái đệ tử đang sống về bảng nr_disciple.</summary>
    public static void Persist(Player owner)
    {
        if (owner?.MyDisciple is not { IsDisciple: true } bot)
        {
            return;
        }
        try
        {
            long savedHp = bot.Info.Hp;
            if (bot.IsDead())
            {
                bot.Info.Hp = 1;
            }
            var items = new List<Item>();
            foreach (var item in bot.ItemBody)
            {
                if (item is not null && !item.IsNull())
                {
                    items.Add(item);
                }
            }
            string itemBodyJson = ItemJson.ToJson(items);
            string infoJson = JsonSerializer.Serialize(bot.Info);
            string skillJson = JsonSerializer.Serialize(bot.Skills.Select(s => new
            {
                id = (int)s.Template.Id,
                level = s.Point,
                last_time_use = s.LastTimeUseThisSkill
            }));
            bot.Info.Hp = savedHp;
            Database.Database.Execute(
                "UPDATE nr_disciple SET name = @name, item_body = @item_body, skill = @skill, info = @info, " +
                "planet = @planet, status = @status, skill_opened = @skill_opened, type = @type, bonus = @bonus " +
                "WHERE id = @id",
                Database.Database.Param("@name", bot.Name),
                Database.Database.Param("@item_body", itemBodyJson),
                Database.Database.Param("@skill", skillJson),
                Database.Database.Param("@info", infoJson),
                Database.Database.Param("@planet", bot.Gender),
                Database.Database.Param("@status", bot.DiscipleStatus),
                Database.Database.Param("@skill_opened", bot.SkillOpened),
                Database.Database.Param("@type", bot.TypeDisciple),
                Database.Database.Param("@bonus", bot.PetBonus),
                Database.Database.Param("@id", bot.Id));
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleBotService.Persist", ex);
        }
    }

    /// <summary>Gỡ đệ tử khỏi khu vực hiện tại nhưng vẫn giữ trạng thái sống.</summary>
    public static void RemoveFromZone(Player bot)
    {
        if (bot.Zone is Zone zone)
        {
            zone.RuntimeRemovePlayer(bot);
        }
        bot.ClearEffect();
        if (bot.IsMonkey)
        {
            bot.TimeOutIsMonkey();
        }
    }

    /// <summary>Gỡ và hủy đệ tử đang sống khi xóa đệ tử hoặc đăng xuất.</summary>
    public static void Detach(Player owner, bool save = true)
    {
        if (owner?.MyDisciple is not { } bot)
        {
            return;
        }
        if (save && bot.IsDisciple)
        {
            Persist(owner);
        }
        if (bot.Zone is Zone zone)
        {
            zone.RuntimeRemovePlayer(bot);
        }
        owner.MyDisciple = null;
        RemoveState(owner);
    }

    /// <summary>Đưa đệ tử vào cùng khu vực với sư phụ (khuôn mẫu Zone.enter).</summary>
    public static void EnterWithOwner(Player owner, Zone zone)
    {
        if (owner?.MyDisciple is not { IsDisciple: true } bot)
        {
            return;
        }
        var map = zone.Map ?? ServerData.Current?.GetMap(zone.MapId);
        if (owner.IsDeadFlag || bot.DiscipleStatus == 3 || owner.IsNhapThe)
        {
            return;
        }
        if (map is not null && (map.IsMapSingle() || map.IsDauTruong()))
        {
            bot.ClearEffect();
            if (bot.IsMonkey)
            {
                bot.TimeOutIsMonkey();
            }
            return;
        }
        FollowMaster(owner, bot);
        if (bot.Zone is Zone oldZone && !ReferenceEquals(oldZone, zone))
        {
            oldZone.RuntimeRemovePlayer(bot);
        }
        bot.MapId = zone.MapId;
        bot.Teleport = 0;
        bot.Info.PercentMiss = bot.Info.PercentMiss > 0 ? bot.Info.PercentMiss : 10;
        bot.UpdateSkin();
        bot.Info.SetInfo(bot.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
        zone.RuntimeAddPlayer(bot);
    }

    /// <summary>Gỡ đệ tử khỏi khu vực khi sư phụ rời khu vực.</summary>
    public static void LeaveWithOwner(Player owner)
    {
        if (owner?.MyDisciple is not { IsDisciple: true } bot)
        {
            return;
        }
        if (bot.Zone is Zone zone)
        {
            zone.RuntimeRemovePlayer(bot);
        }
    }

    /// <summary>Cập nhật đệ tử theo nhịp khu vực mỗi giây.</summary>
    public static void Tick(Zone zone, long now)
    {
        foreach (var owner in zone.GetPlayersSnapshot())
        {
            if (owner.IsBot)
            {
                continue;
            }
            if (owner.MyDisciple is not { IsDisciple: true } bot)
            {
                continue;
            }
            var state = FindState(owner);
            if (state is null)
            {
                continue;
            }
            try
            {
                if (now - state.LastHalfSecond >= 500)
                {
                    state.LastHalfSecond = now;
                    PotentialUp(bot);
                }
                if (now - state.LastOneSecond >= 1000)
                {
                    state.LastOneSecond = now;
                    UpdateEveryOneSecond(owner, bot, now);
                }
                if (now - state.LastOneMinute >= 60000)
                {
                    state.LastOneMinute = now;
                    if (bot.Zone is not null && !bot.IsDeadFlag)
                    {
                        MoveTo(bot, (short)(bot.X + Utils.Utils.NextInt(-50, 51)), bot.Y);
                    }
                }
                if (now - state.LastFiveSeconds >= 5000)
                {
                    state.LastFiveSeconds = now;
                    UpdateEveryFiveSeconds(owner, bot, now);
                }
                if (now - state.LastAi >= 300)
                {
                    state.LastAi = now;
                    AiUpdate(owner, bot, state, now);
                }
            }
            catch (Exception ex)
            {
                Log.Error("DiscipleBotService.Tick", ex);
            }
        }
    }

    private static void UpdateEveryOneSecond(Player owner, Player bot, long now)
    {
        var masterZone = owner.Zone;
        if (masterZone is null)
        {
            if (bot.Zone is not null)
            {
                LeaveBotZone(bot);
            }
            return;
        }
        if (bot.IsDeadFlag && now - bot.DiscipleDeadTime >= 30000)
        {
            FollowMaster(owner, bot);
            bot.Info.Hp = bot.Info.HpFull;
            bot.Info.Mp = bot.Info.MpFull;
            bot.IsDeadFlag = false;
            if (bot.Zone is not null)
            {
                LeaveBotZone(bot);
            }
            if (bot.StatusMe != 3)
            {
                bot.StatusMe = 1;
            }
            var map = masterZone.Map;
            if (map is not null && !map.IsMapSingle() && bot.DiscipleStatus != 3 && !owner.IsNhapThe)
            {
                EnterWithOwner(owner, masterZone);
            }
            SendDiscipleChat(owner, bot, "Sư phụ ơi con đây nè");
        }
        if (bot.IsRecoveryEnergy)
        {
            bot.StopRecoveryEnergy();
        }
        if (!bot.IsBlind && !bot.IsFreeze && !bot.IsSleep && !bot.IsCharge
            && bot.DiscipleStatus == 1
            && Utils.Utils.GetDistance(owner.X, owner.Y, bot.X, bot.Y) > 50)
        {
            FollowMaster(owner, bot);
            bot.Service.PlayerMove(bot);
        }
        LearnSkill(bot);
    }

    private static void UpdateEveryFiveSeconds(Player owner, Player bot, long now)
    {
        bool needPotion = bot.Info.Stamina == 0
            || bot.Info.Mp <= bot.Info.MpFull * 10 / 100
            || bot.Info.Hp <= bot.Info.HpFull * 10 / 100;
        if (needPotion)
        {
            if (!DoUsePotion(owner))
            {
                SendDiscipleChat(owner, bot, "Sư phụ ơi cho con đậu thần");
            }
        }
        else if (now - owner.LastAttack >= 900000 && !owner.IsBuaDeTu)
        {
            SendDiscipleChat(owner, bot, "Sao sư phụ không đánh đi?");
        }
    }

    public static bool DoUsePotion(Player owner)
    {
        if (owner.ItemBag is null)
        {
            return false;
        }
        foreach (var item in owner.ItemBag)
        {
            if (item is null || item.IsNull() || item.Template.Type != 6)
            {
                continue;
            }
            ItemUseService.UseItem(owner, (byte)0, (byte)1, (byte)255, (short)item.Template.Id);
            return true;
        }
        return false;
    }

    private static void AiUpdate(Player owner, Player bot, DiscipleBotState state, long now)
    {
        if (!ReferenceEquals(bot.Zone, owner.Zone) || owner.Zone is null)
        {
            return;
        }
        if (owner.IsDeadFlag || bot.IsDeadFlag)
        {
            return;
        }
        if (bot.IsFreeze || bot.IsSleep || bot.IsHeld || bot.IsStone || bot.IsCharge)
        {
            return;
        }
        if ((bot.DiscipleStatus != 1 && bot.DiscipleStatus != 2) || bot.IsAttacking)
        {
            return;
        }
        ChangeSkill(bot, 0);
        if (bot.SkillOpened >= 3 && bot.Skills.Count > 2
            && bot.Skills[2].Template.Id is SkillIds.ThaiDuongHaSan or SkillIds.TaiTaoNangLuong
            && !bot.Skills[2].IsCooldown(now))
        {
            ChangeSkill(bot, 2);
        }
        if (bot.SkillOpened >= 4 && bot.Skills.Count > 3 && !bot.Skills[3].IsCooldown(now))
        {
            ChangeSkill(bot, 3);
        }
        if (!bot.IsRecoveryEnergy && !bot.IsCharge)
        {
            object? target = TargetDetect(owner, bot, state);
            if (target is not null)
            {
                Attack(owner, bot, target);
            }
            else if (Utils.Utils.GetDistance(owner.X, owner.Y, bot.X, bot.Y) > 50)
            {
                FollowMaster(owner, bot);
            }
        }
        if (bot.Select is not null)
        {
            switch (bot.Select.Template.Id)
            {
                case SkillIds.ThaiDuongHaSan:
                    if (!bot.IsRecoveryEnergy)
                    {
                        bot.SkillNotFocus(0);
                    }
                    break;
                case SkillIds.TaiTaoNangLuong:
                    if ((bot.Info.Hp < bot.Info.HpFull || bot.Info.Mp < bot.Info.MpFull) && !bot.IsRecoveryEnergy)
                    {
                        bot.SkillNotFocus(1);
                    }
                    break;
                case SkillIds.DeTrung:
                    bot.SkillNotFocus(8);
                    break;
                case SkillIds.BienHinh:
                    bot.SkillNotFocus(6);
                    break;
                case SkillIds.KhienNangLuong:
                    bot.SkillNotFocus(9);
                    break;
            }
        }
        if (bot.SkillOpened >= 2 && bot.Skills.Count > 1
            && bot.Skills[1].Template.Id is SkillIds.ChieuDamDemon or SkillIds.ChieuDamDragon or SkillIds.ChieuDamGalick)
        {
            ChangeSkillIndex(bot, 2);
        }
    }

    private static void LearnSkill(Player bot)
    {
        var petSkills = DiscipleService.GetPetSkills();
        if (bot.SkillOpened >= petSkills.Count)
        {
            return;
        }
        PetSkillInfo pet = petSkills[bot.SkillOpened];
        if (bot.Info.Power < pet.PowerRequire)
        {
            return;
        }
        int templateId = 0;
        if (bot.SkillOpened == 0)
        {
            int r = Utils.Utils.NextInt(100);
            templateId = r < 40 ? SkillIds.ChieuKamejoko : r < 70 ? SkillIds.ChieuMasenko : SkillIds.ChieuAntomic;
        }
        else if (bot.SkillOpened == 1)
        {
            if (Utils.Utils.NextInt(10) == 0)
            {
                templateId = SkillIds.ThaiDuongHaSan;
            }
            else if (Utils.Utils.NextInt(3) == 0)
            {
                templateId = SkillIds.TaiTaoNangLuong;
            }
            else
            {
                templateId = SkillIds.KaioKen;
            }
        }
        else
        {
            if (pet.Skills.Count > 0)
            {
                templateId = pet.Skills[Utils.Utils.NextInt(pet.Skills.Count)];
            }
        }
        if (bot.TypeDisciple == 2)
        {
            if (bot.SkillOpened == 0)
            {
                templateId = SkillIds.ChieuKamejoko;
            }
            else if (bot.SkillOpened == 1)
            {
                templateId = Utils.Utils.NextInt(3) == 0 ? SkillIds.ThaiDuongHaSan : SkillIds.TaiTaoNangLuong;
            }
        }
        if (templateId <= 0)
        {
            return;
        }
        Skill? skill = ServerData.Current?.FindSkill(bot.ClassId, templateId, 1)
            ?? DiscipleService.FindAnySkill(templateId, 1);
        if (skill is null)
        {
            return;
        }
        Skill clone = skill.Clone();
        ApplySkillCooldown(clone, templateId);
        bot.Skills.Add(clone);
        bot.SkillOpened++;
    }

    private static void ChangeSkill(Player bot, int index)
    {
        if (index == 0 && bot.SkillOpened >= 3 && bot.Skills.Count > 2
            && bot.Skills[2].Template.Id == SkillIds.KaioKen
            && bot.Info.Hp >= bot.Info.HpFull / 10
            && bot.Info.Mp >= bot.Info.MpFull / 10)
        {
            bot.Select = bot.Skills[2];
            return;
        }
        if (index >= 0 && index < bot.Skills.Count)
        {
            bot.Select = bot.Skills[index];
        }
    }

    /// <summary>Đổi kỹ năng theo ô như vật phẩm 2297..2299, dùng cho cả bot đang sống.</summary>
    public static void ChangeSkillIndex(Player bot, int index)
    {
        if (bot is null || bot.Skills is null)
        {
            return;
        }
        int random = Utils.Utils.NextInt(100);
        int templateId = 0;
        if (bot.TypeDisciple == 2)
        {
            if (index == 2)
            {
                templateId = SkillIds.ChieuKamejoko;
            }
            else if (index == 3)
            {
                templateId = random < 50 ? SkillIds.ThaiDuongHaSan : SkillIds.TaiTaoNangLuong;
            }
        }
        else if (index == 2)
        {
            templateId = random < 50 ? SkillIds.ChieuMasenko
                : random < 85 ? SkillIds.ChieuAntomic : SkillIds.ChieuKamejoko;
        }
        else if (index == 3)
        {
            templateId = random < 70 ? SkillIds.KaioKen
                : random < 85 ? SkillIds.TaiTaoNangLuong : SkillIds.ThaiDuongHaSan;
        }
        else if (index == 4)
        {
            templateId = random < 40 ? SkillIds.DeTrung
                : random < 80 ? SkillIds.KhienNangLuong : SkillIds.BienHinh;
        }
        if (templateId <= 0)
        {
            return;
        }
        Skill? skill = ServerData.Current?.FindSkill(bot.ClassId, templateId, 1)
            ?? DiscipleService.FindAnySkill(templateId, 1);
        if (skill is null)
        {
            return;
        }
        Skill clone = skill.Clone();
        ApplySkillCooldown(clone, templateId);
        clone.CoolDown = 1000;
        int slot = index - 1;
        while (bot.Skills.Count <= slot)
        {
            bot.Skills.Add(skill.Clone());
        }
        bot.Skills[slot] = clone;
    }

    /// <summary>Đổi kỹ năng theo vật phẩm 1037..1039 (Kamejoko/Thái Dương Hạ San/Biến Hình).</summary>
    public static bool UpdateSkillFromItem(Player bot, int index)
    {
        if (bot.SkillOpened < index + 1)
        {
            return false;
        }
        int templateId = index switch
        {
            1 => SkillIds.ChieuKamejoko,
            2 => SkillIds.ThaiDuongHaSan,
            3 => SkillIds.BienHinh,
            _ => -1
        };
        if (templateId < 0)
        {
            return false;
        }
        Skill? skill = ServerData.Current?.FindSkill(bot.ClassId, templateId, 1)
            ?? DiscipleService.FindAnySkill(templateId, 1);
        if (skill is null)
        {
            return false;
        }
        Skill clone = skill.Clone();
        ApplySkillCooldown(clone, templateId);
        if (templateId == SkillIds.ChieuKamejoko)
        {
            clone.CoolDown = 1000;
        }
        while (bot.Skills.Count <= index)
        {
            bot.Skills.Add(skill.Clone());
        }
        bot.Skills[index] = clone;
        return true;
    }

    public static void AddTarget(Player owner, Player attacker)
    {
        if (owner?.MyDisciple is not { IsDisciple: true } bot || attacker is null)
        {
            return;
        }
        if (ReferenceEquals(attacker, owner) || ReferenceEquals(attacker, bot))
        {
            return;
        }
        var state = FindState(owner);
        if (state is null)
        {
            return;
        }
        if (!state.Targets.Contains(attacker))
        {
            state.Targets.Add(attacker);
            if (bot.Zone is not null)
            {
                SendDiscipleChat(owner, bot, "Mi làm ta nổi giận rồi " + attacker.Name);
            }
        }
    }

    private static object? TargetDetect(Player owner, Player bot, DiscipleBotState state)
    {
        int limit = bot.DiscipleStatus == 2 ? 600 : bot.SkillOpened >= 2 ? 200 : 40;
        var zone = bot.Zone;
        if (zone is null)
        {
            return null;
        }
        Player? closestPlayer = null;
        int closestDistance = int.MaxValue;
        foreach (var enemy in state.Targets.ToArray())
        {
            if (enemy is null || enemy.IsDeadFlag || !ReferenceEquals(enemy.Zone, zone))
            {
                continue;
            }
            int dm = Utils.Utils.GetDistance(owner.X, owner.Y, enemy.X, enemy.Y);
            if (dm >= limit)
            {
                continue;
            }
            int ds = Utils.Utils.GetDistance(bot.X, bot.Y, enemy.X, enemy.Y);
            if (ds < closestDistance && bot.MeCanAttackOtherPlayer(enemy))
            {
                closestDistance = ds;
                closestPlayer = enemy;
            }
        }
        if (closestPlayer is not null)
        {
            return closestPlayer;
        }
        MobRuntime? closestMob = null;
        closestDistance = int.MaxValue;
        foreach (var mob in zone.GetMobsSnapshot())
        {
            if (mob is null || mob.Status == 0 || mob.IsDead())
            {
                continue;
            }
            int dm = Utils.Utils.GetDistance(owner.X, owner.Y, mob.X, mob.Y);
            if (dm >= limit)
            {
                continue;
            }
            int ds = Utils.Utils.GetDistance(bot.X, bot.Y, mob.X, mob.Y);
            if (ds < closestDistance)
            {
                closestDistance = ds;
                closestMob = mob;
            }
        }
        return closestMob;
    }

    private static void Attack(Player owner, Player bot, object target, int depth = 0)
    {
        if (bot.IsDeadFlag || depth > 2)
        {
            return;
        }
        int tx;
        int ty;
        if (target is Player player)
        {
            tx = player.X;
            ty = player.Y;
        }
        else if (target is MobRuntime mob)
        {
            tx = mob.X;
            ty = mob.Y;
        }
        else
        {
            return;
        }
        bot.IsAttacking = true;
        int d = Utils.Utils.GetDistance(bot.X, bot.Y, tx, ty);
        bool selected = false;
        int s = 0;
        if (d < 60)
        {
            ChangeSkill(bot, 0);
            selected = bot.Select is not null;
        }
        else if (bot.SkillOpened >= 2 && d < 200)
        {
            ChangeSkill(bot, 1);
            selected = bot.Select is not null;
            s = 1;
        }
        if (!selected && bot.DiscipleStatus == 2)
        {
            MoveTo(bot, (short)tx, (short)ty);
            Attack(owner, bot, target, depth + 1);
            bot.IsAttacking = false;
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        if (selected && (now - owner.LastAttack < 900000 || owner.IsBuaDeTu))
        {
            var skill = bot.Select;
            if (skill is not null && !skill.IsCooldown(now))
            {
                if (s == 0)
                {
                    MoveTo(bot, (short)(tx + Utils.Utils.NextInt(-20, 21)), (short)ty);
                }
                var zone = bot.Zone;
                if (zone is not null)
                {
                    if (target is Player victim)
                    {
                        CombatService.AttackPlayer(zone, bot, victim);
                    }
                    else if (target is MobRuntime mobTarget)
                    {
                        CombatService.AttackNpc(zone, bot, mobTarget, false);
                    }
                }
                bot.LastAttack = now;
            }
        }
        bot.IsAttacking = false;
    }

    public static void MoveTo(Player bot, short x, short y)
    {
        var owner = bot.Master;
        if (bot.IsDeadFlag || owner is null || owner.IsDeadFlag || bot.IsBlind || bot.IsFreeze
            || bot.IsSleep || bot.IsCharge)
        {
            return;
        }
        bot.X = x;
        bot.Y = y;
        if (bot.Zone is not null)
        {
            bot.Service.PlayerMove(bot);
        }
    }

    public static void FollowMaster(Player owner, Player bot)
    {
        if (bot.IsRecoveryEnergy)
        {
            bot.StopRecoveryEnergy();
        }
        short x = (short)(owner.X + Utils.Utils.NextInt(-50, 51));
        MoveTo(bot, x, owner.Y);
    }

    /// <summary>Cập nhật đệ tử ngay khi sư phụ di chuyển (khuôn mẫu Player.move).</summary>
    public static void OnOwnerMove(Player owner)
    {
        if (owner?.MyDisciple is not { IsDisciple: true } bot)
        {
            return;
        }
        if (bot.DiscipleStatus != 0 || bot.IsDeadFlag || !ReferenceEquals(bot.Zone, owner.Zone))
        {
            return;
        }
        FollowMaster(owner, bot);
        if (bot.Zone is not null)
        {
            bot.Service.PlayerMove(bot);
        }
    }

    /// <summary>Cộng tiềm năng tự động cho đệ tử (khuôn mẫu Disciple.potentialUp).</summary>
    public static void PotentialUp(Player bot)
    {
        if (bot is null || bot.IsDead() || bot.Info is null)
        {
            return;
        }
        long limitHp;
        long limitMp;
        long limitDamage;
        long limitDefense;
        int limitCritical;
        long power = bot.Info.Power;
        if (power >= 105_000_000_000L)
        {
            limitHp = 600000; limitMp = 600000; limitDamage = 32000; limitDefense = 1000; limitCritical = 10;
        }
        else if (power >= 80_000_000_000L)
        {
            limitHp = 550000; limitMp = 550000; limitDamage = 28000; limitDefense = 1000; limitCritical = 10;
        }
        else if (power >= 40_000_000_000L)
        {
            limitHp = 350000; limitMp = 350000; limitDamage = 20000; limitDefense = 1000; limitCritical = 10;
        }
        else if (power >= 18_000_000_000L)
        {
            limitHp = 220000; limitMp = 220000; limitDamage = 11000; limitDefense = 1000; limitCritical = 10;
        }
        else
        {
            return;
        }
        PlayerInfo info = bot.Info;
        bool changed = false;
        if (info.OriginalDamage < limitDamage)
        {
            long pointNeed = (2L * info.OriginalDamage + PlayerInfo.DamageFrom1000Potential - 1) / 2
                * PlayerInfo.ExpForOneAdd;
            if (info.Potential >= pointNeed)
            {
                info.Potential -= pointNeed;
                info.OriginalDamage += PlayerInfo.DamageFrom1000Potential;
                changed = true;
            }
        }
        if (Utils.Utils.NextInt(2) == 0)
        {
            if (info.OriginalHp < limitHp)
            {
                long pointNeed = (2L * (info.OriginalHp + 1000) + PlayerInfo.HpFrom1000Potential - 20) / 2;
                if (info.Potential >= pointNeed)
                {
                    info.Potential -= pointNeed;
                    info.OriginalHp += PlayerInfo.HpFrom1000Potential;
                    changed = true;
                }
            }
        }
        else
        {
            if (info.OriginalMp < limitMp)
            {
                long pointNeed = (2L * (info.OriginalMp + 1000) + PlayerInfo.MpFrom1000Potential - 20) / 2;
                if (info.Potential >= pointNeed)
                {
                    info.Potential -= pointNeed;
                    info.OriginalMp += PlayerInfo.MpFrom1000Potential;
                    changed = true;
                }
            }
        }
        if (info.OriginalCritical < limitCritical)
        {
            long pointNeed = 50_000_000L;
            for (int i = 0; i < info.OriginalCritical; i++)
            {
                pointNeed *= 5L;
            }
            if (info.Potential >= pointNeed)
            {
                info.Potential -= pointNeed;
                info.OriginalCritical++;
                changed = true;
            }
        }
        if (info.OriginalDefense < limitDefense)
        {
            long pointNeed = 2L * (info.OriginalDefense + 5) / 2 * 100000L;
            if (info.Potential >= pointNeed)
            {
                info.Potential -= pointNeed;
                info.OriginalDefense++;
                changed = true;
            }
        }
        if (changed)
        {
            info.SetInfo(bot.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
            bot.Service.LoadPoint();
        }
    }

    /// <summary>Gửi trạng thái đệ tử từ sư phụ (khuôn mẫu Player.petStatus).</summary>
    public static void PetStatus(Player owner, byte status)
    {
        if (owner is null)
        {
            return;
        }
        Player? bot = owner.MyDisciple as Player ?? EnsureLive(owner);
        if (bot is null)
        {
            return;
        }
        bot.DiscipleStatus = status;
        if (owner.IsNhapThe)
        {
            owner.Service.SendThongBao("Không thể thực hiện");
            return;
        }
        switch (status)
        {
            case 0:
                SendDiscipleChat(owner, bot, "Ok con theo sư phụ");
                break;
            case 1:
                SendDiscipleChat(owner, bot, "Ok con sẽ bảo vệ sư phụ");
                break;
            case 2:
                SendDiscipleChat(owner, bot, "Ok sư phụ để con lo cho");
                break;
            case 3:
                if (bot.Zone is not null)
                {
                    SendDiscipleChat(owner, bot, "Ok con về, bibi sư phụ");
                    if (!bot.IsDeadFlag)
                    {
                        bot.ClearEffect();
                    }
                    if (bot.IsMonkey)
                    {
                        bot.TimeOutIsMonkey();
                    }
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(2000);
                        if (bot.Zone is not null && bot.DiscipleStatus == 3)
                        {
                            LeaveBotZone(bot);
                        }
                    });
                }
                break;
            case 4:
                bot.DiscipleStatus = 3;
                if (owner.Zone?.Map?.IsDauTruong() == true || owner.IsDeadFlag || bot.IsDeadFlag)
                {
                    owner.Service.SendThongBao("Không thể thực hiện");
                    return;
                }
                long now = JavaTime.CurrentTimeMillis();
                if (now - owner.TimeAtSplitFusion >= 600000)
                {
                    owner.TypePorata = 0;
                    Fusion(owner, 4);
                }
                else
                {
                    long timeAgo = 600000 - (now - owner.TimeAtSplitFusion);
                    owner.Service.SendThongBao("Chỉ có thể thực hiện sau " + Utils.Utils.TimeAgo((int)(timeAgo / 1000)));
                }
                break;
            case 5:
                owner.Service.SendThongBao("Không thể thực hiện");
                break;
            default:
                break;
        }
        if (bot.IsDeadFlag)
        {
            SendDiscipleChat(owner, bot, "Sư phụ ơi cho con đậu thần");
        }
        Persist(owner);
    }

    /// <summary>Hợp thể/nhập thế cho đệ tử (khuôn mẫu Player.fusion).</summary>
    public static void Fusion(Player owner, byte type)
    {
        if (type != 5)
        {
            owner.FusionType = type;
        }
        Player? bot = owner.MyDisciple;
        if (type is 4 or 6)
        {
            if (!owner.IsNhapThe)
            {
                if (bot is not null)
                {
                    bot.ClearEffect();
                    if (bot.IsMonkey)
                    {
                        bot.TimeOutIsMonkey();
                    }
                    RemoveFromZone(bot);
                    bot.DiscipleStatus = 3;
                }
                owner.IsNhapThe = true;
                if (type == 4)
                {
                    owner.AddItemTime(ItemTimeNames.HOP_THE, owner.Gender == 1 ? 3901 : 3790, 600);
                }
            }
        }
        else if (type == 1)
        {
            if (owner.IsNhapThe)
            {
                owner.IsNhapThe = false;
                if (bot is not null)
                {
                    bot.DiscipleStatus = 1;
                    var masterZone = owner.Zone;
                    if (masterZone?.Map is not null && !masterZone.Map.IsMapSingle())
                    {
                        FollowMaster(owner, bot);
                        EnterWithOwner(owner, masterZone);
                    }
                }
            }
        }
        owner.LastTimeUsePorata = JavaTime.CurrentTimeMillis();
        owner.UpdateSkin();
        if (bot is not null)
        {
            bot.UpdateSkin();
            bot.Info.SetInfo(bot.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
        }
        owner.Info.SetInfo(owner.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, owner);
        owner.Service.LoadPoint();
        var zone = owner.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(() => Service.BuildPlayerLoadBodyMessage(owner), owner);
            owner.Service.UpdateBody(0, owner);
            if (owner.IsNhapThe)
            {
                owner.Info.Recovery(PlayerInfo.All, 100);
            }
            zone.BroadcastToZone(() =>
            {
                var msg = new Message(Command.FUSION);
                msg.Writer.WriteByte(type);
                msg.Writer.WriteInt(owner.Id);
                msg.Writer.Flush();
                return msg;
            });
        }
        else if (owner.Session is not null)
        {
            owner.Service.UpdateBody(0, owner);
            if (owner.IsNhapThe)
            {
                owner.Info.Recovery(PlayerInfo.All, 100);
            }
            using var msg = new Message(Command.FUSION);
            msg.Writer.WriteByte(type);
            msg.Writer.WriteInt(owner.Id);
            msg.Writer.Flush();
            owner.Service.SendMessage(msg);
        }
    }

    /// <summary>Heal đệ tử bằng đậu thần của sư phụ (khuôn mẫu useItem TYPE_DAUTHAN).</summary>
    public static void HealFromMasterPotion(Player owner, int recovery, Item item)
    {
        if (owner?.MyDisciple is not { IsDisciple: true } bot || bot.IsDeadFlag)
        {
            return;
        }
        bot.Info.Recovery(PlayerInfo.All, recovery);
        int percent = item.Template.Level * 10;
        bot.Info.UpdateStamina(bot.Info.MaxStamina * percent / 100);
        BroadcastPlayerLoadHP(bot, 1);
        SendDiscipleChat(owner, bot, "Cảm ơn sư phụ");
    }

    public static void BroadcastPlayerLoadHP(Player player, byte type)
    {
        var zone = player.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(() =>
            {
                var ms = new Message(Command.PLAYER_LOAD_HP);
                ms.Writer.WriteInt(player.Id);
                ms.Writer.WriteLong(player.Info.Hp);
                ms.Writer.WriteByte(type);
                ms.Writer.WriteLong(player.Info.HpFull);
                ms.Writer.Flush();
                return ms;
            }, player);
            return;
        }
        using var self = new Message(Command.PLAYER_LOAD_HP);
        self.Writer.WriteInt(player.Id);
        self.Writer.WriteLong(player.Info.Hp);
        self.Writer.WriteByte(type);
        self.Writer.WriteLong(player.Info.HpFull);
        self.Writer.Flush();
        player.Service.SendMessage(self);
    }

    public static void BroadcastLoadBody(Player player)
    {
        var zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        zone.BroadcastToZone(() => Service.BuildPlayerLoadBodyMessage(player));
    }

    public static void SendDiscipleChat(Player owner, Player bot, string text)
    {
        if (owner?.Session is null)
        {
            return;
        }
        owner.Service.SendChatById(bot.Id, text);
    }

    public static void LeaveBotZone(Player bot)
    {
        if (bot.Zone is Zone zone)
        {
            zone.RuntimeRemovePlayer(bot);
        }
    }
}
