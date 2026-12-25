// ============================================================================
// Tệp: QuocKhanhService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sự kiện Quốc Khánh: mở rương chữ, chọn chữ, đổi bộ chữ và số lấy
//            hộp quà thường/cao cấp, kích hoạt vật phẩm tăng chỉ số theo thời gian.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

/// <summary>Nghiệp vụ sự kiện Quốc Khánh.</summary>
public static class QuocKhanhService
{
    private static readonly int[] AllLetters =
    {
        ItemNames.CHU_Q, ItemNames.CHU_U, ItemNames.CHU_O, ItemNames.CHU_C,
        ItemNames.CHU_K, ItemNames.CHU_H, ItemNames.CHU_A, ItemNames.CHU_N, ItemNames.CHU_H_2
    };

    private static readonly int[] Numbers = { ItemNames.SO_2, ItemNames.SO_9 };

    private static readonly int[] ItemCap1 =
    {
        ItemNames.CUONG_NO, ItemNames.BO_KHI, ItemNames.BO_HUYET, ItemNames.GIAP_XEN_BO_HUNG, ItemNames.AN_DANH
    };

    private static readonly int[] ItemCap2 =
    {
        ItemNames.CUONG_NO_2, ItemNames.BO_KHI_2, ItemNames.BO_HUYET_2
    };

