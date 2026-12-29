// ============================================================================
// Tệp: TopRewardService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Trao thưởng bảng xếp hạng: hộp quà chờ nhận, Top Whis, Siêu Hạng, DHVT
// ============================================================================

using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;
using Db = NgocRongHoanKy.Database.Database;

namespace NgocRongHoanKy.Game.Rankings;

/// <summary>
/// Phần thưởng xếp hạng chờ người chơi nhận (bảng nr_rewardtop).
/// </summary>
public sealed class TopReward
{
    public int Id { get; set; }
    public string NamePlayer { get; set; } = string.Empty;
    public List<Item> Items { get; set; } = new();
    public bool IsReward { get; set; }
    public string InfoTop { get; set; } = string.Empty;
}

/// <summary>
/// Dịch vụ trao thưởng cho các bảng xếp hạng.
/// </summary>
public static class TopRewardService
{
    private const int WhisMaxRewardRank = 16;
    private const string WhisFullBagMessage = "Bạn không đủ ô trống để nhận quà từ top Whis, hãy làm trống hành trang và thoát game vào lại";
    private const string WhisRewardMessage = "Bạn vừa nhận được phần thưởng từ top Whis, hãy kiểm tra hành trang";

    private static readonly object Sync = new();
    private static readonly List<TopReward> Rewards = new();
    private static readonly ConcurrentDictionary<int, byte> DhvtRewarded = new();
    private static List<TopInfo>? _whisRewardSnapshot;

    /// <summary>
    /// Tải danh sách phần thưởng top đang chờ từ bảng nr_rewardtop.
    /// </summary>
    public static void LoadRewards()
    {
        try
        {
            List<Dictionary<string, object?>> rows = Db.Query("SELECT * FROM nr_rewardtop ORDER BY id DESC");
            List<TopReward> parsed = new(rows.Count);
            foreach (Dictionary<string, object?> row in rows)
            {
                parsed.Add(new TopReward
                {
                    Id = TopRow.Int(row, "id"),
                    NamePlayer = TopRow.Str(row, "player_name"),
                    Items = ItemsFromJson(TopRow.Str(row, "item")),
                    IsReward = TopRow.Int(row, "isReward") != 0,
                    InfoTop = TopRow.Str(row, "infoTop")
                });
            }

            lock (Sync)
            {
                Rewards.Clear();
                Rewards.AddRange(parsed);
            }
        }
        catch (Exception ex)
        {
            Log.Error("TopRewardService.LoadRewards", ex);
        }
    }

    /// <summary>
    /// Kiểm tra và trao toàn bộ phần thưởng top đang chờ cho người chơi.
    /// </summary>
    public static void CheckAndReward(Player player)
    {
        if (player is null)
        {
            return;
        }

        try
        {
            List<TopReward> unclaimed;
            lock (Sync)
            {
                if (Rewards.Count == 0)
                {
                    LoadRewards();
                }

                unclaimed = Rewards
                    .Where(r => string.Equals(r.NamePlayer, player.Name, StringComparison.Ordinal) && !r.IsReward)
                    .ToList();
            }

            if (unclaimed.Count == 0)
            {
                return;
            }

            List<Item> allItems = new();
            List<string> topInfos = new();
            List<int> rewardIds = new();
            foreach (TopReward reward in unclaimed)
            {
                if (reward.Items.Count == 0)
                {
                    continue;
                }

                allItems.AddRange(reward.Items);
                topInfos.Add(reward.InfoTop);
                rewardIds.Add(reward.Id);
            }

            if (rewardIds.Count == 0)
            {
                return;
            }

            int slotsNeeded = allItems.Count;
            if (player.GetCountEmptyBag() < slotsNeeded)
            {
                player.Service.DialogMessage(
                    $"Hành trang không đủ {slotsNeeded} ô trống! để nhận thưởng Top ({string.Join(", ", topInfos)}), hãy kiểm tra và thoát game vào lại");
                return;
            }

            StringBuilder sb = new();
            sb.Append($"Bạn đã nhận được phần thưởng từ {unclaimed.Count} top:\n");
            for (int i = 0; i < unclaimed.Count; i++)
            {
                TopReward reward = unclaimed[i];
                sb.Append(reward.InfoTop).Append(" : ");
                sb.Append(string.Join(", ", reward.Items.Select(it => $"x{it.Quantity} {it.Template.Name}")));
                if (i < unclaimed.Count - 1)
                {
                    sb.Append('\n');
                }
            }

            foreach (Item item in allItems)
            {
                if (item.Id == 2305)
                {
                    int qty = item.Quantity / 3;
                    for (int id = 2275; id <= 2277; id++)
                    {
                        Item sub = new((short)id) { Quantity = qty };
                        player.AddItem(sub);
                    }
                }
                else
                {
                    player.AddItem(item);
                }
            }

            foreach (int rewardId in rewardIds)
            {
                SetReward(rewardId);
            }

            foreach (TopReward reward in unclaimed)
            {
                reward.IsReward = true;
            }

            lock (Sync)
            {
                foreach (TopReward reward in Rewards)
                {
                    if (rewardIds.Contains(reward.Id))
                    {
                        reward.IsReward = true;
                    }
                }
            }

            player.SaveData();
            player.Service.DialogMessage(sb.ToString());
        }
        catch (Exception ex)
        {
            Log.Error("TopRewardService.CheckAndReward", ex);
        }
    }

