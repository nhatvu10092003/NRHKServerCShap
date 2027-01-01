// ============================================================================
// Tệp: Player.Potential.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý cộng tiềm năng vào HP, MP, sát thương, giáp và chí mạng theo
//            công thức và giới hạn mốc sức mạnh của nhân vật.
// ============================================================================

using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.Tasks;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    /// <summary>Cộng tiềm năng theo loại chỉ số (0 HP, 1 MP, 2 sát thương, 3 giáp, 4 chí mạng).</summary>
    public void PotentialUp(byte type, short num)
    {
        if (IsDead() || num <= 0 || num > 100)
        {
            return;
        }
        var info = Info;
        PowerLimitMark limit = PowerLimitMark.Get(info.NumberOpenLimitedPower);
        switch (type)
        {
            case 0:
                if (info.OriginalHp >= limit.Hp + 2000 || info.OriginalHp + num * PlayerInfo.HpFrom1000Potential >= limit.Hp + 2000)
                {
                    Service.ServerMessage2("HP của bạn đã đạt mức tối đa");
                    return;
                }
                long pointNeedHp = num * (2 * (info.OriginalHp + 1000) + ((num * PlayerInfo.HpFrom1000Potential) - 20)) / 2;
                if (info.Potential < pointNeedHp)
                {
                    Service.ServerMessage2($"Còn thiếu {Utils.Utils.FormatNumber(pointNeedHp - info.Potential)} tiềm năng mới có thể cộng");
                    return;
                }
                info.Potential -= pointNeedHp;
                info.OriginalHp += num * PlayerInfo.HpFrom1000Potential;
                break;
            case 1:
                if (info.OriginalMp >= limit.Mp + 2000 || info.OriginalMp + num * PlayerInfo.MpFrom1000Potential >= limit.Mp + 2000)
                {
                    Service.ServerMessage2("MP của bạn đã đạt mức tối đa");
                    return;
                }
                long pointNeedMp = num * (2 * (info.OriginalMp + 1000) + ((num * PlayerInfo.MpFrom1000Potential) - 20)) / 2;
                if (info.Potential < pointNeedMp)
                {
                    Service.ServerMessage2($"Còn thiếu {Utils.Utils.FormatNumber(pointNeedMp - info.Potential)} tiềm năng mới có thể cộng");
                    return;
                }
                info.Potential -= pointNeedMp;
                info.OriginalMp += num * PlayerInfo.MpFrom1000Potential;
                break;
            case 2:
                if (info.OriginalDamage >= limit.Damage + 100 || info.OriginalDamage + num * PlayerInfo.DamageFrom1000Potential >= limit.Damage + 100)
                {
                    Service.ServerMessage2("Sức đánh của bạn đã đạt mức tối đa");
                    return;
                }
                long pointNeedDamage = num * (2 * info.OriginalDamage + ((num * PlayerInfo.DamageFrom1000Potential) - 1)) / 2 * PlayerInfo.ExpForOneAdd;
                if (info.Potential < pointNeedDamage)
                {
                    Service.ServerMessage2($"Còn thiếu {Utils.Utils.FormatNumber(pointNeedDamage - info.Potential)} tiềm năng mới có thể cộng");
                    return;
                }
                info.Potential -= pointNeedDamage;
                info.OriginalDamage += num * PlayerInfo.DamageFrom1000Potential;
                break;
            case 3:
                if (info.OriginalDefense >= limit.Defense + 100 || info.OriginalDefense + num >= limit.Defense + 100)
                {
                    Service.ServerMessage2("Giáp của bạn đã đạt mức tối đa");
                    return;
                }
                long pointNeedDefense = 2L * (info.OriginalDefense + 5) / 2 * 100000L;
                if (info.Potential < pointNeedDefense)
                {
                    Service.ServerMessage2($"Còn thiếu {Utils.Utils.FormatNumber(pointNeedDefense - info.Potential)} tiềm năng mới có thể cộng");
                    return;
                }
                info.Potential -= pointNeedDefense;
                info.OriginalDefense += num;
                break;
            case 4:
                if (info.OriginalCritical + num > limit.Critical)
                {
                    Service.ServerMessage2("Chí mạng của bạn đã đạt mức tối đa");
                    return;
                }
                long pointNeedCritical = 50000000L;
                for (int i = 0; i < info.OriginalCritical; i++)
                {
                    pointNeedCritical *= 5L;
                }
                if (info.Potential < pointNeedCritical)
                {
                    Service.ServerMessage2($"Còn thiếu {Utils.Utils.FormatNumber(pointNeedCritical - info.Potential)} tiềm năng mới có thể cộng");
                    return;
                }
                info.Potential -= pointNeedCritical;
                // NodeJS cho phép nâng theo lô (1..100); phải cộng đúng số điểm
                // client đã gửi, không chỉ cộng 1 như bản Java legacy.
                info.OriginalCritical += num;
                break;
            default:
                return;
        }
        info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0);
        Service.LoadPoint();
        if (TaskMain is not null && TaskMain.Id == 3 && TaskMain.Index == 0)
        {
            TaskService.TaskNext(this);
        }
    }

    /// <summary>Nâng cấp kỹ năng đã học bằng tiềm năng theo mã mẫu kỹ năng.</summary>
    public void UpSkill(short templateId, byte point)
    {
        if (IsDead() || point == 0)
        {
            return;
        }
        Skill? skill = GetSkill(templateId);
        if (skill?.Template is null)
        {
            return;
        }
        int levels = Math.Min(point, Math.Max(1, skill.Template.Skills.Count));
        bool changed = false;
        for (int i = 0; i < levels; i++)
        {
            Skill? next = skill.Template.FindSkill(skill.Point + 1);
            if (next is null)
            {
                Service.SendThongBao($"{skill.Template.Name} đã đạt cấp tối đa");
                break;
            }
            long require = next.PowerRequire;
            if (Info.Potential < require)
            {
                Service.ServerMessage2($"Bạn còn thiếu {Utils.Utils.FormatNumber(require - Info.Potential)} tiềm năng để nâng {skill.Template.Name}");
                break;
            }
            Info.Potential -= require;
            int index = Skills.IndexOf(skill);
            skill = next.Clone();
            if (index >= 0)
            {
                Skills[index] = skill;
            }
            changed = true;
        }
        if (!changed)
        {
            return;
        }
        Service.LoadSkill();
        Service.LoadPoint();
        SaveData();
    }
}
