// ============================================================================
// Tệp: DiscipleService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nạp đệ tử từ cơ sở dữ liệu, xử lý trạng thái đệ tử (PET_STATUS) và
//            gửi thông tin chi tiết đệ tử (DISCIPLE_INFO) theo đúng giao thức.
// ============================================================================

using System.Globalization;
using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;
using NgocRongHoanKy.Database;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Một dòng kỹ năng hiển thị trong bảng thông tin đệ tử.</summary>
public sealed class DiscipleSkillView
{
    public short Id { get; set; }
    public string MoreInfo { get; set; } = string.Empty;
}

/// <summary>Dữ liệu hiển thị của đệ tử được gửi về máy khách.</summary>
public sealed class DiscipleInfoView
{
    public short Head { get; set; }
    public Item?[] Items { get; set; } = new Item?[15];
    public long Hp { get; set; }
    public long HpFull { get; set; }
    public long Mp { get; set; }
    public long MpFull { get; set; }
    public long DamageFull { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StrLevel { get; set; } = string.Empty;
    public long Power { get; set; }
    public long Potential { get; set; }
    public byte DiscipleStatus { get; set; }
    public byte PetBonus { get; set; }
    public short Stamina { get; set; }
    public short MaxStamina { get; set; }
    public byte CriticalFull { get; set; }
    public short DefenseFull { get; set; }
    public List<DiscipleSkillView> Skills { get; set; } = new();
}

/// <summary>Kỹ năng đệ tử chưa mở (bảng nr_skill_disciple).</summary>
public sealed class PetSkillInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public long PowerRequire { get; set; }
    public List<int> Skills { get; set; } = new();
    public string MoreInfo => $"Cần {Utils.Utils.FormatNumber(PowerRequire)} sức mạnh để mở";
}

/// <summary>Bản ghi đệ tử đã nạp từ bảng nr_disciple.</summary>
public sealed class DiscipleRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte Planet { get; set; }
    public byte Status { get; set; }
    public byte SkillOpened { get; set; }
    public byte Type { get; set; }
    public byte Bonus { get; set; }
    public string InfoJson { get; set; } = string.Empty;
    public string ItemBodyJson { get; set; } = string.Empty;
    public string SkillJson { get; set; } = string.Empty;
    public List<Item> Items { get; set; } = new();
    public PlayerInfo? Info { get; set; }
}

/// <summary>Nghiệp vụ đệ tử: nạp dữ liệu, trạng thái và gửi thông tin.</summary>
public static class DiscipleService
{
    private static readonly object Sync = new();
    private static List<PetSkillInfo>? _petSkills;
    private static Dictionary<int, List<string>>? _captions;

    /// <summary>Nạp đệ tử của nhân vật theo mã đệ tử (ưu tiên mã âm như bản Java).</summary>
    public static DiscipleRecord? LoadDisciple(int playerId)
    {
        try
        {
            var row = Database.Database.QueryFirst(
                "SELECT * FROM nr_disciple WHERE id = @id LIMIT 1",
                Database.Database.Param("@id", -playerId));
            if (row is null)
            {
                row = Database.Database.QueryFirst(
                    "SELECT * FROM nr_disciple WHERE id = @id LIMIT 1",
                    Database.Database.Param("@id", playerId));
            }
            if (row is null)
            {
                return null;
            }
            return FromRow(row);
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.LoadDisciple", ex);
            return null;
        }
    }

    private static DiscipleRecord FromRow(Dictionary<string, object?> row)
    {
        var record = new DiscipleRecord
        {
            Id = UserData.ToInt(row.GetValueOrDefault("id")),
            Name = UserData.ToStr(row.GetValueOrDefault("name")),
            Planet = UserData.ToByte(row.GetValueOrDefault("planet")),
            Status = UserData.ToByte(row.GetValueOrDefault("status")),
            SkillOpened = UserData.ToByte(row.GetValueOrDefault("skill_opened")),
            Type = UserData.ToByte(row.GetValueOrDefault("type")),
            Bonus = UserData.ToByte(row.GetValueOrDefault("bonus")),
            InfoJson = UserData.ToStr(row.GetValueOrDefault("info")),
            ItemBodyJson = UserData.ToStr(row.GetValueOrDefault("item_body")),
            SkillJson = UserData.ToStr(row.GetValueOrDefault("skill"))
        };
        try
        {
            record.Items = ItemJson.ParseArray(record.ItemBodyJson);
        }
        catch (JsonException ex)
        {
            Log.Error("DiscipleService.FromRow item_body", ex);
            record.Items = new List<Item>();
        }
        record.Info = ParseInfo(record.InfoJson, record.Planet);
        return record;
    }

