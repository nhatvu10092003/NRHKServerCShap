// ============================================================================
// Tệp: PowerLimitMark.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nạp và cung cấp các mốc giới hạn sức mạnh, HP, MP, sát thương, phòng
//            thủ và chí mạng theo cấp mở giới hạn từ bảng nr_others khóa open_power.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

/// <summary>Một mốc giới hạn chỉ số ứng với cấp mở giới hạn sức mạnh.</summary>
public sealed class PowerLimitMark
{
    [JsonPropertyName("power")] public long Power { get; set; }
    [JsonPropertyName("hp")] public int Hp { get; set; }
    [JsonPropertyName("mp")] public int Mp { get; set; }
    [JsonPropertyName("damage")] public int Damage { get; set; }
    [JsonPropertyName("defense")] public short Defense { get; set; }
    [JsonPropertyName("critical")] public byte Critical { get; set; }

    private static readonly Lazy<List<PowerLimitMark>> LazyMarks = new(LoadMarks);

    /// <summary>Số mốc giới hạn đã nạp từ bảng dữ liệu.</summary>
    public static int Count => LazyMarks.Value.Count;

    /// <summary>Lấy mốc giới hạn theo cấp mở giới hạn, vượt quá danh sách thì dùng mốc cuối.</summary>
    public static PowerLimitMark Get(byte numberOpenLimitedPower)
    {
        var marks = LazyMarks.Value;
        if (marks.Count == 0)
        {
            return new PowerLimitMark
            {
                Power = 17999999999L,
                Hp = 220000,
                Mp = 220000,
                Damage = 11000,
                Defense = 550,
                Critical = 5
            };
        }
        int index = Math.Clamp((int)numberOpenLimitedPower, 0, marks.Count - 1);
        return marks[index];
    }

    private static List<PowerLimitMark> LoadMarks()
    {
        try
        {
            string? json = new GameDataRepository().LoadOtherValue("open_power");
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<PowerLimitMark>();
            }
            var marks = JsonSerializer.Deserialize<List<PowerLimitMark>>(json);
            if (marks is not null && marks.Count > 0)
            {
                return marks;
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"Không nạp được open_power: {ex.Message}");
        }
        return new List<PowerLimitMark>();
    }
}
