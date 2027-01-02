// ============================================================================
// Tệp: Player.Items.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Bổ sung phần hành trang, rương đồ, tiền tệ, thời trang, menu và trạng
//            thái dùng vật phẩm cho lớp Player (thuộc tính partial).
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Shops;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

/// <summary>Một dòng menu được gửi từ máy chủ tới máy khách.</summary>
public sealed class MenuEntry
{
    public int Key { get; set; }
    public string Title { get; set; } = string.Empty;
    public object? Payload { get; set; }

    public MenuEntry()
    {
    }

    public MenuEntry(int key, string title, object? payload = null)
    {
        Key = key;
        Title = title;
        Payload = payload;
    }
}

public sealed partial class Player
{
    internal List<MenuEntry> Menus { get; } = new();
    internal Shop? CurrentShop { get; set; }
    internal int PlayerMenuTargetId { get; set; } = -1;
    internal long LastUsePotion { get; set; }
    internal long LastXChuong { get; set; }

    public int GetMaxItemQuantity()
        => DragonBallServer.Current?.Config.Game.ItemQuantityMax ?? 1000000;

    public short GetPetAvatar()
    {
        if (Gender == 1)
        {
            return 536;
        }
        if (Gender == 2)
        {
            return 537;
        }
        return 351;
    }

    /// <summary>Gửi vàng trong ví vào rương xu.</summary>
    public void InputBoxCoin(int amount)
    {
        if (IsDead() || amount <= 0 || Gold < amount)
        {
            return;
        }
        AddGold(-amount);
        BoxCoin += amount;
    }

    /// <summary>Rút vàng từ rương xu về ví.</summary>
    public void OutputBoxCoin(int amount)
    {
        if (IsDead() || amount <= 0)
        {
            return;
        }
        if (BoxCoin < amount)
        {
            Service.ServerMessage2("Không đủ vàng trong rương");
            return;
        }
        BoxCoin -= amount;
        Gold += amount;
        Service.LoadInfo();
        using var message = Service.MessageSubCommand(Command.BOX_COIN_OUT);
        if (message is not null)
        {
            message.Writer.WriteInt(amount);
            message.Writer.Flush();
            Service.SendMessage(message);
        }
    }

    public long GetTotalGem() => (long)Diamond + DiamondLock;

    public bool IsDead() => Info.Hp <= 0;

    public int GetSlotNullInBag()
    {
        int number = 0;
        foreach (var item in ItemBag)
        {
            if (item is null)
            {
                number++;
            }
        }
        return number;
    }

    public int GetSlotNullInBox()
    {
        int number = 0;
        foreach (var item in ItemBox)
        {
            if (item is null)
            {
                number++;
            }
        }
        return number;
    }

    public int GetCountEmptyBag() => GetSlotNullInBag();

    public int GetCountEmptyBox() => GetSlotNullInBox();

    public int GetIndexBagById(int id)
    {
        for (int i = 0; i < ItemBag.Length; i++)
        {
            var item = ItemBag[i];
            if (item is not null && item.Id == id)
            {
                return i;
            }
        }
        return -1;
    }

    public Item? GetItemInBag(int id)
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

    public int GetIndexBoxById(int id)
    {
        for (int i = 0; i < ItemBox.Length; i++)
        {
            var item = ItemBox[i];
            if (item is not null && item.Id == id)
            {
                return i;
            }
        }
        return -1;
    }

    public int GetQuantityInBagById(int itemId)
    {
        int quantity = 0;
        foreach (var item in ItemBag)
        {
            if (item is not null && item.Id == itemId)
            {
                quantity += item.Quantity;
            }
        }
        return quantity;
    }

    public int GetQuantityInBoxById(int itemId)
    {
        int quantity = 0;
        foreach (var item in ItemBox)
        {
            if (item is not null && item.Id == itemId)
            {
                quantity += item.Quantity;
            }
        }
        return quantity;
    }

