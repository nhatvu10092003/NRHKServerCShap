// ============================================================================
// Tệp: ConsignmentService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý sạp ký gửi vật phẩm (KIGUI): đăng bán, hủy bán, nhận tiền,
//            mua vật phẩm, hiển thị sạp theo tab, hết hạn sau 24 giờ và trừ hạn
//            sử dụng vật phẩm mỗi ngày mới.
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

/// <summary>Một vật phẩm ký gửi trong một tab của sạp.</summary>
public sealed class ConsignmentShopItemView
{
    public short TemplateId { get; set; }
    public int Id { get; set; }
    public int Price { get; set; }
    public int Quantity { get; set; }
    public byte Status { get; set; }
    public bool IsSeller { get; set; }
    public List<ItemOption> Options { get; set; } = new();
}

/// <summary>Một tab trong giao diện sạp ký gửi.</summary>
public sealed class ConsignmentTabView
{
    public string Name { get; set; } = string.Empty;
    public List<ConsignmentShopItemView> Items { get; set; } = new();
}

/// <summary>Vật phẩm ký gửi đang được quản lý trong bộ nhớ.</summary>
public sealed class ConsignmentItem
{
    public long DatabaseId { get; set; }
    public int Id => (int)DatabaseId;
    public int SellerId { get; set; }
    public int BuyerId { get; set; } = -1;
    public string Status { get; set; } = ConsignmentService.StatusOnSale;
    public Item Item { get; set; } = new();
    public int Price { get; set; }
    public DateTime? CreateTime { get; set; }
    public DateTime? BuyTime { get; set; }
    public DateTime? ReceiveTime { get; set; }
    public bool IsDirty { get; set; }
    public object Lock { get; } = new();
}

public sealed class ConsignmentService
{
    public const string StatusOnSale = "ON_SALE";
    public const string StatusSold = "SOLD";
    public const string StatusExpired = "EXPIRED";
    public const string StatusCancelSale = "CANCEL_SALE";
    public const string StatusReceivedMoney = "RECEIVED_MONEY";
    public const string StatusExpired24H = "EXPIRED_24H";

    public const string BagFullMessage = "Hành trang đã đầy, không thể chứa thêm";

    private const long GoldFee = 200000000L;
    private const int MaxPrice = 5000;
    private const long Expiry24Hours = 24L * 60 * 60 * 1000;

    private static readonly string[] TabNames = { "Trang\nbị", "Sự\nkiện", "Linh\ntinh", "Đang\nbán" };
    private static readonly Lazy<ConsignmentService> LazyInstance = new(() => new ConsignmentService());

    public static ConsignmentService Instance => LazyInstance.Value;

    private readonly object _sync = new();
    private readonly Dictionary<long, ConsignmentItem> _items = new();
    private readonly ConsignmentRepository _repository = new();
    private bool _loaded;
    private bool _loopStarted;

    private ConsignmentService()
    {
        _lastDay = Utils.Utils.GetVietnamNow().Date;
    }

    private DateTime _lastDay;

    /// <summary>Nạp danh sách ký gửi từ cơ sở dữ liệu (gọi một lần).</summary>
    public void Initialize()
    {
        EnsureLoaded();
    }

    private void EnsureLoaded()
    {
        lock (_sync)
        {
            EnsureLoadedLocked();
        }
    }

    private void EnsureLoadedLocked()
    {
        if (_loaded)
        {
            return;
        }
        _loaded = true;
        try
        {
            var records = _repository.FindByStatuses(new[] { StatusOnSale, StatusSold, StatusExpired24H });
            foreach (var record in records)
            {
                var item = CreateItem((short)record.ItemId, record.Quantity, record.Options);
                var entry = new ConsignmentItem
                {
                    DatabaseId = record.Id,
                    SellerId = record.SellerId,
                    BuyerId = record.BuyerId,
                    Status = record.Status,
                    Item = item,
                    Price = record.Price,
                    CreateTime = record.CreateTime,
                    BuyTime = record.BuyTime,
                    ReceiveTime = record.ReceiveTime
                };
                _items[entry.DatabaseId] = entry;
            }
        }
        catch (Exception ex)
        {
            Log.Error("ConsignmentService.EnsureLoaded", ex);
        }
        StartBackgroundLoopLocked();
    }

