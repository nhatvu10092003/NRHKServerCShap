// ============================================================================
// Tệp: BlackDragonBallService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ Ngọc Rồng Sao Đen tại NPC Rồng Omega: xem hướng dẫn,
//            hiển thị danh sách phần thưởng bang hội và trao thưởng theo sao.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Nghiệp vụ phần thưởng Ngọc Rồng Sao Đen.</summary>
public static class BlackDragonBallService
{
    private const string GuideText =
        "Mỗi ngày từ 20h đến 21h các hành tinh có ngọc Rồng Sao Đen sẽ xảy ra 1 cuộc đại chiến\b" +
        "Người nào tìm thấy và giữ được Ngọc Rồng Sao Đen sẽ mang phần thưởng về cho bang của mình trong vòng 1 ngày\n" +
        "Lưu ý mỗi bang có thể chiếm hữu nhiều viên khác nhau nhưng nếu cùng loại cũng chỉ nhận được 1 lần phần thưởng đó.\b" +
        "Có 2 cách để thắng:\b1) Giữ ngọc sao đen trên người hơn 5 phút liên tục\b" +
        "2) Sau 30 phút tham gia tàu sẽ đón về và đang giữ ngọc sao đen trên người\n" +
        "Các phần thưởng như sau\b1 sao đen: +20% HP, KI và Sức đánh\b" +
        "2 sao đen: Mỗi giờ nhận ngẫu nhiên 1 CN/BH/BK/GX/AD hoặc CN2/BH2/BK2\b" +
        "3 sao đen: Mỗi giờ nhận 2 thỏi vàng\b4 sao đen: +10% TNSM sư phụ và đệ tử cho cả ngày\b" +
        "Các phần thưởng mỗi giờ đến gặp ta để nhận nhé";

    private const string RewardMenuText = "Ngươi đang có phần thưởng ngọc sao đen, có muốn nhận không?";
    private const string BagFullText = "Hành trang đã đầy, không thể chứa thêm";

    private static readonly int[] Reward2StarItems =
    {
        ItemNames.CUONG_NO, ItemNames.BO_HUYET, ItemNames.BO_KHI, ItemNames.GIAP_XEN_BO_HUNG,
        ItemNames.AN_DANH, ItemNames.CUONG_NO_2, ItemNames.BO_HUYET_2, ItemNames.BO_KHI_2
    };

    private sealed class RewardEntry
    {
        public int Star { get; init; }
        public long TimeEnd { get; init; }
        public long Delay { get; init; }
        public long ReceiveTime { get; init; }
        public bool CanBeReceivedDirectly { get; init; }
    }

