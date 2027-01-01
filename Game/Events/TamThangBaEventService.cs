// ============================================================================
// Tệp: TamThangBaEventService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sự kiện tháng 3 (Event1): đổi bó hoa, mở quà, mảnh cải trang/thú
//            cưỡi/đeo lưng, hộp mù Bé Ba, vật phẩm tiêu thụ và nước uống.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Events;

public static class TamThangBaEventService
{
    private const int SoLuongHoa = 99;
    private const int SoLuongThoiVang = 5;
    private const long SoTienCan = 500_000_000;

    public static void ChangeItem(Player player, byte type)
    {
        if (player is null)
        {
            return;
        }
        var service = player.Service;
        Item? hoaAnhDao = player.GetItemInBag(ItemNames.HOA_ANH_DAO);
        Item? hoaSen = player.GetItemInBag(ItemNames.HOA_SEN);
        Item? hoaCamTuCau = player.GetItemInBag(ItemNames.HOA_CAM_TU_CAU);
        Item? hoaLily = player.GetItemInBag(ItemNames.HOA_LILY);
        bool duBonHoa = hoaAnhDao is not null && hoaAnhDao.Quantity >= SoLuongHoa
            && hoaSen is not null && hoaSen.Quantity >= SoLuongHoa
            && hoaCamTuCau is not null && hoaCamTuCau.Quantity >= SoLuongHoa
            && hoaLily is not null && hoaLily.Quantity >= SoLuongHoa;
        if (type == 1)
        {
            if (duBonHoa && player.Gold >= SoTienCan)
            {
                if (player.GetCountEmptyBag() > 0)
                {
                    player.RemoveItem(hoaAnhDao!.IndexUI, SoLuongHoa);
                    player.RemoveItem(hoaSen!.IndexUI, SoLuongHoa);
                    player.RemoveItem(hoaCamTuCau!.IndexUI, SoLuongHoa);
                    player.RemoveItem(hoaLily!.IndexUI, SoLuongHoa);
                    player.SubGold(SoTienCan);
                    var boHoa = new Item((short)ItemNames.BO_HOA_SAC_MAU) { Quantity = 1 };
                    boHoa.SetDefaultOptions();
                    player.AddItem(boHoa);
                    service.SendThongBao("Bạn đã đổi thành công Bó hoa sắc màu!");
                }
                else
                {
                    service.SendThongBao("Hành trang không đủ chỗ trống!");
                }
            }
            else
            {
                service.DialogMessage("Bạn chưa đủ vật phẩm để đổi \nCần có x99 Hoa anh đào,Hoa sen,Hoa cẩm tú cầu,Hoa Lily \n500tr vàng");
            }
            return;
        }
        if (type == 2)
        {
            Item? thoiVang = player.GetItemInBag(ItemNames.THOI_VANG);
            bool duThoiVang = thoiVang is not null && thoiVang.Quantity >= SoLuongThoiVang;
            if (duBonHoa && duThoiVang)
            {
                if (player.GetCountEmptyBag() > 0)
                {
                    player.RemoveItem(hoaAnhDao!.IndexUI, SoLuongHoa);
                    player.RemoveItem(hoaSen!.IndexUI, SoLuongHoa);
                    player.RemoveItem(hoaCamTuCau!.IndexUI, SoLuongHoa);
                    player.RemoveItem(hoaLily!.IndexUI, SoLuongHoa);
                    player.RemoveItem(thoiVang!.IndexUI, SoLuongThoiVang);
                    var boHoa = new Item((short)ItemNames.BO_HOA_SUM_VAY) { Quantity = 1 };
                    boHoa.SetDefaultOptions();
                    player.AddItem(boHoa);
                    service.SendThongBao("Bạn đã đổi thành công Bó hoa sum vầy!");
                }
                else
                {
                    service.SendThongBao("Hành trang không đủ chỗ trống!");
                }
            }
            else
            {
                service.DialogMessage("Bạn chưa đủ vật phẩm để đổi \nCần có x99 Hoa anh đào,Hoa sen,Hoa cẩm tú cầu,Hoa Lily \n5 thỏi vàng");
            }
            return;
        }
        if (type == 3)
        {
            Item? manh = player.GetItemInBag(ItemNames.MANH_BOSS_NU_THAN);
            Item? thoiVang = player.GetItemInBag(ItemNames.THOI_VANG);
            if (manh is null || thoiVang is null || manh.Quantity < 10 || thoiVang.Quantity < 5)
            {
                service.DialogMessage("Bạn chưa đủ vật phẩm để đổi \nCần có 10 mảnh Boss Nữ Thần và 5 thỏi vàng");
                return;
            }
            player.RemoveItem(manh.IndexUI, 10);
            player.RemoveItem(thoiVang.IndexUI, 5);
            var box = new Item((short)ItemNames.HOP_MU_BE_BA) { Quantity = 1 };
            box.SetDefaultOptions();
            player.AddItem(box);
            service.SendThongBao("Bạn đã đổi thành công Hộp Mù Bé Ba");
        }
    }

