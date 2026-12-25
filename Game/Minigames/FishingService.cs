// ============================================================================
// Tệp: FishingService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ câu cá: dùng mồi câu ở hồ, chờ cá cắn câu theo tỉ lệ cấu
//            hình, nhận cá và đổi cá lấy vật phẩm tại Quy Lão Kame.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

/// <summary>Nghiệp vụ câu cá và đổi cá lấy vật phẩm.</summary>
public static class FishingService
{
    private static readonly int[] FishingMaps = { 5, 29 };

    private static readonly int[] DefaultBiteRates = { 33, 66 };
    private static readonly int[] DefaultTypeRates = { 30, 30, 5, 30 };
    private static readonly int[] DefaultSharkRates = { 70, 30 };
    private static readonly int[] DefaultItemRates = { 30, 30, 5, 30, 5 };

    private static readonly int[] SharkDivineSet =
    {
        ItemNames.AO_THAN_LINH, ItemNames.QUAN_THAN_LINH, ItemNames.GANG_THAN_LINH,
        ItemNames.GIAY_THAN_LINH, ItemNames.NHAN_THAN_LINH
    };

    private static readonly int[][] SharkGenderSets =
    {
        new[]
        {
            ItemNames.AO_HUY_DIET_TD, ItemNames.QUAN_HUY_DIET_TD, ItemNames.GANG_HUY_DIET_TD,
            ItemNames.GIAY_HUY_DIET_TD, ItemNames.NHAN_HUY_DIET
        },
        new[]
        {
            ItemNames.AO_HUY_DIET_NM, ItemNames.QUAN_HUY_DIET_NM, ItemNames.GANG_HUY_DIET_NM,
            ItemNames.GIAY_HUY_DIET_NM, ItemNames.NHAN_HUY_DIET
        },
        new[]
        {
            ItemNames.AO_HUY_DIET_XD, ItemNames.QUAN_HUY_DIET_XD, ItemNames.GANG_HUY_DIET_XD,
            ItemNames.GIAY_HUY_DIET_XD, ItemNames.NHAN_HUY_DIET
        }
    };

    /// <summary>Xử lý dùng mồi câu; trả về true nếu vật phẩm thuộc nghiệp vụ câu cá.</summary>
    public static bool UseItem(Player player, Item item)
    {
        if (player is null || item is null)
        {
            return false;
        }
        if (item.Id != ItemNames.MOI_CAU_THUONG && item.Id != ItemNames.MOI_CAU_VIP)
        {
            return false;
        }
        int mapId = player.Zone?.MapId ?? player.MapId;
        bool mapOk = false;
        foreach (int id in FishingMaps)
        {
            if (mapId == id)
            {
                mapOk = true;
                break;
            }
        }
        if (!mapOk)
        {
            player.Service.SendThongBao("Không thể câu cá ở đây");
            return true;
        }
        if (player.GetIndexBagById(ItemNames.CAN_CAU) == -1)
        {
            player.Service.SendThongBao("Cần có Cần câu trong hành trang");
            return true;
        }
        if (player.HasItemTime(ItemTimeNames.CAU_CA))
        {
            player.Service.SendThongBao("Bạn đang câu cá");
            return true;
        }
        player.RemoveItem(item.IndexUI, 1);
        short oldBag = player.Bag;
        player.Bag = 115;
        player.Service.UpdateBagPlayer(player);
        Item? cane = player.GetItemInBag(ItemNames.CAN_CAU);
        int icon = cane?.Template?.IconId ?? 0;
        player.SetItemTime(ItemTimeNames.CAU_CA, icon, 15);
        bool vip = item.Id == ItemNames.MOI_CAU_VIP;
        Utils.Utils.SetTimeout(() => EndFishing(player, vip, oldBag), 15000);
        return true;
    }

    private static void EndFishing(Player player, bool vip, short oldBag)
    {
        if (player is null || player.Zone is null)
        {
            return;
        }
        player.Bag = oldBag;
        player.Service.UpdateBagPlayer(player);
        int rate = GetFishBiteRate(vip);
        if (!Utils.Utils.IsTrue(rate, 100))
        {
            player.Service.SendThongBao("Không có cá cắn câu");
            return;
        }
        int fishIdx = RandomByRates(GetFishTypeRates());
        int fishId = fishIdx switch
        {
            0 => ItemNames.CA_DIEU_HONG,
            1 => ItemNames.CA_NOC,
            2 => ItemNames.CA_MAP,
            3 => ItemNames.BACH_TUOC_TIM,
            _ => 0
        };
        if (fishId == 0)
        {
            return;
        }
        var fish = new Item((short)fishId);
        fish.SetDefaultOptions();
        player.AddItem(fish);
        player.Service.SendThongBao("Bạn câu được : " + fish.Template.Name);
        if (fishId == ItemNames.CA_MAP)
        {
            SessionManager.ChatVip($"{player.Name}: đã câu được Cá Mập , nhận ngay phần thường lớn.");
        }
    }

    private static int RandomByRates(int[] rates)
    {
        if (rates.Length == 0)
        {
            return -1;
        }
        int total = 0;
        foreach (int rate in rates)
        {
            total += rate;
        }
        if (total <= 0)
        {
            return -1;
        }
        int rnd = Utils.Utils.NextInt(total);
        int sum = 0;
        for (int i = 0; i < rates.Length; i++)
        {
            sum += rates[i];
            if (rnd < sum)
            {
                return i;
            }
        }
        return -1;
    }

