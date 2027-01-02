// ============================================================================
// Tệp: CombatService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý chiến đấu: công thức sát thương, đánh quái, đánh người chơi,
//            kinh nghiệm, sức mạnh tiềm năng và phần thưởng vàng khi hạ quái.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Achievements;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Rankings;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Combat;

/// <summary>Mã kỹ năng dùng trong tính toán chiến đấu (theo bảng kỹ năng của máy chủ gốc).</summary>
public static class SkillIds
{
    public const int ChieuDamDragon = 0;
    public const int ChieuKamejoko = 1;
    public const int ChieuDamDemon = 2;
    public const int ChieuMasenko = 3;
    public const int ChieuDamGalick = 4;
    public const int ChieuAntomic = 5;
    public const int ThaiDuongHaSan = 6;
    public const int TriThuong = 7;
    public const int TaiTaoNangLuong = 8;
    public const int KaioKen = 9;
    public const int QuaCauKenhKhi = 10;
    public const int Makankosappo = 11;
    public const int DeTrung = 12;
    public const int BienHinh = 13;
    public const int TuPhatNo = 14;
    public const int LienHoan = 17;
    public const int BienSocola = 18;
    public const int KhienNangLuong = 19;
    public const int DichChuyenTucThoi = 20;
    public const int HuytSao = 21;
    public const int ThoiMien = 22;
    public const int Troi = 23;
}

/// <summary>Hằng số hiệu ứng HOLD (tương đương Skill.ADD_EFFECT / REMOVE_EFFECT...).</summary>
public static class SkillHold
{
    public const byte RemoveEffect = 0;
    public const byte AddEffect = 1;
    public const byte RemoveAllEffect = 2;
    public const byte Character = 0;
    public const byte Monster = 1;
}

public static class CombatService
{
    // NodeJS/Java legacy dùng tầm 100 cho nhóm chiêu đánh cơ bản.
    // Không dùng dx/dy của animation làm tầm đánh vì nhiều template để 0.
    private const int BasicAttackRange = 100;
    /// <summary>Loại cộng điểm: 2 là cộng cả sức mạnh và tiềm năng (Info.POWER_AND_POTENTIAL).</summary>
    public const byte PowerAndPotential = 2;
    private const byte PotentialType = 1;
    private const byte PowerType = 0;

