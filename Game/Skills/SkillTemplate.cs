// ============================================================================
// Tệp: SkillTemplate.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mẫu kỹ năng (bảng nr_skill) kèm danh sách các cấp độ, dùng để nâng cấp
//            kỹ năng và đóng gói dữ liệu mẫu kỹ năng gửi cho máy khách.
// ============================================================================

namespace NgocRongHoanKy.Game.Skills;

public sealed class SkillTemplate
{
    public byte Id { get; set; }
    public int ClassId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MaxPoint { get; set; }
    public int ManaUseType { get; set; }
    public int Type { get; set; }
    public short Icon { get; set; }
    public string Description { get; set; } = string.Empty;
    public string DamInfo { get; set; } = string.Empty;
    public List<Skill> Skills { get; set; } = new();

    public bool IsBuffToPlayer() => Type == 2;

    public bool IsUseAlone() => Type == 3;

    public bool IsAttackSkill() => Type == 1;

    public Skill? FindSkill(int point)
    {
        foreach (var skill in Skills)
        {
            if (skill.Point == point)
            {
                return skill;
            }
        }
        return null;
    }
}

public sealed class NClass
{
    public int ClassId { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<SkillTemplate> SkillTemplates { get; set; } = new();
}

public sealed class SkillOptionTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