    private static int GetFishBiteRate(bool vip)
    {
        int[] source = DropRateRepository.Current.DropRateFish1;
        int index = vip ? 1 : 0;
        if (source.Length > index && source[index] > 0)
        {
            return source[index];
        }
        return DefaultBiteRates[index];
    }

    private static int[] GetFishTypeRates() =>
        MergeRates(DropRateRepository.Current.DropRateFish2, DefaultTypeRates);

    private static int[] GetFishSharkRates() =>
        MergeRates(DropRateRepository.Current.DropRateFish3, DefaultSharkRates);

    private static int[] GetFishItemRates() =>
        MergeRates(DropRateRepository.Current.DropRateFish4, DefaultItemRates);

    private static int[] MergeRates(int[] source, int[] defaults)
    {
        if (source.Length == 0)
        {
            return defaults;
        }
        int length = Math.Max(source.Length, defaults.Length);
        var result = new int[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = i < source.Length ? source[i] : defaults[i];
        }
        return result;
    }

    /// <summary>Xử lý đổi cá lấy vật phẩm theo khóa menu 1196..1200.</summary>
    public static void Exchange(Player player, int action)
    {
        if (player is null)
        {
            return;
        }
        switch (action)
        {
            case 1196:
            {
                Item? fish = player.GetItemInBag(ItemNames.CA_DIEU_HONG);
                if (fish is null)
                {
                    player.Service.SendThongBao("Bạn không có cá diêu hồng");
                    return;
                }
                player.RemoveItem(fish.IndexUI, 1);
                int r = Utils.Utils.NextInt(100);
                int quantity = r < 60
                    ? Utils.Utils.NextInt(1, 4)
                    : r < 95
                        ? Utils.Utils.NextInt(3, 6)
                        : Utils.Utils.NextInt(5, 11);
                var goldBar = new Item((short)ItemNames.THOI_VANG) { Quantity = quantity };
                player.AddItem(goldBar);
                player.Service.SendThongBao($"Bạn nhận được x{goldBar.Quantity} {goldBar.Template.Name}");
                break;
            }
            case 1197:
            {
                Item? fish = player.GetItemInBag(ItemNames.CA_DIEU_HONG);
                if (fish is null || fish.Quantity < 3)
                {
                    player.Service.SendThongBao("Không đủ cá diêu hồng");
                    return;
                }
                player.RemoveItem(fish.IndexUI, 3);
                int r = Utils.Utils.NextInt(100);
                int id = r < 70
                    ? ItemNames.NGOC_RONG_4_SAO + Utils.Utils.NextInt(4)
                    : r < 95
                        ? ItemNames.NGOC_RONG_2_SAO + Utils.Utils.NextInt(3)
                        : ItemNames.NGOC_RONG_1_SAO + Utils.Utils.NextInt(4);
                var ball = new Item((short)id) { Quantity = 1 };
                player.AddItem(ball);
                player.Service.SendThongBao($"Bạn nhận được x{ball.Quantity} {ball.Template.Name}");
                break;
            }
            case 1198:
            {
                Item? fish = player.GetItemInBag(ItemNames.CA_NOC);
                if (fish is null)
                {
                    player.Service.SendThongBao("Bạn không có cá nóc");
                    return;
                }
                player.RemoveItem(fish.IndexUI, 1);
                for (int i = 0; i < 3; i++)
                {
                    int r = Utils.Utils.NextInt(100);
                    int id = r < 70
                        ? Utils.Utils.NextInt(381, 386)
                        : Utils.Utils.NextInt(1021, 1024);
                    var reward = new Item((short)id) { Quantity = 1 };
                    player.AddItem(reward);
                    player.Service.SendThongBao($"Bạn nhận được x{reward.Quantity} {reward.Template.Name}");
                }
                break;
            }
            case 1199:
            {
                Item? fish = player.GetItemInBag(ItemNames.BACH_TUOC_TIM);
                if (fish is null)
                {
                    player.Service.SendThongBao("Bạn không có bạch tuộc tím");
                    return;
                }
                player.RemoveItem(fish.IndexUI, 1);
                int r = Utils.Utils.NextInt(100);
                int quantity = r < 60
                    ? Utils.Utils.NextInt(1, 4)
                    : r < 95
                        ? Utils.Utils.NextInt(3, 6)
                        : Utils.Utils.NextInt(5, 11);
                var pearl = new Item((short)ItemNames.HON_LINH_THU) { Quantity = quantity };
                player.AddItem(pearl);
                player.Service.SendThongBao($"Bạn nhận được x{pearl.Quantity} {pearl.Template.Name}");
                break;
            }
            case 1200:
            {
                Item? fish = player.GetItemInBag(ItemNames.CA_MAP);
                if (fish is null)
                {
                    player.Service.SendThongBao("Bạn không có cá mập");
                    return;
                }
                player.RemoveItem(fish.IndexUI, 1);
                bool divine = RandomByRates(GetFishSharkRates()) == 0;
                int type = RandomByRates(GetFishItemRates());
                if (type < 0 || type >= SharkDivineSet.Length)
                {
                    type = 0;
                }
                int itemId;
                if (divine)
                {
                    itemId = SharkDivineSet[type];
                }
                else
                {
                    int gender = Math.Clamp((int)player.Gender, 0, 2);
                    itemId = SharkGenderSets[gender][type];
                }
                var reward = new Item((short)itemId) { Quantity = 1 };
                reward.SetDefaultOptions();
                player.AddItem(reward);
                player.Service.SendThongBao($"Bạn nhận được x{reward.Quantity} {reward.Template.Name}");
                break;
            }
        }
    }
}
