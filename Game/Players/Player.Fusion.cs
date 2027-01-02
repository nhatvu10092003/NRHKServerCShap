// ============================================================================
// Tệp: Player.Fusion.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý trạng thái nhập thế/hợp thể của nhân vật (FUSION): kiểm tra
//            loại hợp thể, cập nhật ngoại hình, chỉ số, đồng bộ cho người xung
//            quanh và lưu dữ liệu nhân vật.
// ============================================================================

using NgocRongHoanKy.Game.Extras;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    /// <summary>Thực hiện hợp thể/tách hợp thể theo khuôn mẫu Player.fusion của máy chủ gốc.</summary>
    public void Fusion(byte type)
    {
        if (IsBot || IsDisciple)
        {
            return;
        }
        if (type is 4 or 6 && MyDisciple is null)
        {
            return;
        }
        DiscipleBotService.Fusion(this, type);
        SaveData();
    }

    /// <summary>
    /// Áp dụng yêu cầu hợp thể do máy khách gửi lên sau khi kiểm tra trạng thái hiện tại.
    /// </summary>
    public void ApplyFusionFromClient(byte fusion)
    {
        if (IsBot || Zone is null)
        {
            return;
        }
        if (fusion is not (1 or 4 or 5 or 6))
        {
            return;
        }
        if (fusion is 4 or 6 && (IsNhapThe || MyDisciple is null))
        {
            return;
        }
        if (fusion == 1 && !IsNhapThe)
        {
            return;
        }
        Fusion(fusion);
    }
}
