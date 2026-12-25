// ============================================================================
// Tệp: SpecialSkillService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý nội tại (kỹ năng bị động đặc biệt): hiển thị nội tại hiện có,
//            danh sách nội tại theo hành tinh, mở nội tại bằng vàng hoặc mở VIP
//            bằng ngọc và lưu trạng thái nội tại của nhân vật.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Trạng thái nội tại của nhân vật, lưu dạng JSON.</summary>
public sealed class SpecialSkillState
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("param")]
    public int Param { get; set; }
}

public static class SpecialSkillService
{
    public const int MenuOpenSpecialSkill = 1111;
    public const int MenuShowOpenGold = 1112;
    public const int MenuShowOpenVip = 1113;
    public const int MenuConfirmOpenGold = 1114;
    public const int MenuConfirmOpenVip = 1115;

    public const long PowerRequire = 10000000000L;
    public const long BaseGoldPrice = 10000000L;
    public const int VipGemPrice = 100;
    public const int MaxOpenings = 8;
    public const short EmptyIcon = 5223;

    private const string EmptyInfo = "Chưa có Nội Tại\nBấm vào để xem chi tiết";
    private const string MenuName = "Nội tại";
    private const string ConfirmText = "Nội tại là một kỹ năng bị động hỗ trợ đặc biệt\nBạn có muốn mở hoặc thay đổi nội tại không?";

    /// <summary>Danh sách mẫu nội tại đang có trong bộ dữ liệu máy chủ.</summary>
    public static List<SpecialSkillTemplate> GetTemplates()
    {
        return ServerData.Current?.SpecialSkills ?? new List<SpecialSkillTemplate>();
    }

    public static SpecialSkillTemplate? FindTemplate(int id)
    {
        foreach (var template in GetTemplates())
        {
            if (template.Id == id)
            {
                return template;
            }
        }
        return null;
    }

    /// <summary>Lọc nội tại theo hành tinh (hành tinh 3 dùng chung cho mọi hành tinh).</summary>
    public static List<SpecialSkillTemplate> GetListSpecialSkill(int planet)
    {
        var result = new List<SpecialSkillTemplate>();
        foreach (var template in GetTemplates())
        {
            if (template.Planet == planet || template.Planet == 3)
            {
                result.Add(template);
            }
        }
        return result;
    }

    /// <summary>Mô tả mẫu nội tại với khoảng giá trị ngẫu nhiên.</summary>
    public static string GetTemplateInfo(SpecialSkillTemplate template)
    {
        return template.Info.Replace("#", $"{template.Min}% đến {template.Max}%");
    }

    /// <summary>Mô tả nội tại hiện tại theo giá trị param thực tế.</summary>
    public static string GetInfo(SpecialSkillState state, SpecialSkillTemplate template)
    {
        return template.Info.Replace("#", $"{state.Param}%");
    }

    /// <summary>Mô tả nội tại hiện tại kèm khoảng giá trị của mẫu.</summary>
    public static string GetInfo2(SpecialSkillState state, SpecialSkillTemplate template)
    {
        return GetInfo(state, template) + $" [{template.Min} đến {template.Max}]";
    }

    /// <summary>Đọc trạng thái nội tại đã lưu của nhân vật.</summary>
    public static SpecialSkillState? LoadState(Player player)
    {
        if (string.IsNullOrWhiteSpace(player.SpecialSkill))
        {
            return null;
        }
        try
        {
            var state = JsonSerializer.Deserialize<SpecialSkillState>(player.SpecialSkill);
            if (state is null || state.Id <= 0)
            {
                return null;
            }
            return state;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void SaveState(Player player, SpecialSkillState state)
    {
        player.SpecialSkill = JsonSerializer.Serialize(state);
    }

    /// <summary>Gán nội tại đã chọn cho nhân vật và gửi lại thông tin nội tại hiện có.</summary>
    public static void SetSelected(Player player, SpecialSkillTemplate template)
    {
        if (player is null || template is null)
        {
            return;
        }
        SaveState(player, new SpecialSkillState { Id = template.Id, Param = template.Max });
        Send(player, 0);
    }

    /// <summary>Xử lý gói tin yêu cầu bảng nội tại (SPEACIAL_SKILL).</summary>
    public static void Handle(Player? player, Message? message)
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
            byte index = reader.ReadByte();
            if (index == 0)
            {
                OpenMenu(p);
            }
        }
        catch (Exception ex)
        {
            Log.Error("SpecialSkillService.Handle", ex);
        }
    }

    /// <summary>Mở hộp thoại xác nhận quản lý nội tại cho nhân vật.</summary>
    public static void OpenMenu(Player player)
    {
        string[] menus = { "Xem\ntất cả\nNội Tại", "Mở\nNội Tại", "Mở VIP", "Từ chối" };
        player.Service.SendOpenUIConfirm((short)NpcNames.CON_MEO, ConfirmText, player.GetPetAvatar(), menus);
    }

