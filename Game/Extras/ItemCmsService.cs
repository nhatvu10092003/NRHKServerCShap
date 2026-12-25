// ============================================================================
// Tệp: ItemCmsService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Cửa hàng vật phẩm gửi từ CMS: đọc danh sách theo người chơi trong
//            bảng nr_items_cms, hiển thị dạng shop đặc biệt và trao/xóa vật phẩm.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Shops;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Một vật phẩm CMS gửi cho người chơi.</summary>
public sealed class ItemCmsEntry
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public int ItemId { get; set; }
    public int Quantity { get; set; }
    public bool IsNew { get; set; }
}

/// <summary>Nghiệp vụ cửa hàng vật phẩm CMS.</summary>
public static class ItemCmsService
{
    private const string FindItemsQuery = "SELECT * FROM nr_items_cms WHERE pId = ? ORDER BY id DESC";
    private const string UpdateStatusQuery = "UPDATE nr_items_cms SET status = 0 WHERE pId = ? AND status != 0";
    private const string DeleteQuery = "DELETE FROM nr_items_cms WHERE id = ? AND pId = ?";
    private const string ReasonText = "Vật phẩm từ Hệ thống";
    private const string BagFullMessage = "Hành trang đã đầy, cần 1 ô trống trong hành trang để nhận vật phẩm";

    private static List<ItemCmsEntry> FindList(int playerId)
    {
        var items = new List<ItemCmsEntry>();
        try
        {
            var rows = Database.Database.Query(FindItemsQuery, Database.Database.Param("@pId", playerId));
            foreach (var row in rows)
            {
                items.Add(new ItemCmsEntry
                {
                    Id = Convert.ToInt32(row["id"]),
                    PlayerId = playerId,
                    ItemId = Convert.ToInt32(row["itemid"]),
                    Quantity = Convert.ToInt32(row["quantity"]),
                    IsNew = Convert.ToInt32(row["status"]) == 1
                });
            }
        }
        catch (Exception ex)
        {
            Log.Error("ItemCmsService.FindList", ex);
        }
        return items;
    }

    private static void MarkViewed(int playerId)
    {
        try
        {
            Database.Database.Execute(UpdateStatusQuery, Database.Database.Param("@pId", playerId));
        }
        catch (Exception ex)
        {
            Log.Error("ItemCmsService.MarkViewed", ex);
        }
    }

    private static void RemoveItemCms(int playerId, int itemId)
    {
        try
        {
            Database.Database.Execute(DeleteQuery,
                Database.Database.Param("@id", itemId),
                Database.Database.Param("@pId", playerId));
        }
        catch (Exception ex)
        {
            Log.Error("ItemCmsService.RemoveItemCms", ex);
        }
    }

    /// <summary>Hiển thị danh sách vật phẩm CMS của người chơi dưới dạng cửa hàng đặc biệt.</summary>
    public static void ShowCmsItem(Player player, short npcTemplateId, short npcAvatar)
    {
        if (player is null)
        {
            return;
        }
        int? rawUserId = player.Session?.User?.Id;
        if (rawUserId is null)
        {
            return;
        }
        int userId = rawUserId.Value;
        List<ItemCmsEntry> list = FindList(userId);
        var shop = new Shop
        {
            NpcId = 0,
            TypeShop = 4,
            CanBuyMore = false,
            IsItemCmsShop = true
        };
        var tab = new ShopTab
        {
            Name = "Vật\n phẩm",
            Type = 1
        };
        foreach (ItemCmsEntry cms in list)
        {
            ItemTemplate? source = ServerData.Current?.GetItemTemplate(cms.ItemId);
            if (source is null)
            {
                continue;
            }
            ItemTemplate template = ShopService.CloneTemplate(source);
            template.Id = (short)cms.ItemId;
            var options = new List<ItemOption>();
            if (cms.Quantity >= 1000)
            {
                options.Add(new ItemOption(171, cms.Quantity / 1000));
            }
            else if (cms.Quantity > 1)
            {
                options.Add(new ItemOption(31, cms.Quantity));
            }
            template.Options = options.Select(o => o.Clone()).ToList();
            tab.AddItem(new ShopItem
            {
                Template = template,
                Options = options,
                IsNew = cms.IsNew,
                Reason = ReasonText
            });
        }
        shop.Tabs.Add(tab);
        player.CurrentShop = shop;
        player.CmsNpcTemplateId = npcTemplateId;
        player.CmsNpcAvatar = npcAvatar;
        player.Service.ViewShop(shop, player);
        MarkViewed(userId);
        player.ItemsCms = new List<ItemCmsEntry>(list);
    }

