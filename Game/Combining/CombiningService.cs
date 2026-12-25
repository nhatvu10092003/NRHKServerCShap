// ============================================================================
// Tệp: CombiningService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Ánh xạ lựa chọn menu sang nghiệp vụ ghép vật phẩm và điều phối mở tab, xác nhận thực hiện.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Điều phối việc mở và xác nhận các nghiệp vụ ghép vật phẩm.</summary>
public static class CombiningService
{
    private const int KeyTachVatPham = 1154;
    private const int KeyNangItemDeTu = 1157;

    /// <summary>Mở nghiệp vụ ghép theo mã menu, dùng NPC mặc định khi không truyền thông tin NPC.</summary>
    public static bool Open(Player player, int menuKey)
        => Open(player, menuKey, NpcNames.CON_MEO, 0);

    /// <summary>Mở nghiệp vụ ghép theo mã menu kèm thông tin NPC để hiển thị hộp thoại xác nhận.</summary>
    public static bool Open(Player player, int menuKey, short npcTemplateId, short avatar)
    {
        if (player is null)
        {
            return false;
        }
        CombineType? type = ResolveType(menuKey);
        if (type is null)
        {
            return false;
        }
        if (avatar == 0)
        {
            NpcPlacement? placement = player.FindNpcPlacement(npcTemplateId);
            avatar = placement?.Avatar ?? 0;
        }
        Combine? combine = CombineFactory.Create(type.Value, player, npcTemplateId, avatar);
        if (combine is null)
        {
            return false;
        }
        player.CombineState = combine;
        combine.ShowTab();
        return true;
    }

    /// <summary>
    /// Xử lý lựa chọn trên hộp thoại xác nhận: mở nghiệp vụ ghép nếu là mã menu mở,
    /// hoặc thực hiện ghép nếu là nút xác nhận COMBINE.
    /// </summary>
    public static bool HandleConfirm(Player player, MenuEntry entry, short npcTemplateId = NpcNames.CON_MEO, short avatar = 0)
    {
        if (player is null || entry is null)
        {
            return false;
        }
        if (entry.Key == CommandMenu.COMBINE)
        {
            Combine? combine = player.CombineState;
            if (combine is null)
            {
                return false;
            }
            combine.Count = entry.Payload is int count ? count : 1;
            combine.DoCombine();
            return true;
        }
        if (ResolveType(entry.Key) is null)
        {
            return false;
        }
        return Open(player, entry.Key, npcTemplateId, avatar);
    }

    /// <summary>Đóng trạng thái ghép hiện tại của người chơi.</summary>
    public static void Close(Player player)
    {
        if (player is not null)
        {
            player.CombineState = null;
        }
    }

    private static CombineType? ResolveType(int menuKey)
    {
        switch (menuKey)
        {
            case CommandMenu.UPGRADE_ITEM:
                return CombineType.NangCap;
            case CommandMenu.NHAP_DA:
                return CombineType.NhapDa;
            case CommandMenu.NHAP_NGOC_RONG:
                return CombineType.NhapNgoc;
            case CommandMenu.EP_SAO_TRANG_BI:
                return CombineType.EpPhaLe;
            case CommandMenu.PHA_LE_HOA:
            case CommandMenu.PHA_LE_HOA_BY_GEM:
                return CombineType.PhaLeHoa;
            case CommandMenu.NANG_CAP_PORATA:
                return CombineType.NangPorata;
            case CommandMenu.CHUYEN_HOA_BANG_VANG:
            case CommandMenu.CHUYEN_HOA_BANG_NGOC:
                return CombineType.ChuyenHoa;
            case CommandMenu.NANG_CAP_PORATA3:
                return CombineType.NangPorataCap3;
            case CommandMenu.MO_CHI_SO_PORATA2:
                return CombineType.NangOptionPorata;
            case CommandMenu.MO_CHI_SO_PORATA3:
                return CombineType.NangOptionPorataCap3;
            case CommandMenu.DOI_DO_HUY_DIET:
                return CombineType.HuyDiet;
            case CommandMenu.DOI_DO_KICH_HOAT:
                return CombineType.KichHoat;
            case CommandMenu.GHEP_DA:
                return CombineType.GhepDa;
            case CommandMenu.TACH_DO_THAN_LINH:
                return CombineType.TachDo;
            case CommandMenu.TACH_DO_KICH_HOAT:
                return CombineType.TachDoKichHoat;
            case CommandMenu.NANG_CAP_2:
                return CombineType.NangCap2;
            case KeyTachVatPham:
                return CombineType.TachVatPham;
            case KeyNangItemDeTu:
                return CombineType.NangItemDeTu;
            case CommandMenu.CAPSULE_VIPPRO_COMBINE:
                return CombineType.CapsuleVipPro;
            case CommandMenu.CAPSULE_VIPPRO_OPTION:
                return CombineType.CapsuleVipProOption;
            case CommandMenu.AP_LINH_THU:
                return CombineType.ApLinhThu;
            case CommandMenu.NANG_CAP_LINH_THU:
                return CombineType.NangCapLinhThu;
            case CommandMenu.NANG_BAC_LINH_THU:
                return CombineType.NangBacLinhThu;
            case CommandMenu.NANG_CHI_SO_LINH_THU:
                return CombineType.NangChiSoLinhThu;
            case CommandMenu.XOA_CHI_SO_LINH_THU:
                return CombineType.XoaChiSoLinhThu;
            case CommandMenu.NANG_CAP_CHAN_THIEN_TU:
                return CombineType.NangCapChanThienTu;
            default:
                return null;
        }
    }
}
