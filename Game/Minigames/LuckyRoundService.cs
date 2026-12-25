// ============================================================================
// Tệp: LuckyRoundService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý vòng quay may mắn (LUCKY_ROUND): hiển thị vòng quay, trừ vé
//            hoặc thỏi vàng, bốc ngẫu nhiên phần thưởng theo tỉ lệ trong bảng
//            nr_lucky_wheel, tạo chỉ số đặc biệt và cất vào rương phần thưởng.
// ============================================================================

using System.Globalization;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

public static class LuckyRoundService
{
    public const byte TypeVongQuayThuong = 0;
    public const byte TypeVongQuayDacBiet = 1;
    public const byte TypeCapsuleKiBi = 2;

    public const byte TypePrice = 0;
    public const int Price = 1;
    public const short IdTicket = (short)ItemNames.VE_QUAY_NGOC_VANG;
    public const int MaxBoxCrackBall = 100;

    private static readonly int[] Images = { 419, 420, 421, 422, 423, 424, 425 };
    private static readonly object Sync = new();
    private static Dictionary<byte, List<LuckyWheelTemplate>>? _rewards;

    private static Dictionary<byte, List<LuckyWheelTemplate>> GetRewards()
    {
        lock (Sync)
        {
            if (_rewards is not null)
            {
                return _rewards;
            }
            var rewards = new Dictionary<byte, List<LuckyWheelTemplate>>();
            try
            {
                foreach (var row in Database.Database.Query(
                             "SELECT id, name, type, item_id, quantity, rate, expire FROM nr_lucky_wheel ORDER BY id"))
                {
                    var template = new LuckyWheelTemplate
                    {
                        Id = UserData.ToInt(row.GetValueOrDefault("id")),
                        Name = UserData.ToStr(row.GetValueOrDefault("name")),
                        Type = UserData.ToInt(row.GetValueOrDefault("type")),
                        ItemId = UserData.ToInt(row.GetValueOrDefault("item_id")),
                        Quantity = UserData.ToInt(row.GetValueOrDefault("quantity")),
                        Rate = ToDouble(row.GetValueOrDefault("rate")),
                        Expire = UserData.ToLong(row.GetValueOrDefault("expire"))
                    };
                    byte key = (byte)template.Type;
                    if (!rewards.TryGetValue(key, out var list))
                    {
                        list = new List<LuckyWheelTemplate>();
                        rewards[key] = list;
                    }
                    list.Add(template);
                }
            }
            catch (Exception ex)
            {
                Log.Error("LuckyRoundService.GetRewards", ex);
            }
            _rewards = rewards;
            return rewards;
        }
    }

    private static double ToDouble(object? value)
    {
        switch (value)
        {
            case null:
                return 0d;
            case double d:
                return d;
            case float f:
                return f;
            case decimal m:
                return (double)m;
            case int i:
                return i;
            case long l:
                return l;
            case string s:
                return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : 0d;
            default:
                return 0d;
        }
    }

    /// <summary>Chọn ngẫu nhiên phần thưởng theo trọng số (tỉ lệ) của vòng quay.</summary>
    private static LuckyWheelTemplate? PickReward(byte type)
    {
        var map = GetRewards();
        if (!map.TryGetValue(type, out var list) || list.Count == 0)
        {
            return null;
        }
        double total = 0d;
        foreach (var item in list)
        {
            if (item.Rate > 0d)
            {
                total += item.Rate;
            }
        }
        if (total <= 0d)
        {
            return list[Utils.Utils.NextInt(list.Count)];
        }
        double roll = Utils.Utils.Rand.NextDouble() * total;
        double acc = 0d;
        foreach (var item in list)
        {
            if (item.Rate <= 0d)
            {
                continue;
            }
            acc += item.Rate;
            if (roll < acc)
            {
                return item;
            }
        }
        return list[list.Count - 1];
    }

