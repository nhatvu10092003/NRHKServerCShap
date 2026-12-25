// ============================================================================
// Tệp: ExportTopService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Chốt bảng xếp hạng và ghi phần thưởng vào bảng nr_rewardtop
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Utils;
using Db = NgocRongHoanKy.Database.Database;

namespace NgocRongHoanKy.Game.Rankings;

/// <summary>
/// Xuất phần thưởng cho từng bảng xếp hạng theo thứ hạng, lưu chờ người chơi nhận.
/// </summary>
public static class ExportTopService
{
    private const int GiapTapLuyenCap4 = 2268;

    private const string InsertRewardSql =
        "INSERT INTO nr_rewardtop (player_name, item, infoTop, isReward) VALUES (@player_name, @item, @infoTop, 0)";

    public static void ExportTopPower() => Export(TopType.Power, ItemRewardPower, "Sức mạnh sư phụ");

    public static void ExportTopTask() => Export(TopType.Task, ItemRewardTask, "Nhiệm vụ");

    public static void ExportTopUseGoldBar() => Export(TopType.UsingGoldbar, ItemRewardGoldBar, "Tiêu thỏi vàng");

    public static void ExportTopKillRaiti() => Export(TopType.Raiti, ItemRewardRaiti, "Săn Boss Raiti");

    public static void ExportTopDisciple() => Export(TopType.DisciplePower, ItemRewardDisciple, "Úp sức mạnh đệ tử");

    public static void ExportTopNuocMiaSizeM() => Export(TopType.NuocMiaSizeM, ItemRewardNuocMiaSizeM, "Nước mía Size M");

    public static void ExportTopNuocMiaSizeXxl() => Export(TopType.NuocMiaSizeXxl, ItemRewardNuocMiaSizeXxl, "Nước mía Size XXL");

    public static void ExportTopHopQuaThuong() => Export(TopType.HopQuaThuong, ItemRewardHopQuaThuong, "Hộp quà thường");

    public static void ExportTopHopQuaVip() => Export(TopType.HopQuaVip, ItemRewardHopQuaVip, "Hộp quà VIP");

    public static void ExportTopHopQuaDacBiet() => Export(TopType.HopQuaDacBiet, ItemRewardHopQuaDacBiet, "Hộp quà đặc biệt");

    public static void ExportTopKillBoss() => Export(TopType.KillBoss, ItemRewardKillBoss, "Săn Boss");

    public static void ExportTopDisciplePowerMabu() => Export(TopType.DtMabu, ItemRewardDisciplePowerMabu, "Đệ tử Mabu");

    public static void ExportTopDuocBac() => Export(TopType.DuocBac, ItemRewardDuocBac, "Đuốc bạc");

    public static void ExportTopDuocVang() => Export(TopType.DuocVang, ItemRewardDuocVang, "Đuốc vàng");

    private static void Export(TopType type, Func<int, List<Item>> rewardBuilder, string label)
    {
        try
        {
            TopService.Update(type);
            TopEntry? entry = TopService.GetEntry(type);
            if (entry is null)
            {
                return;
            }

            List<TopInfo> list = entry.GetSnapshot();
            for (int i = 0; i < list.Count; i++)
            {
                int rank = i + 1;
                TopInfo info = list[i];
                List<Item> items = rewardBuilder(rank);
                if (items.Count == 0)
                {
                    continue;
                }

                string infoTop = $"Top {rank} {label}";
                Db.Execute(
                    InsertRewardSql,
                    Db.Param("@player_name", info.Name),
                    Db.Param("@item", TopRewardService.ItemsToJson(items)),
                    Db.Param("@infoTop", infoTop));
            }
        }
        catch (Exception ex)
        {
            Log.Error($"ExportTopService.Export({type})", ex);
        }
    }

