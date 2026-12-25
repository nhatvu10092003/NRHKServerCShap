// ============================================================================
// Tệp: CollectionModels.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mô hình dữ liệu sổ sưu tầm thẻ: mẫu thẻ đọc từ bảng nr_collection_book
//            (kèm danh sách chỉ số và mốc kích hoạt) và trạng thái thẻ của nhân vật.
// ============================================================================

using System.Text.Json.Serialization;

namespace NgocRongHoanKy.Game.Achievements;

/// <summary>Một dòng chỉ số của mẫu thẻ sưu tầm kèm mốc kích hoạt theo cấp thẻ.</summary>
public sealed class CardOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("param")]
    public int Param { get; set; }

    [JsonPropertyName("active_card")]
    public byte ActiveCard { get; set; }
}

/// <summary>Mẫu thẻ sưu tầm tương ứng một dòng trong bảng nr_collection_book.</summary>
public sealed class CardTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public short Icon { get; set; }
    public byte Rank { get; set; }
    public byte MaxAmount { get; set; }
    public byte Type { get; set; }
    public short TemplateId { get; set; }
    public short Head { get; set; } = -1;
    public short Body { get; set; } = -1;
    public short Leg { get; set; } = -1;
    public short Bag { get; set; } = -1;
    public short Aura { get; set; } = -1;
    public List<CardOption> Options { get; set; } = new();
}

/// <summary>Trạng thái một thẻ sưu tầm của nhân vật, lưu trong cột collection_book dạng JSON.</summary>
public sealed class CollectionCardState
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("amount")]
    public int Amount { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("use")]
    public bool IsUse { get; set; }
}