    /// <summary>Xử lý dùng vật phẩm sự kiện Quốc Khánh; trả về true nếu thuộc sự kiện.</summary>
    public static bool UseItem(Player player, Item item)
    {
        if (player is null || item is null)
        {
            return false;
        }
        int itemId = item.Id;
        if ((itemId == ItemNames.RUONG_CHU_NGAU_NHIEN || itemId == ItemNames.RUONG_CHU_DUOC_CHON ||
             itemId == ItemNames.HOP_QUA_THUONG || itemId == ItemNames.HOP_QUA_CAO_CAP ||
             itemId == ItemNames.HOP_QUA_DAC_BIET) && player.GetCountEmptyBag() == 0)
        {
            player.Service.DialogMessage("Hành trang đã đầy");
            return false;
        }
        if (itemId == ItemNames.RUONG_CHU_NGAU_NHIEN)
        {
            player.RemoveItem(item.IndexUI, 1);
            int id = Utils.Utils.IsTrue(95, 100)
                ? AllLetters[Utils.Utils.NextInt(AllLetters.Length)]
                : Numbers[Utils.Utils.NextInt(Numbers.Length)];
            var reward = new Item((short)id);
            reward.SetDefaultOptions();
            player.AddItem(reward);
            player.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
            return true;
        }
        if (itemId == ItemNames.RUONG_CHU_DUOC_CHON)
        {
            player.Menus.Clear();
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ Q", ItemNames.CHU_Q));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ U", ItemNames.CHU_U));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ O", ItemNames.CHU_O));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ C", ItemNames.CHU_C));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ K", ItemNames.CHU_K));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ H", ItemNames.CHU_H));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ A", ItemNames.CHU_A));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ N", ItemNames.CHU_N));
            player.Menus.Add(new MenuEntry(CommandMenu.RUONG_CHU_QUOC_KHANH, "Chữ H2", ItemNames.CHU_H_2));
            player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Từ chối", null));
            player.Service.SendOpenUIConfirm((short)NpcNames.CON_MEO, "Bạn muốn nhận chữ nào?",
                player.GetPetAvatar(), player.Menus.Select(m => m.Title).ToArray());
            return true;
        }
        if (itemId == ItemNames.HOP_QUA_THUONG)
        {
            OpenBoxThuong(player, item);
            return true;
        }
        if (itemId == ItemNames.HOP_QUA_CAO_CAP)
        {
            OpenBoxCaoCap(player, item);
            return true;
        }
        if (itemId == ItemNames.HOP_QUA_DAC_BIET)
        {
            OpenBoxDacBiet(player, item);
            return true;
        }
        if (itemId == ItemNames.SAO_VANG)
        {
            player.RemoveItem(item.IndexUI, 1);
            player.SetItemTime(ItemTimeNames.SAO_VANG, item.Template.IconId, 10 * 60);
            player.Service.SendThongBao("Sư phụ và đệ tử +30% TNSM trong 10 phút");
            return true;
        }
        if (itemId == ItemNames.MU_COI)
        {
            player.RemoveItem(item.IndexUI, 1);
            player.SetItemTime(ItemTimeNames.MU_COI, item.Template.IconId, 10 * 60);
            player.Service.SendThongBao("Tăng 10% HP trong 10 phút");
            return true;
        }
        if (itemId == ItemNames.SEN_HONG)
        {
            player.RemoveItem(item.IndexUI, 1);
            player.SetItemTime(ItemTimeNames.SEN_HONG, item.Template.IconId, 10 * 60);
            player.Service.SendThongBao("Tăng 10% KI trong 10 phút");
            return true;
        }
        if (itemId == ItemNames.NGOI_SAO_LAP_LANH)
        {
            player.RemoveItem(item.IndexUI, 1);
            player.SetItemTime(ItemTimeNames.NGOI_SAO_HI_VONG, item.Template.IconId, 10 * 60);
            player.Service.SendThongBao("Tăng 10% Sức đánh trong 10 phút");
            return true;
        }
        if (itemId == ItemNames.NU_HOA_SEN)
        {
            player.RemoveItem(item.IndexUI, 1);
            player.SetItemTime(ItemTimeNames.NU_HOA_SEN, item.Template.IconId, 10 * 60);
            player.Service.SendThongBao("Sư phụ và đệ tử +100% TNSM trong 10 phút");
            return true;
        }
        if (itemId == ItemNames.TRAI_TIM_CHUNG_TAY)
        {
            player.RemoveItem(item.IndexUI, 1);
            player.SetItemTime(ItemTimeNames.TRAI_TIM_CHUNG_TAY, item.Template.IconId, 10 * 60);
            player.Service.SendThongBao("Đệ tử +50% TNSM trong 10 phút");
            return true;
        }
        return false;
    }

    private static void AddBaseOptions(Item reward, int minOffset, int maxOffset)
    {
        reward.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(minOffset, maxOffset)));
        reward.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(minOffset, maxOffset)));
        reward.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(minOffset, maxOffset)));
    }

    private static void OpenBoxDacBiet(Player player, Item box)
    {
        player.RemoveItem(box.IndexUI, 1);
        int r = Utils.Utils.NextInt(100);
        Item reward;
        if (r < 40)
        {
            reward = new Item((short)ItemNames.THU_CUOI_HOA_QUY);
            AddBaseOptions(reward, 4, 9);
            int extra = r < 10 ? 5 : r < 20 ? 197 : r < 30 ? 196 : 94;
            reward.AddItemOption(new ItemOption(extra, Utils.Utils.NextInt(1, 6)));
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 6)));
            }
        }
        else if (r < 80)
        {
            reward = new Item((short)ItemNames.PET_PIKACHU);
            AddBaseOptions(reward, 10, 17);
            int extra = r < 50 ? 94 : r < 60 ? 5 : r < 70 ? 197 : 196;
            reward.AddItemOption(new ItemOption(extra, Utils.Utils.NextInt(1, 6)));
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 6)));
            }
        }
        else if (r < 85)
        {
            reward = new Item((short)ItemNames.NGOC_THAN_LONG);
            AddBaseOptions(reward, 5, 11);
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 6)));
            }
        }
        else if (r < 95)
        {
            reward = new Item((short)ItemNames.MANH_VO_BONG_TAI_CAP_3)
            {
                Quantity = Utils.Utils.NextInt(1, 4)
            };
            reward.SetDefaultOptions();
        }
        else
        {
            reward = new Item((short)ItemNames.NGOC_RONG_3_SAO);
            reward.SetDefaultOptions();
        }
        player.AddItem(reward);
        player.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    private static void OpenBoxThuong(Player player, Item box)
    {
        player.RemoveItem(box.IndexUI, 1);
        int r = Utils.Utils.NextInt(120);
        Item reward;
        if (r < 15)
        {
            reward = new Item((short)ItemNames.SO_2);
            reward.SetDefaultOptions();
            player.AddItem(reward);
        }
        else if (r < 30)
        {
            reward = new Item((short)ItemNames.SO_9);
            reward.SetDefaultOptions();
            player.AddItem(reward);
        }
        else if (r < 45)
        {
            reward = new Item((short)ItemNames.DEO_LUNG_CO_VIET_NAM);
            reward.AddItemOption(new ItemOption(77, 10 + Utils.Utils.NextInt(6)));
            reward.AddItemOption(new ItemOption(103, 10 + Utils.Utils.NextInt(6)));
            reward.AddItemOption(new ItemOption(50, 10 + Utils.Utils.NextInt(6)));
            int[] option = { 5, 196, 197 };
            reward.AddItemOption(new ItemOption(option[Utils.Utils.NextInt(option.Length)], 1 + Utils.Utils.NextInt(5)));
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 6)));
            }
            player.AddItem(reward);
        }
        else if (r < 60)
        {
            reward = new Item((short)ItemCap1[Utils.Utils.NextInt(ItemCap1.Length)]);
            reward.SetDefaultOptions();
            player.AddItem(reward);
        }
        else if (r < 75)
        {
            reward = new Item((short)Utils.Utils.NextInt(ItemNames.NGOC_RONG_3_SAO, ItemNames.NGOC_RONG_7_SAO + 1));
            reward.SetDefaultOptions();
            player.AddItem(reward);
        }
        else if (r < 90)
        {
            int[] arr =
            {
                ItemNames.MANH_TRUNG_UY_XANH_LO, ItemNames.MANH_DOC_NHAN, ItemNames.MANH_DOI_TRUONG_VANG_956
            };
            reward = new Item((short)arr[Utils.Utils.NextInt(arr.Length)]);
            reward.SetDefaultOptions();
            player.AddItem(reward);
        }
        else if (r < 105)
        {
            reward = new Item((short)ItemNames.DANH_HIEU_QUOC_KHANH);
            reward.AddItemOption(new ItemOption(77, 3 + Utils.Utils.NextInt(6)));
            reward.AddItemOption(new ItemOption(103, 3 + Utils.Utils.NextInt(6)));
            reward.AddItemOption(new ItemOption(50, 3 + Utils.Utils.NextInt(6)));
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 6)));
            }
            player.AddItem(reward);
        }
        else
        {
            reward = new Item((short)ItemNames.SAO_VANG);
            reward.SetDefaultOptions();
            player.AddItem(reward);
        }
        player.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    private static void OpenBoxCaoCap(Player player, Item box)
    {
        int r = Utils.Utils.NextInt(100);
        int need = r < 10 ? 3 : 1;
        if (player.GetCountEmptyBag() < need)
        {
            player.Service.DialogMessage("Hành trang đã đầy");
            return;
        }
        player.RemoveItem(box.IndexUI, 1);
        if (r < 10)
        {
            for (int i = 0; i < 3; i++)
            {
                int id = ItemCap2[Utils.Utils.NextInt(ItemCap2.Length)];
                var it = new Item((short)id);
                it.SetDefaultOptions();
                player.AddItem(it);
            }
            player.Service.SendThongBao("Bạn nhận được Item cấp 2 x3");
            return;
        }
        Item reward;
        if (r < 20)
        {
            reward = new Item((short)ItemNames.CAI_TRANG_GOKU_AO_CO_VIET_NAM);
            AddBaseOptions(reward, 30, 36);
            int[] option = { 108, 196, 197 };
            reward.AddItemOption(new ItemOption(option[Utils.Utils.NextInt(option.Length)], 1 + Utils.Utils.NextInt(5)));
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 6)));
            }
        }
        else if (r < 30)
        {
            reward = new Item((short)ItemNames.HAO_QUANG_SAO_ROI);
            reward.AddItemOption(new ItemOption(77, 3 + Utils.Utils.NextInt(5)));
            reward.AddItemOption(new ItemOption(103, 3 + Utils.Utils.NextInt(5)));
            reward.AddItemOption(new ItemOption(50, 3 + Utils.Utils.NextInt(5)));
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 6)));
            }
        }
        else if (r < 40)
        {
            reward = new Item((short)ItemNames.MU_COI);
            reward.SetDefaultOptions();
        }
        else if (r < 50)
        {
            reward = new Item((short)ItemNames.SEN_HONG);
            reward.SetDefaultOptions();
        }
        else if (r < 60)
        {
            reward = new Item((short)ItemNames.NGOI_SAO_LAP_LANH);
            reward.SetDefaultOptions();
        }
        else if (r < 75)
        {
            reward = new Item((short)ItemNames.NU_HOA_SEN);
            reward.SetDefaultOptions();
        }
        else if (r < 90)
        {
            reward = new Item((short)ItemNames.TRAI_TIM_CHUNG_TAY);
            reward.SetDefaultOptions();
        }
        else
        {
            reward = new Item(1994);
            reward.SetDefaultOptions();
        }
        player.AddItem(reward);
        player.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    /// <summary>Đổi rương chữ được chọn thành chữ cụ thể.</summary>
    public static void SelectLetter(Player player, int id)
    {
        if (player is null)
        {
            return;
        }
        bool valid = false;
        foreach (int letter in AllLetters)
        {
            if (letter == id)
            {
                valid = true;
                break;
            }
        }
        if (!valid)
        {
            return;
        }
        if (player.GetCountEmptyBag() == 0)
        {
            player.Service.DialogMessage("Hành trang đã đầy");
            return;
        }
        Item? box = player.GetItemInBag(ItemNames.RUONG_CHU_DUOC_CHON);
        if (box is null)
        {
            return;
        }
        player.RemoveItem(box.IndexUI, 1);
        var reward = new Item((short)id);
        reward.SetDefaultOptions();
        player.AddItem(reward);
        player.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    /// <summary>Đổi bộ chữ (loại 1) hoặc bộ chữ kèm số 2-9 (loại 2) thành hộp quà.</summary>
    public static void Exchange(Player player, int type)
    {
        if (player is null)
        {
            return;
        }
        var items = new List<Item>();
        foreach (int id in AllLetters)
        {
            Item? it = player.GetItemInBag(id);
            if (it is null)
            {
                player.Service.SendThongBao("Bạn chưa có đủ chữ");
                return;
            }
            items.Add(it);
        }
        if (type == 2)
        {
            foreach (int id in Numbers)
            {
                Item? it = player.GetItemInBag(id);
                if (it is null)
                {
                    player.Service.SendThongBao("Bạn chưa có đủ chữ");
                    return;
                }
                items.Add(it);
            }
        }
        long needGold = type == 1 ? 500_000_000L : 3_000_000_000L;
        if (player.Gold < needGold)
        {
            player.Service.SendThongBao("Bạn không đủ vàng");
            return;
        }
        if (player.GetCountEmptyBag() == 0)
        {
            player.Service.DialogMessage("Hành trang đã đầy");
            return;
        }
        foreach (Item it in items)
        {
            player.RemoveItem(it.IndexUI, 1);
        }
        player.SubGold(needGold);
        int rewardId = type == 1 ? ItemNames.HOP_QUA_THUONG : ItemNames.HOP_QUA_CAO_CAP;
        var reward = new Item((short)rewardId);
        reward.SetDefaultOptions();
        player.AddItem(reward);
        player.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    /// <summary>Xử lý các khóa menu sự kiện Quốc Khánh (1400..1402).</summary>
    public static bool HandleMenu(Player player, int key, object? payload)
    {
        if (player is null)
        {
            return false;
        }
        switch (key)
        {
            case CommandMenu.RUONG_CHU_QUOC_KHANH:
                if (payload is int letterId)
                {
                    SelectLetter(player, letterId);
                }
                else if (payload is short shortId)
                {
                    SelectLetter(player, shortId);
                }
                return true;
            case CommandMenu.DOI_CHU_QUOC_KHANH:
                Exchange(player, 1);
                return true;
            case CommandMenu.DOI_CHU_QUOC_KHANH_29:
                Exchange(player, 2);
                return true;
            default:
                return false;
        }
    }
}
