// ============================================================================
// Tệp: PlayerStateModels.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Tập hợp các mô hình trạng thái phụ của nhân vật được lưu dạng JSON:
//            cây thần, bạn bè, thành tựu, nhiệm vụ, hiệu ứng, thời gian vật phẩm.
// ============================================================================

using System.Text.Json.Serialization;
using NgocRongHoanKy.Game.Items;

namespace NgocRongHoanKy.Game.Players;

public sealed class MagicTree
{
    [JsonPropertyName("level")] public int Level { get; set; } = 1;
    [JsonPropertyName("upgrade")] public int Upgrade { get; set; }
    [JsonPropertyName("upgrade_time")] public long UpgradeTime { get; set; }
    [JsonPropertyName("last_harvest")] public long LastHarvest { get; set; }
}

public sealed class Friend
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("head")] public int Head { get; set; }
    [JsonPropertyName("body")] public int Body { get; set; }
    [JsonPropertyName("bag")] public int Bag { get; set; }
    [JsonPropertyName("leg")] public int Leg { get; set; }
    [JsonPropertyName("power")] public long Power { get; set; }
}

public sealed class Achievement
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("index")] public int Index { get; set; }
    [JsonPropertyName("count")] public int Count { get; set; }
    [JsonPropertyName("lastTime")] public long LastTime { get; set; }
    [JsonPropertyName("isFinish")] public bool IsFinish { get; set; }
    [JsonPropertyName("isReward")] public bool IsReward { get; set; }

    public Achievement()
    {
    }

    public Achievement(int id)
    {
        Id = id;
        Index = id;
    }
}

public sealed class TaskState
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("index")] public int Index { get; set; }
    [JsonPropertyName("count")] public int Count { get; set; }
    [JsonPropertyName("lastTask")] public int LastTask { get; set; }

    /// <summary>
    /// Trạng thái ban đầu của nhiệm vụ (task id 0, bước đầu tiên) khi tạo nhân vật mới
    /// hoặc khi dữ liệu task chưa lưu được.
    /// </summary>
    public static TaskState Initial { get; } = new TaskState { Id = 0, Index = 0, Count = 0, LastTask = 0 };
}

public sealed class EffectChar
{
    [JsonPropertyName("template")] public int TemplateId { get; set; }
    [JsonPropertyName("timeStart")] public long TimeStart { get; set; }
    [JsonPropertyName("timeLength")] public long TimeLength { get; set; }
    [JsonPropertyName("param")] public short Param { get; set; }
}

public sealed class ItemTime
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("quantity")] public int Quantity { get; set; }
    [JsonPropertyName("expires")] public long Expires { get; set; }
}

public sealed class Amulet
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("expires")] public long Expires { get; set; }
}
