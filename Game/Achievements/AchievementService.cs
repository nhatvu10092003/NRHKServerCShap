// ============================================================================
// Tệp: AchievementService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ thành tựu: nạp danh sách mẫu từ bảng nr_achievement, đồng
//            bộ tiến độ theo nhân vật, gửi giao diện thành tựu, nhận thưởng ngọc
//            khóa và cung cấp hàm cộng/đặt tiến độ cho các hệ thống khác.
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Achievements;

/// <summary>Xử lý thành tựu của nhân vật theo mẫu trong bảng nr_achievement.</summary>
public static class AchievementService
{
    private static readonly object Sync = new();
    private static List<AchievementTemplate>? _fallbackTemplates;

    /// <summary>
    /// Danh sách mẫu thành tựu theo thứ tự trong bảng nr_achievement. Ưu tiên dữ liệu
    /// đã nạp trong bộ nhớ máy chủ, nếu chưa có thì truy vấn trực tiếp cơ sở dữ liệu.
    /// </summary>
    public static List<AchievementTemplate> GetTemplates()
    {
        var templates = ServerData.Current?.Achievements;
        if (templates is not null && templates.Count > 0)
        {
            return templates;
        }
        return LoadFallbackTemplates();
    }

    private static List<AchievementTemplate> LoadFallbackTemplates()
    {
        lock (Sync)
        {
            if (_fallbackTemplates is not null)
            {
                return _fallbackTemplates;
            }
            var templates = new List<AchievementTemplate>();
            try
            {
                foreach (var row in Database.Database.Query("SELECT * FROM nr_achievement ORDER BY id"))
                {
                    templates.Add(new AchievementTemplate
                    {
                        Id = UserData.ToInt(row.GetValueOrDefault("id")),
                        Name = UserData.ToStr(row.GetValueOrDefault("name")),
                        Content = UserData.ToStr(row.GetValueOrDefault("content")),
                        MaxCount = UserData.ToInt(row.GetValueOrDefault("count")),
                        Reward = UserData.ToStr(row.GetValueOrDefault("reward"))
                    });
                }
            }
            catch (Exception ex)
            {
                Log.Error("AchievementService.LoadFallbackTemplates", ex);
            }
            _fallbackTemplates = templates;
            return templates;
        }
    }

    /// <summary>Lấy mẫu thành tựu theo vị trí (0-based) trong bảng nr_achievement.</summary>
    public static AchievementTemplate? GetTemplate(int index)
    {
        var templates = GetTemplates();
        return index >= 0 && index < templates.Count ? templates[index] : null;
    }

    /// <summary>Đọc giá trị thưởng (ngọc khóa) của mẫu thành tựu.</summary>
    public static int GetReward(AchievementTemplate? template)
    {
        if (template is null || string.IsNullOrWhiteSpace(template.Reward))
        {
            return 0;
        }
        return int.TryParse(template.Reward.Trim(), out int reward) ? reward : 0;
    }

    /// <summary>Tìm vị trí thành tựu theo một phần tên (không phân biệt dấu và hoa thường).</summary>
    public static int FindIndexByName(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return -1;
        }
        string normalizedKeyword = Utils.Utils.Unaccent(keyword);
        var templates = GetTemplates();
        for (int i = 0; i < templates.Count; i++)
        {
            string name = Utils.Utils.Unaccent(templates[i].Name);
            if (name.Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Đồng bộ danh sách thành tựu đang chạy với số lượng mẫu hiện có, nạp từ
    /// AchievementData nếu danh sách trên nhân vật còn trống và trả về danh sách.
    /// </summary>
    public static List<Achievement> EnsureAchievements(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var templates = GetTemplates();
        List<Achievement> source = player.Achievements is { Count: > 0 }
            ? player.Achievements
            : ParseAchievements(player.AchievementData);

        if (templates.Count == 0)
        {
            if (player.Achievements.Count == 0 && source.Count > 0)
            {
                player.Achievements = source;
                SyncAchievementData(player);
            }
            return player.Achievements;
        }

        var byIndex = new Dictionary<int, Achievement>();
        foreach (var item in source)
        {
            if (item is null)
            {
                continue;
            }
            int index = item.Index >= 0 ? item.Index : item.Id;
            if (!byIndex.ContainsKey(index))
            {
                byIndex[index] = item;
            }
        }

        var normalized = new List<Achievement>(templates.Count);
        for (int i = 0; i < templates.Count; i++)
        {
            if (!byIndex.TryGetValue(i, out var achievement))
            {
                achievement = new Achievement(i);
            }
            achievement.Id = i;
            achievement.Index = i;
            achievement.IsFinish = achievement.Count >= templates[i].MaxCount;
            normalized.Add(achievement);
        }
        player.Achievements = normalized;
        SyncAchievementData(player);
        return normalized;
    }

    /// <summary>Ghi danh sách thành tựu hiện tại vào cột AchievementData (chưa ghi DB).</summary>
    public static void SyncAchievementData(Player player)
    {
        if (player is null)
        {
            return;
        }
        try
        {
            player.AchievementData = JsonSerializer.Serialize(player.Achievements);
        }
        catch (Exception ex)
        {
            Log.Error("AchievementService.SyncAchievementData", ex);
        }
    }

    /// <summary>Đồng bộ dữ liệu thành tựu rồi lưu nhân vật xuống cơ sở dữ liệu.</summary>
    public static void Save(Player player)
    {
        if (player is null)
        {
            return;
        }
        EnsureAchievements(player);
        SyncAchievementData(player);
        player.SaveData();
    }

    /// <summary>Cộng thêm tiến độ cho thành tựu theo vị trí mẫu.</summary>
    public static void AddProgress(Player? player, int index, long amount)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        var list = EnsureAchievements(target);
        if (index < 0 || index >= list.Count)
        {
            return;
        }
        var achievement = list[index];
        ApplyProgress(target, achievement, (long)achievement.Count + amount);
    }

    /// <summary>Cộng thêm tiến độ cho thành tựu theo một phần tên mẫu.</summary>
    public static void AddProgress(Player? player, string templateNamePart, long amount)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        int index = FindIndexByName(templateNamePart);
        if (index >= 0)
        {
            AddProgress(target, index, amount);
        }
    }

