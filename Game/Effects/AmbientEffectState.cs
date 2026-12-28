// ============================================================================
// Tệp: AmbientEffectState.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lưu hiệu ứng môi trường tạm thời trên nhân vật (Xinbatô, Bui Bui,
//            Bunma, Mi Nương) và quy đổi hiệu ứng đó thành chỉ số cộng dồn.
// ============================================================================

namespace NgocRongHoanKy.Game.Effects;

public sealed class AmbientEffectState
{
    public int Id { get; set; }
    public int Param { get; set; }
    public long Maintain { get; set; }
    public long Time { get; set; }

    public AmbientEffectState(int id, int param, long maintain)
    {
        Id = id;
        Param = param;
        Maintain = maintain;
        Time = Utils.JavaTime.CurrentTimeMillis();
    }

    /// <summary>Quy đổi hiệu ứng môi trường thành cặp mã chỉ số và giá trị cộng dồn.</summary>
    public int[] GetItemOption()
    {
        int optionId = Id;
        int optionParam = Param;
        switch (Id)
        {
            case 24:
                optionId = 16;
                break;
            case 111:
                optionParam = 80;
                break;
            case 117:
                optionId = 50;
                break;
        }
        return new[] { optionId, optionParam };
    }
}
