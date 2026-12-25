// ============================================================================
// Tệp: TileSetStore.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nạp và lưu trữ bảng chỉ mục tile (tile_set) của bản đồ để gửi cho
//            máy khách khi vào game và phục vụ xử lý va chạm bản đồ.
// ============================================================================

using System.Text.Json;

namespace NgocRongHoanKy.Game.World;

public static class TileSetStore
{
    public static int[][][] TileIndex { get; private set; } = Array.Empty<int[][]>();
    public static int[][] TileType { get; private set; } = Array.Empty<int[]>();

    public static bool HasData => TileIndex.Length > 0 && TileType.Length > 0;

    public static void LoadFromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }
            int[][][]? index = null;
            int[][]? type = null;
            if (doc.RootElement.TryGetProperty("tile_index", out var indexEl))
            {
                index = ParseIndex(indexEl);
            }
            if (doc.RootElement.TryGetProperty("tile_type", out var typeEl))
            {
                type = ParseType(typeEl);
            }
            if (index is not null && index.Length > 0)
            {
                TileIndex = index;
            }
            if (type is not null && type.Length > 0)
            {
                TileType = type;
            }
        }
        catch (JsonException)
        {
            // Bỏ qua cấu hình tile_set không hợp lệ
        }
    }

    private static int[][][] ParseIndex(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<int[][]>();
        }
        var result = new List<int[][]>();
        foreach (var groupEl in element.EnumerateArray())
        {
            var group = new List<int[]>();
            if (groupEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var itemEl in groupEl.EnumerateArray())
                {
                    var item = new List<int>();
                    if (itemEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var valueEl in itemEl.EnumerateArray())
                        {
                            item.Add(valueEl.GetInt32());
                        }
                    }
                    group.Add(item.ToArray());
                }
            }
            result.Add(group.ToArray());
        }
        return result.ToArray();
    }

    private static int[][] ParseType(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<int[]>();
        }
        var result = new List<int[]>();
        foreach (var rowEl in element.EnumerateArray())
        {
            var row = new List<int>();
            if (rowEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var valueEl in rowEl.EnumerateArray())
                {
                    row.Add(valueEl.GetInt32());
                }
            }
            result.Add(row.ToArray());
        }
        return result.ToArray();
    }
}
