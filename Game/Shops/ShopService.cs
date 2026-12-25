// ============================================================================
// Tệp: ShopService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mô hình cửa hàng (Shop, ShopTab, ShopItem) và nghiệp vụ mua bán vật
//            phẩm, cửa hàng kỹ năng, cửa hàng đặc biệt theo dữ liệu thật từ DB.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Minigames;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Shops;

/// <summary>Một vật phẩm đang bày bán trong cửa hàng.</summary>
public sealed class ShopItem
{
    public ItemTemplate Template { get; set; } = new();
    public long BuyGold { get; set; }
    public int BuyGem { get; set; }
    public short IconSpec { get; set; }
    public int BuySpec { get; set; }
    public bool IsNew { get; set; }
    public bool IsPreview { get; set; }
    public int Expired { get; set; } = -1;
    public List<ItemOption> Options { get; set; } = new();
    public long PowerRequire { get; set; }
    public string Reason { get; set; } = string.Empty;

    public ShopItem CloneForSale(bool triplePrice = false)
    {
        var copy = new ShopItem
        {
            Template = ShopService.CloneTemplate(Template),
            BuyGold = BuyGold * (triplePrice ? 3 : 1),
            BuyGem = BuyGem * (triplePrice ? 3 : 1),
            IconSpec = IconSpec,
            BuySpec = BuySpec,
            IsNew = IsNew,
            IsPreview = IsPreview,
            Expired = Expired,
            PowerRequire = PowerRequire,
            Reason = Reason
        };
        copy.Template.Options = Options.Select(o => o.Clone()).ToList();
        copy.Options = Options.Select(o => o.Clone()).ToList();
        return copy;
    }
}

/// <summary>Một thẻ trong cửa hàng, phân loại vật phẩm theo hành tinh.</summary>
public sealed class ShopTab
{
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }

    private readonly List<ShopItem> _traiDat = new();
    private readonly List<ShopItem> _namec = new();
    private readonly List<ShopItem> _xayda = new();
    private readonly List<ShopItem> _all = new();

    public void AddItem(ShopItem item)
    {
        if (item.Template is null)
        {
            return;
        }
        switch (item.Template.Gender)
        {
            case 0:
                _traiDat.Add(item);
                break;
            case 1:
                _namec.Add(item);
                break;
            case 2:
                _xayda.Add(item);
                break;
            default:
                _all.Add(item);
                break;
        }
    }

    public IEnumerable<ShopItem> AllItems => _traiDat.Concat(_namec).Concat(_xayda).Concat(_all);

    public List<ShopItem> GetListItems(Player player)
    {
        var list = new List<ShopItem>();
        if (Type == 0)
        {
            switch (player.Gender)
            {
                case 0:
                    list.AddRange(_traiDat);
                    break;
                case 1:
                    list.AddRange(_namec);
                    break;
                case 2:
                    list.AddRange(_xayda);
                    break;
            }
        }
        else if (Type == 1)
        {
            list.AddRange(_traiDat);
            list.AddRange(_namec);
            list.AddRange(_xayda);
        }

        int magicLevel = player.MagicTree?.Level ?? 0;
        foreach (var item in _all)
        {
            ShopItem result = item;
            if (item.Template.Id == 293)
            {
                if (magicLevel <= 1)
                {
                    continue;
                }
                if (magicLevel > 2)
                {
                    int[] ids = { 294, 295, 296, 297, 298, 299, 596, 597 };
                    int idx = Math.Clamp(magicLevel - 3, 0, ids.Length - 1);
                    ItemTemplate? replacement = ServerData.Current?.GetItemTemplate(ids[idx]);
                    if (replacement is not null)
                    {
                        ShopItem? replaced = ShopService.CreateMagicTreeShopItem(item, replacement, magicLevel > 6);
                        result = replaced ?? item;
                    }
                }
            }
            list.Add(result);
        }
        return list;
    }
}

/// <summary>Cửa hàng gắn với một NPC hoặc mã cửa hàng đặc biệt.</summary>
public sealed class Shop
{
    public int NpcId { get; set; }
    public int TypeShop { get; set; }
    public bool CanBuyMore { get; set; } = true;
    public bool IsItemCmsShop { get; set; }
    public List<ShopTab> Tabs { get; set; } = new();

    public List<ShopItem> GetListItems(Player player)
    {
        var list = new List<ShopItem>();
        foreach (var tab in Tabs)
        {
            list.AddRange(tab.GetListItems(player));
        }
        return list;
    }
}