    /// <summary>Cộng kinh nghiệm / sức mạnh / tiềm năng (khuôn mẫu Player.addExp).</summary>
    public static void AddExp(Player player, byte type, long exp, bool canX2 = true, bool isAddForMember = true)
    {
        try
        {
            var p = player;
            if (p is null || exp <= 0)
            {
                return;
            }
            PowerLimitMark limit = PowerLimitMark.Get(p.Info.NumberOpenLimitedPower);
            if (p.Info.Power >= limit.Power)
            {
                return;
            }
            if (p.Info.Power + exp >= limit.Power)
            {
                exp = limit.Power - p.Info.Power;
            }
            if (exp <= 0)
            {
                return;
            }
            if (canX2)
            {
                var config = DragonBallServer.Current.Config;
                // Hệ số EXP của máy chủ (tương đương Config.exp của máy chủ gốc)
                exp *= Math.Max(1, config.Game.Exp);
                if (p.HasItemTime(ItemTimeNames.DUOI_KHI))
                {
                    exp *= 2;
                }
                int buaMul = 1;
                bool buaTriTue = p.HasActiveAmulet(213);
                bool buaTriTue3 = p.HasActiveAmulet(671);
                bool buaTriTue4 = p.HasActiveAmulet(672);
                if (buaTriTue4 && buaTriTue3 && buaTriTue) buaMul = 6;
                else if (buaTriTue4 && !buaTriTue3 && buaTriTue) buaMul = 5;
                else if (buaTriTue4 && !buaTriTue3 && !buaTriTue) buaMul = 4;
                else if (buaTriTue3 && buaTriTue) buaMul = 4;
                else if (buaTriTue3 && !buaTriTue) buaMul = 3;
                else if (buaTriTue) buaMul = 2;
                exp *= buaMul;
                // Tỉ lệ EXP trong rates.json (phần trăm, ví dụ 2500 = x25)
                int expRate = config.Rates.ExperienceRate;
                if (expRate > 0)
                {
                    exp = exp * expRate / 100;
                }
            }
            if (exp <= 0)
            {
                return;
            }
            long exp2 = 0;
            if (p.IsDisciple)
            {
                exp2 = exp;
                if (p.HasItemTime(ItemTimeNames.TRAI_TIM_CHUNG_TAY))
                {
                    exp += Utils.Utils.PercentOf(exp, 100);
                }
                Player? master = p.Master;
                if (master is not null)
                {
                    if (master.Info.IsRewardTNSMDragonNamek) exp += Utils.Utils.PercentOf(exp, 10);
                    if (master.IsPhieuX2TNSM) exp += Utils.Utils.PercentOf(exp, 20);
                    if (master.IsTomChienGion) exp *= 2;
                    if (master.IsNuocMiaXoai) exp += Utils.Utils.PercentOf(exp, 30);
                    if (master.IsNuocMiaTac) exp += Utils.Utils.PercentOf(exp, 100);
                    if (master.IsSachDacBiet(0)) exp += Utils.Utils.PercentOf(exp, 100);
                    if (master.IsSachDacBiet(1)) exp += Utils.Utils.PercentOf(exp, 20);
                    if (master.IsXoai) exp += Utils.Utils.PercentOf(exp, 20);
                    if (master.IsTraiSung) exp += Utils.Utils.PercentOf(exp, 30);
                    if (master.HasItemTime(ItemTimeNames.KEO_DEO)) exp += Utils.Utils.PercentOf(exp, 30);
                    if (master.HasItemTime(ItemTimeNames.DA_MA_THUAT_SELECT4)) exp += Utils.Utils.PercentOf(exp, 100);
                    if (master.HasItemTime(ItemTimeNames.DAU_THAN_KY)) exp += Utils.Utils.PercentOf(exp, 100);
                    if (master.HasItemTime(ItemTimeNames.NUOC_GIAI_KHAT_)) exp += Utils.Utils.PercentOf(exp, 20);
                    if (master.HasItemTime(ItemTimeNames.BANH_DEO_THO_NGOC)) exp += Utils.Utils.PercentOf(exp, 30);
                    if (master.HasItemTime(ItemTimeNames.SAO_VANG)) exp += Utils.Utils.PercentOf(exp, 30);
                    if (master.HasItemTime(ItemTimeNames.BANH_DEO_HANG_NGA)) exp += Utils.Utils.PercentOf(exp, 100);
                    if (master.HasItemTime(ItemTimeNames.NU_HOA_SEN)) exp += Utils.Utils.PercentOf(exp, 100);
                    if (master.HasItemTime(ItemTimeNames.TRA_SEN_TRANG_RAM)) exp += Utils.Utils.PercentOf(exp, 50);
                    if (master.HasItemTime(ItemTimeNames.TRAI_TIM_CHUNG_TAY)) exp += Utils.Utils.PercentOf(exp, 50);
                    if (master.IsRewardClan(4)) exp += Utils.Utils.PercentOf(exp, 10);
                    if (master.IsUocThienMenhDeTu) exp *= 2;
                    if (master.IsQuaHongDao) exp *= 2;
                    if (master.IsBangThach) exp += Utils.Utils.PercentOf(exp, 30);
                    if (master.IsKimThach) exp *= 2;
                    if (p.TypeDisciple == 2)
                    {
                        bool mabu2 = master.IsBuaMabu2;
                        bool mabu3 = master.IsBuaMabu3;
                        bool mabu4 = master.IsBuaMabu4;
                        int mabuMul = 1;
                        if (mabu4 && mabu3 && mabu2) mabuMul = 7;
                        else if (mabu4 && mabu3) mabuMul = 6;
                        else if (mabu4 && mabu2) mabuMul = 5;
                        else if (mabu4) mabuMul = 4;
                        else if (mabu3 && mabu2) mabuMul = 4;
                        else if (mabu3) mabuMul = 3;
                        else if (mabu2) mabuMul = 2;
                        exp *= mabuMul;
                    }
                }
            }
            else
            {
                if (p.HasItemTime(ItemTimeNames.DA_MA_THUAT_SELECT4)) exp += Utils.Utils.PercentOf(exp, 100);
                if (p.HasItemTime(ItemTimeNames.KEM_TRAI_CAY)) exp += Utils.Utils.PercentOf(exp, 100);
                if (p.HasItemTime(ItemTimeNames.NUOC_MA_THUAT)) exp += Utils.Utils.PercentOf(exp, 100);
                if (p.HasItemTime(ItemTimeNames.NUOC_GIAI_KHAT)) exp += Utils.Utils.PercentOf(exp, 20);
                if (p.HasItemTime(ItemTimeNames.BANH_SU_KEM)) exp += Utils.Utils.PercentOf(exp, 30);
                if (p.HasItemTime(ItemTimeNames.BANH_KEM_CHOCOLATE)) exp += Utils.Utils.PercentOf(exp, 20);
                if (p.HasItemTime(ItemTimeNames.PHIEU_X2_TNSM)) exp += Utils.Utils.PercentOf(exp, 100);
                if (p.IsRewardClan(4)) exp += Utils.Utils.PercentOf(exp, 10);
                if (p.Info.IsRewardTNSMDragonNamek) exp += Utils.Utils.PercentOf(exp, 10);
                if (p.IsSachDacBiet(0)) exp += Utils.Utils.PercentOf(exp, 100);
                if (p.IsSachDacBiet(1)) exp += Utils.Utils.PercentOf(exp, 20);
                if (p.HasItemTime(ItemTimeNames.TOM_CHIEN_GION)) exp *= 2;
                if (p.HasItemTime(ItemTimeNames.HUYET_THACH)) exp += Utils.Utils.PercentOf(exp, 30);
                if (p.HasItemTime(ItemTimeNames.KIM_THACH)) exp *= 2;
                if (p.HasItemTime(ItemTimeNames.NUOC_MIA_XOAI)) exp += Utils.Utils.PercentOf(exp, 30);
                if (p.HasItemTime(ItemTimeNames.NUOC_MIA_TAC)) exp += Utils.Utils.PercentOf(exp, 100);
                if (p.HasItemTime(ItemTimeNames.DUI_GA_THOM_NGON)) exp += Utils.Utils.PercentOf(exp, 20);
                if (p.HasItemTime(ItemTimeNames.MAM_TRAI_CAY)) exp += Utils.Utils.PercentOf(exp, 20);
                if (p.IsUocThienMenhSuPhu) exp *= 2;
                if (p.IsUocLocPhat1) exp *= 2;
                if (p.BaiSuId != -1)
                {
                    Player? baiSu = SessionManager.FindChar(p.BaiSuId);
                    if (baiSu is not null && ReferenceEquals(baiSu.Zone, p.Zone)
                        && p.Info.Power < 100_000_000_000L
                        && baiSu.Info.Power < 100_000_000_000L)
                    {
                        exp *= 2;
                    }
                }
            }
            exp /= 5;
            exp = CallExp(p, exp);
            if (exp <= 0)
            {
                return;
            }
            if (p.Zone?.Map is { } map && (map.IsMapDeTu() || map.IsMapPorata2()))
            {
                return;
            }
            if (p.IsDisciple)
            {
                if (p.Master is { } master)
                {
                    AddExp(master, type, exp2 / 2, false, isAddForMember);
                }
            }
            else if (isAddForMember && p.ClanRef is not null && p.Zone is not null)
            {
                List<Player> members = new();
                foreach (Player other in p.Zone.GetPlayersSnapshot())
                {
                    if (!ReferenceEquals(other, p) && ReferenceEquals(other.ClanRef, p.ClanRef))
                    {
                        members.Add(other);
                    }
                }
                if (members.Count > 0)
                {
                    p.ClanRef.PowerPoint += exp * 50 / 100;
                    foreach (Player member in members)
                    {
                        int levelDiff = Math.Abs(p.Info.Level - member.Info.Level);
                        double sharePercent = levelDiff == 0 ? 50.0 : 50.0 / Math.Pow(2, levelDiff);
                        long sharedExp = (long)(exp * sharePercent / 100);
                        if (sharedExp > 0)
                        {
                            AddRawPotential(member, sharedExp);
                        }
                    }
                }
            }
            PowerLimitMark mark = PowerLimitMark.Get(p.Info.NumberOpenLimitedPower);
            if (p.Info.Power >= mark.Power)
            {
                return;
            }
            if (p.Info.Power + exp >= mark.Power)
            {
                exp = mark.Power - p.Info.Power;
            }
            if (exp <= 0)
            {
                return;
            }
            long prePower = p.Info.Power;
            if (type == PowerAndPotential)
            {
                p.Info.Power += exp;
                p.Info.Potential += exp;
            }
            else if (type == PotentialType)
            {
                p.Info.Potential += exp;
            }
            else
            {
                p.Info.Power += exp;
            }
            p.Service.AddExp(type, exp);
            if (ServerData.Current is not null)
            {
                p.Info.ApplyCharLevelPercent(ServerData.Current.Powers);
            }
            TopService.UpdatePower(p);
            BoMongService.CheckDatSm(p, type);
            if (p.TaskMain is not null)
            {
                if (p.TaskMain.Id == 7 && p.TaskMain.Index == 0 && p.Info.Power >= 16000) p.TaskNext();
                if (p.TaskMain.Id == 8 && p.TaskMain.Index == 0 && p.Info.Power >= 40000) p.TaskNext();
                if (p.TaskMain.Id == 14 && p.TaskMain.Index == 0 && p.Info.Power >= 200000) p.TaskNext();
                if (p.TaskMain.Id == 15 && p.TaskMain.Index == 0 && p.Info.Power >= 500000) p.TaskNext();
                if (p.TaskMain.Id == 20 && p.TaskMain.Index == 0 && p.Info.Power >= 600000000) p.TaskNext();
                if (p.TaskMain.Id == 21 && p.TaskMain.Index == 0 && p.Info.Power >= 2000000000) p.TaskNext();
            }
            _ = prePower;
        }
        catch (Exception ex)
        {
            Log.Error("CombatService.AddExp", ex);
        }
    }