    /// <summary>
    /// Đánh dấu một phần thưởng top đã được nhận trong cơ sở dữ liệu và bộ nhớ.
    /// </summary>
    public static void SetReward(int id)
    {
        try
        {
            Db.Execute("UPDATE nr_rewardtop SET isReward = 1 WHERE id = @id", Db.Param("@id", id));
            lock (Sync)
            {
                TopReward? reward = Rewards.FirstOrDefault(r => r.Id == id);
                if (reward is not null)
                {
                    reward.IsReward = true;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error($"TopRewardService.SetReward({id})", ex);
        }
    }

    /// <summary>
    /// Chuyển đổi chuỗi JSON phần thưởng thành danh sách vật phẩm.
    /// </summary>
    public static List<Item> ItemsFromJson(string? json)
    {
        List<Item> items = new();
        if (string.IsNullOrWhiteSpace(json))
        {
            return items;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return items;
            }

            foreach (JsonElement element in doc.RootElement.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                int id = ReadInt(element, "idItem", 0);
                if (id <= 0)
                {
                    id = ReadInt(element, "id", 0);
                }

                if (id <= 0)
                {
                    continue;
                }

                Item item = new((short)id)
                {
                    Quantity = ReadInt(element, "quantity", 1)
                };
                item.ItemOptions.Clear();
                if (element.TryGetProperty("options", out JsonElement options) && options.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement option in options.EnumerateArray())
                    {
                        if (option.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        int optionId = ReadInt(option, "id", 0);
                        int param = ReadInt(option, "param", 0);
                        item.ItemOptions.Add(new ItemOption(optionId, param));
                    }
                }

                if (item.ItemOptions.Count == 0)
                {
                    item.SetDefaultOptions();
                }

                items.Add(item);
            }
        }
        catch (Exception ex)
        {
            Log.Error("TopRewardService.ItemsFromJson", ex);
        }

        return items;
    }

    /// <summary>
    /// Chuyển danh sách vật phẩm thành chuỗi JSON lưu vào cột item của nr_rewardtop.
    /// </summary>
    public static string ItemsToJson(IEnumerable<Item> items)
    {
        List<object> data = new();
        foreach (Item item in items)
        {
            List<object> options = new();
            foreach (ItemOption option in item.ItemOptions)
            {
                options.Add(new { id = option.Id, param = option.Param });
            }

            data.Add(new
            {
                idItem = (int)item.Id,
                quantity = item.Quantity,
                options
            });
        }

        return JsonSerializer.Serialize(data);
    }

    private static int ReadInt(JsonElement element, string name, int defaultValue)
    {
        if (!element.TryGetProperty(name, out JsonElement prop))
        {
            return defaultValue;
        }

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out int value))
        {
            return value;
        }

