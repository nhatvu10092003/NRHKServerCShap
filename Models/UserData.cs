// ============================================================================
// Tệp: UserData.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mô hình bản ghi bảng nr_user (tài khoản người chơi) ánh xạ trực tiếp
//            từ cơ sở dữ liệu gồm thông tin đăng nhập, trạng thái khóa và quyền.
// ============================================================================

namespace NgocRongHoanKy.Models;

public sealed class UserData
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int Status { get; set; }
    public int GoldBar { get; set; }
    public int Coin { get; set; }
    public DateTime? LockGold { get; set; }
    public DateTime? LockTime { get; set; }
    public int Activated { get; set; }
    public int Role { get; set; }
    public DateTime? CreateTime { get; set; }
    public string? Ip { get; set; }
    public string? Domain { get; set; }

    public static UserData FromRow(Dictionary<string, object?> row)
    {
        return new UserData
        {
            Id = ToInt(row.GetValueOrDefault("id")),
            Username = ToStr(row.GetValueOrDefault("username")),
            Password = ToStr(row.GetValueOrDefault("password")),
            Status = ToInt(row.GetValueOrDefault("status")),
            GoldBar = ToInt(row.GetValueOrDefault("gold_bar")),
            Coin = ToInt(row.GetValueOrDefault("coin")),
            LockGold = ToDateTime(row.GetValueOrDefault("lock_gold")),
            LockTime = ToDateTime(row.GetValueOrDefault("lock_time")),
            Activated = ToInt(row.GetValueOrDefault("activated")),
            Role = ToInt(row.GetValueOrDefault("role")),
            CreateTime = ToDateTime(row.GetValueOrDefault("create_time")),
            Ip = row.GetValueOrDefault("ip") as string,
            Domain = row.GetValueOrDefault("domain") as string
        };
    }

    internal static int ToInt(object? value) => value switch
    {
        null => 0,
        int i => i,
        long l => (int)l,
        short s => s,
        byte b => b,
        uint ui => (int)ui,
        ulong ul => (int)ul,
        string str => int.TryParse(str, out var parsed) ? parsed : 0,
        _ => Convert.ToInt32(value)
    };

    internal static long ToLong(object? value) => value switch
    {
        null => 0L,
        long l => l,
        int i => i,
        short s => s,
        byte b => b,
        ulong ul => (long)ul,
        uint ui => ui,
        string str => long.TryParse(str, out var parsed) ? parsed : 0L,
        _ => Convert.ToInt64(value)
    };

    internal static byte ToByte(object? value) => (byte)ToInt(value);

    internal static bool ToBool(object? value) => value switch
    {
        null => false,
        bool b => b,
        byte by => by != 0,
        sbyte sb => sb != 0,
        int i => i != 0,
        long l => l != 0,
        string str => str == "1" || str.Equals("true", StringComparison.OrdinalIgnoreCase),
        _ => Convert.ToInt32(value) != 0
    };

    internal static string ToStr(object? value) => value is null ? string.Empty : Convert.ToString(value) ?? string.Empty;

    internal static DateTime? ToDateTime(object? value)
    {
        if (value is null || value == DBNull.Value)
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
        return DateTime.TryParse(value.ToString(), out var parsed) ? parsed : null;
    }
}