/// <summary>Nghiệp vụ cửa hàng: nạp dữ liệu, mở cửa hàng, mua và bán vật phẩm.</summary>
public static class ShopService
{
    private static readonly object SyncLock = new();
    private static bool _loaded;
    private static readonly Dictionary<int, Shop> Shops = new();

    /// <summary>Sao chép mẫu vật phẩm để tránh làm biến đổi dữ liệu dùng chung.</summary>
    public static ItemTemplate CloneTemplate(ItemTemplate source)
    {
        var clone = new ItemTemplate
        {
            Id = source.Id,
            Type = source.Type,
            Gender = source.Gender,
            Name = source.Name,
            Description = source.Description,
            Level = source.Level,
            Require = source.Require,
            ResalePrice = source.ResalePrice,
            IconId = source.IconId,
            Part = source.Part,
            IsUpToUpFlag = source.IsUpToUpFlag,
            Head = source.Head,
            Body = source.Body,
            Leg = source.Leg,
            MountId = source.MountId,
            Lock = source.Lock
        };
        foreach (var option in source.Options)
        {
            clone.Options.Add(option.Clone());
        }
        return clone;
    }

    /// <summary>Tạo vật phẩm đậu thần thay thế theo cấp cây đậu, giữ nguyên giá và nhãn mới.</summary>
    internal static ShopItem? CreateMagicTreeShopItem(ShopItem source, ItemTemplate replacement, bool triple)
    {
        ShopItem? replaced = source.CloneForSale(triple);
        replaced.Template = CloneTemplate(replacement);
        replaced.Template.Options = source.Options.Select(o => o.Clone()).ToList();
        replaced.Options = replaced.Template.Options.Select(o => o.Clone()).ToList();
        return replaced;
    }

