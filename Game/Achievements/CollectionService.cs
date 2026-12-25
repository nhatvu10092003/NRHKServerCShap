// ============================================================================
// Tệp: CollectionService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ sổ sưu tầm thẻ (RADA_CARD): nạp mẫu từ bảng
//            nr_collection_book, lưu trạng thái thẻ của nhân vật, gửi giao diện sổ,
//            bật/tắt thẻ, cộng mảnh thẻ, nâng cấp thẻ và tính hiệu ứng hào quang.
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Achievements;

/// <summary>Xử lý sổ sưu tầm thẻ của nhân vật theo mẫu trong bảng nr_collection_book.</summary>
public static class CollectionService
{
    private const int AuraCardId = 956;
    private const int AuraSlot = 14;

    private static readonly object Sync = new();
    private static List<CardTemplate>? _templateList;
    private static Dictionary<int, CardTemplate>? _templateMap;

    /// <summary>Danh sách mẫu thẻ sưu tầm theo thứ tự mã thẻ.</summary>
    public static List<CardTemplate> GetTemplates()
    {
        EnsureTemplates();
        lock (Sync)
        {
            return _templateList is null
                ? new List<CardTemplate>()
                : new List<CardTemplate>(_templateList);
        }
    }

    /// <summary>Lấy mẫu thẻ sưu tầm theo mã thẻ.</summary>
    public static CardTemplate? GetTemplate(int id)
    {
        EnsureTemplates();
        lock (Sync)
        {
            return _templateMap is not null && _templateMap.TryGetValue(id, out var template)
                ? template
                : null;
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
            var list = new List<CardTemplate>();
            var map = new Dictionary<int, CardTemplate>();
            try
            {
                foreach (var row in Database.Database.Query("SELECT * FROM nr_collection_book ORDER BY id"))
                {
                    var template = new CardTemplate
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
                        Aura = (short)UserData.ToInt(row.GetValueOrDefault("aura")),
                        Options = ParseOptions(UserData.ToStr(row.GetValueOrDefault("options")))
                    };
                    list.Add(template);
                    map[template.Id] = template;
                }
            }
            catch (Exception ex)
            {
                Log.Error("CollectionService.EnsureTemplates", ex);
            }
            _templateList = list;
            _templateMap = map;
        }
    }

    private static List<CardOption> ParseOptions(string? json)
    {
        var options = new List<CardOption>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return options;
        }
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return options;
            }
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }
                options.Add(new CardOption
                {
                    Id = ReadInt(element, "id"),
                    Param = ReadInt(element, "param"),
                    ActiveCard = (byte)Math.Clamp(ReadInt(element, "active_card"), 0, 255)
                });
            }
        }
        catch (JsonException ex)
        {
            Log.Error("CollectionService.ParseOptions", ex);
        }
        return options;
    }

    private static int ReadInt(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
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
    public static List<CollectionCardState> LoadCards(Player player)
    {
        if (string.IsNullOrWhiteSpace(player.CollectionBook))
        {
            return new List<CollectionCardState>();
        }
        try
        {
            return JsonSerializer.Deserialize<List<CollectionCardState>>(player.CollectionBook)
                ?? new List<CollectionCardState>();
        }
        catch (JsonException)
        {
            return new List<CollectionCardState>();
        }
    }

    /// <summary>Ghi danh sách thẻ sưu tầm vào cột CollectionBook (chưa ghi DB).</summary>
    public static void SaveCards(Player player, List<CollectionCardState> cards)
    {
        try
        {
            player.CollectionBook = JsonSerializer.Serialize(cards);
        }
        catch (JsonException ex)
        {
            Log.Error("CollectionService.SaveCards", ex);
        }
    }

    /// <summary>Bổ sung các thẻ còn thiếu theo mẫu và trả về danh sách thẻ của nhân vật.</summary>
    public static List<CollectionCardState> EnsureCards(Player player)
    {
        var cards = LoadCards(player);
        bool changed = false;
        foreach (var template in GetTemplates())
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

    /// <summary>Khởi tạo sổ sưu tầm khi nhân vật vào game và tính lại hào quang thẻ.</summary>
    public static void InitializeCollectionBook(Player player)
    {
        if (player is null)
        {
            return;
        }
        EnsureCards(player);
        RecalculateAura(player);
    }

    /// <summary>Tìm trạng thái thẻ theo mã thẻ.</summary>
    public static CollectionCardState? GetCard(Player player, int id)
    {
        foreach (var card in EnsureCards(player))
        {
            if (card.Id == id)
            {
                return card;
            }
        }
        return null;
    }

    /// <summary>Xử lý gói tin sổ sưu tầm thẻ (RADA_CARD).</summary>
    public static void HandleClientAction(Player? player, Message? message)
    {
        var target = player;
        if (target is null || message is null)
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
                SendCollectionBook(target);
            }
            else if (action == 1)
            {
                ToggleCard(target, id);
            }
        }
        catch (Exception ex)
        {
            Log.Error("CollectionService.HandleClientAction", ex);
        }
    }

    /// <summary>
    /// Gửi toàn bộ sổ sưu tầm thẻ cho máy khách (RADA_CARD action 0) đúng thứ tự
    /// trường của giao thức: mã thẻ, biểu tượng, hạng, mảnh, tối đa, loại, ngoại hình,
    /// tên, mô tả, cấp, đang dùng và danh sách chỉ số kèm mốc kích hoạt.
    /// </summary>
    public static void SendCollectionBook(Player? player)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        var cards = EnsureCards(target);
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(0);
        int count = 0;
        foreach (var card in cards)
        {
            if (GetTemplate(card.Id) is not null)
            {
                count++;
            }
        }
        writer.WriteShort(count);
        foreach (var card in cards)
        {
            var template = GetTemplate(card.Id);
            if (template is null)
            {
                continue;
            }
            writer.WriteShort((short)card.Id);
            writer.WriteShort(template.Icon);
            writer.WriteByte(template.Rank);
            writer.WriteByte(Math.Clamp(card.Amount, 0, 255));
            writer.WriteByte(template.MaxAmount);
            writer.WriteByte(template.Type);
            if (template.Type == 0)
            {
                writer.WriteShort(template.TemplateId);
            }
            else
            {
                writer.WriteShort(template.Head);
                writer.WriteShort(template.Body);
                writer.WriteShort(template.Leg);
                writer.WriteShort(template.Bag);
            }
            writer.WriteUTF(template.Name);
            writer.WriteUTF(template.Info);
            writer.WriteByte(Math.Clamp(card.Level, 0, 255));
            writer.WriteBoolean(card.IsUse);
            writer.WriteByte(template.Options.Count);
            foreach (var option in template.Options)
            {
                var formatted = new ItemOption(option.Id, option.Param);
                int param = formatted.FormatParam();
                writer.WriteShort(formatted.Id);
                writer.WriteInt(param);
                writer.WriteByte(option.ActiveCard);
            }
        }
        writer.Flush();
        target.Service.SendMessage(message);
    }

    /// <summary>Gửi trạng thái bật/tắt sử dụng của một thẻ (RADA_CARD action 1).</summary>
    public static void SendUseCard(Player? player, int id, bool isUse)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(1);
        writer.WriteShort((short)id);
        writer.WriteBoolean(isUse);
        writer.Flush();
        target.Service.SendMessage(message);
    }

    /// <summary>Gửi cấp độ mới của một thẻ (RADA_CARD action 2).</summary>
    public static void SendCardLevel(Player? player, int id, int level)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(2);
        writer.WriteShort((short)id);
        writer.WriteByte(Math.Clamp(level, 0, 255));
        writer.Flush();
        target.Service.SendMessage(message);
    }

    /// <summary>Gửi tiến độ mảnh thẻ hiện tại (RADA_CARD action 3).</summary>
    public static void SendCardExp(Player? player, int id, int amount, int maxAmount)
    {
        var target = player;
        if (target is null)
        {
            return;
        }
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(3);
        writer.WriteShort((short)id);
        writer.WriteByte(Math.Clamp(amount, 0, 255));
        writer.WriteByte(Math.Clamp(maxAmount, 0, 255));
        writer.Flush();
        target.Service.SendMessage(message);
    }

    /// <summary>Gửi hiệu ứng hào quang đang kích hoạt của một nhân vật (RADA_CARD action 4).</summary>
    public static void SendIdAuraEff(Player? target, int id, short effId)
    {
        var receiver = target;
        if (receiver is null)
        {
            return;
        }
        using var message = new Message(Command.RADA_CARD);
        var writer = message.Writer;
        writer.WriteByte(4);
        writer.WriteInt(id);
        writer.WriteShort(effId);
        writer.Flush();
        receiver.Service.SendMessage(message);
    }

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
        SendUseCard(player, card.Id, card.IsUse);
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
        foreach (var card in LoadCards(player))
        {
            if (card.IsUse && card.Id == AuraCardId)
            {
                var template = GetTemplate(card.Id);
                if (template is not null)
                {
                    id = template.Aura;
                    break;
                }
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
            if (target is null || ReferenceEquals(target, player) || target.Session is null)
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
            SendIdAuraEff(player, player.Id, player.IdAuraEff);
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
            SendIdAuraEff(target, player.Id, player.IdAuraEff);
        }
    }

    /// <summary>
    /// Cộng một mảnh thẻ sưu tầm vào sổ khi nhân vật dùng vật phẩm mảnh thẻ: trừ vật
    /// phẩm, tăng số mảnh, nâng cấp thẻ khi đủ mảnh và thông báo cho máy khách.
    /// </summary>
    public static bool UseCollectibleCard(Player? player, Item? item)
    {
        var target = player;
        if (target is null || item is null)
        {
            return false;
        }
        try
        {
            var cards = EnsureCards(target);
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
            var service = target.Service;
            if (card.Level == 3)
            {
                service.SendThongBao("Bạn đã max level của thẻ này");
                return false;
            }
            int index = item.IndexUI;
            var bag = target.ItemBag;
            if (bag is null || index < 0 || index >= bag.Length || bag[index] is null || bag[index]!.Id != item.Id)
            {
                index = target.GetIndexBagById(item.Id);
            }
            if (index < 0)
            {
                return false;
            }
            target.RemoveItem(index, 1);
            card.Amount++;
            var template = GetTemplate(card.Id);
            int maxAmount = template?.MaxAmount ?? 0;
            SendCardExp(target, card.Id, card.Amount, maxAmount);
            if (maxAmount > 0 && card.Amount >= maxAmount)
            {
                card.Amount = 0;
                card.Level++;
                if (card.IsUse)
                {
                    target.Info.SetInfo(target.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, target);
                    service.LoadPoint();
                    BroadcastLoadBody(target);
                }
                SendCardLevel(target, card.Id, card.Level);
            }
            SaveCards(target, cards);
            service.SendThongBao("Mảnh được cộng vào Sổ Sưu Tầm");
            target.SaveData();
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("CollectionService.UseCollectibleCard", ex);
            return false;
        }
    }
}