    /// <summary>Xử lý gói tin vòng quay may mắn (LUCKY_ROUND).</summary>
    public static void Handle(Player? player, Message? message)
    {
        var p = player;
        if (p is null || message is null)
        {
            return;
        }
        try
        {
            var box = CrackBallService.GetBox(p);
            if (box.Count > MaxBoxCrackBall)
            {
                p.Service.SendThongBao("Rương quá đầy, vui lòng thử lại sau");
                return;
            }
            var reader = message.Reader;
            if (reader.Available <= 0)
            {
                return;
            }
            int typePrice = reader.ReadByte();
            byte quantity = 0;
            if (reader.Available > 0)
            {
                quantity = reader.ReadByte();
            }
            if (typePrice == TypePrice)
            {
                Show(p);
            }
            else if (quantity > 0 && quantity <= 7)
            {
                Result(p, quantity);
            }
        }
        catch (Exception ex)
        {
            Log.Error("LuckyRoundService.Handle", ex);
        }
    }

    /// <summary>Gửi thông tin hiển thị vòng quay may mắn.</summary>
    public static void Show(Player player)
    {
        player.Service.SendLuckyRoundShow(Images, TypePrice, Price, IdTicket);
    }

    /// <summary>Thực hiện quay và nhận phần thưởng vào rương vòng quay.</summary>
    public static void Result(Player player, byte quantity)
    {
        try
        {
            if (quantity == 0 || quantity > 7)
            {
                return;
            }
            var service = player.Service;
            var bag = player.ItemBag;
            int numTicket = 0;
            int ticketIndex = player.GetIndexBagById(IdTicket);
            Item? ticket = ticketIndex >= 0 && bag is not null ? bag[ticketIndex] : null;
            if (ticket is not null)
            {
                numTicket = ticket.Quantity;
            }
            int q = quantity;
            if (numTicket > q)
            {
                numTicket = q;
            }
            q -= numTicket;
            if (TypePrice == 0)
            {
                int goldIndex = player.GetIndexBagById(ItemNames.THOI_VANG);
                Item? thoiVang = goldIndex >= 0 && bag is not null ? bag[goldIndex] : null;
                if (thoiVang is null || thoiVang.Quantity < q)
                {
                    service.SendThongBao("Bạn không đủ thỏi vàng");
                    return;
                }
                if (q > 0)
                {
                    player.RemoveItem(goldIndex, q);
                }
            }
            if (numTicket > 0)
            {
                int currentTicketIndex = player.GetIndexBagById(IdTicket);
                if (currentTicketIndex >= 0)
                {
                    player.RemoveItem(currentTicketIndex, numTicket);
                }
            }

            var bonusItems = new List<Item>(quantity);
            var icons = new List<short>(quantity);
            for (int i = 0; i < quantity; i++)
            {
                var reward = PickReward(TypeVongQuayThuong);
                if (reward is null)
                {
                    continue;
                }
                var template = ServerData.Current?.GetItemTemplate(reward.ItemId);
                if (template is null)
                {
                    Log.Warn($"LuckyRoundService.Result: không tìm thấy mẫu vật phẩm {reward.ItemId}");
                    continue;
                }
                var item = new Item(template.Id)
                {
                    Quantity = reward.Quantity > 0 ? reward.Quantity : 1
                };
                item.SetDefaultOptions();
                ApplySpecialOptions(item);
                if (reward.Expire != -1)
                {
                    item.AddItemOption(new ItemOption(93, (int)reward.Expire));
                }
                bonusItems.Add(item);
                icons.Add(template.IconId);
            }
            if (bonusItems.Count > 0)
            {
                CrackBallService.AddToBox(player, bonusItems);
            }
            service.SendLuckyRoundResult((byte)bonusItems.Count, icons);
            if (bonusItems.Count > 0)
            {
                player.SaveData();
            }
        }
        catch (Exception ex)
        {
            Log.Error("LuckyRoundService.Result", ex);
        }
    }

    /// <summary>Nạp số lượt quay và mốc thưởng đã nhận của nhân vật từ cơ sở dữ liệu.</summary>
    public static void LoadPoint(Player player)
    {
        try
        {
            var row = Database.Database.QueryFirst(
                "SELECT point, reward FROM nr_event_vqtd WHERE player_name = @name ORDER BY id LIMIT 1",
                Database.Database.Param("@name", player.Id.ToString()));
            if (row is null)
            {
                return;
            }
            player.NumberVongQuay = UserData.ToInt(row.GetValueOrDefault("point"));
            player.RewardMoc = UserData.ToInt(row.GetValueOrDefault("reward"));
        }
        catch (Exception ex)
        {
            Log.Error("LuckyRoundService.LoadPoint", ex);
        }
    }

