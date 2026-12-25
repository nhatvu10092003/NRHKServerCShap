// ============================================================================
// Tệp: LuaThanEventService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sự kiện Lửa Thần: chế tạo ngọc đuốc bạc/vàng từ nguyên liệu và mở
//            đuốc để nhận thưởng, cộng dồn số lần thắp đuốc toàn máy chủ.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

/// <summary>Nghiệp vụ sự kiện Lửa Thần.</summary>
public static class LuaThanEventService
{
    private static readonly object Sync = new();
    private static readonly HashSet<Player> Participants = new();
    private static int _torchCount;

    /// <summary>Chế tạo ngọc đuốc bạc (loại 1) hoặc ngọc đuốc vàng (loại 2).</summary>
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
        Item? cui = player.GetItemInBag(ItemNames.CUI_KHO);
        Item? lua = player.GetItemInBag(ItemNames.NGON_LUA);
        Item? duoc = player.GetItemInBag(ItemNames.NGON_DUOC);
        if (type == 1)
        {
            if (cui is null || lua is null || duoc is null ||
                cui.Quantity < 5 || lua.Quantity < 5 || duoc.Quantity < 5 ||
                player.Gold < 500_000_000L)
            {
                player.Service.SendThongBao("Bạn không đủ nguyên liệu");
                return;
            }
            player.RemoveItem(cui.IndexUI, 5);
            player.RemoveItem(lua.IndexUI, 5);
            player.RemoveItem(duoc.IndexUI, 5);
            player.SubGold(500_000_000L);
            var item = new Item((short)ItemNames.NGOC_DUOC_LE_HOI_BAC);
            item.SetDefaultOptions();
            player.AddItem(item);
            player.Service.SendThongBao("Bạn nhận được " + item.Template.Name);
        }
        else if (type == 2)
        {
            Item? bar = player.GetItemInBag(ItemNames.THOI_VANG);
            if (cui is null || lua is null || duoc is null || bar is null ||
                cui.Quantity < 10 || lua.Quantity < 10 || duoc.Quantity < 10 || bar.Quantity < 5)
            {
                player.Service.SendThongBao("Bạn không đủ nguyên liệu");
                return;
            }
            player.RemoveItem(cui.IndexUI, 10);
            player.RemoveItem(lua.IndexUI, 10);
            player.RemoveItem(duoc.IndexUI, 10);
            player.RemoveItem(bar.IndexUI, 5);
            var item = new Item((short)ItemNames.NGON_DUOC_LE_HOI_VANG);
            item.SetDefaultOptions();
            player.AddItem(item);
            player.Service.SendThongBao("Bạn nhận được " + item.Template.Name);
        }
    }

    /// <summary>Xử lý dùng ngọc đuốc; trả về true nếu vật phẩm thuộc sự kiện.</summary>
    public static bool UseItem(Player player, Item item)
    {
        if (player is null || item is null)
        {
            return false;
        }
        if (player.GetCountEmptyBag() == 0)
        {
            player.Service.DialogMessage("Hành trang đã đầy");
            return false;
        }
        if (item.Id == ItemNames.NGOC_DUOC_LE_HOI_BAC)
        {
            player.RemoveItem(item.IndexUI, 1);
            OpenSilver(player);
            RegisterUse(player);
            return true;
        }
        if (item.Id == ItemNames.NGON_DUOC_LE_HOI_VANG)
        {
            player.RemoveItem(item.IndexUI, 1);
            OpenGold(player);
            RegisterUse(player);
            return true;
        }
        return false;
    }

    private static void RegisterUse(Player player)
    {
        List<Player>? rewarded = null;
        lock (Sync)
        {
            if (_torchCount == -1)
            {
                return;
            }
            Participants.Add(player);
            _torchCount++;
            if (_torchCount >= 2000)
            {
                rewarded = Participants.Where(p => p is not null).ToList();
                Participants.Clear();
                _torchCount = -1;
            }
        }
        if (rewarded is null)
        {
            return;
        }
        foreach (Player pl in rewarded)
        {
            var goldbar = new Item((short)ItemNames.THOI_VANG) { Quantity = Utils.Utils.NextInt(1, 6) };
            goldbar.SetDefaultOptions();
            pl.AddItem(goldbar);
            pl.Service.SendThongBao("Bạn nhận được x" + goldbar.Quantity + " Thỏi vàng");
        }
        SessionManager.ChatVip("Mừng server đạt 2000 ngọc đuốc được thắp , phần thưởng gửi tới mọi người");
    }

    private static void OpenSilver(Player p)
    {
        int r = Utils.Utils.NextInt(100);
        Item reward;
        if (r < 11)
        {
            reward = new Item((short)Utils.Utils.NextInt(ItemNames.NGOC_RONG_4_SAO, ItemNames.NGOC_RONG_7_SAO + 1));
            reward.SetDefaultOptions();
        }
        else if (r < 22)
        {
            reward = new Item((short)ItemNames._VAT_PHAM_KHANG_XINBATO);
            reward.SetDefaultOptions();
        }
        else if (r < 33)
        {
            reward = new Item((short)ItemNames.VAT_PHAM_KHANG_DRABULA);
            reward.SetDefaultOptions();
        }
        else if (r < 44)
        {
            reward = new Item((short)ItemNames.DA_BAO_VE_987);
            reward.SetDefaultOptions();
        }
        else if (r < 55)
        {
            reward = new Item((short)ItemNames.BANG_THACH);
            reward.SetDefaultOptions();
        }
        else if (r < 66)
        {
            reward = CreateCaiTrang();
        }
        else if (r < 77)
        {
            int[] arr = { 381, 382, 383, 384, 385 };
            reward = new Item((short)arr[Utils.Utils.NextInt(arr.Length)]);
            reward.SetDefaultOptions();
        }
        else if (r < 88)
        {
            reward = CreatePet();
        }
        else
        {
            reward = new Item((short)ItemNames.HON_LUA);
            reward.SetDefaultOptions();
        }
        p.AddItem(reward);
        p.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    private static void OpenGold(Player p)
    {
        int r = Utils.Utils.NextInt(100);
        Item reward;
        if (r < 12)
        {
            int[] arr = { 1021, 1022, 1023 };
            reward = new Item((short)arr[Utils.Utils.NextInt(arr.Length)]);
            reward.SetDefaultOptions();
        }
        else if (r < 25)
        {
            reward = new Item((short)ItemNames.NGOC_RONG_3_SAO);
            reward.SetDefaultOptions();
        }
        else if (r < 37)
        {
            reward = new Item((short)ItemNames.TINH_THACH);
            reward.SetDefaultOptions();
        }
        else if (r < 50)
        {
            reward = new Item((short)ItemNames.HOA_THACH);
            reward.SetDefaultOptions();
        }
        else if (r < 62)
        {
            reward = new Item((short)ItemNames.NGOC_THACH);
            reward.SetDefaultOptions();
        }
        else if (r < 75)
        {
            reward = new Item((short)ItemNames.KIM_THACH);
            reward.SetDefaultOptions();
        }
        else if (r < 87)
        {
            reward = new Item((short)ItemNames.HUYET_THACH);
            reward.SetDefaultOptions();
        }
        else
        {
            reward = new Item((short)ItemNames.HAC_HOA_AN);
            reward.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(1, 6)));
            reward.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(1, 6)));
            reward.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(1, 6)));
            int[] opt = { 5, 196, 197 };
            reward.AddItemOption(new ItemOption(opt[Utils.Utils.NextInt(opt.Length)], Utils.Utils.NextInt(5, 11)));
            if (Utils.Utils.IsTrue(90, 100))
            {
                reward.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 4)));
            }
        }
        p.AddItem(reward);
        p.Service.SendThongBao("Bạn nhận được " + reward.Template.Name);
    }

    private static Item CreateCaiTrang()
    {
        var item = new Item((short)ItemNames.CAI_TRANG_VEGETA);
        item.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(30, 36)));
        item.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(30, 36)));
        item.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(30, 36)));
        if (Utils.Utils.IsTrue(90, 100))
        {
            item.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 4)));
        }
        return item;
    }

    private static Item CreatePet()
    {
        int[] array = { 2252, ItemNames.PET_CA_XANH, ItemNames.PET_CA_CAM };
        int[] options = { 5, 196, 197 };
        int index = Utils.Utils.NextInt(array.Length);
        var item = new Item((short)array[index]);
        item.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(10, 16)));
        item.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(10, 16)));
        item.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(10, 16)));
        item.AddItemOption(new ItemOption(options[index], Utils.Utils.NextInt(5, 11)));
        if (Utils.Utils.IsTrue(95, 100))
        {
            item.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 4)));
        }
        return item;
    }
}
