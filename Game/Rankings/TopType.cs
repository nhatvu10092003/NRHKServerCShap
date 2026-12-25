// ============================================================================
// Tệp: TopType.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Định nghĩa mã loại bảng xếp hạng dùng trong gói tin TOP
// ============================================================================

namespace NgocRongHoanKy.Game.Rankings;

/// <summary>
/// Mã loại bảng xếp hạng, giá trị số tương ứng dữ liệu gửi về client trong gói Command.TOP.
/// </summary>
public enum TopType : byte
{
    Power = 0,
    Exchange = 1,
    DhvtSieuHang = 2,
    RewardDhvtSieuHang = 3,
    Vqtd = 4,
    Whis = 5,
    WhisReward = 6,
    Task = 7,
    Raiti = 8,
    UsingGoldbar = 9,
    DisciplePower = 10,
    KillBoss = 11,
    NuocMiaSizeM = 12,
    NuocMiaSizeXxl = 13,
    DtMabu = 14,
    DuocBac = 15,
    DuocVang = 16,
    HopQuaThuong = 17,
    HopQuaVip = 18,
    HopQuaDacBiet = 19,
    Banh1Trung = 20,
    Banh2Trung = 21,
    BanhDacBiet = 22
}