    private static List<Item> ItemRewardHopQuaThuong(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateCostumeChestReward());
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 5));
        }
        else if (rank == 2)
        {
            list.Add(CreateCostumeChestReward());
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 3));
        }
        else if (rank == 3)
        {
            list.Add(CreateCostumeChestReward());
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 2));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateCostumeChestReward());
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 1));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_1_MON_7_SAO, 1));
            AddNgocRong(list, 1);
            list.Add(CreateItem(ItemNames.TINH_THE, 99));
            list.Add(CreateItem(ItemNames.MA_QUAI, 99));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.TINH_THE, 50));
            list.Add(CreateItem(ItemNames.MA_QUAI, 50));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 20));
            list.Add(CreateItem(ItemNames.TINH_THE, 30));
            list.Add(CreateItem(ItemNames.MA_QUAI, 30));
        }

        return list;
    }

    private static List<Item> ItemRewardHopQuaVip(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 10));
            list.Add(CreateCostumeChestReward(38));
            list.Add(CreateAmuletReward());
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 5));
            list.Add(CreateCostumeChestReward(38));
            list.Add(CreateAmuletReward());
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 3));
            list.Add(CreateCostumeChestReward(38));
            list.Add(CreateAmuletReward());
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN, 1));
            list.Add(CreateCostumeChestReward(38));
            list.Add(CreateItem(ItemNames.MA_QUAI, 299));
            list.Add(CreateItem(ItemNames.TINH_THE, 299));
        }
        else if (rank >= 11 && rank <= 15)
        {
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_7_SAO, 1));
            list.Add(CreateItem(ItemNames.MA_QUAI, 199));
            list.Add(CreateItem(ItemNames.TINH_THE, 199));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 299));
        }
        else if (rank >= 16 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.MA_QUAI, 99));
            list.Add(CreateItem(ItemNames.TINH_THE, 99));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 99));
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_5_SAO, 1));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 20));
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_5_SAO, 1));
        }

        return list;
    }

    private static List<Item> ItemRewardHopQuaDacBiet(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_KICH_HOAT, 1));
            list.Add(CreateDanhHieuQuocKhanhReward());
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 1000));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_KICH_HOAT, 1));
            list.Add(CreateDanhHieuQuocKhanhReward());
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 700));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_KICH_HOAT, 1));
            list.Add(CreateDanhHieuQuocKhanhReward());
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 500));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.RUONG_SET_HUY_DIET, 1));
            list.Add(CreateItem(ItemNames.MA_QUAI, 299));
            list.Add(CreateItem(ItemNames.TINH_THE, 299));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_7_SAO, 1));
            list.Add(CreateItem(ItemNames.VE_DOI_SKILL_4, 1));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_5_SAO, 1));
            AddNgocRong(list, 1);
            list.Add(CreateItem(ItemNames.MA_QUAI, 50));
            list.Add(CreateItem(ItemNames.TINH_THE, 50));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
        }

        return list;
    }

    private static Item CreateCostumeChestReward() => CreateCostumeChestReward(35);

    private static Item CreateCostumeChestReward(int param)
    {
        Item chest = CreateItem(ItemNames.RUONG_CAI_TRANG_10_OPTION, 1);
        chest.ItemOptions.Add(new ItemOption(237, param));
        return chest;
    }

    private static Item CreateAmuletReward()
    {
        Item amulet = CreateItem(ItemNames.HAC_HOA_AN, 1);
        amulet.ItemOptions.Clear();
        amulet.ItemOptions.Add(new ItemOption(77, 10));
        amulet.ItemOptions.Add(new ItemOption(103, 10));
        amulet.ItemOptions.Add(new ItemOption(50, 10));
        amulet.ItemOptions.Add(new ItemOption(5, 5));
        amulet.ItemOptions.Add(new ItemOption(30, 0));
        return amulet;
    }

    private static Item CreateCustomAmuletReward(int percent)
    {
        Item amulet = CreateItem(ItemNames.HAC_HOA_AN, 1);
        amulet.ItemOptions.Clear();
        amulet.ItemOptions.Add(new ItemOption(77, percent));
        amulet.ItemOptions.Add(new ItemOption(103, percent));
        amulet.ItemOptions.Add(new ItemOption(50, percent));
        return amulet;
    }

    private static Item CreateCustomHaloReward(int percent)
    {
        Item halo = CreateItem(2353, 1);
        halo.ItemOptions.Clear();
        halo.ItemOptions.Add(new ItemOption(77, percent));
        halo.ItemOptions.Add(new ItemOption(103, percent));
        halo.ItemOptions.Add(new ItemOption(50, percent));
        return halo;
    }

    private static Item CreateDanhHieuQuocKhanhReward()
    {
        Item title = CreateItem(ItemNames.DANH_HIEU_QUOC_KHANH, 1);
        title.ItemOptions.Clear();
        title.ItemOptions.Add(new ItemOption(77, 8));
        title.ItemOptions.Add(new ItemOption(103, 8));
        title.ItemOptions.Add(new ItemOption(50, 8));
        return title;
    }

    private static void AddNgocRong(List<Item> list, int quantity)
    {
        for (int id = ItemNames.NGOC_RONG_1_SAO; id <= ItemNames.NGOC_RONG_7_SAO; id++)
        {
            list.Add(CreateItem(id, quantity));
        }
    }

    private static List<Item> ItemRewardPower(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 3));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_1_SUC_MANH, 1));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 2));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_2_SUC_MANH, 1));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 2));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_3_SUC_MANH, 1));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 1));
            list.Add(CreateItem(ItemNames.HONG_NGOC, 1000));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 200));
            list.Add(CreateItem(ItemNames.HONG_NGOC, 500));
            list.Add(CreateItem(ItemNames.RUONG_DA_NANG_CAP, 1000));
            list.Add(CreateItem(ItemNames.RUONG_NGOC_RONG, 10));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 100));
            list.Add(CreateItem(ItemNames.RUONG_ITEM_CAP_1, 30));
            list.Add(CreateItem(ItemNames.RUONG_NGOC_RONG, 10));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
            list.Add(CreateItem(ItemNames.RUONG_NGOC_RONG, 10));
        }

        return list;
    }

    private static List<Item> ItemRewardTask(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(2335, 1));
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 2));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_1_NHIEM_VU, 1));
            list.Add(CreateItem(ItemNames.VE_TICH_DIEM, 400));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(2335, 1));
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_2_NHIEM_VU, 1));
            list.Add(CreateItem(ItemNames.VE_TICH_DIEM, 300));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(2335, 1));
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_3_NHIEM_VU, 1));
            list.Add(CreateItem(ItemNames.VE_TICH_DIEM, 200));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(2335, 1));
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(ItemNames.RUONG_1_MON_HUY_DIET, 3));
            list.Add(CreateItem(ItemNames.VE_TICH_DIEM, 100));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(ItemNames.DA_BAO_VE_987, 20));
            list.Add(CreateItem(ItemNames.RUONG_NGOC_RONG, 10));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
            list.Add(CreateItem(ItemNames.RUONG_NGOC_RONG, 10));
            list.Add(CreateItem(ItemNames.RUONG_ITEM_CAP_2, 10));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 30));
            list.Add(CreateItem(ItemNames.DA_BAO_VE_987, 5));
        }

        return list;
    }

    private static List<Item> ItemRewardGoldBar(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 10000));
            list.Add(CreateItem(ItemNames.DANH_HIEU_VIP_1, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH_KICH_HOAT, 1));
            list.Add(CreateItem(2353, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 10000));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 7000));
            list.Add(CreateItem(ItemNames.DANH_HIEU_VIP_2, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH_KICH_HOAT, 1));
            list.Add(CreateItem(2353, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 7000));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 5000));
            list.Add(CreateItem(ItemNames.DANH_HIEU_VIP_3, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH_KICH_HOAT, 1));
            list.Add(CreateItem(2353, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 5000));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.RUONG_SET_HUY_DIET, 1));
            list.Add(CreateItem(2353, 1));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.DA_BAO_VE_987, 50));
            AddNgocRong(list, 1);
            list.Add(CreateItem(ItemNames.THU_BAY, 1));
            list.Add(CreateItem(ItemNames.RUONG_1_MON_HUY_DIET, 3));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.DA_BAO_VE_987, 20));
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
            list.Add(CreateItem(ItemNames.THU_BAY, 1));
            list.Add(CreateItem(GiapTapLuyenCap4, 1));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THU_BAY, 1));
            list.Add(CreateItem(ItemNames.RUONG_DA_NANG_CAP, 1000));
        }

        return list;
    }

    private static List<Item> ItemRewardRaiti(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.DANH_HIEU_CAY_TOP_1, 1));
            AddNgocRong(list, 3);
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.DANH_HIEU_CAY_TOP_2, 1));
            AddNgocRong(list, 2);
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.DANH_HIEU_CAY_TOP_3, 1));
            AddNgocRong(list, 1);
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 100));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 20));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 10));
        }

        return list;
    }

    private static List<Item> ItemRewardDisciple(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.DANH_HIEU_THANH_UP_DE, 1));
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 2));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.DANH_HIEU_THANH_UP_DE, 1));
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 1));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.DANH_HIEU_THANH_UP_DE, 1));
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 1));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(2355, 1));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.THOI_VANG, 500));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 200));
            list.Add(CreateItem(942, 1));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
            list.Add(CreateItem(942, 1));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 30));
            list.Add(CreateItem(ItemNames.RUONG_DA_NANG_CAP, 200));
        }

        return list;
    }

    private static List<Item> ItemRewardKillBoss(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 5000));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_SAN_BOSS, 1));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 3000));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_SAN_BOSS, 1));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 1000));
            list.Add(CreateItem(ItemNames.DANH_HIEU_TOP_SAN_BOSS, 1));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 200));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 100));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 20));
        }

        return list;
    }

    private static List<Item> ItemRewardNuocMiaSizeM(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(2301, 5));
            list.Add(CreateItem(2255, 1));
            list.Add(CreateItem(ItemNames.DA_BAO_VE_987, 99));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(2301, 3));
            list.Add(CreateItem(2255, 1));
            list.Add(CreateItem(ItemNames.DA_BAO_VE_987, 50));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(2301, 1));
            list.Add(CreateItem(2255, 1));
            list.Add(CreateItem(ItemNames.DA_BAO_VE_987, 20));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(2255, 1));
            list.Add(CreateItem(ItemNames.THOI_VANG, 100));
        }
        else if (rank >= 11 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 20));
        }

        return list;
    }

    private static List<Item> ItemRewardNuocMiaSizeXxl(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.RUONG_SKH_NGAU_NHIEN, 10));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(1974, 1));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.RUONG_SKH_NGAU_NHIEN, 5));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(1975, 1));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.RUONG_SKH_NGAU_NHIEN, 2));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(1976, 1));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.RUONG_SKH_NGAU_NHIEN, 1));
            list.Add(CreateItem(942, 1));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(942, 1));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.RUONG_DA_NANG_CAP, 2000));
            list.Add(CreateItem(ItemNames.THOI_VANG, 30));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.RUONG_DA_NANG_CAP, 1000));
            list.Add(CreateItem(ItemNames.THOI_VANG, 10));
        }

        return list;
    }

    private static List<Item> ItemRewardDisciplePowerMabu(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.RUONG_SET_KICH_HOAT, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_THANH_UP_DE, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 3000));
            list.Add(CreateItem(942, 1));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.RUONG_SET_KICH_HOAT, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_THANH_UP_DE, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 2000));
            list.Add(CreateItem(942, 1));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.RUONG_SET_KICH_HOAT, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_THANH_UP_DE, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 1000));
            list.Add(CreateItem(942, 1));
        }
        else if (rank == 4 || rank == 5)
        {
            list.Add(CreateItem(ItemNames.RUONG_SET_HUY_DIET, 1));
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 300));
        }
        else if (rank >= 6 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.RUONG_1_MON_SKH, 2));
            list.Add(CreateItem(942, 1));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_6_SAO, 1));
            list.Add(CreateItem(ItemNames.RUONG_ITEM_CAP_2, 30));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(942, 1));
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
            list.Add(CreateItem(ItemNames.RUONG_ITEM_CAP_2, 5));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.RUONG_DO_CUOI_5_SAO, 1));
            list.Add(CreateItem(ItemNames.THOI_VANG, 20));
        }

        return list;
    }

    private static List<Item> ItemRewardDuocBac(int rank)
    {
        List<Item> list = new();
        if (rank >= 1 && rank <= 3)
        {
            list.Add(CreateItem(ItemNames.RUONG_SET_HUY_DIET, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_NGUOI_GIU_LUA, 1));
            list.Add(CreateItem(2289, 1));
            list.Add(CreateCustomAmuletReward(10));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(ItemNames.RUONG_1_MON_HUY_DIET, 3));
            list.Add(CreateItem(2289, 1));
            list.Add(CreateCustomAmuletReward(10));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.NGOC_RONG_1_SAO, 14));
            list.Add(CreateCustomAmuletReward(6));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(ItemNames.RUONG_ITEM_CAP_2, 20));
            list.Add(CreateCustomAmuletReward(6));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 50));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 20));
        }

        return list;
    }

    private static List<Item> ItemRewardDuocVang(int rank)
    {
        List<Item> list = new();
        if (rank == 1)
        {
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 2));
            list.Add(CreateItem(ItemNames.DANH_HIEU_NGUOI_GIU_LUA, 1));
            list.Add(CreateItem(2252, 1));
            list.Add(CreateCustomHaloReward(8));
        }
        else if (rank == 2)
        {
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_NGUOI_GIU_LUA, 1));
            list.Add(CreateItem(2252, 1));
            list.Add(CreateCustomHaloReward(6));
        }
        else if (rank == 3)
        {
            list.Add(CreateItem(ItemNames.RUONG_THAN_LINH, 1));
            list.Add(CreateItem(ItemNames.DANH_HIEU_NGUOI_GIU_LUA, 1));
            list.Add(CreateItem(2252, 1));
            list.Add(CreateCustomHaloReward(5));
        }
        else if (rank >= 4 && rank <= 10)
        {
            list.Add(CreateItem(2304, 3));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 1000));
            list.Add(CreateItem(2252, 1));
            list.Add(CreateCustomHaloReward(5));
        }
        else if (rank >= 11 && rank <= 20)
        {
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 500));
            list.Add(CreateItem(2252, 1));
            list.Add(CreateCustomHaloReward(5));
        }
        else if (rank >= 21 && rank <= 50)
        {
            list.Add(CreateItem(2252, 1));
            list.Add(CreateItem(ItemNames.HON_LINH_THU, 50));
        }
        else if (rank >= 51 && rank <= 100)
        {
            list.Add(CreateItem(ItemNames.THOI_VANG, 50));
            list.Add(CreateItem(ItemNames.RUONG_ITEM_CAP_2, 10));
        }

        return list;
    }

    private static Item CreateItem(int id, int quantity)
    {
        Item item = new((short)id) { Quantity = quantity };
        item.SetDefaultOptions();
        switch (id)
        {
            case 2335:
            case 2289:
                item.ItemOptions.Add(new ItemOption(77, 35));
                item.ItemOptions.Add(new ItemOption(103, 35));
                item.ItemOptions.Add(new ItemOption(50, 35));
                break;
            case 2355:
            case 2252:
                item.ItemOptions.Add(new ItemOption(77, 15));
                item.ItemOptions.Add(new ItemOption(103, 15));
                item.ItemOptions.Add(new ItemOption(50, 15));
                break;
            case 2255:
                item.ItemOptions.Add(new ItemOption(77, 35));
                item.ItemOptions.Add(new ItemOption(103, 35));
                item.ItemOptions.Add(new ItemOption(50, 35));
                break;
            case 942:
                item.ItemOptions.Clear();
                item.ItemOptions.Add(new ItemOption(77, 15));
                item.ItemOptions.Add(new ItemOption(103, 15));
                item.ItemOptions.Add(new ItemOption(50, 15));
                break;
            case 1974:
            case 1975:
            case 1976:
                item.ItemOptions.Clear();
                item.ItemOptions.Add(new ItemOption(77, 8));
                item.ItemOptions.Add(new ItemOption(103, 8));
                item.ItemOptions.Add(new ItemOption(50, 8));
                break;
            case 2268:
                item.ItemOptions.Add(new ItemOption(77, 10));
                item.ItemOptions.Add(new ItemOption(103, 10));
                break;
            case 2353:
                item.ItemOptions.Add(new ItemOption(77, 5));
                item.ItemOptions.Add(new ItemOption(103, 5));
                item.ItemOptions.Add(new ItemOption(50, 5));
                break;
            case ItemNames.DANH_HIEU_TOP_SAN_BOSS:
                item.ItemOptions.Add(new ItemOption(77, 8));
                item.ItemOptions.Add(new ItemOption(103, 8));
                item.ItemOptions.Add(new ItemOption(50, 8));
                break;
            case ItemNames.DANH_HIEU_THANH_UP_DE:
                item.ItemOptions.Clear();
                item.ItemOptions.Add(new ItemOption(77, 10));
                item.ItemOptions.Add(new ItemOption(103, 10));
                item.ItemOptions.Add(new ItemOption(50, 10));
                break;
            case ItemNames.DANH_HIEU_NGUOI_GIU_LUA:
                item.ItemOptions.Add(new ItemOption(77, 8));
                item.ItemOptions.Add(new ItemOption(103, 8));
                item.ItemOptions.Add(new ItemOption(50, 8));
                break;
        }

        return item;
    }
}