    private static PlayerInfo? ParseInfo(string? json, byte planet)
    {
        int classId = planet == 3 ? 0 : planet;
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }
        try
        {
            var info = JsonSerializer.Deserialize<PlayerInfo>(json);
            return info ?? new PlayerInfo(classId);
        }
        catch (JsonException ex)
        {
            Log.Error("DiscipleService.ParseInfo", ex);
            return new PlayerInfo(classId);
        }
        catch (NotSupportedException ex)
        {
            Log.Error("DiscipleService.ParseInfo", ex);
            return new PlayerInfo(classId);
        }
    }

    /// <summary>Xử lý gói PET_STATUS: đọc trạng thái đệ tử và áp dụng.</summary>
    public static void HandlePetStatus(Player? player, Message? message)
    {
        if (player is null || message is null)
        {
            return;
        }
        try
        {
            if (message.Reader.Available <= 0)
            {
                return;
            }
            byte status = message.Reader.ReadByte();
            PetStatus(player, status);
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.HandlePetStatus", ex);
        }
    }

    /// <summary>Đổi trạng thái đệ tử theo yêu cầu của sư phụ.</summary>
    public static void PetStatus(Player? player, byte status)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        try
        {
            Player? live = p.MyDisciple ?? DiscipleBotService.EnsureLive(p);
            if (live is not null)
            {
                DiscipleBotService.PetStatus(p, status);
                return;
            }
            var disciple = LoadDisciple(p.Id);
            if (disciple is null)
            {
                return;
            }
            byte oldStatus = disciple.Status;
            disciple.Status = status;
            var service = p.Service;
            bool stopAfterMessage = false;
            switch (status)
            {
                case 0:
                    service.SendChatById(disciple.Id, "Ok con theo sư phụ");
                    break;
                case 1:
                    service.SendChatById(disciple.Id, "Ok con sẽ bảo vệ sư phụ");
                    break;
                case 2:
                    service.SendChatById(disciple.Id, "Ok sư phụ để con lo cho");
                    break;
                case 3:
                    service.SendChatById(disciple.Id, "Ok con về, bibi sư phụ");
                    break;
                case 4:
                    disciple.Status = 3;
                    service.SendThongBao("Không thể thực hiện");
                    stopAfterMessage = true;
                    break;
                case 5:
                    service.SendThongBao("Không thể thực hiện");
                    break;
                default:
                    break;
            }
            if (!stopAfterMessage && disciple.Info is not null && disciple.Info.Hp <= 0)
            {
                service.SendChatById(disciple.Id, "Sư phụ ơi cho con đậu thần");
            }
            if (disciple.Status != oldStatus)
            {
                UpdateStatus(disciple.Id, disciple.Status);
            }
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.PetStatus", ex);
        }
    }

    private static void UpdateStatus(int discipleId, byte status)
    {
        try
        {
            Database.Database.Execute(
                "UPDATE nr_disciple SET status = @status WHERE id = @id",
                Database.Database.Param("@status", status),
                Database.Database.Param("@id", discipleId));
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.UpdateStatus", ex);
        }
    }

    /// <summary>Xử lý gói DISCIPLE_INFO: gửi thông tin chi tiết đệ tử.</summary>
    public static void HandleDiscipleInfo(Player? player, Message? message)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        try
        {
            SendInfo(p);
            if (message is not null && message.Reader.Available > 0)
            {
                byte flag = message.Reader.ReadByte();
                if (flag != 0)
                {
                    // Bản Java ghi nhận infoClient bất thường; phần lưu vết chưa có ở bản C#.
                    Log.Debug($"DiscipleInfo: gói bất thường từ {p.Name}");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.HandleDiscipleInfo", ex);
        }
    }

    /// <summary>Gửi gói DISCIPLE_INFO (kiểu 2) cho chủ nhân của đệ tử.</summary>
    public static void SendInfo(Player? player)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        if (p.MyDisciple is { IsDisciple: true } live)
        {
            live.Info.ApplyCharLevelPercent(ServerData.Current?.Powers ?? new List<long>());
            live.Info.SetInfo(live.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, live);
            var liveSkills = new List<DiscipleSkillView>();
            foreach (var skill in live.Skills)
            {
                liveSkills.Add(new DiscipleSkillView
                {
                    Id = skill.Id,
                    MoreInfo = skill.Template.Name
                });
            }
            var allPetSkills = GetPetSkills();
            for (int i = liveSkills.Count; i < allPetSkills.Count; i++)
            {
                liveSkills.Add(new DiscipleSkillView
                {
                    Id = -1,
                    MoreInfo = allPetSkills[i].MoreInfo
                });
            }
            var liveView = new DiscipleInfoView
            {
                Head = live.Head,
                Items = live.ItemBody,
                Hp = live.Info.Hp,
                HpFull = live.Info.HpFull,
                Mp = live.Info.Mp,
                MpFull = live.Info.MpFull,
                DamageFull = live.Info.DamageFull,
                Name = live.Name,
                StrLevel = GetStrLevel(live.Gender, live.Info),
                Power = live.Info.Power,
                Potential = live.Info.Potential,
                DiscipleStatus = live.DiscipleStatus,
                PetBonus = live.PetBonus,
                Stamina = live.Info.Stamina,
                MaxStamina = live.Info.MaxStamina,
                CriticalFull = (byte)Math.Clamp(live.Info.CriticalFull, 0, 255),
                DefenseFull = (short)Math.Clamp(live.Info.DefenseFull, short.MinValue, short.MaxValue),
                Skills = liveSkills
            };
            p.Service.SendPetInfo(liveView);
            return;
        }
        var disciple = LoadDisciple(p.Id);
        if (disciple is null)
        {
            return;
        }
        int classId = disciple.Planet == 3 ? 0 : disciple.Planet;
        var info = disciple.Info ?? new PlayerInfo(classId);
        var powers = ServerData.Current?.Powers;
        if (powers is not null)
        {
            info.ApplyCharLevelPercent(powers);
        }
        var itemBody = BuildItemBody(disciple.Items);
        info.SetInfo(itemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0);
        var view = new DiscipleInfoView
        {
            Head = GetDefaultHead(disciple, info),
            Items = itemBody,
            Hp = info.Hp,
            HpFull = info.HpFull,
            Mp = info.Mp,
            MpFull = info.MpFull,
            DamageFull = info.DamageFull,
            Name = disciple.Name,
            StrLevel = GetStrLevel(disciple.Planet, info),
            Power = info.Power,
            Potential = info.Potential,
            DiscipleStatus = disciple.Status,
            PetBonus = disciple.Bonus,
            Stamina = info.Stamina,
            MaxStamina = info.MaxStamina,
            CriticalFull = (byte)Math.Clamp(info.CriticalFull, 0, 255),
            DefenseFull = (short)Math.Clamp(info.DefenseFull, short.MinValue, short.MaxValue),
            Skills = BuildSkills(disciple)
        };
        p.Service.SendPetInfo(view);
    }

    /// <summary>Sắp xếp trang bị đệ tử vào 15 ô hiển thị như bản Java.</summary>
    public static Item?[] BuildItemBody(List<Item> items)
    {
        var itemBody = new Item?[15];
        foreach (var item in items)
        {
            if (item is null || item.IsNull())
            {
                continue;
            }
            int index = ResolveItemBodySlot(item.Template.Type, item.Template);
            if (index < 0 || index >= itemBody.Length)
            {
                continue;
            }
            itemBody[index] = item;
        }
        return itemBody;
    }

    private static int ResolveItemBodySlot(int templateType, ItemTemplate template)
    {
        if (templateType == 32)
        {
            return 6;
        }
        if (templateType == 23 || templateType == 24)
        {
            return 7;
        }
        if (templateType == 11)
        {
            return 8;
        }
        if (templateType == 36)
        {
            return 9;
        }
        if (templateType == 35)
        {
            return 10;
        }
        if (templateType == Item.TypeDanhHieu)
        {
            return 11;
        }
        if (templateType == 18 && template.IsDeTu())
        {
            return 12;
        }
        if (templateType == 26 && template.IsDeTu())
        {
            return 13;
        }
        return templateType;
    }

    public static short GetDefaultHead(DiscipleRecord disciple, PlayerInfo info)
    {
        if (disciple.Type == 2)
        {
            return 421;
        }
        if (disciple.Type == 1)
        {
            return 297;
        }
        bool high = info.Power >= 1500000;
        return disciple.Planet switch
        {
            0 => (short)(high ? 304 : 285),
            1 => (short)(high ? 305 : 288),
            2 => (short)(high ? 303 : 282),
            _ => 285
        };
    }

    /// <summary>Danh sách kỹ năng đã học và các kỹ năng chưa mở của đệ tử.</summary>
    private static List<DiscipleSkillView> BuildSkills(DiscipleRecord disciple)
    {
        var result = new List<DiscipleSkillView>();
        int classId = disciple.Planet == 3 ? 0 : disciple.Planet;
        foreach (var entry in ParseSkills(disciple.SkillJson))
        {
            var skill = ServerData.Current?.FindSkill(classId, entry.TemplateId, entry.Level);
            if (skill is null)
            {
                skill = FindAnySkill(entry.TemplateId, entry.Level);
            }
            if (skill is null)
            {
                continue;
            }
            result.Add(new DiscipleSkillView
            {
                Id = skill.Id,
                MoreInfo = skill.Template.Name
            });
        }
        var petSkills = GetPetSkills();
        for (int i = result.Count; i < petSkills.Count; i++)
        {
            result.Add(new DiscipleSkillView
            {
                Id = -1,
                MoreInfo = petSkills[i].MoreInfo
            });
        }
        return result;
    }

    /// <summary>Tìm kỹ năng theo mã mẫu trong mọi hệ nếu lớp hiện tại không có.</summary>
    public static Skill? FindAnySkill(int templateId, int level)
    {
        var data = ServerData.Current;
        if (data is null)
        {
            return null;
        }
        for (int i = 0; i < data.Classes.Count; i++)
        {
            var skill = data.FindSkill(i, templateId, level);
            if (skill is not null)
            {
                return skill;
            }
        }
        return null;
    }

    /// <summary>Chuyển một vật phẩm từ hành trang của sư phụ sang trang bị đệ tử.</summary>
    public static void ItemBagToPet(Player player, int index)
    {
        if (player is null)
        {
            return;
        }
        DiscipleRecord? disciple = LoadDisciple(player.Id);
        if (disciple is null)
        {
            return;
        }
        if (player.IsDeadFlag)
        {
            return;
        }
        if (player.IsTrading)
        {
            player.Service.SendThongBao("Không thể thực hiện khi đang giao dịch");
            return;
        }
        if (disciple.Info is null || disciple.Info.Power < 1_500_000L)
        {
            player.Service.SendThongBao("Yêu cầu sức mạnh đệ tử 1500000 trở lên");
            return;
        }
        if (index < 0 || index >= player.ItemBag.Length)
        {
            return;
        }
        Item? item = player.ItemBag[index];
        if (item is null || item.IsNull())
        {
            return;
        }
        ItemTemplate template = item.Template;
        if (template.IsSuPhu())
        {
            player.Service.SendThongBao("Chỉ dành cho sự phụ");
            return;
        }
        if (disciple.Planet != 3 && template.Gender <= 2 && template.Gender != disciple.Planet)
        {
            player.Service.SendThongBao("Không thể sử dụng trang bị này");
            return;
        }
        if (template.Require > disciple.Info.Power)
        {
            player.Service.SendThongBao("Sức mạnh không đạt yêu cầu.");
            return;
        }
        int slot = ResolveItemBodySlot(template.Type, template);
        if (slot < 0 || slot >= 14)
        {
            return;
        }
        Item?[] body = BuildItemBody(disciple.Items);
        Item? old = body[slot];
        Item equipped = item.Clone();
        equipped.IndexUI = slot;
        body[slot] = equipped;
        if (old is not null)
        {
            Item oldClone = old.Clone();
            oldClone.IndexUI = index;
            player.ItemBag[index] = oldClone;
        }
        else
        {
            player.ItemBag[index] = null;
            player.SortBag(index, false);
        }
        SaveDiscipleEquipment(disciple, body);
        ApplyLiveEquipment(player, body);
        player.Service.SetItemBag();
        SendInfo(player);
    }

    /// <summary>Chuyển một vật phẩm từ trang bị đệ tử về hành trang của sư phụ.</summary>
    public static void ItemPetToBag(Player player, int index)
    {
        if (player is null)
        {
            return;
        }
        DiscipleRecord? disciple = LoadDisciple(player.Id);
        if (disciple is null)
        {
            return;
        }
        if (player.IsDeadFlag)
        {
            return;
        }
        if (player.IsTrading)
        {
            player.Service.SendThongBao("Không thể thực hiện khi đang giao dịch");
            return;
        }
        if (index < 0 || index >= 15)
        {
            return;
        }
        Item?[] body = BuildItemBody(disciple.Items);
        Item? item = body[index];
        if (item is null || item.IsNull())
        {
            return;
        }
        if (player.GetSlotNullInBag() == 0)
        {
            player.Service.ServerMessage2("Hành trang đã đầy, không thể chứa thêm");
            return;
        }
        int bagIndex = -1;
        for (int i = 0; i < player.ItemBag.Length; i++)
        {
            if (player.ItemBag[i] is null)
            {
                bagIndex = i;
                break;
            }
        }
        if (bagIndex < 0)
        {
            return;
        }
        Item clone = item.Clone();
        clone.IndexUI = bagIndex;
        player.ItemBag[bagIndex] = clone;
        body[index] = null;
        SaveDiscipleEquipment(disciple, body);
        ApplyLiveEquipment(player, body);
        player.Service.SetItemBag();
        SendInfo(player);
        player.Service.LoadPoint();
    }

    private static void ApplyLiveEquipment(Player player, Item?[] body)
    {
        if (player.MyDisciple is not { IsDisciple: true } bot)
        {
            return;
        }
        bot.ItemBody = body;
        bot.UpdateSkin();
        bot.Info.SetInfo(body, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
        if (bot.Zone is not null)
        {
            bot.BroadcastLoadBody();
        }
    }

    private static void SaveDiscipleEquipment(DiscipleRecord disciple, Item?[] body)
    {
        try
        {
            var items = new List<Item>();
            foreach (var item in body)
            {
                if (item is null || item.IsNull())
                {
                    continue;
                }
                items.Add(item);
            }
            int classId = disciple.Planet == 3 ? 0 : disciple.Planet;
            PlayerInfo info = disciple.Info ?? new PlayerInfo(classId);
            info.ApplyCharLevelPercent(ServerData.Current?.Powers ?? new List<long>());
            info.SetInfo(body, ServerData.Current?.ItemOptionTemplates.Count ?? 0);
            string itemBodyJson = ItemJson.ToJson(items);
            string infoJson = JsonSerializer.Serialize(info);
            Database.Database.Execute(
                "UPDATE nr_disciple SET item_body = @item_body, info = @info WHERE id = @id",
                Database.Database.Param("@item_body", itemBodyJson),
                Database.Database.Param("@info", infoJson),
                Database.Database.Param("@id", disciple.Id));
            disciple.Items = items;
            disciple.ItemBodyJson = itemBodyJson;
            disciple.Info = info;
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.SaveDiscipleEquipment", ex);
        }
    }

    /// <summary>Tăng giới hạn sức mạnh của đệ tử và lưu vào bảng nr_disciple.</summary>
    public static int IncrementPowerLimit(int playerId)
    {
        try
        {
            DiscipleRecord? disciple = LoadDisciple(playerId);
            if (disciple?.Info is null)
            {
                return -1;
            }
            disciple.Info.NumberOpenLimitedPower++;
            string infoJson = JsonSerializer.Serialize(disciple.Info);
            Database.Database.Execute(
                "UPDATE nr_disciple SET info = @info WHERE id = @id",
                Database.Database.Param("@info", infoJson),
                Database.Database.Param("@id", disciple.Id));
            return disciple.Info.NumberOpenLimitedPower;
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.IncrementPowerLimit", ex);
            return -1;
        }
    }

    /// <summary>Đổi kỹ năng đệ tử theo vật phẩm (1: Kamejoko, 2: Thái Dương Hạ San, 3: Biến Hình).</summary>
    public static bool UpdateSkillFromItem(Player player, int index)
    {
        Player? bot = player.MyDisciple ?? DiscipleBotService.EnsureLive(player);
        if (bot is null)
        {
            player.Service.SendThongBao("Bạn chưa có đệ tử");
            return false;
        }
        if (bot.SkillOpened < index + 1)
        {
            player.Service.ServerMessage2("Đệ tử của bạn cần học kĩ năng trước khi sử dụng vật phẩm này");
            return false;
        }
        if (!DiscipleBotService.UpdateSkillFromItem(bot, index))
        {
            return false;
        }
        DiscipleBotService.Persist(player);
        player.Service.ServerMessage2("Bạn đã đổi skill thành công");
        return true;
    }

    /// <summary>Nâng cấp kỹ năng đệ tử theo vật phẩm 402/403/404/759 (khuôn mẫu typeOrder).</summary>
    public static bool UpgradeSkillByItem(Player player, int slotNumber)
    {
        if (player is null || slotNumber < 1)
        {
            return false;
        }
        Player? bot = player.MyDisciple ?? DiscipleBotService.EnsureLive(player);
        if (bot is null || bot.SkillOpened < slotNumber || bot.Skills is null)
        {
            return false;
        }
        int index = slotNumber - 1;
        if (index >= bot.Skills.Count)
        {
            return false;
        }
        Skill skill = bot.Skills[index];
        if (skill.Point >= 7)
        {
            player.Service.SendThongBao($"Kỹ năng cấp {slotNumber} đã đạt cấp tối đa");
            return false;
        }
        int nextLevel = skill.Point + 1;
        Skill? next = ServerData.Current?.FindSkill(bot.ClassId, skill.Template.Id, nextLevel)
            ?? FindAnySkill(skill.Template.Id, nextLevel);
        if (next is null)
        {
            return false;
        }
        Skill clone = next.Clone();
        clone.LastTimeUseThisSkill = skill.LastTimeUseThisSkill;
        clone.CoolDown = skill.CoolDown;
        bot.Skills[index] = clone;
        if (ReferenceEquals(bot.Select, skill))
        {
            bot.Select = clone;
        }
        DiscipleBotService.Persist(player);
        return true;
    }

    /// <summary>Đổi đệ tử lấy đệ tử mới cùng hệ, giữ nguyên phẩm chất (khuôn mẫu Player.changeDisciple).</summary>
    public static void ChangeDisciple(Player player)
    {
        if (player is null)
        {
            return;
        }
        if (HasDiscipleEquipment(player))
        {
            player.Service.DialogMessage("Hãy tháo trang bị của đệ tử");
            return;
        }
        Player? bot = player.MyDisciple ?? DiscipleBotService.EnsureLive(player);
        byte oldBonus;
        if (bot is not null)
        {
            oldBonus = bot.PetBonus;
        }
        else
        {
            DiscipleRecord? record = LoadDisciple(player.Id);
            if (record is null)
            {
                return;
            }
            oldBonus = record.Bonus;
        }
        DeleteDisciple(player);
        CreateDisciple(player, 0, oldBonus);
    }

    /// <summary>Mở trứng Uub: xóa đệ tử Mabu cũ, tạo đệ tử Mabư mới và gửi PET_INFO loại 2.</summary>
    public static void OpenUubEgg(Player player)
    {
        if (player is null)
        {
            return;
        }
        if (player.MyDisciple is not null || LoadDisciple(player.Id) is not null)
        {
            DeleteDisciple(player);
        }
        CreateDisciple(player, 2, 3);
        player.Service.SendPetInfoType(2);
    }

    /// <summary>Đổi chiêu đệ tử ngẫu nhiên theo vật phẩm 2297..2299 (index 2..4).</summary>
    public static void ChangeSkillIndex(Player player, int index)
    {
        DiscipleRecord? disciple = LoadDisciple(player.Id);
        if (disciple is null)
        {
            player.Service.SendThongBao("Bạn chưa có đệ tử");
            return;
        }
        if (disciple.SkillOpened < index)
        {
            player.Service.SendThongBao("Đệ tử của bạn chưa mở khóa kĩ năng này");
            return;
        }
        if (player.MyDisciple is { IsDisciple: true } live)
        {
            DiscipleBotService.ChangeSkillIndex(live, index);
            DiscipleBotService.Persist(player);
            SendInfo(player);
            return;
        }
        int random = Utils.Utils.NextInt(100);
        int skillId = 0;
        if (disciple.Type == 2)
        {
            if (index == 2)
            {
                skillId = 1;
            }
            else if (index == 3)
            {
                skillId = random < 50 ? 6 : 8;
            }
        }
        else if (index == 2)
        {
            skillId = random < 50 ? 3 : random < 85 ? 5 : 1;
        }
        else if (index == 3)
        {
            skillId = random < 70 ? 9 : random < 85 ? 8 : 6;
        }
        else if (index == 4)
        {
            skillId = random < 40 ? 12 : random < 80 ? 19 : 13;
        }
        if (skillId > 0)
        {
            SetDiscipleSkill(player.Id, index - 1, skillId);
        }
    }

    /// <summary>Ghi kỹ năng mới vào vị trí chỉ định trong bảng nr_disciple.</summary>
    public static bool SetDiscipleSkill(int playerId, int index, int skillTemplateId)
    {
        try
        {
            DiscipleRecord? disciple = LoadDisciple(playerId);
            if (disciple is null || index < 0)
            {
                return false;
            }
            var entries = ParseSkillEntries(disciple.SkillJson);
            while (entries.Count <= index)
            {
                entries.Add((0, 1, 0L));
            }
            entries[index] = (skillTemplateId, 1, 0L);
            string json = JsonSerializer.Serialize(entries.Select(s => new
            {
                id = s.Id,
                level = s.Level,
                last_time_use = s.LastTime
            }));
            Database.Database.Execute(
                "UPDATE nr_disciple SET skill = @skill WHERE id = @id",
                Database.Database.Param("@skill", json),
                Database.Database.Param("@id", disciple.Id));
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.SetDiscipleSkill", ex);
            return false;
        }
    }

    public static List<(int Id, int Level, long LastTime)> ParseSkillEntries(string? json)
    {
        var result = new List<(int Id, int Level, long LastTime)>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return result;
            }
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }
                int id = ReadInt(element, "id");
                int level = ReadInt(element, "level");
                long lastTime = 0L;
                if (element.TryGetProperty("last_time_use", out var lastElement)
                    && lastElement.ValueKind == JsonValueKind.Number
                    && lastElement.TryGetInt64(out long parsed))
                {
                    lastTime = parsed;
                }
                result.Add((id, level, lastTime));
            }
        }
        catch (JsonException ex)
        {
            Log.Error("DiscipleService.ParseSkillEntries", ex);
        }
        return result;
    }

    /// <summary>Kiểm tra đệ tử có đang mặc trang bị hay không.</summary>
    public static bool HasDiscipleEquipment(Player player)
    {
        if (player.MyDisciple is { IsDisciple: true } live)
        {
            foreach (var item in live.ItemBody)
            {
                if (item is not null && !item.IsNull())
                {
                    return true;
                }
            }
            return false;
        }
        var disciple = LoadDisciple(player.Id);
        if (disciple is null)
        {
            return false;
        }
        foreach (var item in disciple.Items)
        {
            if (item is not null && !item.IsNull())
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Xóa đệ tử của nhân vật khỏi cơ sở dữ liệu và thông báo về máy khách.</summary>
    public static void DeleteDisciple(Player player, bool notifyClient = true)
    {
        try
        {
            if (player.MyDisciple is not null)
            {
                DiscipleBotService.Detach(player, false);
            }
            Database.Database.Execute(
                "DELETE FROM nr_disciple WHERE id IN (@negativeId, @positiveId)",
                Database.Database.Param("@negativeId", -player.Id),
                Database.Database.Param("@positiveId", player.Id));
            if (notifyClient)
            {
                player.Service.SendPetInfoType(0);
            }
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.DeleteDisciple", ex);
        }
    }

    /// <summary>Tạo đệ tử Mabư sau khi trứng nở (tương đương Player.createDisciple type 2).</summary>
    public static void CreateMabuDisciple(Player player) => CreateDisciple(player, 2, 3);

    /// <summary>Tạo đệ tử mới từ NPC (type 0 ngẫu nhiên hệ, type 1/2 theo hệ của sư phụ).</summary>
    public static void CreateDisciple(Player player, byte type)
    {
        int gender = type == 0 ? Utils.Utils.NextInt(0, 3) : player.Gender;
        CreateDiscipleInternal(player, type, gender);
    }

    /// <summary>Tạo đệ tử với hành tinh chỉ định (hỗ trợ trứng Mabư gender 3).</summary>
    public static void CreateDisciple(Player player, byte type, int gender)
    {
        if (type == 0)
        {
            gender = player.Gender;
        }
        else if (gender < 0)
        {
            gender = Utils.Utils.NextInt(0, 3);
        }
        CreateDiscipleInternal(player, type, gender);
    }

    private static void CreateDiscipleInternal(Player player, byte type, int gender)
    {
        try
        {
            if (player.MyDisciple is not null)
            {
                return;
            }
            int serverId = DragonBallServer.Current?.Config?.Server?.Id ?? 1;
            byte bonus = type != 2 ? (byte)10 : (byte)20;
            if (serverId == 2)
            {
                bonus = type == 2 ? (byte)Utils.Utils.NextInt(0, 21) : (byte)0;
            }
            int classId = gender == 3 ? player.ClassId : gender;
            var info = new PlayerInfo(classId)
            {
                Power = type switch
                {
                    2 => 15_000_000L,
                    1 => 1_500_000L,
                    _ => 2000L
                }
            };
            var powers = ServerData.Current?.Powers ?? new List<long>();
            info.ApplyCharLevelPercent(powers);
            info.SetMaxStamina();
            info.Stamina = info.MaxStamina;

            int skillOpened = 0;
            var skills = new List<(int TemplateId, int Level)>();
            var petSkills = GetPetSkills();
            if (petSkills.Count > 0 && info.Power >= petSkills[0].PowerRequire)
            {
                int templateId;
                if (type == 2)
                {
                    templateId = 1;
                }
                else
                {
                    int r = Utils.Utils.NextInt(100);
                    templateId = r < 40 ? 1 : r < 70 ? 3 : 5;
                }
                skills.Add((templateId, 1));
                skillOpened = 1;
            }

            info.SetInfo(new Item?[15], ServerData.Current?.ItemOptionTemplates.Count ?? 0);
            info.Recovery(PlayerInfo.All, 100);
            string infoJson = JsonSerializer.Serialize(info);
            string skillJson = JsonSerializer.Serialize(skills.Select(s => new
            {
                id = s.TemplateId,
                level = s.Level,
                last_time_use = 0L
            }));
            int id = -player.Id;
            byte planet = (byte)gender;
            DeleteDisciple(player, false);
            Database.Database.Execute(
                "INSERT INTO nr_disciple (id, name, item_body, skill, info, planet, status, skill_opened, type, bonus) " +
                "VALUES (@id, @name, @item_body, @skill, @info, @planet, @status, @skill_opened, @type, @bonus)",
                Database.Database.Param("@id", id),
                Database.Database.Param("@name", "Đệ tử"),
                Database.Database.Param("@item_body", "[]"),
                Database.Database.Param("@skill", skillJson),
                Database.Database.Param("@info", infoJson),
                Database.Database.Param("@planet", planet),
                Database.Database.Param("@status", 0),
                Database.Database.Param("@skill_opened", skillOpened),
                Database.Database.Param("@type", type),
                Database.Database.Param("@bonus", bonus));

            Player? bot = DiscipleBotService.EnsureLive(player);
            if (bot is not null)
            {
                bot.DiscipleStatus = 0;
                bot.UpdateSkin();
                bot.Info.SetInfo(bot.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
                DiscipleBotService.FollowMaster(player, bot);
                if (player.Zone is not null)
                {
                    DiscipleBotService.EnterWithOwner(player, player.Zone);
                }
                DiscipleBotService.Persist(player);
            }
            player.Service.SendPetInfoType(1);
            player.Service.SendChatById(id, "Sư phụ hãy nhận con làm đệ tử");
        }
        catch (Exception ex)
        {
            Log.Error("DiscipleService.CreateDisciple", ex);
        }
    }

    private static List<(int TemplateId, int Level)> ParseSkills(string? json)
    {
        var result = new List<(int TemplateId, int Level)>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return result;
            }
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }
                int templateId = ReadInt(element, "id");
                int level = ReadInt(element, "level");
                if (templateId > 0)
                {
                    result.Add((templateId, level));
                }
            }
        }
        catch (JsonException ex)
        {
            Log.Error("DiscipleService.ParseSkills", ex);
        }
        return result;
    }

    private static int ReadInt(JsonElement element, string name)
    {
        if (element.TryGetProperty(name, out var value))
        {
            int direct = ReadNumber(value);
            if (direct != int.MinValue)
            {
                return direct;
            }
        }
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                int found = ReadNumber(property.Value);
                if (found != int.MinValue)
                {
                    return found;
                }
                break;
            }
        }
        return 0;
    }

    private static int ReadNumber(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number;
        }
        if (value.ValueKind == JsonValueKind.String
            && int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            return parsed;
        }
        return int.MinValue;
    }

    /// <summary>Danh sách kỹ năng đệ tử chưa mở lấy từ bảng nr_skill_disciple.</summary>
    public static List<PetSkillInfo> GetPetSkills()
    {
        lock (Sync)
        {
            if (_petSkills is not null)
            {
                return _petSkills;
            }
            var list = new List<PetSkillInfo>();
            try
            {
                foreach (var row in Database.Database.Query(
                    "SELECT id, name, power_require, skills FROM nr_skill_disciple ORDER BY id"))
                {
                    var info = new PetSkillInfo
                    {
                        Id = UserData.ToInt(row.GetValueOrDefault("id")),
                        Name = UserData.ToStr(row.GetValueOrDefault("name")),
                        PowerRequire = UserData.ToLong(row.GetValueOrDefault("power_require"))
                    };
                    string? skillsJson = row.GetValueOrDefault("skills") as string;
                    if (!string.IsNullOrWhiteSpace(skillsJson))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(skillsJson);
                            if (doc.RootElement.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var element in doc.RootElement.EnumerateArray())
                                {
                                    if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int id))
                                    {
                                        info.Skills.Add(id);
                                    }
                                }
                            }
                        }
                        catch (JsonException)
                        {
                            // Bỏ qua danh sách kỹ năng lỗi
                        }
                    }
                    list.Add(info);
                }
            }
            catch (Exception ex)
            {
                Log.Error("DiscipleService.GetPetSkills", ex);
            }
            _petSkills = list;
            return _petSkills;
        }
    }

    private static Dictionary<int, List<string>> GetCaptions()
    {
        lock (Sync)
        {
            if (_captions is not null)
            {
                return _captions;
            }
            var captions = new Dictionary<int, List<string>>
            {
                [0] = new(),
                [1] = new(),
                [2] = new()
            };
            try
            {
                foreach (var row in Database.Database.Query(
                    "SELECT id, name, planet FROM nr_caption ORDER BY id"))
                {
                    byte planet = UserData.ToByte(row.GetValueOrDefault("planet"));
                    if (captions.TryGetValue(planet, out var list))
                    {
                        list.Add(UserData.ToStr(row.GetValueOrDefault("name")));
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("DiscipleService.GetCaptions", ex);
            }
            _captions = captions;
            return _captions;
        }
    }

    /// <summary>Chuỗi cấp độ hiển thị của đệ tử, ví dụ "Siêu Xayda+1.50%".</summary>
    private static string GetStrLevel(byte planet, PlayerInfo info)
    {
        int classId = planet == 3 ? 0 : planet;
        var captions = GetCaptions();
        if (!captions.TryGetValue(classId, out var list))
        {
            return string.Empty;
        }
        if (info.Level < 0 || info.Level >= list.Count)
        {
            return string.Empty;
        }
        return $"{list[info.Level]}+{info.LevelPercent / 100L}.{info.LevelPercent % 100L}%";
    }
}