    /// <summary>Đặt giá trị tiến độ tuyệt đối cho thành tựu theo vị trí mẫu.</summary>
    public static void UpdateValue(Player? player, int index, long value)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        var list = EnsureAchievements(target);
        if (index < 0 || index >= list.Count)
        {
            return;
        }
        ApplyProgress(target, list[index], value);
    }

    /// <summary>Đặt giá trị tiến độ tuyệt đối cho thành tựu theo một phần tên mẫu.</summary>
    public static void UpdateValue(Player? player, string templateNamePart, long value)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        int index = FindIndexByName(templateNamePart);
        if (index >= 0)
        {
            UpdateValue(target, index, value);
        }
    }

    private static void ApplyProgress(Player player, Achievement achievement, long value)
    {
        int count = value <= 0
            ? 0
            : value >= int.MaxValue
                ? int.MaxValue
                : (int)value;
        achievement.Count = count;
        var template = GetTemplate(achievement.Index);
        achievement.IsFinish = template is not null && count >= template.MaxCount;
        SyncAchievementData(player);
    }

    /// <summary>Lấy tiến độ hiện tại của thành tựu theo vị trí mẫu.</summary>
    public static int GetProgress(Player? player, int index)
    {
        var target = player;
        if (target is null)
        {
            return 0;
        }
        var list = EnsureAchievements(target);
        return index >= 0 && index < list.Count ? list[index].Count : 0;
    }

    /// <summary>Kiểm tra thành tựu đã hoàn thành theo tiến độ hiện tại hay chưa.</summary>
    public static bool IsFinished(Player? player, int index)
    {
        var target = player;
        if (target is null)
        {
            return false;
        }
        var list = EnsureAchievements(target);
        var template = GetTemplate(index);
        return index >= 0 && index < list.Count && template is not null && list[index].Count >= template.MaxCount;
    }

    /// <summary>
    /// Xử lý menu thành tựu tại NPC (tương ứng nhánh 420): cập nhật các thành tựu
    /// phụ thuộc chỉ số trực tiếp (sức mạnh, cây đậu, thời gian chơi) rồi gửi danh sách.
    /// </summary>
    public static void OpenAchievementMenu(Player? player)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        UpdateByKeyword(target, "Sức mạnh", target.Info.Power);
        UpdateByKeyword(target, "Vệ Binh", target.Info.Power);
        UpdateByKeyword(target, "Nông dân", target.MagicTree.Level);
        UpdateByKeyword(target, "Hoạt động", target.TimePlayed / 60 / 60);
        SyncAchievementData(target);
        SendAchievements(target);
    }

    private static void UpdateByKeyword(Player player, string keyword, long value)
    {
        var templates = GetTemplates();
        if (templates.Count == 0)
        {
            return;
        }
        var list = EnsureAchievements(player);
        string normalizedKeyword = Utils.Utils.Unaccent(keyword);
        int count = Math.Min(templates.Count, list.Count);
        for (int i = 0; i < count; i++)
        {
            string name = Utils.Utils.Unaccent(templates[i].Name);
            if (!name.Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            ApplyProgress(player, list[i], value);
        }
    }

    /// <summary>
    /// Gửi danh sách thành tựu cho máy khách (ACHIEVEMENT type 0): số lượng, tên,
    /// nội dung kèm tiến độ, thưởng, trạng thái hoàn thành và đã nhận thưởng.
    /// </summary>
    public static void SendAchievements(Player? player)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        var list = EnsureAchievements(target);
        var templates = GetTemplates();
        int count = Math.Min(list.Count, templates.Count);
        using var message = new Message(Command.ACHIEVEMENT);
        var writer = message.Writer;
        writer.WriteByte(0);
        writer.WriteByte(Math.Clamp(count, 0, 255));
        for (int i = 0; i < count; i++)
        {
            var achievement = list[i];
            var template = templates[i];
            achievement.IsFinish = achievement.Count >= template.MaxCount;
            string content = $"{template.Content} ({Utils.Utils.FormatNumber(achievement.Count)}/{Utils.Utils.FormatNumber(template.MaxCount)})";
            writer.WriteUTF(template.Name);
            writer.WriteUTF(content);
            writer.WriteShort(GetReward(template));
            writer.WriteBoolean(achievement.IsFinish);
            writer.WriteBoolean(achievement.IsReward);
        }
        writer.Flush();
        target.Service.SendMessage(message);
    }

    /// <summary>Gửi phản hồi nhận thưởng thành tựu (ACHIEVEMENT type 1) kèm vị trí.</summary>
    public static void SendAchievementIndex(Player? player, byte index)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        using var message = new Message(Command.ACHIEVEMENT);
        var writer = message.Writer;
        writer.WriteByte(1);
        writer.WriteByte(index);
        writer.Flush();
        target.Service.SendMessage(message);
    }

    /// <summary>
    /// Xử lý yêu cầu từ máy khách (ACHIEVEMENT): đọc vị trí thành tựu, kiểm tra
    /// bản đồ hợp lệ rồi trao thưởng nếu thành tựu đã hoàn thành và chưa nhận.
    /// </summary>
    public static void HandleClientRequest(Player? player, Message? message)
    {
        var target = player;
        if (target is null || message is null)
        {
            return;
        }
        try
        {
            if (!IsAchievementMap(target))
            {
                return;
            }
            var reader = message.Reader;
            if (reader.Available < 1)
            {
                return;
            }
            byte index = reader.ReadByte();
            ClaimReward(target, index);
        }
        catch (Exception ex)
        {
            Log.Error("AchievementService.HandleClientRequest", ex);
        }
    }

    /// <summary>Thành tựu chỉ được nhận thưởng khi đứng ở bản đồ 47 hoặc 84.</summary>
    public static bool IsAchievementMap(Player player)
    {
        int mapId = player.Map?.MapId ?? player.MapId;
        return mapId == 47 || mapId == 84;
    }

    /// <summary>Nhận thưởng thành tựu theo vị trí nếu đủ điều kiện.</summary>
    public static bool ClaimReward(Player? player, byte index)
    {
        var target = player;
        if (target is null)
        {
            return false;
        }
        var list = EnsureAchievements(target);
        if (index >= list.Count)
        {
            return false;
        }
        var template = GetTemplate(index);
        if (template is null)
        {
            return false;
        }
        var achievement = list[index];
        bool finished = achievement.Count >= template.MaxCount;
        achievement.IsFinish = finished;
        if (!finished || achievement.IsReward)
        {
            return false;
        }
        achievement.IsReward = true;
        achievement.LastTime = JavaTime.CurrentTimeMillis();
        int reward = GetReward(template);
        if (reward > 0)
        {
            target.AddDiamondLock(reward);
        }
        SendAchievementIndex(target, index);
        SyncAchievementData(target);
        target.SaveData();
        return true;
    }

    private static List<Achievement> ParseAchievements(string? json)
    {
        var result = new List<Achievement>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return result;
            }
            int position = 0;
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (element.ValueKind == JsonValueKind.Object)
                {
                    int id = ReadInt(element, "id", -1);
                    int index = ReadInt(element, "index", id >= 0 ? id : position);
                    result.Add(new Achievement(index)
                    {
                        Id = id >= 0 ? id : index,
                        Index = index,
                        Count = ReadInt(element, "count", 0),
                        LastTime = ReadLong(element, "lastTime", 0),
                        IsReward = ReadBool(element, "isReward") || ReadBool(element, "rewarded"),
                        IsFinish = ReadBool(element, "isFinish") || ReadBool(element, "finished")
                    });
                }
                position++;
            }
        }
        catch (JsonException)
        {
            return new List<Achievement>();
        }
        return result;
    }

    private static int ReadInt(JsonElement element, string name, int fallback)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return fallback;
        }
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number;
        }
        if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out int parsed))
        {
            return parsed;
        }
        return fallback;
    }

    private static long ReadLong(JsonElement element, string name, long fallback)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return fallback;
        }
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long number))
        {
            return number;
        }
        if (value.ValueKind == JsonValueKind.String && long.TryParse(value.GetString(), out long parsed))
        {
            return parsed;
        }
        return fallback;
    }

    private static bool ReadBool(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return false;
        }
        if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return value.GetBoolean();
        }
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number != 0;
        }
        if (value.ValueKind == JsonValueKind.String)
        {
            string? text = value.GetString();
            return text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }
}