    private static void AddRawPotential(Player member, long exp)
    {
        PowerLimitMark limit = PowerLimitMark.Get(member.Info.NumberOpenLimitedPower);
        if (member.Info.Power >= limit.Power)
        {
            return;
        }
        if (member.Info.Power + exp >= limit.Power)
        {
            exp = limit.Power - member.Info.Power;
        }
        if (exp <= 0)
        {
            return;
        }
        member.Info.Potential += exp;
        member.Service.AddExp(PotentialType, exp);
    }

    /// <summary>Hệ số kinh nghiệm theo mốc sức mạnh (Zone.callEXP).</summary>
    public static long CallExp(Player player, long oldExp)
    {
        double num;
        long power = player.Info.Power;
        if (power < 10_000_000_000L) num = 25;
        else if (power < 20_000_000_000L) num = 2;
        else if (power < 30_000_000_000L) num = 1;
        else if (power < 40_000_000_000L) num = 0.5;
        else if (power < 70_000_000_000L) num = 0.25;
        else if (power < 80_000_000_000L) num = 0.015625;
        else if (power < 100_000_000_000L) num = 0.007625;
        else if (power < 105_000_000_000L) num = 0.003525;
        else if (power < 110_000_000_000L) num = 0.00125;
        else if (power < 115_000_000_000L) num = 0.000590625;
        else num = 0.00000190625;
        const int bonusExp = 3;
        return (long)(oldExp * num * bonusExp);
    }

    /// <summary>Tổng HP của toàn bộ người chơi còn sống trong khu vực (dùng cho Quả Cầu Kênh Khí).</summary>
    public static long GetTotalHP(Zone zone)
    {
        long total = 0;
        foreach (var p in zone.GetPlayersSnapshot())
        {
            if (!p.IsDeadFlag)
            {
                total += p.Info.Hp;
            }
        }
        return total;
    }

    /// <summary>Mã vật phẩm vàng theo số lượng (Utils.getItemGoldByQuantity).</summary>
    public static int GetItemGoldByQuantity(long quantity)
    {
        if (quantity < 200) return ItemNames.VANG;
        if (quantity < 1000) return ItemNames.VANG_188;
        if (quantity < 10000) return ItemNames.VANG_189;
        return ItemNames.VANG_190;
    }

