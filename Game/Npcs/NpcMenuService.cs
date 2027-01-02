// ============================================================================
// Tệp: NpcMenuService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý hội thoại, menu và xác nhận của NPC, menu người chơi, cây đậu
//            thần cùng các thao tác đi kèm (dịch chuyển, cửa hàng, rút thỏi vàng).
// ============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combining;
using NgocRongHoanKy.Game.Events;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Minigames;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Rankings;
using NgocRongHoanKy.Game.Shops;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.Tasks;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Npcs;

/// <summary>Dữ liệu hiển thị cây đậu thần gửi tới máy khách.</summary>
public sealed class MagicTreeView
{
    public short Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public short X { get; set; }
    public short Y { get; set; }
    public byte Level { get; set; }
    public short CurrPeas { get; set; }
    public short MaxPeas { get; set; }
    public int Seconds { get; set; }
    public bool IsUpgrade { get; set; }
    public IReadOnlyList<MenuEntry>? Menus { get; set; }
}

/// <summary>Trạng thái đang học sách kỹ năng của nhân vật.</summary>
public sealed class StudyingState
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("level")] public int Level { get; set; }
    [JsonPropertyName("studyTime")] public long StudyTime { get; set; }
}

/// <summary>Tập hợp xử lý menu NPC, menu người chơi và cây đậu thần.</summary>
public static class NpcMenuService
{
    public static readonly long[] TreeTimeUpgrade = { 0L, 600000L, 6000000L, 58920000L, 597600000L, 1202400000L, 2592000000L, 4752000000L, 5961600000L, 8640000000L };
    public static readonly int[] TreeGoldUpgrade = { 0, 5000, 10000, 100000, 1000000, 10000000, 20000000, 50000000, 100000000, 300000000 };
    public static readonly int[] TreePeanId = { 0, 13, 60, 61, 62, 63, 64, 65, 352, 523, 595 };
    public static readonly int[][] TreePosition = { new[] { 378, 336 }, new[] { 200, 336 }, new[] { 300, 336 } };
    public static readonly string[] TreeNames =
    {
        "Đậu thần cấp 1", "Đậu thần cấp 2", "Đậu thần cấp 3", "Đậu thần cấp 4", "Đậu thần cấp 5",
        "Đậu thần cấp 6", "Đậu thần cấp 7", "Đậu thần cấp 8", "Đậu thần cấp 9", "Đậu thần cấp 10"
    };
    public static readonly int[][] TreeIcon =
    {
        new[] { 84, 85, 86, 87, 88, 89, 90, 90, 90, 90 },
        new[] { 371, 372, 373, 374, 375, 376, 377, 377, 377, 377 },
        new[] { 378, 379, 380, 381, 382, 383, 384, 384, 384, 384 }
    };

    private static readonly int[] TravelMaps =
    {
        MapNames.TRAM_TAU_VU_TRU, MapNames.TRAM_TAU_VU_TRU_2, MapNames.TRAM_TAU_VU_TRU_3,
        MapNames.SIEU_THI, MapNames.THUNG_LUNG_NAPPA, MapNames.RUNG_BANG,
        MapNames.THANH_PHO_VEGETA, MapNames.DAO_KAME
    };