    private static void AddPoint(Player player, int quantity)
    {
        try
        {
            var row = Database.Database.QueryFirst(
                "SELECT id, point FROM nr_event_vqtd WHERE player_name = @name ORDER BY id LIMIT 1",
                Database.Database.Param("@name", player.Id.ToString()));
            if (row is not null)
            {
                int id = UserData.ToInt(row.GetValueOrDefault("id"));
                int point = UserData.ToInt(row.GetValueOrDefault("point")) + quantity;
                Database.Database.Execute(
                    "UPDATE nr_event_vqtd SET point = @point, modify_date = @now WHERE id = @id",
                    Database.Database.Param("@point", point),
                    Database.Database.Param("@now", DateTime.Now),
                    Database.Database.Param("@id", id));
                player.NumberVongQuay = point;
            }
            else
            {
                Database.Database.Execute(
                    "INSERT INTO nr_event_vqtd (player_name, point, reward, create_date, modify_date) VALUES (@name, @point, 0, @now, @now)",
                    Database.Database.Param("@name", player.Id.ToString()),
                    Database.Database.Param("@point", quantity),
                    Database.Database.Param("@now", DateTime.Now));
                player.NumberVongQuay = quantity;
            }
        }
        catch (Exception ex)
        {
            Log.Error("LuckyRoundService.AddPoint", ex);
        }
    }

    private static bool SetRewardPoint(Player player, int point)
    {
        try
        {
            int affected = Database.Database.Execute(
                "UPDATE nr_event_vqtd SET reward = @reward, modify_date = @now WHERE player_name = @name",
                Database.Database.Param("@reward", point),
                Database.Database.Param("@now", DateTime.Now),
                Database.Database.Param("@name", player.Id.ToString()));
            return affected > 0;
        }
        catch (Exception ex)
        {
            Log.Error("LuckyRoundService.SetRewardPoint", ex);
            return false;
        }
    }

    /// <summary>Quay vòng quay Thượng Đế: trừ vé/thỏi vàng, thêm phần thưởng vào rương phụ và cộng lượt quay.</summary>
    public static void VqtdResult(Player player, int quantity)
    {
        try
        {
            if (quantity <= 0)
            {
                return;
            }
            var service = player.Service;
            if (TypePrice == 0)
            {
                int ticketIndex = player.GetIndexBagById(IdTicket);
                Item? ticket = ticketIndex >= 0 ? player.ItemBag[ticketIndex] : null;
                if (ticket is null || ticket.Quantity < quantity)
                {
                    int goldIndex = player.GetIndexBagById(ItemNames.THOI_VANG);
                    Item? goldBar = goldIndex >= 0 ? player.ItemBag[goldIndex] : null;
                    if (goldBar is null || goldBar.Quantity < quantity)
                    {
                        service.ServerMessage2("Bạn không đủ thỏi vàng");
                        return;
                    }
                    player.RemoveItem(goldIndex, quantity);
                }
                else
                {
                    player.RemoveItem(ticketIndex, quantity);
                }
            }
            var rewards = new List<Item>(quantity);
            for (int i = 0; i < quantity; i++)
            {
                if (player.GetCountEmptyBag() < 1)
                {
                    service.SendThongBao("Hành trang không đủ chỗ trống!");
                    break;
                }
                Item? reward = CreateVqtdReward();
                if (reward is not null)
                {
                    rewards.Add(reward);
                }
            }
            if (rewards.Count > 0)
            {
                CrackBallService.AddToBox(player, rewards);
            }
            service.ServerMessage2("Bạn đã nhận được phần thưởng, hãy nhận vật phẩm và tiếp tục tham gia vòng quay");
            AddPoint(player, quantity);
            player.SaveData();
        }
        catch (Exception ex)
        {
            Log.Error("LuckyRoundService.VqtdResult", ex);
        }
    }

