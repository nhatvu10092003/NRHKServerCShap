// ============================================================================
// Tệp: OsinCheckInService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý sự kiện điểm danh của NPC Ôsin: ghi nhận lượt điểm danh
//            trong ngày, thông báo mốc toàn máy chủ và trao thưởng theo mốc.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;
using Db = NgocRongHoanKy.Database.Database;

namespace NgocRongHoanKy.Game.Extras;

public static class OsinCheckInService
{
    public static readonly int[] Milestones = { 2000, 1000, 500, 400, 300, 200 };

    private static readonly object Sync = new();

    public static int GetTotalTodayCheckIns()
    {
        try
        {
            var row = Db.QueryFirst(
                "SELECT COUNT(*) AS total FROM nr_event_checkin WHERE DATE(checkin_date) = CURDATE()");
            if (row is null || !row.TryGetValue("total", out object? value) || value is null)
            {
                return 0;
            }
            return Convert.ToInt32(value);
        }
        catch (Exception ex)
        {
            Log.Error("OsinCheckInService.GetTotalTodayCheckIns", ex);
            return 0;
        }
    }

    public static void CheckIn(Player player)
    {
        if (player is null)
        {
            return;
        }
        try
        {
            lock (Sync)
            {
                if (player.Session?.User is not null && player.Session.User.Activated == 0)
                {
                    player.Service.SendThongBao("Bạn cần kích hoạt thành viên để tham gia tính năng này");
                    return;
                }

                var existing = Db.QueryFirst(
                    "SELECT * FROM nr_event_checkin WHERE player_id = @playerId AND DATE(checkin_date) = CURDATE() LIMIT 1",
                    Db.Param("@playerId", player.Id.ToString()));
                if (existing is not null)
                {
                    int rewarded = ToInt(existing.GetValueOrDefault("rewarded"));
                    player.Service.SendThongBao(rewarded == 1
                        ? "Bạn đã điểm danh và nhận quà hôm nay rồi."
                        : "Bạn đã điểm danh hôm nay. Chờ đạt mốc để nhận quà.");
                    return;
                }

                int totalBefore = GetTotalTodayCheckIns();
                if (totalBefore >= Milestones[0])
                {
                    player.Service.SendThongBao("Hoạt động đã kết thúc");
                    return;
                }

                Db.Execute(
                    "INSERT INTO nr_event_checkin (player_id, checkin_date, rewarded, is_rewarded) VALUES (@playerId, NOW(), 0, 0)",
                    Db.Param("@playerId", player.Id.ToString()));
                player.Service.SendThongBao("Điểm danh thành công!");

                int totalAfter = totalBefore + 1;
                ProcessGlobalMilestoneRewards(totalBefore, totalAfter);
            }
        }
        catch (Exception ex)
        {
            Log.Error("OsinCheckInService.CheckIn", ex);
        }
    }

    public static int HighestMilestone(int total)
    {
        foreach (int milestone in Milestones)
        {
            if (total >= milestone)
            {
                return milestone;
            }
        }
        return 0;
    }

    private static void ProcessGlobalMilestoneRewards(int previousTotal, int currentTotal)
    {
        int currentHighest = HighestMilestone(currentTotal);
        if (currentHighest == 0)
        {
            return;
        }

        int previousHighest = HighestMilestone(previousTotal);
        if (currentHighest > previousHighest)
        {
            SessionManager.AddBigMessageAll(
                $"Chúc mừng! Mốc điểm danh {currentHighest} người đã đạt! Hãy tham gia điểm danh ngay");
        }

        List<Dictionary<string, object?>> candidates = Db.Query(
            "SELECT * FROM nr_event_checkin WHERE DATE(checkin_date) = CURDATE() AND is_rewarded < @count",
            Db.Param("@count", currentHighest));
        foreach (Dictionary<string, object?> checkInData in candidates)
        {
            GiveMilestoneReward(checkInData, currentHighest, currentTotal);
        }
    }

    private static void GiveMilestoneReward(Dictionary<string, object?> checkInData, int milestone, int currentTotal)
    {
        int rowId = ToInt(checkInData.GetValueOrDefault("id"));
        int rewardedFlag = ToInt(checkInData.GetValueOrDefault("rewarded"));
        int isRewarded = ToInt(checkInData.GetValueOrDefault("is_rewarded"));
        if (rewardedFlag == 1 && isRewarded >= milestone)
        {
            return;
        }
        if (!int.TryParse(checkInData.GetValueOrDefault("player_id")?.ToString(), out int playerId))
        {
            return;
        }
        Player? player = SessionManager.FindChar(playerId);
        if (player is null)
        {
            return;
        }

        GiveServerBuff(player, milestone, currentTotal);

        Item? reward = GetSpecialRewardForMilestone(milestone);
        if (reward is null)
        {
            return;
        }
        if (!player.AddItem(reward))
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống để nhận một phần quà điểm danh.");
            return;
        }

        Db.Execute(
            "UPDATE nr_event_checkin SET rewarded = 1, is_rewarded = @milestone WHERE id = @id",
            Db.Param("@milestone", milestone),
            Db.Param("@id", rowId));
        player.Service.SendThongBao(
            $"Bạn nhận được quà điểm danh mốc {milestone}: {reward.Template.Name} x{reward.Quantity}");
        player.SaveData();
    }

    private static void GiveServerBuff(Player player, int milestone, int currentTotal)
    {
        if (currentTotal < Milestones[2])
        {
            return;
        }
        if (player.GetItemTime(ItemTimeNames.PHIEU_X2_TNSM) is not null)
        {
            return;
        }
        var template = ServerData.Current?.GetItemTemplate(ItemNames.PHIEU_X2_TNSM);
        int iconId = template?.IconId ?? 0;
        int seconds = (int)Math.Max(1, (DateTime.Today.AddDays(1) - DateTime.Now).TotalSeconds);
        player.SetItemTime(ItemTimeNames.PHIEU_X2_TNSM, iconId, seconds);
        player.Service.SendThongBao(
            $"Bạn nhận được x2 TNSM trong ngày do server đã đạt mốc {milestone} người điểm danh!");
    }

    private static Item? GetSpecialRewardForMilestone(int milestone)
    {
        Item? reward = null;
        switch (milestone)
        {
            case 200:
            case 300:
                reward = new Item((short)ItemNames.VANG_190) { Quantity = 500_000_000 };
                break;
            case 400:
            {
                int[] satellites = { 342, 343, 344, 345 };
                reward = new Item((short)satellites[Utils.Utils.NextInt(satellites.Length)]) { Quantity = 3 };
                break;
            }
            case 500:
                reward = new Item((short)ItemNames.VANG_190) { Quantity = 1_000_000_000 };
                break;
            case 1000:
                reward = new Item((short)Utils.Utils.NextInt(1021, 1023)) { Quantity = 1 };
                break;
            case 2000:
                reward = new Item((short)ItemNames.THOI_VANG) { Quantity = 5 };
                break;
        }
        reward?.SetDefaultOptions();
        return reward;
    }

    private static int ToInt(object? value)
    {
        if (value is null)
        {
            return 0;
        }
        try
        {
            return Convert.ToInt32(value);
        }
        catch
        {
            return 0;
        }
    }
}
