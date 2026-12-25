// ============================================================================
// Tệp: Item.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Biểu diễn một vật phẩm cụ thể trong hành trang hoặc rương, hỗ trợ đọc
//            và ghi JSON, tính chỉ số cộng thêm, nhân bản và định dạng mô tả.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.Items;

public sealed class Item
{
    public const int TypePetTheo = 18;
    public const int TypePetBay = 19;
    public const int TypePetBayBac1 = 21;
    public const int TypePetBayBac2 = 38;
    public const int TypeDanhHieu = 17;
    public const int TypeNgocBoi = 26;
    public const int TypeHaoQuang = 35;

    public short Id { get; set; }
    public ItemTemplate Template { get; set; } = new();
    public int IndexUI { get; set; }
    public int Quantity { get; set; } = 1;
    public bool IsLock { get; set; }
    public int Level { get; set; }
    public long Expires { get; set; } = -1;
    public int SaleCoin { get; set; }
    public int Color { get; set; }
    public int Verify { get; set; }
    public int Status { get; set; }
    public List<ItemOption> ItemOptions { get; set; } = new();
    public int Type { get; set; }
    public string Info { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    public Item()
    {
    }

    public Item(short id)
    {
        Id = id;
        Template = ServerData.Current?.GetItemTemplate(id) ?? new ItemTemplate { Id = id };
        Type = Template.Type;
    }

    public Item Clone()
    {
        var clone = new Item
        {
            Id = Id,
            Template = Template,
            IndexUI = IndexUI,
            Quantity = Quantity,
            IsLock = IsLock,
            Level = Level,
            Expires = Expires,
            SaleCoin = SaleCoin,
            Color = Color,
            Verify = Verify,
            Status = Status,
            Type = Type,
            Info = Info,
            Content = Content
        };
        foreach (var option in ItemOptions)
        {
            clone.ItemOptions.Add(option.Clone());
        }
        return clone;
    }

    public void SetDefaultOptions()
    {
        ItemOptions.Clear();
        if (Template.Options.Count > 0)
        {
            foreach (var option in Template.Options)
            {
                ItemOptions.Add(new ItemOption(option.Id, option.Param));
            }
            return;
        }
        ItemOptions.Add(new ItemOption(0, 0));
    }

    public void AddItemOption(ItemOption option) => ItemOptions.Add(option);

    public bool IsNull() => Id == 0 && Template.Id == 0 && Quantity <= 0 && ItemOptions.Count == 0;

    /// <summary>Trang bị chỉ dùng được khi nhân vật đã nhập thế (tùy chọn 38).</summary>
    public bool IsNhapThe => ItemOptions.Any(option => option.Id == 38);

    public int GetOptionParam(int optionId)
    {
        int total = 0;
        foreach (var option in ItemOptions)
        {
            if (option.Id == optionId)
            {
                total += option.Param;
            }
        }
        return total;
    }

    public static Item FromJson(JsonElement element)
    {
        var item = new Item();
        item.Load(element);
        return item;
    }

    public void Load(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Undefined || element.ValueKind == JsonValueKind.Null)
        {
            return;
        }
        if (element.TryGetProperty("id", out var idEl))
        {
            Id = (short)idEl.GetInt32();
        }
        Template = ServerData.Current?.GetItemTemplate(Id) ?? new ItemTemplate { Id = Id };
        Type = Template.Type;
        IndexUI = GetInt(element, "index");
        Quantity = GetInt(element, "quantity", 1);
        if (element.TryGetProperty("is_lock", out var lockEl) && lockEl.ValueKind == JsonValueKind.True)
        {
            IsLock = true;
        }
        if (element.TryGetProperty("lock", out var lockNum) && lockNum.ValueKind == JsonValueKind.Number)
        {
            IsLock = lockNum.GetInt32() != 0;
        }
        Level = GetInt(element, "level");
        if (element.TryGetProperty("expires", out var expEl) && expEl.ValueKind == JsonValueKind.Number)
        {
            Expires = expEl.GetInt64();
        }
        SaleCoin = GetInt(element, "saleCoin");
        Color = GetInt(element, "color");
        Verify = GetInt(element, "verify");
        Status = GetInt(element, "status");
        ItemOptions.Clear();
        if (element.TryGetProperty("options", out var optionsEl) && optionsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var optionEl in optionsEl.EnumerateArray())
            {
                int optionId = GetInt(optionEl, "id");
                int param = GetInt(optionEl, "param");
                ItemOptions.Add(new ItemOption(optionId, param));
            }
        }
        int maxQuantity = DragonBallServer.Current?.Config.Game.ItemQuantityMax ?? 1000000;
        if (Quantity > maxQuantity)
        {
            Quantity = maxQuantity;
        }
        if (Quantity <= 0)
        {
            Quantity = 1;
        }
        if (!Template.IsUpToUp())
        {
            Quantity = 1;
        }
    }

    private static int GetInt(JsonElement element, string name, int fallback = 0)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return fallback;
        }
        if (element.TryGetProperty(name, out var value))
        {
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            {
                return number;
            }
        }
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                if (property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var number))
                {
                    return number;
                }
                break;
            }
        }
        return fallback;
    }
}

public sealed class ItemJsonDto
{
    [JsonPropertyName("index")]
    public int IndexUI { get; set; }

    [JsonPropertyName("id")]
    public short Id { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [JsonPropertyName("options")]
    public List<ItemOption> Options { get; set; } = new();
}

/// <summary>Bộ chuyển đổi danh sách vật phẩm giữa JSON và đối tượng.</summary>
public static class ItemJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public static List<Item> ParseArray(string? json)
    {
        var items = new List<Item>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return items;
        }
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return items;
        }
        foreach (var element in document.RootElement.EnumerateArray())
        {
            items.Add(Item.FromJson(element));
        }
        return items;
    }

    public static string ToJson(IEnumerable<Item> items)
    {
        var list = new List<ItemJsonDto>();
        foreach (var item in items)
        {
            if (item.IsNull())
            {
                list.Add(new ItemJsonDto { IndexUI = item.IndexUI, Id = 0 });
                continue;
            }
            list.Add(new ItemJsonDto
            {
                IndexUI = item.IndexUI,
                Id = item.Id,
                Quantity = item.Quantity,
                Options = item.ItemOptions.Select(o => new ItemOption(o.Id, o.Param)).ToList()
            });
        }
        return JsonSerializer.Serialize(list, Options);
    }
}