    /// <summary>Người chơi tấn công quái (khuôn mẫu Zone.attackNpc).</summary>
    public static void AttackNpc(Zone zone, Player player, MobRuntime target, bool isMobMe)
    {
        try
        {
            var p = player;
            if (p is null || target is null || zone is null)
            {
                return;
            }
            if (p.IsDeadFlag || target.IsDead())
            {
                return;
            }
            var skill = p.Select;
            if (skill is null || skill.Point <= 0 || skill.Id < 0)
            {
                return;
            }
            if (p.IsBuaBatTu && p.Info.Hp == 1)
            {
                p.Service.SendThongBao("Bạn đang được bảo vệ bởi bùa bất tử, không thể đánh");
                return;
            }
            if (zone.Map?.IsMapPet() == true && !p.IsMiniDisciple && !p.IsBot)
            {
                int petSkillId = skill.Template.Id;
                if (petSkillId != SkillIds.Troi && petSkillId != SkillIds.TriThuong)
                {
                    return;
                }
            }
            long manaUse = skill.ManaUse;
            if (skill.Template.ManaUseType == 1)
            {
                manaUse = Utils.Utils.PercentOf(p.Info.MpFull, manaUse);
            }
            if (p.IsSkillSpecial || p.IsBoss)
            {
                manaUse = 0;
            }
            if (p.Info.Mp < manaUse)
            {
                p.Service.SendThongBao("Không đủ KI đế sử dụng");
                return;
            }
            if (skill.Template.Type == 3)
            {
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            int distance1 = Utils.Utils.GetDistance(p.X, p.Y, target.X, target.Y);
            int distance2 = BasicAttackRange;
            if (!skill.IsCooldown(now) || p.IsSkillSpecial)
            {
                int percentDame = skill.Damage;
                // NROServerNodejs chỉ hụt khi đòn đánh vượt tầm; không gieo
                // thêm 10% miss cho một đòn đánh hợp lệ.
                bool isMiss = false;
                bool isCrit = Utils.Utils.NextInt(100) < p.Info.CriticalFull;
                if (p.IsCritFirstHit)
                {
                    isCrit = true;
                    p.IsCritFirstHit = false;
                }
                int skillTemplateId = skill.Template.Id;
                var noitai = p.GetSpecialSkill();
                switch (skillTemplateId)
                {
                    case SkillIds.QuaCauKenhKhi:
                        isMiss = false;
                        break;
                    case SkillIds.ThoiMien:
                        p.Info.Mp -= manaUse;
                        p.Service.SetSkillPaint1(target, p, (byte)skill.Id);
                        target.AddItemTime(ItemTimeNames.THOI_MIEN, 3782, percentDame);
                        target.IsSleep = true;
                        zone.BroadcastSetEffect(target.MobId, SkillHold.AddEffect, SkillHold.Monster, 41);
                        if (noitai is not null && noitai.Id == 17)
                        {
                            p.PercentDamageBonus = noitai.Param;
                        }
                        return;
                    case SkillIds.DichChuyenTucThoi:
                        p.X = target.X;
                        p.Y = target.Y;
                        zone.BroadcastSetEffect(target.MobId, SkillHold.AddEffect, SkillHold.Monster, 40);
                        target.AddItemTime(ItemTimeNames.DICH_CHUYEN_TUC_THOI, 3783, 3);
                        target.IsBlind = true;
                        percentDame = 200 + (skill.Point * 10);
                        p.IsCritFirstHit = true;
                        if (noitai is not null && noitai.Id == 16)
                        {
                            p.PercentDamageBonus = noitai.Param;
                        }
                        break;
                    case SkillIds.BienSocola:
                        if (!isMobMe)
                        {
                            target.SetBody(4132);
                            target.DameDown = skill.Damage;
                            target.AddItemTime(ItemTimeNames.SOCOLA, 4127, 30);
                            zone.BroadcastChangeBodyMob(target, 1);
                            p.Info.Mp -= manaUse;
                            p.Service.SetSkillPaint1(target, p, (byte)skill.Id);
                            p.IsCritFirstHit = true;
                            if (noitai is not null && noitai.Id == 27)
                            {
                                p.PercentDamageBonus = noitai.Param;
                            }
                        }
                        return;
                    default:
                        break;
                }

                long damageFull = p.Info.DamageFull;
                long dame = damageFull + Utils.Utils.PercentOf(damageFull, percentDame - 100);
                dame = Utils.Utils.NextLong(dame - (dame / 10), dame);
                dame += Utils.Utils.PercentOf(dame, p.Info.GetOption(19));
                if (p.IsBuaManhMe)
                {
                    dame *= 2;
                }
                if ((skillTemplateId == SkillIds.ChieuDamGalick && p.Info.IsSetKakarot)
                    || (skillTemplateId == SkillIds.ChieuKamejoko && p.Info.IsSetSongoku))
                {
                    dame *= 3;
                }
                if (p.Master?.IsBuaDeTu == true && p.TypeDisciple != 2)
                {
                    dame *= 2;
                }
                if (noitai is not null)
                {
                    bool bonusSkill = (noitai.Id == 1 && skillTemplateId == SkillIds.ChieuDamGalick)
                        || (noitai.Id == 2 && skillTemplateId == SkillIds.ChieuAntomic)
                        || (noitai.Id == 3 && p.IsMonkey)
                        || (noitai.Id == 11 && skillTemplateId == SkillIds.ChieuDamDragon)
                        || (noitai.Id == 12 && skillTemplateId == SkillIds.ChieuKamejoko)
                        || (noitai.Id == 21 && skillTemplateId == SkillIds.ChieuDamDemon)
                        || (noitai.Id == 22 && skillTemplateId == SkillIds.ChieuMasenko)
                        || (noitai.Id == 26 && skillTemplateId == SkillIds.LienHoan);
                    if (bonusSkill)
                    {
                        dame += Utils.Utils.PercentOf(dame, noitai.Param);
                    }
                    if (noitai.Id == 31)
                    {
                        long pHp = p.Info.HpFull > 0 ? p.Info.Hp * 100 / p.Info.HpFull : 0;
                        if (pHp < noitai.Param)
                        {
                            isCrit = true;
                        }
                    }
                }
                if (p.IsSkillSpecial)
                {
                    isCrit = false;
                }
                if (isCrit)
                {
                    dame *= 2;
                    dame += Utils.Utils.PercentOf(dame, p.Info.GetOption(5));
                }
                bool isBasicAttack = skillTemplateId is SkillIds.ChieuDamDragon or SkillIds.ChieuKamejoko
                    or SkillIds.ChieuDamDemon or SkillIds.ChieuMasenko or SkillIds.ChieuDamGalick
                    or SkillIds.ChieuAntomic or SkillIds.LienHoan or SkillIds.KaioKen;
                if (isBasicAttack && p.PercentDamageBonus > 0)
                {
                    dame += Utils.Utils.PercentOf(dame, p.PercentDamageBonus);
                    p.PercentDamageBonus = 0;
                }
                if (skillTemplateId == SkillIds.Makankosappo)
                {
                    dame = Utils.Utils.PercentOf(p.Info.Mp, percentDame);
                    dame += dame * p.Info.OptionLaze / 100;
                    isCrit = false;
                    isMiss = false;
                    p.Info.Mp = 1;
                }
                else if (skillTemplateId == SkillIds.QuaCauKenhKhi)
                {
                    long totalHp = GetTotalHP(zone);
                    dame = (totalHp / 10) + (p.Info.DamageFull * 10);
                    if (p.Info.IsSetKirin)
                    {
                        dame *= 2;
                    }
                }
                else if (skillTemplateId == SkillIds.LienHoan && p.Info.IsSetOcTieu)
                {
                    dame += Utils.Utils.PercentOf(dame, 100);
                }
                if (!p.IsSkillSpecial)
                {
                    bool isTrainingDummy = target.TemplateId == MobNames.MOC_NHAN;
                    if (isTrainingDummy)
                    {
                        // Mộc nhân là mục tiêu hướng dẫn: luôn nhận sát thương cố định.
                        // Không để kiểm tra tầm đánh phía dưới ghi đè thành dame = 0,
                        // vì vị trí animation của client có thể lệch khỏi tọa độ nhân vật.
                        isMiss = false;
                        dame = 10;
                    }
                    else if (isMiss)
                    {
                        dame = -1;
                    }
                    if (!isTrainingDummy && distance1 > distance2 + 50)
                    {
                        dame = 0;
                    }
                }
                if (dame == 0)
                {
                    isCrit = false;
                }
                if (dame >= target.Hp)
                {
                    if (target.Hp == target.MaxHp && !p.IsSkillSpecial)
                    {
                        dame = target.Hp - 1;
                    }
                    else
                    {
                        dame = target.Hp;
                    }
                }
                if (target.TemplateId == 70)
                {
                    dame = p.MapPhuHo == 126 ? Math.Max(2, target.Hp / 50) : Math.Max(1, target.Hp / 100);
                }
                if (UseSkill(p, target))
                {
                    if (!p.IsSkillSpecial)
                    {
                        skill.LastTimeUseThisSkill = now;
                    }
                    p.Info.Mp -= manaUse;
                    if (!p.IsBuaDeoDai && !p.IsBoss)
                    {
                        p.Info.UpdateStamina(-1);
                    }
                    else
                    {
                        p.Service.SetStamina();
                    }
                    lock (zone.SyncRoot)
                    {
                        if (p.IsDeadFlag || target.IsDead())
                        {
                            return;
                        }
                        p.Service.SetSkillPaint1(target, p, (byte)skill.Id);
                        if (skillTemplateId == SkillIds.DichChuyenTucThoi)
                        {
                            zone.BroadcastSetPosition(p, 1);
                        }
                        if (dame > 0)
                        {
                            if (!p.IsSkillSpecial && !p.IsBuaOaiHung && !p.IsAutoPlay && target.LevelBoss != 0)
                            {
                                long hp10Percent = target.MaxHp / 10;
                                if (dame > hp10Percent)
                                {
                                    dame = hp10Percent;
                                }
                            }
                            target.Hp -= dame;
                            if (skillTemplateId == SkillIds.QuaCauKenhKhi)
                            {
                                // Sát thương lan tới quái khác trong bán kính kỹ năng
                                foreach (var other in zone.GetMobsSnapshot())
                                {
                                    if (other.IsDead() || ReferenceEquals(other, target))
                                    {
                                        continue;
                                    }
                                    int distance = Utils.Utils.GetDistance(other.X, other.Y, target.X, target.Y);
                                    if (distance < distance2)
                                    {
                                        other.Hp -= dame;
                                        zone.BroadcastAttackNpc(other, dame, isCrit, unchecked((byte)-1));
                                        if (other.Hp <= 0)
                                        {
                                            other.StartDie(dame, isCrit, p);
                                        }
                                    }
                                }
                            }
                            p.Info.Recovery(PlayerInfo.HpType, Utils.Utils.PercentOf(dame, p.Info.GetOption(95) + p.Info.GetOption(104)));
                            p.Info.Recovery(PlayerInfo.MpType, Utils.Utils.PercentOf(dame, p.Info.GetOption(96)));
                        }
                        if (!isMobMe)
                        {
                            long exp = dame / 10;
                            if (exp <= 0)
                            {
                                exp = 1;
                            }
                            var map = zone.Map;
                            if (map is not null)
                            {
                                if (map.IsCold())
                                {
                                    exp += Utils.Utils.PercentOf(exp, 50);
                                }
                                else if (map.IsNappa())
                                {
                                    exp -= Utils.Utils.PercentOf(exp, 20);
                                }
                                else if (map.IsBarrack() || map.MapId == 181 || map.MapId == 183 || map.MapId == 184)
                                {
                                    exp = 0;
                                }
                                else if (exp > 10_000_000)
                                {
                                    exp = Utils.Utils.NextInt(9_000_000, 10_000_000);
                                }
                            }
                            if (noitai is not null && noitai.Id == 30)
                            {
                                exp += exp * noitai.Param / 100;
                            }
                            long percent = 0;
                            if (p.Flag > 0)
                            {
                                percent += 5;
                                if (p.Flag == 8)
                                {
                                    percent += 5;
                                }
                            }
                            percent += p.Info.GetOption(101) + p.Info.GetOption(155) + p.Info.GetOption(88) + p.Info.GetOption(83);
                            int satelliteBonus = p.CheckEffectOfSatellite(343);
                            percent += satelliteBonus * 20;
                            exp += exp * percent / 100;
                            if (exp <= 0)
                            {
                                exp = 1;
                            }
                            AddExp(p, PowerAndPotential, exp, true, true);
                        }
                        if (target.Hp <= 0)
                        {
                            if (!isMobMe)
                            {
                                target.StartDie(dame, isCrit, p);
                            }
                        }
                        else
                        {
                            if (target.TemplateId != MobNames.MOC_NHAN)
                            {
                                target.AddChar(p);
                            }
                            if (!isMobMe)
                            {
                                zone.BroadcastAttackNpc(target, dame, isCrit, unchecked((byte)-1));
                            }
                            else
                            {
                                p.Service.MobMeUpdate(p, target, dame, (byte)skill.Id, 5);
                            }
                        }
                    }
                }
                p.IsSkillSpecial = false;
                var mobMe = p.MobMe;
                if (mobMe is not null)
                {
                    mobMe.Attack(p, target);
                }
            }
            if (target.Status == 4 && target.LevelBoss != 0 && target.MeCantAttack())
            {
                target.Attack(p);
            }
        }
        catch (Exception ex)
        {
            Log.Error("CombatService.AttackNpc", ex);
        }
    }

    /// <summary>Người chơi tấn công người chơi khác (khuôn mẫu Zone.attackPlayer).</summary>
    public static void AttackPlayer(Zone zone, Player player, Player target)
    {
        try
        {
            var p = player;
            if (p is null || target is null || zone is null || ReferenceEquals(p, target))
            {
                return;
            }
            if (p.IsDeadFlag)
            {
                return;
            }
            var selected = p.Select;
            if (selected is null || selected.Point <= 0 || selected.Id < 0)
            {
                return;
            }
            if (target.IsDeadFlag && selected.Template.Id != SkillIds.TriThuong)
            {
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            if (now - target.LastWakeUp <= 2000)
            {
                return;
            }
            var targets = new List<Player> { target };
            var skill = selected;
            if (zone.Map?.IsMapPet() == true && !p.IsMiniDisciple && !p.IsBot)
            {
                int petSkillId = selected.Template.Id;
                if (petSkillId != SkillIds.Troi && petSkillId != SkillIds.TriThuong)
                {
                    return;
                }
            }
            bool flagSkill = now - skill.LastTimeUseThisSkill > skill.CoolDown;
            long manaUse = skill.ManaUse;
            if (skill.Template.ManaUseType == 1)
            {
                manaUse = Utils.Utils.PercentOf(p.Info.MpFull, manaUse);
            }
            if (p.IsSkillSpecial || p.IsBoss)
            {
                manaUse = 0;
            }
            if (p.Info.Mp < manaUse)
            {
                p.Service.SendThongBao("Không đủ KI đế sử dụng");
                return;
            }
            if (skill.Template.Type == 3)
            {
                return;
            }
            int distance1 = Utils.Utils.GetDistance(p.X, p.Y, target.X, target.Y);
            int distance2 = BasicAttackRange;
            if (!skill.IsCooldown(now) || p.IsSkillSpecial)
            {
                int percentDame = skill.Damage;
                bool isMiss = Utils.Utils.NextInt(100) < target.Info.PercentMiss;
                bool isCrit = Utils.Utils.NextInt(100) < p.Info.CriticalFull;
                if (p.IsCritFirstHit)
                {
                    isCrit = true;
                    p.IsCritFirstHit = false;
                }
                if (target.Hold is not null && target.IsHeld && ReferenceEquals(target.Hold.Detainee, target))
                {
                    isCrit = true;
                }
                int skillTemplateId = skill.Template.Id;
                var noitai = p.GetSpecialSkill();
                switch (skillTemplateId)
                {
                    case SkillIds.QuaCauKenhKhi:
                        isMiss = false;
                        break;
                    case SkillIds.ThoiMien:
                        if (flagSkill)
                        {
                            skill.LastTimeUseThisSkill = now;
                            p.Info.Mp -= manaUse;
                            p.Service.SetSkillPaint2(p, targets, (byte)skill.Id);
                            target.AddItemTime(ItemTimeNames.THOI_MIEN, 3782, percentDame);
                            target.IsSleep = true;
                            zone.BroadcastSetEffect(target.Id, SkillHold.AddEffect, SkillHold.Character, 41);
                            if (noitai is not null && noitai.Id == 17)
                            {
                                p.PercentDamageBonus = noitai.Param;
                            }
                        }
                        return;
                    case SkillIds.DichChuyenTucThoi:
                        if (flagSkill)
                        {
                            skill.LastTimeUseThisSkill = now;
                            p.X = target.X;
                            p.Y = target.Y;
                            zone.BroadcastSetEffect(target.Id, SkillHold.AddEffect, SkillHold.Character, 40);
                            target.AddItemTime(ItemTimeNames.DICH_CHUYEN_TUC_THOI, 3779, 3);
                            target.IsBlind = true;
                            percentDame = 200 + (skill.Point * 10);
                            p.IsCritFirstHit = true;
                            if (noitai is not null && noitai.Id == 16)
                            {
                                p.PercentDamageBonus = noitai.Param;
                            }
                        }
                        break;
                    case SkillIds.BienSocola:
                        target.TransformIntoChocolate(skill.Damage, 30);
                        p.Info.Mp -= manaUse;
                        p.Service.SetSkillPaint2(p, targets, (byte)skill.Id);
                        p.IsCritFirstHit = true;
                        if (noitai is not null && noitai.Id == 27)
                        {
                            p.PercentDamageBonus = noitai.Param;
                        }
                        return;
                    default:
                        break;
                }

                long damageFull = p.Info.DamageFull;
                long dame = damageFull + Utils.Utils.PercentOf(damageFull, percentDame - 100);
                dame = Utils.Utils.NextLong(dame - (dame / 10), dame);
                dame += Utils.Utils.PercentOf(dame, p.Info.GetOption(19));
                if (p.IsBuaManhMe)
                {
                    dame *= 2;
                }
                if (skillTemplateId == SkillIds.ChieuKamejoko)
                {
                    dame += dame * p.Info.OptionKame / 100;
                }
                if (skillTemplateId == SkillIds.ChieuKamejoko && p.Info.IsSetSongoku)
                {
                    dame += Utils.Utils.PercentOf(dame, 100);
                }
                if (skillTemplateId == SkillIds.ChieuDamGalick && p.Info.IsSetKakarot)
                {
                    dame += Utils.Utils.PercentOf(dame, 150);
                }
                if (p.IsDisciple && p.Master?.IsBuaDeTu == true && p.TypeDisciple != 2)
                {
                    dame *= 2;
                }
                bool skillXChuong = skillTemplateId is SkillIds.ChieuKamejoko or SkillIds.ChieuMasenko or SkillIds.ChieuAntomic;
                if (skillXChuong && p.Info.GetOption(159) > 0 && now - p.LastXChuong >= 60000 && target.IsHuman)
                {
                    dame *= p.Info.GetOption(159);
                    p.LastXChuong = now;
                }
                int pPhanDonCanChien = 0;
                if (skillTemplateId is SkillIds.ChieuDamDragon or SkillIds.ChieuDamDemon or SkillIds.ChieuDamGalick
                    or SkillIds.KaioKen or SkillIds.LienHoan)
                {
                    pPhanDonCanChien = p.Info.GetOption(15);
                }
                if (zone.Map is not null && zone.Map.IsBaseBabidi() && !target.IsBoss && !p.IsBoss)
                {
                    dame = target.Info.HpFull / 10;
                }
                if (dame <= 0)
                {
                    dame = 1;
                }
                if (target.Info.GetOption(3) > 0 && skillXChuong)
                {
                    target.Info.Recovery(PlayerInfo.MpType, Utils.Utils.PercentOf(dame, target.Info.GetOption(3)));
                    isMiss = true;
                }
                if (target.IsGiapXen)
                {
                    dame /= 2;
                }
                if (target.Info.GetOption(157) > 0)
                {
                    long percentMp = target.Info.MpFull > 0 ? target.Info.Mp * 100 / target.Info.MpFull : 0;
                    if (percentMp < 20)
                    {
                        dame -= Utils.Utils.PercentOf(dame, target.Info.GetOption(157));
                    }
                }
                if (noitai is not null)
                {
                    bool bonusSkill = (noitai.Id == 1 && skillTemplateId == SkillIds.ChieuDamGalick)
                        || (noitai.Id == 2 && skillTemplateId == SkillIds.ChieuAntomic)
                        || (noitai.Id == 3 && p.IsMonkey)
                        || (noitai.Id == 11 && skillTemplateId == SkillIds.ChieuDamDragon)
                        || (noitai.Id == 12 && skillTemplateId == SkillIds.ChieuKamejoko)
                        || (noitai.Id == 21 && skillTemplateId == SkillIds.ChieuDamDemon)
                        || (noitai.Id == 22 && skillTemplateId == SkillIds.ChieuMasenko)
                        || (noitai.Id == 26 && skillTemplateId == SkillIds.LienHoan);
                    if (bonusSkill)
                    {
                        dame += Utils.Utils.PercentOf(dame, noitai.Param);
                    }
                    if (noitai.Id == 31)
                    {
                        long pHp = p.Info.HpFull > 0 ? p.Info.Hp * 100 / p.Info.HpFull : 0;
                        if (pHp < noitai.Param)
                        {
                            isCrit = true;
                        }
                    }
                }
                bool isBasicAttack = skillTemplateId is SkillIds.ChieuDamDragon or SkillIds.ChieuKamejoko
                    or SkillIds.ChieuDamDemon or SkillIds.ChieuMasenko or SkillIds.ChieuDamGalick
                    or SkillIds.ChieuAntomic or SkillIds.LienHoan or SkillIds.KaioKen;
                if (isBasicAttack && p.PercentDamageBonus > 0)
                {
                    dame += Utils.Utils.PercentOf(dame, p.PercentDamageBonus);
                    p.PercentDamageBonus = 0;
                }
                bool flag = false;
                if (skillTemplateId == SkillIds.Makankosappo)
                {
                    dame = Utils.Utils.PercentOf(p.Info.Mp, percentDame);
                    if (p.Info.OptionLaze > 0)
                    {
                        dame += Utils.Utils.PercentOf(dame, p.Info.OptionLaze);
                    }
                    isCrit = false;
                    isMiss = false;
                    p.Info.Mp = 1;
                    flag = true;
                }
                else if (skillTemplateId == SkillIds.QuaCauKenhKhi)
                {
                    long totalHp = GetTotalHP(zone);
                    dame = (totalHp / 10) + (p.Info.DamageFull * 10);
                    if (target.IsBoss)
                    {
                        dame /= 2;
                    }
                    if (p.Info.IsSetKirin)
                    {
                        dame += Utils.Utils.PercentOf(dame, 100);
                    }
                    flag = true;
                }
                else if (skillTemplateId == SkillIds.LienHoan && p.Info.IsSetOcTieu)
                {
                    dame += Utils.Utils.PercentOf(dame, 100);
                }
                if (p.Info.GetOption(111) > Utils.Utils.NextInt(100))
                {
                    if (!target.HasItemTime(ItemTimeNames.KHANG_XINBATO))
                    {
                        isMiss = true;
                    }
                }
                if (p.IsSkillSpecial)
                {
                    isCrit = false;
                }
                if (isCrit && Utils.Utils.NextInt(100) < target.Info.GetOption(191))
                {
                    isCrit = false;
                }
                if (isCrit)
                {
                    dame *= 2;
                    dame += Utils.Utils.PercentOf(dame, p.Info.GetOption(5));
                }
                if (target.LimitDame != -1)
                {
                    if (p.MapPhuHo == 114)
                    {
                        if (target.IsBoss && dame > target.LimitDame * 2)
                        {
                            dame = target.LimitDame * 2;
                        }
                    }
                    else
                    {
                        if (dame > target.LimitDame)
                        {
                            dame = target.LimitDame;
                        }
                        else if (flag && dame > target.LimitDame * 10)
                        {
                            dame = target.LimitDame * 10;
                        }
                    }
                }
                if (p.IsBoss && p.PercentDame != -1)
                {
                    dame = Utils.Utils.PercentOf(target.Info.HpFull, p.PercentDame);
                }
                dame -= Utils.Utils.PercentOf(dame, target.Info.GetOption(94));
                if (dame > 0)
                {
                    dame = target.Injure(p, null, dame);
                    long reactDame = Utils.Utils.PercentOf(dame, target.Info.GetOption(97) + pPhanDonCanChien);
                    reactDame = p.Injure(target, null, reactDame);
                    if (!p.CanReactDame)
                    {
                        reactDame = -1;
                    }
                    if (reactDame >= p.Info.Hp)
                    {
                        reactDame = p.Info.Hp - 1;
                    }
                    if (reactDame > 0)
                    {
                        lock (zone.SyncRoot)
                        {
                            if (!p.IsDeadFlag)
                            {
                                if (p.Info.Hp > 1)
                                {
                                    p.Info.Hp -= reactDame;
                                    zone.BroadcastAttackPlayer(p, reactDame, false, 36);
                                }
                                else if (p.Info.Hp == 1)
                                {
                                    zone.BroadcastAttackPlayer(p, 0, false, 36);
                                }
                            }
                        }
                    }
                }
                if (!isMiss && target.IsProtected)
                {
                    if (dame > target.Info.HpFull)
                    {
                        target.SetTimeForItemTime(ItemTimeNames.KHIEN_NANG_LUONG, 0);
                        target.Service.SendThongBao("Khiên năng lượng đã vỡ");
                    }
                    dame = 1;
                    if (target.Info.Hp <= dame)
                    {
                        isMiss = true;
                    }
                }
                if (isMiss)
                {
                    dame = 0;
                }
                if (dame == 0)
                {
                    isCrit = false;
                }
                if (distance1 > distance2 + 50)
                {
                    dame = 0;
                }
                if (dame < 0)
                {
                    dame = 0;
                }
                if (!isMiss && target.IsProtected)
                {
                    if (dame > target.Info.HpFull)
                    {
                        target.SetTimeForItemTime(ItemTimeNames.KHIEN_NANG_LUONG, 0);
                        target.Service.SendThongBao("Khiên năng lượng đã vỡ");
                    }
                    dame = 1;
                    if (target.Info.Hp <= dame)
                    {
                        isMiss = true;
                    }
                }
                if (UseSkill(p, target))
                {
                    if (!p.IsSkillSpecial)
                    {
                        skill.LastTimeUseThisSkill = now;
                    }
                    p.Info.Mp -= manaUse;
                    if (!p.IsBoss)
                    {
                        p.Info.UpdateStamina(-1);
                    }
                    if (p.IsDeadFlag || target.IsDeadFlag)
                    {
                        return;
                    }
                    p.Service.SetSkillPaint2(p, targets, (byte)skill.Id);
                    if (target.MyDisciple is { IsDisciple: true } targetDisciple
                        && ReferenceEquals(targetDisciple.Zone, zone))
                    {
                        DiscipleBotService.AddTarget(target, p);
                    }
                    if (target.IsDisciple && target.Master is not null)
                    {
                        DiscipleBotService.AddTarget(target.Master, p);
                    }
                    if (skillTemplateId == SkillIds.DichChuyenTucThoi)
                    {
                        zone.BroadcastSetPosition(p, 1);
                    }
                    if (dame > 0)
                    {
                        if (target.DameSTC != 0)
                        {
                            if (target.DameSTC == 1 && dame % 2 == 0)
                            {
                                dame++;
                            }
                            if (target.DameSTC == 2 && dame % 2 == 1)
                            {
                                dame++;
                            }
                            if (target.DameSTC == 3)
                            {
                                if (dame % 10 < 5)
                                {
                                    dame += 5;
                                }
                                if (dame % 2 == 1)
                                {
                                    dame++;
                                }
                            }
                            if (target.DameSTC == 4)
                            {
                                if (dame % 10 < 5)
                                {
                                    dame += 5;
                                }
                                if (dame % 2 == 0)
                                {
                                    dame++;
                                }
                            }
                            if (target.DameSTC == 5)
                            {
                                if (dame % 10 >= 5)
                                {
                                    dame -= 5;
                                }
                                if (dame % 2 == 1)
                                {
                                    dame++;
                                }
                            }
                            if (target.DameSTC == 6)
                            {
                                if (dame % 10 >= 5)
                                {
                                    dame -= 5;
                                }
                                if (dame % 2 == 0)
                                {
                                    dame++;
                                }
                            }
                            target.DameSTC = 0;
                        }
                        target.Info.Hp -= dame;
                        if (skillTemplateId == SkillIds.QuaCauKenhKhi)
                        {
                            foreach (var mob in zone.GetMobsSnapshot())
                            {
                                if (mob.IsDead())
                                {
                                    continue;
                                }
                                int mobDistance = Utils.Utils.GetDistance(mob.X, mob.Y, target.X, target.Y);
                                if (mobDistance >= distance2)
                                {
                                    continue;
                                }
                                lock (zone.SyncRoot)
                                {
                                    if (mob.IsDead())
                                    {
                                        continue;
                                    }
                                    mob.Hp -= dame;
                                    zone.BroadcastAttackNpc(mob, dame, isCrit, unchecked((byte)-1));
                                    if (mob.Hp <= 0)
                                    {
                                        mob.StartDie(dame, isCrit, p);
                                    }
                                }
                            }
                        }
                        p.Info.Recovery(PlayerInfo.HpType, Utils.Utils.PercentOf(dame, p.Info.GetOption(95)));
                        p.Info.Recovery(PlayerInfo.MpType, Utils.Utils.PercentOf(dame, p.Info.GetOption(96)));
                        zone.BroadcastAttackPlayer(target, dame, isCrit, unchecked((byte)-1));
                        if (target.Info.Hp <= 0)
                        {
                            target.Info.Hp = 0;
                            p.KillPlayer(target);
                            BossManager.HandlePlayerDeath(p, target);
                            BabidiService.HandlePlayerKill(p, target);
                            target.Killed(p);
                            target.StartDie();
                            if (p.IsAutoPlay)
                            {
                                foreach (var mob in zone.GetMobsSnapshot())
                                {
                                    if (mob.IsDead())
                                    {
                                        continue;
                                    }
                                    p.X = mob.X;
                                    p.Y = mob.Y;
                                    zone.BroadcastSetPosition(p, 0);
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            p.IsSkillSpecial = false;
            var mobMe = p.MobMe;
            if (mobMe is not null && !target.IsDeadFlag && target.Info.HpFull > 0
                && target.Info.Hp * 100 / target.Info.HpFull >= 5)
            {
                mobMe.Attack(p, target);
            }
        }
        catch (Exception ex)
        {
            Log.Error("CombatService.AttackPlayer", ex);
        }
    }

    /// <summary>Kiểm tra điều kiện và thực thi kỹ năng trước khi tính sát thương (khuôn mẫu Player.useSkill).</summary>
    private static bool UseSkill(Player player, object target)
    {
        var p = player;
        var skill = p.Select;
        if (skill is null || skill.Point <= 0 || skill.Id < 0)
        {
            return false;
        }
        long now = JavaTime.CurrentTimeMillis();
        p.LastAttack = now;
        long manaUse = skill.ManaUse;
        if (skill.Template.ManaUseType == 1)
        {
            manaUse = Utils.Utils.PercentOf(p.Info.MpFull, manaUse);
        }
        if (p.IsBoss)
        {
            manaUse = 0;
        }
        if (skill.Template.Id == SkillIds.TriThuong)
        {
            if (target is Player targetPlayer)
            {
                AchievementService.AddProgress(p, 14, 1);
                skill.LastTimeUseThisSkill = now;
                int distance = Utils.Utils.GetDistance(0, 0, skill.Dx, skill.Dy);
                var zone = p.Zone;
                if (zone is not null)
                {
                    foreach (var other in zone.GetPlayersSnapshot())
                    {
                        if (ReferenceEquals(other, p) || (!other.IsHuman && !other.IsMiniDisciple))
                        {
                            continue;
                        }
                        int distance2 = Utils.Utils.GetDistance(other.X, other.Y, targetPlayer.X, targetPlayer.Y);
                        if (distance2 < distance)
                        {
                            other.BroadcastChat(other.Id, $"Cảm ơn {p.Name} đã cứu mình");
                            other.Revival(skill.Damage);
                        }
                    }
                }
                p.RecoveryWithNotify(PlayerInfo.HpType, skill.Damage);
                p.Info.Mp -= manaUse;
            }
            return false;
        }
        if (skill.Template.Id == SkillIds.KaioKen)
        {
            long percent = p.Info.HpFull > 0 ? p.Info.Hp * 100 / p.Info.HpFull : 0;
            if (percent <= 10)
            {
                return false;
            }
            p.RecoveryWithNotify(PlayerInfo.HpType, -10);
        }
        if (skill.Template.Id == SkillIds.Troi)
        {
            if (target is MobRuntime mob)
            {
                if (mob.Hold is not null)
                {
                    return false;
                }
            }
            else if (target is Player otherPlayer)
            {
                if (otherPlayer.Hold is not null && ReferenceEquals(otherPlayer.Hold.Holder, otherPlayer))
                {
                    otherPlayer.Hold.Close();
                }
            }
            skill.LastTimeUseThisSkill = now;
            var hold = new HoldRuntime(p.Zone, p, target, skill.Damage);
            hold.Start();
            var special = p.GetSpecialSkill();
            if (special is not null && special.Id == 7)
            {
                p.PercentDamageBonus = special.Param;
            }
            p.IsCritFirstHit = true;
            p.Info.Mp -= manaUse;
            return false;
        }
        return true;
    }
}
