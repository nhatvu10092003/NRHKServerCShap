// ============================================================================
// Tệp: TradeService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý giao dịch giữa hai người chơi: mời giao dịch, chấp nhận,
//            đưa vật phẩm/vàng vào giao dịch, khóa, đồng ý, hủy và ghi lịch sử.
// ============================================================================

using System.Text;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Social;

public enum TradeStatus : byte
{
    Normal = 0,
    GiaoDich = 1,
    KhoaGiaoDich = 2,
    DongYGiaoDich = 3
}

public sealed class TradeItemEntry
{
    public int Index { get; set; }
    public int Quantity { get; set; }
    public short ItemId { get; set; }
}

public sealed class TradeOfferOption
{
    public short Id { get; set; }
    public int Param { get; set; }
}

public sealed class TradeOfferLine
{
    public short ItemId { get; set; }
    public int Quantity { get; set; }
    public List<TradeOfferOption> Options { get; set; } = new();
}

public sealed class TradeOfferSnapshot
{
    public long Gold { get; set; }
    public List<TradeOfferLine> Items { get; set; } = new();
}

public static class TradeService
{
    private const int MinTradeLevel = 7;
    private const int TradeInviteCooldownMs = 20_000;
    private const long MaxGoldTrade = 500_000_000L;
    private const long TradeTimeoutMs = 10 * 60 * 1000L;
    private const byte IndexMoney = 255;

    private static readonly object TradeLock = new();
    private static readonly Timer TimeoutTimer = new(CleanupTimeout, null, 60_000, 60_000);

