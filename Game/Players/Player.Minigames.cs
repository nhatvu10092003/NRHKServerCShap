// ============================================================================
// Tệp: Player.Minigames.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lưu trạng thái trò chơi nhỏ và quà hệ thống của nhân vật: mức cược
//            kéo búa bao, lựa chọn ván trước và danh sách vật phẩm CMS chờ nhận.
// ============================================================================

using NgocRongHoanKy.Game.Extras;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    /// <summary>Mức cược kéo búa bao (-1 nghĩa là chưa chọn).</summary>
    public int MucCuoc { get; set; } = -1;

    /// <summary>Lựa chọn của người chơi ở ván kéo búa bao gần nhất.</summary>
    public int LastPlayerSelect { get; set; } = -1;

    /// <summary>Lựa chọn của hệ thống ở ván kéo búa bao gần nhất.</summary>
    public int LastServerSelect { get; set; } = -1;

    /// <summary>Danh sách vật phẩm CMS đang hiển thị cho nhân vật.</summary>
    public List<ItemCmsEntry> ItemsCms { get; set; } = new();

    /// <summary>Mốc thời gian thao tác nhận vật phẩm CMS gần nhất (mili-giây).</summary>
    public long LastActionCms { get; set; }

    /// <summary>Mã mẫu NPC đang mở cửa hàng vật phẩm CMS.</summary>
    public int CmsNpcTemplateId { get; set; }

    /// <summary>Ảnh đại diện của NPC đang mở cửa hàng vật phẩm CMS.</summary>
    public short CmsNpcAvatar { get; set; }
}
