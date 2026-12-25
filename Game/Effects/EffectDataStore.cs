// ============================================================================
// Tệp: EffectDataStore.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nạp dữ liệu hiệu ứng từ bảng nr_effect_data và đóng gói thành dạng
//            nhị phân (ảnh, khung hình, thứ tự chạy) để gửi cho máy khách.
// ============================================================================

using System.Collections.Concurrent;
using System.Text.Json;
using NgocRongHoanKy.Database;

namespace NgocRongHoanKy.Game.Effects;

public static class EffectDataStore
{
    private static readonly ConcurrentDictionary<int, byte[]> Cache = new();

    public static byte[]? GetData(int id)
    {
        if (Cache.TryGetValue(id, out var cached))
        {
            return cached;
        }
        try
        {
            var row = Database.Database.QueryFirst(
                "SELECT `image`, `frame`, `run` FROM nr_effect_data WHERE `id` = @id LIMIT 1",
                Database.Database.Param("@id", id));
            if (row is null)
            {
                return null;
            }
            string? imageJson = row.GetValueOrDefault("image") as string;
            string? frameJson = row.GetValueOrDefault("frame") as string;
            string? runJson = row.GetValueOrDefault("run") as string;
            byte[] data = BuildPayload(imageJson, frameJson, runJson);
            Cache[id] = data;
            return data;
        }
        catch (Exception ex)
        {
            Utils.Log.Error("EffectDataStore.GetData", ex);
            return null;
        }
    }

    private static byte[] BuildPayload(string? imageJson, string? frameJson, string? runJson)
    {
        using var stream = new MemoryStream();
        void WriteByte(int value)
        {
            stream.WriteByte((byte)value);
        }
        void WriteShort(int value)
        {
            stream.WriteByte((byte)((value >> 8) & 0xFF));
            stream.WriteByte((byte)(value & 0xFF));
        }

        using var imagesDoc = string.IsNullOrWhiteSpace(imageJson) ? null : JsonDocument.Parse(imageJson);
        using var framesDoc = string.IsNullOrWhiteSpace(frameJson) ? null : JsonDocument.Parse(frameJson);
        using var runDoc = string.IsNullOrWhiteSpace(runJson) ? null : JsonDocument.Parse(runJson);

        int imageCount = imagesDoc is not null && imagesDoc.RootElement.ValueKind == JsonValueKind.Array
            ? imagesDoc.RootElement.GetArrayLength()
            : 0;
        WriteByte(imageCount);
        if (imagesDoc is not null && imagesDoc.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var img in imagesDoc.RootElement.EnumerateArray())
            {
                WriteByte(GetInt(img, "id"));
                WriteByte(GetInt(img, "x"));
                WriteByte(GetInt(img, "y"));
                WriteByte(GetInt(img, "w"));
                WriteByte(GetInt(img, "h"));
            }
        }

        int frameCount = framesDoc is not null && framesDoc.RootElement.ValueKind == JsonValueKind.Array
            ? framesDoc.RootElement.GetArrayLength()
            : 0;
        WriteShort(frameCount);
        if (framesDoc is not null && framesDoc.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var frame in framesDoc.RootElement.EnumerateArray())
            {
                int partCount = frame.ValueKind == JsonValueKind.Array ? frame.GetArrayLength() : 0;
                WriteByte(partCount);
                if (frame.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }
                foreach (var part in frame.EnumerateArray())
                {
                    WriteShort(GetInt(part, "dx"));
                    WriteShort(GetInt(part, "dy"));
                    WriteByte(GetInt(part, "image_id"));
                }
            }
        }

        int runCount = runDoc is not null && runDoc.RootElement.ValueKind == JsonValueKind.Array
            ? runDoc.RootElement.GetArrayLength()
            : 0;
        WriteShort(runCount);
        if (runDoc is not null && runDoc.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in runDoc.RootElement.EnumerateArray())
            {
                WriteShort(item.ValueKind == JsonValueKind.Number ? item.GetInt32() : 0);
            }
        }

        stream.Flush();
        return stream.ToArray();
    }

    private static int GetInt(JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.Number)
        {
            return value.GetInt32();
        }
        return 0;
    }
}