    /// <summary>Mở menu tương ứng với NPC mà người chơi vừa bấm vào.</summary>
    public static void OpenUIMenu(Player? player, short npcId)
    {
        if (player is null)
        {
            return;
        }
        player.Menus.Clear();
        player.CurrentShop = null;
        if (player.IsDead() || player.IsTrading)
        {
            return;
        }
        int mapId = player.Zone?.MapId ?? player.MapId;
        NpcPlacement? npc = player.FindNpcPlacement(npcId);
        bool specialNpc = npcId == NpcNames.LY_TIEU_NUONG || npcId == NpcNames.GOKU_SAO_VANG;
        if (npc is null && !specialNpc)
        {
            return;
        }
        if (npc is not null && TaskService.IsTaskNpc(player, npcId) && TaskService.TaskTalk(player, npc))
        {
            return;
        }
        short npcTemplateId = npc?.TemplateId ?? npcId;
        short avatar = npc?.Avatar ?? 0;
        Service service = player.Service;
        switch (npcId)
        {
            case NpcNames.XE_NUOC_MIA:
                Confirm(player, npcTemplateId, "Bạn muốn ghép loại nào?", avatar,
                    (1175, "Ghép ly\nSize M", null),
                    (1176, "Ghép ly\nSize XXL", null));
                break;
            case NpcNames.LUA_THAN:
                Confirm(player, npcTemplateId, "Ngươi muốn chế tạo đuốc nào?", avatar,
                    (1205, "Đuốc Lễ\nHội Bạc", null),
                    (1206, "Đuốc Lễ\nHội Vàng", null));
                break;
            case NpcNames.DAISHINKAN:
                if (mapId == 181)
                {
                    AddMenu(player, 1164, "Về Đảo Kame");
                }
                else
                {
                    AddMenu(player, 1161, "Hành Tinh Bill");
                    int serverId = DragonBallServer.Current?.Config?.Server?.Id ?? 1;
                    if (serverId == 1)
                    {
                        AddMenu(player, 1193, "TOP Sử dụng Đuốc bạc");
                        AddMenu(player, 1195, "TOP sử dụng Đuốc vàng");
                    }
                    if (serverId == 2)
                    {
                        AddMenu(player, 605, "Top 100\nSức mạnh");
                        AddMenu(player, 1169, "Top 100\nNhiệm vụ");
                        AddMenu(player, 1173, "Top 100\nTiêu thỏi vàng");
                        AddMenu(player, 1174, "Top 100\nĐệ tử");
                    }
                    AddMenu(player, 1201, "Di chuyển\ntới Map\nThiên tử");
                }
                SendConfirm(player, npcTemplateId, "Ta có thể giúp gì cho ngươi? \n ", avatar);
                break;
            case NpcNames.RUONG_DO_HE_THONG:
            case NpcNames.TORIBOT:
                Confirm(player, npcTemplateId, "Ta có thể giúp gì cho ngươi? ", avatar,
                    (421, "Nhập Code tại đây", null),
                    (1165, "Nhận quà giftCode", null));
                break;
            case NpcNames.BUNMA_TET:
                if (player.Session?.User is not null && player.Session.User.Activated == 0)
                {
                    service.DialogMessage("Bạn cần kích hoạt thành viên để sử dụng tính năng này");
                    return;
                }
                Confirm(player, npcTemplateId, "Ta có thể giúp gì cho ngươi? \n ", avatar,
                    (1110, "Shop\nĐặc Biệt", null));
                break;
            case NpcNames.ONG_GOHAN:
            case NpcNames.ONG_PARAGUS:
            case NpcNames.ONG_MOORI:
                AddMenu(player, 6868, "Rút\nThỏi Vàng");
                if ((DragonBallServer.Current?.Config?.Server?.Id ?? 1) == 2)
                {
                    AddMenu(player, 6869, "Nhận\nđệ tử");
                }
                AddMenu(player, 6871, "Nhập\nGiftcode");
                AddMenu(player, 6870, "Nhận\nngọc xanh");
                SendConfirm(player, npcTemplateId, "Con muốn ta giúp gì ", avatar);
                break;
            case NpcNames.RUONG_DO:
                service.SetItemBox();
                service.ShowBox(false);
                break;
            case NpcNames.DAU_THAN:
                OpenTreeMenu(player);
                break;
            case NpcNames.RONG_1_SAO:
            case NpcNames.RONG_2_SAO:
            case NpcNames.RONG_3_SAO:
            case NpcNames.RONG_4_SAO:
            case NpcNames.RONG_5_SAO:
            case NpcNames.RONG_6_SAO:
            case NpcNames.RONG_7_SAO:
                if (player.Zone?.Map?.IsBlackDragonBall() == true && player.ItemLoot is not null)
                {
                    AddMenu(player, CommandMenu.BLACK_DRAGONBALL_PHU, "Phù hộ");
                }
                AddMenu(player, CommandMenu.CANCEL, "Từ chối");
                SendConfirm(player, npcTemplateId, "Ta có thể giúp gì cho ngươi?", avatar);
                break;
            case NpcNames.CUA_HANG_KY_GUI:
                if (player.Session?.User is not null && player.Session.User.Activated != 1)
                {
                    service.SendThongBao("Bạn cần kích hoạt để sử dụng tính năng này");
                    return;
                }
                Confirm(player, npcTemplateId,
                    "Cửa hàng chúng tôi chuyên mua bán hàng hiệu, hàng độc, cám ơn bạn đã ghé thăm.", avatar,
                    (CommandMenu.CONSIGNMENT_GUIDE, "Hướng\ndẫn\nthêm", null),
                    (CommandMenu.CONSIGNMENT, "Mua bán\nKý gửi", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
                break;
            case NpcNames.BUNMA:
            case NpcNames.DENDE:
            case NpcNames.APPULE:
                Confirm(player, npcTemplateId, "Cậu cần trang bị cứ đến chỗ tôi nhé", avatar,
                    (CommandMenu.STORE, "Cửa hàng", null));
                break;
            case NpcNames.DR_BRIEF:
                OpenDrBriefMenu(player, mapId, npcTemplateId, avatar);
                break;
            case NpcNames.CARGO:
                AddMenu(player, CommandMenu.TELEPORT_TRAI_DAT, "Đến\nTrái đất");
                AddMenu(player, CommandMenu.TELEPORT_XAYDA, "Đến\nXayda");
                if (player.CheckCanEnter(MapNames.SIEU_THI))
                {
                    AddMenu(player, CommandMenu.TELEPORT_SIEU_THI, "Siêu thị");
                }
                SendConfirm(player, npcTemplateId,
                    "Tàu vũ trụ Namếc tuy cũ nhưng tốc độ không hề kém bất kỳ loại tàu nào khác. Cậu muốn đi đâu?",
                    avatar);
                break;
            case NpcNames.CUI:
                OpenCuiMenu(player, mapId, npcTemplateId, avatar);
                break;
            case NpcNames.QUY_LAO_KAME:
                AddMenu(player, 1170, "Di chuyển tới Bãi Biển");
                AddMenu(player, 1191, "Di chuyển tới Map Đệ tử");
                AddMenu(player, 605, "Top 100\nSức mạnh");
                if (player.ClanRef is not null || player.ClanId > 0)
                {
                    AddMenu(player, 536, "Bang hội");
                    AddMenu(player, 606, "Kho báu\ndưới biển");
                }
                AddMenu(player, 535, "Nói chuyện");
                if ((DragonBallServer.Current?.Config?.Server?.Id ?? 1) == 1)
                {
                    AddMenu(player, 1234, "Đổi cá");
                }
                SendConfirm(player, npcTemplateId, "Cần ta giúp gì không?", avatar);
                break;
            case NpcNames.TRUONG_LAO_GURU:
                if (player.Gender != 1)
                {
                    service.SendOpenUISay(npcTemplateId,
                        "Con hãy về hành tinh mình để học tập, ta chỉ dạy cho dân tộc Namếc", avatar);
                    return;
                }
                Master(player, npc!);
                break;
            case NpcNames.VUA_VEGETA:
                if (player.Gender != 2)
                {
                    service.SendOpenUISay(npcTemplateId,
                        "Ngươi hãy cút về hành tinh của ngươi, ta chỉ dạy cho người Xayda", avatar);
                    return;
                }
                Master(player, npc!);
                break;
            case NpcNames.URON:
                OpenShop(player, ShopService.GetShop(16), npcTemplateId);
                break;
            case NpcNames.PANCHY:
                Confirm(player, npcTemplateId,
                    "Chào cưng, tôi là Panchy\nTôi có thể giúp gì cho cưng?", avatar,
                    (617, "Cửa hàng", null));
                break;
            case NpcNames.BO_MONG:
                if (DragonBallServer.Current?.Config.Game.Features.NpcBoMong == false)
                {
                    service.DialogMessage("Tính năng đang được phát triển. vui lòng quay lại sau");
                    break;
                }
                BoMongService.OpenMenu(player, npcTemplateId, avatar);
                break;
            case NpcNames.THAN_MEO_KARIN:
                OpenKarinMenu(player, npcTemplateId, avatar);
                break;
            case NpcNames.THUONG_DE:
                Confirm(player, npcTemplateId, "Chơi vòng quay may mắn không con", avatar,
                    (520, "Vòng quay\nMay mắn", null),
                    (10045, "Đến Kaio", null));
                break;
            case NpcNames.THAN_VU_TRU:
                Confirm(player, npcTemplateId, "Con tìm ta có việc gì?", avatar,
                    (10048, "Về\nthần điện", null));
                break;
            case NpcNames.BA_HAT_MIT:
                OpenBaHatMitMenu(player, mapId, npcTemplateId, avatar);
                break;
            case NpcNames.DUONG_TANG:
                if (mapId == MapNames.LANG_ARU)
                {
                    Confirm(player, npcTemplateId,
                        "A mi phò phò, thí chủ hãy giúp giải cứu đồ đệ của bần tăng đang bị phong ấn tại ngũ hành sơn.",
                        avatar,
                        (10022, "Đồng ý", null),
                        (CommandMenu.CANCEL, "Từ chối", null));
                }
                else
                {
                    Confirm(player, npcTemplateId,
                        "A mi phò phò, thí chủ hãy giúp giải cứu đồ đệ của bần tăng đang bị phong ấn tại ngũ hành sơn.",
                        avatar,
                        (10024, "Về\nLàng Aru", null));
                }
                break;
            case NpcNames.NGO_KHONG:
                service.DialogMessage("Chức năng đang được phát triển.");
                break;
            case NpcNames.RONG_OMEGA:
                AddMenu(player, CommandMenu.BLACK_DRAGONBALL_GUIDE, "Hướng\ndẫn\nthêm");
                ClanInfo? omegaClan = player.ClanRef
                    ?? (player.ClanId >= 0 ? ClanService.FindClanById(player.ClanId) : null);
                if (omegaClan is not null)
                {
                    ClanMemberInfo? omegaMember = omegaClan.GetMember(player.Id);
                    if (BlackDragonBallService.GetNumberOfRewardsCanReceive(omegaMember) > 0)
                    {
                        AddMenu(player, CommandMenu.BLACK_DRAGONBALL_REWARD, "Nhận\nthưởng");
                    }
                }
                string omegaText = "Ta có thể làm gì giúp ngươi?";
                if (BlackDragonBallExpansion.IsActive)
                {
                    omegaText = "Đường đến với ngọc rồng sao đen đã mở, ngươi có muốn tham gia không?";
                    AddMenu(player, CommandMenu.BLACK_DRAGONBALL_JOIN, "Tham gia");
                }
                AddMenu(player, CommandMenu.CANCEL, "Từ chối");
                SendConfirm(player, npcTemplateId, omegaText, avatar);
                break;
            case NpcNames.GHI_DANH:
                OpenGhiDanhMenu(player, mapId, npcTemplateId, avatar);
                break;
            case NpcNames.TRONG_TAI:
                OpenTrongTaiMenu(player, mapId, npcTemplateId, avatar);
                break;
            case NpcNames.LINH_CANH:
                BarrackService.OpenLinhCanhMenu(player, npcTemplateId, avatar);
                break;
            case NpcNames.DOC_NHAN:
                BarrackService.OpenDocNhanMenu(player, npcTemplateId, avatar);
                break;
            case NpcNames.BUNMA_2:
                if (mapId != MapNames.SAN_SAU_SIEU_THI)
                {
                    Confirm(player, npcTemplateId,
                        "Cảm ơn bạn đã đến đây để giúp chúng tôi", avatar,
                        (544, "Kể truyện", null),
                        (543, "Cửa\nhàng", null));
                }
                else
                {
                    Confirm(player, npcTemplateId, "Bạn cần giúp gì", avatar,
                        (1184, "Cửa\nhàng", null),
                        (CommandMenu.CANCEL, "Từ chối", null));
                }
                break;
            case NpcNames.CA_LICH:
                OpenCaLichMenu(player, mapId, npcTemplateId, avatar);
                break;
            case NpcNames.SANTA:
                Confirm(player, npcTemplateId,
                    "Xin chào,ta có một số vật phẩm đặc biệt cậu có muốn xem không?", avatar,
                    (CommandMenu.STORE, "Cửa hàng", null),
                    (CommandMenu.TIEM_HOT_TOC, "Tiệm\nHớt tóc", null));
                break;
            case NpcNames.QUOC_VUONG:
                Confirm(player, npcTemplateId,
                    "Con muốn nâng giới hạn sức mạnh\ncho bản thân hay đệ tử?", avatar,
                    (500, "Bản thân", null),
                    (501, "Đệ tử", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
                break;
            case NpcNames.OSIN:
                OpenOsinMenu(player, mapId, npcTemplateId, avatar);
                break;
            case NpcNames.KIBIT:
                if (BabidiService.IsBabidiMap(mapId))
                {
                    if (player.Flag != 9)
                    {
                        service.AddBigMessage(avatar, "Ngươi hãy về phe của mình mà thể hiện", 0, null, null);
                        return;
                    }
                    AddMenu(player, 458, "Về nhà");
                }
                AddMenu(player, CommandMenu.CANCEL, "Từ chối");
                SendConfirm(player, npcTemplateId, "Ta có thể giúp gì ngươi ?", avatar);
                break;
            case NpcNames.BABIDAY:
                if (player.Flag == 9)
                {
                    service.AddBigMessage(4388, "Ngươi hãy về phe của mình mà thể hiện", 0, null, null);
                    return;
                }
                AddMenu(player, 1133, "Phù Hộ");
                AddMenu(player, 456, "Hướng\ndẫn\nthêm");
                int babidiFloor = BabidiService.GetFloor(player);
                bool babidiAdmin = player.Session?.User?.Role == 1;
                if ((player.AccumulatedPoint?.IsMaxPoint() == true && babidiFloor + 1 < BabidiService.Maps.Count) || babidiAdmin)
                {
                    AddMenu(player, 459, "Xuống\nTầngdưới");
                }
                AddMenu(player, 458, "Về nhà");
                SendConfirm(player, npcTemplateId,
                    "Khi nhận buff bạn sẽ tăng lượng sát thương lên 10% vào người và quái trong khu \b" +
                    "Bọn Kaiô do con nhóc Ôsin cầm đầu đã có mặt tại đây..Hãy chuẩn bị\b" +
                    "'Tiếp khách' nhé!\nTa có thể Phù hộ để ngươi có để đánh tới 10% HP với giá 2 thỏi vàng",
                    avatar);
                break;
            case NpcNames.MR_POPO:
                Confirm(player, npcTemplateId, "Bạn muốn làm gì", avatar,
                    (1190, "Cửa hàng\nbùa 10p", null),
                    (458, "Về nhà", null));
                break;
            case NpcNames.TAPION:
                if (mapId == 126)
                {
                    Confirm(player, npcTemplateId,
                        "Bạn có thể phù hộ với giá 2 thỏi vàng\n" +
                        "Khi phù hộ bạn có thể đánh được 2% hp và tăng tỉ lệ nhặt trứng bư\n" +
                        "Tôi sẽ đưa bạn về", avatar,
                        (1108, "Phù Hộ", null),
                        (1104, "Rời khỏi đây", null),
                        (CommandMenu.CANCEL, "Từ chối", null));
                }
                else
                {
                    Confirm(player, npcTemplateId,
                        "Ác quỷ truyền thuyết Hirudegarn\n" +
                        "đã thoát khỏi phong ấn ngàn năm\n" +
                        "Hãy giúp tôi chế ngự nó?", avatar,
                        (1104, "OK", null),
                        (CommandMenu.CANCEL, "Từ chối", null));
                }
                break;
            case NpcNames.LY_TIEU_NUONG:
                Confirm(player, 54, "Con muốn làm gì?", 3049,
                    (1183, "Cửa hàng tích điểm", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
                break;
            case NpcNames.GOKU_SAO_VANG:
                Confirm(player, 75,
                    "Ghép chữ QUOCKHANH + 500tr vàng -> 1 Hộp quà thường\nGhép chữ QUOCKHANH29 + 3 tỷ vàng -> 1 Hộp quà Cao Cấp",
                    75,
                    (1401, "Ghép\nQUOCKHANH", null),
                    (1402, "Ghép\nQUOCKHANH\n29", null),
                    (1403, "TOP Hộp quà thường", null),
                    (1404, "TOP Hộp quà VIP", null),
                    (1405, "TOP Hộp quà Đặc biệt", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
                break;
            case NpcNames.WHIS:
                if (mapId == 154)
                {
                    Confirm(player, npcTemplateId, "Khiêu chiến với ta sao ?", avatar,
                        (1150, "Khiêu chiến\n Lv." + player.Info.Level, null),
                        (1151, "BXH", null),
                        (1167, "BXH Lần trước", null),
                        (1162, "Shop hỗ trợ", null),
                        (1166, "Phần thưởng\nkhiêu chiến", null));
                }
                else
                {
                    service.DialogMessage("Chức năng đang được phát triển.");
                }
                break;
            case NpcNames.BILL:
                Confirm(player, npcTemplateId,
                    "Cửa hàng hủy diệt\nNgươi sẽ cần x99 đồ ăn và 1 món đồ thần linh tương ứng để có thể mua đồ hủy diệt",
                    avatar,
                    (625, "Cửa hàng\n Hủy Diệt", null));
                break;
            case NpcNames.NOI_BANH:
                service.DialogMessage("Chức năng đang được phát triển.");
                break;
            case NpcNames.QUA_TRUNG:
                if (player.MabuEgg is not null)
                {
                    MabuEggService.Send(player);
                    player.Menus.Clear();
                    if (player.MabuEgg.GetSecondDone() <= 0)
                    {
                        player.Menus.Add(new MenuEntry(1185, "Nở trứng", null));
                    }
                    player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Từ chối", null));
                    player.Service.SendOpenUIConfirm(npcTemplateId,
                        "Trứng sẽ được mở trong " + player.MabuEgg.GetSecondDone() + " giây nữa",
                        avatar,
                        player.Menus.Select(m => m.Title).ToArray());
                }
                break;
            default:
                service.DialogMessage("Chức năng đang được phát triển.");
                break;
        }
    }

    private static void OpenDrBriefMenu(Player player, int mapId, short npcTemplateId, short avatar)
    {
        string text = "Tàu Vũ Trụ của ta có thể đưa cậu đến hành tinh khác chỉ trong 3 giây. Cậu muốn đi đâu?";
        if (mapId == MapNames.TRAM_TAU_VU_TRU)
        {
            AddMenu(player, CommandMenu.TELEPORT_NAMEC, "Đến\nNamếc");
            AddMenu(player, CommandMenu.TELEPORT_XAYDA, "Đến\nXayda");
            if (player.CheckCanEnter(MapNames.SIEU_THI))
            {
                AddMenu(player, CommandMenu.TELEPORT_SIEU_THI, "Siêu thị");
            }
        }
        else if (mapId == MapNames.SIEU_THI)
        {
            if (player.Gender == 0)
            {
                AddMenu(player, CommandMenu.TELEPORT_TRAI_DAT, "Đến\nTrái đất");
            }
            else if (player.Gender == 1)
            {
                AddMenu(player, CommandMenu.TELEPORT_NAMEC, "Đến\nNamếc");
            }
            else if (player.Gender == 2)
            {
                AddMenu(player, CommandMenu.TELEPORT_XAYDA, "Đến\nXayda");
            }
        }
        else if (mapId == MapNames.LANH_DIA_BANG_HOI)
        {
            ClanInfo? clan = player.ClanRef;
            if (clan is not null)
            {
                ClanMemberInfo? member = clan.GetMember(player.Id);
                if (member is not null)
                {
                    if (member.Role == 0)
                    {
                        AddMenu(player, CommandMenu.CLAN_FUNCTION, "Chức năng\nbang hội");
                    }
                    AddMenu(player, CommandMenu.CLAN_TASK, "Nhiệm vụ\nBang");
                }
            }
            AddMenu(player, CommandMenu.TELEPORT_DAO_KAME, "Đảo Kame");
            AddMenu(player, CommandMenu.CANCEL, "Từ chối");
            text = "Tôi có thể giúp gì cho bang hội của bạn ?";
        }
        SendConfirm(player, npcTemplateId, text, avatar);
    }

    private static void OpenCuiMenu(Player player, int mapId, short npcTemplateId, short avatar)
    {
        if (mapId == MapNames.TRAM_TAU_VU_TRU_3)
        {
            AddMenu(player, CommandMenu.TELEPORT_TRAI_DAT, "Đến\nTrái đất");
            AddMenu(player, CommandMenu.TELEPORT_NAMEC, "Đến\nNamếc");
            if (player.CheckCanEnter(MapNames.SIEU_THI))
            {
                AddMenu(player, CommandMenu.TELEPORT_SIEU_THI, "Siêu thị");
            }
            SendConfirm(player, npcTemplateId,
                "Tàu vũ trụ Xayda sử dụng công nghệ mới nhất, có thể đưa ngươi đi bất kỳ đâu, chỉ cần trả tiền là được.",
                avatar);
        }
        else if (mapId == MapNames.THANH_PHO_VEGETA)
        {
            if (player.CheckCanEnter(MapNames.RUNG_BANG))
            {
                AddMenu(player, CommandMenu.TELEPORT_COLD, "Đến Cold");
            }
            if (player.CheckCanEnter(MapNames.THUNG_LUNG_NAPPA))
            {
                AddMenu(player, CommandMenu.TELEPORT_NAPPA, "Đến\nNappa");
            }
            AddMenu(player, CommandMenu.CANCEL, "Từ chối");
            SendConfirm(player, npcTemplateId,
                "Đội quân của Fide đang ở Thung lũng Nappa, ta sẽ đưa ngươi đến đó", avatar);
        }
        else if (mapId == MapNames.THUNG_LUNG_NAPPA)
        {
            Confirm(player, npcTemplateId, "Ngươi muốn về Thành Phố Vegeta", avatar,
                (CommandMenu.TELEPORT_VEGETA, "Đồng ý", null),
                (CommandMenu.CANCEL, "Từ chối", null));
        }
    }

    private static void OpenKarinMenu(Player player, short npcTemplateId, short avatar)
    {
        Service service = player.Service;
        if (player.TypeTrainning == 0)
        {
            Confirm(player, npcTemplateId,
                "Muốn chiến thắng Tàu Pảy Pảy phải đánh bại được ta đã", avatar,
                (400, "Đăng ký\ntập\ntự động", null),
                (402, "Tập luyện\nvới\nThần Mèo", null),
                (403, "Thách đấu\nThần Mèo", null));
        }
        else if (player.TypeTrainning == 1)
        {
            Confirm(player, npcTemplateId,
                "Từ bây giờ Yajirô sẽ tập luyện cùng ngươi. Yajirô đã từng lên đây tập luyện và bây giờ hắn mạnh hơn ta đấy",
                avatar,
                (400, "Đăng ký\ntập\ntự động", null),
                (404, "Tập luyện\nvới\nYajirô", null),
                (405, "Thách đấu\nYajirô", null));
        }
        else
        {
            Confirm(player, npcTemplateId,
                "Con hãy bay theo cây Gậy Như Ý trên đỉnh tháp để đến Thần Điện gặp Thượng đế\nCon rất xứng đáng làm đồ đệ ông ấy",
                avatar,
                (402, "Tập luyện\nvới\nThần Mèo", null),
                (404, "Tập luyện\nvới\nYajirô", null));
        }
    }

    private static void OpenBaHatMitMenu(Player player, int mapId, short npcTemplateId, short avatar)
    {
        if (mapId is 42 or 43 or 44 or 84)
        {
            Confirm(player, npcTemplateId, "Ngươi tìm ta có việc gì ?", avatar,
                (CommandMenu.STORE_BUA, "Cửa hàng\nBùa", null),
                (CommandMenu.UPGRADE_ITEM, "Nâng cấp\nvật phẩm", null),
                (CommandMenu.NHAP_NGOC_RONG, "Nhập Ngọc\nRồng", null),
                (CommandMenu.MO_CHI_SO_PORATA2, "Mở chỉ số\nBông tai\nPorate cấp 2", null),
                (CommandMenu.NANG_CAP_PORATA, "Nâng cấp\nBông tai\nPorata", null),
                (CommandMenu.NANG_CAP_PORATA3, "Nâng cấp\nBông tai\nPorata C3", null),
                (CommandMenu.MO_CHI_SO_PORATA3, "Mở chỉ số\nBông tai\nPorate cấp 3", null));
        }
        else if (mapId == MapNames.SAN_SAU_SIEU_THI)
        {
            Confirm(player, npcTemplateId, "Ngươi tìm ta có việc gì ?", avatar,
                (2910, "Ấp trứng linh thú", null),
                (2911, "Nâng cấp linh thú", null),
                (2912, "Nâng bậc linh thú", null),
                (2913, "Nâng chỉ số linh thú", null),
                (2914, "Xóa chỉ số linh thú", null));
        }
        else if (mapId == MapNames.THIEN_TU)
        {
            Confirm(player, npcTemplateId, "Ngươi tìm ta có việc gì ?", avatar,
                (2922, "Cửa Hàng", null),
                (2923, "Nâng cấp Chân thiên tử", null),
                (2924, "Đổi chân thiên tử", null),
                (458, "Về nhà", null));
        }
        else
        {
            Confirm(player, npcTemplateId, "Ngươi tìm ta có việc gì ?", avatar,
                (CommandMenu.EP_SAO_TRANG_BI, "Ép sao\ntrang bị", null),
                (1001, "Pha lê\nhóa trang bị", null),
                (1003, "Nâng Cấp\nKích Hoạt", null),
                (2908, "Capsule\nVIP PRO", null),
                (2909, "Mở chỉ số\nCapsule", null));
        }
    }

    private static void OpenOsinMenu(Player player, int mapId, short npcTemplateId, short avatar)
    {
        if (mapId is 0 or 7 or 14)
        {
            int[] milestones = OsinCheckInService.Milestones;
            bool doubleBuffPromotion = DragonBallServer.Current?.Config?.Server?.Id == 2;
            string text =
                "Sự kiện: Điểm Danh Nhận Quà Tại NPC Ôsin\n" +
                "- Hướng dẫn: Đến gặp NPC Ôsin tại 3 làng để 'Điểm danh'. Số người điểm danh càng đông, quà càng lớn.\n" +
                "- Các mốc phần thưởng:\n" +
                $"  + Mốc {milestones[5]} người: 500 triệu vàng\n" +
                $"  + Mốc {milestones[4]} người: 500 triệu vàng\n" +
                $"  + Mốc {milestones[3]} người: x3 Vệ tinh ngẫu nhiên.\n" +
                $"  + Mốc {milestones[2]} người: 1 tỷ vàng{(doubleBuffPromotion ? " và x2 TNSM cho các người điểm danh 1 ngày" : string.Empty)}\n" +
                $"  + Mốc {milestones[1]} người:1 Item cấp 2 ngẫu nhiên và x2 TNSM cho các người điểm danh 1 ngày\n" +
                $"  + Mốc {milestones[0]} người: 5 Thỏi vàng.\n" +
                "- Lưu ý quan trọng: Phải tham gia 'Điểm danh' mới có thể 'Nhận quà'.\n" +
                "- Số người đã điểm danh: " + OsinCheckInService.GetTotalTodayCheckIns();
            Confirm(player, npcTemplateId, text, avatar,
                (CommandMenu.OSIN_CHECKIN, "Điểm danh", null),
                (1182, "Tới Vùng đất ma", null),
                (1194, "Tới Băng đảo vĩnh hằng", null));
        }
        else if (mapId == 127)
        {
            Confirm(player, npcTemplateId,
                "Tôi có thể phù hộ cho bạn với 2 thỏi vàng\n" +
                "Sau khi phù hộ bạn sẽ được tăng 5tr HP,MP 100K SD\n" +
                "Ngoài ra tôi có thể đưa bạn ra khỏi đây", avatar,
                (1109, "Phù hộ", null),
                (585, "Rời khỏi đây", null),
                (CommandMenu.CANCEL, "Từ chối", null));
        }
        else if (mapId == 52)
        {
            int hour = DateTime.Now.Hour;
            if (hour == 12)
            {
                Confirm(player, npcTemplateId,
                    "Bây giờ tôi bí mật..\n" +
                    "đuổi theo 2 tên đồ tể..\n" +
                    "Quý vị nào muốn đi theo thì xin mời !", avatar,
                    (455, "OK", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
            }
            else if (hour == 14)
            {
                Confirm(player, npcTemplateId,
                    "Bây giờ tôi bí mật..\n" +
                    "đuổi theo 2 tên đồ tể..\n" +
                    "Quý vị nào muốn đi theo thì xin mời !", avatar,
                    (457, "OK", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
            }
            else
            {
                Confirm(player, npcTemplateId,
                    "Vào lúc 12h tôi bí mật..\n" +
                    "đuổi theo 2 tên đồ tể..\n" +
                    "Quý vị nào muốn đi theo thì xin mời !", avatar,
                    (CommandMenu.CANCEL, "OK", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
            }
        }
        else
        {
            AddMenu(player, 1133, "Phù Hộ");
            if (player.Flag != 9)
            {
                player.Service.AddBigMessage(avatar, "Ngươi hãy về phe của mình mà thể hiện", 0, null, null);
                return;
            }
            AddMenu(player, 456, "Hướng\ndẫn\nthêm");
            int floor = BabidiService.GetFloor(player);
            bool isAdmin = player.Session?.User?.Role == 1;
            if ((player.AccumulatedPoint?.IsMaxPoint() == true && floor + 1 < BabidiService.Maps.Count) || isAdmin)
            {
                AddMenu(player, 459, "Xuống\nTầngdưới");
            }
            SendConfirm(player, npcTemplateId,
                "Đừng vội xem thường Babiđây, ngay đến cha hắn là thần ma đạo sĩ Bibiđây khi còn sống cũng phải sợ hắn đấy!\n" +
                "Ta có thể Phù hộ để ngươi có để đánh tới 10% HP với giá 2 thỏi vàng",
                avatar);
        }
    }

    private static void OpenGhiDanhMenu(Player player, int mapId, short npcTemplateId, short avatar)
    {
        if (mapId == MapNames.DAI_HOI_VO_THUAT || mapId is 0 or 7 or 14)
        {
            Confirm(player, npcTemplateId, string.Empty, avatar,
                (586, "Giải\nSiêu Hạng", null),
                (581, "Đại Hội\nVõ Thuật\nLần thứ\n23", null));
        }
        else if (mapId == MapNames.DAI_HOI_VO_THUAT_3)
        {
            long gold = Dhvt23Service.GetGold(player.TimesOfDhvt23);
            AddMenu(player, 582, "Hướng\ndẫn\nthêm");
            if (!player.IsGetChest)
            {
                AddMenu(player, 583, "Thi đấu\n" + Utils.Utils.FormatNumber(gold) + "\nvàng");
                if (player.RoundDhvt23 > 0)
                {
                    AddMenu(player, 584, "Nhận Thưởng\nRương Gỗ " + player.RoundDhvt23);
                }
            }
            AddMenu(player, 585, "Về\nĐại Hội\nVõ Thuật");
            string text =
                "Đại hội võ thuật lần thứ 23\b" +
                "Diễn ra bất kể ngày đêm, ngày nghỉ, ngày lễ\b" +
                "Phần thưởng vô cùng quý giá\b" +
                "Nhanh chóng tham gia nào\b" +
                (player.IsGetChest ? "Bạn đã nhận rương hôm nay rồi\b" : string.Empty);
            SendConfirm(player, npcTemplateId, text, avatar);
        }
        else
        {
            SendConfirm(player, npcTemplateId, string.Empty, avatar);
        }
    }

    private static void OpenTrongTaiMenu(Player player, int mapId, short npcTemplateId, short avatar)
    {
        if (mapId != MapNames.DAI_HOI_VO_THUAT_2)
        {
            return;
        }
        Confirm(player, npcTemplateId,
            "Đại hội võ thuật Siêu Hạng\b" +
            "diễn ra 24/7 kể cả thứ 7 và chủ nhật\b" +
            "Hãy thi đấu ngay để thể hiện đẳng cấp của mình nhé\b", avatar,
            (1146, "Top 100\nCao Thủ", null),
            (1147, "Hướng\ndẫn\nthêm", null),
            (1148, "Thi đấu (200tr vàng)", null),
            (1149, "Ưu tiên\nđấu ngay", null),
            (585, "Về\nĐại Hội\nVõ Thuật", null));
    }

    private static void ApplyPhuHo(Player player, short mapId, short percent)
    {
        Item? goldBar = player.GetItemInBag(ItemNames.THOI_VANG);
        if (goldBar is null || goldBar.Quantity < 2)
        {
            player.Service.SendThongBao("Bạn không đủ thỏi vàng");
            return;
        }
        player.RemoveItem(goldBar.IndexUI, 2);
        player.Service.PlayerLive(player);
        player.MapPhuHo = mapId;
        player.PercentPhuHo = percent;
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        player.Service.SetItemBody();
        player.Service.LoadPoint();
        player.BroadcastLoadBody();
    }

    private static void OpenCaLichMenu(Player player, int mapId, short npcTemplateId, short avatar)
    {
        bool isFuture = mapId is 102 or 103 or 104 or 105 or 106 or 107 or 108 or 109 or 110 or 111 or 112 or 113 or 114 or 115;
        if (isFuture)
        {
            AddMenu(player, 542, "Quay về\nQuá khứ");
        }
        else
        {
            AddMenu(player, 540, "Đi đến\nTương lai");
        }
        AddMenu(player, CommandMenu.CANCEL, "Từ chối");
        if (player.CheckCanEnter(102))
        {
            AddMenu(player, 541, "Kể truyện");
        }
        SendConfirm(player, npcTemplateId, "Chào chú, cháu có thể giúp gì?", avatar);
    }

    /// <summary>Xử lý lựa chọn trong menu ngắn (MENU) mà máy khách gửi lên.</summary>
    public static void Menu(Player? player, byte npcId, int menuId)
    {
        if (player is null || player.Menus.Count == 0 || menuId < 0 || menuId >= player.Menus.Count)
        {
            return;
        }
        MenuEntry entry = player.Menus[menuId];
        player.Menus.Clear();
        NpcPlacement? npc = player.FindNpcPlacement(npcId);
        if (npc is not null)
        {
            Confirm(player, entry, npc);
        }
    }

    /// <summary>Xử lý lựa chọn trong hộp thoại xác nhận (OPEN_UI_CONFIRM).</summary>
    public static void ConfirmMenu(Player? player, short npcId, int select)
    {
        if (player is null || select < 0 || select >= player.Menus.Count || player.Menus.Count == 0)
        {
            return;
        }
        MenuEntry entry = player.Menus[select];
        player.Menus.Clear();
        if (npcId == NpcNames.CON_MEO || npcId == NpcNames.RONG_THIENG ||
            npcId == NpcNames.LY_TIEU_NUONG || npcId == NpcNames.GOKU_SAO_VANG)
        {
            Confirm(player, entry, null);
            return;
        }
        NpcPlacement? npc = player.FindNpcPlacement(npcId);
        if (npc is not null)
        {
            Confirm(player, entry, npc);
        }
    }

    private static void Confirm(Player player, MenuEntry entry, NpcPlacement? npc)
    {
        if (player.IsDead() || player.IsTrading)
        {
            return;
        }
        int key = entry.Key;
        Service service = player.Service;
        int npcTemplateId = npc?.TemplateId ?? NpcNames.CON_MEO;
        short avatar = npc?.Avatar ?? 0;
        if (key == CommandMenu.CANCEL)
        {
            return;
        }
        if (BarrackService.HandleMenu(player, key))
        {
            return;
        }
        if (KeoBuaBaoService.HandleMenu(player, key))
        {
            return;
        }
        if (QuocKhanhService.HandleMenu(player, key, entry.Payload))
        {
            return;
        }
        if (BlackDragonBallService.HandleMenu(player, key))
        {
            return;
        }
        if (CallDragonService.HandleMenu(player, key, entry.Payload))
        {
            return;
        }
        if (CombiningService.HandleConfirm(player, entry, (short)npcTemplateId, avatar))
        {
            return;
        }
        if (TopService.HandleMenu(player, key))
        {
            return;
        }
        if (ItemUseService.HandleConfirmMenu(player, entry, (short)npcTemplateId, avatar))
        {
            return;
        }
        if (MabuEggService.HandleMenu(player, key))
        {
            return;
        }
        if (BoMongService.HandleConfirm(player, key))
        {
            return;
        }
        if (key >= CommandMenu.TELEPORT_TRAI_DAT && key <= CommandMenu.TELEPORT_DAO_KAME)
        {
            int index = key - CommandMenu.TELEPORT_TRAI_DAT;
            if (index >= 0 && index < TravelMaps.Length)
            {
                Teleport(player, TravelMaps[index]);
            }
            return;
        }
        switch (key)
        {
            case 300:
            case 301:
            case 302:
                if (entry.Payload is int duelTargetId)
                {
                    DuelService.HandleBetSelection(player, key, duelTargetId);
                }
                break;
            case 303:
                if (entry.Payload is int inviterId)
                {
                    Player? inviter = player.Zone?.FindCharById(inviterId);
                    if (inviter is not null)
                    {
                        BaiSuService.Accept(player, inviter);
                    }
                }
                break;
            case 402:
                Confirm(player, (short)npcTemplateId, "Con có chắc muốn luyện tập với ta?", avatar,
                    (412, "Đồng ý\nluyện tập", null),
                    (CommandMenu.CANCEL, "Không\nđồng ý", null));
                break;
            case 404:
                Confirm(player, (short)npcTemplateId, "Con có chắc muốn tập luyện với Yajirô?", avatar,
                    (413, "Đồng ý\nluyện tập", null),
                    (CommandMenu.CANCEL, "Không\nđồng ý", null));
                break;
            case 403:
                Confirm(player, (short)npcTemplateId,
                    "Con có chắc muốn thách đấu?\nNếu thắng ta sẽ được tập luyện với Yajirô, tăng 40 sức mạnh mỗi phút",
                    avatar,
                    (410, "Đồng ý\ngiao đấu", null),
                    (CommandMenu.CANCEL, "Không\nđồng ý", null));
                break;
            case 405:
                Confirm(player, (short)npcTemplateId, "Con có chắc muốn thách đấu với Yajirô?", avatar,
                    (411, "Đồng ý\ngiao đấu", null),
                    (CommandMenu.CANCEL, "Không\nđồng ý", null));
                break;
            case 410:
                BossManager.SpawnKarinFromMenu(player, false);
                break;
            case 412:
                BossManager.SpawnKarinFromMenu(player, true);
                break;
            case 411:
                BossManager.ChallengeYajiro(player, false);
                break;
            case 413:
                BossManager.ChallengeYajiro(player, true);
                break;
            case 400:
                break;
            case 421:
                ClientInputService.ShowGiftCodeInput(player);
                break;
            case 455:
                BabidiService.Enter(player);
                break;
            case 456:
                service.SendOpenUISay((short)npcTemplateId,
                    "Tại khu vực này, ta đang dùng ma pháp phong ấn\bDù các ngươi có mạnh đến đâu\bCũng sẽ trở thành yếu đuối như nhau\nChỉ có ta với nhóc Ôsin mới giải được ma pháp này\bKhi đó sức mạnh của ngươi sẽ được\bgiải phóng theo điểm tích lũy (TL)\nKhi đủ điểm tích lũy bằng cách\bhạ lẫn nhau hoặc hạ boss\bta sẽ đưa ngươi xuống tầng tiếp theo",
                    4388);
                break;
            case 457:
                player.TeleportToMap(127, 50, 0);
                break;
            case 458:
                player.GoHome();
                break;
            case 459:
                BabidiService.ConfirmDownToNextFloor(player);
                break;
            case 580:
                service.SendOpenUISay((short)npcTemplateId,
                    "Lịch thi đấu trong ngày\b" +
                    "Giải nhi đồng: 8,14,18h\b" +
                    "Giải siêu cấp 1: 9,13,19h\b" +
                    "Giải siêu cấp 2: 10,15,20h\b" +
                    "Giải siêu cấp 3: 11,16,21h\b" +
                    "Giải ngoại hạng: 12,17,22,23h\n" +
                    "Giải thưởng khi thắng mỗi vòng\b" +
                    "Giải nhi đồng: 2 ngọc\b" +
                    "Giải siêu cấp 1: 4 ngọc\b" +
                    "Giải siêu cấp 2: 6 ngọc\b" +
                    "Giải siêu cấp 3: 8 ngọc\b" +
                    "Giải ngoại hạng: 10.000 vàng\b" +
                    "Vô địch: 5 viên đá nâng cấp\n" +
                    "Lệ phí đăng ký các giải đấu\b" +
                    "Giải nhi đồng: 2 ngọc\b" +
                    "Giải siêu cấp 1: 4 ngọc\b" +
                    "Giải siêu cấp 2: 6 ngọc\b" +
                    "Giải siêu cấp 3: 8 ngọc\b" +
                    "Giải ngoại hạng: 10.000 vàng\n" +
                    "Vui lòng đến đúng giờ để đăng ký thi đấu", avatar);
                break;
            case 581:
                player.TeleportToMap(MapNames.DAI_HOI_VO_THUAT_3, player.X, player.Y);
                break;
            case 582:
                service.SendOpenUISay((short)npcTemplateId,
                    "Đại hội quy tụ nhiều cao thủ như là Jacky Chun, Thiên Xin Hăng, Tàu Bảy Bảy...\b" +
                    "Phần thưởng là 1 rương gỗ chứa nhiều vật phẩm giá trị\b" +
                    "Khi hạ được đối thủ, phần thưởng sẽ nâng lên 1 cấp\b" +
                    "Rương càng cao cấp, vật phẩm trong đó càng giá trị hơn\n" +
                    "Mỗi ngày bạn chỉ được nhận 1 phần thưởng\b" +
                    "Bạn hãy cố gắng hết sức mình để\b" +
                    "nhận phần thưởng xứng đáng nhất nhé", avatar);
                break;
            case 583:
                Dhvt23Service.Start(player);
                break;
            case 584:
            {
                if (player.IsGetChest)
                {
                    service.SendThongBao("Bạn đã nhận rương hôm nay rồi");
                    break;
                }
                player.IsGetChest = true;
                var chest = new Item((short)ItemNames.RUONG_GO);
                chest.AddItemOption(new ItemOption(72, player.RoundDhvt23));
                player.AddItem(chest);
                service.SendThongBao("Bạn nhận được Rương gỗ cấp " + player.RoundDhvt23);
                player.SaveData();
                break;
            }
            case 585:
                player.TeleportToMap(MapNames.DAI_HOI_VO_THUAT, player.X, (short)Math.Max(0, player.Y - 24));
                break;
            case 586:
                player.TeleportToMap(MapNames.DAI_HOI_VO_THUAT_2, player.X, (short)Math.Max(0, player.Y - 24));
                break;
            case 1139:
                Tet2025EventService.DoiHopQua(player);
                break;
            case 1140:
                Confirm(player, (short)npcTemplateId,
                    "Vòng quay tết 2025 \n Giá quay là 1 thỏi vàng 1 lượt\nBạn có thể nhận được các vật phẩm may mắn khi quay",
                    avatar,
                    (1141, "Quay 1 lượt", null),
                    (1142, "Quay 10 lượt", null),
                    (1143, "Quay 25 lượt", null),
                    (1144, "Quay 50 lượt", null));
                break;
            case 1141:
                Tet2025EventService.VongQuayStart(player, 1);
                break;
            case 1142:
                Tet2025EventService.VongQuayStart(player, 10);
                break;
            case 1143:
                Tet2025EventService.VongQuayStart(player, 25);
                break;
            case 1144:
                Tet2025EventService.VongQuayStart(player, 50);
                break;
            case 1145:
                DaNangCapEventService.Exchange(player);
                break;
            case 1146:
                TopService.Show(player, TopType.DhvtSieuHang);
                break;
            case 1147:
                service.SendOpenUISay((short)NpcNames.CON_MEO,
                    "Giải đấu thể hiện đẳng cấp thực sự\b" +
                    "Các trận đấu diễn ra liên tục bất kể ngày đêm\b" +
                    "Bạn hãy tham gia thi đấu để nâng hạng\b" +
                    "và nhận giải thưởng khủng nhé\n" +
                    "Cơ cấu giải thưởng như sau\b" +
                    "(chốt và trao giải ngẫu nhiên từ 20h-23h mỗi ngày)\b" +
                    "Top 1 thưởng 200 hồng ngọc\b" +
                    "Top 2-10 thưởng 100 hồng ngọc\b" +
                    "Top 11-50 thưởng 50 hồng ngọc\n" +
                    "Top 51-100 thưởng 10 hồng ngọc\n" +
                    "Mỗi ngày các bạn được tặng 1 vé tham dự miễn phí\b" +
                    "(tích lũy tối đa 3 vé) khi thua sẽ mất đi 1 vé\b" +
                    "Khi hết vé bạn phải trả 200tr vàng để đấu tiếp\b" +
                    "(trừ vàng khi trận đấu kết thúc)\n" +
                    "Bạn không thể thi đấu với đấu thủ\b" +
                    "có hạng nhỏ hơn mình\b" +
                    "Chúc bạn may mắn, chào đoàn kết và quyết thắng",
                    player.GetPetAvatar());
                break;
            case 1148:
            case 1149:
                TopService.Show(player, TopType.DhvtSieuHang);
                break;
            case 1152:
                TamThangBaEventService.ChangeItem(player, 1);
                break;
            case 1153:
                TamThangBaEventService.ChangeItem(player, 2);
                break;
            case 1155:
                TamThangBaEventService.ChangeItem(player, 3);
                break;
            case CommandMenu.OSIN_CHECKIN:
                OsinCheckInService.CheckIn(player);
                break;
            case 1104:
            {
                int nextMap = (player.Zone?.MapId ?? player.MapId) != 126 ? 126 : 19;
                if (nextMap == 126 && DateTime.Now.Hour != 22)
                {
                    service.SendThongBao("Sự kiện chỉ hoạt động trong khung giờ 22h");
                    break;
                }
                Teleport(player, nextMap);
                break;
            }
            case 1108:
                ApplyPhuHo(player, 126, 2);
                break;
            case 1109:
                ApplyPhuHo(player, 127, 10);
                break;
            case 1133:
                ApplyPhuHo(player, 114, 10);
                break;
            case 500:
                if (PowerLimitMark.Count == 0 ||
                    player.Info.NumberOpenLimitedPower + 1 >= PowerLimitMark.Count)
                {
                    Confirm(player, (short)npcTemplateId, "Sức mạnh của con đã đạt mức tối đa", avatar,
                        (CommandMenu.CANCEL, "OK", null));
                }
                else
                {
                    PowerLimitMark limit = PowerLimitMark.Get(
                        (byte)(player.Info.NumberOpenLimitedPower + 1));
                    Confirm(player, (short)npcTemplateId,
                        $"Ta sẽ truyền năng lượng giúp con mở giới hạn sức mạnh\ncủa bản thân lên {Utils.Utils.FormatNumber(limit.Power + 1)}.\nLưu ý: từ 40 tỉ trở lên sức mạnh của con sẽ tăng chậm đáng kể",
                        avatar,
                        (503, "Nâng giới hạn\nSức mạnh\n500Tr Vàng", null),
                        (CommandMenu.CANCEL, "Từ chối", null));
                }
                break;
            case 501:
            {
                DiscipleRecord? disciple = DiscipleService.LoadDisciple(player.Id);
                if (disciple is null)
                {
                    Confirm(player, (short)npcTemplateId, "Con chưa có đệ tử", avatar,
                        (CommandMenu.CANCEL, "OK", null));
                }
                else if (PowerLimitMark.Count == 0
                    || (disciple.Info?.NumberOpenLimitedPower ?? 0) + 1 >= PowerLimitMark.Count)
                {
                    Confirm(player, (short)npcTemplateId, "Sức mạnh của đệ tử đã đạt mức tối đa", avatar,
                        (CommandMenu.CANCEL, "OK", null));
                }
                else
                {
                    PowerLimitMark limit = PowerLimitMark.Get(
                        (byte)((disciple.Info?.NumberOpenLimitedPower ?? 0) + 1));
                    Confirm(player, (short)npcTemplateId,
                        $"Ta sẽ truyền năng lượng giúp con mở giới hạn sức mạnh\ncủa đệ tử lên {Utils.Utils.FormatNumber(limit.Power + 1)}.\nLưu ý: từ 40 tỉ trở lên sức mạnh của đệ tử sẽ tăng chậm đáng kể",
                        avatar,
                        (504, "Nâng ngay\ncho đệ tử\n500tr vàng", null),
                        (CommandMenu.CANCEL, "Từ chối", null));
                }
                break;
            }
            case 502:
                if (player.GetItemTime(ItemTimeNames.MO_GIOI_HAN_SUC_MANH) is not null)
                {
                    service.SendOpenUISay((short)npcTemplateId,
                        "Ta đang truyền năng lựng cho con, con hãy cố gắng chờ.", avatar);
                    return;
                }
                player.SetItemTime(ItemTimeNames.MO_GIOI_HAN_SUC_MANH, 3783, 3600);
                break;
            case 503:
                if (player.Gold < 500000000L)
                {
                    service.SendThongBao("Bạn không đủ vàng, cần ít nhất 500tr vàng ");
                    return;
                }
                if (PowerLimitMark.Count == 0 ||
                    player.Info.NumberOpenLimitedPower + 1 >= PowerLimitMark.Count)
                {
                    service.SendThongBao("Sức mạnh của bạn đã đạt mức tối đa");
                    return;
                }
                player.RemoveItemTime(ItemTimeNames.MO_GIOI_HAN_SUC_MANH);
                player.SubGold(500000000L);
                player.Info.NumberOpenLimitedPower++;
                PowerLimitMark newLimit = PowerLimitMark.Get(player.Info.NumberOpenLimitedPower);
                service.SendThongBao("Giớ hạn sức mạnh đã năng lên " +
                                     Utils.Utils.FormatNumber(newLimit.Power + 1));
                player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
                player.Service.LoadPoint();
                break;
            case 504:
            {
                if (DiscipleService.LoadDisciple(player.Id) is null)
                {
                    break;
                }
                if (player.Gold < 500000000L)
                {
                    service.SendThongBao("Bạn không đủ vàng");
                    return;
                }
                player.SubGold(500000000L);
                int newDiscipleLimit = DiscipleService.IncrementPowerLimit(player.Id);
                if (newDiscipleLimit >= 0)
                {
                    PowerLimitMark limit = PowerLimitMark.Get((byte)newDiscipleLimit);
                    service.SendThongBao("Giớ hạn sức mạnh của đệ tử đã năng lên " +
                                         Utils.Utils.FormatNumber(limit.Power + 1));
                }
                break;
            }
            case 520:
                if (player.Session?.User is not null && player.Session.User.Activated == 0)
                {
                    service.SendThongBao("Bạn cần kích hoạt thành viên để sử dụng tính năng này");
                    return;
                }
                player.Menus.Clear();
                AddMenu(player, 5200, "Bắt đầu");
                AddMenu(player, 522, "BXH\nVòng Quay");
                AddMenu(player, 523, "Nhận\nThưởng Mốc");
                if (CrackBallService.GetBox(player).Count > 0)
                {
                    int boxCount = CrackBallService.GetBox(player).Count;
                    AddMenu(player, 524, $"Rương phụ\nĐang có {boxCount} món");
                    AddMenu(player, 5241, "Xóa tất cả\nrương phụ");
                    AddMenu(player, 5242, "Nhận vàng\nXóa vật phẩm HSD");
                }
                AddMenu(player, CommandMenu.CANCEL, "Đóng");
                SendConfirm(player, (short)npcTemplateId,
                    "Giá mỗi lượt quay là 1 thỏi vàng\nQuay càng nhiều, tỉ lệ trúng càng cao", avatar);
                break;
            case 5200:
                Confirm(player, (short)npcTemplateId,
                    $"Số lượt quay của bạn là: {player.NumberVongQuay}\nHãy tiếp tục quay để nhận nhiều phần thưởng giá trị", avatar,
                    (5201, "Quay\n1 lần", null),
                    (5205, "Quay\n5 lần", null),
                    (52020, "Quay\n20 lần", null),
                    (520100, "Quay\n100 lần", null));
                break;
            case 5201:
            {
                if (CrackBallService.GetBox(player).Count >= 100)
                {
                    service.SendThongBao("Rương quá đầy, vui lòng thử lại sau");
                    return;
                }
                LuckyRoundService.VqtdResult(player, 1);
                break;
            }
            case 5205:
            {
                int count = CrackBallService.GetBox(player).Count;
                if (count >= 100)
                {
                    service.SendThongBao("Rương quá đầy, vui lòng thử lại sau");
                    return;
                }
                if (count > 95)
                {
                    service.ServerMessage2("Bạn cần nhận hết vật phẩm để có thể tiếp tục quay");
                    return;
                }
                LuckyRoundService.VqtdResult(player, 5);
                break;
            }
            case 52020:
            {
                int count = CrackBallService.GetBox(player).Count;
                if (count >= 100)
                {
                    service.SendThongBao("Rương quá đầy, vui lòng thử lại sau");
                    return;
                }
                if (count > 80)
                {
                    service.ServerMessage2("Bạn cần nhận hết vật phẩm để có thể tiếp tục quay");
                    return;
                }
                LuckyRoundService.VqtdResult(player, 20);
                break;
            }
            case 520100:
            {
                int count = CrackBallService.GetBox(player).Count;
                if (count > 100)
                {
                    service.SendThongBao("Rương quá đầy, vui lòng thử lại sau");
                    return;
                }
                if (count != 0)
                {
                    service.ServerMessage2("Bạn cần nhận hết vật phẩm để có thể quay 100 lần");
                    return;
                }
                LuckyRoundService.VqtdResult(player, 100);
                break;
            }
            case 522:
                TopService.Show(player, TopType.Vqtd);
                break;
            case 523:
                player.Menus.Clear();
                if (player.RewardMoc < 100)
                {
                    AddMenu(player, CommandMenu.MOC_100_VQTD, "Phần thưởng\nmốc 100");
                }
                else if (player.RewardMoc < 200)
                {
                    AddMenu(player, CommandMenu.MOC_200_VQTD, "Phần thưởng\nmốc 200");
                }
                else if (player.RewardMoc < 500)
                {
                    AddMenu(player, CommandMenu.MOC_500_VQTD, "Phần thưởng\nmốc 500");
                }
                else if (player.RewardMoc < 1000)
                {
                    AddMenu(player, CommandMenu.MOC_1000_VQTD, "Phần thưởng\nmốc 1000");
                }
                else if (player.RewardMoc < 3000)
                {
                    AddMenu(player, CommandMenu.MOC_3000_VQTD, "Phần thưởng\nmốc 3000");
                }
                AddMenu(player, CommandMenu.CANCEL, "Đóng");
                SendConfirm(player, (short)npcTemplateId,
                    $"Số lượt quay của bạn là: {player.NumberVongQuay}\nHãy chọn mốc phần thưởng bạn muốn nhận?",
                    avatar);
                break;
            case CommandMenu.MOC_100_VQTD:
                LuckyRoundService.ClaimMilestone(player, 100);
                break;
            case CommandMenu.MOC_200_VQTD:
                LuckyRoundService.ClaimMilestone(player, 200);
                break;
            case CommandMenu.MOC_500_VQTD:
                LuckyRoundService.ClaimMilestone(player, 500);
                break;
            case CommandMenu.MOC_1000_VQTD:
                LuckyRoundService.ClaimMilestone(player, 1000);
                break;
            case CommandMenu.MOC_3000_VQTD:
                LuckyRoundService.ClaimMilestone(player, 3000);
                break;
            case 524:
                ShopService.ViewBoxCrackBall(player);
                break;
            case 5241:
                Confirm(player, (short)npcTemplateId,
                    "Bạn có muốn xóa hết vật phẩm ở rương phụ không ?", avatar,
                    (52410, "Đồng Ý", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
                break;
            case 5242:
            {
                var crackBox = CrackBallService.GetBox(player);
                for (int i = crackBox.Count - 1; i >= 0; i--)
                {
                    Item boxItem = crackBox[i];
                    if (boxItem is null)
                    {
                        continue;
                    }
                    if (boxItem.Id == 190)
                    {
                        player.AddItem(boxItem);
                        crackBox.RemoveAt(i);
                    }
                    else if (boxItem.ItemOptions.Any(o => o is not null && o.Id == 93))
                    {
                        crackBox.RemoveAt(i);
                    }
                }
                CrackBallService.SaveBox(player, crackBox);
                player.SaveData();
                ShopService.ViewBoxCrackBall(player);
                break;
            }
            case 52410:
            {
                var crackBox = CrackBallService.GetBox(player);
                crackBox.Clear();
                CrackBallService.SaveBox(player, crackBox);
                player.SaveData();
                service.ServerMessage2("Vật phẩm trong rương phụ đã được xóa !");
                break;
            }
            case 525:
                if (CrackBallService.GetBox(player).Count > 100)
                {
                    service.SendThongBao("Rương quá đầy, vui lòng thử lại sau");
                    return;
                }
                LuckyRoundService.Show(player);
                break;
            case 526:
            case 527:
            {
                if (entry.Payload is not int crackIndex)
                {
                    return;
                }
                if (key == 527)
                {
                    player.IsNoNeedToConfirm = true;
                }
                ShopService.DeleteItemBoxCrackBall(player, crackIndex);
                break;
            }
            case 530:
                if (npc is not null)
                {
                    TaskService.TaskTalk(player, npc);
                }
                break;
            case 531:
                OpenShop(player, ShopService.GetSkillShop(player), npcTemplateId);
                break;
            case 532:
            {
                StudyingState? studying = LoadStudying(player);
                if (studying is null)
                {
                    break;
                }
                Skill? skill = ItemUseService.FindPlayerSkill(player, studying.Id, studying.Level);
                int price = skill?.Price ?? 0;
                if (player.Diamond < price)
                {
                    service.SendThongBao("Bạn không đủ ngọc để học cấp tốc");
                    break;
                }
                if (price > 0)
                {
                    player.SubDiamond(price);
                }
                studying.StudyTime = JavaTime.CurrentTimeMillis();
                player.StudyingData = JsonSerializer.Serialize(studying);
                if (npc is not null)
                {
                    Master(player, npc);
                }
                break;
            }
            case 535:
                if (npc is not null)
                {
                    Master(player, npc);
                }
                break;
            case 536:
                if (player.ClanRef is not null)
                {
                    Confirm(player, (short)npcTemplateId,
                        "Con muốn ta giúp gì nào?\nCon muốn thực hiện một số chức năng bang hội à?\nĐể ta giúp con.",
                        avatar,
                        (CommandMenu.VE_KHU_VUC_BANG, "Về khu\nvực bang", null),
                        (CommandMenu.GIAI_TAN_BANG, "Giải tán\nBang hội", null),
                        (CommandMenu.CANCEL, "Đóng", null));
                }
                break;
            case CommandMenu.GIAI_TAN_BANG:
                if (player.ClanRef is not null)
                {
                    ClanInfo clan = player.ClanRef;
                    if (clan.GetNumberMember() == 1 || clan.GetMember(clan.LeaderId) is null)
                    {
                        Confirm(player, (short)npcTemplateId,
                            "Con có chắc muốn giải tán bang hội hay không?", avatar,
                            (CommandMenu.DONG_Y_GIAI_TAN_BANG, "Đồng ý", null),
                            (CommandMenu.CANCEL, "Từ chối", null));
                    }
                    else
                    {
                        Confirm(player, (short)npcTemplateId,
                            "Ta chỉ giúp con giải tán bang hội khi trong bang chỉ còn mộ thành viên hoặc mất nhóm trưởng.",
                            avatar,
                            (CommandMenu.CANCEL, "OK", null));
                    }
                }
                break;
            case CommandMenu.DONG_Y_GIAI_TAN_BANG:
                if (player.ClanRef is not null &&
                    (player.ClanRef.GetNumberMember() == 1 || player.ClanRef.GetMember(player.ClanRef.LeaderId) is null))
                {
                    ClanService.DisbandClan(player);
                }
                else
                {
                    service.ServerMessage2("Bạn không đang trong bang hội nào");
                }
                break;
            case CommandMenu.VE_KHU_VUC_BANG:
                if (player.ClanRef is not null)
                {
                    player.TeleportToMap(MapNames.LANH_DIA_BANG_HOI, 159, 432);
                }
                break;
            case 540:
                player.TeleportToMap(MapNames.NHA_BUNMA, 100, 336);
                break;
            case 541:
                service.SendOpenUISay((short)npcTemplateId,
                    "20 năm trước bọn Android sát thủ đã đánh bại nhóm bảo vệ trái đất của Sôngoku và Cađíc, Pôcôlô ...\nRiêng Sôngoku vì bệnh tim đã chết trước đó nên không thể tham gia trận đánh...\nTừ đó đến nay bọn chúng tàn phá Trái đất không hề thương tiếc\nCháu và mẹ may mắn sống sót nhờ lần trốn tại tầng hầm công ty Capsule...\nCháu tuy cũng là siêu xayda nhưng cũng không thể làm gì được bọn Android sát thủ...\nChỉ có Sôngoku mới có thể đánh bại bọn chúng\nmẹ cháu đã chế tạo thành công cỗ máy thời gian\nVà cháu quay về quá khứ để cứu Sôngoku...\nBệnh của Gôku ở quá khứ là nan y, nhưng với trình độ y học tương lại chỉ cần uống thuốc là khỏi...\nHãy đi theo cháu đến tương lai giúp nhóm của Gôku dánh bại bọn Android sát thủ\nKhi nào chú cần giúp đỡ của cháu hãy đến đây nhé",
                    avatar);
                break;
            case 542:
                Teleport(player, MapNames.TRAM_TAU_VU_TRU);
                break;
            case 543:
                OpenShop(player, ShopService.GetShop(npcTemplateId), npcTemplateId);
                break;
            case 544:
                service.SendOpenUISay((short)npcTemplateId,
                    "20 năm trước bọn Android sát thủ đã đánh bại nhóm bảo vệ trái đất của Sôngoku và Cađíc, Pôcôlô ...\nRiêng Sôngoku vì bệnh tim đã chết trước đó nên không thể tham gia trận đánh...\nTừ đó đến nay bọn chúng tàn phá Trái đất không hề thương tiếc\nCa Lích và tôi may mắn sống sót nhờ lần trốn tại tầng hầm công ty Capsule...\nCa Lích tuy cũng là siêu xayda nhưng cũng không thể làm gì được bọn Android sát thủ...\nChỉ có Sôngoku mới có thể đánh bại bọn chúng\ntôi đã chế tạo thành công cỗ máy thời gian\nVà Ca Lích quay về quá khứ để cứu Sôngoku...\nBệnh của Gôku ở quá khứ là nan y, nhưng với trình độ y học tương lại chỉ cần uống thuốc là khỏi...\nHãy giúp chúng tôi bảo vệ người dân ở đây và giúp nhóm của Gôku dánh bại bọn Android sát thủ\nKhi nào bạn cần giúp đỡ của tôi hãy đến đây nhé",
                    avatar);
                break;
            case 545:
            case 546:
            case 547:
            case 548:
            case 549:
                break;
            case CommandMenu.CONSIGNMENT_GUIDE:
                service.SendOpenUISay((short)npcTemplateId,
                    "Của hàng chuyên nhận ký gửi mua bán vật phầm\bChỉ với phí kí là 200tr\bGiá trị ký gửi không giới hạn\bMột người bán, vạn người mua, mại dô, mại dô",
                    avatar);
                break;
            case CommandMenu.CONSIGNMENT:
                ConsignmentService.Instance.ShowShop(player);
                break;
            case 600:
                HandleLearnSkillBook(player, entry, avatar);
                break;
            case 601:
                service.SendOpenUISay((short)npcTemplateId,
                    "1) Trại độc nhãn là nơi các ngươi không nên vào vì những tướng tá rất mạnh. Hahaha\b2) Trong trại độc nhãn, mỗi vị tướng đều giữ ngọc rồng từ 4 sao đến 7 sao, tùy lúc\n3) Nếu ngươi thích chết thì cứ việc vào. Nhưng ta chỉ cho vào mỗi ngày một lần thôi, để ngươi khỏi phải chết nhiều, hahaha.\b4) Các vị tướng trong doanh trại rất mạnh nhé, các ngươi không đơn giản có thể đánh bại họ bằng cách bình thường như đánh quái được đâu\n5) Muốn vào, ngươi phải đi cùng một người đồng đội cùng bang (phải đứng gần ngươi). Nhưng ta khuyên là nên đi 3-4 người cùng.\b6) Mỗi lần vào, ngươi chỉ có 30 phút để đánh. Sau 30 phút mà ngươi vẫn không thắng, ta sẽ cho máy bay trở ngươi về nhà.",
                    avatar);
                break;
            case 605:
                TopService.Update(TopType.Power);
                TopService.Show(player, TopType.Power);
                break;
            case CommandMenu.CLAN_FUNCTION:
                if (player.ClanRef is not null)
                {
                    ClanInfo clan = player.ClanRef;
                    List<MenuEntry> entries = new()
                    {
                        new MenuEntry(CommandMenu.RENAME_CLAN, "Đổi tên\ntên bang\nviết tắt"),
                        new MenuEntry(CommandMenu.RANDOM_CLAN_NAME, "Chọn\nngẫu nhiên\ntên bang\nviết tắt")
                    };
                    if (clan.Level < 20)
                    {
                        entries.Add(new MenuEntry(CommandMenu.CLAN_UPGRADE, "Nâng cấp\nBang hội"));
                    }
                    entries.Add(new MenuEntry(CommandMenu.CANCEL, "Đóng"));
                    Confirm(player, (short)npcTemplateId,
                        "Tôi có thể giúp gì cho bang hội của bạn ?", avatar,
                        entries.Select(m => (m.Key, m.Title, m.Payload)).ToArray());
                }
                break;
            case CommandMenu.CLAN_UPGRADE:
                if (player.ClanRef is not null && player.ClanRef.Level < 20)
                {
                    ClanInfo clan = player.ClanRef;
                    string text =
                        $"Cần {Utils.Utils.FormatNumber(clan.Level * 10000)} capsule bang " +
                        $"[đang có {Utils.Utils.FormatNumber(clan.ClanPoint)} capsule bang] " +
                        $"để nâng cấp bang hội lên cấp {clan.Level + 1}\n" +
                        "+ 1 tối đa số lượng thành viên\n" +
                        "+ 1 ô trống tối đa rương bang.\n" +
                        $"+Mở bán bùa bang cấp {clan.Level + 1}";
                    Confirm(player, (short)npcTemplateId, text, avatar,
                        (CommandMenu.CLAN_UPGRADE_CONFIRM, "Đồng ý", null),
                        (CommandMenu.CANCEL, "từ chối", null));
                }
                break;
            case CommandMenu.CLAN_UPGRADE_CONFIRM:
                ClanService.UpgradeClan(player);
                break;
            case CommandMenu.RENAME_CLAN:
                if (player.ClanRef is not null && ClanService.CanRenameClan(player))
                {
                    ClientInputService.ShowRenameClanInput(player);
                }
                break;
            case CommandMenu.RANDOM_CLAN_NAME:
                ClanService.RandomRenameClan(player);
                break;
            case 606:
                service.SendOpenUISay((short)npcTemplateId, "Chức năng đã tạm đóng", avatar);
                break;
            case 609:
                TreasureService.HandleSelectLevel(player, (short)npcTemplateId, avatar);
                break;
            case 610:
                if (entry.Payload is int treasureLevel)
                {
                    TreasureService.HandleConfirmEnter(player, (short)npcTemplateId, avatar, treasureLevel);
                }
                break;
            case 617:
            case 1110:
            case CommandMenu.GOLD_BAR_SHOP:
                OpenShop(player, ShopService.GetShop(npcTemplateId), npcTemplateId);
                break;
            case CommandMenu.FOOD_SHOP_PUDDING:
                OpenFoodShop(player, -663);
                break;
            case CommandMenu.FOOD_SHOP_MI_LY:
                OpenFoodShop(player, -666);
                break;
            case CommandMenu.FOOD_SHOP_XUC_XICH:
                OpenFoodShop(player, -664);
                break;
            case CommandMenu.FOOD_SHOP_KEM_DAU:
                OpenFoodShop(player, -665);
                break;
            case CommandMenu.FOOD_SHOP_SU_SHI:
                OpenFoodShop(player, -667);
                break;
            case CommandMenu.FOOD_SHOP:
                OpenFoodShop(player, 55);
                break;
            case CommandMenu.FOOD_SHOP_BILL:
                OpenFoodShop(player, -670);
                break;
            case 1164:
                Teleport(player, MapNames.DAO_KAME);
                break;
            case 1165:
                ItemCmsService.ShowCmsItem(player, (short)npcTemplateId, avatar);
                break;
            case 1166:
                service.DialogMessage("Tính năng đang phát triển...");
                break;
            case 1170:
                player.TeleportToMap(181, 45, 360);
                break;
            case 1175:
                NuocMiaEventService.Combine(player, 1);
                break;
            case 1176:
                NuocMiaEventService.Combine(player, 2);
                break;
            case 1205:
                LuaThanEventService.Combine(player, 1);
                break;
            case 1206:
                LuaThanEventService.Combine(player, 2);
                break;
            case 1183:
                OpenShop(player, ShopService.GetShop(-54), npcTemplateId);
                break;
            case 1184:
                OpenShop(player, ShopService.GetShop(-37), npcTemplateId);
                break;
            case 1182:
                if (player.Session?.User is not null && player.Session.User.Activated == 0)
                {
                    service.SendThongBao("Yêu cầu tài khoản cần kích hoạt thành viên");
                    return;
                }
                player.TeleportToMap(182, 100, 336);
                break;
            case 1194:
                if (player.GetItemInBag(ItemNames.BONG_TAI_PORATA_CAP_2) is null &&
                    player.GetItemInBag(ItemNames.BONG_TAI_PORATA_CAP_3) is null)
                {
                    service.SendThongBao("Yêu cầu có bông tai cấp 2");
                    return;
                }
                player.TeleportToMap(158, 100, 336);
                break;
            case 1190:
                OpenShop(player, ShopService.GetShop(npcTemplateId), npcTemplateId);
                break;
            case 1191:
                player.TeleportToMap(155, 1018, 264);
                break;
            case 1193:
            case 1195:
            case 1169:
            case 1173:
            case 1174:
            case 1403:
            case 1404:
            case 1405:
                service.SendThongBao("Tính năng bảng xếp hạng đang được phát triển.");
                break;
            case 1201:
                player.TeleportToMap(MapNames.THIEN_TU, 100, 336);
                break;
            case 1234:
                Confirm(player, (short)npcTemplateId, "Con muốn đổi cá loại nào", avatar,
                    (1196, "1 cá diêu hồng", null),
                    (1197, "3 cá diêu hồng", null),
                    (1198, "1 cá nóc", null),
                    (1199, "1 bạch tuộc tím", null),
                    (1200, "1 cá mập", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
                break;
            case 1196:
            case 1197:
            case 1198:
            case 1199:
            case 1200:
                FishingService.Exchange(player, key);
                break;
            case 2000:
            case 2001:
            case 2002:
                OpenShop(player, ShopService.GetShop(key), npcTemplateId);
                break;
            case 20230:
                ClientInputService.ShowSellGoldBarInput(player);
                break;
            case 3500:
                TreeHarvest(player);
                break;
            case 3501:
                Confirm(player, NpcNames.CON_MEO, "Bạn có chắc muốn nâng cây đậu?", player.GetPetAvatar(),
                    (3503, "Đồng ý", null),
                    (CommandMenu.CANCEL, "Từ chối", null));
                break;
            case 3502:
                TreeFastest(player);
                break;
            case 3503:
                TreeUpgrade(player);
                break;
            case 3504:
                TreeQuickUpgrade(player);
                break;
            case 3505:
                TreeCancelUpgrade(player);
                break;
            case 6868:
                WithdrawGoldBar(player);
                break;
            case 6869:
                if (DiscipleService.LoadDisciple(player.Id) is null)
                {
                    DiscipleService.CreateDisciple(player, 0);
                }
                else
                {
                    service.SendThongBao("Bạn đã có đệ tử rồi");
                }
                break;
            case 6870:
                if (player.Diamond < 100000)
                {
                    player.AddDiamond(500000);
                    service.SendThongBao("Bạn đã nhận được 500k ngọc xanh");
                }
                else
                {
                    service.SendThongBao("Bạn vẫn còn ngọc xanh, hãy quay lại khi còn dưới 100k");
                }
                break;
            case 6871:
                ClientInputService.ShowGiftCodeInput(player);
                break;
            case 7878:
                Teleport(player, 155);
                break;
            case 7879:
                Teleport(player, 0);
                break;
            case 10000:
                HandleAddFriend(player, entry);
                break;
            case CommandMenu.REPORT:
                if (entry.Payload is int reportId
                    && player.Zone?.FindCharById(reportId) is { } reported)
                {
                    ClientInputService.ShowReportInput(player, reported.Id, reported.Name);
                }
                break;
            case CommandMenu.MUA_CAI_TRANG:
                HandleBuyCosmeticMenu(player, entry, service);
                break;
            case CommandMenu.BUY_FROM_PLAYER:
                // Giao dịch cải trang giữa người chơi đang tắt giống bản Java.
                break;
            case 10022:
                player.TeleportToMap(MapNames.NGU_HANH_SON_2, 60, 384);
                break;
            case 10024:
                player.TeleportToMap(MapNames.LANG_ARU, 532, 432);
                break;
            case 10033:
                BlackDragonBallService.HandleGuide(player, (short)npcTemplateId, avatar);
                break;
            case CommandMenu.BLACK_DRAGONBALL_JOIN:
                HandleBlackDragonBallJoin(player);
                break;
            case CommandMenu.BLACK_DRAGONBALL_PHU:
                Confirm(player, (short)npcTemplateId,
                    "Ta sẽ giúp ngươi tăng HP và KI lên mức kinh hoàng, ngươi hãy chọn đi", avatar,
                    (CommandMenu.BLACK_DRAGONBALL_PHU_X3, "X3\n500tr vàng", null),
                    (CommandMenu.BLACK_DRAGONBALL_PHU_X5, "X5\n1 tỷ 500tr vàng", null),
                    (CommandMenu.BLACK_DRAGONBALL_PHU_X7, "X7\n3 tỷ 500tr vàng", null));
                break;
            case CommandMenu.BLACK_DRAGONBALL_PHU_X3:
                ApplyBlackDragonBallPhuX(player, 3);
                break;
            case CommandMenu.BLACK_DRAGONBALL_PHU_X5:
                ApplyBlackDragonBallPhuX(player, 5);
                break;
            case CommandMenu.BLACK_DRAGONBALL_PHU_X7:
                ApplyBlackDragonBallPhuX(player, 7);
                break;
            case 10039:
                BlackDragonBallService.HandleRewardMenu(player, (short)npcTemplateId, avatar);
                break;
            case 10045:
                player.TeleportToMap(MapNames.HANH_TINH_KAIO, 100, 336);
                break;
            case 10048:
                player.TeleportToMap(MapNames.THAN_DIEN, 100, 336);
                break;
            case CommandMenu.STORE:
                OpenStoreNpc(player, npcTemplateId, avatar);
                break;
            case CommandMenu.TIEM_HOT_TOC:
                OpenShop(player, ShopService.GetShop(-2), npcTemplateId);
                break;
            case 2922:
                OpenShop(player, ShopService.GetShop(npcTemplateId), npcTemplateId);
                break;
            case CommandMenu.STORE_BUA:
                OpenShop(player, ShopService.GetShop(npcTemplateId), npcTemplateId);
                break;
            default:
                service.SendThongBao("Tính năng đang được phát triển.");
                break;
        }
    }

    private static void OpenStoreNpc(Player player, int npcTemplateId, short avatar)
    {
        Service service = player.Service;
        bool canOpen = player.TaskMain is not null && player.TaskMain.Id > 7;
        if (!canOpen && player.Session?.User?.Role != 1)
        {
            return;
        }
        if (npcTemplateId == NpcNames.BUNMA && player.Gender != 0)
        {
            service.SendOpenUISay((short)npcTemplateId, "Xin lỗi cưng, chị chỉ bán đồ cho người Trái Đất", avatar);
            return;
        }
        if (npcTemplateId == NpcNames.DENDE && player.Gender != 1)
        {
            service.SendOpenUISay((short)npcTemplateId, "Xin lỗi anh, em chỉ bán đồ cho dân tộc Na mếc", avatar);
            return;
        }
        if (npcTemplateId == NpcNames.APPULE && player.Gender != 2)
        {
            service.SendOpenUISay((short)npcTemplateId,
                "Về hành tinh hạ đẳng của ngươi mà mua đồ cùi nhé. Tại đây ta chỉ bán cho người Xayda thôi", avatar);
            return;
        }
        OpenShop(player, ShopService.GetShop(npcTemplateId), npcTemplateId);
    }

    private static void OpenFoodShop(Player player, int npcId)
    {
        if (player.Session?.User is not null && player.Session.User.Activated != 1)
        {
            player.Service.SendThongBao("Bạn cần kích hoạt tài khoản để sử dụng tính năng này");
            return;
        }
        OpenShop(player, ShopService.GetShop(npcId), 0);
    }

    private static void OpenShop(Player player, Shop? shop, int npcTemplateId)
    {
        if (shop is null)
        {
            return;
        }
        player.CurrentShop = shop;
        player.Service.ViewShop(shop, player);
    }

    private static void HandleAddFriend(Player player, MenuEntry entry)
    {
        int playerId = entry.Payload is int id ? id : 0;
        if (playerId <= 0)
        {
            return;
        }
        if (player.Friends.Count >= 5)
        {
            if (player.GetTotalGem() >= 5)
            {
                player.SubDiamond(5);
            }
            else
            {
                player.Service.SendThongBao("Không đủ ngọc để thực hiện.");
                return;
            }
        }
        if (!player.Friends.Any(f => f.Id == playerId))
        {
            Player? target = SessionManager.FindChar(playerId);
            if (target is not null)
            {
                player.Friends.Add(new Friend
                {
                    Id = target.Id,
                    Name = target.Name,
                    Head = target.Head,
                    Body = target.Body,
                    Bag = target.Bag,
                    Leg = target.Leg,
                    Power = target.Info.Power
                });
                player.Service.SendFriendList(player.Friends);
                player.Service.SendThongBao("Đã kết bạn với " + target.Name);
                player.SaveData();
            }
        }
    }

    private static void HandleLearnSkillBook(Player player, MenuEntry entry, short avatar)
    {
        if (entry.Payload is not ShopService.SkillPurchasePayload payload)
        {
            return;
        }
        ShopItem item = payload.Item;
        int quantity = payload.Quantity;
        Service service = player.Service;
        SkillBook? book = ItemUseService.GetSkillBook(item.Template.Id);
        if (book is null || quantity <= 0)
        {
            return;
        }
        Skill? current = player.Skills.FirstOrDefault(s => s.Template is not null && s.Template.Id == book.Id);
        int currentLevel = current?.Point ?? 0;
        if (current is not null && current.Point >= book.Level)
        {
            return;
        }
        if (player.Info.Potential < item.PowerRequire)
        {
            service.SendThongBao("Bạn không đủ tiềm năng để học kỹ năng này");
            return;
        }
        if (book.Level > currentLevel + 1)
        {
            return;
        }
        Skill? skill = ItemUseService.FindPlayerSkill(player, book.Id, book.Level);
        if (skill is null)
        {
            service.SendThongBao("Không tìm thấy kỹ năng.");
            return;
        }
        long require = Math.Max(item.PowerRequire, skill.PowerRequire);
        if (player.Info.Potential < require)
        {
            return;
        }
        player.Info.Potential -= require;
        service.LoadPoint();
        long now = JavaTime.CurrentTimeMillis();
        var studying = new StudyingState
        {
            Id = book.Id,
            Level = book.Level,
            StudyTime = now + book.StudyTime
        };
        player.StudyingData = JsonSerializer.Serialize(studying);
        service.SendOpenUISay(0,
            $"Ta sẽ dạy con kỹ năng {skill.Template.Name} cấp {book.Level} trong vòng {Utils.Utils.TimeAgo((int)(book.StudyTime / 1000))}",
            avatar);
    }

    private static void Master(Player player, NpcPlacement npc)
    {
        Service service = player.Service;
        int gender = Math.Clamp((int)player.Gender, 0, 2);
        short npcTemplateId = npc.TemplateId;
        short avatar = npc.Avatar;
        if (player.TaskMain is not null && player.TaskMain.Id == 13 && player.TaskMain.Index == 3)
        {
            service.SendOpenUISay(npcTemplateId,
                TaskText.TASK_13_FINISH + "\n" + TaskText.TASK_14_0[gender], avatar);
            short itemId = gender == 0 ? (short)68 : gender == 1 ? (short)81 : (short)89;
            var item = new Item(itemId) { Quantity = 1 };
            item.SetDefaultOptions();
            player.AddItem(item);
            TaskService.UpdateTask(player, 14);
            return;
        }
        if (player.TaskMain is not null && player.TaskMain.Id == 14 && player.TaskMain.Index == 2)
        {
            service.SendOpenUISay(npcTemplateId,
                TaskText.TASK_14_FINISH + "\n" + TaskText.TASK_15_0, avatar);
            int index = player.GetIndexBagById(85);
            if (index >= 0)
            {
                player.RemoveItem(index, 1);
            }
            TaskService.UpdateTask(player, 15);
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        StudyingState? studying = LoadStudying(player);
        if (studying is not null && now >= studying.StudyTime)
        {
            Skill? learned = ItemUseService.FindPlayerSkill(player, studying.Id, studying.Level);
            if (learned is not null)
            {
                Skill? existing = player.Skills.FirstOrDefault(s => s.Template is not null && s.Template.Id == studying.Id);
                if (existing is not null)
                {
                    if (existing.Point + 1 == learned.Point)
                    {
                        int index = player.Skills.IndexOf(existing);
                        if (index >= 0)
                        {
                            player.Skills[index] = learned.Clone();
                        }
                    }
                    else
                    {
                        service.SendOpenUISay(npcTemplateId, "Con đã học kỹ năng này", avatar);
                        player.StudyingData = null;
                        return;
                    }
                }
                else
                {
                    player.Skills.Add(learned.Clone());
                }
                service.LoadSkill();
                service.SendOpenUISay(npcTemplateId,
                    $"Chúc mừng con đã học thành công kỹ năng {learned.Template.Name} cấp {learned.Point}",
                    avatar);
                player.StudyingData = null;
                return;
            }
            player.StudyingData = null;
        }
        player.Menus.Clear();
        AddMenu(player, 530, "Nhiệm vụ");
        string text = "Con muốn làm gì?";
        if (studying is not null)
        {
            Skill? skill = ItemUseService.FindPlayerSkill(player, studying.Id, studying.Level);
            string skillName = skill?.Template.Name ?? string.Empty;
            int remain = (int)Math.Max(0, (studying.StudyTime - now) / 1000);
            text = $"Con đang học kỹ năng\n{skillName}\nThời gian còn lại {Utils.Utils.TimeAgo(remain)}";
            int price = skill?.Price ?? 0;
            AddMenu(player, 532, $"Học\nCấp tốc\n{price} ngọc");
        }
        else
        {
            AddMenu(player, 531, "Học\nkỹ năng");
        }
        SendConfirm(player, npcTemplateId, text, avatar);
    }

    private static StudyingState? LoadStudying(Player player)
    {
        if (string.IsNullOrWhiteSpace(player.StudyingData))
        {
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<StudyingState>(player.StudyingData);
        }
        catch
        {
            return null;
        }
    }

    private static void WithdrawGoldBar(Player player)
    {
        Service service = player.Service;
        User? user = player.Session?.User;
        if (user is null)
        {
            service.SendThongBao("Không tìm thấy thong tin user, vui lòng liên hệ admin để giải quyết");
            return;
        }
        if (player.IsBagFull())
        {
            service.SendThongBao("Hành trang cần ít nhất 1 ô trống");
            return;
        }
        int goldBar = user.GoldBar;
        if (goldBar <= 0)
        {
            service.SendThongBao("Bạn không có thỏi vàng để rút");
            return;
        }
        try
        {
            new UserRepository().SetGoldBar(user.Id, 0);
        }
        catch (Exception ex)
        {
            Log.Error("NpcMenuService.WithdrawGoldBar", ex);
            service.SendThongBao("Có lỗi khi cập nhật thông tin");
            return;
        }
        user.TakeGoldBar();
        var item = new Item(457) { Quantity = goldBar };
        item.SetDefaultOptions();
        if (player.AddItem(item))
        {
            service.SendThongBao($"Bạn đã nhận được {goldBar} thỏi vàng, hãy kiểm tra hành trang");
        }
        else
        {
            service.SendThongBao("Hành trang không đủ chỗ trống");
        }
    }

    /// <summary>Xử lý lệnh menu người chơi (GET_PLAYER_MENU) sau khi chọn mục tiêu.</summary>
    public static void PlayerMenu(Player? player, int targetId)
    {
        if (player is null)
        {
            return;
        }
        Player? target = player.Zone?.FindCharById(targetId);
        if (target is null || target == player || target.Id <= 0)
        {
            return;
        }
        player.PlayerMenuTargetId = target.Id;
        player.Service.AddMenuPlayer(("Chức năng", string.Empty));
    }

    /// <summary>Xử lý lựa chọn trong menu người chơi (PLAYER_MENU_ACTION).</summary>
    public static void PlayerMenuAction(Player? player, int select)
    {
        if (player is null || player.IsDead())
        {
            return;
        }
        int targetId = player.PlayerMenuTargetId;
        if (targetId <= 0)
        {
            return;
        }
        Player? target = player.Zone?.FindCharById(targetId);
        player.PlayerMenuTargetId = -1;
        if (target is null || target == player)
        {
            player.Service.ServerMessage2("Người này không còn trong khu vực");
            return;
        }
        player.Menus.Clear();
        Item? headItem = target.ItemBody is { Length: > 5 } ? target.ItemBody[5] : null;
        if (player.Info.Power >= 15_000_000L && headItem is not null
            && !headItem.ItemOptions.Any(option => option.Id == 154))
        {
            int gem = headItem.Template.BuyGem;
            if (gem > 0
                && ((headItem.Template.Gender < 3 && headItem.Template.Gender == player.Gender)
                    || headItem.Template.Gender >= 3))
            {
                AddMenu(player, CommandMenu.MUA_CAI_TRANG, $"Cải trang {gem} ngọc xanh", target.Id);
            }
        }
        AddMenu(player, CommandMenu.REPORT, "Báo cáo", target.Id);
        player.Service.SendOpenUIConfirm(NpcNames.CON_MEO, "Hãy chọn điều muốn thực hiện",
            player.GetPetAvatar(), player.Menus.Select(m => m.Title).ToArray());
    }

    private static void HandleBuyCosmeticMenu(Player player, MenuEntry entry, Service service)
    {
        if (entry.Payload is not int targetId)
        {
            return;
        }
        Player? target = player.Zone?.FindCharById(targetId);
        if (target is null)
        {
            return;
        }
        Item? item = target.ItemBody is { Length: > 5 } ? target.ItemBody[5] : null;
        if (item is null)
        {
            service.ServerMessage2("Có lỗi xảy ra");
            return;
        }
        if (item.ItemOptions.Any(option => option.Id == 154))
        {
            return;
        }
        int gem = item.Template.BuyGem;
        if (gem <= 0)
        {
            return;
        }
        if (item.Template.Gender < 3 && item.Template.Gender != player.Gender)
        {
            return;
        }
        const int km = 5;
        const int hoaHong = 20;
        int giaSauKhiGiam = gem - ((gem * km) / 100);
        int tienHoaHong = gem * hoaHong / 100;
        player.Menus.Clear();
        AddMenu(player, CommandMenu.BUY_FROM_PLAYER, "Đồng ý", target.Id);
        AddMenu(player, CommandMenu.CANCEL, "Từ chối");
        string info =
            $"Bạn có muốn mua {item.Template.Description} từ {target.Name} không?\n" +
            $"Giá của hàng {gem} ngọc\n" +
            $"Giá tại đây là {giaSauKhiGiam} ngọc xanh\n" +
            $"Bạn cũng có thể nhận được {tienHoaHong} hồng ngọc khi người khác mua từ bạn " +
            "(Cải trang của bạn sẽ không bị mất)";
        service.SendOpenUIConfirm(NpcNames.CON_MEO, info, player.GetPetAvatar(),
            player.Menus.Select(m => m.Title).ToArray());
    }

    /// <summary>Lấy giá ngọc xanh của một vật phẩm theo mã vật phẩm.</summary>
    public static int FindBuyGem(short templateId)
    {
        int[] npcIds = { -1, -2, 16, 54, -54, -37 };
        foreach (int npcId in npcIds)
        {
            Shop? shop = ShopService.GetShop(npcId);
            if (shop is null)
            {
                continue;
            }
            foreach (ShopTab tab in shop.Tabs)
            {
                foreach (ShopItem item in tab.AllItems)
                {
                    if (item.Template.Id == templateId && item.BuyGem > 0)
                    {
                        return item.BuyGem;
                    }
                }
            }
        }
        return 0;
    }

    /// <summary>Xử lý gói MAGIC_TREE từ máy khách (1 mở menu, 2 làm mới).</summary>
    public static void MagicTreeMessage(Player? player, byte action)
    {
        if (player is null)
        {
            return;
        }
        if (action == 2)
        {
            UpdateTree(player);
            player.Service.MagicTree(0, BuildTreeView(player));
        }
        else if (action == 1)
        {
            OpenTreeMenu(player);
        }
    }

    private static int NormalizeLevel(MagicTree tree)
    {
        if (tree.Level < 1)
        {
            tree.Level = 1;
        }
        if (tree.Level > 10)
        {
            tree.Level = 10;
        }
        return tree.Level;
    }

    private static int TreeMaxPeas(int level) => 5 + (Math.Clamp(level, 1, 10) - 1) * 2;

    private static int TreePlanet(Player player) => Math.Clamp((int)player.Gender, 0, 2);

    private static void UpdateTree(Player player)
    {
        MagicTree tree = player.MagicTree;
        long now = JavaTime.CurrentTimeMillis();
        if (tree.Upgrade != 0)
        {
            if (tree.UpgradeTime <= now)
            {
                tree.Upgrade = 0;
                tree.UpgradeTime = 0;
                if (tree.Level < 10)
                {
                    tree.Level++;
                }
                NormalizeLevel(tree);
            }
        }
    }

    private static (int CurrPeas, int Seconds) ComputeTreeState(Player player)
    {
        MagicTree tree = player.MagicTree;
        int level = NormalizeLevel(tree);
        long now = JavaTime.CurrentTimeMillis();
        if (tree.Upgrade != 0)
        {
            long remain = (tree.UpgradeTime - now) / 1000;
            return (0, (int)Math.Clamp(remain, int.MinValue, int.MaxValue));
        }
        int fruitingTime = 30 * level;
        int maxPeas = TreeMaxPeas(level);
        long waited = (now - tree.LastHarvest) / 1000;
        if (waited < 0)
        {
            waited = 0;
        }
        int currPeas = (int)(waited / fruitingTime);
        if (currPeas >= maxPeas)
        {
            return (maxPeas, 0);
        }
        int seconds = (level * 30) - (int)(waited - (currPeas * fruitingTime));
        return (currPeas, Math.Max(0, seconds));
    }

    private static MagicTreeView BuildTreeView(Player player)
    {
        MagicTree tree = player.MagicTree;
        int level = NormalizeLevel(tree);
        int planet = TreePlanet(player);
        int[] pos = TreePosition[planet];
        int[] icons = TreeIcon[planet];
        (int currPeas, int seconds) = ComputeTreeState(player);
        return new MagicTreeView
        {
            Id = (short)icons[Math.Clamp(level - 1, 0, icons.Length - 1)],
            Name = TreeNames[Math.Clamp(level - 1, 0, TreeNames.Length - 1)],
            X = (short)pos[0],
            Y = (short)pos[1],
            Level = (byte)level,
            CurrPeas = (short)currPeas,
            MaxPeas = (short)TreeMaxPeas(level),
            Seconds = seconds,
            IsUpgrade = tree.Upgrade != 0
        };
    }

    /// <summary>Mở menu cây đậu thần cho người chơi.</summary>
    public static void OpenTreeMenu(Player player)
    {
        player.Menus.Clear();
        if (player.IsDead() || player.IsTrading)
        {
            return;
        }
        MagicTree tree = player.MagicTree;
        int level = NormalizeLevel(tree);
        UpdateTree(player);
        level = NormalizeLevel(tree);
        long now = JavaTime.CurrentTimeMillis();
        (int currPeas, _) = ComputeTreeState(player);
        if (tree.Upgrade != 0)
        {
            int gem = (int)((tree.UpgradeTime - now) / 1000 / 60 / 10);
            gem = Math.Max(1, gem);
            AddMenu(player, 3504, "Nâng cấp nhanh " + Utils.Utils.FormatNumber(gem) + " ngọc");
            AddMenu(player, 3505,
                "Hủy nâng cấp hồi " + Utils.Utils.FormatNumber(TreeGoldUpgrade[level] / 2) + " vàng");
        }
        else
        {
            AddMenu(player, 3500, "Thu hoạch");
            if (level < 10)
            {
                string timeText = Utils.Utils.GetTime((int)(TreeTimeUpgrade[level] / 1000));
                AddMenu(player, 3501,
                    "Nâng cấp\n" + timeText + "\n" + Utils.Utils.FormatNumber(TreeGoldUpgrade[level]) + " vàng");
            }
            if (currPeas < TreeMaxPeas(level))
            {
                int gem = ((level - 1) * 5 + 1);
                gem = Math.Max(1, gem);
                AddMenu(player, 3502, "Kết hạt nhanh " + gem + " ngọc");
            }
        }
        MagicTreeView view = BuildTreeView(player);
        view.Menus = player.Menus.ToList();
        player.Service.MagicTree(1, view);
    }

    private static void TreeHarvest(Player player)
    {
        UpdateTree(player);
        MagicTree tree = player.MagicTree;
        int level = NormalizeLevel(tree);
        (int currPeas, _) = ComputeTreeState(player);
        if (currPeas <= 0)
        {
            return;
        }
        int number = 0;
        foreach (Item? item in player.ItemBag)
        {
            if (item is not null && item.Template.Type == 6)
            {
                number += item.Quantity;
            }
        }
        int max = player.GetMaxItemQuantity();
        int received = Math.Min(max - number, currPeas);
        if (received > 0)
        {
            var item = new Item((short)TreePeanId[level]) { Quantity = received };
            item.SetDefaultOptions();
            if (player.AddItem(item))
            {
                currPeas -= received;
            }
        }
        if (currPeas > 0)
        {
            number = 0;
            foreach (Item? item in player.ItemBox)
            {
                if (item is not null && item.Template.Type == 6)
                {
                    number += item.Quantity;
                }
            }
            received = Math.Min(20 - number, currPeas);
            if (received > 0)
            {
                var item = new Item((short)TreePeanId[level]) { Quantity = received };
                item.SetDefaultOptions();
                if (player.AddItemToBox(item))
                {
                    currPeas -= received;
                }
            }
        }
        if (currPeas > 0)
        {
            player.Service.SendThongBao(
                $"Rương đồ đã chứa đầy 20 viên đậu, không thể thu hoạch thêm.");
        }
        if (player.TaskMain is not null && player.TaskMain.Id == 0 && player.TaskMain.Index == 4)
        {
            TaskService.TaskNext(player);
        }
        tree.LastHarvest = JavaTime.CurrentTimeMillis() - (level * 30000L * currPeas);
        UpdateTree(player);
        if (currPeas < TreeMaxPeas(level))
        {
            player.Service.MagicTree(2, BuildTreeView(player));
        }
    }

    private static void TreeFastest(Player player)
    {
        MagicTree tree = player.MagicTree;
        int level = NormalizeLevel(tree);
        int gem = Math.Max(1, (level - 1) * 5 + 1);
        if (gem > player.GetTotalGem())
        {
            player.Service.SendThongBao("Bạn không đủ ngọc để thực hiện");
            return;
        }
        player.SubDiamond(gem);
        tree.LastHarvest = JavaTime.CurrentTimeMillis() - (level * 30000L * TreeMaxPeas(level));
        UpdateTree(player);
        player.Service.MagicTree(0, BuildTreeView(player));
    }

    private static void TreeUpgrade(Player player)
    {
        MagicTree tree = player.MagicTree;
        int level = NormalizeLevel(tree);
        int gold = TreeGoldUpgrade[level];
        if (gold > player.Gold)
        {
            player.Service.SendThongBao(
                "Bạn còn thiếu " + Utils.Utils.FormatNumber(gold - player.Gold) + " vàng.");
            return;
        }
        player.SubGold(gold);
        tree.Upgrade = 1;
        tree.UpgradeTime = JavaTime.CurrentTimeMillis() + TreeTimeUpgrade[level];
        UpdateTree(player);
        player.Service.MagicTree(0, BuildTreeView(player));
    }

    private static void TreeQuickUpgrade(Player player)
    {
        MagicTree tree = player.MagicTree;
        long now = JavaTime.CurrentTimeMillis();
        int gem = (int)((tree.UpgradeTime - now) / 1000 / 60 / 10);
        gem = Math.Max(1, gem);
        if (player.GetTotalGem() < gem)
        {
            player.Service.SendThongBao("Bạn không đủ ngọc để thực hiện");
            return;
        }
        player.SubDiamond(gem);
        tree.UpgradeTime = now;
        UpdateTree(player);
        player.Service.MagicTree(0, BuildTreeView(player));
    }

    private static void TreeCancelUpgrade(Player player)
    {
        MagicTree tree = player.MagicTree;
        if (tree.Upgrade == 0)
        {
            return;
        }
        int level = NormalizeLevel(tree);
        tree.Upgrade = 0;
        tree.UpgradeTime = 0;
        UpdateTree(player);
        player.AddGold(TreeGoldUpgrade[level] / 2);
        player.Service.MagicTree(0, BuildTreeView(player));
    }

    private static void Teleport(Player player, int mapId)
    {
        short x = 100;
        short y = 0;
        if (mapId == MapNames.THUNG_LUNG_NAPPA)
        {
            x = 100;
        }
        else if (mapId == MapNames.THANH_PHO_VEGETA)
        {
            x = 100;
        }
        player.TeleportToMap(mapId, x, y);
    }

    private static void AddMenu(Player player, int key, string title, object? payload = null)
    {
        player.Menus.Add(new MenuEntry(key, title, payload));
    }

    private static void HandleBlackDragonBallJoin(Player player)
    {
        if (player.Session?.User is not null && player.Session.User.Activated == 0)
        {
            player.Service.SendThongBao("Bạn cần kích hoạt thành viên để sử dụng tính năng này");
            return;
        }
        var list = new List<MapTransportInfo>();
        foreach (var (mapId, name) in BlackDragonBallExpansion.GetJoinableMaps())
        {
            list.Add(new MapTransportInfo { MapId = mapId, Name = name, Planet = "Vũ trụ" });
        }
        if (list.Count == 0)
        {
            player.Service.ServerMessage2("Đã kết thúc");
            return;
        }
        player.ListMapTransport = list;
        player.TransportCmd = 1;
        player.Service.MapTransport(list.Select(x => (x.Name, x.Planet)).ToList());
    }

    private static void ApplyBlackDragonBallPhuX(Player player, int level)
    {
        if (player.Zone?.Map?.IsBlackDragonBall() != true || player.ItemLoot is null)
        {
            return;
        }
        long cost = level switch
        {
            3 => 500_000_000L,
            5 => 1_500_000_000L,
            _ => 3_500_000_000L
        };
        string needText = level switch
        {
            3 => "Bạn không đủ thỏi vàng để thực hiện,cần có 500tr vàng",
            5 => "Bạn không đủ thỏi vàng để thực hiện,cần có 1 tỷ 500tr vàng",
            _ => "Bạn không đủ thỏi vàng để thực hiện,cần có 3 tỷ 500tr vàng"
        };
        if (player.Gold < cost)
        {
            player.Service.SendThongBao(needText);
            return;
        }
        if (player.PhuX >= level)
        {
            player.Service.SendThongBao("Không thể phù cùng loại hoặc thấp hơn");
            return;
        }
        player.SubGold(cost);
        player.PhuX = level;
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        player.Service.LoadPoint();
        player.Info.Recovery(PlayerInfo.All, 100);
        player.Service.LoadHP();
        player.BroadcastLoadBody();
        player.Service.LoadMP();
    }

    private static void Confirm(Player player, short npcId, string say, short avatar,
        params (int Key, string Title, object? Payload)[] items)
    {
        player.Menus.Clear();
        foreach (var item in items)
        {
            player.Menus.Add(new MenuEntry(item.Key, item.Title, item.Payload));
        }
        player.Service.SendOpenUIConfirm(npcId, say, avatar,
            player.Menus.Select(m => m.Title).ToArray());
    }

    private static void SendConfirm(Player player, short npcId, string say, short avatar)
    {
        player.Service.SendOpenUIConfirm(npcId, say, avatar,
            player.Menus.Select(m => m.Title).ToArray());
    }
}
