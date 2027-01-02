// ============================================================================
// Tệp: ItemUseService.UseEffects.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý hiệu ứng vật phẩm đặc biệt: rương quà, đổi quà, điều ước
//            ngọc rồng, vệ tinh, thời gian hiệu lực, bang hội, nhiệm vụ và các
//            bảng xác nhận liên quan tới vật phẩm trong hành trang.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Achievements;
using NgocRongHoanKy.Game.Events;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.Tasks;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.Items;

public static partial class ItemUseService
{
    private const string BagFullMessage = "Hành trang đã đầy, không thể chứa thêm";

    private static readonly HashSet<string> RuongGoUsed = new();
    private static readonly object RuongGoLock = new();

    private static readonly int[][] SetHd =
    {
        new[] { 650, 651, 657, 658, 656 },
        new[] { 652, 653, 659, 660, 656 },
        new[] { 654, 655, 661, 662, 656 }
    };

    private static readonly int[][] SetKh =
    {
        new[] { 0, 6, 21, 27, 12 },
        new[] { 1, 7, 22, 28, 12 },
        new[] { 2, 8, 23, 29, 12 }
    };

    private static readonly int[][] SetCuoi =
    {
        new[] { 233, 245, 257, 269, 281 },
        new[] { 237, 249, 261, 273, 281 },
        new[] { 241, 253, 265, 277, 281 }
    };

    private static readonly int[][] SetThanLinh =
    {
        new[] { 555, 556, 562, 563, 561 },
        new[] { 557, 558, 564, 565, 561 },
        new[] { 559, 560, 566, 567, 561 }
    };

    private static readonly int[][] OneItem7Star =
    {
        new[] { 0, 6, 27, 12 },
        new[] { 1, 7, 28, 12 },
        new[] { 2, 8, 29, 12 }
    };

    private static readonly int[][][] SkhOptions =
    {
        new[] { new[] { 127, 139 }, new[] { 128, 140 }, new[] { 129, 141 } },
        new[] { new[] { 130, 195 }, new[] { 131, 143 }, new[] { 132, 144 } },
        new[] { new[] { 133, 136 }, new[] { 134, 137 }, new[] { 135, 138 } }
    };

    private static readonly (int Id, string Label)[][] SetLabels =
    {
        new[] { (127, "Set Thiên Xin Hăng"), (128, "Set Krilin"), (129, "Set Songoku") },
        new[] { (130, "Set Picolo"), (131, "Set Ốc tiêu"), (132, "Set Pikkoro Daimao") },
        new[] { (135, "Set Nappa"), (134, "Set Cadic"), (133, "Set Kakarot") }
    };

    private static readonly int[] NhanAnhSangOptions =
    {
        1000, 3, 1001, 5, 1002, 5, 1003, 1, 1004, 2, 1005, 5,
        1006, 5, 1007, 2, 1008, 500, 1009, 2, 1010, 3
    };

    private static readonly int[] CapsuleSquidRewards = { 919, 916, 918, 917 };
    private static readonly int[] CapsuleSquidExpire = { -1, 7, 7, 7, 7, 15, 15, 15, 30, 30 };

