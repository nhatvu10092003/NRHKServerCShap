// ============================================================================
// Tệp: DaNangCapEventService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sự kiện Đa Năng Cấp: đổi 99 bình nước mỗi loại cùng 500 triệu vàng
//            lấy vàng, vật phẩm 2199 hoặc 2200 theo tỉ lệ.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Events;

public static class DaNangCapEventService
{
    public static void Exchange(Player player)
    {
        if (player is null)
        {
            return;
        }
        var service = player.Service;
        if (player.GetCountEmptyBag() == 0)
        {
            service.DialogMessage("Hành trang đã đầy");
            return;
        }
        Item? xanhLam = player.GetItemInBag(ItemNames.DANANG_BINH_NUOC_XANH_LAM);
        Item? xanhLuc = player.GetItemInBag(ItemNames.DANANG_BINH_NUOC_XANH_LUC);
        Item? doItem = player.GetItemInBag(ItemNames.DANANG_BINH_NUOC_DO);
        if (xanhLam is null || xanhLuc is null || xanhLam.Quantity < 99 || xanhLuc.Quantity < 99
            || doItem is null || doItem.Quantity < 99)
        {
            service.SendThongBao("Bạn không đủ vật phẩm sự kiện");
            service.DialogMessage("Cần có x99 Bình nước xanh lam,xanh lục,đỏ");
            return;
        }
        if (player.Gold < 500_000_000)
        {
            service.SendThongBao("Cần có 500tr vàng để đổi");
            return;
        }
        player.RemoveItem(xanhLam.IndexUI, 99);
        player.RemoveItem(xanhLuc.IndexUI, 99);
        player.RemoveItem(doItem.IndexUI, 99);
        player.SubGold(500_000_000);
        int percent = Utils.Utils.NextInt(100);
        if (percent < 50)
        {
            long random2 = Utils.Utils.GetParamByRandom(1, 25);
            long gold = random2 * 50_000_000L;
            player.AddGold(gold);
            service.SendThongBao("Bạn nhận được " + Utils.Utils.CurrencyFormat(gold) + " vàng");
        }
        else
        {
            var item = new Item((short)(percent < 85 ? 2199 : 2200));
            player.AddItem(item);
            service.SendThongBao("Bạn nhận được " + item.Template.Name);
        }
    }
}