    public static void Handle(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.Session?.User is null)
            {
                return;
            }
            byte action = reader.ReadByte();
            if (action == 3)
            {
                Cancel(player);
                return;
            }
            if (!CheckCondition(player))
            {
                return;
            }
            switch (action)
            {
                case 0:
                case 1:
                {
                    if (reader.Available < 4)
                    {
                        return;
                    }
                    int targetId = reader.ReadInt();
                    InviteOrAccept(player, targetId, action == 0);
                    break;
                }
                case 2:
                    AddTradeItem(player, reader);
                    break;
                case 5:
                    Lock(player);
                    break;
                case 7:
                    Confirm(player);
                    break;
            }
        }
        catch (EndOfStreamException)
        {
            // Gói tin thiếu dữ liệu
        }
        catch (Exception ex)
        {
            Log.Error("TradeService.Handle", ex);
        }
    }

    public static void HandleShortcut(Player player, FastDataInputStream reader, byte action)
    {
        try
        {
            if (action == 3)
            {
                Cancel(player);
                return;
            }
            if (player.Session?.User is null)
            {
                return;
            }
            if (!CheckCondition(player))
            {
                return;
            }
            switch (action)
            {
                case 0:
                case 1:
                {
                    if (reader.Available < 4)
                    {
                        return;
                    }
                    int targetId = reader.ReadInt();
                    InviteOrAccept(player, targetId, action == 0);
                    break;
                }
                case 5:
                    Lock(player);
                    break;
                case 7:
                    Confirm(player);
                    break;
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("TradeService.HandleShortcut", ex);
        }
    }

    private static bool CheckCondition(Player player)
    {
        if (player.Session?.User is null)
        {
            return false;
        }
        if (player.Session.User.Activated == 0)
        {
            player.Service.SendThongBao("Tài khoản cần kích hoạt để có thể giao dịch");
            return false;
        }
        if (DragonBallServer.Current.Config.Game.Features.Maintenance)
        {
            player.Service.SendThongBao("Không thể thực hiện khi máy chủ sắp bảo trì");
            return false;
        }
        if (player.SocialIsDead())
        {
            return false;
        }
        if (player.SocialGetLevel() < MinTradeLevel)
        {
            player.Service.SendThongBao("Phải đạt cấp độ vệ binh trở lên mới có thể giao dịch");
            return false;
        }
        return true;
    }

    private static void InviteOrAccept(Player player, int targetId, bool isInvite)
    {
        Zone? zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        Player? target = zone.Players.ToList().FirstOrDefault(p => p.Id == targetId);
        if (target is null || ReferenceEquals(target, player))
        {
            player.Service.SendThongBao("Người này không còn trong khu vực.");
            return;
        }
        if (player.Session?.User is null || player.Session.User.Activated == 0)
        {
            player.Service.SendThongBao("Tài khoản cần kích hoạt để có thể giao dịch");
            return;
        }
        if (target.Session?.User is null || target.Session.User.Activated == 0)
        {
            player.Service.SendThongBao("Đối phương cần kích hoạt để có thể giao dịch");
            return;
        }
        if (player.IsTrading)
        {
            player.Service.SendThongBao("Bạn đang giao dịch với người khác");
            return;
        }
        if (target.SocialGetLevel() < MinTradeLevel)
        {
            return;
        }
        if (target.IsTrading)
        {
            player.Service.SendThongBao("Người này đang giao dịch với người khác");
            return;
        }
        if (target.SocialIsDead())
        {
            player.Service.SendThongBao("Người này đã kiệt sức");
            return;
        }
        if (isInvite)
        {
            if (target.SocialHasInvite("trade", player.Id))
            {
                player.Service.SendThongBao("Vui lòng thử lại sau ít phút");
                return;
            }
            target.SocialAddInvite("trade", player.Id, TradeInviteCooldownMs);
            target.Service.SendTradeInvite(player);
        }
        else
        {
            if (!player.SocialHasInvite("trade", target.Id))
            {
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            lock (TradeLock)
            {
                if (player.IsTrading || target.IsTrading)
                {
                    return;
                }
                SetupTradeState(player, target, now);
                SetupTradeState(target, player, now);
            }
            player.Service.SendTradeStart(target);
            target.Service.SendTradeStart(player);
        }
    }

    private static void SetupTradeState(Player player, Player other, long now)
    {
        player.Trader = other;
        player.GoldTrading = 0;
        player.TradeStatus = TradeStatus.GiaoDich;
        player.ItemsTrading = new List<TradeItemEntry>();
        player.LastTimeTrade = now;
    }

    private static void AddTradeItem(Player player, FastDataInputStream reader)
    {
        if (!player.IsTrading || player.TradeStatus != TradeStatus.GiaoDich)
        {
            return;
        }
        if (reader.Available < 5)
        {
            return;
        }
        byte rawIndex = reader.ReadByte();
        int num = reader.ReadInt();
        if (rawIndex == IndexMoney)
        {
            if (num < 0 || num > player.Gold || num > MaxGoldTrade)
            {
                return;
            }
            lock (TradeLock)
            {
                if (!player.IsTrading || player.TradeStatus != TradeStatus.GiaoDich)
                {
                    return;
                }
                player.GoldTrading = num;
            }
            return;
        }
        int index = rawIndex;
        if (index < 0 || index >= player.ItemBag.Length)
        {
            return;
        }
        Item? item = player.ItemBag[index];
        if (item is null)
        {
            return;
        }
        if (item.IsLock || item.Template.Lock || item.Quantity < num)
        {
            player.Service.SendTradeRejectItem(index);
            return;
        }
        if (num <= 0)
        {
            num = 1;
        }
        lock (TradeLock)
        {
            if (!player.IsTrading || player.TradeStatus != TradeStatus.GiaoDich)
            {
                return;
            }
            TradeItemEntry? existing = player.ItemsTrading.FirstOrDefault(e => e.Index == index);
            if (existing is null)
            {
                player.ItemsTrading.Add(new TradeItemEntry
                {
                    Index = index,
                    Quantity = num,
                    ItemId = item.Id
                });
            }
            else
            {
                existing.Quantity = num;
                existing.ItemId = item.Id;
            }
        }
    }

    public static void Lock(Player player)
    {
        Player? trader;
        TradeOfferSnapshot? snapshot;
        lock (TradeLock)
        {
            if (!player.IsTrading || player.TradeStatus != TradeStatus.GiaoDich)
            {
                return;
            }
            player.TradeStatus = TradeStatus.KhoaGiaoDich;
            trader = player.Trader;
            snapshot = BuildSnapshot(player);
        }
        if (trader is not null && snapshot is not null)
        {
            trader.Service.SendTradeLockInfo(snapshot);
        }
    }

    private static TradeOfferSnapshot BuildSnapshot(Player player)
    {
        var snapshot = new TradeOfferSnapshot
        {
            Gold = player.GoldTrading
        };
        foreach (TradeItemEntry entry in player.ItemsTrading.ToList())
        {
            if (entry.Index < 0 || entry.Index >= player.ItemBag.Length)
            {
                continue;
            }
            Item? item = player.ItemBag[entry.Index];
            if (item is null)
            {
                continue;
            }
            var line = new TradeOfferLine
            {
                ItemId = item.Id,
                Quantity = entry.Quantity
            };
            if (item.ItemOptions.Count > 0)
            {
                foreach (ItemOption option in item.ItemOptions)
                {
                    ItemOption formatted = option.Clone();
                    int param = formatted.FormatParam();
                    line.Options.Add(new TradeOfferOption { Id = (short)formatted.Id, Param = param });
                }
            }
            else
            {
                line.Options.Add(new TradeOfferOption { Id = 73, Param = 0 });
            }
            snapshot.Items.Add(line);
        }
        return snapshot;
    }

    public static void Confirm(Player player)
    {
        Player? trader;
        bool execute = false;
        lock (TradeLock)
        {
            if (!player.IsTrading || player.TradeStatus != TradeStatus.KhoaGiaoDich)
            {
                return;
            }
            player.TradeStatus = TradeStatus.DongYGiaoDich;
            trader = player.Trader;
            if (trader is not null && trader.TradeStatus == TradeStatus.DongYGiaoDich)
            {
                execute = true;
            }
        }
        if (trader is null)
        {
            return;
        }
        if (!execute)
        {
            player.Service.SendThongBao("Vui lòng chờ đối phương đồng ý");
            return;
        }
        ExecuteTrade(player, trader);
    }

    public static void Cancel(Player player)
    {
        Player? trader;
        lock (TradeLock)
        {
            if (!player.IsTrading || player.TradeStatus == TradeStatus.DongYGiaoDich)
            {
                return;
            }
            trader = player.Trader;
        }
        if (trader is not null)
        {
            trader.Service.SendThongBao("Giao dịch thất bại");
        }
        player.Service.SendThongBao("Giao dịch thất bại");
        if (trader is not null)
        {
            ClearTrade(trader);
        }
        ClearTrade(player);
    }

    public static void CancelOnMapChange(Player player)
    {
        try
        {
            Player? trader;
            lock (TradeLock)
            {
                if (!player.IsTrading)
                {
                    return;
                }
                trader = player.Trader;
            }
            if (trader is not null)
            {
                trader.Service.SendThongBao("Giao dịch thất bại");
            }
            player.Service.SendThongBao("Giao dịch thất bại");
            if (trader is not null)
            {
                ClearTrade(trader);
            }
            ClearTrade(player);
        }
        catch (Exception ex)
        {
            Log.Error("TradeService.CancelOnMapChange", ex);
        }
    }

    private static void ClearTrade(Player player)
    {
        bool sendClose;
        lock (TradeLock)
        {
            sendClose = player.TradeStatus != TradeStatus.DongYGiaoDich;
            player.Trader = null;
            player.GoldTrading = 0;
            player.ItemsTrading = new List<TradeItemEntry>();
            player.TradeStatus = TradeStatus.Normal;
        }
        if (sendClose)
        {
            player.Service.SendTradeClose();
        }
    }

    private static void ExecuteTrade(Player player, Player trader)
    {
        int status = 0;
        int maxQuantity = DragonBallServer.Current?.Config.Game.ItemQuantityMax ?? 1_000_000;
        if (maxQuantity <= 0)
        {
            maxQuantity = 1_000_000;
        }
        List<TradeItemEntry> playerItems = player.ItemsTrading.ToList();
        List<TradeItemEntry> traderItems = trader.ItemsTrading.ToList();
        long playerGold = player.GoldTrading;
        long traderGold = trader.GoldTrading;
        string before1 = BuildTradeString(player.ItemBag.Where(i => i is not null).Select(i => i!));
        string before2 = BuildTradeString(trader.ItemBag.Where(i => i is not null).Select(i => i!));

        bool error = false;
        if (playerGold > player.Gold || traderGold > trader.Gold)
        {
            error = true;
            status = 1;
        }
        if (!error)
        {
            foreach (TradeItemEntry entry in playerItems)
            {
                if (entry.Index < 0 || entry.Index >= player.ItemBag.Length)
                {
                    status = 4;
                    error = true;
                    break;
                }
                Item? item = player.ItemBag[entry.Index];
                if (item is null)
                {
                    status = 4;
                    error = true;
                    break;
                }
                int quantity = entry.Quantity;
                if (item.Id != entry.ItemId || quantity > item.Quantity)
                {
                    if ((quantity == 1 && item.Quantity != 0) || quantity != 1)
                    {
                        status = 2;
                        error = true;
                        break;
                    }
                }
                Item? existing = trader.SocialGetItemInBag(item.Id);
                if (existing is not null && existing.Quantity + quantity > maxQuantity)
                {
                    status = 3;
                    error = true;
                    break;
                }
            }
        }
        if (!error)
        {
            foreach (TradeItemEntry entry in traderItems)
            {
                if (entry.Index < 0 || entry.Index >= trader.ItemBag.Length)
                {
                    status = 7;
                    error = true;
                    break;
                }
                Item? item = trader.ItemBag[entry.Index];
                if (item is null)
                {
                    status = 7;
                    error = true;
                    break;
                }
                int quantity = entry.Quantity;
                if (item.Id != entry.ItemId || quantity > item.Quantity)
                {
                    if ((quantity == 1 && item.Quantity != 0) || quantity != 1)
                    {
                        status = 5;
                        error = true;
                        break;
                    }
                }
                Item? existing = player.SocialGetItemInBag(item.Id);
                if (existing is not null && existing.Quantity + quantity > maxQuantity)
                {
                    status = 6;
                    error = true;
                    break;
                }
            }
        }
        if (error)
        {
            trader.Service.SendThongBao("Giao dịch thất bại" + status);
            player.Service.SendThongBao("Giao dịch thất bại" + status);
            ClearTrade(trader);
            ClearTrade(player);
            return;
        }
        if (player.SocialGetSlotNullInBag() < traderItems.Count)
        {
            player.Service.SendThongBao("Hành trang đã đầy, không thể chứa thêm");
            trader.Service.SendThongBao("Hành trang đối phương đã đầy, không thể chứa thêm");
            ClearTrade(trader);
            ClearTrade(player);
            return;
        }
        if (trader.SocialGetSlotNullInBag() < playerItems.Count)
        {
            trader.Service.SendThongBao("Hành trang đã đầy, không thể chứa thêm");
            player.Service.SendThongBao("Hành trang đối phương đã đầy, không thể chứa thêm");
            ClearTrade(trader);
            ClearTrade(player);
            return;
        }

        if (traderGold > 0)
        {
            player.SocialAddGold(traderGold);
        }
        if (playerGold > 0)
        {
            player.SocialAddGold(-playerGold);
        }
        if (playerGold > 0)
        {
            trader.SocialAddGold(playerGold);
        }
        if (traderGold > 0)
        {
            trader.SocialAddGold(-traderGold);
        }

        var itemTrader1 = new List<Item>();
        var itemTrader2 = new List<Item>();
        foreach (TradeItemEntry entry in playerItems)
        {
            if (entry.Index < 0 || entry.Index >= player.ItemBag.Length)
            {
                continue;
            }
            Item? item = player.ItemBag[entry.Index];
            if (item is not null && (item.Id == entry.ItemId || entry.Quantity <= item.Quantity))
            {
                Item give = item.Clone();
                give.Quantity = entry.Quantity;
                itemTrader1.Add(give);
                trader.SocialAddItem(give);
                player.SocialRemoveItem(entry.Index, entry.Quantity);
            }
        }
        foreach (TradeItemEntry entry in traderItems)
        {
            if (entry.Index < 0 || entry.Index >= trader.ItemBag.Length)
            {
                continue;
            }
            Item? item = trader.ItemBag[entry.Index];
            if (item is not null && (item.Id == entry.ItemId || entry.Quantity <= item.Quantity))
            {
                Item give = item.Clone();
                give.Quantity = entry.Quantity;
                itemTrader2.Add(give);
                player.SocialAddItem(give);
                trader.SocialRemoveItem(entry.Index, entry.Quantity);
            }
        }

        trader.Service.SendThongBao("Giao dịch thành công");
        player.Service.SendThongBao("Giao dịch thành công");
        string after1 = BuildTradeString(player.ItemBag.Where(i => i is not null).Select(i => i!));
        string after2 = BuildTradeString(trader.ItemBag.Where(i => i is not null).Select(i => i!));
        string trade1 = BuildTradeString(itemTrader1);
        string trade2 = BuildTradeString(itemTrader2);
        SaveHistoryTrade(player.Name, trader.Name, before1, before2, after1, after2, trade1, trade2);
        try
        {
            player.SaveData();
            trader.SaveData();
        }
        catch (Exception ex)
        {
            Log.Error("TradeService.ExecuteTrade.SaveData", ex);
        }
        ClearTrade(trader);
        ClearTrade(player);
    }

    private static string BuildTradeString(IEnumerable<Item> items)
    {
        var builder = new StringBuilder();
        int lineLength = 0;
        foreach (Item item in items)
        {
            if (item is null)
            {
                continue;
            }
            string itemStr = $"[{item.Template.Name}-{item.Quantity}],";
            if (lineLength + itemStr.Length > 100)
            {
                builder.Append('\n');
                lineLength = 0;
            }
            builder.Append(itemStr);
            lineLength += itemStr.Length;
        }
        return builder.ToString();
    }

    private static void SaveHistoryTrade(string name1, string name2, string before1, string before2,
        string after1, string after2, string trade1, string trade2)
    {
        try
        {
            const string sql = "INSERT INTO nr_history_trade (item_bag_1_before, item_bag_2_before, " +
                "item_bag_1_after, item_bag_2_after, item_trade_1, item_trade_2, player_name_1, player_name_2, create_time) " +
                "VALUES (@b1, @b2, @a1, @a2, @t1, @t2, @p1, @p2, @ct)";
            Database.Database.ExecuteInsert(sql,
                Database.Database.Param("@b1", before1),
                Database.Database.Param("@b2", before2),
                Database.Database.Param("@a1", after1),
                Database.Database.Param("@a2", after2),
                Database.Database.Param("@t1", trade1),
                Database.Database.Param("@t2", trade2),
                Database.Database.Param("@p1", name1),
                Database.Database.Param("@p2", name2),
                Database.Database.Param("@ct", DateTime.Now));
        }
        catch (Exception ex)
        {
            Log.Error("TradeService.SaveHistoryTrade", ex);
        }
    }

    private static void CleanupTimeout(object? state)
    {
        try
        {
            long now = JavaTime.CurrentTimeMillis();
            var stale = new List<Player>();
            lock (TradeLock)
            {
                foreach (Player player in SessionManager.GetPlayers())
                {
                    if (player.IsTrading && player.TradeStatus != TradeStatus.DongYGiaoDich
                        && now - player.LastTimeTrade > TradeTimeoutMs)
                    {
                        stale.Add(player);
                    }
                }
            }
            foreach (Player player in stale)
            {
                try
                {
                    Player? trader;
                    lock (TradeLock)
                    {
                        if (!player.IsTrading || player.TradeStatus == TradeStatus.DongYGiaoDich)
                        {
                            continue;
                        }
                        trader = player.Trader;
                    }
                    if (trader is not null && trader.IsTrading)
                    {
                        trader.Service.SendThongBao("Giao dịch thất bại");
                        ClearTrade(trader);
                    }
                    player.Service.SendThongBao("Giao dịch thất bại");
                    ClearTrade(player);
                }
                catch (Exception ex)
                {
                    Log.Error("TradeService.CleanupTimeout.Player", ex);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("TradeService.CleanupTimeout", ex);
        }
    }
}