        if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out int parsed))
        {
            return parsed;
        }

        return defaultValue;
    }

    /// <summary>
    /// Trao thưởng Top Whis: người chơi online nhận ngay, offline lưu vào nr_whis_reward.
    /// </summary>
    public static void RewardWhis()
    {
        try
        {
            TopService.Update(TopType.Whis);
            TopEntry? topWhis = TopService.GetEntry(TopType.Whis);
            if (topWhis is null)
            {
                return;
            }

            List<TopInfo> newTop = topWhis.GetSnapshot();
            lock (Sync)
            {
                _whisRewardSnapshot = newTop.Select(x => x.Clone()).ToList();
            }

            TopService.Update(TopType.WhisReward);

            List<TopInfo> claimed = new();
            foreach (TopInfo info in newTop)
            {
                if (info.Rank < 1 || info.Rank > WhisMaxRewardRank)
                {
                    continue;
                }

                List<Item> items = WhisRewardItems(info.Rank);
                if (items.Count == 0)
                {
                    continue;
                }

                Player? online = SessionManager.FindChar(info.PlayerId);
                if (online is null)
                {
                    UpsertWhisReward(info.PlayerId, info.Rank);
                    continue;
                }

                if (online.GetCountEmptyBag() < items.Count)
                {
                    online.Service.DialogMessage(WhisFullBagMessage);
                    UpsertWhisReward(info.PlayerId, info.Rank);
                    continue;
                }

                foreach (Item item in items)
                {
                    online.AddItem(item);
                }

                claimed.Add(info);
                online.SaveData();
                online.Service.DialogMessage(WhisRewardMessage);
            }

            foreach (TopInfo info in claimed)
            {
                newTop.Remove(info);
                DeleteWhisReward(info.PlayerId);
            }

            Db.Execute("DELETE FROM nr_whis_reward");
            Db.Execute("DELETE FROM nr_whis");
            foreach (TopInfo info in newTop)
            {
                if (info.Rank >= 1 && info.Rank <= WhisMaxRewardRank)
                {
                    UpsertWhisReward(info.PlayerId, info.Rank);
                }
            }

            TopService.Update(TopType.Whis);
        }
        catch (Exception ex)
        {
            Log.Error("TopRewardService.RewardWhis", ex);
        }
    }

    /// <summary>
    /// Người chơi vào game kiểm tra phần thưởng Top Whis còn chờ trong nr_whis_reward.
    /// </summary>
    public static void CheckWhisReward(Player player)
    {
        if (player is null)
        {
            return;
        }

        try
        {
            Dictionary<string, object?>? row = Db.QueryFirst(
                "SELECT * FROM nr_whis_reward WHERE player_id = @playerId AND reward = 0 LIMIT 1",
                Db.Param("@playerId", player.Id));
            if (row is null)
            {
                return;
            }

            int rank = TopRow.Int(row, "point");
            if (rank < 1 || rank > WhisMaxRewardRank)
            {
                return;
            }

            List<Item> items = WhisRewardItems(rank);
            if (items.Count == 0)
            {
                return;
            }

            if (player.GetCountEmptyBag() < items.Count)
            {
                player.Service.DialogMessage(WhisFullBagMessage);
                return;
            }

            foreach (Item item in items)
            {
                player.AddItem(item);
            }

            player.SaveData();
            player.Service.DialogMessage(WhisRewardMessage);
            Db.Execute("DELETE FROM nr_whis_reward WHERE player_id = @playerId", Db.Param("@playerId", player.Id));
        }
        catch (Exception ex)
        {
            Log.Error("TopRewardService.CheckWhisReward", ex);
        }
    }

    /// <summary>
    /// Hẹn kiểm tra phần thưởng Top Whis sau 5 giây kể từ khi người chơi vào game.
    /// </summary>
    public static void ScheduleWhisRewardCheck(Player player)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(5000).ConfigureAwait(false);
                CheckWhisReward(player);
            }
            catch (Exception ex)
            {
                Log.Error("TopRewardService.ScheduleWhisRewardCheck", ex);
            }
        });
    }

    public static List<TopInfo>? GetWhisRewardSnapshot()
    {
        lock (Sync)
        {
            return _whisRewardSnapshot?.Select(x => x.Clone()).ToList();
        }
    }

    public static bool TryGetWhisRewardSnapshot(out List<TopInfo> snapshot)
    {
        lock (Sync)
        {
            if (_whisRewardSnapshot is null)
            {
                snapshot = new List<TopInfo>();
                return false;
            }

            snapshot = _whisRewardSnapshot.Select(x => x.Clone()).ToList();
            return true;
        }
    }

    private static List<Item> WhisRewardItems(int rank)
    {
        List<Item> items = new();
        if (rank == 1)
        {
            items.Add(new Item((short)2292) { Quantity = 7 });
        }
        else if (rank == 2)
        {
            items.Add(new Item((short)2292) { Quantity = 3 });
        }
        else if (rank >= 3 && rank <= 6)
        {
            items.Add(new Item((short)2291) { Quantity = 5 });
        }
        else if (rank >= 7 && rank <= WhisMaxRewardRank)
        {
            items.Add(new Item((short)2290) { Quantity = 3 });
        }

        return items;
    }

    private static void UpsertWhisReward(int playerId, int rank)
    {
        try
        {
            Dictionary<string, object?>? row = Db.QueryFirst(
                "SELECT * FROM nr_whis_reward WHERE player_id = @playerId LIMIT 1",
                Db.Param("@playerId", playerId));
            if (row is not null)
            {
                Db.Execute(
                    "UPDATE nr_whis_reward SET point = @point, reward = @reward WHERE player_id = @playerId",
                    Db.Param("@point", rank),
                    Db.Param("@reward", 0),
                    Db.Param("@playerId", playerId));
            }
            else
            {
                Db.Execute(
                    "INSERT INTO nr_whis_reward (player_id, point, reward) VALUES (@playerId, @point, @reward)",
                    Db.Param("@playerId", playerId),
                    Db.Param("@point", rank),
                    Db.Param("@reward", 0));
            }
        }
        catch (Exception ex)
        {
            Log.Error($"TopRewardService.UpsertWhisReward({playerId})", ex);
        }
    }

    private static void DeleteWhisReward(int playerId)
    {
        try
        {
            Db.Execute("DELETE FROM nr_whis_reward WHERE player_id = @playerId", Db.Param("@playerId", playerId));
        }
        catch (Exception ex)
        {
            Log.Error($"TopRewardService.DeleteWhisReward({playerId})", ex);
        }
    }

    /// <summary>
    /// Thưởng hồng ngọc khóa cho bảng xếp hạng Giải Đấu Siêu Hạng.
    /// Người chơi online nhận ngay, offline lưu vào nr_top_superrank để nhận khi vào game.
    /// </summary>
    public static void RewardSuperRank(IEnumerable<(int PlayerId, int Rank)> topList)
    {
        if (topList is null)
        {
            return;
        }

        foreach ((int playerId, int rank) in topList)
        {
            try
            {
                int ruby = RewardForSuperRank(rank);
                if (ruby <= 0)
                {
                    continue;
                }

                Player? online = SessionManager.FindChar(playerId);
                if (online is not null)
                {
                    online.AddDiamondLock(ruby);
                    online.SaveData();
                    online.Service.SendThongBao($"Bạn đạt Top {rank} ở Giải Đấu Siêu Hạng\nBạn nhận được {ruby} hồng ngọc");
                }
                else
                {
                    Db.Execute(
                        "INSERT INTO nr_top_superrank (player_id, rank, create_date) VALUES (@playerId, @rank, NOW())",
                        Db.Param("@playerId", playerId),
                        Db.Param("@rank", rank));
                }
            }
            catch (Exception ex)
            {
                Log.Error($"TopRewardService.RewardSuperRank(player={playerId}, rank={rank})", ex);
            }
        }
    }

    /// <summary>
    /// Kiểm tra phần thưởng Giải Đấu Siêu Hạng còn chờ (trong vòng 24 giờ) khi người chơi vào game.
    /// </summary>
    public static void CheckSuperRankReward(Player player)
    {
        if (player is null)
        {
            return;
        }

        try
        {
            Dictionary<string, object?>? row = Db.QueryFirst(
                "SELECT * FROM nr_top_superrank WHERE player_id = @playerId ORDER BY id DESC LIMIT 1",
                Db.Param("@playerId", player.Id));
            if (row is not null)
            {
                int rank = TopRow.Int(row, "rank");
                DateTime? createDate = TopRow.DateTimeOrNull(row, "create_date");
                bool within24h = createDate is null || (DateTime.Now - createDate.Value) <= TimeSpan.FromHours(24);
                if (within24h)
                {
                    int ruby = RewardForSuperRank(rank);
                    if (ruby > 0)
                    {
                        player.AddDiamondLock(ruby);
                        player.SaveData();
                        player.Service.SendThongBao($"Bạn đạt Top {rank} ở Giải Đấu Siêu Hạng\nBạn nhận được {ruby} hồng ngọc");
                    }
                }

                Db.Execute("DELETE FROM nr_top_superrank WHERE player_id = @playerId", Db.Param("@playerId", player.Id));
            }
        }
        catch (Exception ex)
        {
            Log.Error("TopRewardService.CheckSuperRankReward", ex);
        }
    }

    /// <summary>
    /// Hẹn kiểm tra phần thưởng Giải Đấu Siêu Hạng sau 5 giây kể từ khi người chơi vào game.
    /// </summary>
    public static void ScheduleSuperRankRewardCheck(Player player)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(5000).ConfigureAwait(false);
                CheckSuperRankReward(player);
            }
            catch (Exception ex)
            {
                Log.Error("TopRewardService.ScheduleSuperRankRewardCheck", ex);
            }
        });
    }

    public static int RewardForSuperRank(int rank)
    {
        if (rank == 1)
        {
            return 200;
        }

        if (rank >= 2 && rank <= 10)
        {
            return 100;
        }

        if (rank >= 11 && rank <= 50)
        {
            return 50;
        }

        if (rank >= 51 && rank <= 100)
        {
            return 10;
        }

        return 0;
    }

    /// <summary>
    /// Người chơi nhận thưởng thỏi vàng từ bảng xếp hạng DHVT Siêu Hạng.
    /// </summary>
    public static void ClaimDhvtSieuHangReward(Player player)
    {
        if (player is null)
        {
            return;
        }

        try
        {
            if (DhvtRewarded.ContainsKey(player.Id))
            {
                player.Service.SendThongBao("Bạn đã nhận phần thưởng rồi");
                return;
            }

            TopService.Update(TopType.RewardDhvtSieuHang);
            TopEntry? entry = TopService.GetEntry(TopType.RewardDhvtSieuHang);
            TopInfo? ranking = entry?.GetTopInfo(player.Id);
            if (ranking is null)
            {
                List<TopInfo> snapshot = entry?.GetSnapshot() ?? new List<TopInfo>();
                ranking = snapshot.FirstOrDefault(x => x.PlayerId == player.Id);
            }

            if (ranking is null || ranking.Rank < 1 || ranking.Rank > 50)
            {
                player.Service.SendThongBao("Bạn không nằm trong danh sách trao giải");
                return;
            }

            if (player.GetSlotNullInBag() < 5)
            {
                player.Service.SendThongBao("Hành trang đã đầy");
                return;
            }

            Dictionary<string, object?>? row = Db.QueryFirst(
                "SELECT * FROM nr_dhvt_sieu_hang_1 WHERE player_id = @playerId ORDER BY id DESC LIMIT 1",
                Db.Param("@playerId", player.Id));
            if (row is not null && TopRow.Int(row, "reward") != 0)
            {
                player.Service.SendThongBao("Bạn đã nhận phần thưởng này rồi");
                return;
            }

            Db.Execute(
                "UPDATE nr_dhvt_sieu_hang_1 SET reward = 1 WHERE player_id = @playerId",
                Db.Param("@playerId", player.Id));

            int quantity = ranking.Rank == 1 ? 200 : ranking.Rank <= 10 ? 50 : 10;
            Item thoiVang = new((short)ItemNames.THOI_VANG) { Quantity = quantity };
            player.AddItem(thoiVang);
            player.SaveData();
            DhvtRewarded.TryAdd(player.Id, 0);
            player.Service.SendThongBao($"Bạn đã nhận được {quantity} {thoiVang.Template.Name} phần thưởng ");
        }
        catch (Exception ex)
        {
            Log.Error("TopRewardService.ClaimDhvtSieuHangReward", ex);
            player.Service.SendThongBao("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
        }
    }
}
