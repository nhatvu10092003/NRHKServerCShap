// ============================================================================
// Tệp: CrackBallService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý sổ sưu tầm thẻ (RADA_CARD): nạp mẫu thẻ từ cơ sở dữ liệu, lưu
//            trạng thái thẻ của nhân vật, bật/tắt thẻ, cộng mảnh thẻ, tính hào
//            quang và quản lý rương vật phẩm vòng quay may mắn.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

/// <summary>Một dòng chỉ số của thẻ sưu tầm kèm mốc kích hoạt.</summary>
public sealed class CollectionBookOptionView
{
    public int Id { get; set; }
    public int Param { get; set; }
    public byte ActiveCard { get; set; }
}

/// <summary>Dữ liệu một thẻ sưu tầm để gửi cho máy khách.</summary>
public sealed class CollectionBookCardView
{
    public short Id { get; set; }
    public short Icon { get; set; }
    public byte Rank { get; set; }
    public byte Amount { get; set; }
    public byte MaxAmount { get; set; }
    public byte Type { get; set; }
    public short TemplateId { get; set; }
    public short Head { get; set; }
    public short Body { get; set; }
    public short Leg { get; set; }
    public short Bag { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public int Level { get; set; }
    public bool IsUse { get; set; }
    public List<CollectionBookOptionView> Options { get; set; } = new();
}

/// <summary>Mẫu thẻ sưu tầm đọc từ bảng nr_collection_book.</summary>
public sealed class CollectionBookTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public short Icon { get; set; }
    public byte Rank { get; set; }
    public byte MaxAmount { get; set; }
    public byte Type { get; set; }
    public short TemplateId { get; set; }
    public short Head { get; set; }
    public short Body { get; set; }
    public short Leg { get; set; }
    public short Bag { get; set; }
    public short Aura { get; set; } = -1;
    public List<CollectionBookOptionView> Options { get; set; } = new();
}

/// <summary>Trạng thái thẻ sưu tầm của nhân vật, lưu dạng JSON.</summary>
public sealed class CollectionCardState
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("amount")]
    public int Amount { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("use")]
    public bool IsUse { get; set; }
}

public static class CrackBallService
{
    private const int AuraCardId = 956;
    private const int AuraSlot = 14;

    private static readonly object Sync = new();
    private static List<CollectionBookTemplate>? _templateList;
    private static Dictionary<int, CollectionBookTemplate>? _templateMap;

    /// <summary>Lấy toàn bộ mẫu thẻ sưu tầm theo thứ tự mã thẻ.</summary>
    public static List<CollectionBookTemplate> GetTemplates()
    {
        EnsureTemplates();
        lock (Sync)
        {
            return _templateList is null ? new List<CollectionBookTemplate>() : new List<CollectionBookTemplate>(_templateList);
        }
    }

    public static CollectionBookTemplate? GetTemplate(int id)
    {
        EnsureTemplates();
        lock (Sync)
        {
            return _templateMap is not null && _templateMap.TryGetValue(id, out var template) ? template : null;
        }
    }

    private static void EnsureTemplates()
    {
        lock (Sync)
        {
            if (_templateList is not null && _templateMap is not null)
            {
                return;
            }
            var list = new List<CollectionBookTemplate>();
            var map = new Dictionary<int, CollectionBookTemplate>();
            try
            {
                foreach (var row in Database.Database.Query("SELECT * FROM nr_collection_book ORDER BY id"))
                {
                    var template = new CollectionBookTemplate
                    {
                        Id = UserData.ToInt(row.GetValueOrDefault("id")),
                        Name = UserData.ToStr(row.GetValueOrDefault("name")),
                        Info = UserData.ToStr(row.GetValueOrDefault("info")),
                        Icon = (short)UserData.ToInt(row.GetValueOrDefault("icon")),
                        Rank = UserData.ToByte(row.GetValueOrDefault("rank")),
                        MaxAmount = UserData.ToByte(row.GetValueOrDefault("max_amount")),
                        Type = UserData.ToByte(row.GetValueOrDefault("type")),
                        TemplateId = (short)UserData.ToInt(row.GetValueOrDefault("template_id")),
                        Head = (short)UserData.ToInt(row.GetValueOrDefault("head")),
                        Body = (short)UserData.ToInt(row.GetValueOrDefault("body")),
                        Leg = (short)UserData.ToInt(row.GetValueOrDefault("leg")),
                        Bag = (short)UserData.ToInt(row.GetValueOrDefault("bag")),
                        Aura = (short)UserData.ToInt(row.GetValueOrDefault("aura"))
                    };
                    string optionsJson = UserData.ToStr(row.GetValueOrDefault("options"));
                    template.Options = ParseTemplateOptions(optionsJson);
                    list.Add(template);
                    map[template.Id] = template;
                }
            }
            catch (Exception ex)
            {
                Log.Error("CrackBallService.EnsureTemplates", ex);
            }
            _templateList = list;
            _templateMap = map;
        }
    }