    /// <summary>Xử lý lựa chọn menu xác nhận liên quan tới nội tại.</summary>
    public static bool HandleMenuChoice(Player? player, int menuId)
    {
        var p = player;
        if (p is null)
        {
            return false;
        }
        switch (menuId)
        {
            case MenuOpenSpecialSkill:
                Send(p, 1);
                return true;

            case MenuShowOpenGold:
            {
                long price = GetGoldPrice(p);
                string text = "Bạn có muốn mở Nội Tại\nvới giá " + Utils.Utils.FormatNumber(price) + " vàng";
                string[] menus = { "Mở\nNội Tại", "Từ chối" };
                p.Service.SendOpenUIConfirm((short)NpcNames.CON_MEO, text, p.GetPetAvatar(), menus);
                return true;
            }

            case MenuShowOpenVip:
            {
                string text = "Bạn có muốn mở Nội Tại\nvới giá 100 ngọc và\ntái lập giá vàng quay lại ban đầu không?";
                string[] menus = { "Mở VIP", "Từ chối" };
                p.Service.SendOpenUIConfirm((short)NpcNames.CON_MEO, text, p.GetPetAvatar(), menus);
                return true;
            }

            case MenuConfirmOpenGold:
                ConfirmOpenGold(p);
                return true;

            case MenuConfirmOpenVip:
                ConfirmOpenVip(p);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Giá mở nội tại bằng vàng tăng gấp đôi theo số lần đã mở.</summary>
    public static long GetGoldPrice(Player player)
    {
        int openings = player.CountNumberOfSpecialSkillChanges;
        if (openings > MaxOpenings)
        {
            openings = MaxOpenings;
        }
        if (openings < 0)
        {
            openings = 0;
        }
        return (long)(BaseGoldPrice * Math.Pow(2, openings));
    }

    private static void ConfirmOpenGold(Player player)
    {
        if (player.Info.Power < PowerRequire)
        {
            player.Service.SendThongBao($"Cần {Utils.Utils.FormatNumber(PowerRequire)} sức mạnh để mở");
            return;
        }
        long price = GetGoldPrice(player);
        if (price > player.Gold)
        {
            player.Service.SendThongBao($"Bạn không đủ vàng, còn thiếu {Utils.Utils.FormatNumber(price - player.Gold)} vàng nữa");
            return;
        }
        player.SubGold(price);
        player.CountNumberOfSpecialSkillChanges++;
        RollNewSpecialSkill(player);
        player.SaveData();
    }

    private static void ConfirmOpenVip(Player player)
    {
        if (player.Info.Power < PowerRequire)
        {
            player.Service.SendThongBao($"Cần {Utils.Utils.FormatNumber(PowerRequire)} sức mạnh để mở");
            return;
        }
        int price = VipGemPrice;
        long totalGem = player.GetTotalGem();
        if (price > totalGem)
        {
            player.Service.SendThongBao($"Bạn không đủ ngọc, còn thiếu {Utils.Utils.FormatNumber(price - totalGem)} ngọc nữa");
            return;
        }
        player.SubDiamond(price);
        player.CountNumberOfSpecialSkillChanges = 0;
        RollNewSpecialSkill(player);
        player.SaveData();
    }

    private static void RollNewSpecialSkill(Player player)
    {
        var list = GetListSpecialSkill(player.Gender);
        if (list.Count == 0)
        {
            return;
        }
        int rd = Utils.Utils.NextInt(list.Count);
        var template = list[rd];
        int param = Utils.Utils.NextInt(template.Min, template.Max + 1);
        var state = new SpecialSkillState
        {
            Id = template.Id,
            Param = param
        };
        SaveState(player, state);
        Send(player, 0);
        player.Service.SendThongBao($"Bạn nhận được Nội tại: {GetInfo(state, template)}");
    }

    /// <summary>Gửi thông tin nội tại hiện tại (0) hoặc danh sách nội tại (1).</summary>
    public static void Send(Player? player, byte type)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        var service = p.Service;
        if (type == 0)
        {
            var state = LoadState(p);
            var template = state is null ? null : FindTemplate(state.Id);
            if (state is not null && template is not null)
            {
                service.SendSpecialSkillInfo(template.Icon, GetInfo2(state, template));
            }
            else
            {
                service.SendSpecialSkillInfo(EmptyIcon, EmptyInfo);
            }
            return;
        }
        if (type == 1)
        {
            var list = GetListSpecialSkill(p.Gender);
            var views = new List<(short Icon, string Info)>(list.Count);
            foreach (var template in list)
            {
                views.Add((template.Icon, GetTemplateInfo(template)));
            }
            service.SendSpecialSkillList(MenuName, views);
        }
    }
}
