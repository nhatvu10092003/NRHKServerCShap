// ============================================================================
// Tệp: Player.DragonBall.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Trạng thái mang Ngọc Rồng Sao Đen / Ngọc Rồng Namek trên người, hệ số
//            phù hộ tại hành tinh Ngọc Rồng Sao Đen và việc thả ngọc khi rời khu.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    /// <summary>Ngọc Rồng đang mang trên người (Ngọc Rồng Sao Đen hoặc Ngọc Rồng Namek).</summary>
    public Item? ItemLoot { get; set; }

    /// <summary>Hệ số phù hộ HP/KI nhận tại NPC Ngọc Rồng trong hành tinh Ngọc Rồng Sao Đen.</summary>
    public int PhuX { get; set; }

    /// <summary>Thời điểm nhặt Ngọc Rồng Namek gần nhất, dùng cho thời gian chờ đổi khu vực/bản đồ.</summary>
    public long LastTimePickUpDragonBallNamec { get; set; }

    public static bool IsDragonBallNamecId(int itemId)
        => itemId is >= ItemNames.NGOC_RONG_NAMEK_1_SAO and <= ItemNames.NGOC_RONG_NAMEK_7_SAO;

    public static bool IsBlackDragonBallId(int itemId)
        => itemId is >= ItemNames.NGOC_RONG_1_SAO_DEN and <= ItemNames.NGOC_RONG_7_SAO_DEN;

    /// <summary>Thả Ngọc Rồng đang mang: Ngọc Rồng Namek rơi xuống đất, Ngọc Rồng Sao Đen được khu vực xử lý.</summary>
    public void DropItemLoot()
    {
        Item? itemLoot = ItemLoot;
        if (itemLoot is null)
        {
            return;
        }
        if (IsDragonBallNamecId(itemLoot.Id) && Zone is not null)
        {
            TypePk = 0;
            LastTimePickUpDragonBallNamec = 0;
            CallDragonService.NotifyNamekDragonBallDropped();
            NamekDragonBallId = -1;
            CallDragonService.RegisterNamekDragonBallDrop(this, itemLoot.Id);
            var itemMap = new ItemMapRuntime(Zone.NextItemMapId())
            {
                Item = new Item((short)itemLoot.Id),
                ThrowTime = JavaTime.CurrentTimeMillis(),
                IsPickedUp = false,
                PlayerId = -1,
                IsDragonBallNamec = true
            };
            switch (Zone.MapId)
            {
                case 8:
                    itemMap.X = 553;
                    itemMap.Y = 288;
                    break;
                case 9:
                    itemMap.X = 634;
                    itemMap.Y = 432;
                    break;
                case 10:
                    itemMap.X = 711;
                    itemMap.Y = 288;
                    break;
                case 11:
                    itemMap.X = 1078;
                    itemMap.Y = 336;
                    break;
                case 12:
                    itemMap.X = 1300;
                    itemMap.Y = 288;
                    break;
                case 13:
                    itemMap.X = 323;
                    itemMap.Y = 432;
                    break;
                case 31:
                    itemMap.X = 606;
                    itemMap.Y = 312;
                    break;
                case 32:
                    itemMap.X = 650;
                    itemMap.Y = 360;
                    break;
                case 33:
                    itemMap.X = 1325;
                    itemMap.Y = 360;
                    break;
                case 43:
                    itemMap.X = 315;
                    itemMap.Y = 432;
                    break;
                case 34:
                case 7:
                    itemMap.X = 643;
                    itemMap.Y = 432;
                    break;
                default:
                    itemMap.X = X;
                    itemMap.Y = Y;
                    break;
            }
            Zone.AddItemMap(itemMap);
            Zone.BroadcastItemMapAdd(itemMap);
        }
        ItemLoot = null;
        UpdateBag();
    }
}