    private static List<CollectionBookOptionView> ParseTemplateOptions(string? json)
    {
        var options = new List<CollectionBookOptionView>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return options;
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return options;
            }
            foreach (var element in doc.RootElement.EnumerateArray())
            {
                options.Add(new CollectionBookOptionView
                {
                    Id = ReadInt(element, "id"),
                    Param = ReadInt(element, "param"),
                    ActiveCard = (byte)ReadInt(element, "active_card")
                });
            }
        }
        catch (JsonException ex)
        {
            Log.Error("CrackBallService.ParseTemplateOptions", ex);
        }
        return options;
    }

    private static int ReadInt(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value))
        {
            return 0;
        }
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number;
        }
        if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out int parsed))
        {
            return parsed;
        }
        return 0;
    }

    /// <summary>Đọc danh sách thẻ sưu tầm của nhân vật từ dữ liệu JSON đã lưu.</summary>
    private static List<CollectionCardState> LoadCards(Player player)
    {
        if (string.IsNullOrWhiteSpace(player.CollectionBook))
        {
            return new List<CollectionCardState>();
        }
        try
        {
            return JsonSerializer.Deserialize<List<CollectionCardState>>(player.CollectionBook) ?? new List<CollectionCardState>();
        }
        catch (JsonException)
        {
            return new List<CollectionCardState>();
        }
    }

    private static void SaveCards(Player player, List<CollectionCardState> cards)
    {
        try
        {
            player.CollectionBook = JsonSerializer.Serialize(cards);
        }
        catch (JsonException ex)
        {
            Log.Error("CrackBallService.SaveCards", ex);
        }
    }

    /// <summary>Bổ sung các thẻ còn thiếu theo mẫu và đồng bộ danh sách mẫu.</summary>
    private static List<CollectionCardState> EnsureCards(Player player)
    {
        var cards = LoadCards(player);
        bool changed = false;
        var templates = GetTemplates();
        foreach (var template in templates)
        {
            bool exists = false;
            foreach (var card in cards)
            {
                if (card.Id == template.Id)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                cards.Add(new CollectionCardState
                {
                    Id = template.Id,
                    Amount = 0,
                    Level = 0,
                    IsUse = false
                });
                changed = true;
            }
        }
        if (changed)
        {
            SaveCards(player, cards);
        }
        return cards;
    }

    /// <summary>Xử lý gói tin sổ sưu tầm thẻ (RADA_CARD).</summary>
    public static void HandleCard(Player? player, Message? message)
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
            byte action = reader.ReadByte();
            int id = -1;
            if (reader.Available > 0)
            {
                id = reader.ReadShort();
            }
            if (action == 0)
            {
                ViewCollectionBook(p);
            }
            else if (action == 1)
            {
                ToggleCard(p, id);
            }
        }
        catch (Exception ex)
        {
            Log.Error("CrackBallService.HandleCard", ex);
        }
    }

    /// <summary>Gửi toàn bộ sổ sưu tầm thẻ của nhân vật.</summary>
    public static void ViewCollectionBook(Player player)
    {
        EnsureTemplates();
        var cards = EnsureCards(player);
        short oldEff = player.IdAuraEff;
        RecalculateAura(player);
        if (oldEff != player.IdAuraEff)
        {
            BroadcastAura(player);
        }
        var views = new List<CollectionBookCardView>();
        foreach (var card in cards)
        {
            var template = GetTemplate(card.Id);
            if (template is null)
            {
                continue;
            }
            var view = new CollectionBookCardView
            {
                Id = (short)card.Id,
                Icon = template.Icon,
                Rank = template.Rank,
                Amount = (byte)Math.Clamp(card.Amount, 0, 255),
                MaxAmount = template.MaxAmount,
                Type = template.Type,
                TemplateId = template.TemplateId,
                Head = template.Head,
                Body = template.Body,
                Leg = template.Leg,
                Bag = template.Bag,
                Name = template.Name,
                Info = template.Info,
                Level = card.Level,
                IsUse = card.IsUse,
                Options = template.Options
                    .Select(o => new CollectionBookOptionView { Id = o.Id, Param = o.Param, ActiveCard = o.ActiveCard })
                    .ToList()
            };
            views.Add(view);
        }
        player.Service.SendCollectionBook(views);
    }

    /// <summary>Bật hoặc tắt sử dụng một thẻ sưu tầm đã mở cấp.</summary>
    private static void ToggleCard(Player player, int id)
    {
        var cards = EnsureCards(player);
        CollectionCardState? card = null;
        foreach (var item in cards)
        {
            if (item.Id == id)
            {
                card = item;
                break;
            }
        }
        if (card is null || card.Level <= 0)
        {
            return;
        }
        card.IsUse = !card.IsUse;
        SaveCards(player, cards);
        var service = player.Service;
        service.SendUseCard((short)card.Id, card.IsUse);
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        service.LoadPoint();
        BroadcastLoadBody(player);
        short oldEff = player.IdAuraEff;
        RecalculateAura(player);
        if (oldEff != player.IdAuraEff)
        {
            BroadcastAura(player);
        }
        player.SaveData();
    }

    /// <summary>Tính lại hiệu ứng hào quang từ thẻ đang dùng và trang bị ô 14.</summary>
    public static void RecalculateAura(Player player)
    {
        short id = -1;
        var cards = LoadCards(player);
        foreach (var card in cards)
        {
            if (card.IsUse && card.Id == AuraCardId)
            {
                var template = GetTemplate(card.Id);
                id = template is not null ? template.Aura : (short)-1;
                break;
            }
        }
        if (player.ItemBody.Length > AuraSlot && player.ItemBody[AuraSlot] is not null)
        {
            id = player.ItemBody[AuraSlot]!.Template.Part;
        }
        player.IdAuraEff = id;
    }

    private static void BroadcastLoadBody(Player player)
    {
        var zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        Player[] targets;
        lock (zone.Players)
        {
            targets = zone.Players.ToArray();
        }
        foreach (var target in targets)
        {
            if (target is null || ReferenceEquals(target, player))
            {
                continue;
            }
            if (target.Session is null)
            {
                continue;
            }
            target.Service.PlayerLoadBody(player);
        }
    }

    private static void BroadcastAura(Player player)
    {
        var zone = player.Zone;
        if (zone is null)
        {
            player.Service.SendIdAuraEff(player.Id, player.IdAuraEff);
            return;
        }
        Player[] targets;
        lock (zone.Players)
        {
            targets = zone.Players.ToArray();
        }
        foreach (var target in targets)
        {
            if (target is null || target.Session is null)
            {
                continue;
            }
            target.Service.SendIdAuraEff(player.Id, player.IdAuraEff);
        }
    }

    /// <summary>Cộng một mảnh thẻ sưu tầm vào sổ khi nhân vật dùng vật phẩm mảnh.</summary>
    public static bool UseCollectibleCard(Player? player, Item? item)
    {
        var p = player;
        if (p is null || item is null)
        {
            return false;
        }
        try
        {
            var cards = EnsureCards(p);
            CollectionCardState? card = null;
            foreach (var entry in cards)
            {
                if (entry.Id == item.Id)
                {
                    card = entry;
                    break;
                }
            }
            if (card is null)
            {
                return false;
            }
            var service = p.Service;
            if (card.Level == 3)
            {
                service.SendThongBao("Bạn đã max level của thẻ này");
                return false;
            }
            int index = item.IndexUI;
            var bag = p.ItemBag;
            if (bag is null || index < 0 || index >= bag.Length || bag[index] is null || bag[index]!.Id != item.Id)
            {
                index = p.GetIndexBagById(item.Id);
            }
            if (index < 0)
            {
                return false;
            }
            p.RemoveItem(index, 1);
            card.Amount++;
            var template = GetTemplate(card.Id);
            int maxAmount = template?.MaxAmount ?? 0;
            service.SendCardExp((short)card.Id, card.Amount, maxAmount);
            if (maxAmount > 0 && card.Amount >= maxAmount)
            {
                card.Amount = 0;
                card.Level++;
                if (card.IsUse)
                {
                    p.Info.SetInfo(p.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, p);
                    service.LoadPoint();
                    BroadcastLoadBody(p);
                }
                service.SendCardLevel((short)card.Id, card.Level);
            }
            SaveCards(p, cards);
            service.SendThongBao("Mảnh được cộng vào Sổ Sưu Tầm");
            p.SaveData();
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("CrackBallService.UseCollectibleCard", ex);
            return false;
        }
    }

    /// <summary>Đọc danh sách vật phẩm trong rương vòng quay may mắn.</summary>
    public static List<Item> GetBox(Player player)
    {
        return ItemJson.ParseArray(player.BoxCrackBall);
    }

    /// <summary>Lưu danh sách vật phẩm trong rương vòng quay may mắn.</summary>
    public static void SaveBox(Player player, List<Item> items)
    {
        player.BoxCrackBall = ItemJson.ToJson(items);
    }

    /// <summary>Thêm một vật phẩm vào rương vòng quay may mắn (không tự lưu nhân vật).</summary>
    public static void AddToBox(Player player, Item item)
    {
        var items = GetBox(player);
        items.Add(item);
        SaveBox(player, items);
    }

    /// <summary>Thêm nhiều vật phẩm vào rương vòng quay may mắn (không tự lưu nhân vật).</summary>
    public static void AddToBox(Player player, IEnumerable<Item> itemsToAdd)
    {
        var items = GetBox(player);
        foreach (var item in itemsToAdd)
        {
            items.Add(item);
        }
        SaveBox(player, items);
    }

    /// <summary>Xóa vật phẩm theo vị trí khỏi rương vòng quay may mắn.</summary>
    public static bool RemoveFromBox(Player player, int index)
    {
        var items = GetBox(player);
        if (index < 0 || index >= items.Count)
        {
            return false;
        }
        items.RemoveAt(index);
        SaveBox(player, items);
        player.SaveData();
        return true;
    }
}
