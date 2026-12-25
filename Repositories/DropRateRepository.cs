// ============================================================================
// Tệp: DropRateRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Đọc bảng tỉ lệ rơi vật phẩm nr_drop_rate từ cơ sở dữ liệu và cung cấp
//            hệ số rơi đồ cho quái, boss, đệ tử cùng tỉ lệ câu cá cho toàn máy chủ.
// ============================================================================

using NgocRongHoanKy.Database;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Repositories;

public sealed class DropRateRepository
{
    private static readonly object Sync = new();
    private static DropRateRepository? _current;

    /// <summary>Tỉ lệ rơi đồ của quái thường (mẫu số, càng lớn càng hiếm).</summary>
    public int MobRate { get; private set; } = 30000;

    /// <summary>Tỉ lệ rơi đồ của boss (mẫu số).</summary>
    public int BossRate { get; private set; } = 10;

    public int TilePhoiMob { get; private set; } = 90;
    public int TilePhoiBoss { get; private set; } = 90;

    public int PetFinal4s { get; private set; } = 10000;
    public int PetFinal5s { get; private set; } = 30000;
    public int PetFinal6s { get; private set; } = 50000;
    public int PetFinal7s { get; private set; } = 100000;
    public int PetFinal8s { get; private set; } = 150000;
    public int PetDivine { get; private set; } = 150000;
    public int PetDestroy { get; private set; } = 150000;

    public int[] DropRateFish1 { get; private set; } = Array.Empty<int>();
    public int[] DropRateFish2 { get; private set; } = Array.Empty<int>();
    public int[] DropRateFish3 { get; private set; } = Array.Empty<int>();
    public int[] DropRateFish4 { get; private set; } = Array.Empty<int>();

    /// <summary>Bản ghi tỉ lệ rơi đồ đang dùng, nạp lười một lần duy nhất.</summary>
    public static DropRateRepository Current
    {
        get
        {
            lock (Sync)
            {
                return _current ??= Load();
            }
        }
    }

    /// <summary>Xóa bộ nhớ đệm để nạp lại bảng nr_drop_rate (dùng khi nạp lại cấu hình).</summary>
    public static void Reload()
    {
        lock (Sync)
        {
            _current = null;
        }
    }

    private static DropRateRepository Load()
    {
        var result = new DropRateRepository();
        try
        {
            var row = Database.Database.QueryFirst("SELECT * FROM nr_drop_rate ORDER BY id LIMIT 1");
            if (row is null)
            {
                Log.Warn("DropRateRepository: bảng nr_drop_rate chưa có dữ liệu, dùng giá trị mặc định.");
                return result;
            }
            result.MobRate = ReadInt(row, "mob_rate", result.MobRate);
            result.BossRate = ReadInt(row, "boss_rate", result.BossRate);
            result.TilePhoiMob = ReadInt(row, "tilephoi_mob", result.TilePhoiMob);
            result.TilePhoiBoss = ReadInt(row, "tilephoi_boss", result.TilePhoiBoss);
            result.PetFinal4s = ReadInt(row, "pet_final_4s", result.PetFinal4s);
            result.PetFinal5s = ReadInt(row, "pet_final_5s", result.PetFinal5s);
            result.PetFinal6s = ReadInt(row, "pet_final_6s", result.PetFinal6s);
            result.PetFinal7s = ReadInt(row, "pet_final_7s", result.PetFinal7s);
            result.PetFinal8s = ReadInt(row, "pet_final_8s", result.PetFinal8s);
            result.PetDivine = ReadInt(row, "pet_divine", result.PetDivine);
            result.PetDestroy = ReadInt(row, "pet_destroy", result.PetDestroy);
            result.DropRateFish1 = ReadIntList(row, "dropratefish1");
            result.DropRateFish2 = ReadIntList(row, "dropratefish2");
            result.DropRateFish3 = ReadIntList(row, "dropratefish3");
            result.DropRateFish4 = ReadIntList(row, "dropratefish4");
        }
        catch (Exception ex)
        {
            Log.Error("DropRateRepository.Load", ex);
        }
        return result;
    }

    private static int ReadInt(Dictionary<string, object?> row, string key, int fallback)
    {
        if (!row.TryGetValue(key, out var value) || value is null || value is DBNull)
        {
            return fallback;
        }
        if (value is int intValue)
        {
            return intValue;
        }
        if (value is long longValue)
        {
            return (int)longValue;
        }
        if (value is short shortValue)
        {
            return shortValue;
        }
        string text = value.ToString() ?? string.Empty;
        return int.TryParse(text, out int parsed) ? parsed : fallback;
    }

    private static int[] ReadIntList(Dictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var value) || value is null || value is DBNull)
        {
            return Array.Empty<int>();
        }
        string text = value.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<int>();
        }
        var parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = new List<int>(parts.Length);
        foreach (string part in parts)
        {
            if (int.TryParse(part, out int parsed))
            {
                result.Add(parsed);
            }
        }
        return result.ToArray();
    }
}
