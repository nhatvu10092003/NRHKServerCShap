// ============================================================================
// Tệp: NuocMiaEventService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sự kiện nước mía: pha chế nước mía size M/XXL từ nguyên liệu và
//            mở nước mía để nhận vật phẩm thưởng ngẫu nhiên.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

/// <summary>Nghiệp vụ sự kiện nước mía.</summary>
public static class NuocMiaEventService
{
    /// <summary>Pha chế nước mía loại 1 (size M) hoặc loại 2 (size XXL).</summary>
    public static void Combine(Player player, byte type)
    {
        if (player is null)
        {
            return;
        }
        if (player.GetCountEmptyBag() == 0)
        {
            player.Service.DialogMessage("Hành trang đã đầy");
            return;
        }
        Item? da = player.GetItemInBag(ItemNames.DA_LANH);
        Item? mia = player.GetItemInBag(ItemNames.KHUC_MIA);
        Item? tac = player.GetItemInBag(ItemNames.TRAI_TAC);
        Item? thoivang = player.GetItemInBag(ItemNames.THOI_VANG);
        if (type == 1)
        {
            if (da is null || mia is null || tac is null ||
                da.Quantity < 1 || mia.Quantity < 5 || tac.Quantity < 1 ||
                player.Gold < 200_000_000L)
            {
                player.Service.SendThongBao("Bạn không đủ nguyên liệu");
                return;
            }
            player.RemoveItem(da.IndexUI, 1);
            player.RemoveItem(mia.IndexUI, 5);
            player.RemoveItem(tac.IndexUI, 1);
            player.SubGold(200_000_000L);
            var item = new Item((short)ItemNames.NUOC_MIA_SIZE_M);
            item.SetDefaultOptions();
            player.AddItem(item);
            player.Service.SendThongBao("Bạn nhận được " + item.Template.Name);
        }
        else if (type == 2)
        {
            if (da is null || mia is null || tac is null || thoivang is null ||
                da.Quantity < 5 || mia.Quantity < 10 || tac.Quantity < 3 || thoivang.Quantity < 5)
            {
                player.Service.SendThongBao("Bạn không đủ nguyên liệu");
                return;
            }
            player.RemoveItem(da.IndexUI, 5);
            player.RemoveItem(mia.IndexUI, 10);
            player.RemoveItem(tac.IndexUI, 3);
            player.RemoveItem(thoivang.IndexUI, 5);
            var item = new Item((short)ItemNames.NUOC_MIA_SIZE_XXL);
            item.SetDefaultOptions();
            player.AddItem(item);
            player.Service.SendThongBao("Bạn nhận được " + item.Template.Name);
        }
    }

    /// <summary>Xử lý dùng nước mía size M hoặc XXL; trả về true nếu vật phẩm thuộc sự kiện.</summary>
    public static bool UseItem(Player player, Item item)
    {
        if (player is null || item is null)
        {
            return false;
        }
        if (player.GetCountEmptyBag() == 0)
        {
            return false;
        }
        if (item.Id == ItemNames.NUOC_MIA_SIZE_M)
        {
            player.RemoveItem(item.IndexUI, 1);
            OpenM(player);
            return true;
        }
        if (item.Id == ItemNames.NUOC_MIA_SIZE_XXL)
        {
            player.RemoveItem(item.IndexUI, 1);
            OpenXXL(player);
            return true;
        }
        return false;
    }

    private static void OpenM(Player p)
    {
        if (p.GetCountEmptyBag() == 0)
        {
            p.Service.DialogMessage("Hành trang đã đầy");
            return;
        }
        int r = Utils.Utils.NextInt(100);
        Item reward;
        if (r < 10)
        {
            reward = new Item((short)ItemNames.CAI_TRANG_1);
            reward.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(30, 36)));
            reward.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(30, 36)));
            reward.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(30, 36)));
            if (!Utils.Utils.IsTrue(10, 100))
            {
                reward.AddItemOption(new ItemOption(93, 1));
            }
        }
        else if (r < 20)
        {
            int[] ct = { 876, 877, 875 };
            reward = new Item((short)ct[Math.Clamp((int)p.Gender, 0, 2)]);
            reward.SetDefaultOptions();
            if (!Utils.Utils.IsTrue(10, 100))
            {
                reward.AddItemOption(new ItemOption(93, 1));
            }
        }
        else if (r < 40)
        {
            reward = new Item((short)ItemNames.VAT_PHAM_KHANG_XINBATO);
        }
        else if (r < 50)
        {
            int[] arr = { 381, 382, 383, 384, 385 };
            reward = new Item((short)arr[Utils.Utils.NextInt(arr.Length)]);
            reward.SetDefaultOptions();
        }
        else if (r < 70)
        {
            reward = new Item((short)Utils.Utils.NextInt(ItemNames.NGOC_RONG_4_SAO, ItemNames.NGOC_RONG_7_SAO + 1));
            reward.SetDefaultOptions();
        }
        else if (r < 80)
        {
            reward = new Item((short)ItemNames.NUOC_GIAI_KHAT);
        }
        else if (r < 90)
        {
            reward = new Item((short)ItemNames.DEO_LUNG_SUNG_CA_MAP);
            reward.AddItemOption(new ItemOption(14, 10));
            reward.AddItemOption(new ItemOption(95, 10));
            reward.AddItemOption(new ItemOption(96, 10));
            if (!Utils.Utils.IsTrue(5, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.IsTrue(1, 3) ? 3 : 1));
            }
        }
        else
        {
            reward = new Item((short)ItemNames.DEO_LUNG_SUNG_CA_MAP);
            reward.AddItemOption(new ItemOption(101, 20));
            reward.AddItemOption(new ItemOption(95, 10));
            reward.AddItemOption(new ItemOption(96, 10));
            if (!Utils.Utils.IsTrue(5, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.IsTrue(1, 3) ? 3 : 1));
            }
        }
        p.AddItem(reward);
        p.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    private static void OpenXXL(Player p)
    {
        if (p.GetCountEmptyBag() == 0)
        {
            p.Service.DialogMessage("Hành trang đã đầy");
            return;
        }
        int r = Utils.Utils.NextInt(100);
        Item reward;
        if (r < 10)
        {
            reward = new Item((short)ItemNames.NUOC_MIA_SAU_RIENG);
        }
        else if (r < 20)
        {
            reward = new Item((short)ItemNames.NUOC_MIA_THOM);
        }
        else if (r < 30)
        {
            reward = new Item((short)ItemNames.NUOC_MIA_KHONG_LO);
        }
        else if (r < 40)
        {
            reward = new Item((short)ItemNames.NUOC_MIA_XOAI);
        }
        else if (r < 50)
        {
            reward = new Item((short)ItemNames.NUOC_MIA_TAC);
        }
        else if (r < 60)
        {
            int[] arr = { 1021, 1022, 1023 };
            reward = new Item((short)arr[Utils.Utils.NextInt(arr.Length)]);
            reward.SetDefaultOptions();
        }
        else if (r < 90)
        {
            reward = new Item((short)ItemNames.THU_CUOI_PHUONG_HOANG);
            reward.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(4, 9)));
            reward.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(4, 9)));
            reward.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(4, 9)));
            if (r >= 75)
            {
                reward.AddItemOption(new ItemOption(5, 5));
            }
            if (!Utils.Utils.IsTrue(5, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.IsTrue(1, 3) ? 3 : 1));
            }
        }
        else
        {
            reward = new Item((short)ItemNames.NGOC_RONG_3_SAO);
            reward.SetDefaultOptions();
        }
        p.AddItem(reward);
        p.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }
}
