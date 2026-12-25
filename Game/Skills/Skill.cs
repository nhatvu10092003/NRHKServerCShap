// ============================================================================
// Tệp: Skill.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Biểu diễn một cấp độ kỹ năng cụ thể gồm sát thương, tiêu hao năng lượng,
//            thời gian hồi, tầm đánh và thời điểm sử dụng gần nhất.
// ============================================================================

namespace NgocRongHoanKy.Game.Skills;

public sealed class Skill
{
    public SkillTemplate Template { get; set; } = new();
    public short Id { get; set; }
    public int Point { get; set; }
    public long PowerRequire { get; set; }
    public int CoolDown { get; set; }
    public long LastTimeUseThisSkill { get; set; }
    public int Dx { get; set; }
    public int Dy { get; set; }
    public int MaxFight { get; set; }
    public int ManaUse { get; set; }
    public short Damage { get; set; }
    public string MoreInfo { get; set; } = string.Empty;
    public short Price { get; set; }

    public bool IsCooldown(long now)
    {
        return Math.Abs(now - LastTimeUseThisSkill) < CoolDown;
    }

    public int GetRemainingCooldown(long now)
    {
        long remaining = CoolDown - Math.Abs(now - LastTimeUseThisSkill);
        return remaining > 0 ? (int)Math.Min(int.MaxValue, remaining) : 0;
    }

    public Skill Clone()
    {
        return new Skill
        {
            Template = Template,
            Id = Id,
            Point = Point,
            PowerRequire = PowerRequire,
            CoolDown = CoolDown,
            LastTimeUseThisSkill = LastTimeUseThisSkill,
            Dx = Dx,
            Dy = Dy,
            MaxFight = MaxFight,
            ManaUse = ManaUse,
            Damage = Damage,
            MoreInfo = MoreInfo,
            Price = Price
        };
    }
}
