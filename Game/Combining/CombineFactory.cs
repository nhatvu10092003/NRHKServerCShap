// ============================================================================
// Tệp: CombineFactory.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Khởi tạo đối tượng nghiệp vụ ghép vật phẩm tương ứng với từng loại CombineType.
// ============================================================================

using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Tạo đối tượng ghép vật phẩm theo loại nghiệp vụ.</summary>
public static class CombineFactory
{
    public static Combine? Create(CombineType type, Player player, short npcId, short npcAvatar)
    {
        Combine? combine = type switch
        {
            CombineType.ChuyenHoa => new ChuyenHoa(player),
            CombineType.EpPhaLe => new EpPhaLe(player),
            CombineType.NangCap => new NangCap(player),
            CombineType.NangOptionPorata => new NangOptionPorata(player),
            CombineType.NangOptionPorataCap3 => new NangOptionPorata3(player),
            CombineType.NangPorata => new NangPorata(player),
            CombineType.NangPorataCap3 => new NangPorata3(player),
            CombineType.NhapDa => new NhapDa(player),
            CombineType.NhapNgoc => new NhapNgoc(player),
            CombineType.PhaLeHoa => new PhaLeHoa(player),
            CombineType.HuyDiet => new DoiDoHuyDiet(player),
            CombineType.KichHoat => new DoiDoKichHoat(player),
            CombineType.GhepDa => new GhepDaNangCap(player),
            CombineType.TachDo => new TachDoThanLinh(player),
            CombineType.TachDoKichHoat => new TachDoKichHoat(player),
            CombineType.NangCap2 => new NangCap2(player),
            CombineType.TachVatPham => new TachVatPham(player),
            CombineType.NangItemDeTu => new NangItemDeTu(player),
            CombineType.CapsuleVipPro => new CapsuleVipPro(player),
            CombineType.CapsuleVipProOption => new CapsuleVipProOption(player),
            CombineType.ApLinhThu => new ApLinhThu(player),
            CombineType.NangCapLinhThu => new NangCapLinhThu(player),
            CombineType.NangBacLinhThu => new NangBacLinhThu(player),
            CombineType.NangChiSoLinhThu => new NangChiSoLinhThu(player),
            CombineType.XoaChiSoLinhThu => new XoaChiSoLinhThu(player),
            CombineType.NangCapChanThienTu => new NangCapChanThienTu(player),
            _ => null
        };
        if (combine is not null)
        {
            combine.NpcId = npcId;
            combine.NpcAvatar = npcAvatar;
        }
        return combine;
    }
}
