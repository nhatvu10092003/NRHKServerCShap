// ============================================================================
// Tệp: ItemOption.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Biểu diễn một dòng chỉ số cộng thêm của vật phẩm (mã chỉ số và giá trị)
//            kèm hàm định dạng giá trị hiển thị theo từng loại chỉ số.
// ============================================================================

using System.Text.Json.Serialization;

namespace NgocRongHoanKy.Game.Items;

public sealed class ItemOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("param")]
    public int Param { get; set; }

    public ItemOption()
    {
    }

    public ItemOption(int id, int param)
    {
        Id = id;
        Param = param;
    }

    public ItemOption Clone() => new(Id, Param);

    public int FormatParam()
    {
        int value = Param;
        if (value > 65535)
        {
            switch (Id)
            {
                case 6: Id = 22; value /= 1000; break;
                case 7: Id = 23; value /= 1000; break;
                case 31: Id = 171; value /= 1000; break;
                case 48: Id = 2; value /= 1000; break;
            }
        }
        return value;
    }
}
