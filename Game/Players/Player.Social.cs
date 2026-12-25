// ============================================================================
// Tệp: Player.Social.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Bổ sung trạng thái và hàm hỗ trợ phía nhân vật cho các hệ thống xã hội:
//            giao dịch, bang hội, lời mời, hành trang, vàng/ngọc và danh sách kẻ thù.
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    private readonly Dictionary<string, long> _socialInvites = new();
    private readonly object _socialInviteLock = new();

    public Player? Trader { get; set; }
    public bool IsTrading => Trader is not null;
    public long GoldTrading { get; set; }
    public TradeStatus TradeStatus { get; set; } = TradeStatus.Normal;
    public List<TradeItemEntry> ItemsTrading { get; set; } = new();
    public long LastTimeTrade { get; set; }
    public long LastTimeChatGlobal { get; set; }
    public long LastTimeChangeFlag { get; set; }
    public long LastRequestPean { get; set; }
    public long LastTimeRevenge { get; set; }
    public ClanInfo? ClanRef { get; set; }

    public short SocialGetPetAvatar()
    {
        return Gender switch
        {
            1 => 536,
            2 => 537,
            _ => 351
        };
    }

    public int SocialGetLevel()
    {
        if (Info.Level > 0)
        {
            return Info.Level;
        }
        var powers = ServerData.Current?.Powers;
        if (powers is null || powers.Count == 0)
        {
            return Info.Level;
        }
        for (int i = powers.Count - 1; i >= 0; i--)
        {
            if (Info.Power >= powers[i])
            {
                return i;
            }
        }
        return Info.Level;
    }

    public long SocialGetTotalGem() => (long)Diamond + DiamondLock;

    public bool SocialIsDead() => Info.Hp <= 0;

    public bool SocialHasInvite(string type, int id)
    {
        long now = JavaTime.CurrentTimeMillis();
        string key = type + ":" + id;
        lock (_socialInviteLock)
        {
            if (_socialInvites.TryGetValue(key, out long end))
            {
                if (end >= now)
                {
                    return true;
                }
                _socialInvites.Remove(key);
            }
            return false;
        }
    }

    public void SocialAddInvite(string type, int id, long waitMs)
    {
        string key = type + ":" + id;
        long end = JavaTime.CurrentTimeMillis() + Math.Max(0L, waitMs);
        lock (_socialInviteLock)
        {
            _socialInvites[key] = end;
        }
    }

    public Item? SocialGetItemInBag(int id)
    {
        foreach (var item in ItemBag)
        {
            if (item is not null && item.Id == id)
            {
                return item;
            }
        }
        return null;
    }

    public int SocialGetIndexBagById(int id)
    {
        for (int i = 0; i < ItemBag.Length; i++)
        {
            Item? item = ItemBag[i];
            if (item is not null && item.Id == id)
            {
                return i;
            }
        }
        return -1;
    }

    public int SocialGetSlotNullInBag()
    {
        int count = 0;
        foreach (var item in ItemBag)
        {
            if (item is null)
            {
                count++;
            }
        }
        return count;
    }

    public int SocialGetIndexItemBoxByType(int type)
    {
        for (int i = 0; i < ItemBox.Length; i++)
        {
            Item? item = ItemBox[i];
            if (item is not null && item.Template.Type == type)
            {
                return i;
            }
        }
        return -1;
    }

    private Item? SocialFindSameItemWithOptions(Item itPut)
    {
        foreach (var item in ItemBag)
        {
            if (item is null || item.Id != itPut.Id)
            {
                continue;
            }
            if (item.ItemOptions.Count == 0 && itPut.ItemOptions.Count == 0)
            {
                return item;
            }
            if (item.ItemOptions.Count == 0 || itPut.ItemOptions.Count == 0)
            {
                continue;
            }
            if (item.ItemOptions.Count != itPut.ItemOptions.Count)
            {
                continue;
            }
            bool optionsMatch = true;
            foreach (var putOption in itPut.ItemOptions)
            {
                bool found = false;
                foreach (var itemOption in item.ItemOptions)
                {
                    if (itemOption.Id == putOption.Id && itemOption.Param == putOption.Param)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    optionsMatch = false;
                    break;
                }
            }
            if (optionsMatch)
            {
                return item;
            }
        }
        return null;
    }

    public bool SocialAddItem(Item item)
    {
        if (item is null)
        {
            return false;
        }
        var template = item.Template;
        if (template is null || template.Id == 0)
        {
            template = ServerData.Current?.GetItemTemplate(item.Id);
        }
        if (template is null || template.Id == 0)
        {
            return false;
        }
        item.Template = template;
        item.Type = template.Type;
        int type = template.Type;

        switch (type)
        {
            case 9:
                SocialAddGold(item.Quantity);
                return true;
            case 10:
                SocialAddDiamond(item.Quantity);
                return true;
            case 34:
                SocialAddDiamondLock(item.Quantity);
                return true;
        }

        int maxQuantity = DragonBallServer.Current?.Config.Game.ItemQuantityMax ?? 1_000_000;
        if (maxQuantity <= 0)
        {
            maxQuantity = 1_000_000;
        }

        if (template.IsUpToUp())
        {
            if (item.Id == 457)
            {
                Item? existing = SocialFindSameItemWithOptions(item);
                if (existing is not null)
                {
                    if (existing.Quantity + item.Quantity > maxQuantity)
                    {
                        int add = Math.Max(0, maxQuantity - existing.Quantity);
                        existing.Quantity = maxQuantity;
                        item.Quantity -= add;
                    }
                    else
                    {
                        existing.Quantity += item.Quantity;
                    }
                    Service.SetItemBag();
                    return true;
                }
                for (int i = 0; i < ItemBag.Length; i++)
                {
                    if (ItemBag[i] is null)
                    {
                        item.IndexUI = i;
                        ItemBag[i] = item;
                        Service.SetItemBag();
                        return true;
                    }
                }
                return false;
            }

            int index = SocialGetIndexBagById(item.Id);
            if (index != -1)
            {
                Item? existing = ItemBag[index];
                if (existing is null)
                {
                    return false;
                }
                bool merged = false;
                if (existing.ItemOptions.Count > 0 && item.ItemOptions.Count > 0)
                {
                    foreach (var option in existing.ItemOptions)
                    {
                        if (option.Id is 1 or 11 or 12 or 13)
                        {
                            foreach (var other in item.ItemOptions)
                            {
                                if (option.Id == other.Id)
                                {
                                    option.Param += other.Param;
                                    merged = true;
                                }
                            }
                        }
                    }
                }
                if (merged)
                {
                    Service.SetItemBag();
                    return true;
                }
                int baseQuantity = existing.Quantity <= 0 ? 1 : existing.Quantity;
                int addQuantity = item.Quantity <= 0 ? 1 : item.Quantity;
                if (baseQuantity + addQuantity > maxQuantity)
                {
                    return false;
                }
                existing.Quantity = baseQuantity + addQuantity;
                if (type == 6)
                {
                    Service.SetItemBag();
                }
                else
                {
                    Service.UpdateBag(index, existing.Quantity);
                }
                return true;
            }
        }

        for (int i = 0; i < ItemBag.Length; i++)
        {
            if (ItemBag[i] is null)
            {
                item.IndexUI = i;
                ItemBag[i] = item;
                Service.SetItemBag();
                return true;
            }
        }
        return false;
    }

    public void SocialRemoveItem(int index, int quantity)
    {
        if (index < 0 || index >= ItemBag.Length)
        {
            return;
        }
        Item? item = ItemBag[index];
        if (item is null)
        {
            return;
        }
        if (quantity <= 0)
        {
            quantity = 1;
        }
        int remain = item.Quantity - quantity;
        if (remain <= 0)
        {
            ItemBag[index] = null;
            remain = 0;
        }
        else
        {
            item.Quantity = remain;
        }
        Service.UpdateBag(index, remain);
    }

    public void SocialRemoveItemBox(int index, int quantity)
    {
        if (index < 0 || index >= ItemBox.Length)
        {
            return;
        }
        Item? item = ItemBox[index];
        if (item is null)
        {
            return;
        }
        if (quantity <= 0)
        {
            quantity = 1;
        }
        int remain = item.Quantity - quantity;
        if (remain <= 0)
        {
            ItemBox[index] = null;
            remain = 0;
        }
        else
        {
            item.Quantity = remain;
        }
        Service.UpdateBox(index, remain);
    }

    public void SocialAddGold(long delta)
    {
        Gold += delta;
        Service.SendGoldDelta(delta);
    }

    public void SocialSubGold(long amount)
    {
        Gold -= amount;
        Service.LoadInfo();
    }

    public void SocialAddDiamond(int amount)
    {
        Diamond += amount;
        Service.LoadInfo();
    }

    public void SocialSubDiamond(int amount)
    {
        Diamond -= amount;
        Service.LoadInfo();
    }

    public void SocialAddDiamondLock(int amount)
    {
        DiamondLock += amount;
        Service.LoadInfo();
    }

    public List<Friend> SocialGetEnemies()
    {
        if (string.IsNullOrWhiteSpace(EnemyData))
        {
            return new List<Friend>();
        }
        try
        {
            return JsonSerializer.Deserialize<List<Friend>>(EnemyData) ?? new List<Friend>();
        }
        catch
        {
            return new List<Friend>();
        }
    }

    public void SocialSaveEnemies(List<Friend> enemies)
    {
        EnemyData = JsonSerializer.Serialize(enemies ?? new List<Friend>());
        SaveData();
    }
}
