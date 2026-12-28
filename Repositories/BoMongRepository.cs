// ============================================================================
// Tệp: BoMongRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Truy xuất cấu hình nhiệm vụ Bò Mộng và lưu trạng thái nhiệm vụ hiện tại
//            của nhân vật theo các bảng nr_bo_mong_nhiem_vu_config, nr_bo_mong_config,
//            nr_bo_mong_boss_config và nr_bo_mong_nhiem_vu.
// ============================================================================

using NgocRongHoanKy.Models;

namespace NgocRongHoanKy.Repositories;

public sealed class BoMongRepository
{
    public List<BoMongMissionConfigRow> LoadMissionConfigs()
    {
        var rows = Database.Database.Query(
            "SELECT * FROM nr_bo_mong_nhiem_vu_config WHERE active = 1 ORDER BY id ASC");
        return rows.Select(BoMongMissionConfigRow.FromRow).ToList();
    }

    public Dictionary<string, string> LoadConfigValues()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rows = Database.Database.Query("SELECT config_key, config_value FROM nr_bo_mong_config");
        foreach (var row in rows)
        {
            string key = UserData.ToStr(row.GetValueOrDefault("config_key"));
            if (!string.IsNullOrWhiteSpace(key))
            {
                result[key] = UserData.ToStr(row.GetValueOrDefault("config_value"));
            }
        }
        return result;
    }

    public string[] LoadBossNames(int doKho)
    {
        var rows = Database.Database.Query(
            "SELECT boss_class_name FROM nr_bo_mong_boss_config WHERE do_kho = @doKho AND active = 1 ORDER BY id ASC",
            Database.Database.Param("@doKho", doKho));
        var result = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            string name = UserData.ToStr(row.GetValueOrDefault("boss_class_name"));
            if (!string.IsNullOrWhiteSpace(name))
            {
                result.Add(name);
            }
        }
        return result.ToArray();
    }

    public BoMongMissionRecord? FindActiveMission(int playerId)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_bo_mong_nhiem_vu WHERE player_id = @playerId AND trang_thai = 0 ORDER BY id DESC LIMIT 1",
            Database.Database.Param("@playerId", playerId));
        return row is null ? null : BoMongMissionRecord.FromRow(row);
    }

    public void SaveActiveMission(int playerId, BoMongMission mission)
    {
        DeleteActiveMission(playerId);
        long createdAt = mission.CreatedAt > 0 ? mission.CreatedAt : Utils.JavaTime.CurrentTimeMillis();
        mission.CreatedAt = createdAt;
        Database.Database.ExecuteInsert(
            "INSERT INTO nr_bo_mong_nhiem_vu (player_id, loai_nv, do_kho, yeu_cau, tien_do, diem_thuong, trang_thai, created_at) " +
            "VALUES (@playerId, @loaiNv, @doKho, @yeuCau, @tienDo, @diemThuong, 0, @createdAt)",
            Database.Database.Param("@playerId", playerId),
            Database.Database.Param("@loaiNv", mission.LoaiNv),
            Database.Database.Param("@doKho", mission.DoKho),
            Database.Database.Param("@yeuCau", mission.YeuCau),
            Database.Database.Param("@tienDo", mission.TienDo),
            Database.Database.Param("@diemThuong", mission.DiemThuong),
            Database.Database.Param("@createdAt", createdAt));
    }

    public void DeleteActiveMission(int playerId)
    {
        Database.Database.Execute(
            "DELETE FROM nr_bo_mong_nhiem_vu WHERE player_id = @playerId",
            Database.Database.Param("@playerId", playerId));
    }

    public void SaveLastCoinValue(int playerId, int lastCoinValue)
    {
        Database.Database.Execute(
            "UPDATE nr_player SET last_coin_value = @lastCoinValue WHERE id = @playerId",
            Database.Database.Param("@lastCoinValue", lastCoinValue),
            Database.Database.Param("@playerId", playerId));
    }
}
