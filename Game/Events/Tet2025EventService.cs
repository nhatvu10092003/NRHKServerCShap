// ============================================================================
// Tệp: Tet2025EventService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sự kiện Tết 2025: đổi hộp quà, mở hộp quà thường/VIP/cao cấp,
//            mở lì xì và vòng quay Tết bằng thỏi vàng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Events;

public static class Tet2025EventService
{
    private static readonly int[] OptionIds = { 221, 197, 196 };
    private static readonly int[] OtherRewards = { 555, 556, 557, 558, 559, 563, 567 };

    private static readonly (int Weight, int ItemId)[] WheelEntries =
    {
        (100, 17), (100, 18), (100, 19), (100, 20),
        (100, 220), (100, 221), (100, 222), (100, 223), (100, 224),
        (100, 381), (100, 382), (100, 383), (100, 384),
        (100, 717), (100, 2143), (100, 2197),
        (10, 2196), (10, 2132), (10, 904), (30, 897), (1, 1996),
        (30, 1021), (30, 1022), (30, 1023), (100, 2101)
    };

    public static void DoiHopQua(Player player)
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
        Item? hoaDao = player.GetItemInBag(ItemNames.TET_HOA_DAO);
        Item? hoaMai = player.GetItemInBag(ItemNames.TET_HOA_MAI);
        Item? liXi = player.GetItemInBag(ItemNames.BAO_LI_XI);
        if (hoaDao is null || hoaMai is null || hoaDao.Quantity < 99 || hoaMai.Quantity < 99
            || liXi is null || liXi.Quantity < 1)
        {
            service.SendThongBao("Bạn không đủ vật phẩm sự kiện");
            service.DialogMessage("Cần có x99 hoa đào và x99 hoa mai và 1 Lì xì");
            return;
        }
        if (player.Gold < 500_000_000)
        {
            service.SendThongBao("Cần có 500tr vàng để đổi");
            return;
        }
        player.RemoveItem(hoaDao.IndexUI, 99);
        player.RemoveItem(hoaMai.IndexUI, 99);
        player.RemoveItem(liXi.IndexUI, 1);
        player.SubGold(500_000_000);
        var item = new Item((short)ItemNames.TET_HOP_QUA_2025);
        item.SetDefaultOptions();
        player.AddItem(item);
        service.SendThongBao("Bạn nhận được " + item.Template.Name);
    }

    public static bool UseItem(Player player, Item? item)
    {
        if (player is null || item is null)
        {
            return false;
        }
        int id = item.Template.Id;
        if (id != ItemNames.TET_HOP_QUA_2025 && id != ItemNames.TET_HOP_QUA_2025_VIP
            && id != ItemNames.TET_HOP_QUA_2025_CAO_CAP && id != ItemNames.BAO_LI_XI_2143)
        {
            return false;
        }
        int optionId = OptionIds[Utils.Utils.NextInt(OptionIds.Length)];
        int random = Utils.Utils.NextInt(1000);
        if (player.GetCountEmptyBag() == 0)
        {
            player.Service.DialogMessage("Hành trang đã đầy");
            return false;
        }
        if (id == ItemNames.BAO_LI_XI_2143)
        {
            long random2 = Utils.Utils.NextInt(1, 21);
            long gold = random2 * 50_000_000L;
            player.AddGold(gold);
            player.Service.SendThongBao("Bạn nhận được " + Utils.Utils.CurrencyFormat(gold) + " vàng");
            return true;
        }
        Item? reward = null;
        if (id == ItemNames.TET_HOP_QUA_2025)
        {
            if (random <= 600)
            {
                reward = new Item((short)Utils.Utils.NextInt(17, 21)) { Quantity = 1 };
            }
            else if (random <= 700)
            {
                reward = new Item(898);
                AddOption(reward, 77, Utils.Utils.GetParamByRandom(10, 30));
                AddOption(reward, 50, Utils.Utils.GetParamByRandom(10, 30));
                AddOption(reward, 103, Utils.Utils.GetParamByRandom(10, 30));
                AddOption(reward, optionId, Utils.Utils.GetParamByRandom(2, 3));
                AddOption(reward, 93, Utils.Utils.GetParamByRandom(1, 3));
            }
            else if (random <= 800)
            {
                reward = new Item(2136);
                AddOption(reward, 77, Utils.Utils.GetParamByRandom(10, 25));
                AddOption(reward, 50, Utils.Utils.GetParamByRandom(10, 25));
                AddOption(reward, 103, Utils.Utils.GetParamByRandom(10, 25));
                AddOption(reward, 93, Utils.Utils.GetParamByRandom(1, 3));
            }
            else if (random <= 999)
            {
                reward = new Item((short)ItemNames.TET_HOP_QUA_2190);
                AddOption(reward, 77, Utils.Utils.GetParamByRandom(10, 25));
                AddOption(reward, 50, Utils.Utils.GetParamByRandom(10, 25));
                AddOption(reward, 103, Utils.Utils.GetParamByRandom(10, 25));
                AddOption(reward, 93, Utils.Utils.GetParamByRandom(1, 3));
            }
            else
            {
                reward = new Item((short)OtherRewards[Utils.Utils.NextInt(OtherRewards.Length)]);
                reward.SetDefaultOptions();
            }
        }
        else if (id == ItemNames.TET_HOP_QUA_2025_VIP)
        {
            if (random <= 600)
            {
                reward = new Item((short)Utils.Utils.NextInt(16, 21)) { Quantity = 1 };
            }
            else if (random <= 700)
            {
                reward = new Item(898);
                AddOption(reward, 77, Utils.Utils.GetParamByRandom(20, 30));
                AddOption(reward, 50, Utils.Utils.GetParamByRandom(20, 30));
                AddOption(reward, 103, Utils.Utils.GetParamByRandom(20, 30));
                AddOption(reward, optionId, Utils.Utils.GetParamByRandom(2, 5));
                if (Utils.Utils.NextInt(10) <= 8)
                {
                    AddOption(reward, 93, Utils.Utils.GetParamByRandom(1, 7));
                }
            }
            else if (random <= 800)
            {
                reward = new Item(2136);
                AddOption(reward, 77, Utils.Utils.GetParamByRandom(20, 40));
                AddOption(reward, 50, Utils.Utils.GetParamByRandom(20, 40));
                AddOption(reward, 103, Utils.Utils.GetParamByRandom(20, 40));
                if (Utils.Utils.NextInt(10) <= 8)
                {
                    AddOption(reward, 93, Utils.Utils.GetParamByRandom(1, 7));
                }
            }
            else if (random <= 999)
            {
                reward = new Item((short)ItemNames.TET_HOP_QUA_2190);
                AddOption(reward, 77, Utils.Utils.GetParamByRandom(20, 40));
                AddOption(reward, 50, Utils.Utils.GetParamByRandom(20, 40));
                AddOption(reward, 103, Utils.Utils.GetParamByRandom(20, 40));
                if (Utils.Utils.NextInt(10) <= 8)
                {
                    AddOption(reward, 93, Utils.Utils.GetParamByRandom(1, 7));
                }
            }
            else
            {
                reward = new Item((short)OtherRewards[Utils.Utils.NextInt(OtherRewards.Length)]);
                reward.SetDefaultOptions();
            }
        }
        else
        {
            reward = new Item(898);
            AddOption(reward, 77, Utils.Utils.GetParamByRandom(30, 40));
            AddOption(reward, 50, Utils.Utils.GetParamByRandom(30, 40));
            AddOption(reward, 103, Utils.Utils.GetParamByRandom(30, 40));
            AddOption(reward, optionId, Utils.Utils.GetParamByRandom(10, 25));
            if (Utils.Utils.NextInt(10) <= 8)
            {
                AddOption(reward, 93, Utils.Utils.GetParamByRandom(1, 5));
            }
        }
        player.AddItem(reward);
        player.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
        return true;
    }

    public static void VongQuayStart(Player player, int num)
    {
        if (player is null)
        {
            return;
        }
        if (player.GetCountEmptyBag() < num)
        {
            player.Service.SendThongBao("Hành trang không đủ ô trống");
            return;
        }
        Item? thoiVang = player.GetItemInBag(ItemNames.THOI_VANG);
        if (thoiVang is null || thoiVang.Quantity < num)
        {
            player.Service.SendThongBao("Không tìm thấy đủ thỏi vàng");
            return;
        }
        player.RemoveItem(thoiVang.IndexUI, num);
        for (int i = 0; i < num; i++)
        {
            var item = new Item((short)NextWheelItem());
            item.SetDefaultOptions();
            if (item.Template.Id == 904)
            {
                item.ItemOptions.Clear();
                AddOption(item, 77, Utils.Utils.GetParamByRandom(20, 30));
                AddOption(item, 50, Utils.Utils.GetParamByRandom(20, 30));
                AddOption(item, 103, Utils.Utils.GetParamByRandom(20, 30));
            }
            else if (item.Template.Id == 2132 || item.Template.Id == 897)
            {
                item.ItemOptions.Clear();
                AddOption(item, 77, Utils.Utils.GetParamByRandom(20, 40));
                AddOption(item, 50, Utils.Utils.GetParamByRandom(20, 40));
                AddOption(item, 103, Utils.Utils.GetParamByRandom(20, 40));
            }
            player.AddItem(item);
            player.Service.SendThongBao("Bạn nhận được " + item.Template.Name);
        }
    }

    private static int NextWheelItem()
    {
        int total = 0;
        foreach (var entry in WheelEntries)
        {
            total += entry.Weight;
        }
        int roll = Utils.Utils.NextInt(total);
        foreach (var entry in WheelEntries)
        {
            roll -= entry.Weight;
            if (roll < 0)
            {
                return entry.ItemId;
            }
        }
        return WheelEntries[^1].ItemId;
    }

    private static void AddOption(Item item, int id, int param)
    {
        item.ItemOptions.Add(new ItemOption(id, param));
    }
}
