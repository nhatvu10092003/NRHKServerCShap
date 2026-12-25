// ============================================================================
// Tệp: Utils.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Tập hợp hàm tiện ích dùng chung: sinh số ngẫu nhiên, tính khoảng cách,
//            định dạng thời gian và tiền tệ, hẹn giờ chạy nền, nén dữ liệu, băm mật khẩu.
// ============================================================================

using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace NgocRongHoanKy.Utils;

public static class Utils
{
    private static readonly Regex ValidNamePattern = new("^[a-z0-9]{6,15}$", RegexOptions.Compiled);
    private static readonly Regex AlphaNumericPattern = new("^[a-z0-9]$", RegexOptions.Compiled);
    private static readonly TimeZoneInfo VietnamTimeZone = ResolveVietnamTimeZone();

    public static readonly Random Rand = new();

    public static string Unaccent(string source)
    {
        var normalized = source.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category != UnicodeCategory.NonSpacingMark && ch <= 127)
            {
                builder.Append(ch);
            }
        }
        return builder.ToString();
    }

    public static bool ValidateName(string name) => ValidNamePattern.IsMatch(name);

    public static string CutPng(string value) => value.Replace(".png", string.Empty, StringComparison.OrdinalIgnoreCase);

    public static DateTime GetVietnamNow() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, VietnamTimeZone);

    public static long PercentOf(long value, long percent) => value * percent / 100;

    public static string GetRichText(IReadOnlyList<string> colors, IReadOnlyList<string> texts)
    {
        if (colors.Count != texts.Count)
        {
            return string.Empty;
        }
        var sb = new StringBuilder();
        for (int i = 0; i < texts.Count; i++)
        {
            sb.Append("<color=").Append(colors[i]).Append('>').Append(texts[i]).Append("</color>");
        }
        return sb.ToString();
    }

    public static int GetCountDay(DateTime date)
    {
        var oldYear = date.Year;
        var oldDay = date.DayOfYear;
        var now = GetVietnamNow();
        if (oldYear == now.Year)
        {
            return now.DayOfYear - oldDay;
        }
        return oldYear > now.Year ? -1 : 1;
    }

    public static string FormatNumber(long number) => number.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")).Replace('.', ',');

    public static string CurrencyFormat(long value)
    {
        if (value >= 1_000_000_000_000_000_000)
            return $"{value / 1_000_000_000_000_000_000.0:0.##} Tỷ tỷ";

        if (value >= 1_000_000_000_000_000)
            return $"{value / 1_000_000_000_000_000.0:0.##} Triệu tỷ";

        if (value >= 1_000_000_000_000)
            return $"{value / 1_000_000_000_000.0:0.##} Nghìn tỷ";

        if (value >= 1_000_000_000)
            return $"{value / 1_000_000_000.0:0.##} Tỷ";

        if (value >= 1_000_000)
            return $"{value / 1_000_000.0:0.##} Triệu";

        if (value >= 1_000)
            return $"{value / 1_000.0:0.##} Nghìn";

        return value.ToString();
    }

    public static string TimeAgo(int seconds)
    {
        if (seconds < 60) return $"{seconds} giây";
        if (seconds < 3600) return $"{seconds / 60} phút";
        if (seconds < 86400) return $"{seconds / 3600} giờ";
        return $"{seconds / 86400} ngày";
    }

    public static string GetTime(int secondsRemain)
    {
        if (secondsRemain <= 0)
        {
            return "0 giây";
        }
        int days = secondsRemain / 86400;
        int hours = secondsRemain % 86400 / 3600;
        int minutes = secondsRemain % 3600 / 60;
        int seconds = secondsRemain % 60;
        var parts = new List<string>();
        if (days > 0) parts.Add($"{days} ngày");
        if (hours > 0) parts.Add($"{hours} giờ");
        if (minutes > 0) parts.Add($"{minutes} phút");
        if (seconds > 0 && days == 0) parts.Add($"{seconds} giây");
        return string.Join(" ", parts);
    }

    public static byte GetIndexWithArray(byte value, byte[] array, bool correct)
    {
        for (int i = 0; i < array.Length; i++)
        {
            if (array[i] == value)
            {
                return (byte)(correct ? i : i + 1);
            }
        }
        return 0;
    }

    public static int GetDiagonalOfRectangle(int width, int height) =>
        (int)Math.Sqrt(width * (long)width + height * (long)height);

    public static void SetTimeout(Action action, long delayMs)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                if (delayMs > 0)
                {
                    await Task.Delay((int)Math.Min(delayMs, int.MaxValue));
                }
                action();
            }
            catch (Exception ex)
            {
                Log.Error("Utils.SetTimeout", ex);
            }
        });
    }

    public static long NextLong(long min, long max)
    {
        if (min >= max)
        {
            return min;
        }
        return min + (long)(Rand.NextDouble() * (max - min));
    }

    public static int NextInt(int min, int max)
    {
        if (min >= max)
        {
            return min;
        }
        return min + Rand.Next(max - min);
    }

    public static int NextInt(int max) => Rand.Next(max);

    public static int GetDistance(int x1, int y1, int x2, int y2) =>
        (int)Math.Sqrt((x1 - x2) * (long)(x1 - x2) + (y1 - y2) * (long)(y1 - y2));

    public static int GetIntFromArrayRandom(int[] values) => values.Length == 0 ? 0 : values[Rand.Next(values.Length)];

    public static int GetParamByRandom(int min, int max) => NextInt(min, max + 1);

    public static bool IsTrue(double from, double to)
    {
        if (from >= to)
        {
            return true;
        }
        while (from < 10 && from != 0)
        {
            from *= 10;
            to *= 10;
        }
        long bound = (long)to;
        if (bound <= 0)
        {
            return true;
        }
        return Rand.NextInt64(bound) <= (long)from;
    }

    public static bool IsTrue(long from, long to)
    {
        if (from >= to)
        {
            return true;
        }
        return Rand.NextInt64(to + 1) <= from;
    }

    public static byte[] Compress(byte[] data)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(data, 0, data.Length);
        }
        return output.ToArray();
    }

    public static byte[] Decompress(byte[] data)
    {
        using var input = new MemoryStream(data);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return output.ToArray();
    }

    public static bool CheckPassword(string hashed, string plaintext)
    {
        try
        {
            if (string.IsNullOrEmpty(hashed) || string.IsNullOrEmpty(plaintext))
            {
                return false;
            }
            if (hashed.StartsWith("$2a$") || hashed.StartsWith("$2b$") || hashed.StartsWith("$2y$"))
            {
                return BCrypt.Net.BCrypt.Verify(plaintext, hashed);
            }
            return string.Equals(hashed, plaintext, StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    public static string StripSpecialCharacters(string value) => Regex.Replace(value, "[^a-zA-Z0-9]", string.Empty);

    public static byte[] ReadFileBytes(string path) => File.Exists(path) ? File.ReadAllBytes(path) : Array.Empty<byte>();

    private static TimeZoneInfo ResolveVietnamTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        }
        catch
        {
            return TimeZoneInfo.CreateCustomTimeZone("VN", TimeSpan.FromHours(7), "Vietnam", "Vietnam");
        }
    }
}
