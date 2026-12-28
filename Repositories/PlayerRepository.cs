// ============================================================================
// Tệp: PlayerRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Truy xuất, tạo mới, lưu dữ liệu và cập nhật trạng thái nhân vật trong
//            bảng nr_player theo đúng các cột mà máy chủ sử dụng.
// ============================================================================

using MySqlConnector;
using NgocRongHoanKy.Database;
using NgocRongHoanKy.Models;

namespace NgocRongHoanKy.Repositories;

public sealed class PlayerRepository
{
    public PlayerData? FindByName(string name)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_player WHERE name = @name LIMIT 1",
            Database.Database.Param("@name", name));
        return row is null ? null : PlayerData.FromRow(row);
    }

    public PlayerData? FindByUserId(int userId)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_player WHERE user_id = @userId LIMIT 1",
            Database.Database.Param("@userId", userId));
        return row is null ? null : PlayerData.FromRow(row);
    }

    public List<PlayerData> FindAllByUserId(int userId)
    {
        var rows = Database.Database.Query(
            "SELECT * FROM nr_player WHERE user_id = @userId ORDER BY id ASC",
            Database.Database.Param("@userId", userId));
        return rows.Select(PlayerData.FromRow).ToList();
    }

    public PlayerData? FindById(int id)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_player WHERE id = @id LIMIT 1",
            Database.Database.Param("@id", id));
        return row is null ? null : PlayerData.FromRow(row);
    }

    public int Create(PlayerData data)
    {
        var parameters = new List<MySqlParameter>
        {
            Database.Database.Param("@user_id", data.UserId),
            Database.Database.Param("@server_id", data.ServerId),
            Database.Database.Param("@name", data.Name),
            Database.Database.Param("@gender", data.Gender),
            Database.Database.Param("@class_id", data.ClassId),
            Database.Database.Param("@head", data.Head),
            Database.Database.Param("@task", data.Task),
            Database.Database.Param("@gold", data.Gold),
            Database.Database.Param("@gem", data.Gem),
            Database.Database.Param("@gem_lock", data.GemLock),
            Database.Database.Param("@item_bag", data.ItemBag),
            Database.Database.Param("@item_body", data.ItemBody),
            Database.Database.Param("@item_box", data.ItemBox),
            Database.Database.Param("@box_crack_ball", data.BoxCrackBall),
            Database.Database.Param("@map", data.Map),
            Database.Database.Param("@skill", data.Skill),
            Database.Database.Param("@info", data.Info),
            Database.Database.Param("@clan", data.Clan),
            Database.Database.Param("@shortcut", data.Shortcut),
            Database.Database.Param("@magic_tree", data.MagicTree),
            Database.Database.Param("@number_cell_bag", data.NumberCellBag),
            Database.Database.Param("@number_cell_box", data.NumberCellBox),
            Database.Database.Param("@friend", data.Friend),
            Database.Database.Param("@enemy", data.Enemy),
            Database.Database.Param("@ship", data.Ship),
            Database.Database.Param("@fusion", data.Fusion),
            Database.Database.Param("@porata", data.Porata),
            Database.Database.Param("@item_time", data.ItemTime),
            Database.Database.Param("@amulet", data.Amulet),
            Database.Database.Param("@achievement", data.Achievement),
            Database.Database.Param("@time_played", data.TimePlayed),
            Database.Database.Param("@type_trainning", data.TypeTrainning),
            Database.Database.Param("@online", data.Online),
            Database.Database.Param("@time_at_split_fusion", data.TimeAtSplitFusion),
            Database.Database.Param("@head2", data.Head2),
            Database.Database.Param("@body", data.Body),
            Database.Database.Param("@leg", data.Leg),
            Database.Database.Param("@collection_book", data.CollectionBook),
            Database.Database.Param("@count_number_of_specialskill_changes", data.CountNumberOfSpecialSkillChanges),
            Database.Database.Param("@special_skill", data.SpecialSkill),
            Database.Database.Param("@dataDHVT23", data.DataDHVT23),
            Database.Database.Param("@thoivang", data.Thoivang),
            Database.Database.Param("@drop_item", data.DropItem),
            Database.Database.Param("@create_time", data.CreateTime ?? DateTime.Now),
            Database.Database.Param("@reset_time", data.ResetTime ?? DateTime.Now),
            Database.Database.Param("@point_bo_mong", data.PointBoMong),
            Database.Database.Param("@count_nhiem_vu_bo_mong", data.CountNhiemVuBoMong),
            Database.Database.Param("@last_reset_nv_bo_mong", data.LastResetNvBoMong),
            Database.Database.Param("@last_coin_value", data.LastCoinValue),
            Database.Database.Param("@count_task_completed_today", data.CountTaskCompletedToday)
        };
        const string sql = "INSERT INTO nr_player (user_id, server_id, name, gender, class_id, head, task, gold, gem, gem_lock, " +
            "item_bag, item_body, item_box, box_crack_ball, map, skill, info, clan, shortcut, magic_tree, number_cell_bag, " +
            "number_cell_box, friend, enemy, ship, fusion, porata, item_time, amulet, achievement, time_played, " +
            "type_trainning, online, time_at_split_fusion, head2, body, leg, collection_book, " +
            "count_number_of_specialskill_changes, special_skill, dataDHVT23, thoivang, drop_item, create_time, reset_time, " +
            "point_bo_mong, count_nhiem_vu_bo_mong, last_reset_nv_bo_mong, last_coin_value, count_task_completed_today) VALUES (" +
            "@user_id, @server_id, @name, @gender, @class_id, @head, @task, @gold, @gem, @gem_lock, " +
            "@item_bag, @item_body, @item_box, @box_crack_ball, @map, @skill, @info, @clan, @shortcut, @magic_tree, @number_cell_bag, " +
            "@number_cell_box, @friend, @enemy, @ship, @fusion, @porata, @item_time, @amulet, @achievement, @time_played, " +
            "@type_trainning, @online, @time_at_split_fusion, @head2, @body, @leg, @collection_book, " +
            "@count_number_of_specialskill_changes, @special_skill, @dataDHVT23, @thoivang, @drop_item, @create_time, @reset_time, " +
            "@point_bo_mong, @count_nhiem_vu_bo_mong, @last_reset_nv_bo_mong, @last_coin_value, @count_task_completed_today)";
        return (int)Database.Database.ExecuteInsert(sql, parameters.ToArray());
    }

    public void SetOnline(int id, byte online)
    {
        Database.Database.Execute(
            "UPDATE nr_player SET online = @online, login_time = NOW() WHERE id = @id",
            Database.Database.Param("@online", online),
            Database.Database.Param("@id", id));
    }

    public void SetOffline(int id)
    {
        Database.Database.Execute(
            "UPDATE nr_player SET online = 0, logout_time = NOW() WHERE id = @id",
            Database.Database.Param("@id", id));
    }

    public void SetOfflineAll()
    {
        Database.Database.Execute("UPDATE nr_player SET online = 0 WHERE id > 0");
    }

    public void SetName(int id, string name)
    {
        Database.Database.Execute(
            "UPDATE nr_player SET name = @name WHERE id = @id",
            Database.Database.Param("@name", name),
            Database.Database.Param("@id", id));
    }

    public void SetClan(int id, int clan)
    {
        Database.Database.Execute(
            "UPDATE nr_player SET clan = @clan WHERE id = @id",
            Database.Database.Param("@clan", clan),
            Database.Database.Param("@id", id));
    }

    public void SaveCoin(int id, long gold)
    {
        Database.Database.Execute(
            "UPDATE nr_player SET gold = @gold WHERE id = @id",
            Database.Database.Param("@gold", gold),
            Database.Database.Param("@id", id));
    }

    public void SaveBagAndBox(int id, string bag, string box)
    {
        Database.Database.Execute(
            "UPDATE nr_player SET item_bag = @bag, item_box = @box WHERE id = @id",
            Database.Database.Param("@bag", bag),
            Database.Database.Param("@box", box),
            Database.Database.Param("@id", id));
    }

    public void Save(PlayerData d)
    {
        const string sql = "UPDATE nr_player SET task = @task, gold = @gold, gem = @gem, gem_lock = @gem_lock, " +
            "item_bag = @item_bag, item_body = @item_body, item_box = @item_box, map = @map, skill = @skill, info = @info, " +
            "clan = @clan, shortcut = @shortcut, number_cell_bag = @number_cell_bag, number_cell_box = @number_cell_box, " +
            "friend = @friend, enemy = @enemy, head = @head, ship = @ship, magic_tree = @magic_tree, item_time = @item_time, " +
            "fusion = @fusion, amulet = @amulet, type_trainning = @type_trainning, achievement = @achievement, " +
            "time_played = @time_played, studying = @studying, box_crack_ball = @box_crack_ball, " +
            "time_at_split_fusion = @time_at_split_fusion, head2 = @head2, body = @body, leg = @leg, porata = @porata, " +
            "collection_book = @collection_book, special_skill = @special_skill, " +
            "count_number_of_specialskill_changes = @count_number_of_specialskill_changes, reset_time = @reset_time, " +
            "dataDHVT23 = @dataDHVT23, thoivang = @thoivang, drop_item = @drop_item, " +
            "point_bo_mong = @point_bo_mong, count_nhiem_vu_bo_mong = @count_nhiem_vu_bo_mong, " +
            "last_reset_nv_bo_mong = @last_reset_nv_bo_mong, last_coin_value = @last_coin_value, " +
            "count_task_completed_today = @count_task_completed_today WHERE id = @id";
        Database.Database.Execute(sql,
            Database.Database.Param("@task", d.Task),
            Database.Database.Param("@gold", d.Gold),
            Database.Database.Param("@gem", d.Gem),
            Database.Database.Param("@gem_lock", d.GemLock),
            Database.Database.Param("@item_bag", d.ItemBag),
            Database.Database.Param("@item_body", d.ItemBody),
            Database.Database.Param("@item_box", d.ItemBox),
            Database.Database.Param("@map", d.Map),
            Database.Database.Param("@skill", d.Skill),
            Database.Database.Param("@info", d.Info),
            Database.Database.Param("@clan", d.Clan),
            Database.Database.Param("@shortcut", d.Shortcut),
            Database.Database.Param("@number_cell_bag", d.NumberCellBag),
            Database.Database.Param("@number_cell_box", d.NumberCellBox),
            Database.Database.Param("@friend", d.Friend),
            Database.Database.Param("@enemy", d.Enemy),
            Database.Database.Param("@head", d.Head),
            Database.Database.Param("@ship", d.Ship),
            Database.Database.Param("@magic_tree", d.MagicTree),
            Database.Database.Param("@item_time", d.ItemTime),
            Database.Database.Param("@fusion", d.Fusion),
            Database.Database.Param("@amulet", d.Amulet),
            Database.Database.Param("@type_trainning", d.TypeTrainning),
            Database.Database.Param("@achievement", d.Achievement),
            Database.Database.Param("@time_played", d.TimePlayed),
            Database.Database.Param("@studying", d.Studying),
            Database.Database.Param("@box_crack_ball", d.BoxCrackBall),
            Database.Database.Param("@time_at_split_fusion", d.TimeAtSplitFusion),
            Database.Database.Param("@head2", d.Head2),
            Database.Database.Param("@body", d.Body),
            Database.Database.Param("@leg", d.Leg),
            Database.Database.Param("@porata", d.Porata),
            Database.Database.Param("@collection_book", d.CollectionBook),
            Database.Database.Param("@special_skill", d.SpecialSkill),
            Database.Database.Param("@count_number_of_specialskill_changes", d.CountNumberOfSpecialSkillChanges),
            Database.Database.Param("@reset_time", d.ResetTime ?? DateTime.Now),
            Database.Database.Param("@dataDHVT23", d.DataDHVT23),
            Database.Database.Param("@thoivang", d.Thoivang),
            Database.Database.Param("@drop_item", d.DropItem),
            Database.Database.Param("@point_bo_mong", d.PointBoMong),
            Database.Database.Param("@count_nhiem_vu_bo_mong", d.CountNhiemVuBoMong),
            Database.Database.Param("@last_reset_nv_bo_mong", d.LastResetNvBoMong),
            Database.Database.Param("@last_coin_value", d.LastCoinValue),
            Database.Database.Param("@count_task_completed_today", d.CountTaskCompletedToday),
            Database.Database.Param("@id", d.Id));
    }
}