    private static ItemCmsEntry? GetByIndex(Player player, int index)
    {
        List<ItemCmsEntry>? items = player.ItemsCms;
        if (items is null || items.Count == 0 || index < 0 || index >= items.Count)
        {
            return null;
        }
        return items[index];
    }

    private static void Refresh(Player player)
    {
        ShowCmsItem(player, (short)player.CmsNpcTemplateId, player.CmsNpcAvatar);
    }

    private static void DeliverItem(Player player, int userId, ItemCmsEntry cms)
    {
        var item = new Item((short)cms.ItemId) { Quantity = cms.Quantity };
        item.SetDefaultOptions();
        if (player.AddItem(item))
        {
            if (item.Quantity > 1)
            {
                player.Service.ServerMessage2($"Bạn nhận được {item.Quantity} {item.Template.Name}");
            }
            else
            {
                player.Service.ServerMessage2($"Bạn nhận được {item.Template.Name}");
            }
            RemoveItemCms(userId, cms.Id);
        }
        else
        {
            player.Service.ServerMessage2(BagFullMessage);
        }
    }

    /// <summary>Người chơi nhận một vật phẩm CMS theo vị trí trong danh sách.</summary>
    public static void GetItem(Player player, int index)
    {
        if (player is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        if (now - player.LastActionCms <= 1000)
        {
            player.Service.SendThongBao("Đợi 1 lát...");
            return;
        }
        ItemCmsEntry? cms = GetByIndex(player, index);
        if (cms is null)
        {
            player.Service.SendThongBao("Có lỗi xảy ra");
            return;
        }
        player.LastActionCms = now;
        int userId = player.Session?.User?.Id ?? -1;
        if (userId < 0)
        {
            player.Service.SendThongBao("Có lỗi xảy ra");
            return;
        }
        DeliverItem(player, userId, cms);
        Refresh(player);
    }

    /// <summary>Người chơi xóa một vật phẩm CMS theo vị trí trong danh sách.</summary>
    public static void DeleteItem(Player player, int index)
    {
        if (player is null)
        {
            return;
        }
        ItemCmsEntry? cms = GetByIndex(player, index);
        if (cms is null)
        {
            player.Service.SendThongBao("Có lỗi xảy ra");
            return;
        }
        int userId = player.Session?.User?.Id ?? -1;
        if (userId < 0)
        {
            player.Service.SendThongBao("Có lỗi xảy ra");
            return;
        }
        RemoveItemCms(userId, cms.Id);
        Refresh(player);
    }

    /// <summary>Người chơi nhận toàn bộ vật phẩm CMS còn trong danh sách.</summary>
    public static void GetAll(Player player)
    {
        if (player is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        if (now - player.LastActionCms <= 1000)
        {
            player.Service.SendThongBao("Đợi 1 lát...");
            return;
        }
        int userId = player.Session?.User?.Id ?? -1;
        if (userId < 0)
        {
            return;
        }
        foreach (ItemCmsEntry cms in player.ItemsCms.ToList())
        {
            DeliverItem(player, userId, cms);
        }
        Refresh(player);
    }

    /// <summary>Điều phối thao tác trên cửa hàng CMS theo kiểu gói tin shop.</summary>
    public static void HandleShopAction(Player player, byte type, int index)
    {
        if (player is null)
        {
            return;
        }
        if (type == 0)
        {
            GetItem(player, index);
        }
        else if (type == 1)
        {
            DeleteItem(player, index);
        }
        else if (type == 2)
        {
            GetAll(player);
        }
    }
}