    private static List<RewardEntry> ParseRewards(string? json)
    {
        var result = new List<RewardEntry>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }
        JsonArray? array;
        try
        {
            array = JsonNode.Parse(json) as JsonArray;
        }
        catch (JsonException)
        {
            return result;
        }
        if (array is null)
        {
            return result;
        }
        foreach (JsonNode? node in array)
        {
            if (node is not JsonObject obj)
            {
                continue;
            }
            result.Add(new RewardEntry
            {
                Star = ReadInt(obj["star"]),
                TimeEnd = ReadLong(obj["time_end"]),
                Delay = ReadLong(obj["delay"]),
                ReceiveTime = ReadLong(obj["receive_time"]),
                CanBeReceivedDirectly = ReadBool(obj["can_be_received_directly"])
            });
        }
        return result;
    }

    private static int ReadInt(JsonNode? node)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<int>(out int intValue))
            {
                return intValue;
            }
            if (value.TryGetValue<long>(out long longValue))
            {
                return (int)longValue;
            }
        }
        return 0;
    }

    private static long ReadLong(JsonNode? node)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<long>(out long longValue))
            {
                return longValue;
            }
            if (value.TryGetValue<int>(out int intValue))
            {
                return intValue;
            }
        }
        return 0;
    }

    private static bool ReadBool(JsonNode? node)
    {
        if (node is JsonValue value && value.TryGetValue<bool>(out bool boolValue))
        {
            return boolValue;
        }
        return false;
    }

    private static ClanMemberInfo? GetMember(Player player)
    {
        if (player is null)
        {
            return null;
        }
        ClanInfo? clan = player.ClanRef;
        if (clan is null && player.ClanId >= 0)
        {
            clan = ClanService.FindClanById(player.ClanId);
        }
        return clan?.GetMember(player.Id);
    }

    /// <summary>Đếm số phần thưởng chưa được nhận trực tiếp của thành viên bang.</summary>
    public static int GetNumberOfRewardsCanReceive(ClanMemberInfo? member)
    {
        if (member is null)
        {
            return 0;
        }
        int count = 0;
        long now = JavaTime.CurrentTimeMillis();
        foreach (RewardEntry reward in ParseRewards(member.ClanReward))
        {
            if (!reward.CanBeReceivedDirectly && now < reward.TimeEnd)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>Gửi hướng dẫn Ngọc Rồng Sao Đen tại NPC Rồng Omega.</summary>
    public static void HandleGuide(Player player, short npcTemplateId, short avatar)
    {
        if (player is null)
        {
            return;
        }
        player.Service.SendOpenUISay(npcTemplateId, GuideText, avatar);
    }

    /// <summary>Hiển thị danh sách phần thưởng Ngọc Rồng Sao Đen có thể nhận.</summary>
    public static void HandleRewardMenu(Player player, short npcTemplateId, short avatar)
    {
        if (player is null)
        {
            return;
        }
        ClanMemberInfo? member = GetMember(player);
        if (member is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        player.Menus.Clear();
        foreach (RewardEntry reward in ParseRewards(member.ClanReward))
        {
            if (now >= reward.TimeEnd || reward.CanBeReceivedDirectly)
            {
                continue;
            }
            long elapsed = now - reward.ReceiveTime;
            if (elapsed < reward.Delay)
            {
                int secondsRemain = (int)Math.Max(0, (reward.Delay - elapsed) / 1000);
                player.Menus.Add(new MenuEntry(CommandMenu.CANCEL,
                    $"{reward.Star} sao\n{Utils.Utils.TimeAgo(secondsRemain)}"));
            }
            else
            {
                int cmd = reward.Star switch
                {
                    2 => CommandMenu.BLACK_DRAGONBALL_REWARD_5_STAR,
                    3 => CommandMenu.BLACK_DRAGONBALL_REWARD_6_STAR,
                    _ => -1
                };
                if (cmd != -1)
                {
                    player.Menus.Add(new MenuEntry(cmd, $"Nhận\nthưởng\n{reward.Star} sao"));
                }
            }
        }
        player.Service.SendOpenUIConfirm(npcTemplateId, RewardMenuText, avatar,
            player.Menus.Select(m => m.Title).ToArray());
    }

    private static Item? BuildRewardItem(int star)
    {
        switch (star)
        {
            case 2:
            {
                int itemId = Reward2StarItems[Utils.Utils.NextInt(Reward2StarItems.Length)];
                var item = new Item((short)itemId) { Quantity = 1 };
                item.SetDefaultOptions();
                return item;
            }
            case 3:
            case 7:
            {
                var item = new Item((short)ItemNames.THOI_VANG) { Quantity = 2 };
                item.SetDefaultOptions();
                return item;
            }
            default:
                return null;
        }
    }

    private static void ReceiveReward(Player player, int star)
    {
        ClanMemberInfo? member = GetMember(player);
        if (member is null)
        {
            return;
        }
        JsonArray? array;
        try
        {
            array = JsonNode.Parse(member.ClanReward) as JsonArray;
        }
        catch (JsonException)
        {
            return;
        }
        if (array is null)
        {
            return;
        }
        JsonObject? target = null;
        long receiveTime = 0;
        long delay = 0;
        foreach (JsonNode? node in array)
        {
            if (node is not JsonObject obj)
            {
                continue;
            }
            if (ReadInt(obj["star"]) == star)
            {
                target = obj;
                receiveTime = ReadLong(obj["receive_time"]);
                delay = ReadLong(obj["delay"]);
                break;
            }
        }
        if (target is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        if (now - receiveTime < delay)
        {
            return;
        }
        Item? item = BuildRewardItem(star);
        if (item is null)
        {
            return;
        }
        if (!player.AddItem(item))
        {
            player.Service.SendThongBao(BagFullText);
            return;
        }
        target["receive_time"] = now;
        member.ClanReward = array.ToJsonString();
        ClanService.PersistMember(member);
        player.Service.SendThongBao($"Bạn nhận được {item.Quantity} {item.Template.Name}");
    }

    /// <summary>Xử lý các khóa menu nhận thưởng Ngọc Rồng Sao Đen.</summary>
    public static bool HandleMenu(Player player, int key)
    {
        if (player is null)
        {
            return false;
        }
        switch (key)
        {
            case CommandMenu.BLACK_DRAGONBALL_REWARD_5_STAR:
                ReceiveReward(player, 2);
                return true;
            case CommandMenu.BLACK_DRAGONBALL_REWARD_6_STAR:
                ReceiveReward(player, 3);
                return true;
            case CommandMenu.BLACK_DRAGONBALL_REWARD_7_STAR:
                ReceiveReward(player, 7);
                return true;
            default:
                return false;
        }
    }
}