    public static bool UseItem(Player player, Item? item)
    {
        if (player is null || item is null || item.Template.Id <= 0)
        {
            return false;
        }
        int id = item.Template.Id;
        Item? itemUse = player.GetItemInBag(id);
        if (itemUse is null || itemUse.Quantity < 1)
        {
            return false;
        }
        switch (id)
        {
            case ItemNames.BO_HOA_SAC_MAU:
                return UseBoHoaSacMau(player);
            case ItemNames.BO_HOA_SUM_VAY:
                return UseBoHoaSumVay(player);
            case ItemNames.MANH_CAI_TRANG_2217:
                return UseManhCaiTrang(player);
            case ItemNames.MANH_THU_CUOI:
                return UseManhThuCuoi(player);
            case ItemNames.MANH_DEO_LUNG:
                return UseManhDeoLung(player);
            case >= ItemNames.BANH_SEN_HONG and <= ItemNames.KEO_TONG_HOP_2226:
                player.RemoveItem(itemUse.IndexUI, 1);
                int[] itemTimes =
                {
                    ItemTimeNames.BANH_SEN_HONG, ItemTimeNames.KEO_HUONG_NHAI,
                    ItemTimeNames.TRA_SEN, ItemTimeNames.BANH_PIA,
                    ItemTimeNames.KEO_GUNG, ItemTimeNames.BANH_SU_KEM,
                    ItemTimeNames.KEO_DEO, ItemTimeNames.KEO_TONG_HOP
                };
                player.SetItemTime(itemTimes[id - ItemNames.BANH_SEN_HONG], item.Template.IconId, 600);
                return true;
            case ItemNames.HOP_MU_BE_BA:
                return UseHopMuBeBa(player, item);
            case ItemNames.HOP_QUA_2238:
                return UseHopQua(player, item);
            case ItemNames.EVENT_ITEM_2251:
                player.RemoveItem(itemUse.IndexUI, 1);
                player.SetItemTime(ItemTimeNames.NUOC_GIAI_KHAT, item.Template.IconId, 600);
                break;
            case ItemNames.EVENT_ITEM_2261:
                player.RemoveItem(itemUse.IndexUI, 1);
                player.SetItemTime(ItemTimeNames.KEM_TRAI_CAY, item.Template.IconId, 600);
                break;
        }
        return false;
    }

