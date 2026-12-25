// ============================================================================
// Tệp: ShopRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Đọc cấu hình cửa hàng từ bảng nr_others (khóa 'shop') cùng dữ liệu
//            vật phẩm của từng bảng nr_shop_* / nr_salon trong cơ sở dữ liệu.
// ============================================================================

using System.Text.Json;
using System.Text.RegularExpressions;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Models;

namespace NgocRongHoanKy.Repositories;

/// <summary>Một dòng vật phẩm trong bảng cửa hàng.</summary>
public sealed class ShopItemRecord
{
    public short ItemId { get; set; }
    public int Tab { get; set; }
    public long BuyGold { get; set; }
    public int BuyGem { get; set; }
    public short IconSpec { get; set; }
    public int BuySpec { get; set; }
    public bool IsNew { get; set; }
    public bool IsPreview { get; set; }
    public int Expired { get; set; } = -1;
    public List<ItemOption> Options { get; set; } = new();
}

/// <summary>Một thẻ trong cửa hàng (tên hiển thị và kiểu lọc theo hành tinh).</summary>
public sealed class ShopTabDefinition
{
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }
}

/// <summary>Định nghĩa một cửa hàng theo cấu hình JSON của bảng nr_others.</summary>
public sealed class ShopDefinition
{
    public string Table { get; set; } = string.Empty;
    public int NpcId { get; set; }
    public int TypeShop { get; set; }
    public bool CanBuyMore { get; set; } = true;
    public List<ShopTabDefinition> Tabs { get; set; } = new();
}

public sealed class ShopRepository
{
    private static readonly Regex TableNameRegex = new("^[A-Za-z0-9_]+$", RegexOptions.Compiled);

    /// <summary>Đọc danh sách định nghĩa cửa hàng từ nr_others với khóa 'shop'.</summary>
    public List<ShopDefinition> LoadDefinitions()
    {
        var result = new List<ShopDefinition>();
        string? json = new GameDataRepository().LoadOtherValue("shop");
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return result;
            }
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                var def = new ShopDefinition
                {
                    Table = GetString(el, "table"),
                    NpcId = GetInt(el, "npc"),
                    TypeShop = GetInt(el, "type"),
                    CanBuyMore = GetBool(el, "buyMore", true)
                };
                if (el.TryGetProperty("tabs", out var tabsEl) && tabsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var tabEl in tabsEl.EnumerateArray())
                    {
                        def.Tabs.Add(new ShopTabDefinition
                        {
                            Name = GetString(tabEl, "name"),
                            Type = GetInt(tabEl, "type")
                        });
                    }
                }
                if (!string.IsNullOrWhiteSpace(def.Table))
                {
                    result.Add(def);
                }
            }
        }
        catch (JsonException)
        {
            // Cấu hình cửa hàng lỗi định dạng: bỏ qua, hệ thống sẽ báo chưa hỗ trợ
        }
        return result;
    }

    /// <summary>Đọc toàn bộ vật phẩm của một bảng cửa hàng theo thứ tự tab, id giảm dần.</summary>
    public List<ShopItemRecord> LoadItems(string table, int typeShop)
    {
        var result = new List<ShopItemRecord>();
        if (string.IsNullOrWhiteSpace(table) || !TableNameRegex.IsMatch(table))
        {
            return result;
        }
        var rows = Database.Database.Query($"SELECT * FROM `{table}` ORDER BY tab ASC, id DESC");
        foreach (var row in rows)
        {
            try
            {
                var record = new ShopItemRecord
                {
                    ItemId = (short)UserData.ToInt(row.GetValueOrDefault("item_id")),
                    Tab = UserData.ToInt(row.GetValueOrDefault("tab")),
                    IsNew = UserData.ToInt(row.GetValueOrDefault("new")) != 0,
                    IsPreview = UserData.ToInt(row.GetValueOrDefault("preview")) != 0,
                    Expired = row.ContainsKey("expired") ? UserData.ToInt(row.GetValueOrDefault("expired")) : -1
                };
                if (typeShop == 0)
                {
                    record.BuyGold = UserData.ToLong(row.GetValueOrDefault("buy_gold"));
                    record.BuyGem = UserData.ToInt(row.GetValueOrDefault("buy_gem"));
                }
                if (typeShop == 3)
                {
                    record.IconSpec = (short)UserData.ToInt(row.GetValueOrDefault("icon_special"));
                    record.BuySpec = UserData.ToInt(row.GetValueOrDefault("buy_special"));
                }
                string? optionsJson = row.GetValueOrDefault("options") as string;
                if (!string.IsNullOrWhiteSpace(optionsJson))
                {
                    using var doc = JsonDocument.Parse(optionsJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var optEl in doc.RootElement.EnumerateArray())
                        {
                            record.Options.Add(new ItemOption(GetInt(optEl, "id"), GetInt(optEl, "param")));
                        }
                    }
                }
                result.Add(record);
            }
            catch (JsonException)
            {
                // Bỏ qua dòng có options lỗi
            }
        }
        return result;
    }

    private static string GetString(JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? string.Empty;
        }
        return string.Empty;
    }

    private static int GetInt(JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number;
        }
        return 0;
    }

    private static bool GetBool(JsonElement el, string name, bool fallback)
    {
        if (el.TryGetProperty(name, out var value))
        {
            if (value.ValueKind == JsonValueKind.True)
            {
                return true;
            }
            if (value.ValueKind == JsonValueKind.False)
            {
                return false;
            }
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
            {
                return number != 0;
            }
        }
        return fallback;
    }
}