    private static void TypeOrder(Player player, Item item)
    {
        var templateId = item.Template.Id;
        if (templateId >= 2046 && templateId <= 2060)
        {
            UseMts(player, item);
            return;
        }
        if (Tet2025EventService.UseItem(player, item))
        {
            player.RemoveItem(item.IndexUI, 1);
            return;
        }
        UseItemTop(player, item);
        switch (item.Id)
        {
            case 1037:
                if (DiscipleService.UpdateSkillFromItem(player, 1))
                {
                    player.RemoveItem(item.IndexUI, 1);
                }
                break;
            case 1038:
                if (DiscipleService.UpdateSkillFromItem(player, 2))
                {
                    player.RemoveItem(item.IndexUI, 1);
                }
                break;
            case 1039:
                if (DiscipleService.UpdateSkillFromItem(player, 3))
                {
                    player.RemoveItem(item.IndexUI, 1);
                }
                break;
            case 2297:
            case 2298:
            case 2299:
            {
                int skillIndex = item.Id - 2295;
                Player? bot = player.MyDisciple ?? DiscipleBotService.EnsureLive(player);
                if (bot is null)
                {
                    player.Service.SendThongBao("Bạn chưa có đệ tử");
                    break;
                }
                if (bot.SkillOpened < skillIndex)
                {
                    player.Service.SendThongBao("Đệ tử của bạn chưa mở khóa kĩ năng này");
                    break;
                }
                player.RemoveItem(item.IndexUI, 1);
                DiscipleBotService.ChangeSkillIndex(bot, skillIndex);
                DiscipleBotService.Persist(player);
                break;
            }
            case 402:
            case 403:
            case 404:
            case 759:
            {
                int slot = item.Id switch
                {
                    402 => 1,
                    403 => 2,
                    404 => 3,
                    _ => 4
                };
                if (DiscipleService.UpgradeSkillByItem(player, slot))
                {
                    player.RemoveItem(item.IndexUI, 1);
                    player.Service.SendChatById(-player.Id, "Cảm ơn sư phụ");
                }
                break;
            }

            case 401:
            {
                Player? bot = player.MyDisciple ?? DiscipleBotService.EnsureLive(player);
                if (bot is null || player.IsNhapThe || bot.IsDead())
                {
                    player.Service.SendThongBao("Không thể thực hiện");
                    break;
                }
                DiscipleService.ChangeDisciple(player);
                player.RemoveItem(item.IndexUI, 1);
                break;
            }

            case 454:
            case 921:
            case 2379:
            {
                int porataType = item.Id == 454 ? 0 : item.Id == 921 ? 1 : 2;
                Player? bot = player.MyDisciple ?? DiscipleBotService.EnsureLive(player);
                if (bot is null)
                {
                    player.Service.SendThongBao("Bạn cần phải có đệ tử");
                    break;
                }
                if (player.Zone?.Map?.IsDauTruong() == true || bot.IsDead())
                {
                    player.Service.SendThongBao("Không thể thực hiện");
                    break;
                }
                long now = Utils.JavaTime.CurrentTimeMillis();
                long time = now - player.LastTimeUsePorata;
                if (time < 10000 && !player.IsNhapThe)
                {
                    int seconds = (int)((10000 - time) / 1000);
                    player.Service.SendThongBao($"Vui lòng đợi {Utils.Utils.TimeAgo(seconds)} nữa");
                    break;
                }
                if (!player.IsNhapThe)
                {
                    player.TypePorata = porataType;
                    player.Fusion(6);
                }
                else if (player.FusionType == 6 && player.TypePorata == porataType)
                {
                    player.Fusion(1);
                }
                else
                {
                    player.Service.SendThongBao("Không thể thực hiện");
                }
                break;
            }

            case 2098:
                UseTangThoiGianGiapTapLuyen(player, item);
                break;

            case ItemNames.CAPSULE_HONG:
            {
                player.RemoveItem(item.IndexUI, 1);
                int diamondLock = Utils.Utils.NextInt(5, 16);
                player.AddDiamondLock(diamondLock);
                player.Service.ServerMessage2($"Bạn nhận được {diamondLock} hồng ngọc");
                break;
            }

            case 2300:
                if (player.GetSlotNullInBag() < 7)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 6 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn set hủy diệt bạn mong muốn ?",
                    (CommandMenu.OPEN_SET_HD_TD, "Set Hủy Diệt Trái Đất", null),
                    (CommandMenu.OPEN_SET_HD_NM, "Set Hủy Diệt Namec", null),
                    (CommandMenu.OPEN_SET_HD_XD, "Set Hủy Diệt Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case 2301:
                ShowConfirm(player, "Hãy chọn set hủy diệt bạn mong muốn ?",
                    (CommandMenu.OPEN_1_HD_TD, "1 món Hủy Diệt Trái Đất", null),
                    (CommandMenu.OPEN_1_HD_NM, "1 món Hủy Diệt Namec", null),
                    (CommandMenu.OPEN_1_HD_XD, "1 món Hủy Diệt Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case 2302:
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_1_CUOI_TD, "1 món Trái Đất", null),
                    (CommandMenu.OPEN_1_CUOI_NM, "1 món Namec", null),
                    (CommandMenu.OPEN_1_CUOI_XD, "1 món Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case 2303:
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_1_SKH_TD, "1 món Trái Đất", null),
                    (CommandMenu.OPEN_1_SKH_NM, "1 món Namec", null),
                    (CommandMenu.OPEN_1_SKH_XD, "1 món Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case 2304:
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_1_TL_TD, "1 món Trái Đất", null),
                    (CommandMenu.OPEN_1_TL_NM, "1 món Namec", null),
                    (CommandMenu.OPEN_1_TL_XD, "1 món Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case 2305:
                break;

            case 2296:
            {
                var clan = player.ClanRef;
                if (clan is null)
                {
                    player.Service.SendThongBao("Bạn không có bang hội");
                    break;
                }
                if (clan.MaxMember >= 20)
                {
                    player.Service.SendThongBao("Bang hội của bạn đã đạt tối đa thành viên");
                    break;
                }
                if (clan.LeaderId != player.Id)
                {
                    player.Service.SendThongBao("Bạn không phải là bang chủ");
                    break;
                }
                player.RemoveItem(item.IndexUI, 1);
                clan.MaxMember++;
                ClanService.PersistClan(clan);
                ClanService.BroadcastClanInfo(clan);
                player.Service.SendThongBao("Bang hội của bạn đã tăng thêm 1 thành viên");
                break;
            }

            case 2290:
            case 2291:
            case 2292:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    break;
                }
                if (item.Quantity < 10)
                {
                    player.Service.SendThongBao("Cần tối thiểu x10 để đổi Huyết ma thiên tử");
                    break;
                }
                player.RemoveItem(item.IndexUI, 10);
                var created = new Item((short)(item.Id + 3)) { Quantity = 1 };
                created.SetDefaultOptions();
                player.AddItem(created);
                player.Service.SendThongBao("Bạn nhận được " + created.Template.Name);
                break;
            }

            case 2176:
                SkipTask(player, item);
                break;

            case 2175:
                ShowConfirm(player,
                    "Sau khi chọn hành tinh\nBạn sẽ nhận được 1 set đồ tân thủ 4s TNSM tương ứng với hành tinh đó",
                    (1135, "Set Tân Thủ Trái Đất", null),
                    (1136, "Set Tân Thủ Namec", null),
                    (1137, "Set Tân Thủ Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case 2374:
                ShowConfirm(player,
                    "Sau khi chọn hành tinh\nBạn sẽ nhận được 1 set đồ tân thủ 3s TNSM tương ứng với hành tinh đó",
                    (1187, "Set Tân Thủ Trái Đất", null),
                    (1188, "Set Tân Thủ Namec", null),
                    (1189, "Set Tân Thủ Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.THOI_VANG:
                ClientInputService.ShowSellGoldBarInput(player);
                break;

            case ItemNames.DA_ANH_SANG:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    break;
                }
                if (item.Quantity < 99)
                {
                    player.Service.SendThongBao("Cần tối thiểu x99 để đổi Nhẫn ánh sáng");
                    break;
                }
                player.RemoveItem(item.IndexUI, 99);
                var ring = new Item(ItemNames.NHAN_ANH_SANG_CAP_1) { Quantity = 1 };
                var pool = new List<ItemOption>();
                for (int i = 0; i + 1 < NhanAnhSangOptions.Length; i += 2)
                {
                    pool.Add(new ItemOption(NhanAnhSangOptions[i], NhanAnhSangOptions[i + 1]));
                }
                for (int i = pool.Count - 1; i > 0; i--)
                {
                    int j = Utils.Utils.NextInt(i + 1);
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                }
                ring.AddItemOption(pool[0]);
                ring.AddItemOption(pool[1]);
                if (player.AddItem(ring))
                {
                    player.Service.SendThongBao("Bạn nhận được " + ring.Template.Name);
                }
                break;
            }

            case ItemNames.GOI_10_RADA_DO_NGOC:
            {
                if (player.MapId == 175)
                {
                    player.Service.ServerMessage2("Không thể thực hiện");
                    break;
                }
                if (player.NamekDragonBallId != -1)
                {
                    player.Service.ServerMessage2("Không thể thực hiện");
                    break;
                }
                int idGo = Utils.Utils.NextInt(0, 7);
                player.RemoveItem(item.IndexUI, 1);
                string text = $"\n1 Sao ({CallDragonService.GetNamekDragonBallLocation(0, (short)ItemNames.NGOC_RONG_NAMEK_1_SAO)})"
                    + $"\n2 Sao ({CallDragonService.GetNamekDragonBallLocation(1, (short)ItemNames.NGOC_RONG_NAMEK_2_SAO)})"
                    + $"\n3 Sao ({CallDragonService.GetNamekDragonBallLocation(2, (short)ItemNames.NGOC_RONG_NAMEK_3_SAO)})"
                    + $"\n4 Sao ({CallDragonService.GetNamekDragonBallLocation(3, (short)ItemNames.NGOC_RONG_NAMEK_4_SAO)})"
                    + $"\n5 Sao ({CallDragonService.GetNamekDragonBallLocation(4, (short)ItemNames.NGOC_RONG_NAMEK_5_SAO)})"
                    + $"\n6 Sao ({CallDragonService.GetNamekDragonBallLocation(5, (short)ItemNames.NGOC_RONG_NAMEK_6_SAO)})"
                    + $"\n7 Sao ({CallDragonService.GetNamekDragonBallLocation(6, (short)ItemNames.NGOC_RONG_NAMEK_7_SAO)})";
                ShowConfirm(player, text,
                    (CommandMenu.TELE_NR_NAMEC_1_SAO, $"Đến ngay\n Viên {idGo + 1} Sao", null));
                break;
            }

            case 2197:
            {
                Player? bot = player.MyDisciple ?? DiscipleBotService.EnsureLive(player);
                if (bot is not null && DiscipleService.HasDiscipleEquipment(player))
                {
                    player.Service.ServerMessage2("Hãy tháo hết trang bị của đệ tử xuống để sử dụng vật phẩm này");
                    break;
                }
                if (bot is null)
                {
                    player.Service.ServerMessage2("Bạn cần phải có đệ tử trước tiên");
                    break;
                }
                if (bot.TypeDisciple != 1 && bot.TypeDisciple != 2)
                {
                    player.Service.DialogMessage("Bạn cần phải có đệ tử Mabu trước tiên");
                    break;
                }
                int eggIndex = player.GetIndexBagById(2197);
                if (eggIndex == -1)
                {
                    player.Service.ServerMessage2("Bạn không có trứng trong hành trang");
                    break;
                }
                player.RemoveItem(eggIndex, 1);
                DiscipleService.OpenUubEgg(player);
                break;
            }

            case ItemNames.QUA_TRUNG:
                if (player.MabuEgg is not null)
                {
                    player.Service.ServerMessage2("Đã tồn tại trứng ở nhà");
                    break;
                }
                MabuEggService.Create(player);
                player.RemoveItem(item.IndexUI, 1);
                break;

            case ItemNames.TU_DONG_LUYEN_TAP:
                UseAutoPlay(player, item);
                break;

            case ItemNames.NHAN_THOI_KHONG_SAI_LECH_992:
                player.TeleportToMap(160, 60, 168);
                if (player.TaskMain is not null && player.TaskMain.Id == 29 && player.TaskMain.Index == 2)
                {
                    TaskService.UpdateTaskCount(player, 1);
                }
                break;

            case ItemNames.NHO_TIM:
                player.Info.Stamina = player.Info.MaxStamina;
                player.Service.SetStamina();
                player.RemoveItem(item.IndexUI, 1);
                break;

            case ItemNames.NHO_XANH:
            {
                int stamina = player.Info.Stamina + player.Info.MaxStamina / 5;
                player.Info.Stamina = (short)Math.Min(stamina, short.MaxValue);
                player.Service.SetStamina();
                player.RemoveItem(item.IndexUI, 1);
                break;
            }

            case ItemNames.GOI_10_VIEN_CAPSULE:
            case ItemNames.VIEN_CAPSULE_DAC_BIET:
                OpenMapTransport(player, item);
                break;

            case ItemNames.VIEN_CAPSULE_KI_BI:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    break;
                }
                int[] rewards = { 381, 382, 383, 385, 384 };
                int rd = Utils.Utils.NextInt(100);
                Item reward;
                if (rd <= 35)
                {
                    reward = new Item((short)rewards[Utils.Utils.NextInt(rewards.Length)]) { Quantity = 1 };
                }
                else
                {
                    reward = new Item((short)ItemNames.VANG)
                    {
                        Quantity = Utils.Utils.NextInt(1, 1001) * 1000
                    };
                }
                reward.SetDefaultOptions();
                player.AddItem(reward);
                player.RemoveItem(item.IndexUI, 1);
                SendOpenBox(player, item.Template.IconId, reward.Template.IconId);
                break;
            }

            case ItemNames.CAPSULE_SQUID_GAME:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    break;
                }
                short itemId = (short)CapsuleSquidRewards[Utils.Utils.NextInt(CapsuleSquidRewards.Length)];
                var reward = new Item(itemId) { Quantity = 1 };
                reward.SetDefaultOptions();
                int expire = CapsuleSquidExpire[Utils.Utils.NextInt(CapsuleSquidExpire.Length)];
                if (expire != -1)
                {
                    reward.AddItemOption(new ItemOption(93, expire));
                }
                player.AddItem(reward);
                player.RemoveItem(item.IndexUI, 1);
                SendOpenBox(player, item.Template.IconId, reward.Template.IconId);
                break;
            }

            case ItemNames.CAPSULE_THOI_TRANG:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    break;
                }
                var costume = new Item(ItemNames.CAI_TRANG_GOHAN_BU);
                costume.AddItemOption(new ItemOption(50, Utils.Utils.NextInt(41) + 10));
                costume.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(41) + 10));
                costume.AddItemOption(new ItemOption(103, Utils.Utils.NextInt(41) + 10));
                costume.AddItemOption(new ItemOption(14, Utils.Utils.NextInt(20) + 1));
                if (Utils.Utils.NextInt(3) == 0)
                {
                    costume.AddItemOption(new ItemOption(5, Utils.Utils.NextInt(21) + 10));
                }
                else if (Utils.Utils.NextInt(3) == 0)
                {
                    costume.AddItemOption(new ItemOption(196, Utils.Utils.NextInt(31) + 10));
                }
                else
                {
                    costume.AddItemOption(new ItemOption(197, Utils.Utils.NextInt(31) + 10));
                }
                if (Utils.Utils.NextInt(10) != 0)
                {
                    costume.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(5) + 3));
                }
                player.AddItem(costume);
                player.RemoveItem(item.IndexUI, 1);
                break;
            }

            case ItemNames.RUONG_CAI_TRANG_THO_DAU_BAC:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    break;
                }
                var costume = new Item(ItemNames.CAI_TRANG_THO_DAU_BAC);
                costume.AddItemOption(new ItemOption(101, Utils.Utils.NextInt(30, 101)));
                costume.AddItemOption(new ItemOption(93, Utils.Utils.NextInt(1, 8)));
                player.AddItem(costume);
                player.RemoveItem(item.IndexUI, 1);
                break;
            }

            case ItemNames.MA_PHONG_BA:
            case ItemNames.THAN_CHET_CUTE:
            case ItemNames.BI_NGO_NHI_NHANH:
            case ItemNames.LINH_BAO_VE_TAM_GIAC:
            case ItemNames.LINH_BAO_VE_VUONG:
            case ItemNames.LINH_BAO_VE_TRON:
            case ItemNames.BUP_BE:
            case ItemNames.HO_MAP_VANG_942:
            case ItemNames.HO_MAP_TRANG_943:
            case ItemNames.HO_MAP_XANH_944:
            case ItemNames.SAO_LA_967:
            case ItemNames.CUA_DO_1008:
            case ItemNames.RONG_VANG:
            case ItemNames.RONG_HONG:
                MiniDiscipleService.Toggle(player, item);
                break;

            case ItemNames.HOP_QUA_THAN_LINH:
                if (player.GetSlotNullInBag() == 0)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    break;
                }
                ShowConfirm(player,
                    "Bạn sẽ nhận được ngẫu nhiên 1 món Thần Linh Kích Hoạt\nHãy chọn hành tinh bạn muốn ?",
                    (CommandMenu.MON_TLKH_NM, "Namec", null),
                    (CommandMenu.MON_TLKH_TD, "Trái Đất", null),
                    (CommandMenu.MON_TLKH_XD, "Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_GO:
                OpenRuongGo(player, item);
                break;

            case 2106:
                OpenWishThienMenh(player);
                break;

            case 925:
                OpenWishLocPhat(player);
                break;

            case 1994:
            {
                var entries = new List<(int Key, string Title, object? Payload)>();
                foreach (var template in SpecialSkillService.GetListSpecialSkill(player.Gender))
                {
                    entries.Add((CommandMenu.CHANGE_NOI_TAI,
                        template.Info.Replace("#", template.Max + "%"),
                        template.Id));
                }
                ShowConfirm(player, "Hãy chọn nội tại bạn mong muốn", entries.ToArray());
                break;
            }

            case 2243:
                ShowConfirm(player, "Hãy chọn điều ước bạn mong muốn",
                    (1168, "Tăng\n15% HP,KI 30p", 0),
                    (1168, "Tăng\n15% SD 30p", 1),
                    (1168, "Tăng\n10% chỉ số đệ tử 30p", 2),
                    (1168, "x2 TNSM trong 30p", 3),
                    (1168, "x2 Item cấp 2 mỗi loại", 4),
                    (1168, "Vé đổi nội tại max cs", 5));
                break;

            case ItemNames.RUONG_DO_CUOI_KICH_HOAT:
                if (player.GetSlotNullInBag() < 7)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 6 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_SET_CUOI_TD_KH, "Set Trái Đất", null),
                    (CommandMenu.OPEN_SET_CUOI_NM_KH, "Set Namec", null),
                    (CommandMenu.OPEN_SET_CUOI_XD_KH, "Set Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_DO_CUOI_6_SAO:
                ShowCuoiMenu(player, "Set Trái Đất", "Set Namec", "Set Xayda", 6);
                break;

            case ItemNames.RUONG_DO_CUOI_5_SAO:
                ShowCuoiMenu(player, "Set Trái Đất", "Set Namec", "Set Xayda", 5);
                break;

            case ItemNames.RUONG_DO_CUOI_7_SAO:
                ShowCuoiMenu(player, "Set Trái Đất", "Set Namec", "Set Xayda", 7);
                break;

            case ItemNames.RUONG_THAN_LINH_KICH_HOAT:
                if (player.GetSlotNullInBag() < 7)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 6 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn set thần linh bạn mong muốn ?",
                    (CommandMenu.OPEN_SET_TL_TD_KH, "Set Thần Linh Trái Đất", null),
                    (CommandMenu.OPEN_SET_TL_NM_KH, "Set Thần Linh Namec", null),
                    (CommandMenu.OPEN_SET_TL_XD_KH, "Set Thần Linh Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_SET_KICH_HOAT:
                if (player.GetSlotNullInBag() < 7)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 6 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_SET_KH_TD, "Set Trái Đất", null),
                    (CommandMenu.OPEN_SET_KH_NM, "Set Namec", null),
                    (CommandMenu.OPEN_SET_KH_XD, "Set Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_1_MON_SKH:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 1 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_PLANET, "Trái Đất", new[] { (int)item.IndexUI, 0 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_PLANET, "Namec", new[] { (int)item.IndexUI, 1 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_PLANET, "Xayda", new[] { (int)item.IndexUI, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_SKH_1_MON_NGAU_NHIEN:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 1 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_RUONG_SKH_PLANET, "Trái Đất", new[] { (int)item.IndexUI, 0 }),
                    (CommandMenu.OPEN_RUONG_SKH_PLANET, "Namec", new[] { (int)item.IndexUI, 1 }),
                    (CommandMenu.OPEN_RUONG_SKH_PLANET, "Xayda", new[] { (int)item.IndexUI, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_SKH_NGAU_NHIEN:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 1 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_RUONG_SKH_NGAU_PLANET, "Trái Đất", new[] { (int)item.IndexUI, 0 }),
                    (CommandMenu.OPEN_RUONG_SKH_NGAU_PLANET, "Namec", new[] { (int)item.IndexUI, 1 }),
                    (CommandMenu.OPEN_RUONG_SKH_NGAU_PLANET, "Xayda", new[] { (int)item.IndexUI, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_CAI_TRANG_10_OPTION:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 1 ô trống trong hành trang ");
                    return;
                }
                if (item.GetOptionParam(237) == 0)
                {
                    player.Service.ServerMessage2("Rương không hợp lệ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn dòng chỉ số bạn mong muốn thêm?",
                    (CommandMenu.OPEN_RUONG_CAI_TRANG_OPTION, "Sát thương\nTự sát\n10%", new[] { (int)item.IndexUI, 196 }),
                    (CommandMenu.OPEN_RUONG_CAI_TRANG_OPTION, "Sát thương\nMasenkosappo\n10%", new[] { (int)item.IndexUI, 197 }),
                    (CommandMenu.OPEN_RUONG_CAI_TRANG_OPTION, "Sức đánh\nChí mạng\n10%", new[] { (int)item.IndexUI, 5 }),
                    (CommandMenu.OPEN_RUONG_CAI_TRANG_OPTION, "Giáp\n10%", new[] { (int)item.IndexUI, 94 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 1 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn?",
                    (CommandMenu.OPEN_RUONG_KICH_HOAT_CUOI_PLANET, "Trái Đất", new[] { (int)item.IndexUI, 0 }),
                    (CommandMenu.OPEN_RUONG_KICH_HOAT_CUOI_PLANET, "Namec", new[] { (int)item.IndexUI, 1 }),
                    (CommandMenu.OPEN_RUONG_KICH_HOAT_CUOI_PLANET, "Xayda", new[] { (int)item.IndexUI, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_1_MON_7_SAO:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 1 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn?",
                    (CommandMenu.OPEN_RUONG_1_MON_7_SAO_PLANET, "Trái Đất", new[] { (int)item.IndexUI, 0 }),
                    (CommandMenu.OPEN_RUONG_1_MON_7_SAO_PLANET, "Namec", new[] { (int)item.IndexUI, 1 }),
                    (CommandMenu.OPEN_RUONG_1_MON_7_SAO_PLANET, "Xayda", new[] { (int)item.IndexUI, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_NGOC_BOI_5_OPTION:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.ServerMessage2("Bạn cần ít nhất 1 ô trống trong hành trang ");
                    return;
                }
                ShowConfirm(player, "Hãy chọn dòng chỉ số bạn mong muốn thêm?",
                    (CommandMenu.OPEN_RUONG_NGOC_BOI_OPTION, "Sát thương\nTự sát\n5%", new[] { (int)item.IndexUI, 196 }),
                    (CommandMenu.OPEN_RUONG_NGOC_BOI_OPTION, "Sát thương\nMasenkosappo\n5%", new[] { (int)item.IndexUI, 197 }),
                    (CommandMenu.OPEN_RUONG_NGOC_BOI_OPTION, "Sức đánh\nChí mạng\n5%", new[] { (int)item.IndexUI, 5 }),
                    (CommandMenu.OPEN_RUONG_NGOC_BOI_OPTION, "Giáp\n5%", new[] { (int)item.IndexUI, 94 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;

            case ItemNames.RUONG_THAN_LINH:
                OpenRuongThanLinh(player, item);
                break;
        }
    }

    private static void TypeItemTime(Player player, Item item)
    {
        if (item.Id == ItemNames.DUOI_KHI && player.Gender == 2)
        {
            return;
        }
        if (player.IsHaveFood() && IsFood(item.Id))
        {
            player.Service.SendThongBao("Thức ăn vẫn còn tác dụng");
            return;
        }

        int timeId;
        int seconds;
        bool updateStats;
        switch (item.Id)
        {
            case 2400:
                timeId = ItemTimeNames.X3MVBTC3;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.CUA_RANG_ME:
                timeId = ItemTimeNames.CUA_RANG_ME;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.BACH_TUOC_NUONG:
                timeId = ItemTimeNames.BACH_TUOC_NUONG;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.TOM_TAM_BOT_CHIEN_XU:
                timeId = ItemTimeNames.TOM_TAM_BOT_CHIEN_XU;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.CUONG_NO:
                if (player.IsCuongNo2)
                {
                    player.Service.ServerMessage2("Bạn đang sử dụng vật phẩm cùng loại");
                    return;
                }
                timeId = ItemTimeNames.CUONG_NO;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.BO_HUYET:
                if (player.IsBoHuyet2)
                {
                    player.Service.ServerMessage2("Bạn đang sử dụng vật phẩm cùng loại");
                    return;
                }
                timeId = ItemTimeNames.BO_HUYET;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.BO_KHI:
                if (player.IsBoKhi2)
                {
                    player.Service.ServerMessage2("Bạn đang sử dụng vật phẩm cùng loại");
                    return;
                }
                timeId = ItemTimeNames.BO_KHI;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.GIAP_XEN_BO_HUNG:
                timeId = ItemTimeNames.GIAP_XEN_BO_HUNG;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.AN_DANH:
                timeId = ItemTimeNames.AN_DANH;
                seconds = 10 * 60;
                updateStats = false;
                break;
            case ItemNames.CUONG_NO_2:
                if (player.IsCuongNo)
                {
                    player.Service.ServerMessage2("Bạn đang sử dụng vật phẩm cùng loại");
                    return;
                }
                timeId = ItemTimeNames.CUONG_NO_2;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.BO_HUYET_2:
                if (player.IsBoHuyet)
                {
                    player.Service.ServerMessage2("Bạn đang sử dụng vật phẩm cùng loại");
                    return;
                }
                timeId = ItemTimeNames.BO_HUYET_2;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.BO_KHI_2:
                if (player.IsBoKhi)
                {
                    player.Service.ServerMessage2("Bạn đang sử dụng vật phẩm cùng loại");
                    return;
                }
                timeId = ItemTimeNames.BO_KHI_2;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.MAY_DO_CAPSULE_KI_BI:
                timeId = ItemTimeNames.MAY_DO_CAPSULE_KI_BI;
                seconds = 30 * 60;
                updateStats = false;
                break;
            case ItemNames.DUOI_KHI:
                timeId = ItemTimeNames.DUOI_KHI;
                seconds = player.Gender == 0 ? 30 * 60 : 2 * 60 * 60;
                updateStats = false;
                break;
            case ItemNames.BANH_PUDDING:
                timeId = ItemTimeNames.BANH_PUDDING;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.XUC_XICH:
                timeId = ItemTimeNames.XUC_XICH;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.KEM_DAU:
                timeId = ItemTimeNames.KEM_DAU;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.MI_LY:
                timeId = ItemTimeNames.MI_LY;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.SUSHI:
                timeId = ItemTimeNames.SUSHI;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.PHIEU_X2_TNSM:
                timeId = ItemTimeNames.PHIEU_X2_TNSM;
                seconds = 20 * 60;
                updateStats = true;
                break;
            case ItemNames.DU_DU:
                timeId = ItemTimeNames.DU_DU;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.XOAI_CHIN:
                timeId = ItemTimeNames.XOAI_CHIN;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.MANG_CAU:
                timeId = ItemTimeNames.MANG_CAU;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.MAM_TRAI_CAY:
                timeId = ItemTimeNames.MAM_TRAI_CAY;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.DUA_XANH:
                timeId = ItemTimeNames.DUA_XANH;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.TRAI_SUNG:
                timeId = ItemTimeNames.TRAI_SUNG;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.HAT_DAU_VANG:
                timeId = ItemTimeNames.HAT_DAU_VANG;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.NUOC_TANG_CUONG:
                timeId = ItemTimeNames.NUOC_TANG_CUONG;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.CA_NOI_GIAN:
                timeId = ItemTimeNames.CA_NOI_GIAN;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.QUA_HONG_DAO:
                timeId = ItemTimeNames.QUA_HONG_DAO;
                seconds = 30 * 60;
                updateStats = true;
                break;
            case ItemNames.TOM_CHIEN_GION:
                timeId = ItemTimeNames.TOM_CHIEN_GION;
                seconds = 30 * 60;
                updateStats = true;
                break;
            case ItemNames.DUI_GA_THOM_NGON:
                timeId = ItemTimeNames.DUI_GA_THOM_NGON;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.VAT_PHAM_KHANG_XINBATO:
            case ItemNames._VAT_PHAM_KHANG_XINBATO:
                timeId = ItemTimeNames.KHANG_XINBATO;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.VAT_PHAM_KHANG_DRABULA:
                timeId = ItemTimeNames.KHANG_DRABULA;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.BINH_NUOC_PHEP:
                timeId = ItemTimeNames.BINH_NUOC_PHEP;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.CU_TOI:
                timeId = ItemTimeNames.CU_TOI;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.CA_ROT_THAN:
                timeId = ItemTimeNames.CA_ROT_THAN;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.VAT_PHAM_HO_TRO_MUA_HE:
                timeId = ItemTimeNames.NONG_MUA_HE;
                seconds = 60;
                updateStats = true;
                break;
            case ItemNames.NUOC_MIA_SAU_RIENG:
                timeId = ItemTimeNames.NUOC_MIA_SAU_RIENG;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.NUOC_MIA_THOM:
                timeId = ItemTimeNames.NUOC_MIA_THOM;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.NUOC_MIA_KHONG_LO:
                timeId = ItemTimeNames.NUOC_MIA_KHONG_LO;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.NUOC_MIA_XOAI:
                timeId = ItemTimeNames.NUOC_MIA_XOAI;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.NUOC_MIA_TAC:
                timeId = ItemTimeNames.NUOC_MIA_TAC;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.HON_LUA:
                timeId = ItemTimeNames.HON_LUA;
                seconds = 30 * 60;
                updateStats = false;
                break;
            case ItemNames.TINH_THACH:
                timeId = ItemTimeNames.TINH_THACH;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.HOA_THACH:
                timeId = ItemTimeNames.HOA_THACH;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.NGOC_THACH:
                timeId = ItemTimeNames.NGOC_THACH;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.BANG_THACH:
                timeId = ItemTimeNames.BANG_THACH;
                seconds = 10 * 60;
                updateStats = true;
                break;
            case ItemNames.HUYET_THACH:
                timeId = ItemTimeNames.HUYET_THACH;
                seconds = 10 * 60;
                updateStats = false;
                break;
            case ItemNames.KIM_THACH:
                timeId = ItemTimeNames.KIM_THACH;
                seconds = 10 * 60;
                updateStats = false;
                break;
            case ItemNames.NUOC_GIAI_KHAT:
                timeId = ItemTimeNames.NUOC_GIAI_KHAT_;
                seconds = 10 * 60;
                updateStats = true;
                break;

            default:
                if (item.Id >= ItemNames.SACH_DAC_BIET && item.Id <= ItemNames.SACH_DAC_BIET + 7)
                {
                    timeId = ItemTimeNames.SACH_DAC_BIET_1 + (item.Id - ItemNames.SACH_DAC_BIET);
                    seconds = 10 * 60;
                    updateStats = true;
                }
                else
                {
                    return;
                }
                break;
        }

        player.RemoveItem(item.IndexUI, 1);
        player.SetItemTime(timeId, item.Template.IconId, seconds);
        if (!updateStats)
        {
            return;
        }
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        player.Service.LoadPoint();
        player.BroadcastLoadBody();
    }

    private static void TypeClan(Player player, Item item)
    {
        player.UpdateBag();
    }

    private static void TypeItemMap(Player player, Item item, int action, byte type, byte where, byte index)
    {
        if (action == 0)
        {
            player.Service.UseItem(type, where, index, $"Bạn có muôn dùng\n{item.Template.Name} ?");
            return;
        }
        if (action != 1)
        {
            return;
        }
        var zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        int satellites = 0;
        foreach (var existing in zone.GetSatellitesSnapshot())
        {
            if (existing.Item.Template.Type == 22)
            {
                satellites++;
            }
        }
        if (satellites >= 3)
        {
            player.Service.SendThongBao("Khu vực chỉ có thể đặt tối đa 3 vệ tinh");
            return;
        }
        short x = player.X;
        short y = zone.Map?.CollisionLand(x, player.Y) ?? player.Y;
        player.RemoveItem(item.IndexUI, 1);
        var itemMap = new ItemMapRuntime(zone.NextItemMapId())
        {
            X = x,
            Y = y,
            PlayerId = -2,
            Owner = player,
            R = 250,
            Item = item
        };
        zone.AddItemMap(itemMap);
        player.Service.ItemMapAdd(itemMap);
    }

    private static void UseCollectibleCard(Player player, Item item)
    {
        CollectionService.UseCollectibleCard(player, item);
    }

    private static void UseMts(Player player, Item item)
    {
        if (item is null)
        {
            return;
        }
        if (item.Template.Id < 2046 || item.Template.Id > 2060)
        {
            player.Service.SendThongBao("Vật phẩm không hợp lệ");
            return;
        }
        if (item.Quantity < 10)
        {
            player.Service.SendThongBao("Cần có x10 Mảnh thiên sứ");
            return;
        }
        var created = new Item((short)(item.Template.Id + 114));
        created.SetDefaultOptions();
        int[] optionBonus = { 77, 103, 50, item.Template.Gender == 2 ? 94 : 5 };
        created.AddItemOption(new ItemOption(
            optionBonus[Utils.Utils.NextInt(optionBonus.Length)],
            Utils.Utils.NextInt(1, 6)));
        created.AddItemOption(new ItemOption(30, 0));
        created.Quantity = 1;
        if (player.AddItem(created))
        {
            player.RemoveItem(item.IndexUI, 10);
            player.Service.SendThongBao("Bạn nhận được " + created.Template.Name);
        }
        else
        {
            player.Service.SendThongBao("Hành trang không đủ ô trống");
        }
    }

    private static void UseTangThoiGianGiapTapLuyen(Player player, Item item)
    {
        var armor = player.ItemBody.Length > 6 ? player.ItemBody[6] : null;
        if (armor is null)
        {
            player.Service.ServerMessage2("Bạn không trang bị giáp tập luyện");
            return;
        }
        foreach (var option in armor.ItemOptions)
        {
            if (option.Id != 9)
            {
                continue;
            }
            option.Param += 10;
            player.Service.RefreshItem(0, armor);
            player.RemoveItem(item.IndexUI, 1);
        }
    }

    private static void UseAutoPlay(Player player, Item item)
    {
        long now = Utils.JavaTime.CurrentTimeMillis();
        var itemTime = player.GetItemTime(ItemTimeNames.TU_DONG_LUYEN_TAP);
        if (itemTime is not null && itemTime.Expires <= now)
        {
            player.RemoveItemTime(ItemTimeNames.TU_DONG_LUYEN_TAP);
            itemTime = null;
        }
        if (itemTime is null)
        {
            if (item.ItemOptions.Count == 0)
            {
                return;
            }
            int minutes = item.ItemOptions[0].Param;
            int seconds = minutes * 60;
            item.ItemOptions[0].Param = 0;
            player.IsAutoPlay = true;
            player.Service.RefreshItem(1, item);
            if (seconds > 0)
            {
                player.SetItemTime(ItemTimeNames.TU_DONG_LUYEN_TAP, item.Template.IconId, seconds);
            }
            player.Service.SendThongBao("Tự động đánh quái đã bật");
            player.Service.AutoPlay(true);
            return;
        }

        int remainingSeconds = (int)Math.Max(0, (itemTime.Expires - now) / 1000);
        int remainMinutes = remainingSeconds / 60;
        if (item.ItemOptions.Count == 0)
        {
            item.ItemOptions.Add(new ItemOption(0, remainMinutes));
        }
        else
        {
            item.ItemOptions[0].Param += remainMinutes;
        }
        player.Service.RefreshItem(1, item);
        player.RemoveItemTime(ItemTimeNames.TU_DONG_LUYEN_TAP);
    }

    private static void SkipTask(Player player, Item item)
    {
        if (item is null || item.Template.Id != 2176)
        {
            player.Service.SendThongBao("Có lỗi xãy ra");
            return;
        }
        if (player.TaskMain is null)
        {
            return;
        }
        if (player.TaskMain.Id >= 16)
        {
            player.Service.SendThongBao("Bạn không thể bỏ qua nhiệm vụ này");
            return;
        }
        int next = player.TaskMain.Id + 1;
        if (next is 4 or 5)
        {
            next = 6;
        }
        player.RemoveItem(item.IndexUI, 1);
        TaskService.UpdateTask(player, next);
        player.Service.SendThongBao("Bạn đã bỏ qua nhiệm vụ thành công");
    }

    private static void OpenMapTransport(Player player, Item item)
    {
        if (player.ItemLoot is not null && Player.IsDragonBallNamecId(player.ItemLoot.Id))
        {
            player.Service.ServerMessage2("Không thể sử dụng capsule khi đang mang Ngọc Rồng Namek!");
            return;
        }
        if (player.Zone?.Map?.IsBlackDragonBall() == true && player.ItemLoot is not null)
        {
            player.Service.SendThongBao("Không thể thực hiện");
            return;
        }
        if (player.IsFreeze || player.IsSleep || player.IsHeld || player.IsStone || player.IsBlind)
        {
            player.Service.SendThongBao("Không thể thực hiện");
            return;
        }

        var list = BuildDefaultMapTransport(player);
        player.ListMapTransport = list;
        player.TransportCmd = 0;
        player.Service.MapTransport(list.Select(x => (x.Name, x.Planet)).ToList());
    }

    internal static List<MapTransportInfo> BuildDefaultMapTransport(Player player)
    {
        var list = new List<MapTransportInfo>();
        int mapId = player.MapId;
        void AddIf(int target, string name, string planet)
        {
            if (mapId == target || !player.CheckCanEnter(target))
            {
                return;
            }
            list.Add(new MapTransportInfo { MapId = target, Name = name, Planet = planet });
        }

        if (mapId is not (21 or 22 or 23))
        {
            if (player.Gender == 0)
            {
                AddIf(21, "Về nhà", "Trái đất");
            }
            else if (player.Gender == 1)
            {
                AddIf(22, "Về nhà", "Namếc");
            }
            else if (player.Gender == 2)
            {
                AddIf(23, "Về nhà", "Xay da");
            }
        }
        AddIf(47, "Rừng Karin", "Trái đất");
        AddIf(0, "Làng Aru", "Trái đất");
        AddIf(7, "Làng Mori", "Namếc");
        AddIf(14, "Làng Kakarot", "Xay da");
        AddIf(5, "Đảo Kamê", "Trái đất");
        AddIf(20, "Vách núi đen", "Xay da");
        AddIf(13, "Đảo Guru", "Namếc");
        if (mapId is not (24 or 25 or 26))
        {
            if (player.Gender == 0)
            {
                AddIf(24, "Trạm tàu vũ trụ", "Trái đất");
            }
            else if (player.Gender == 1)
            {
                AddIf(25, "Trạm tàu vũ trụ", "Namếc");
            }
            else if (player.Gender == 2)
            {
                AddIf(26, "Trạm tàu vũ trụ", "Xay da");
            }
        }
        AddIf(27, "Rừng Bamboo", "Trái đất");
        AddIf(19, "Thành phố Vegeta", "Xay da");
        AddIf(79, "Núi khỉ đỏ", "Fide");
        AddIf(84, "Siêu Thị", "Xay da");
        AddIf(154, "Hành tinh Bill", "Hành tinh Bill");
        return list;
    }

    private static void ShowCuoiMenu(Player player, string titleTd, string titleNm, string titleXd, int star)
    {
        if (player.GetSlotNullInBag() < 7)
        {
            player.Service.ServerMessage2("Bạn cần ít nhất 6 ô trống trong hành trang ");
            return;
        }
        int tdKey = star == 6 ? CommandMenu.OPEN_SET_CUOI_TD_6S
            : star == 5 ? CommandMenu.OPEN_SET_CUOI_TD_5S
            : CommandMenu.OPEN_SET_CUOI_TD_7S;
        int nmKey = star == 6 ? CommandMenu.OPEN_SET_CUOI_NM_6S
            : star == 5 ? CommandMenu.OPEN_SET_CUOI_NM_5S
            : CommandMenu.OPEN_SET_CUOI_NM_7S;
        int xdKey = star == 6 ? CommandMenu.OPEN_SET_CUOI_XD_6S
            : star == 5 ? CommandMenu.OPEN_SET_CUOI_XD_5S
            : CommandMenu.OPEN_SET_CUOI_XD_7S;
        ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
            (tdKey, titleTd, null),
            (nmKey, titleNm, null),
            (xdKey, titleXd, null),
            (CommandMenu.CANCEL, "Đóng", null));
    }

    private static void OpenRuongThanLinh(Player player, Item item)
    {
        if (item is null || item.Template.Id != ItemNames.RUONG_THAN_LINH)
        {
            return;
        }
        if (player.GetSlotNullInBag() < 7)
        {
            player.Service.ServerMessage2("Bạn cần ít nhất 6 ô trống trong hành trang ");
            return;
        }
        ShowConfirm(player, "Hãy chọn set thần linh bạn mong muốn ?",
            (CommandMenu.OPEN_SET_TL_TD, "Set Thần Linh Trái Đất", null),
            (CommandMenu.OPEN_SET_TL_NM, "Set Thần Linh Namec", null),
            (CommandMenu.OPEN_SET_TL_XD, "Set Thần Linh Xayda", null),
            (CommandMenu.CANCEL, "Đóng", null));
    }

    private static void OpenRuongGo(Player player, Item item)
    {
        string dayKey = player.Id + ":" + Utils.Utils.GetVietnamNow().ToString("yyyyMMdd");
        lock (RuongGoLock)
        {
            if (RuongGoUsed.Contains(dayKey))
            {
                player.Service.ServerMessage2("Mỗi ngày bạn chỉ có thể sử dụng 1 rương gỗ");
                return;
            }
        }
        if (player.GetSlotNullInBag() < 13)
        {
            player.Service.ServerMessage2("Bạn cần 13 ô trống để mở ");
            return;
        }
        int level = 0;
        foreach (var option in item.ItemOptions)
        {
            if (option.Id == 72)
            {
                level = option.Param;
            }
        }
        lock (RuongGoLock)
        {
            RuongGoUsed.Add(dayKey);
        }

        int gold = 0;
        int diamondLock = 0;
        var rewards = new List<Item>();
        void AddReward(int id, int quantity = 1)
        {
            var reward = new Item((short)id) { Quantity = quantity };
            reward.SetDefaultOptions();
            rewards.Add(reward);
        }
        int RandomGem() => Utils.Utils.NextInt(441, 448);

        switch (level)
        {
            case 1:
                gold = Utils.Utils.NextInt(10, 51);
                diamondLock = 5;
                AddReward(RandomGem());
                break;
            case 2:
                gold = Utils.Utils.NextInt(10, 51);
                diamondLock = 5;
                AddReward(RandomGem());
                AddReward(20);
                break;
            case 3:
                gold = Utils.Utils.NextInt(10, 51);
                diamondLock = 5;
                AddReward(RandomGem());
                AddReward(Utils.Utils.NextInt(19, 21));
                break;
            case 4:
                gold = Utils.Utils.NextInt(10, 51);
                diamondLock = 5;
                AddReward(RandomGem());
                AddReward(19);
                break;
            case 5:
                gold = Utils.Utils.NextInt(50, 101);
                diamondLock = 5;
                AddReward(RandomGem());
                AddReward(Utils.Utils.NextInt(18, 20));
                break;
            case 6:
                gold = Utils.Utils.NextInt(50, 201);
                diamondLock = 5;
                AddReward(RandomGem());
                AddReward(18);
                break;
            case 7:
                gold = Utils.Utils.NextInt(100, 251);
                diamondLock = 5;
                AddReward(RandomGem());
                AddReward(Utils.Utils.NextInt(17, 19));
                break;
            case 8:
                gold = Utils.Utils.NextInt(200, 301);
                diamondLock = 10;
                AddReward(RandomGem());
                AddReward(17);
                break;
            case 9:
                gold = Utils.Utils.NextInt(500, 1001);
                diamondLock = 10;
                AddReward(RandomGem());
                AddReward(RandomGem());
                for (int i = 17; i <= 20; i++)
                {
                    AddReward(i);
                }
                AddReward(Utils.Utils.NextInt(381, 386));
                AddReward(Utils.Utils.NextInt(381, 386));
                break;
            case 10:
            {
                gold = Utils.Utils.NextInt(1000, 2001);
                diamondLock = 10;
                AddReward(RandomGem());
                AddReward(RandomGem());
                AddReward(RandomGem());
                AddReward(16);
                int[] itemPool = { 842, 859, 956 };
                AddReward(itemPool[Utils.Utils.NextInt(itemPool.Length)], 3);
                AddReward(Utils.Utils.NextInt(1021, 1024));
                break;
            }
            case 11:
            {
                gold = Utils.Utils.NextInt(1000, 2001);
                diamondLock = 10;
                AddReward(RandomGem());
                AddReward(RandomGem());
                AddReward(RandomGem());
                AddReward(RandomGem());
                AddReward(16, Utils.Utils.NextInt(1, 4));
                int[] itemPool = { 842, 859, 956 };
                AddReward(itemPool[Utils.Utils.NextInt(itemPool.Length)], Utils.Utils.NextInt(3, 8));
                AddReward(Utils.Utils.NextInt(1021, 1024), 2);
                break;
            }
        }

        long totalGold = (long)gold * 1_000_000L;
        player.AddGold(totalGold);
        player.AddDiamondLock(diamondLock);
        var builder = new System.Text.StringBuilder();
        builder.Append("Bạn đã nhận được\n");
        builder.Append("|1|").Append(Utils.Utils.CurrencyFormat(totalGold)).Append(" vàng\n");
        builder.Append("|1|").Append(diamondLock).Append(" hồng ngọc\n");
        foreach (var reward in rewards)
        {
            if (reward.Quantity > 1)
            {
                builder.Append("|1|").Append(reward.Quantity).Append(' ').Append(reward.Template.Name).Append('\n');
            }
            else
            {
                builder.Append("|1|").Append(reward.Template.Name).Append('\n');
            }
            player.AddItem(reward);
        }
        ShowConfirm(player, builder.ToString(), (CommandMenu.CANCEL, "OK", null));
        player.RemoveItem(item.IndexUI, 1);
    }

    private static void OpenWishThienMenh(Player player)
    {
        for (int id = 2106; id <= 2112; id++)
        {
            if (player.GetIndexBagById(id) == -1)
            {
                player.Service.SendThongBao("Thu thập đủ 7 viên ngọc rồng Thiên Mệnh để thực hiện điều ước");
                return;
            }
        }
        ShowConfirm(player, "Hãy chọn điều ước bạn mong muốn",
            (CommandMenu.UOC_RONG_THIEN_MENH_1, "Tăng\n15% HP", null),
            (CommandMenu.UOC_RONG_THIEN_MENH_2, "Tăng\n15% KI", null),
            (CommandMenu.UOC_RONG_THIEN_MENH_3, "Tăng\n15% SĐ", null),
            (CommandMenu.UOC_RONG_THIEN_MENH_4, "x3\nItem cấp 2", null),
            (CommandMenu.UOC_RONG_THIEN_MENH_5, "x2\nTNSM đệ tử", null),
            (CommandMenu.UOC_RONG_THIEN_MENH_6, "x2\nTNSM sư phụ", null),
            (CommandMenu.UOC_RONG_THIEN_MENH_7, "Cải trang\n Kháng TDHS 7d", null),
            (CommandMenu.CANCEL, "Đóng", null));
    }

    private static void OpenWishLocPhat(Player player)
    {
        for (int id = 925; id <= 931; id++)
        {
            if (player.GetIndexBagById(id) == -1)
            {
                player.Service.SendThongBao("Thu thập đủ 7 viên ngọc rồng Lộc Phát để thực hiện điều ước");
                return;
            }
        }
        ShowConfirm(player,
            "Hãy chọn điều ước bạn mong muốn\nMỗi điều ước sẽ có tác dụng trong 10 phút",
            (CommandMenu.UOC_RONG_LOC_PHAT_1, "Tăng\n100% TNSM\nSư phụ", null),
            (CommandMenu.UOC_RONG_LOC_PHAT_2, "Tăng\n10% HP,KI\nSư phụ", null),
            (CommandMenu.UOC_RONG_LOC_PHAT_3, "Tăng\n10% Sức đánh\nSư phụ", null),
            (CommandMenu.UOC_RONG_LOC_PHAT_4, "Đổi Kỹ\nNăng 3, 4\nĐệ tử", null),
            (CommandMenu.UOC_RONG_LOC_PHAT_5, "Đổi Kỹ\nNăng 2\nĐệ tử", null),
            (CommandMenu.UOC_RONG_LOC_PHAT_6, "Đổi Max\nnội tại\ntùy chọn", null),
            (CommandMenu.UOC_RONG_LOC_PHAT_7, "Tăng\n5% HP,KI,SĐ\nĐệ tử", null));
    }

    private static void WishThienMenh(Player player, int type)
    {
        int timeId = -1;
        int iconId = 0;
        bool consumeOnly = false;
        switch (type)
        {
            case 1:
                timeId = ItemTimeNames.UOC_THIEN_MENH_HP;
                iconId = 15259;
                break;
            case 2:
                timeId = ItemTimeNames.UOC_THIEN_MENH_KI;
                iconId = 15257;
                break;
            case 3:
                timeId = ItemTimeNames.UOC_THIEN_MENH_SUC_DANH;
                iconId = 15257;
                break;
            case 4:
                consumeOnly = true;
                foreach (int id in new[] { 1021, 1022, 1023 })
                {
                    var itemAdd = new Item((short)id);
                    itemAdd.Quantity = 3;
                    player.AddItem(itemAdd);
                }
                break;
            case 5:
                timeId = ItemTimeNames.UOC_THIEN_MENH_X2_DETU;
                iconId = 15257;
                break;
            case 6:
                timeId = ItemTimeNames.UOC_THIEN_MENH_X2_SUPHU;
                iconId = 15257;
                break;
            case 7:
            {
                consumeOnly = true;
                var costume = new Item(463);
                costume.SetDefaultOptions();
                costume.AddItemOption(new ItemOption(116, 0));
                costume.AddItemOption(new ItemOption(93, 7));
                costume.Quantity = 1;
                player.AddItem(costume);
                break;
            }
            default:
                player.Service.SendThongBao("Có lỗi xảy ra, vui lòng thử lại sau");
                return;
        }

        for (int id = 2106; id <= 2112; id++)
        {
            int index = player.GetIndexBagById(id);
            if (index >= 0)
            {
                player.RemoveItem(index, 1);
            }
        }
        if (!consumeOnly && timeId >= 0)
        {
            player.SetItemTime(timeId, iconId, 1800);
        }
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        player.Service.LoadPoint();
        player.BroadcastLoadBody();
        player.Service.SendThongBao("Điều ước của ngươi đã thành hiện thực.");
    }

    private static void WishLocPhat(Player player, int type)
    {
        int timeId = -1;
        int iconId = 0;
        switch (type)
        {
            case 1:
                timeId = ItemTimeNames.UOC_LOC_PHAT_1;
                iconId = 8579;
                break;
            case 2:
                timeId = ItemTimeNames.UOC_LOC_PHAT_2;
                iconId = 8580;
                break;
            case 3:
                timeId = ItemTimeNames.UOC_LOC_PHAT_3;
                iconId = 8581;
                break;
            case 4:
            case 5:
                player.Service.SendThongBao("Bạn chưa có đệ tử");
                return;
            case 7:
                player.Service.SendThongBao("Bạn chưa có đệ tử");
                return;
            default:
                player.Service.SendThongBao("Có lỗi xảy ra, vui lòng thử lại sau");
                return;
        }
        for (int id = 925; id <= 931; id++)
        {
            int index = player.GetIndexBagById(id);
            if (index >= 0)
            {
                player.RemoveItem(index, 1);
            }
        }
        player.SetItemTime(timeId, iconId, 600);
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        player.Service.LoadPoint();
        player.BroadcastLoadBody();
        player.Service.SendThongBao("Điều ước của ngươi đã thành hiện thực.");
    }

    private static void GetDoTanThu(Player player, int gender, int itemId, int timePercent)
    {
        if (gender < 0 || gender > 2)
        {
            return;
        }
        if (player.GetCountEmptyBag() < 5)
        {
            player.Service.SendThongBao("Hành trang không đủ ô trống , cần 5 ô trống");
            return;
        }
        int index = player.GetIndexBagById(itemId);
        var box = index >= 0 && index < player.ItemBag.Length ? player.ItemBag[index] : null;
        if (box is null)
        {
            player.Service.SendThongBao("Không tìm thấy hộp quà tân thủ");
            return;
        }
        player.RemoveItem(index, 1);
        foreach (int tempId in SetKh[gender])
        {
            var item = new Item((short)tempId);
            item.SetDefaultOptions();
            item.AddItemOption(new ItemOption(102, timePercent));
            item.AddItemOption(new ItemOption(107, timePercent));
            item.AddItemOption(new ItemOption(101, timePercent == 4 ? 20 : 15));
            item.AddItemOption(new ItemOption(30, 0));
            player.AddItem(item);
            player.Service.SendThongBao("Bạn nhận được " + item.Template.Name);
        }
    }

    private static void AddOptionSkh(Item item, int skhId)
    {
        switch (skhId)
        {
            case 135:
            case 138:
                item.AddItemOption(new ItemOption(135, 0));
                item.AddItemOption(new ItemOption(138, 0));
                break;
            case 134:
            case 137:
                item.AddItemOption(new ItemOption(134, 0));
                item.AddItemOption(new ItemOption(137, 0));
                break;
            case 133:
            case 136:
                item.AddItemOption(new ItemOption(133, 0));
                item.AddItemOption(new ItemOption(136, 0));
                break;
            case 127:
            case 139:
                item.AddItemOption(new ItemOption(127, 0));
                item.AddItemOption(new ItemOption(139, 0));
                break;
            case 128:
            case 140:
                item.AddItemOption(new ItemOption(128, 0));
                item.AddItemOption(new ItemOption(140, 0));
                break;
            case 129:
            case 141:
                item.AddItemOption(new ItemOption(129, 0));
                item.AddItemOption(new ItemOption(141, 0));
                break;
            case 130:
            case 195:
                item.AddItemOption(new ItemOption(130, 0));
                item.AddItemOption(new ItemOption(195, 0));
                break;
            case 131:
            case 143:
                item.AddItemOption(new ItemOption(131, 0));
                item.AddItemOption(new ItemOption(143, 0));
                break;
            case 132:
            case 144:
                item.AddItemOption(new ItemOption(132, 0));
                item.AddItemOption(new ItemOption(144, 0));
                break;
            case 224:
            case 225:
                item.AddItemOption(new ItemOption(224, 0));
                item.AddItemOption(new ItemOption(225, 0));
                break;
        }
    }

    private static void AddRandomOption(Item item, int percent)
    {
        foreach (var option in item.ItemOptions)
        {
            option.Param += option.Param * percent / 100;
        }
    }

    private static Item CreateHuyDiet(int tempId, int optionId)
    {
        var item = new Item((short)tempId);
        item.SetDefaultOptions();
        AddRandomOption(item, 15);
        item.AddItemOption(new ItemOption(optionId, 5));
        item.AddItemOption(new ItemOption(30, 0));
        return item;
    }

    private static int RandomTypeSkh()
    {
        int type = Utils.Utils.NextInt(100);
        return type <= 33 ? 0 : type <= 66 ? 1 : 2;
    }

    private static int[]? GetPayloadInts(object? payload)
    {
        if (payload is int[] arr)
        {
            return arr;
        }
        if (payload is IEnumerable<int> seq)
        {
            return seq.ToArray();
        }
        return null;
    }

    private static Item? GetBagItem(Player player, int index)
    {
        if (index < 0 || index >= player.ItemBag.Length)
        {
            return null;
        }
        return player.ItemBag[index];
    }

    private static bool RemoveBagItemByTemplate(Player player, int itemId)
    {
        int index = player.GetIndexBagById(itemId);
        if (index < 0 || index >= player.ItemBag.Length)
        {
            return false;
        }
        var item = player.ItemBag[index];
        if (item is null || item.Quantity < 1)
        {
            return false;
        }
        player.RemoveItem(index, 1);
        return true;
    }

    private static void ShowConfirm(Player player, string say, params (int Key, string Title, object? Payload)[] entries)
    {
        player.Menus.Clear();
        foreach (var entry in entries)
        {
            player.Menus.Add(new MenuEntry(entry.Key, entry.Title, entry.Payload));
        }
        player.Service.SendOpenUIConfirm(
            (short)NpcNames.CON_MEO,
            say,
            player.GetPetAvatar(),
            player.Menus.Select(m => m.Title).ToArray());
    }

    private static void SendOpenBox(Player player, int icon1, int icon2)
    {
        using var message = new Message(Command.COMBINNE);
        message.Writer.WriteByte(6);
        message.Writer.WriteShort(icon1);
        message.Writer.WriteShort(icon2);
        message.Writer.Flush();
        player.Service.SendMessage(message);
    }

    private static readonly int[] ItemCap1Rewards = { 381, 383, 382, 384, 385 };
    private static readonly int[] DaNangCapRewards = { 220, 222, 221, 224, 223 };
    private static readonly int[] ItemCap2Rewards = { 1021, 1023, 1022 };

    private static void UseItemTop(Player player, Item item)
    {
        switch (item.Template.Id)
        {
            case ItemNames.RUONG_ITEM_CAP_1:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                player.RemoveItem(item.IndexUI, 1);
                GiveChestReward(player, ItemCap1Rewards[Utils.Utils.NextInt(ItemCap1Rewards.Length)]);
                break;
            case ItemNames.RUONG_DA_NANG_CAP:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                player.RemoveItem(item.IndexUI, 1);
                GiveChestReward(player, DaNangCapRewards[Utils.Utils.NextInt(DaNangCapRewards.Length)]);
                break;
            case ItemNames.RUONG_ITEM_CAP_2:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                player.RemoveItem(item.IndexUI, 1);
                GiveChestReward(player, ItemCap2Rewards[Utils.Utils.NextInt(ItemCap2Rewards.Length)]);
                break;
            case ItemNames.RUONG_NGOC_RONG:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                player.RemoveItem(item.IndexUI, 1);
                GiveChestReward(player, Utils.Utils.NextInt(16, 21));
                break;
            case ItemNames.RUONG_1_MON_HUY_DIET:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_RUONG_HUY_DIET_PLANET, "Trái Đất", new[] { (int)item.IndexUI, (int)item.Template.Id, 0 }),
                    (CommandMenu.OPEN_RUONG_HUY_DIET_PLANET, "Namec", new[] { (int)item.IndexUI, (int)item.Template.Id, 1 }),
                    (CommandMenu.OPEN_RUONG_HUY_DIET_PLANET, "Xayda", new[] { (int)item.IndexUI, (int)item.Template.Id, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;
            case ItemNames.RUONG_SET_HUY_DIET:
                if (player.GetSlotNullInBag() < 5)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_RUONG_HUY_DIET_PLANET, "Trái Đất", new[] { (int)item.IndexUI, (int)item.Template.Id, 0 }),
                    (CommandMenu.OPEN_RUONG_HUY_DIET_PLANET, "Namec", new[] { (int)item.IndexUI, (int)item.Template.Id, 1 }),
                    (CommandMenu.OPEN_RUONG_HUY_DIET_PLANET, "Xayda", new[] { (int)item.IndexUI, (int)item.Template.Id, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;
            case ItemNames.RUONG_SET_KICH_HOAT:
                if (player.GetSlotNullInBag() < 5)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_SET_KH_TD, "Trái Đất", null),
                    (CommandMenu.OPEN_SET_KH_NM, "Namec", null),
                    (CommandMenu.OPEN_SET_KH_XD, "Xayda", null),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;
            case ItemNames.RUONG_SKH_1_MON_NGAU_NHIEN:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_RUONG_SKH_PLANET, "Trái Đất", new[] { (int)item.IndexUI, 0 }),
                    (CommandMenu.OPEN_RUONG_SKH_PLANET, "Namec", new[] { (int)item.IndexUI, 1 }),
                    (CommandMenu.OPEN_RUONG_SKH_PLANET, "Xayda", new[] { (int)item.IndexUI, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;
            case ItemNames.RUONG_1_MON_SKH:
                if (player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return;
                }
                ShowConfirm(player, "Hãy chọn hành tinh bạn mong muốn ?",
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_PLANET, "Trái Đất", new[] { (int)item.IndexUI, 0 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_PLANET, "Namec", new[] { (int)item.IndexUI, 1 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_PLANET, "Xayda", new[] { (int)item.IndexUI, 2 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                break;
        }
    }

    private static void GiveChestReward(Player player, int itemId)
    {
        var reward = new Item((short)itemId) { Quantity = 1 };
        reward.SetDefaultOptions();
        player.AddItem(reward);
        player.Service.SendThongBao("Bạn nhận được vật phẩm từ rương");
    }

    private static void OpenDoHdRandom(Player player, int gender, int setkh)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] set = SetHd[gender];
        int itemId = set[Utils.Utils.NextInt(set.Length)];
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        if (setkh != -1)
        {
            AddOptionSkh(item, setkh);
            item.AddItemOption(new ItemOption(30, 0));
        }
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenTlRandom(Player player, int gender)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] set = SetThanLinh[gender];
        int itemId = set[Utils.Utils.NextInt(set.Length)];
        int typeSkh = RandomTypeSkh();
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][0], 0));
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][1], 0));
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenSkhRandom(Player player, int gender)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] set = SetKh[gender];
        int itemId = set[Utils.Utils.NextInt(set.Length)];
        int typeSkh = RandomTypeSkh();
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][0], 0));
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][1], 0));
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenChestOneItem7Star(Player player, int gender)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] items = OneItem7Star[gender];
        int itemId = items[Utils.Utils.NextInt(items.Length)];
        var reward = new Item((short)itemId) { Quantity = 1 };
        reward.SetDefaultOptions();
        bool found = false;
        foreach (var option in reward.ItemOptions)
        {
            if (option.Id == 107)
            {
                option.Param = 7;
                found = true;
                break;
            }
        }
        if (!found)
        {
            reward.AddItemOption(new ItemOption(107, 7));
        }
        player.AddItem(reward);
        player.Service.ServerMessage2("Bạn vừa nhận được " + reward.Template.Name);
    }

    private static void OpenSkhChoose(Player player, int gender, int itemIndex)
    {
        if (gender < 0 || gender > 2 || itemIndex < 0 || itemIndex >= SetKh[gender].Length)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int itemId = SetKh[gender][itemIndex];
        int typeSkh = RandomTypeSkh();
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][0], 0));
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][1], 0));
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenSkhBySetCuoiShop(Player player, int gender, int skhId)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] set = SetCuoi[gender];
        int itemId = set[Utils.Utils.NextInt(set.Length)];
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        AddOptionSkh(item, skhId);
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenSkhBySet(Player player, int gender, int skhId)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] set = SetKh[gender];
        int itemId = set[Utils.Utils.NextInt(set.Length)];
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        AddOptionSkh(item, skhId);
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenSkhBySetAndItem(Player player, int gender, int skhId, int itemIndex)
    {
        if (gender < 0 || gender > 2 || itemIndex < 0 || itemIndex >= SetKh[gender].Length)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int itemId = SetKh[gender][itemIndex];
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        AddOptionSkh(item, skhId);
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenDoTlKhRandom(Player player, int gender)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] set = SetThanLinh[gender];
        int itemId = set[Utils.Utils.NextInt(set.Length)];
        int typeSkh = RandomTypeSkh();
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][0], 0));
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][1], 0));
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        int index = player.GetIndexBagById(ItemNames.HOP_QUA_THAN_LINH);
        if (index >= 0)
        {
            player.RemoveItem(index, 1);
        }
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenDoCuoiKhRandom(Player player, int gender)
    {
        if (gender < 0 || gender > 2)
        {
            player.Service.ServerMessage2("Có lỗi khi nhận quà, vui lòng liên hệ admin để được hỗ trợ");
            return;
        }
        int[] set = SetCuoi[gender];
        int itemId = set[Utils.Utils.NextInt(set.Length)];
        int typeSkh = RandomTypeSkh();
        var item = new Item((short)itemId);
        item.SetDefaultOptions();
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][0], 0));
        item.AddItemOption(new ItemOption(SkhOptions[gender][typeSkh][1], 0));
        item.AddItemOption(new ItemOption(30, 0));
        player.AddItem(item);
        player.Service.ServerMessage2("Bạn vừa nhận được " + item.Template.Name);
    }

    private static void OpenSetHd(Player player, int gender, bool isSetKh, int idSkh)
    {
        if (player.GetSlotNullInBag() < 5)
        {
            player.Service.ServerMessage2("Hành trang đã đầy, bạn cần ít nhất 5 ô trống");
            return;
        }
        if (gender < 0 || gender > 2)
        {
            return;
        }
        foreach (int tempId in SetHd[gender])
        {
            var item = new Item((short)tempId) { IsLock = false };
            item.SetDefaultOptions();
            if (isSetKh && idSkh > 0)
            {
                AddOptionSkh(item, idSkh);
                item.AddItemOption(new ItemOption(30, 0));
            }
            item.Quantity = 1;
            player.AddItem(item);
        }
        player.Service.ServerMessage2("Bạn đã nhận được set thần linh tương ứng, hãy kiểm tra lại hành trang");
    }

    private static void OpenSetTl(Player player, int gender, bool isSetKh, int idSkh)
    {
        if (player.GetSlotNullInBag() < 5)
        {
            player.Service.ServerMessage2("Hành trang đã đầy, bạn cần ít nhất 5 ô trống");
            return;
        }
        if (gender < 0 || gender > 2)
        {
            return;
        }
        foreach (int tempId in SetThanLinh[gender])
        {
            var item = new Item((short)tempId) { IsLock = false, Quantity = 1 };
            item.SetDefaultOptions();
            if (isSetKh && idSkh > 0)
            {
                AddOptionSkh(item, idSkh);
                item.AddItemOption(new ItemOption(30, 0));
            }
            player.AddItem(item);
        }
        player.Service.ServerMessage2("Bạn đã nhận được set thần linh tương ứng, hãy kiểm tra lại hành trang");
    }

    private static void OpenSetDoCuoi(Player player, int gender, bool isSetKh, int idSkh, int star = 0)
    {
        if (player.GetSlotNullInBag() < 5)
        {
            player.Service.ServerMessage2("Hành trang đã đầy, bạn cần ít nhất 5 ô trống");
            return;
        }
        if (gender < 0 || gender > 2)
        {
            return;
        }
        foreach (int tempId in SetCuoi[gender])
        {
            var item = new Item((short)tempId) { IsLock = false, Quantity = 1 };
            item.SetDefaultOptions();
            if (isSetKh && idSkh > 0)
            {
                AddOptionSkh(item, idSkh);
                item.AddItemOption(new ItemOption(30, 0));
            }
            if (star > 0)
            {
                item.AddItemOption(new ItemOption(107, star));
            }
            player.AddItem(item);
        }
        player.Service.ServerMessage2("Bạn đã nhận được set đồ cuối tương ứng, hãy kiểm tra lại hành trang");
    }

    private static void Reward1Hd(Player player, int gender, int optionId)
    {
        if (gender < 0 || gender > 2)
        {
            return;
        }
        int[] set = SetHd[gender];
        int tempId = set[Utils.Utils.NextInt(set.Length)];
        var item = CreateHuyDiet(tempId, optionId);
        player.AddItem(item);
        player.Service.SendThongBao("Bạn nhận được " + item.Template.Name);
    }

    private static void RewardSetHd(Player player, int gender, int optionId)
    {
        if (gender < 0 || gender > 2)
        {
            return;
        }
        int[] set = SetHd[gender];
        if (player.GetSlotNullInBag() < set.Length)
        {
            player.Service.SendThongBao(BagFullMessage);
            return;
        }
        foreach (int tempId in set)
        {
            var item = CreateHuyDiet(tempId, optionId);
            player.AddItem(item);
        }
        player.Service.SendThongBao("Bạn nhận được set Hủy Diệt");
    }

    private static void RewardSetKh(Player player, int gender, int skhId)
    {
        if (gender < 0 || gender > 2)
        {
            return;
        }
        int[] set = SetKh[gender];
        if (player.GetSlotNullInBag() < set.Length)
        {
            player.Service.SendThongBao(BagFullMessage);
            return;
        }
        foreach (int tempId in set)
        {
            var item = new Item((short)tempId) { IsLock = false, Quantity = 1 };
            item.SetDefaultOptions();
            AddOptionSkh(item, skhId);
            item.AddItemOption(new ItemOption(30, 0));
            player.AddItem(item);
        }
        player.Service.SendThongBao("Bạn nhận được set Kích Hoạt");
    }

    private static (int Key, string Title, object? Payload)[] BuildSetMenu(int key, int index1, int gender, string labelPrefix)
    {
        var labels = SetLabels[gender];
        return new (int Key, string Title, object? Payload)[]
        {
            (key, labelPrefix + labels[0].Label, new[] { index1, gender, labels[0].Id }),
            (key, labelPrefix + labels[1].Label, new[] { index1, gender, labels[1].Id }),
            (key, labelPrefix + labels[2].Label, new[] { index1, gender, labels[2].Id }),
            (CommandMenu.CANCEL, "Đóng", null)
        };
    }

    private static void ShowSetSubMenu(Player player, int key, int index1, int gender, string say)
    {
        if (gender < 0 || gender > 2)
        {
            return;
        }
        ShowConfirm(player, say, BuildSetMenu(key, index1, gender, string.Empty));
    }

    public static bool HandleConfirmMenu(Player player, MenuEntry entry, short npcTemplateId, short avatar)
    {
        if (player is null || entry is null)
        {
            return false;
        }
        int key = entry.Key;
        switch (key)
        {
            case 1135:
            case 1136:
            case 1137:
                GetDoTanThu(player, key - 1135, 2175, 4);
                return true;

            case 1187:
            case 1188:
            case 1189:
                GetDoTanThu(player, key - 1187, 2374, 3);
                return true;

            case 1168:
            {
                var payload = GetPayloadInts(entry.Payload);
                int select = payload is { Length: > 0 } ? payload[0] : 0;
                int index = player.GetIndexBagById(2243);
                if (index < 0)
                {
                    player.Service.SendThongBao("Bạn không đủ Nước ma thuật");
                    return true;
                }
                if (select == 4 && player.GetSlotNullInBag() < 3)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return true;
                }
                if (select == 5 && player.GetSlotNullInBag() < 1)
                {
                    player.Service.SendThongBao(BagFullMessage);
                    return true;
                }
                player.RemoveItem(index, 1);
                if (select is >= 0 and <= 3)
                {
                    player.SetItemTime(
                        ItemTimeNames.DA_MA_THUAT_SELECT1 + select,
                        419 + select,
                        1800);
                    player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
                    player.Service.LoadPoint();
                    player.BroadcastLoadBody();
                }
                else if (select == 4)
                {
                    foreach (int id in new[] { 1021, 1022, 1023 })
                    {
                        var item = new Item((short)id) { Quantity = 2 };
                        player.AddItem(item);
                    }
                    player.Service.SendThongBao("Bạn nhận được x2 Item cấp 2 mỗi loại");
                }
                else if (select == 5)
                {
                    var ticket = new Item(1994) { Quantity = 1 };
                    player.AddItem(ticket);
                    player.Service.SendThongBao("Bạn nhận được Vé đổi nội tại");
                }
                return true;
            }

            case CommandMenu.UOC_RONG_THIEN_MENH_1:
            case CommandMenu.UOC_RONG_THIEN_MENH_2:
            case CommandMenu.UOC_RONG_THIEN_MENH_3:
            case CommandMenu.UOC_RONG_THIEN_MENH_4:
            case CommandMenu.UOC_RONG_THIEN_MENH_5:
            case CommandMenu.UOC_RONG_THIEN_MENH_6:
            case CommandMenu.UOC_RONG_THIEN_MENH_7:
            {
                int type = key switch
                {
                    CommandMenu.UOC_RONG_THIEN_MENH_1 => 1,
                    CommandMenu.UOC_RONG_THIEN_MENH_2 => 2,
                    CommandMenu.UOC_RONG_THIEN_MENH_3 => 3,
                    CommandMenu.UOC_RONG_THIEN_MENH_4 => 4,
                    CommandMenu.UOC_RONG_THIEN_MENH_5 => 5,
                    CommandMenu.UOC_RONG_THIEN_MENH_6 => 6,
                    _ => 7
                };
                WishThienMenh(player, type);
                return true;
            }

            case CommandMenu.UOC_RONG_LOC_PHAT_1:
            case CommandMenu.UOC_RONG_LOC_PHAT_2:
            case CommandMenu.UOC_RONG_LOC_PHAT_3:
            case CommandMenu.UOC_RONG_LOC_PHAT_4:
            case CommandMenu.UOC_RONG_LOC_PHAT_5:
            case CommandMenu.UOC_RONG_LOC_PHAT_7:
            {
                int type = key switch
                {
                    CommandMenu.UOC_RONG_LOC_PHAT_1 => 1,
                    CommandMenu.UOC_RONG_LOC_PHAT_2 => 2,
                    CommandMenu.UOC_RONG_LOC_PHAT_3 => 3,
                    CommandMenu.UOC_RONG_LOC_PHAT_4 => 4,
                    CommandMenu.UOC_RONG_LOC_PHAT_5 => 5,
                    _ => 7
                };
                WishLocPhat(player, type);
                return true;
            }

            case CommandMenu.UOC_RONG_LOC_PHAT_6:
            {
                for (int id = 925; id <= 931; id++)
                {
                    if (player.GetIndexBagById(id) == -1)
                    {
                        player.Service.SendThongBao("Thu thập đủ 7 viên ngọc rồng Lộc Phát để thực hiện điều ước");
                        return true;
                    }
                }
                var entries = new List<(int Key, string Title, object? Payload)>();
                foreach (var template in SpecialSkillService.GetListSpecialSkill(player.Gender))
                {
                    entries.Add((CommandMenu.CHANGE_NOI_TAI,
                        template.Info.Replace("#", template.Max + "%"),
                        template.Id));
                }
                ShowConfirm(player, "Hãy chọn nội tại bạn mong muốn", entries.ToArray());
                return true;
            }

            case CommandMenu.CHANGE_NOI_TAI:
            {
                int index = player.GetIndexBagById(1994);
                if (index < 0)
                {
                    player.Service.SendThongBao("Bạn không đủ Vé đổi nội tại");
                    return true;
                }
                var payload = GetPayloadInts(entry.Payload);
                int skillId = payload is { Length: > 0 } ? payload[0] : 0;
                var template = SpecialSkillService.FindTemplate(skillId);
                if (template is null)
                {
                    return true;
                }
                player.RemoveItem(index, 1);
                SpecialSkillService.SetSelected(player, template);
                player.SaveData();
                player.Service.SendThongBao("Bạn vừa nhận được nội tại " + entry.Title);
                return true;
            }

            case CommandMenu.MON_TLKH_TD:
                OpenDoTlKhRandom(player, 0);
                return true;
            case CommandMenu.MON_TLKH_NM:
                OpenDoTlKhRandom(player, 1);
                return true;
            case CommandMenu.MON_TLKH_XD:
                OpenDoTlKhRandom(player, 2);
                return true;

            case CommandMenu.OPEN_SET_HD_TD:
                if (RemoveBagItemByTemplate(player, 2300)) OpenSetHd(player, 0, false, -1);
                return true;
            case CommandMenu.OPEN_SET_HD_NM:
                if (RemoveBagItemByTemplate(player, 2300)) OpenSetHd(player, 1, false, -1);
                return true;
            case CommandMenu.OPEN_SET_HD_XD:
                if (RemoveBagItemByTemplate(player, 2300)) OpenSetHd(player, 2, false, -1);
                return true;

            case CommandMenu.OPEN_1_HD_TD:
                if (RemoveBagItemByTemplate(player, 2301)) OpenDoHdRandom(player, 0, -1);
                return true;
            case CommandMenu.OPEN_1_HD_NM:
                if (RemoveBagItemByTemplate(player, 2301)) OpenDoHdRandom(player, 1, -1);
                return true;
            case CommandMenu.OPEN_1_HD_XD:
                if (RemoveBagItemByTemplate(player, 2301)) OpenDoHdRandom(player, 2, -1);
                return true;

            case CommandMenu.OPEN_1_CUOI_TD:
                if (RemoveBagItemByTemplate(player, 2302)) OpenDoCuoiKhRandom(player, 0);
                return true;
            case CommandMenu.OPEN_1_CUOI_NM:
                if (RemoveBagItemByTemplate(player, 2302)) OpenDoCuoiKhRandom(player, 1);
                return true;
            case CommandMenu.OPEN_1_CUOI_XD:
                if (RemoveBagItemByTemplate(player, 2302)) OpenDoCuoiKhRandom(player, 2);
                return true;

            case CommandMenu.OPEN_1_SKH_TD:
                if (RemoveBagItemByTemplate(player, 2303)) OpenSkhRandom(player, 0);
                return true;
            case CommandMenu.OPEN_1_SKH_NM:
                if (RemoveBagItemByTemplate(player, 2303)) OpenSkhRandom(player, 1);
                return true;
            case CommandMenu.OPEN_1_SKH_XD:
                if (RemoveBagItemByTemplate(player, 2303)) OpenSkhRandom(player, 2);
                return true;

            case CommandMenu.OPEN_1_TL_TD:
                if (RemoveBagItemByTemplate(player, 2304)) OpenTlRandom(player, 0);
                return true;
            case CommandMenu.OPEN_1_TL_NM:
                if (RemoveBagItemByTemplate(player, 2304)) OpenTlRandom(player, 1);
                return true;
            case CommandMenu.OPEN_1_TL_XD:
                if (RemoveBagItemByTemplate(player, 2304)) OpenTlRandom(player, 2);
                return true;

            case CommandMenu.OPEN_RUONG_HUY_DIET_PLANET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 3 })
                {
                    return true;
                }
                int index1 = payload[0];
                int itemId = payload[1];
                int gender = payload[2];
                ShowConfirm(player, "Hãy chọn chỉ số bạn muốn ?",
                    (CommandMenu.OPEN_RUONG_HUY_DIET_OPTION, "HP", new[] { index1, itemId, gender, 77 }),
                    (CommandMenu.OPEN_RUONG_HUY_DIET_OPTION, "KI", new[] { index1, itemId, gender, 103 }),
                    (CommandMenu.OPEN_RUONG_HUY_DIET_OPTION, "SD", new[] { index1, itemId, gender, 50 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                return true;
            }

            case CommandMenu.OPEN_RUONG_HUY_DIET_OPTION:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 4 })
                {
                    return true;
                }
                int index1 = payload[0];
                int itemId = payload[1];
                int gender = payload[2];
                int optionId = payload[3];
                var chest = GetBagItem(player, index1);
                if (chest is null)
                {
                    return true;
                }
                player.RemoveItem(index1, 1);
                if (itemId == ItemNames.RUONG_1_MON_HUY_DIET)
                {
                    Reward1Hd(player, gender, optionId);
                }
                else
                {
                    RewardSetHd(player, gender, optionId);
                }
                return true;
            }

            case CommandMenu.OPEN_RUONG_SKH_PLANET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 2 })
                {
                    return true;
                }
                int index1 = payload[0];
                int gender = payload[1];
                ShowConfirm(player, "Hãy chọn món bạn muốn?",
                    (CommandMenu.OPEN_RUONG_SKH_ITEM, "Áo", new[] { index1, gender, 0 }),
                    (CommandMenu.OPEN_RUONG_SKH_ITEM, "Quần", new[] { index1, gender, 1 }),
                    (CommandMenu.OPEN_RUONG_SKH_ITEM, "Găng", new[] { index1, gender, 2 }),
                    (CommandMenu.OPEN_RUONG_SKH_ITEM, "Giày", new[] { index1, gender, 3 }),
                    (CommandMenu.OPEN_RUONG_SKH_ITEM, "Rada", new[] { index1, gender, 4 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                return true;
            }

            case CommandMenu.OPEN_RUONG_SKH_ITEM:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 3 })
                {
                    return true;
                }
                int index1 = payload[0];
                int gender = payload[1];
                int itemIndex = payload[2];
                var chest = GetBagItem(player, index1);
                if (chest is null)
                {
                    return true;
                }
                player.RemoveItem(index1, 1);
                OpenSkhChoose(player, gender, itemIndex);
                return true;
            }

            case CommandMenu.OPEN_RUONG_SKH_NGAU_PLANET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 2 })
                {
                    return true;
                }
                ShowSetSubMenu(player, CommandMenu.OPEN_RUONG_SKH_NGAU_SET,
                    payload[0], payload[1], "Hãy chọn set bạn mong muốn ?");
                return true;
            }

            case CommandMenu.OPEN_RUONG_SKH_NGAU_SET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 3 })
                {
                    return true;
                }
                var chest = GetBagItem(player, payload[0]);
                if (chest is null)
                {
                    return true;
                }
                player.RemoveItem(payload[0], 1);
                OpenSkhBySet(player, payload[1], payload[2]);
                return true;
            }

            case CommandMenu.OPEN_RUONG_KICH_HOAT_CUOI_PLANET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 2 })
                {
                    return true;
                }
                int index1 = payload[0];
                int gender = payload[1];
                var chest = GetBagItem(player, index1);
                if (chest is null || chest.Template.Id != ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN)
                {
                    return true;
                }
                if (gender < 0 || gender > 2)
                {
                    return true;
                }
                ShowSetSubMenu(player, CommandMenu.OPEN_RUONG_KICH_HOAT_CUOI_SET,
                    index1, gender, "Hãy chọn chỉ số kích hoạt bạn mong muốn?");
                return true;
            }

            case CommandMenu.OPEN_RUONG_KICH_HOAT_CUOI_SET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 3 })
                {
                    return true;
                }
                int index1 = payload[0];
                int gender = payload[1];
                int skhId = payload[2];
                var chest = GetBagItem(player, index1);
                if (chest is null || chest.Template.Id != ItemNames.RUONG_1_MON_KICH_HOAT_CUOI_SHOP_NGAU_NHIEN)
                {
                    return true;
                }
                player.RemoveItem(index1, 1);
                OpenSkhBySetCuoiShop(player, gender, skhId);
                return true;
            }

            case CommandMenu.OPEN_RUONG_CAI_TRANG_OPTION:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 2 })
                {
                    return true;
                }
                int index1 = payload[0];
                int optionId = payload[1];
                var chest = GetBagItem(player, index1);
                if (chest is null || chest.Template.Id != ItemNames.RUONG_CAI_TRANG_10_OPTION)
                {
                    return true;
                }
                int percent = -1;
                foreach (var option in chest.ItemOptions)
                {
                    if (option.Id == 237)
                    {
                        percent = option.Param;
                        break;
                    }
                }
                if (percent < 0)
                {
                    player.Service.ServerMessage2("Rương không hợp lệ");
                    return true;
                }
                player.RemoveItem(index1, 1);
                var costume = new Item(ItemNames.CAI_TRANG_GOKU_AO_CO_VIET_NAM) { Quantity = 1 };
                costume.AddItemOption(new ItemOption(77, percent));
                costume.AddItemOption(new ItemOption(103, percent));
                costume.AddItemOption(new ItemOption(50, percent));
                costume.AddItemOption(new ItemOption(optionId, 10));
                costume.AddItemOption(new ItemOption(30, 0));
                player.AddItem(costume);
                player.Service.ServerMessage2("Bạn vừa nhận được " + costume.Template.Name);
                return true;
            }

            case CommandMenu.OPEN_RUONG_NGOC_BOI_OPTION:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 2 })
                {
                    return true;
                }
                int index1 = payload[0];
                int optionId = payload[1];
                var chest = GetBagItem(player, index1);
                if (chest is null || chest.Template.Id != ItemNames.RUONG_NGOC_BOI_5_OPTION)
                {
                    return true;
                }
                player.RemoveItem(index1, 1);
                var amulet = new Item(ItemNames.HAC_HOA_AN) { Quantity = 1 };
                amulet.AddItemOption(new ItemOption(77, 10));
                amulet.AddItemOption(new ItemOption(103, 10));
                amulet.AddItemOption(new ItemOption(50, 10));
                amulet.AddItemOption(new ItemOption(optionId, 5));
                amulet.AddItemOption(new ItemOption(30, 0));
                player.AddItem(amulet);
                player.Service.ServerMessage2("Bạn vừa nhận được " + amulet.Template.Name);
                return true;
            }

            case CommandMenu.OPEN_RUONG_1_MON_7_SAO_PLANET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 2 })
                {
                    return true;
                }
                int index1 = payload[0];
                int gender = payload[1];
                var chest = GetBagItem(player, index1);
                if (chest is null || chest.Template.Id != ItemNames.RUONG_1_MON_7_SAO)
                {
                    return true;
                }
                player.RemoveItem(index1, 1);
                OpenChestOneItem7Star(player, gender);
                return true;
            }

            case CommandMenu.OPEN_RUONG_1_MON_SKH_PLANET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 2 })
                {
                    return true;
                }
                ShowSetSubMenu(player, CommandMenu.OPEN_RUONG_1_MON_SKH_SET,
                    payload[0], payload[1], "Hãy chọn set bạn mong muốn ?");
                return true;
            }

            case CommandMenu.OPEN_RUONG_1_MON_SKH_SET:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 3 })
                {
                    return true;
                }
                int index1 = payload[0];
                int gender = payload[1];
                int skhId = payload[2];
                ShowConfirm(player, "Hãy chọn món bạn muốn?",
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_ITEM, "Áo", new[] { index1, gender, skhId, 0 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_ITEM, "Quần", new[] { index1, gender, skhId, 1 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_ITEM, "Găng", new[] { index1, gender, skhId, 2 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_ITEM, "Giày", new[] { index1, gender, skhId, 3 }),
                    (CommandMenu.OPEN_RUONG_1_MON_SKH_ITEM, "Rada", new[] { index1, gender, skhId, 4 }),
                    (CommandMenu.CANCEL, "Đóng", null));
                return true;
            }

            case CommandMenu.OPEN_RUONG_1_MON_SKH_ITEM:
            {
                var payload = GetPayloadInts(entry.Payload);
                if (payload is not { Length: >= 4 })
                {
                    return true;
                }
                int index1 = payload[0];
                int gender = payload[1];
                int skhId = payload[2];
                int itemIndex = payload[3];
                var chest = GetBagItem(player, index1);
                if (chest is null)
                {
                    return true;
                }
                player.RemoveItem(index1, 1);
                OpenSkhBySetAndItem(player, gender, skhId, itemIndex);
                return true;
            }

            case CommandMenu.OPEN_SET_TL_TD_KH:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_TL_TD_KH + 1, 0, 0, "Hãy chọn set thần linh bạn mong muốn ?");
                return true;
            case CommandMenu.OPEN_SET_TL_NM_KH:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_TL_NM_KH + 1, 0, 1, "Hãy chọn set thần linh bạn mong muốn ?");
                return true;
            case CommandMenu.OPEN_SET_TL_XD_KH:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_TL_XD_KH + 1, 0, 2, "Hãy chọn set thần linh bạn mong muốn ?");
                return true;

            case CommandMenu.OPEN_SET_TL_TD_KH + 1:
            case CommandMenu.OPEN_SET_TL_TD_KH + 2:
            case CommandMenu.OPEN_SET_TL_TD_KH + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_TL_TD_KH + 1);
                int skhId = SetLabels[0][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_THAN_LINH_KICH_HOAT))
                {
                    OpenSetTl(player, 0, true, skhId);
                }
                return true;
            }
            case CommandMenu.OPEN_SET_TL_NM_KH + 1:
            case CommandMenu.OPEN_SET_TL_NM_KH + 2:
            case CommandMenu.OPEN_SET_TL_NM_KH + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_TL_NM_KH + 1);
                int skhId = SetLabels[1][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_THAN_LINH_KICH_HOAT))
                {
                    OpenSetTl(player, 1, true, skhId);
                }
                return true;
            }
            case CommandMenu.OPEN_SET_TL_XD_KH + 1:
            case CommandMenu.OPEN_SET_TL_XD_KH + 2:
            case CommandMenu.OPEN_SET_TL_XD_KH + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_TL_XD_KH + 1);
                int skhId = SetLabels[2][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_THAN_LINH_KICH_HOAT))
                {
                    OpenSetTl(player, 2, true, skhId);
                }
                return true;
            }

            case CommandMenu.OPEN_SET_CUOI_TD_KH:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_CUOI_TD_KH + 1, 0, 0, "Hãy chọn set bạn mong muốn ?");
                return true;
            case CommandMenu.OPEN_SET_CUOI_NM_KH:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_CUOI_NM_KH + 1, 0, 1, "Hãy chọn set bạn mong muốn ?");
                return true;
            case CommandMenu.OPEN_SET_CUOI_XD_KH:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_CUOI_XD_KH + 1, 0, 2, "Hãy chọn set bạn mong muốn ?");
                return true;

            case CommandMenu.OPEN_SET_CUOI_TD_KH + 1:
            case CommandMenu.OPEN_SET_CUOI_TD_KH + 2:
            case CommandMenu.OPEN_SET_CUOI_TD_KH + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_CUOI_TD_KH + 1);
                int skhId = SetLabels[0][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_KICH_HOAT))
                {
                    OpenSetDoCuoi(player, 0, true, skhId);
                }
                return true;
            }
            case CommandMenu.OPEN_SET_CUOI_NM_KH + 1:
            case CommandMenu.OPEN_SET_CUOI_NM_KH + 2:
            case CommandMenu.OPEN_SET_CUOI_NM_KH + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_CUOI_NM_KH + 1);
                int skhId = SetLabels[1][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_KICH_HOAT))
                {
                    OpenSetDoCuoi(player, 1, true, skhId);
                }
                return true;
            }
            case CommandMenu.OPEN_SET_CUOI_XD_KH + 1:
            case CommandMenu.OPEN_SET_CUOI_XD_KH + 2:
            case CommandMenu.OPEN_SET_CUOI_XD_KH + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_CUOI_XD_KH + 1);
                int skhId = SetLabels[2][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_KICH_HOAT))
                {
                    OpenSetDoCuoi(player, 2, true, skhId);
                }
                return true;
            }

            case CommandMenu.OPEN_SET_KH_TD:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_KH_TD + 1, 0, 0, "Hãy chọn set bạn mong muốn ?");
                return true;
            case CommandMenu.OPEN_SET_KH_NM:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_KH_NM + 1, 0, 1, "Hãy chọn set bạn mong muốn ?");
                return true;
            case CommandMenu.OPEN_SET_KH_XD:
                ShowSetSubMenu(player, CommandMenu.OPEN_SET_KH_XD + 1, 0, 2, "Hãy chọn set bạn mong muốn ?");
                return true;

            case CommandMenu.OPEN_SET_KH_TD + 1:
            case CommandMenu.OPEN_SET_KH_TD + 2:
            case CommandMenu.OPEN_SET_KH_TD + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_KH_TD + 1);
                int skhId = SetLabels[0][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_SET_KICH_HOAT))
                {
                    RewardSetKh(player, 0, skhId);
                }
                return true;
            }
            case CommandMenu.OPEN_SET_KH_NM + 1:
            case CommandMenu.OPEN_SET_KH_NM + 2:
            case CommandMenu.OPEN_SET_KH_NM + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_KH_NM + 1);
                int skhId = SetLabels[1][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_SET_KICH_HOAT))
                {
                    RewardSetKh(player, 1, skhId);
                }
                return true;
            }
            case CommandMenu.OPEN_SET_KH_XD + 1:
            case CommandMenu.OPEN_SET_KH_XD + 2:
            case CommandMenu.OPEN_SET_KH_XD + 3:
            {
                int idx = key - (CommandMenu.OPEN_SET_KH_XD + 1);
                int skhId = SetLabels[2][idx].Id;
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_SET_KICH_HOAT))
                {
                    RewardSetKh(player, 2, skhId);
                }
                return true;
            }

            case CommandMenu.OPEN_SET_TL_TD:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_THAN_LINH)) OpenSetTl(player, 0, false, -1);
                return true;
            case CommandMenu.OPEN_SET_TL_NM:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_THAN_LINH)) OpenSetTl(player, 1, false, -1);
                return true;
            case CommandMenu.OPEN_SET_TL_XD:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_THAN_LINH)) OpenSetTl(player, 2, false, -1);
                return true;

            case CommandMenu.OPEN_SET_CUOI_TD_6S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_6_SAO)) OpenSetDoCuoi(player, 0, false, -1, 6);
                return true;
            case CommandMenu.OPEN_SET_CUOI_NM_6S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_6_SAO)) OpenSetDoCuoi(player, 1, false, -1, 6);
                return true;
            case CommandMenu.OPEN_SET_CUOI_XD_6S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_6_SAO)) OpenSetDoCuoi(player, 2, false, -1, 6);
                return true;

            case CommandMenu.OPEN_SET_CUOI_TD_5S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_5_SAO)) OpenSetDoCuoi(player, 0, false, -1, 5);
                return true;
            case CommandMenu.OPEN_SET_CUOI_NM_5S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_5_SAO)) OpenSetDoCuoi(player, 1, false, -1, 5);
                return true;
            case CommandMenu.OPEN_SET_CUOI_XD_5S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_5_SAO)) OpenSetDoCuoi(player, 2, false, -1, 5);
                return true;

            case CommandMenu.OPEN_SET_CUOI_TD_7S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_7_SAO)) OpenSetDoCuoi(player, 0, false, -1, 7);
                return true;
            case CommandMenu.OPEN_SET_CUOI_NM_7S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_7_SAO)) OpenSetDoCuoi(player, 1, false, -1, 7);
                return true;
            case CommandMenu.OPEN_SET_CUOI_XD_7S:
                if (RemoveBagItemByTemplate(player, ItemNames.RUONG_DO_CUOI_7_SAO)) OpenSetDoCuoi(player, 2, false, -1, 7);
                return true;

            case CommandMenu.TELE_NR_NAMEC_1_SAO:
            case CommandMenu.TELE_NR_NAMEC_2_SAO:
            case CommandMenu.TELE_NR_NAMEC_3_SAO:
            case CommandMenu.TELE_NR_NAMEC_4_SAO:
            case CommandMenu.TELE_NR_NAMEC_5_SAO:
            case CommandMenu.TELE_NR_NAMEC_6_SAO:
            case CommandMenu.TELE_NR_NAMEC_7_SAO:
                return true;

            default:
                return false;
        }
    }
}