    private void StartBackgroundLoopLocked()
    {
        if (_loopStarted)
        {
            return;
        }
        _loopStarted = true;
        Task.Run(async () =>
        {
            while (true)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(1)).ConfigureAwait(false);
                    CheckExpiredItemsByTime();
                    DateTime today = Utils.Utils.GetVietnamNow().Date;
                    bool newDay = today != _lastDay;
                    if (newDay)
                    {
                        _lastDay = today;
                        UpdateNewDay();
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("ConsignmentService.BackgroundLoop", ex);
                }
            }
        });
    }

    private static DateTime Now() => JavaTime.FromMillis(JavaTime.CurrentTimeMillis());

    /// <summary>Tạo vật phẩm ký gửi từ mã vật phẩm, số lượng và chuỗi chỉ số JSON.</summary>
    public static Item CreateItem(short itemId, int quantity, string? optionsJson)
    {
        var item = new Item(itemId)
        {
            Quantity = quantity
        };
        item.ItemOptions.Clear();
        if (!string.IsNullOrWhiteSpace(optionsJson))
        {
            try
            {
                var options = JsonSerializer.Deserialize<List<ItemOption>>(optionsJson);
                if (options is not null)
                {
                    foreach (var option in options)
                    {
                        item.ItemOptions.Add(new ItemOption(option.Id, option.Param));
                    }
                }
            }
            catch (JsonException ex)
            {
                Log.Error("ConsignmentService.CreateItem", ex);
            }
        }
        return item;
    }

    /// <summary>Xử lý gói tin sạp ký gửi (KIGUI).</summary>
    public void Handle(Player? player, Message? message)
    {
        var p = player;
        if (p is null || message is null)
        {
            return;
        }
        try
        {
            var reader = message.Reader;
            if (reader.Available <= 0)
            {
                return;
            }
            byte type = reader.ReadByte();
            if (type == 0)
            {
                int index = reader.ReadByte();
                int quantity = reader.ReadInt();
                int price = reader.ReadInt();
                AddItem(p, index, quantity, price);
            }
            else if (type == 1)
            {
                int id = reader.ReadInt();
                GetItem(p, id);
            }
            else if (type == 2)
            {
                int id = reader.ReadInt();
                BuyItem(p, id);
            }
        }
        catch (Exception ex)
        {
            Log.Error("ConsignmentService.Handle", ex);
        }
    }

    /// <summary>Đưa vật phẩm trong hành trang lên sạp ký gửi.</summary>
    public void AddItem(Player player, int index, int quantity, int price)
    {
        EnsureLoaded();
        lock (_sync)
        {
            try
            {
                if (player.IsTrading)
                {
                    return;
                }
                var bag = player.ItemBag;
                if (bag is null || index < 0 || index >= bag.Length)
                {
                    return;
                }
                var item = bag[index];
                if (item is null)
                {
                    return;
                }
                bool upToUp = item.Template.IsUpToUp();
                if (quantity < 1 && upToUp)
                {
                    return;
                }
                if (quantity < 0 && !upToUp)
                {
                    return;
                }
                if (player.Gold < GoldFee)
                {
                    player.Service.SendThongBao("Bạn không đủ vàng để ký");
                    return;
                }
                if (price < 1)
                {
                    player.Service.SendThongBao("Giá kí phải từ 1 thỏi vàng trở lên");
                    return;
                }
                if (price > MaxPrice)
                {
                    player.Service.SendThongBao("Chỉ có thể ký tối đa 5000 thỏi vàng");
                    return;
                }
                if (!IsCanSaleToConsignment(item))
                {
                    player.Service.SendThongBao("Không thể kí vật phẩm này");
                    return;
                }
                if (item.Quantity < quantity)
                {
                    player.Service.SendThongBao("Số lượng không đủ");
                    return;
                }

                DateTime createTime = Now();
                string optionsJson = JsonSerializer.Serialize(item.ItemOptions);
                long recordId = _repository.Insert(player.Id, StatusOnSale, item.Template.Id, quantity, optionsJson, price, -1, createTime);
                var entry = new ConsignmentItem
                {
                    DatabaseId = recordId,
                    SellerId = player.Id,
                    BuyerId = -1,
                    Status = StatusOnSale,
                    Item = CreateItem(item.Template.Id, quantity, optionsJson),
                    Price = price,
                    CreateTime = createTime
                };
                _items[entry.DatabaseId] = entry;
                player.SubGold(GoldFee);
                player.RemoveItem(index, quantity);
                ShowShop(player);
                player.Service.SendThongBao("Treo bán vật phẩm thành công");
                player.SaveData();
            }
            catch (Exception ex)
            {
                Log.Error("ConsignmentService.AddItem", ex);
            }
        }
    }

    /// <summary>Hủy bán và nhận lại vật phẩm, hoặc nhận tiền khi vật phẩm đã bán được.</summary>
    public void GetItem(Player player, int id)
    {
        EnsureLoaded();
        lock (_sync)
        {
            try
            {
                if (!_items.TryGetValue(id, out var entry) || entry.SellerId != player.Id)
                {
                    return;
                }
                lock (entry.Lock)
                {
                    if (player.IsBagFull())
                    {
                        player.Service.SendThongBao(BagFullMessage);
                        return;
                    }
                    if (entry.Status == StatusOnSale || entry.Status == StatusExpired24H)
                    {
                        var item = entry.Item.Clone();
                        if (player.AddItem(item))
                        {
                            entry.Status = StatusCancelSale;
                            entry.ReceiveTime = Now();
                            entry.IsDirty = true;
                            SaveItem(entry);
                            player.Service.SendThongBao("Hủy bán vật phẩm thành công");
                            ShowShop(player);
                            player.SaveData();
                        }
                    }
                    else if (entry.Status == StatusSold)
                    {
                        entry.Status = StatusReceivedMoney;
                        entry.IsDirty = true;
                        var goldItem = new Item((short)ItemNames.THOI_VANG);
                        goldItem.SetDefaultOptions();
                        goldItem.Quantity = (int)(entry.Price * 0.98);
                        player.AddItem(goldItem);
                        SaveItem(entry);
                        player.Service.SendThongBao($"Bạn nhận được {entry.Price} thỏi vàng");
                        ShowShop(player);
                        player.SaveData();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("ConsignmentService.GetItem", ex);
            }
        }
    }

    /// <summary>Mua một vật phẩm đang rao bán trên sạp ký gửi.</summary>
    public void BuyItem(Player player, int itemId)
    {
        EnsureLoaded();
        lock (_sync)
        {
            try
            {
                if (!_items.TryGetValue(itemId, out var entry) || entry.SellerId == player.Id)
                {
                    return;
                }
                lock (entry.Lock)
                {
                    if (player.IsBagFull())
                    {
                        player.Service.SendThongBao(BagFullMessage);
                        return;
                    }
                    if (entry.Status != StatusOnSale)
                    {
                        player.Service.SendThongBao("Vật phẩm đã được bán, hủy bán hoặc hết hạn sử dụng");
                        return;
                    }
                    int expiry = GetExpiry(entry.Item);
                    if (expiry != -1 && expiry <= 0)
                    {
                        player.Service.SendThongBao("Vật phẩm đã hết hạn sử dụng");
                        return;
                    }
                    var thoiVang = player.GetThoiVangCanTrade();
                    if (thoiVang is null || thoiVang.Quantity < entry.Price)
                    {
                        player.Service.SendThongBao("Bạn không đủ thỏi vàng");
                        return;
                    }
                    int remainThoiVang = thoiVang.Quantity - entry.Price;
                    player.RemoveItem(thoiVang.IndexUI, entry.Price);
                    player.AddItem(entry.Item.Clone());
                    entry.Status = StatusSold;
                    entry.BuyerId = player.Id;
                    entry.BuyTime = Now();
                    entry.IsDirty = true;
                    SaveItem(entry);
                    if (remainThoiVang > 1)
                    {
                        player.Service.SendThongBao($"Bạn nhận được x{entry.Item.Quantity} {entry.Item.Template.Name}");
                    }
                    else
                    {
                        player.Service.SendThongBao($"Bạn nhận được {entry.Item.Template.Name}");
                    }
                    ShowShop(player);
                    player.SaveData();
                }
            }
            catch (Exception ex)
            {
                Log.Error("ConsignmentService.BuyItem", ex);
            }
        }
    }

    /// <summary>Mở giao diện sạp ký gửi cho nhân vật.</summary>
    public void OpenShop(Player player)
    {
        EnsureLoaded();
        ShowShop(player);
    }

    private static byte GetTab(ConsignmentItem entry, Player player)
    {
        if (entry.SellerId == player.Id
            && (entry.Status == StatusOnSale || entry.Status == StatusSold || entry.Status == StatusExpired24H))
        {
            return 3;
        }
        int type = entry.Item.Template.Type;
        if (type < 5)
        {
            return 0;
        }
        return type == 27 ? (byte)1 : (byte)2;
    }

    /// <summary>Gửi danh sách vật phẩm ký gửi theo bốn tab cho nhân vật.</summary>
    public void ShowShop(Player player)
    {
        lock (_sync)
        {
            try
            {
                var buckets = new List<ConsignmentItem>[4];
                for (int i = 0; i < buckets.Length; i++)
                {
                    buckets[i] = new List<ConsignmentItem>();
                }
                foreach (var entry in _items.Values.OrderBy(e => e.DatabaseId))
                {
                    bool include = entry.Status == StatusOnSale
                                   || (entry.SellerId == player.Id && (entry.Status == StatusSold || entry.Status == StatusExpired24H));
                    if (!include)
                    {
                        continue;
                    }
                    byte tab = GetTab(entry, player);
                    if (tab < buckets.Length)
                    {
                        buckets[tab].Add(entry);
                    }
                }
                var tabs = new List<ConsignmentTabView>(buckets.Length);
                for (int i = 0; i < buckets.Length; i++)
                {
                    var tab = new ConsignmentTabView { Name = TabNames[i] };
                    foreach (var entry in buckets[i])
                    {
                        var view = new ConsignmentShopItemView
                        {
                            TemplateId = entry.Item.Template.Id,
                            Id = entry.Id,
                            Price = entry.Price,
                            Quantity = entry.Item.Quantity,
                            Status = entry.Status == StatusOnSale || entry.Status == StatusExpired24H ? (byte)0 : (byte)1,
                            IsSeller = entry.SellerId == player.Id
                        };
                        foreach (var option in entry.Item.ItemOptions)
                        {
                            view.Options.Add(new ItemOption(option.Id, option.Param));
                        }
                        tab.Items.Add(view);
                    }
                    tabs.Add(tab);
                }
                player.Service.SendConsignmentShop(tabs);
            }
            catch (Exception ex)
            {
                Log.Error("ConsignmentService.ShowShop", ex);
            }
        }
    }

    private void SaveItem(ConsignmentItem entry)
    {
        if (!entry.IsDirty)
        {
            return;
        }
        entry.IsDirty = false;
        try
        {
            string optionsJson = JsonSerializer.Serialize(entry.Item.ItemOptions);
            _repository.Update(entry.DatabaseId, entry.BuyerId, entry.Status, optionsJson, entry.BuyTime, entry.ReceiveTime);
        }
        catch (Exception ex)
        {
            entry.IsDirty = true;
            Log.Error("ConsignmentService.SaveItem", ex);
        }
    }

    /// <summary>Kiểm tra vật phẩm có được phép đưa lên sạp ký gửi hay không.</summary>
    public static bool IsCanSaleToConsignment(Item item)
    {
        if (item is null)
        {
            return false;
        }
        int id = item.Template.Id;
        int type = item.Template.Type;
        if (id == 457)
        {
            return false;
        }
        if (id == ItemNames.QUA_TRUNG)
        {
            return true;
        }
        if (id == 992)
        {
            return true;
        }
        if (id >= 663 && id <= 667)
        {
            return false;
        }
        if (id == 1021 || id == 1022 || id == 1023 || (id >= 381 && id <= 384))
        {
            return true;
        }
        if (id == 987)
        {
            return true;
        }
        if (type < 5 && item.Template.Level == 13)
        {
            return true;
        }
        if (type == 29)
        {
            return true;
        }
        if (type == 30 || type == 14 || type == 12)
        {
            return true;
        }
        foreach (var option in item.ItemOptions)
        {
            if (option.Id == 86)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Lấy giá trị hạn sử dụng (chỉ số 93), trả về -1 nếu không có.</summary>
    public static int GetExpiry(Item item)
    {
        if (item is null)
        {
            return -1;
        }
        foreach (var option in item.ItemOptions)
        {
            if (option.Id == 93)
            {
                return option.Param;
            }
        }
        return -1;
    }

    /// <summary>Chuyển các vật phẩm đang bán quá 24 giờ sang trạng thái chờ nhận lại.</summary>
    public void CheckExpiredItemsByTime()
    {
        lock (_sync)
        {
            try
            {
                long currentTime = JavaTime.CurrentTimeMillis();
                foreach (var entry in _items.Values)
                {
                    if (entry.Status != StatusOnSale)
                    {
                        continue;
                    }
                    lock (entry.Lock)
                    {
                        if (entry.Status != StatusOnSale || entry.CreateTime is null)
                        {
                            continue;
                        }
                        long timeSinceCreated = currentTime - JavaTime.ToMillis(entry.CreateTime.Value);
                        if (timeSinceCreated > Expiry24Hours)
                        {
                            entry.Status = StatusExpired24H;
                            entry.IsDirty = true;
                            SaveItem(entry);
                            Log.Info($"Vật phẩm ký gửi {entry.DatabaseId} đã quá 24 giờ - người bán: {entry.SellerId}, giá: {entry.Price}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("ConsignmentService.CheckExpiredItemsByTime", ex);
            }
        }
    }

    /// <summary>Giảm hạn sử dụng vật phẩm đang bán khi sang ngày mới.</summary>
    public void UpdateNewDay()
    {
        lock (_sync)
        {
            try
            {
                foreach (var entry in _items.Values)
                {
                    if (entry.Status != StatusOnSale)
                    {
                        continue;
                    }
                    lock (entry.Lock)
                    {
                        if (entry.Status != StatusOnSale)
                        {
                            continue;
                        }
                        foreach (var option in entry.Item.ItemOptions)
                        {
                            if (option.Id != 93)
                            {
                                continue;
                            }
                            option.Param--;
                            entry.IsDirty = true;
                            if (option.Param <= 0)
                            {
                                entry.Status = StatusExpired;
                            }
                            break;
                        }
                        SaveItem(entry);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("ConsignmentService.UpdateNewDay", ex);
            }
        }
    }
}
