// ============================================================================
// Tệp: PlayerData.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mô hình bản ghi bảng nr_player (nhân vật) với đầy đủ các cột dữ liệu
//            được lưu dưới dạng chuỗi JSON tương thích giao thức máy chủ.
// ============================================================================

namespace NgocRongHoanKy.Models;

public sealed class PlayerData
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Gender { get; set; }
    public int ClassId { get; set; }
    public int Head { get; set; }
    public string? Task { get; set; }
    public long Gold { get; set; }
    public int Gem { get; set; }
    public int GemLock { get; set; }
    public string? ItemBag { get; set; }
    public string? ItemBody { get; set; }
    public string? ItemBox { get; set; }
    public string? BoxCrackBall { get; set; }
    public string? Map { get; set; }
    public string? Skill { get; set; }
    public string? Info { get; set; }
    public int Clan { get; set; } = -1;
    public string? Shortcut { get; set; }
    public string? MagicTree { get; set; }
    public int NumberCellBag { get; set; } = 20;
    public int NumberCellBox { get; set; } = 20;
    public string? Friend { get; set; }
    public string? Enemy { get; set; }
    public int Ship { get; set; }
    public int Fusion { get; set; } = 1;
    public int Porata { get; set; }
    public string? ItemTime { get; set; }
    public string? Amulet { get; set; }
    public string? Achievement { get; set; }
    public string? Studying { get; set; }
    public int TimePlayed { get; set; }
    public int TypeTrainning { get; set; }
    public int Online { get; set; }
    public long TimeAtSplitFusion { get; set; }
    public int Head2 { get; set; } = -1;
    public int Body { get; set; } = -1;
    public int Leg { get; set; } = -1;
    public string? CollectionBook { get; set; }
    public int CountNumberOfSpecialSkillChanges { get; set; }
    public string? SpecialSkill { get; set; }
    public int TotalGoldBar { get; set; }
    public DateTime? ResetTime { get; set; }
    public DateTime? LoginTime { get; set; }
    public DateTime? LogoutTime { get; set; }
    public DateTime? CreateTime { get; set; }
    public string? BaseName { get; set; }
    public string? DataDHVT23 { get; set; }
    public int Thoivang { get; set; }
    public string? DropItem { get; set; }
    public int PointBoMong { get; set; }
    public int CountNhiemVuBoMong { get; set; }
    public long LastResetNvBoMong { get; set; }
    public int LastCoinValue { get; set; }
    public int CountTaskCompletedToday { get; set; }

    public static PlayerData FromRow(Dictionary<string, object?> r)
    {
        return new PlayerData
        {
            Id = UserData.ToInt(r.GetValueOrDefault("id")),
            UserId = UserData.ToInt(r.GetValueOrDefault("user_id")),
            ServerId = UserData.ToInt(r.GetValueOrDefault("server_id")),
            Name = UserData.ToStr(r.GetValueOrDefault("name")),
            Gender = UserData.ToInt(r.GetValueOrDefault("gender")),
            ClassId = UserData.ToInt(r.GetValueOrDefault("class_id")),
            Head = UserData.ToInt(r.GetValueOrDefault("head")),
            Task = r.GetValueOrDefault("task") as string,
            Gold = UserData.ToLong(r.GetValueOrDefault("gold")),
            Gem = UserData.ToInt(r.GetValueOrDefault("gem")),
            GemLock = UserData.ToInt(r.GetValueOrDefault("gem_lock")),
            ItemBag = r.GetValueOrDefault("item_bag") as string,
            ItemBody = r.GetValueOrDefault("item_body") as string,
            ItemBox = r.GetValueOrDefault("item_box") as string,
            BoxCrackBall = r.GetValueOrDefault("box_crack_ball") as string,
            Map = r.GetValueOrDefault("map") as string,
            Skill = r.GetValueOrDefault("skill") as string,
            Info = r.GetValueOrDefault("info") as string,
            Clan = r.ContainsKey("clan") ? UserData.ToInt(r["clan"]) : -1,
            Shortcut = r.GetValueOrDefault("shortcut") as string,
            MagicTree = r.GetValueOrDefault("magic_tree") as string,
            NumberCellBag = UserData.ToInt(r.GetValueOrDefault("number_cell_bag")),
            NumberCellBox = UserData.ToInt(r.GetValueOrDefault("number_cell_box")),
            Friend = r.GetValueOrDefault("friend") as string,
            Enemy = r.GetValueOrDefault("enemy") as string,
            Ship = UserData.ToInt(r.GetValueOrDefault("ship")),
            Fusion = r.ContainsKey("fusion") ? UserData.ToInt(r["fusion"]) : 1,
            Porata = UserData.ToInt(r.GetValueOrDefault("porata")),
            ItemTime = r.GetValueOrDefault("item_time") as string,
            Amulet = r.GetValueOrDefault("amulet") as string,
            Achievement = r.GetValueOrDefault("achievement") as string,
            Studying = r.GetValueOrDefault("studying") as string,
            TimePlayed = UserData.ToInt(r.GetValueOrDefault("time_played")),
            TypeTrainning = UserData.ToInt(r.GetValueOrDefault("type_trainning")),
            Online = UserData.ToInt(r.GetValueOrDefault("online")),
            TimeAtSplitFusion = UserData.ToLong(r.GetValueOrDefault("time_at_split_fusion")),
            Head2 = r.ContainsKey("head2") ? UserData.ToInt(r["head2"]) : -1,
            Body = r.ContainsKey("body") ? UserData.ToInt(r["body"]) : -1,
            Leg = r.ContainsKey("leg") ? UserData.ToInt(r["leg"]) : -1,
            CollectionBook = r.GetValueOrDefault("collection_book") as string,
            CountNumberOfSpecialSkillChanges = UserData.ToInt(r.GetValueOrDefault("count_number_of_specialskill_changes")),
            SpecialSkill = r.GetValueOrDefault("special_skill") as string,
            TotalGoldBar = UserData.ToInt(r.GetValueOrDefault("total_gold_bar")),
            ResetTime = UserData.ToDateTime(r.GetValueOrDefault("reset_time")),
            LoginTime = UserData.ToDateTime(r.GetValueOrDefault("login_time")),
            LogoutTime = UserData.ToDateTime(r.GetValueOrDefault("logout_time")),
            CreateTime = UserData.ToDateTime(r.GetValueOrDefault("create_time")),
            BaseName = r.GetValueOrDefault("base_name") as string,
            DataDHVT23 = r.GetValueOrDefault("dataDHVT23") as string,
            Thoivang = UserData.ToInt(r.GetValueOrDefault("thoivang")),
            DropItem = r.GetValueOrDefault("drop_item") as string,
            PointBoMong = UserData.ToInt(r.GetValueOrDefault("point_bo_mong")),
            CountNhiemVuBoMong = UserData.ToInt(r.GetValueOrDefault("count_nhiem_vu_bo_mong")),
            LastResetNvBoMong = UserData.ToLong(r.GetValueOrDefault("last_reset_nv_bo_mong")),
            LastCoinValue = UserData.ToInt(r.GetValueOrDefault("last_coin_value")),
            CountTaskCompletedToday = UserData.ToInt(r.GetValueOrDefault("count_task_completed_today"))
        };
    }
}