    private static Item CreateVqtdReward()
    {
        int roll = Utils.Utils.NextInt(10000);
        if (roll < 1900)
        {
            return CreateDefaultItem(Utils.Utils.NextInt(ItemNames.DA_LUC_BAO, ItemNames.DA_THACH_ANH_TIM + 1), 1);
        }
        roll -= 1900;
        if (roll < 100)
        {
            return new Item(ItemNames.TOM_CHIEN_GION) { Quantity = 1 };
        }
        roll -= 100;
        if (roll < 300)
        {
            var item = new Item(ItemNames.CAI_TRANG_GOHAN_BEAST) { Quantity = 1 };
            item.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(30, 36)));
            item.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(30, 36)));
            item.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(30, 36)));
            item.AddItemOption(new ItemOption(94, Utils.Utils.NextInt(15, 21)));
            if (!Utils.Utils.IsTrue(10, 100))
            {
                item.AddItemOption(new ItemOption(93, VqtdDays()));
            }
            return item;
        }
        roll -= 300;
        if (roll < 500)
        {
            var item = new Item(ItemNames.CAI_TRANG_THO_DAU_BAC) { Quantity = 1 };
            item.AddItemOption(new ItemOption(101, Utils.Utils.NextInt(30, 101)));
            item.AddItemOption(new ItemOption(93, Utils.Utils.IsTrue(1, 3) ? 3 : 1));
            return item;
        }
        roll -= 500;
        if (roll < 1700)
        {
            return CreateDefaultItem(Utils.Utils.NextInt(ItemNames.NGOC_RONG_5_SAO, ItemNames.NGOC_RONG_7_SAO + 1), 1);
        }
        roll -= 1700;
        if (roll < 300)
        {
            var item = new Item(ItemNames.LUOI_HAI_THAN_CHET) { Quantity = 1 };
            item.AddItemOption(new ItemOption(77, 10 + Utils.Utils.NextInt(6)));
            item.AddItemOption(new ItemOption(103, 10 + Utils.Utils.NextInt(6)));
            item.AddItemOption(new ItemOption(50, 10 + Utils.Utils.NextInt(6)));
            item.AddItemOption(new ItemOption(94, 5 + Utils.Utils.NextInt(6)));
            if (!Utils.Utils.IsTrue(10, 100))
            {
                item.AddItemOption(new ItemOption(93, VqtdDays()));
            }
            return item;
        }
        roll -= 300;
        if (roll < 300)
        {
            var item = new Item(ItemNames.PET_MEO_HOANG_THUONG) { Quantity = 1 };
            item.AddItemOption(new ItemOption(77, 10 + Utils.Utils.NextInt(6)));
            item.AddItemOption(new ItemOption(103, 10 + Utils.Utils.NextInt(6)));
            item.AddItemOption(new ItemOption(50, 10 + Utils.Utils.NextInt(6)));
            if (!Utils.Utils.IsTrue(10, 100))
            {
                item.AddItemOption(new ItemOption(93, VqtdDays()));
            }
            return item;
        }
        roll -= 300;
        if (roll < 300)
        {
            return new Item(ItemNames.DUI_GA_THOM_NGON) { Quantity = 1 };
        }
        roll -= 300;
        if (roll < 1600)
        {
            int[] shards =
            {
                ItemNames.MANH_KHUNG_LONG, ItemNames.MANH_LON_LOI, ItemNames.MANH_QUY_DAT,
                ItemNames.MANH_KHUNG_LONG_ME, ItemNames.MANH_LON_LOI_ME, ItemNames.MANH_QUY_DAT_ME,
                ItemNames.MANH_THAN_LAN_BAY, ItemNames.MANH_PHI_LONG, ItemNames.MANH_QUY_BAY,
                ItemNames.MANH_LINH_DOC_NHAN, ItemNames.MANH_LINH_DOC_NHAN2, ItemNames.MANH_SOI_XAM,
                ItemNames.MANH_TRUNG_UY_TRANG, ItemNames.MANH_NINJA_AO_TIM, ItemNames.MANH_TRUNG_UY_XANH_LO,
                ItemNames.MANH_DOC_NHAN
            };
            return CreateDefaultItem(shards[Utils.Utils.NextInt(shards.Length)], 1);
        }
        roll -= 1600;
        if (roll < 300)
        {
            return new Item(ItemNames.DA_BAO_VE_987) { Quantity = 1 };
        }
        roll -= 300;
        if (roll < 200)
        {
            return CreateDefaultItem(Utils.Utils.NextInt(ItemNames.SAO_PHA_LE_DAME_TO_HP, ItemNames.SAO_PHA_LE_TNSM + 1), 1);
        }
        roll -= 200;
        if (roll < 1400)
        {
            return new Item(ItemNames.VANG) { Quantity = 5_000_000 + Utils.Utils.NextInt(15_000_001) };
        }
        roll -= 1400;
        if (roll < 700)
        {
            return CreateDefaultItem(ItemNames.NGOC_RONG_4_SAO, 1);
        }
        roll -= 700;
        if (roll < 100)
        {
            return CreateDefaultItem(ItemNames.NGOC_RONG_3_SAO, 1);
        }
        roll -= 100;
        if (roll < 300)
        {
            var item = new Item(ItemNames.CAI_TRANG_VEGETA_THOITRANG) { Quantity = 1 };
            item.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(30, 36)));
            item.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(30, 36)));
            item.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(30, 36)));
            item.AddItemOption(new ItemOption(5, Utils.Utils.NextInt(1, 16)));
            if (!Utils.Utils.IsTrue(10, 100))
            {
                item.AddItemOption(new ItemOption(93, VqtdDays()));
            }
            return item;
        }
        return new Item(ItemNames.VANG) { Quantity = 5_000_000 + Utils.Utils.NextInt(15_000_001) };
    }

    private static int VqtdDays() => Utils.Utils.NextInt(1, 4);

    private static Item CreateDefaultItem(int id, int quantity)
    {
        var item = new Item((short)id) { Quantity = quantity };
        item.SetDefaultOptions();
        return item;
    }

    private static void AddReward(Player player, Item item)
    {
        player.AddItem(item);
    }

    /// <summary>Nhận thưởng mốc vòng quay Thượng Đế theo số lượt đã quay.</summary>
    public static void ClaimMilestone(Player player, int point)
    {
        var service = player.Service;
        if (player.GetSlotNullInBag() < 12)
        {
            service.ServerMessage2("Bạn cần ít nhất 12 ô trống để nhận thưởng");
            return;
        }
        if (point is not (100 or 200 or 500 or 1000 or 3000))
        {
            service.ServerMessage2("Bạn chưa đủ lượt quay để nhận thưởng");
            return;
        }
        if (player.NumberVongQuay < point)
        {
            service.ServerMessage2($"Bạn còn thiếu {point - player.NumberVongQuay} lượt để nhận thưởng mốc này\n");
            return;
        }
        if (player.RewardMoc >= point)
        {
            service.ServerMessage2(" Bạn đã nhận thưởng mốc này rồi ");
            return;
        }
        if (!SetRewardPoint(player, point))
        {
            service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        player.RewardMoc = point;
        switch (point)
        {
            case 100:
                AddReward(player, CreateDefaultItem(
                    Utils.Utils.NextInt(ItemNames.SAO_PHA_LE_DAME_TO_HP, ItemNames.SAO_PHA_LE_TNSM + 1), 3));
                AddReward(player, CreateDefaultItem(
                    Utils.Utils.NextInt(ItemNames.BANH_PUDDING, ItemNames.SUSHI + 1), 5));
                AddReward(player, new Item(ItemNames.CUONG_NO) { Quantity = 1 });
                AddReward(player, new Item(ItemNames.BO_HUYET) { Quantity = 1 });
                AddReward(player, new Item(ItemNames.BO_KHI) { Quantity = 1 });
                break;
            case 200:
            {
                var shark = new Item(ItemNames.CA_MAP_SIEU_VIET) { Quantity = 1 };
                shark.AddItemOption(new ItemOption(77, 8));
                shark.AddItemOption(new ItemOption(103, 8));
                shark.AddItemOption(new ItemOption(50, 8));
                AddReward(player, shark);
                AddReward(player, new Item(ItemNames.CUONG_NO_2) { Quantity = 1 });
                AddReward(player, new Item(ItemNames.BO_HUYET_2) { Quantity = 1 });
                AddReward(player, new Item(ItemNames.BO_KHI_2) { Quantity = 1 });
                break;
            }
            case 500:
            {
                var title = new Item(ItemNames.DANH_HIEU_THAN_THOAI) { Quantity = 1 };
                title.AddItemOption(new ItemOption(77, 8));
                title.AddItemOption(new ItemOption(103, 8));
                title.AddItemOption(new ItemOption(50, 8));
                AddReward(player, title);
                for (int id = ItemNames.NGOC_RONG_THIEN_MENH_1_SAO; id <= ItemNames.NGOC_RONG_THIEN_MENH_1_SAO + 6; id++)
                {
                    AddReward(player, CreateDefaultItem(id, 2));
                }
                break;
            }
            case 1000:
            {
                var costume = new Item(ItemNames.CAI_TRANG_SIEU_THAN) { Quantity = 1 };
                costume.AddItemOption(new ItemOption(77, 20));
                costume.AddItemOption(new ItemOption(103, 20));
                costume.AddItemOption(new ItemOption(50, 20));
                costume.AddItemOption(new ItemOption(47, 450));
                costume.AddItemOption(new ItemOption(33, 0));
                AddReward(player, costume);
                var title = new Item(ItemNames.DANH_HIEU_THAN_THOAI) { Quantity = 1 };
                title.AddItemOption(new ItemOption(77, 8));
                title.AddItemOption(new ItemOption(103, 8));
                title.AddItemOption(new ItemOption(50, 8));
                AddReward(player, title);
                for (int i = 0; i < 7; i++)
                {
                    AddReward(player, CreateDefaultItem(ItemNames.NGOC_RONG_THIEN_MENH_1_SAO + i, 3));
                }
                var aura = new Item(ItemNames.HAO_QUANG_2230) { Quantity = 1 };
                aura.AddItemOption(new ItemOption(77, 3));
                aura.AddItemOption(new ItemOption(103, 3));
                aura.AddItemOption(new ItemOption(50, 3));
                AddReward(player, aura);
                break;
            }
            case 3000:
            {
                var costume = new Item(2254) { Quantity = 1 };
                costume.AddItemOption(new ItemOption(77, 40));
                costume.AddItemOption(new ItemOption(103, 40));
                costume.AddItemOption(new ItemOption(50, 40));
                AddReward(player, costume);
                var title = new Item(2354) { Quantity = 1 };
                title.AddItemOption(new ItemOption(77, 8));
                title.AddItemOption(new ItemOption(103, 8));
                title.AddItemOption(new ItemOption(50, 8));
                AddReward(player, title);
                for (int i = 0; i < 7; i++)
                {
                    AddReward(player, CreateDefaultItem(ItemNames.NGOC_RONG_THIEN_MENH_1_SAO + i, 10));
                }
                for (int id = 1021; id <= 1023; id++)
                {
                    AddReward(player, new Item((short)id) { Quantity = 10 });
                }
                var aura = new Item(2353) { Quantity = 1 };
                aura.AddItemOption(new ItemOption(77, 5));
                aura.AddItemOption(new ItemOption(103, 5));
                aura.AddItemOption(new ItemOption(50, 5));
                AddReward(player, aura);
                break;
            }
        }
        service.ServerMessage2($"Bạn vừa nhận được phần thưởng từ mốc {point}, hãy kiểm tra hành trang của mình");
        player.SaveData();
    }

    private static void ApplySpecialOptions(Item item)
    {
        int id = item.Id;
        switch (id)
        {
            case ItemNames.CAI_TRANG_SIEU_THAN:
            case ItemNames.CAI_TRANG_THO_BUNMA_SEXY:
                item.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(21) + 40));
                item.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(21) + 40));
                item.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(21) + 40));
                item.AddItemOption(new ItemOption(14, Utils.Utils.NextInt(11) + 5));
                item.AddItemOption(new ItemOption(5, Utils.Utils.NextInt(21) + 40));
                if (Utils.Utils.NextInt(9) != 0)
                {
                    item.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(5) + 3));
                }
                break;

            case ItemNames.CAN_DAU_VAN_NGU_SAC:
            case ItemNames.NGOC_THO:
            case ItemNames.LUOI_HAI_THAN_CHET:
            case ItemNames.CANH_DOI_DRACULA:
                item.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(3, 21)));
                item.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(3, 21)));
                item.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(3, 21)));
                if (Utils.Utils.NextInt(9) != 0)
                {
                    item.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(3, 8)));
                }
                break;

            default:
                break;
        }
    }
}
