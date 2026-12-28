// ============================================================================
// Tệp: ItemMapRuntime.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Biểu diễn một vật phẩm đang nằm trên mặt đất trong khu vực (khuôn mẫu
//            ItemMap của máy chủ gốc): vị trí, chủ sở hữu, thời điểm ném và trạng thái nhặt.
// ============================================================================

using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.World;

public sealed class ItemMapRuntime
{
    /// <summary>Khóa bảo vệ trạng thái nhặt của vật phẩm (tương đương ReentrantLock bên máy chủ gốc).</summary>
    public readonly object Sync = new();

    public int Id { get; set; }
    public Item Item { get; set; } = new();
    public short X { get; set; }
    public short Y { get; set; }

    /// <summary>Bán kính hiển thị đặc biệt, chỉ ghi vào gói tin khi PlayerId == -2.</summary>
    public short R { get; set; }

    /// <summary>Mã nhân vật được phép nhặt trước (thời gian khóa 10 giây); -1 là của chung.</summary>
    public int PlayerId { get; set; } = -1;

    /// <summary>Chủ sở hữu vật phẩm vệ tinh (khuôn mẫu ItemMap.owner).</summary>
    public Player? Owner { get; set; }

    public bool IsPickedUp { get; set; }
    public bool IsDragonBallNamec { get; set; }
    public bool IsBarrack { get; set; }
    public long ThrowTime { get; set; } = JavaTime.CurrentTimeMillis();
    public bool IsThrowFromMob { get; set; }
    public bool KillerIsHuman { get; set; }
    public int MobLevel { get; set; }
    public int CountDown { get; set; }

    public ItemMapRuntime(int id)
    {
        Id = id;
        IsPickedUp = false;
        ThrowTime = JavaTime.CurrentTimeMillis();
    }
}