    /// <summary>Tìm vật phẩm cùng mã và cùng toàn bộ chỉ số trong danh sách.</summary>
    public Item? FindItemInList2(Item?[]? items, Item compare)
    {
        if (items is null)
        {
            return null;
        }
        foreach (var it in items)
        {
            if (it is null || it.Template.Id != compare.Template.Id)
            {
                continue;
            }
            if (it.ItemOptions.Count != compare.ItemOptions.Count)
            {
                continue;
            }
            bool optionsMatch = true;
            foreach (var compareOption in compare.ItemOptions)
            {
                bool found = false;
                foreach (var itOption in it.ItemOptions)
                {
                    if (itOption.Id == compareOption.Id && itOption.Param == compareOption.Param)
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
                return it;
            }
        }
        return null;
    }

    public void RemoveItem(int index, int quantity)
    {
        if (index < 0 || index >= ItemBag.Length)
        {
            return;
        }
        var item = ItemBag[index];
        if (item is null)
        {
            return;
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

    /// <summary>Thêm vật phẩm vào hành trang, gộp số lượng nếu có thể xếp chồng.</summary>
    public bool AddItem(Item item)
    {
        if (item.Template.Type == 9)
        {
            AddGold(item.Quantity);
            return true;
        }
        if (item.Template.Type == 10)
        {
            AddDiamond(item.Quantity);
            return true;
        }
        if (item.Template.Type == 34)
        {
            AddDiamondLock(item.Quantity);
            return true;
        }
        if (item.Template.Type == 13)
        {
            AddOrExtendAmulet(item.Id, item.Quantity);
            return true;
        }

        int maxQuantity = GetMaxItemQuantity();
        if (item.Template.IsUpToUp())
        {
            if (item.Template.Id == 457)
            {
                var existing = FindItemInList2(ItemBag, item);
                if (existing is not null)
                {
                    if (existing.Quantity + item.Quantity > maxQuantity)
                    {
                        int add = maxQuantity - existing.Quantity;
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
                        ItemBag[i] = item;
                        item.IndexUI = i;
                        Service.SetItemBag();
                        return true;
                    }
                }
            }

            int index = GetIndexBagById(item.Id);
            if (index != -1)
            {
                var item2 = ItemBag[index];
                if (item2 is not null)
                {
                    bool flag = false;
                    foreach (var o in item2.ItemOptions)
                    {
                        if (o.Id is 1 or 11 or 12 or 13)
                        {
                            foreach (var o2 in item.ItemOptions)
                            {
                                if (o.Id == o2.Id)
                                {
                                    o.Param += o2.Param;
                                    Service.SetItemBag();
                                    flag = true;
                                }
                            }
                        }
                    }
                    if (flag)
                    {
                        return true;
                    }
                    if (item2.Quantity + item.Quantity > maxQuantity)
                    {
                        return false;
                    }
                    if (item2.Quantity == 0)
                    {
                        item2.Quantity = 1;
                    }
                    if (item.Quantity == 0)
                    {
                        item.Quantity = 1;
                    }
                    item2.Quantity += item.Quantity;
                    if (item.Template.Type == 6)
                    {
                        Service.SetItemBag();
                    }
                    else
                    {
                        Service.UpdateBag(index, item2.Quantity);
                    }
                    return true;
                }
            }
        }

        for (int i = 0; i < ItemBag.Length; i++)
        {
            if (ItemBag[i] is null)
            {
                ItemBag[i] = item;
                item.IndexUI = i;
                Service.SetItemBag();
                return true;
            }
        }
        return false;
    }

    /// <summary>Thêm vật phẩm vào rương đồ.</summary>
    public bool AddItemToBox(Item item)
    {
        int maxQuantity = GetMaxItemQuantity();
        if (item.Template.IsUpToUp())
        {
            int index = GetIndexBoxById(item.Id);
            if (index != -1)
            {
                var item2 = ItemBox[index];
                if (item2 is not null)
                {
                    if (item.Id == 521 && item2.ItemOptions.Count > 0 && item.ItemOptions.Count > 0)
                    {
                        item2.ItemOptions[0].Param += item.ItemOptions[0].Param;
                        Service.SetItemBox();
                    }
                    else
                    {
                        if (item2.Quantity >= maxQuantity)
                        {
                            return false;
                        }
                        item2.Quantity += item.Quantity;
                        if (item2.Quantity > maxQuantity)
                        {
                            item2.Quantity = maxQuantity;
                        }
                        if (item.Template.Type == 6)
                        {
                            Service.SetItemBox();
                        }
                        else
                        {
                            Service.UpdateBox(index, item2.Quantity);
                        }
                    }
                    return true;
                }
            }
        }
        for (int i = 0; i < ItemBox.Length; i++)
        {
            if (ItemBox[i] is null)
            {
                ItemBox[i] = item;
                item.IndexUI = i;
                Service.SetItemBox();
                return true;
            }
        }
        return false;
    }

    /// <summary>Dồn vật phẩm còn lại trong hành trang về phía trước.</summary>
    public void SortBag(int index, bool isUpdate)
    {
        int last = -1;
        for (int i = index; i < ItemBag.Length; i++)
        {
            if (ItemBag[i] is not null)
            {
                last = i;
            }
        }
        if (last != -1)
        {
            ItemBag[index] = ItemBag[last];
            if (ItemBag[index] is not null)
            {
                ItemBag[index]!.IndexUI = index;
            }
            ItemBag[last] = null;
        }
        if (isUpdate)
        {
            Service.SetItemBag();
        }
    }

    public void SortBox(int index, bool isUpdate)
    {
        int last = -1;
        for (int i = index; i < ItemBox.Length; i++)
        {
            if (ItemBox[i] is not null)
            {
                last = i;
            }
        }
        if (last != -1)
        {
            ItemBox[index] = ItemBox[last];
            if (ItemBox[index] is not null)
            {
                ItemBox[index]!.IndexUI = index;
            }
            ItemBox[last] = null;
        }
        if (isUpdate)
        {
            Service.SetItemBox();
        }
    }

    public void AddGold(long gold)
    {
        Gold += gold;
        Service.AddGoldCoin(gold);
        Service.LoadInfo();
    }

    public void SubGold(long gold)
    {
        Gold -= gold;
        Service.AddGoldCoin(-gold);
        Service.LoadInfo();
    }

    public void AddDiamond(int diamond)
    {
        Diamond += diamond;
        Service.LoadInfo();
    }

    public void SubDiamond(int diamond)
    {
        Diamond -= diamond;
        Service.LoadInfo();
    }

    public void AddDiamondLock(int diamondLock)
    {
        DiamondLock += diamondLock;
        Service.LoadInfo();
    }

    public void SubDiamondLock(int diamondLock)
    {
        DiamondLock -= diamondLock;
        Service.LoadInfo();
    }

    /// <summary>Đọc danh sách bùa đang sở hữu từ dữ liệu JSON đã lưu.</summary>
    public List<Amulet> GetAmulets()
    {
        if (string.IsNullOrWhiteSpace(AmuletData))
        {
            return new List<Amulet>();
        }
        try
        {
            return JsonSerializer.Deserialize<List<Amulet>>(AmuletData) ?? new List<Amulet>();
        }
        catch
        {
            return new List<Amulet>();
        }
    }

    public Amulet? GetAmulet(int id)
    {
        return GetAmulets().FirstOrDefault(a => a.Id == id);
    }

    public void AddOrExtendAmulet(int id, long millis)
    {
        var list = GetAmulets();
        var amulet = list.FirstOrDefault(a => a.Id == id);
        long now = JavaTime.CurrentTimeMillis();
        if (amulet is not null)
        {
            amulet.Expires += millis;
        }
        else
        {
            list.Add(new Amulet { Id = id, Expires = now + millis });
        }
        AmuletData = JsonSerializer.Serialize(list);
    }

    /// <summary>Loại bỏ bùa đã hết hạn khỏi danh sách bùa đang sở hữu (khuôn mẫu Player.updateAmulet).</summary>
    public void UpdateAmulet()
    {
        if (string.IsNullOrWhiteSpace(AmuletData))
        {
            return;
        }
        var list = GetAmulets();
        if (list.Count == 0)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        int removed = list.RemoveAll(a => a.Expires < now);
        if (removed > 0)
        {
            AmuletData = JsonSerializer.Serialize(list);
        }
    }

    /// <summary>Đọc danh sách hiệu ứng vật phẩm theo thời gian đã lưu.</summary>
    public List<ItemTime> GetItemTimes()
    {
        if (string.IsNullOrWhiteSpace(ItemTimeData))
        {
            return new List<ItemTime>();
        }
        try
        {
            return JsonSerializer.Deserialize<List<ItemTime>>(ItemTimeData) ?? new List<ItemTime>();
        }
        catch
        {
            return new List<ItemTime>();
        }
    }

    /// <summary>Lấy hiệu ứng vật phẩm theo thời gian theo mã định danh.</summary>
    public ItemTime? GetItemTime(int id)
    {
        return GetItemTimes().FirstOrDefault(t => t.Id == id);
    }

    /// <summary>Gỡ hiệu ứng vật phẩm theo thời gian khỏi nhân vật và thông báo cho máy khách.</summary>
    public bool RemoveItemTime(int id)
    {
        var list = GetItemTimes();
        var itemTime = list.FirstOrDefault(t => t.Id == id);
        if (itemTime is null)
        {
            return false;
        }
        list.Remove(itemTime);
        ItemTimeData = JsonSerializer.Serialize(list);
        Service.SetItemTime(itemTime.Quantity, 0);
        return true;
    }

    /// <summary>Bổ sung hiệu ứng vật phẩm theo thời gian (thời lượng cộng dồn hoặc ghi đè theo loại).</summary>
    public void AddItemTime(int id, int iconId, int seconds)
    {
        if (seconds <= 0)
        {
            return;
        }
        const int maxSeconds = 3600 * 60;
        var list = GetItemTimes();
        long now = JavaTime.CurrentTimeMillis();
        var itemTime = list.FirstOrDefault(t => t.Id == id);
        int remaining;
        if (itemTime is not null)
        {
            long currentRemain = Math.Max(0, (itemTime.Expires - now) / 1000);
            bool canStack = id == 11 || (id >= 7 && id != 14);
            long total = canStack ? currentRemain + seconds : seconds;
            if (total > maxSeconds)
            {
                total = maxSeconds;
            }
            itemTime.Expires = now + total * 1000L;
            itemTime.Quantity = iconId;
            remaining = (int)total;
        }
        else
        {
            remaining = Math.Min(seconds, maxSeconds);
            list.Add(new ItemTime { Id = id, Quantity = iconId, Expires = now + remaining * 1000L });
        }
        ItemTimeData = JsonSerializer.Serialize(list);
        Service.SetItemTime(iconId, remaining);
    }

    /// <summary>Đặt lại thời lượng còn lại của hiệu ứng vật phẩm đang có.</summary>
    public void SetTimeForItemTime(int id, int seconds)
    {
        var list = GetItemTimes();
        var itemTime = list.FirstOrDefault(t => t.Id == id);
        if (itemTime is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        int clamped = Math.Max(0, seconds);
        itemTime.Expires = now + clamped * 1000L;
        ItemTimeData = JsonSerializer.Serialize(list);
        Service.SetItemTime(itemTime.Quantity, clamped);
    }

    /// <summary>Bật hiệu ứng vật phẩm theo thời gian, làm mới chỉ số và ngoại hình.</summary>
    public void SetItemTime(int id, int iconId, int seconds)
    {
        if (seconds <= 0)
        {
            return;
        }
        AddItemTime(id, iconId, seconds);
        Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
        Service.LoadPoint();
        if (Zone is not null)
        {
            BroadcastLoadBody();
        }
    }

    /// <summary>Hóa thân nhân vật thành socola và giảm sát thương gây ra trong thời gian hiệu lực.</summary>
    public void TransformIntoChocolate(int dameDown, int time)
    {
        IsChocolate = true;
        DameDown = dameDown;
        AddItemTime(ItemTimeNames.SOCOLA, 4127, time);
        UpdateSkin();
        if (dameDown == 0)
        {
            Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
            Service.LoadPoint();
            if (Zone is not null)
            {
                BroadcastLoadBody();
            }
        }
        if (Zone is not null)
        {
            Service.UpdateBody(0, this);
        }
    }

    /// <summary>Hóa đá nhân vật trong khoảng thời gian chỉ định.</summary>
    public void TransformIntoStone(int time)
    {
        IsStone = true;
        AddItemTime(ItemTimeNames.STONE, 4392, time);
        UpdateSkin();
        if (Zone is not null)
        {
            Service.UpdateBody(0, this);
        }
        using var ms = Service.BuildSetEffectMessage(Id, SkillHold.AddEffect, SkillHold.Character, 42);
        Service.SendMessage(ms);
    }

    /// <summary>Cập nhật lại ngoại hình từ trang bị đang mặc, biến hình và trạng thái nhập thế.</summary>
    public void UpdateSkin()
    {
        Bag = TaskMain is not null && TaskMain.Id == 3 && TaskMain.Index == 2
            ? (short)ClanImageNames.DUA_BE_51
            : (short)-1;
        UpdateBag();
        ApplyDefaultPart();
        bool isMabuPet = IsDisciple && TypeDisciple == 2;
        var bodyItem = ItemBody is not null && ItemBody.Length > 0 ? ItemBody[0] : null;
        var legItem = ItemBody is not null && ItemBody.Length > 1 ? ItemBody[1] : null;
        if (!isMabuPet)
        {
            if (bodyItem is not null)
            {
                Body = bodyItem.Template.Part;
            }
            if (legItem is not null)
            {
                Leg = legItem.Template.Part;
            }
        }
        var headItem = ItemBody is not null && ItemBody.Length > 5 ? ItemBody[5] : null;
        if (IsStone)
        {
            Head = 454;
            Body = 455;
            Leg = 456;
        }
        else if (IsChocolate)
        {
            Head = 412;
            Body = 413;
            Leg = 414;
        }
        else if (IsNhapThe && !IsMonkey)
        {
            IsMask = true;
            if (headItem?.Template is { } transformTemplate && transformTemplate.Part == -1 && headItem.IsNhapThe)
            {
                Head = (short)transformTemplate.Head;
                Body = (short)transformTemplate.Body;
                Leg = (short)transformTemplate.Leg;
            }
            else
            {
                switch (TypePorata)
                {
                    case 0:
                        if (Gender == 1)
                        {
                            Head = 391;
                            Body = 392;
                            Leg = 393;
                        }
                        else if (FusionType == 4)
                        {
                            Head = 380;
                            Body = 381;
                            Leg = 382;
                        }
                        else if (FusionType == 6)
                        {
                            Head = 383;
                            Body = 384;
                            Leg = 385;
                        }
                        break;
                    case 1:
                        switch (Gender)
                        {
                            case 0:
                                Head = 870;
                                Body = 871;
                                Leg = 872;
                                break;
                            case 1:
                                Head = 873;
                                Body = 874;
                                Leg = 875;
                                break;
                            case 2:
                                Head = 867;
                                Body = 868;
                                Leg = 869;
                                break;
                        }
                        break;
                    case 2:
                        switch (Gender)
                        {
                            case 0:
                                Head = 1324;
                                Body = 1325;
                                Leg = 1326;
                                break;
                            case 1:
                                Head = 1330;
                                Body = 1331;
                                Leg = 1332;
                                break;
                            case 2:
                                Head = 1327;
                                Body = 1328;
                                Leg = 1329;
                                break;
                        }
                        break;
                }
            }
        }
        else if (!IsMonkey)
        {
            if (headItem?.Template is { } hairTemplate && !headItem.IsNhapThe)
            {
                Head = hairTemplate.Part;
                if (Head == -1)
                {
                    IsMask = true;
                    Head = (short)hairTemplate.Head;
                    Body = (short)hairTemplate.Body;
                    Leg = (short)hairTemplate.Leg;
                }
            }
            else
            {
                IsMask = false;
            }
        }
        else
        {
            var skill = GetSkill(SkillIds.BienHinh);
            if (skill is not null)
            {
                IsMask = true;
                Body = 193;
                Leg = 194;
                Head = skill.Point switch
                {
                    1 => 192,
                    2 => 195,
                    3 => 196,
                    4 => 199,
                    5 => 197,
                    6 => 200,
                    7 => 198,
                    _ => Head
                };
            }
        }
    }

    /// <summary>Đặt bộ phận mặc định theo hệ, cấp sức mạnh và loại đệ tử (khuôn mẫu setDefaultPart).</summary>
    private void ApplyDefaultPart()
    {
        if (IsDisciple)
        {
            if (TypeDisciple == 2)
            {
                Head = 421;
                Body = 422;
                Leg = 423;
                return;
            }
            if (TypeDisciple == 1)
            {
                Head = 297;
                Body = 298;
                Leg = 299;
                return;
            }
            if (Info.Power < 1_500_000L)
            {
                switch (Gender)
                {
                    case 0:
                        Head = 285;
                        Body = 286;
                        Leg = 287;
                        break;
                    case 1:
                        Head = 288;
                        Body = 289;
                        Leg = 290;
                        break;
                    case 2:
                        Head = 282;
                        Body = 283;
                        Leg = 284;
                        break;
                }
                return;
            }
            Head = Gender switch
            {
                0 => 304,
                1 => 305,
                2 => 303,
                _ => Head
            };
        }
        else if (HeadDefault > 0)
        {
            Head = HeadDefault;
        }
        Body = Gender == 1 ? (short)59 : (short)57;
        Leg = Gender == 1 ? (short)60 : (short)58;
    }

    /// <summary>Gửi lại thông tin nhân vật cho những người chơi cùng khu vực.</summary>
    public void BroadcastLoadBody()
    {
        var zone = Zone;
        if (zone is null)
        {
            return;
        }
        foreach (var other in zone.Players.ToArray())
        {
            if (other is null || ReferenceEquals(other, this))
            {
                continue;
            }
            other.Service.PlayerLoadBody(this);
        }
    }

    /// <summary>Làm mới chỉ số, hành trang và ngoại hình sau khi thay đổi trang bị.</summary>
    public void RefreshEquip(bool refreshBag, bool refreshBox)
    {
        UpdateSkin();
        Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
        if (refreshBag)
        {
            Service.SetItemBag();
        }
        if (refreshBox)
        {
            Service.SetItemBox();
        }
        Service.SetItemBody();
        Service.LoadPoint();
        BroadcastLoadBody();
    }

    /// <summary>Mở rộng số ô hành trang (tối đa 100 ô).</summary>
    public bool ExpandBag(int number)
    {
        int target = Math.Min(100, NumberCellBag + number);
        if (target <= NumberCellBag)
        {
            return false;
        }
        NumberCellBag = target;
        if (ItemBag.Length < target)
        {
            var arr = new Item?[target];
            Array.Copy(ItemBag, arr, Math.Min(ItemBag.Length, target));
            ItemBag = arr;
        }
        return true;
    }

    /// <summary>Mở rộng số ô rương đồ (tối đa 100 ô).</summary>
    public bool ExpandBox(int number)
    {
        int target = Math.Min(100, NumberCellBox + number);
        if (target <= NumberCellBox)
        {
            return false;
        }
        NumberCellBox = target;
        if (ItemBox.Length < target)
        {
            var arr = new Item?[target];
            Array.Copy(ItemBox, arr, Math.Min(ItemBox.Length, target));
            ItemBox = arr;
        }
        return true;
    }

    /// <summary>Đếm số trang bị đang mặc có cấp vật phẩm bằng cấp chỉ định.</summary>
    public int GetCountItemLevel(byte level)
    {
        int result = 0;
        if (ItemBody is null)
        {
            return result;
        }
        foreach (var item in ItemBody)
        {
            if (item is not null && item.Template is not null && item.Template.Level == level)
            {
                result++;
            }
        }
        return result;
    }

    /// <summary>Tìm NPC đang đứng trên bản đồ hiện tại theo mã mẫu NPC.</summary>
    public NpcPlacement? FindNpcPlacement(int templateId)
    {
        var map = Zone?.Map ?? Map;
        if (map is null)
        {
            return null;
        }
        foreach (var npc in map.Npcs)
        {
            if (npc.TemplateId == templateId)
            {
                return npc;
            }
        }
        return null;
    }
}
