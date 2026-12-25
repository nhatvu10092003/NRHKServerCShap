// ============================================================================
// Tệp: TopInfo.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mô hình một dòng xếp hạng và các hàm đọc giá trị cột dữ liệu an toàn
// ============================================================================

using System.Globalization;

namespace NgocRongHoanKy.Game.Rankings;

/// <summary>
/// Thông tin một người chơi trong bảng xếp hạng.
/// </summary>
public sealed class TopInfo
{
    public int Rank { get; set; }
    public int PlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Head { get; set; }
    public int Body { get; set; }
    public int Leg { get; set; }
    public string Info { get; set; } = string.Empty;
    public string Info2 { get; set; } = string.Empty;
    public long Score { get; set; }
    public bool IsReward { get; set; }

    public TopInfo Clone() => new()
    {
        Rank = Rank,
        PlayerId = PlayerId,
        Name = Name,
        Head = Head,
        Body = Body,
        Leg = Leg,
        Info = Info,
        Info2 = Info2,
        Score = Score,
        IsReward = IsReward
    };
}

/// <summary>
/// Các hàm chuyển đổi giá trị cột từ kết quả truy vấn sang kiểu dữ liệu C# một cách an toàn.
/// </summary>
internal static class TopRow
{
    public static long Long(Dictionary<string, object?> row, string key)
    {
        if (row is null || !row.TryGetValue(key, out object? value) || value is null || value == DBNull.Value)
        {
            return 0;
        }

        try
        {
            if (value is ulong ul)
            {
                return ul > long.MaxValue ? long.MaxValue : (long)ul;
            }

            return Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch
        {
            return 0;
        }
    }

    public static int Int(Dictionary<string, object?> row, string key)
    {
        long value = Long(row, key);
        if (value > int.MaxValue)
        {
            return int.MaxValue;
        }

        if (value < int.MinValue)
        {
            return int.MinValue;
        }

        return (int)value;
    }

    public static short Short(Dictionary<string, object?> row, string key) => (short)Int(row, key);

    public static string Str(Dictionary<string, object?> row, string key)
    {
        if (row is null || !row.TryGetValue(key, out object? value) || value is null || value == DBNull.Value)
        {
            return string.Empty;
        }

        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    public static DateTime? DateTimeOrNull(Dictionary<string, object?> row, string key)
    {
        if (row is null || !row.TryGetValue(key, out object? value) || value is null || value == DBNull.Value)
        {
            return null;
        }

        if (value is DateTime dt)
        {
            return dt;
        }

        if (value is DateTimeOffset dto)
        {
            return dto.LocalDateTime;
        }

        if (DateTime.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
        {
            return parsed;
        }

        return null;
    }
}
