// ============================================================================
// Tệp: SummerBeachEventService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sự kiện Bãi biển ngày hè: mở danh sách điểm đến sự kiện khi dùng
//            Capsule VIP Pro và giới hạn theo Ngọc Rồng Namek/trạng thái khống chế.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Events;

public static class SummerBeachEventService
{
    public static bool UseItem(Player player, Item? item)
    {
        if (player is null || item is null)
        {
            return false;
        }
        if (item.Template.Id != ItemNames.CAPSULE_VIPPRO)
        {
            return false;
        }
        if (player.ItemLoot is not null && Player.IsDragonBallNamecId(player.ItemLoot.Id))
        {
            player.Service.ServerMessage2("Không thể sử dụng capsule khi đang mang Ngọc Rồng Namek!");
            return true;
        }
        if (player.Zone?.Map?.IsBlackDragonBall() == true && player.ItemLoot is not null)
        {
            player.Service.SendThongBao("Không thể thực hiện");
            return true;
        }
        if (player.IsFreeze || player.IsSleep || player.IsHeld || player.IsStone || player.IsBlind)
        {
            player.Service.SendThongBao("Không thể thực hiện");
            return true;
        }

        var list = ItemUseService.BuildDefaultMapTransport(player);
        AddIf(player, list, MapNames.BAI_BIEN_NGAY_HE, "Bãi biển");
        AddIf(player, list, MapNames.VO_DAI_XEN_BO_HUNG, "Võ đài Siêu Bọ Hung");
        AddIf(player, list, MapNames.HANG_BANG, "Hang Băng");
        player.ListMapTransport = list;
        player.TransportCmd = 0;
        player.Service.MapTransport(list.Select(x => (x.Name, x.Planet)).ToList());
        return true;
    }

    private static void AddIf(Player player, List<MapTransportInfo> list, int mapId, string name)
    {
        if (!player.CheckCanEnter(mapId) || list.Any(x => x.MapId == mapId))
        {
            return;
        }
        list.Add(new MapTransportInfo { MapId = mapId, Name = name, Planet = "Sự kiện" });
    }
}