    private static bool UseHopQua(Player player, Item item)
    {
        if (item.Template.Id != ItemNames.HOP_QUA_2238)
        {
            return false;
        }
        if (player.GetCountEmptyBag() < 1)
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống!");
            return false;
        }
        player.RemoveItem(item.IndexUI, 1);
        int randomValue = Utils.Utils.NextInt(100);
        Item rewardItem;
        if (randomValue < 15)
        {
            rewardItem = new Item((short)ItemNames.CHAN_MENH_THIEN_TU) { Quantity = 1 };
            AddOption(rewardItem, 6, 30000);
        }
        else if (randomValue < 30)
        {
            rewardItem = new Item((short)ItemNames.EVENT_ITEM_2272) { Quantity = 1 };
            AddOption(rewardItem, 7, 30000);
        }
        else if (randomValue < 40)
        {
            rewardItem = new Item((short)ItemNames.EVENT_ITEM_2273) { Quantity = 1 };
            AddOption(rewardItem, 0, 2000);
        }
        else if (randomValue < 55)
        {
            rewardItem = new Item(2151) { Quantity = 1 };
            AddOption(rewardItem, 77, 2 + Utils.Utils.NextInt(3));
            AddOption(rewardItem, 103, 2 + Utils.Utils.NextInt(3));
            AddOption(rewardItem, 50, 2 + Utils.Utils.NextInt(3));
        }
        else
        {
            int linhThuType = Utils.Utils.NextInt(3);
            switch (linhThuType)
            {
                case 0:
                    rewardItem = new Item((short)ItemNames.LINH_THU_HP) { Quantity = 1 };
                    AddOption(rewardItem, 77, 4 + Utils.Utils.NextInt(0, 5));
                    break;
                case 1:
                    rewardItem = new Item((short)ItemNames.LINH_THU_SD) { Quantity = 1 };
                    AddOption(rewardItem, 50, 4 + Utils.Utils.NextInt(0, 5));
                    break;
                default:
                    rewardItem = new Item((short)ItemNames.LINH_THU_KI) { Quantity = 1 };
                    AddOption(rewardItem, 103, 4 + Utils.Utils.NextInt(0, 5));
                    break;
            }
        }
        if (Utils.Utils.IsTrue(9, 10))
        {
            AddOption(rewardItem, 93, Utils.Utils.IsTrue(1, 2) ? 1 : 3);
        }
        player.AddItem(rewardItem);
        player.Service.SendThongBao("Bạn đã nhận được " + rewardItem.Template.Name);
        return true;
    }

    private static bool UseBoHoaSacMau(Player player)
    {
        if (player.GetCountEmptyBag() < 1)
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống!");
            return false;
        }
        Item? boHoa = player.GetItemInBag(ItemNames.BO_HOA_SAC_MAU);
        if (boHoa is null)
        {
            player.Service.SendThongBao("Không tìm thấy vật phẩm!");
            return false;
        }
        player.RemoveItem(boHoa.IndexUI, 1);
        int randomValue = Utils.Utils.NextInt(100);
        Item rewardItem;
        if (randomValue < 60)
        {
            int caiTrangType = Utils.Utils.NextInt(16);
            if (caiTrangType == 10)
            {
                rewardItem = new Item((short)ItemNames.MANH_CAI_TRANG_2217) { Quantity = 1 };
            }
            else if (caiTrangType < 10)
            {
                rewardItem = CreateCaiTrang(caiTrangType);
            }
            else
            {
                rewardItem = CreateThuCuoi(caiTrangType - 11);
            }
        }
        else if (randomValue < 80)
        {
            rewardItem = new Item((short)ItemNames.MANH_CAI_TRANG_2217) { Quantity = 1 };
        }
        else
        {
            rewardItem = new Item((short)ItemNames.MANH_THU_CUOI) { Quantity = 1 };
        }
        player.AddItem(rewardItem);
        player.Service.SendThongBao("Bạn đã nhận được " + rewardItem.Template.Name);
        return true;
    }

    private static Item CreateCaiTrang(int caiTrangType)
    {
        var caiTrang = new Item((short)ItemNames.CAI_TRANG_2229) { Quantity = 1 };
        switch (caiTrangType)
        {
            case 0:
                AddOption(caiTrang, 77, Utils.Utils.NextInt(30, 37));
                break;
            case 1:
                AddOption(caiTrang, 103, Utils.Utils.NextInt(30, 37));
                break;
            case 2:
                AddOption(caiTrang, 50, Utils.Utils.NextInt(30, 37));
                break;
            case 3:
                AddOption(caiTrang, 50, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 95, Utils.Utils.NextInt(10, 21));
                AddOption(caiTrang, 96, Utils.Utils.NextInt(10, 21));
                break;
            case 4:
                AddOption(caiTrang, 50, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 5, Utils.Utils.NextInt(10, 21));
                break;
            case 5:
                AddOption(caiTrang, 103, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 197, Utils.Utils.NextInt(10, 21));
                break;
            case 6:
                AddOption(caiTrang, 77, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 196, Utils.Utils.NextInt(10, 21));
                break;
            case 7:
                AddOption(caiTrang, 77, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 103, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 50, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 223, 3);
                break;
            case 8:
                AddOption(caiTrang, 77, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 103, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 50, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 224, 3);
                break;
            case 9:
                AddOption(caiTrang, 77, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 103, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 50, Utils.Utils.NextInt(30, 37));
                AddOption(caiTrang, 225, 3);
                break;
        }
        AddDurationOption(caiTrang);
        return caiTrang;
    }

    private static Item CreateThuCuoi(int thuCuoiType)
    {
        var thuCuoi = new Item(2044) { Quantity = 1 };
        switch (thuCuoiType)
        {
            case 0:
                AddOption(thuCuoi, 77, 3 + Utils.Utils.NextInt(4));
                break;
            case 1:
                AddOption(thuCuoi, 103, 3 + Utils.Utils.NextInt(4));
                break;
            case 2:
                AddOption(thuCuoi, 50, 3 + Utils.Utils.NextInt(4));
                break;
            case 3:
                AddOption(thuCuoi, 94, 2 + Utils.Utils.NextInt(5));
                break;
            case 4:
                AddOption(thuCuoi, 77, 3 + Utils.Utils.NextInt(4));
                AddOption(thuCuoi, 103, 3 + Utils.Utils.NextInt(4));
                AddOption(thuCuoi, 50, 3 + Utils.Utils.NextInt(4));
                AddOption(thuCuoi, 95, 10 + Utils.Utils.NextInt(0, 7));
                AddOption(thuCuoi, 96, 10 + Utils.Utils.NextInt(0, 7));
                break;
        }
        AddDurationOption(thuCuoi);
        return thuCuoi;
    }

    private static Item CreateHaoQuang()
    {
        var haoQuang = new Item((short)ItemNames.HAO_QUANG_2230) { Quantity = 1 };
        AddOption(haoQuang, 77, 3);
        AddOption(haoQuang, 103, 3);
        AddOption(haoQuang, 50, 3);
        AddDurationOption(haoQuang);
        return haoQuang;
    }

    private static Item CreateDeoLung(int deoLungType)
    {
        var deoLung = new Item((short)ItemNames.DEO_LUNG_2228) { Quantity = 1 };
        AddOption(deoLung, 77, 10 + Utils.Utils.NextInt(0, 6));
        AddOption(deoLung, 103, 10 + Utils.Utils.NextInt(0, 6));
        AddOption(deoLung, 50, 10 + Utils.Utils.NextInt(0, 6));
        switch (deoLungType)
        {
            case 0:
                AddOption(deoLung, 94, Utils.Utils.NextInt(3, 8));
                break;
            case 1:
                AddOption(deoLung, 108, 5 + Utils.Utils.NextInt(0, 6));
                break;
            case 2:
                AddOption(deoLung, 95, 10 + Utils.Utils.NextInt(0, 6));
                AddOption(deoLung, 96, 10 + Utils.Utils.NextInt(0, 6));
                break;
            case 3:
                AddOption(deoLung, 5, 2 + Utils.Utils.NextInt(3));
                break;
            case 4:
                AddOption(deoLung, 197, 2 + Utils.Utils.NextInt(3));
                break;
            default:
                AddOption(deoLung, 196, 2 + Utils.Utils.NextInt(3));
                break;
        }
        AddDurationOption(deoLung);
        return deoLung;
    }

    private static bool UseManhCaiTrang(Player player)
    {
        Item? manh = player.GetItemInBag(ItemNames.MANH_CAI_TRANG_2217);
        if (manh is null || manh.Quantity < 10)
        {
            player.Service.SendThongBao("Bạn cần có đủ 10 mảnh cải trang để gộp thành cải trang!");
            return false;
        }
        if (player.GetCountEmptyBag() < 1)
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống!");
            return false;
        }
        player.RemoveItem(manh.IndexUI, 10);
        var caiTrang = CreateCaiTrang(Utils.Utils.NextInt(10));
        caiTrang.ItemOptions.RemoveAll(opt => opt.Id == 93);
        player.AddItem(caiTrang);
        player.Service.SendThongBao("Bạn đã nhận được 1 cải trang ngẫu nhiên vĩnh viễn!");
        return true;
    }

    private static bool UseManhThuCuoi(Player player)
    {
        Item? manh = player.GetItemInBag(ItemNames.MANH_THU_CUOI);
        if (manh is null || manh.Quantity < 10)
        {
            player.Service.SendThongBao("Bạn cần có đủ 10 mảnh thú cưỡi để gộp thành thú cưỡi!");
            return false;
        }
        if (player.GetCountEmptyBag() < 1)
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống!");
            return false;
        }
        player.RemoveItem(manh.IndexUI, 10);
        var thuCuoi = CreateThuCuoi(Utils.Utils.NextInt(5));
        thuCuoi.ItemOptions.RemoveAll(opt => opt.Id == 93);
        player.AddItem(thuCuoi);
        player.Service.SendThongBao("Bạn đã nhận được 1 thú cưỡi ngẫu nhiên vĩnh viễn!");
        return true;
    }

    private static bool UseBoHoaSumVay(Player player)
    {
        if (player.GetCountEmptyBag() < 1)
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống!");
            return false;
        }
        Item? boHoa = player.GetItemInBag(ItemNames.BO_HOA_SUM_VAY);
        if (boHoa is null)
        {
            player.Service.SendThongBao("Không tìm thấy vật phẩm!");
            return false;
        }
        player.RemoveItem(boHoa.IndexUI, 1);
        int randomType = Utils.Utils.NextInt(100);
        Item rewardItem;
        if (randomType < 45)
        {
            int foodType = Utils.Utils.NextInt(8);
            rewardItem = new Item((short)(ItemNames.BANH_SEN_HONG + foodType)) { Quantity = 1 };
        }
        else if (randomType < 80)
        {
            rewardItem = CreateDeoLung(Utils.Utils.NextInt(0, 7));
        }
        else
        {
            rewardItem = CreateHaoQuang();
        }
        player.AddItem(rewardItem);
        player.Service.SendThongBao("Bạn đã nhận được " + rewardItem.Template.Name);
        return true;
    }

    private static bool UseManhDeoLung(Player player)
    {
        Item? manh = player.GetItemInBag(ItemNames.MANH_DEO_LUNG);
        if (manh is null || manh.Quantity < 10)
        {
            player.Service.SendThongBao("Bạn cần có đủ 10 mảnh đeo lưng để gộp thành đeo lưng!");
            return false;
        }
        if (player.GetCountEmptyBag() < 1)
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống!");
            return false;
        }
        player.RemoveItem(manh.IndexUI, 10);
        var deoLung = CreateDeoLung(Utils.Utils.NextInt(0, 6));
        deoLung.ItemOptions.RemoveAll(opt => opt.Id == 93);
        player.AddItem(deoLung);
        player.Service.SendThongBao("Bạn đã nhận được 1 đeo lưng ngẫu nhiên vĩnh viễn!");
        return true;
    }

    private static bool UseHopMuBeBa(Player player, Item item)
    {
        if (item.Template.Id != ItemNames.HOP_MU_BE_BA)
        {
            return false;
        }
        if (player.GetCountEmptyBag() < 1)
        {
            player.Service.SendThongBao("Hành trang không đủ chỗ trống!");
            return false;
        }
        player.RemoveItem(item.IndexUI, 1);
        var rewardItem = CreateRandomPet();
        player.AddItem(rewardItem);
        player.Service.SendThongBao("Bạn đã nhận được " + rewardItem.Template.Name);
        return true;
    }

    private static Item CreateRandomPet()
    {
        int petType = Utils.Utils.NextInt(7);
        Item pet;
        switch (petType)
        {
            case 0:
                pet = new Item((short)ItemNames.PET_BUNNY_BABY) { Quantity = 1 };
                AddOption(pet, 77, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 103, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 50, 2 + Utils.Utils.NextInt(8));
                break;
            case 1:
                pet = new Item((short)ItemNames.PET_BABY_RONG_XANH) { Quantity = 1 };
                AddOption(pet, 77, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 103, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 50, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 14, 2 + Utils.Utils.NextInt(8));
                break;
            case 2:
                pet = new Item((short)ItemNames.PET_PANDA_CHAN_1) { Quantity = 1 };
                AddOption(pet, 77, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 103, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 50, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 108, 2 + Utils.Utils.NextInt(8));
                break;
            case 3:
                pet = new Item((short)ItemNames.PET_PANDA_CHAN_2) { Quantity = 1 };
                AddOption(pet, 77, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 103, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 50, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 95, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 96, 2 + Utils.Utils.NextInt(8));
                break;
            case 4:
                pet = new Item((short)ItemNames.PET_BUNNY_BABY_SECRET) { Quantity = 1 };
                AddOption(pet, 77, 2 + Utils.Utils.NextInt(10));
                AddOption(pet, 103, 2 + Utils.Utils.NextInt(10));
                AddOption(pet, 50, 2 + Utils.Utils.NextInt(10));
                AddOption(pet, 5, 2 + Utils.Utils.NextInt(10));
                break;
            case 5:
                pet = new Item((short)ItemNames.PET_BEARCHU_SECRET) { Quantity = 1 };
                AddOption(pet, 77, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 103, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 50, 2 + Utils.Utils.NextInt(8));
                break;
            default:
                pet = new Item((short)ItemNames.PET_BABY_RONG_XANH_SECRET) { Quantity = 1 };
                AddOption(pet, 77, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 103, 2 + Utils.Utils.NextInt(8));
                AddOption(pet, 50, 2 + Utils.Utils.NextInt(8));
                break;
        }
        return pet;
    }

    private static void AddDurationOption(Item item)
    {
        if (Utils.Utils.IsTrue(9, 10))
        {
            AddOption(item, 93, Utils.Utils.IsTrue(1, 2) ? 1 : 3);
        }
    }

    private static void AddOption(Item item, int id, int param)
    {
        item.ItemOptions.Add(new ItemOption(id, param));
    }
}