    private static void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }
        lock (SyncLock)
        {
            if (_loaded)
            {
                return;
            }
            var repository = new ShopRepository();
            List<ShopDefinition> definitions = repository.LoadDefinitions();
            var tableCache = new Dictionary<string, List<ShopItemRecord>>();
            foreach (var definition in definitions)
            {
                string cacheKey = definition.Table + "|" + definition.TypeShop;
                if (!tableCache.TryGetValue(cacheKey, out var records))
                {
                    records = repository.LoadItems(definition.Table, definition.TypeShop);
                    tableCache[cacheKey] = records;
                }
                Shop shop = BuildShop(definition, records);
                Shops[definition.NpcId] = shop;
            }
            _loaded = true;
        }
    }

    private static Shop BuildShop(ShopDefinition definition, List<ShopItemRecord> records)
    {
        var shop = new Shop
        {
            NpcId = definition.NpcId,
            TypeShop = definition.TypeShop,
            CanBuyMore = definition.CanBuyMore
        };
        foreach (var tabDef in definition.Tabs)
        {
            shop.Tabs.Add(new ShopTab { Name = tabDef.Name, Type = tabDef.Type });
        }
        foreach (var record in records)
        {
            if (record.Tab < 0 || record.Tab >= shop.Tabs.Count)
            {
                continue;
            }
            ItemTemplate? baseTemplate = ServerData.Current?.GetItemTemplate(record.ItemId);
            if (baseTemplate is null)
            {
                continue;
            }
            ItemTemplate template = CloneTemplate(baseTemplate);
            if (record.Options.Count > 0)
            {
                template.Options = record.Options.Select(o => o.Clone()).ToList();
            }
            if (record.Expired != -1)
            {
                template.Options.Add(new ItemOption(93, record.Expired));
            }
            if (template.Id == 457)
            {
                template.ResalePrice = (int)Math.Clamp(record.BuyGold, int.MinValue, int.MaxValue);
            }
            var item = new ShopItem
            {
                Template = template,
                BuyGold = record.BuyGold,
                BuyGem = record.BuyGem,
                IconSpec = record.IconSpec,
                BuySpec = record.BuySpec,
                IsNew = record.IsNew,
                IsPreview = record.IsPreview,
                Expired = record.Expired,
                Options = template.Options.Select(o => o.Clone()).ToList()
            };
            shop.Tabs[record.Tab].AddItem(item);
        }
        return shop;
    }

    /// <summary>Lấy cửa hàng theo mã NPC (7/8/9 dùng cửa hàng chung mã -1).</summary>
    public static Shop? GetShop(int npcId)
    {
        EnsureLoaded();
        if (npcId == 7 || npcId == 8 || npcId == 9)
        {
            npcId = -1;
        }
        return Shops.TryGetValue(npcId, out var shop) ? shop : null;
    }

    /// <summary>Cửa hàng kỹ năng của Uron: chỉ gồm sách kỹ năng chưa học hoặc còn nâng cấp được.</summary>
    public static Shop? GetSkillShop(Player player)
    {
        Shop? baseShop = GetShop(16);
        if (baseShop is null)
        {
            return null;
        }
        var skillShop = new Shop
        {
            NpcId = 16,
            TypeShop = 1,
            CanBuyMore = baseShop.CanBuyMore
        };
        int tabCount = Math.Min(3, baseShop.Tabs.Count);
        for (int i = 0; i < tabCount; i++)
        {
            ShopTab sourceTab = baseShop.Tabs[i];
            var tab = new ShopTab { Name = sourceTab.Name, Type = sourceTab.Type };
            foreach (var item in sourceTab.GetListItems(player))
            {
                var book = ItemUseService.GetSkillBook(item.Template.Id);
                if (book is null)
                {
                    continue;
                }
                Skill? learned = player.Skills.FirstOrDefault(s => s.Template is not null && s.Template.Id == book.Id);
                if (learned is null || learned.Point < book.Level)
                {
                    ShopItem copy = item.CloneForSale();
                    if (copy.PowerRequire == 0)
                    {
                        Skill? skillLevel = ItemUseService.FindPlayerSkill(player, book.Id, book.Level);
                        copy.PowerRequire = skillLevel?.PowerRequire ?? 0;
                    }
                    tab.AddItem(copy);
                }
            }
            skillShop.Tabs.Add(tab);
        }
        return skillShop;
    }

    /// <summary>Xử lý gói ITEM_BUY từ máy khách.</summary>
    public static void BuyItemMessage(Player player, Message message)
    {
        if (player is null || message is null)
        {
            return;
        }
        if (player.IsDead() || player.IsTrading)
        {
            return;
        }
        var reader = message.Reader;
        if (reader.Available < 7)
        {
            return;
        }
        byte type = reader.ReadByte();
        short itemId = reader.ReadShort();
        int quantity = reader.ReadInt();
        if (quantity <= 0)
        {
            return;
        }
        BuyItem(player, type, itemId, quantity);
    }

    /// <summary>Nghiệp vụ mua vật phẩm trong cửa hàng hiện tại của người chơi.</summary>
    public static void BuyItem(Player player, byte type, short itemID, int quantity)
    {
        Shop? shop = player.CurrentShop;
        if (shop is null)
        {
            return;
        }
        int maxQuantity = player.GetMaxItemQuantity();
        if (quantity > maxQuantity)
        {
            player.Service.SendThongBao("Chỉ có thể mua hoặc chứa tối đa " + maxQuantity);
            return;
        }
        int typeShop = shop.TypeShop;
        if (typeShop == 1)
        {
            BuySkillBook(player, shop, itemID, quantity);
            return;
        }
        if (typeShop == 4)
        {
            if (shop.IsItemCmsShop)
            {
                ItemCmsService.HandleShopAction(player, type, itemID);
            }
            else
            {
                HandleCrackBallShop(player, type, itemID);
            }
            return;
        }

        if (player.GetCountEmptyBag() == 0)
        {
            player.Service.SendThongBao("Hành trang không đủ ô trống");
            return;
        }

        ShopItem? item = shop.GetListItems(player).FirstOrDefault(it => it.Template.Id == itemID);
        if (item is null)
        {
            return;
        }

        if (shop.NpcId == -2)
        {
            player.HeadDefault = (short)item.Template.Part;
            if (!player.IsMask)
            {
                player.Head = player.HeadDefault;
                player.Service.SetItemBody();
                player.BroadcastLoadBody();
            }
            player.Service.ServerMessage2("Hớt tóc thành công.");
            return;
        }

        if (item.IconSpec == 7223)
        {
            if (player.ClanRef is null)
            {
                return;
            }
            ClanMemberInfo? clanMember = player.ClanRef.GetMember(player.Id);
            if (clanMember is null)
            {
                return;
            }
            if (clanMember.CurrClanPoint < item.BuySpec * quantity)
            {
                player.Service.ServerMessage2("Bạn không có đủ capsule cá nhân");
                return;
            }
        }

        long buyGold = item.BuyGold * quantity;
        long buyGem = item.BuyGem * quantity;
        long buySpecial = (long)item.BuySpec * quantity;

        if (type == 0 && item.BuyGold == 0)
        {
            return;
        }
        if (type == 1 && item.BuyGem == 0)
        {
            return;
        }
        if (type == 5 && item.BuySpec == 0)
        {
            return;
        }
        if (ItemUseService.IsHuyDiet(item.Template.Id))
        {
            quantity = 1;
        }

        int timeMul = 1;
        long date = 3600000L;
        int npcId = shop.NpcId;
        if (npcId == 2001)
        {
            timeMul = 4;
            date = 28800000L;
        }
        else if (npcId == 2002)
        {
            timeMul = 100;
            date = 2592000000L;
        }
        buyGold *= timeMul;
        buyGem *= timeMul;

        if (buyGold < 0 || buyGem < 0 || buySpecial < 0)
        {
            return;
        }

        if (player.TaskMain is not null)
        {
            if (item.Template.Id == 379 && player.TaskMain.Id < 25)
            {
                player.Service.DialogMessage("Bạn chưa thể mua lúc này , hãy tiếp tục hoàn thành nhiệm vụ \nHoàn thành nhiệm vụ Xên tại Thị trấn Ginder");
                return;
            }
            if (item.Template.Id == 2268 && player.TaskMain.Id < 21)
            {
                player.Service.DialogMessage("Bạn chưa thể mua lúc này , hãy tiếp tục hoàn thành nhiệm vụ\nHoàn thành nhiệm vụ Tiểu đội Sát thủ");
                return;
            }
            if (item.Template.Id is 880 or 881 or 882 && player.TaskMain.Id < 25)
            {
                player.Service.DialogMessage("Bạn chưa thể mua lúc này , hãy tiếp tục hoàn thành nhiệm vụ\nHoàn thành nhiệm vụ Xên tại Thị trấn Ginder");
                return;
            }
        }

        if (item.Template.Id == 711 && !ItemUseService.FindQuyLaoKame(player))
        {
            player.Service.SendThongBao("Bạn cần mua Cải trang Quy Lão Kame trước tiên");
            return;
        }

        if (ItemUseService.IsHuyDiet(item.Template.Id))
        {
            buyGold = 0;
            int foodId = ItemUseService.GetThucAn(player);
            if (foodId == -1)
            {
                player.Service.SendThongBao("Bạn không có đủ thức ăn");
                return;
            }
            int foodIndex = player.GetIndexBagById(foodId);
            Item? food = foodIndex != -1 ? player.ItemBag[foodIndex] : null;
            if (player.Gold < 500_000_000)
            {
                player.Service.SendThongBao("Bạn không có đủ vàng");
                return;
            }
            if (food is null)
            {
                player.Service.SendThongBao("Bạn không có đủ thức ăn");
                return;
            }
            if (food.Quantity < 99)
            {
                player.Service.SendThongBao("Bạn không có đủ " + food.Template.Name);
                return;
            }
            int itemTLId = ItemUseService.ShopBillByGender(item.Template.Id);
            int itemTLIndex = player.GetIndexBagById(itemTLId);
            Item? itemTL = itemTLIndex != -1 ? player.ItemBag[itemTLIndex] : null;
            if (itemTL is null)
            {
                player.Service.SendThongBao("Bạn không có đồ thần linh tương ứng");
                return;
            }
            player.RemoveItem(food.IndexUI, 99);
            player.RemoveItem(itemTL.IndexUI, quantity);
        }

        if (item.IconSpec == 7223)
        {
            if (player.ClanRef is null)
            {
                return;
            }
        }
        if (item.IconSpec == 9650)
        {
            if (buySpecial > int.MaxValue)
            {
                player.Service.SendThongBao("Số lượng quá nhiều");
                return;
            }
            int index = player.GetIndexBagById(2356);
            Item? ticket = index != -1 ? player.ItemBag[index] : null;
            if (ticket is null)
            {
                player.Service.SendThongBao("Bạn không có vé tích điểm");
                return;
            }
            if (ticket.Quantity < buySpecial)
            {
                player.Service.SendThongBao("Bạn không có vé đủ tích điểm");
                return;
            }
            player.RemoveItem(ticket.IndexUI, (int)buySpecial);
        }
        if (item.IconSpec == 4028)
        {
            if (buySpecial > int.MaxValue)
            {
                player.Service.SendThongBao("Số lượng quá nhiều");
                return;
            }
            int index = player.GetIndexBagById(457);
            Item? goldBar = index != -1 ? player.ItemBag[index] : null;
            if (goldBar is null)
            {
                player.Service.SendThongBao("Bạn không có thỏi vàng");
                return;
            }
            if (goldBar.Quantity < buySpecial)
            {
                player.Service.SendThongBao("Bạn không có đủ thỏi vàng");
                return;
            }
            player.RemoveItem(goldBar.IndexUI, (int)buySpecial);
        }
        if (item.IconSpec == 930)
        {
            if (player.Gold < buySpecial)
            {
                player.Service.SendThongBao("Bạn không có đủ vàng");
                return;
            }
            player.SubGold(buySpecial);
        }
        if (item.IconSpec == 861)
        {
            if (player.DiamondLock < buySpecial)
            {
                player.Service.SendThongBao("Bạn không có đủ Hồng ngọc");
                return;
            }
            player.SubDiamondLock((int)buySpecial);
        }
        if (buyGold > 0 && player.Gold < buyGold)
        {
            player.Service.SendThongBao("Bạn không có đủ vàng");
            return;
        }

        if (itemID == 517 || itemID == 518)
        {
            if (item.Template.Require > player.Info.Power)
            {
                player.Service.ServerMessage2("Bạn không đủ sức mạnh để thực hiện.");
                return;
            }
            for (int i = 0; i < quantity; i++)
            {
                if (itemID == 517)
                {
                    if (player.NumberCellBag >= 100)
                    {
                        player.Service.ServerMessage2("Hành trang chỉ có thể mở rộng tối đa 100 ô.");
                        return;
                    }
                    player.ExpandBag(1);
                }
                else
                {
                    if (player.NumberCellBox >= 100)
                    {
                        player.Service.ServerMessage2("Rương đồ chỉ có thể mở rộng tối đa 100 ô.");
                        return;
                    }
                    player.ExpandBox(1);
                }
            }
            player.SubGold(buyGold);
            player.SubDiamond((int)buyGem);
            player.Service.Buy();
            player.SaveData();
            return;
        }

        if (itemID == 453)
        {
            if (player.ShipData == 1)
            {
                player.Service.ServerMessage2("Bạn đã có Chiến thuyền Tennis.");
                return;
            }
            player.ShipData = 1;
            player.SubGold(buyGold);
            player.SubDiamond((int)buyGem);
            player.Service.Buy();
            player.Service.ServerMessage2($"Mua thành công {item.Template.Name}");
            player.SaveData();
            return;
        }

        if (item.Template.Type == 13)
        {
            if (npcId == 67)
            {
                date = 10 * 60000L * quantity;
            }
            player.AddOrExtendAmulet(item.Template.Id, date);
            player.CurrentShop = shop;
            player.Service.ViewShop(shop, player);
            player.SubGold(buyGold);
            player.SubDiamond((int)buyGem);
            player.Service.Buy();
            player.Service.SendThongBao($"Mua thành công {item.Template.Name}");
            player.SaveData();
            return;
        }

        int adjustedQuantity = quantity;
        int finalItemID = itemID;
        if (itemID == 193 || itemID == 361)
        {
            adjustedQuantity *= 10;
        }
        else if (itemID == 293)
        {
            finalItemID = 13;
            adjustedQuantity *= 30;
        }
        else if (itemID >= 294 && itemID <= 299)
        {
            finalItemID = itemID - 234;
            adjustedQuantity *= 30;
        }
        else if (itemID == 596)
        {
            finalItemID = 352;
            adjustedQuantity *= 30;
        }
        else if (itemID == 597)
        {
            finalItemID = 523;
            adjustedQuantity *= 30;
        }

        int quantityOption = -1;
        foreach (var o in item.Options)
        {
            if (o is not null && o.Id == 31)
            {
                quantityOption = o.Param;
            }
        }
        if (quantityOption != -1)
        {
            adjustedQuantity *= quantityOption;
        }

        var itemBuy = new Item((short)finalItemID);
        itemBuy.ItemOptions.Clear();
        bool flag = false;
        foreach (var o in item.Options)
        {
            var option = new ItemOption(o.Id, o.Param);
            if (o.Id == 1 || o.Id == 31 || o.Id == 11 || o.Id == 12 || o.Id == 13)
            {
                if (quantityOption == -1)
                {
                    option.Param *= adjustedQuantity;
                    flag = true;
                }
            }
            if (ItemUseService.IsHuyDiet(itemBuy.Template.Id) && o.Id != 21)
            {
                option.Param += option.Param * Utils.Utils.NextInt(16) / 100;
            }
            itemBuy.AddItemOption(option);
        }

        if (itemBuy.Template.Id == 934)
        {
            itemBuy.ItemOptions.Clear();
            itemBuy.SetDefaultOptions();
        }

        if (ItemUseService.IsHuyDiet(itemBuy.Template.Id))
        {
            int optionId = 0;
            int random = Utils.Utils.NextInt(100);
            int itemGender = itemBuy.Template.Gender == 3 ? player.Gender : itemBuy.Template.Gender;
            if (itemGender == 0 || itemGender == 2)
            {
                if (random < 33)
                {
                    optionId = 103;
                }
                else if (random < 66)
                {
                    optionId = 50;
                }
                else
                {
                    optionId = 77;
                }
            }
            if (itemGender == 1)
            {
                if (random < 33)
                {
                    optionId = 77;
                }
                else if (random < 66)
                {
                    optionId = 50;
                }
                else
                {
                    optionId = 103;
                }
            }
            int param = (DragonBallServer.Current?.Config?.Server?.Id ?? 1) == 1
                ? 5
                : Utils.Utils.NextInt(1, 6);
            itemBuy.AddItemOption(new ItemOption(optionId, param));
            itemBuy.AddItemOption(new ItemOption(30, 0));
        }

        if (!itemBuy.Template.IsUpToUp() && quantity > 1)
        {
            int successfulPurchases = 0;
            for (int i = 0; i < quantity; i++)
            {
                Item itemClone = itemBuy.Clone();
                itemClone.ItemOptions.Clear();
                foreach (var o in itemBuy.ItemOptions)
                {
                    itemClone.ItemOptions.Add(o.Clone());
                }
                if (player.AddItem(itemClone))
                {
                    player.SubGold(buyGold / quantity);
                    player.SubDiamond((int)(buyGem / quantity));
                    if (item.IconSpec == 7223)
                    {
                        DeductClanPoint(player, buySpecial / quantity);
                    }
                    successfulPurchases++;
                }
                else
                {
                    player.Service.ServerMessage2("Hành trang đã đầy, không thể chứa thêm");
                    break;
                }
            }
            if (successfulPurchases > 0)
            {
                player.Service.SendThongBao($"Mua thành công {item.Template.Name}");
                player.Service.Buy();
                player.SaveData();
            }
            return;
        }

        itemBuy.Quantity = !flag ? adjustedQuantity : 1;
        if (itemBuy.Template.Id == 457)
        {
            itemBuy.ItemOptions.Clear();
            itemBuy.SetDefaultOptions();
        }
        if (itemBuy.Template.Id == 2258)
        {
            itemBuy.ItemOptions.Clear();
            itemBuy.ItemOptions.Add(new ItemOption(77, Utils.Utils.NextInt(1, 10)));
            itemBuy.ItemOptions.Add(new ItemOption(103, Utils.Utils.NextInt(1, 10)));
            itemBuy.ItemOptions.Add(new ItemOption(50, Utils.Utils.NextInt(1, 10)));
            if (Utils.Utils.IsTrue(9, 10))
            {
                itemBuy.ItemOptions.Add(new ItemOption(93, Utils.Utils.NextInt(1, 7)));
            }
        }
        for (int i = 0; i < itemBuy.ItemOptions.Count; i++)
        {
            if (itemBuy.ItemOptions[i] is not null && itemBuy.ItemOptions[i].Id == 31)
            {
                itemBuy.ItemOptions.RemoveAt(i);
                break;
            }
        }

        if (player.AddItem(itemBuy))
        {
            player.SubGold(buyGold);
            player.SubDiamond((int)buyGem);
            if (item.IconSpec == 7223)
            {
                DeductClanPoint(player, buySpecial);
            }
            player.Service.SendThongBao($"Mua thành công {item.Template.Name}");
            player.Service.Buy();
            player.SaveData();
        }
        else
        {
            player.Service.ServerMessage2("Hành trang đã đầy, không thể chứa thêm");
        }
    }

    private static void DeductClanPoint(Player player, long amount)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return;
        }
        ClanMemberInfo? member = clan.GetMember(player.Id);
        if (member is null)
        {
            return;
        }
        member.CurrClanPoint -= (int)Math.Min(amount, int.MaxValue);
        ClanService.PersistMember(member);
        ClanService.BroadcastClanInfo(clan);
    }

    private static void HandleCrackBallShop(Player player, byte type, short itemIndex)
    {
        int mapId = player.MapId;
        bool validMap = mapId == 45 || mapId == 21 + player.Gender;
        if (!validMap || mapId != 45)
        {
            return;
        }
        List<Item> box = CrackBallService.GetBox(player);
        if (itemIndex < 0 || itemIndex >= box.Count)
        {
            return;
        }
        Item item = box[itemIndex];
        if (type == 0)
        {
            if (player.AddItem(item))
            {
                string templateName = item.Template?.Name ?? string.Empty;
                if (item.Quantity > 1)
                {
                    player.Service.ServerMessage2($"Bạn nhận được {item.Quantity} {templateName}");
                }
                else
                {
                    player.Service.ServerMessage2($"Bạn nhận được {templateName}");
                }
                DeleteItemBoxCrackBall(player, itemIndex);
            }
            else
            {
                player.Service.ServerMessage2("Hành trang đã đầy, cần 1 ô trống trong hành trang để nhận vật phẩm");
            }
            return;
        }
        if (type == 1)
        {
            if (player.IsNoNeedToConfirm)
            {
                DeleteItemBoxCrackBall(player, itemIndex);
            }
            else
            {
                player.Menus.Clear();
                player.Menus.Add(new MenuEntry(526, "Đồng ý", (int)itemIndex));
                player.Menus.Add(new MenuEntry(527, "Xóa\nkhông cần\nhỏi lại", (int)itemIndex));
                player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Từ chối"));
                string name = item.Template?.Name ?? string.Empty;
                player.Service.SendOpenUIConfirm(NpcNames.CON_MEO,
                    $"Bạn có chắc muốn xóa (mất luôn) vật phẩm {name} ?",
                    player.GetPetAvatar(),
                    player.Menus.Select(m => m.Title).ToArray());
            }
            return;
        }
        if (type == 2)
        {
            var stay = new List<Item>();
            foreach (Item boxItem in box)
            {
                if (player.AddItem(boxItem))
                {
                    string templateName = boxItem.Template?.Name ?? string.Empty;
                    if (boxItem.Quantity > 1)
                    {
                        player.Service.ServerMessage2($"Bạn nhận được {boxItem.Quantity} {templateName}");
                    }
                    else
                    {
                        player.Service.ServerMessage2($"Bạn nhận được {templateName}");
                    }
                }
                else
                {
                    stay.Add(boxItem);
                }
            }
            CrackBallService.SaveBox(player, stay);
            player.SaveData();
            ViewBoxCrackBall(player);
        }
    }

    /// <summary>Xóa một vật phẩm khỏi rương vòng quay và làm mới giao diện.</summary>
    public static void DeleteItemBoxCrackBall(Player player, int index)
    {
        List<Item> box = CrackBallService.GetBox(player);
        if (index >= 0 && index < box.Count)
        {
            box.RemoveAt(index);
            CrackBallService.SaveBox(player, box);
            player.SaveData();
        }
        ViewBoxCrackBall(player);
    }

    /// <summary>Hiển thị rương phụ của vòng quay may mắn dưới dạng cửa hàng đặc biệt.</summary>
    public static void ViewBoxCrackBall(Player player)
    {
        var shop = new Shop
        {
            NpcId = 0,
            TypeShop = 4,
            CanBuyMore = false
        };
        var tab = new ShopTab
        {
            Name = "Vật\n phẩm",
            Type = 1
        };
        foreach (Item item in CrackBallService.GetBox(player))
        {
            ItemTemplate? source = item.Template ?? ServerData.Current?.GetItemTemplate(item.Id);
            if (source is null)
            {
                continue;
            }
            ItemTemplate template = CloneTemplate(source);
            var options = new List<ItemOption>();
            if (item.Quantity >= 1000)
            {
                options.Add(new ItemOption(171, item.Quantity / 1000));
            }
            else if (item.Quantity > 1)
            {
                options.Add(new ItemOption(31, item.Quantity));
            }
            foreach (ItemOption option in item.ItemOptions)
            {
                options.Add(option.Clone());
            }
            template.Options = options.Select(o => o.Clone()).ToList();
            tab.AddItem(new ShopItem
            {
                Template = template,
                Options = options,
                Reason = "LUCKY DRAGON BALL"
            });
        }
        shop.Tabs.Add(tab);
        player.CurrentShop = shop;
        player.Service.ViewShop(shop, player);
    }

    private static void BuySkillBook(Player player, Shop shop, short itemID, int quantity)
    {
        ShopItem? item = shop.GetListItems(player).FirstOrDefault(it => it.Template.Id == itemID);
        if (item is null)
        {
            return;
        }
        if (item.Template.Require > player.Info.Power)
        {
            player.Service.SendThongBao("Sức mạnh không đủ yêu cầu");
            return;
        }
        var book = ItemUseService.GetSkillBook(item.Template.Id);
        if (book is null)
        {
            return;
        }
        long totalPowerRequire = item.PowerRequire * quantity;
        if (player.Info.Potential < totalPowerRequire)
        {
            player.Service.SendThongBao($"Bạn chưa đủ tiềm năng để học, cần thêm {Utils.Utils.FormatNumber(totalPowerRequire - player.Info.Potential)} tiềm năng nữa");
            return;
        }
        Skill? skill = player.Skills.FirstOrDefault(s => s.Template is not null && s.Template.Id == book.Id);
        int sLevel = 0;
        if (skill is not null)
        {
            sLevel = skill.Point;
            if (skill.Point >= book.Level)
            {
                return;
            }
        }
        Skill? targetSkill = ItemUseService.FindPlayerSkill(player, book.Id, book.Level);
        if (targetSkill is null)
        {
            return;
        }
        if (book.Level > sLevel + quantity)
        {
            player.Service.SendThongBao($"Bạn cần học chiêu {targetSkill.Template.Name} cấp {sLevel + 1}");
            return;
        }
        player.Menus.Clear();
        player.Menus.Add(new MenuEntry(600, "Đồng ý x" + quantity, new SkillPurchasePayload(item, quantity)));
        player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Từ chối"));
        short npcTemplateId = 16;
        short avatar = 0;
        NpcPlacement? npc = player.FindNpcPlacement(16);
        if (npc is not null)
        {
            npcTemplateId = npc.TemplateId;
            avatar = npc.Avatar;
        }
        string confirmText = $"Con có muốn học kỹ năng {targetSkill.Template.Name}\n{Utils.Utils.CurrencyFormat(totalPowerRequire)} tiềm năng và thời gian học là {Utils.Utils.TimeAgo((int)(book.StudyTime * quantity / 1000))}";
        player.Service.SendOpenUIConfirm(npcTemplateId, confirmText, avatar, player.Menus.Select(m => m.Title).ToArray());
    }

    /// <summary>Dữ liệu đi kèm mục menu xác nhận mua sách kỹ năng.</summary>
    public sealed class SkillPurchasePayload
    {
        public ShopItem Item { get; }
        public int Quantity { get; }

        public SkillPurchasePayload(ShopItem item, int quantity)
        {
            Item = item;
            Quantity = quantity;
        }
    }

    /// <summary>Xử lý gói ITEM_SALE từ máy khách.</summary>
    public static void SaleItem(Player player, Message message)
    {
        if (player is null || message is null)
        {
            return;
        }
        if (player.IsTrading)
        {
            return;
        }
        if (player.CurrentShop is null)
        {
            player.Service.SendThongBao("Không thể thực hiện");
            return;
        }
        var reader = message.Reader;
        if (reader.Available < 4)
        {
            return;
        }
        byte action = reader.ReadByte();
        byte type = reader.ReadByte();
        short index = reader.ReadShort();
        if (index < 0)
        {
            return;
        }
        Item? item = type == 0
            ? (index < player.ItemBody.Length ? player.ItemBody[index] : null)
            : (index < player.ItemBag.Length ? player.ItemBag[index] : null);
        if (item is null)
        {
            return;
        }
        string name = item.Template.Name;
        int quantity = item.Quantity;
        long gold = 1;

        if (item.Id == 457)
        {
            player.Menus.Clear();
            player.Menus.Add(new MenuEntry(20230, "Bán theo số lượng"));
            player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Từ chối"));
            player.Service.SendOpenUIConfirm(NpcNames.CON_MEO, "Bạn có muốn bán nhiều không", player.GetPetAvatar(), player.Menus.Select(m => m.Title).ToArray());
            return;
        }

        if (action == 0)
        {
            string question = quantity > 1
                ? $"Bạn có muốn bán {quantity}x {name} với giá {Utils.Utils.CurrencyFormat(gold)} vàng?"
                : $"Bạn có muốn bán {name} với giá là {Utils.Utils.CurrencyFormat(gold)} vàng?";
            player.Service.SendSalePrompt(type, index, question);
            return;
        }

        if (action == 1)
        {
            player.AddGold(gold);
            if (type == 0)
            {
                player.ItemBody[index] = null;
                player.RefreshEquip(false, false);
            }
            else
            {
                player.RemoveItem(index, quantity);
                if (index < player.ItemBag.Length && player.ItemBag[index] is null)
                {
                    player.SortBag(index, true);
                }
            }
            player.Service.SendThongBao($"Đã bán {name} thu được {Utils.Utils.CurrencyFormat(gold)} vàng");
            player.SaveData();
        }
    }
}
