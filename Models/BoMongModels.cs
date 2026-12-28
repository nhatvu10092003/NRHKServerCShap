// ============================================================================
// Tệp: BoMongModels.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mô hình dữ liệu cho hệ thống nhiệm vụ Bò Mộng gồm cấu hình nhiệm vụ,
//            bản ghi nhiệm vụ trong cơ sở dữ liệu và trạng thái nhiệm vụ đang làm.
// ============================================================================

namespace NgocRongHoanKy.Models;

/// <summary>Một dòng cấu hình nhiệm vụ trong bảng nr_bo_mong_nhiem_vu_config.</summary>
public sealed class BoMongMissionConfigRow
{
    public int Id { get; set; }
    public int LoaiNv { get; set; }
    public int DoKho { get; set; }
    public int YeuCauMin { get; set; }
    public int YeuCauMax { get; set; }
    public int DiemMin { get; set; }
    public int DiemMax { get; set; }
    public bool Active { get; set; }

    public static BoMongMissionConfigRow FromRow(Dictionary<string, object?> row)
    {
        return new BoMongMissionConfigRow
        {
            Id = UserData.ToInt(row.GetValueOrDefault("id")),
            LoaiNv = UserData.ToInt(row.GetValueOrDefault("loai_nv")),
            DoKho = UserData.ToInt(row.GetValueOrDefault("do_kho")),
            YeuCauMin = UserData.ToInt(row.GetValueOrDefault("yeu_cau_min")),
            YeuCauMax = UserData.ToInt(row.GetValueOrDefault("yeu_cau_max")),
            DiemMin = UserData.ToInt(row.GetValueOrDefault("diem_min")),
            DiemMax = UserData.ToInt(row.GetValueOrDefault("diem_max")),
            Active = UserData.ToInt(row.GetValueOrDefault("active")) != 0
        };
    }
}

/// <summary>Bản ghi nhiệm vụ Bò Mộng đang lưu trong bảng nr_bo_mong_nhiem_vu.</summary>
public sealed class BoMongMissionRecord
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public int LoaiNv { get; set; }
    public int DoKho { get; set; }
    public int YeuCau { get; set; }
    public int TienDo { get; set; }
    public int DiemThuong { get; set; }
    public int TrangThai { get; set; }
    public long CreatedAt { get; set; }

    public static BoMongMissionRecord FromRow(Dictionary<string, object?> row)
    {
        return new BoMongMissionRecord
        {
            Id = UserData.ToInt(row.GetValueOrDefault("id")),
            PlayerId = UserData.ToInt(row.GetValueOrDefault("player_id")),
            LoaiNv = UserData.ToInt(row.GetValueOrDefault("loai_nv")),
            DoKho = UserData.ToInt(row.GetValueOrDefault("do_kho")),
            YeuCau = UserData.ToInt(row.GetValueOrDefault("yeu_cau")),
            TienDo = UserData.ToInt(row.GetValueOrDefault("tien_do")),
            DiemThuong = UserData.ToInt(row.GetValueOrDefault("diem_thuong")),
            TrangThai = UserData.ToInt(row.GetValueOrDefault("trang_thai")),
            CreatedAt = UserData.ToLong(row.GetValueOrDefault("created_at"))
        };
    }
}

/// <summary>Trạng thái nhiệm vụ Bò Mộng đang thực hiện của nhân vật.</summary>
public sealed class BoMongMission
{
    public int LoaiNv { get; set; }
    public int DoKho { get; set; }
    public int YeuCau { get; set; }
    public int TienDo { get; set; }
    public int DiemThuong { get; set; }
    public string[] BossIds { get; set; } = Array.Empty<string>();
    public HashSet<int> NotifiedMilestones { get; } = new();
    public long CreatedAt { get; set; }
}
