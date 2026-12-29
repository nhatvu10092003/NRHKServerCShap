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

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    /// <summary>
    /// Áp dụng trạng thái hợp thể do máy khách gửi lên. Không gửi lại gói FUSION
    /// cho chính người gửi để tránh vòng lặp phản hồi từ máy khách.
    /// </summary>
    public void ApplyFusionFromClient(byte fusion)
    {
        if (IsBot || Zone is null)
        {
            return;
        }
        if (fusion != 1 && fusion != 4 && fusion != 5 && fusion != 6)
        {
            return;
        }
        FusionType = fusion == 6 ? 6 : fusion >= 4 ? 4 : 1;
        IsNhapThe = fusion != 1;
        UpdateSkin();
        Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
        Service.LoadPoint();
        BroadcastFusion(fusion);
        Service.UpdateBody(0, this);
        SaveData();
    }

    private void BroadcastFusion(byte fusion)
    {
        var zone = Zone;
        if (zone is null)
        {
            return;
        }
        using var ms = new Message(Command.FUSION);
        ms.Writer.WriteByte(fusion);
        ms.Writer.WriteInt(Id);
        ms.Writer.Flush();
        foreach (Player other in zone.Players.ToArray())
        {
            if (other is null || ReferenceEquals(other, this))
            {
                continue;
            }
            other.Service.SendMessage(ms);
        }
    }
}
