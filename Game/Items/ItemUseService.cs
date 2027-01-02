// ============================================================================
// Tệp: ItemUseService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ sử dụng vật phẩm: trang bị, đậu thần, sách kỹ năng, ngọc
//            rồng, bán thỏi vàng, sắp xếp hành trang và rương đồ.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Events;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Minigames;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Items;

/// <summary>Thông tin một cuốn sách kỹ năng tương ứng với vật phẩm.</summary>
public sealed class SkillBook
{
    public int Id { get; }
    public int Level { get; }
    public long StudyTime { get; }

    public SkillBook(int id, int level, long studyTime)
    {
        Id = id;
        Level = level;
        StudyTime = studyTime;
    }
}

/// <summary>Nghiệp vụ dùng vật phẩm trong hành trang / trang bị.</summary>
public static partial class ItemUseService
{
    private const long Minute = 60 * 1000L;
    private const long Hour = 60 * Minute;
    private const long Day = 24 * Hour;

    private static readonly Dictionary<int, SkillBook> Books = BuildBooks();

    private static Dictionary<int, SkillBook> BuildBooks()
    {
        var map = new Dictionary<int, SkillBook>();
        void Add(int from, int to, int skillId, long[] times, int skip = -1)
        {
            int level = 1;
            for (int id = from; id <= to; id++)
            {
                if (id == skip)
                {
                    continue;
                }
                long time = level - 1 < times.Length ? times[level - 1] : 0;
                map[id] = new SkillBook(skillId, level, time);
                level++;
            }
        }

        // Sách kỹ năng theo từng nhân vật (dữ liệu gốc)
        Add(66, 72, 0, new[] { 0L, 5 * Minute, 15 * Minute, Hour, 12 * Hour, 24 * Hour, 36 * Hour });
        Add(79, 84, 2, new[] { 0L, 5 * Minute, 15 * Minute, Hour, 12 * Hour, 24 * Hour });
        map[86] = new SkillBook(2, 7, 36 * Hour);
        Add(87, 93, 4, new[] { 0L, 5 * Minute, 15 * Minute, Hour, 12 * Hour, 24 * Hour, 36 * Hour });
        Add(94, 100, 1, new[] { 5 * Minute, 10 * Minute, 30 * Minute, 2 * Hour, 18 * Hour, 36 * Hour, 2 * Day });
        Add(101, 107, 3, new[] { 5 * Minute, 10 * Minute, 30 * Minute, 2 * Hour, 18 * Hour, 36 * Hour, 2 * Day });
        Add(108, 114, 5, new[] { 5 * Minute, 10 * Minute, 30 * Minute, 2 * Hour, 18 * Hour, 36 * Hour, 2 * Day });
        Add(115, 121, 6, new[] { 15 * Minute, Hour, 2 * Hour, 8 * Hour, 24 * Hour, 2 * Day, 5 * Day });
        Add(122, 128, 7, new[] { 15 * Minute, Hour, 2 * Hour, 8 * Hour, 24 * Hour, 2 * Day, 5 * Day });
        Add(129, 135, 8, new[] { 15 * Minute, Hour, 2 * Hour, 8 * Hour, 24 * Hour, 2 * Day, 5 * Day });
        Add(300, 306, 9, new[] { 8 * Hour, Day, 2 * Day, 5 * Day, 8 * Day, 12 * Day, 16 * Day });
        Add(307, 313, 10, new[] { 8 * Hour, Day, 2 * Day, 5 * Day, 8 * Day, 12 * Day, 16 * Day });
        Add(328, 334, 11, new[] { 8 * Hour, Day, 2 * Day, 5 * Day, 8 * Day, 12 * Day, 16 * Day });
        Add(335, 341, 12, new[] { 8 * Hour, Day, 2 * Day, 5 * Day, 8 * Day, 12 * Day, 16 * Day });
        Add(314, 320, 13, new[] { 8 * Hour, Day, 2 * Day, 5 * Day, 8 * Day, 12 * Day, 16 * Day });
        Add(321, 327, 14, new[] { 8 * Hour, Day, 2 * Day, 5 * Day, 8 * Day, 12 * Day, 16 * Day });
        Add(434, 440, 19, new[] { Day, 2 * Day, 4 * Day, 7 * Day, 10 * Day, 14 * Day, 20 * Day });
        Add(474, 480, 18, new[] { Day, 2 * Day, 4 * Day, 7 * Day, 10 * Day, 14 * Day, 20 * Day });
        Add(481, 487, 17, new[] { Day, 2 * Day, 4 * Day, 7 * Day, 10 * Day, 14 * Day, 20 * Day });
        Add(488, 494, 20, new[] { Day, 2 * Day, 4 * Day, 7 * Day, 10 * Day, 14 * Day, 20 * Day });
        Add(495, 501, 22, new[] { Day, 2 * Day, 4 * Day, 7 * Day, 10 * Day, 14 * Day, 20 * Day });
        Add(502, 508, 23, new[] { Day, 2 * Day, 4 * Day, 7 * Day, 10 * Day, 14 * Day, 20 * Day });
        Add(509, 515, 21, new[] { Day, 2 * Day, 4 * Day, 7 * Day, 10 * Day, 14 * Day, 20 * Day });
        return map;
    }

    public static SkillBook? GetSkillBook(int itemId)
        => Books.TryGetValue(itemId, out var book) ? book : null;

    /// <summary>Tìm cấp độ kỹ năng theo mã kỹ năng và cấp, ưu tiên lớp nhân vật hiện tại.</summary>
    public static Skill? FindPlayerSkill(Player player, int skillId, int level)
    {
        var data = ServerData.Current;
        if (data is null)
        {
            return null;
        }
        Skill? skill = data.FindSkill(player.ClassId, skillId, level);
        if (skill is not null)
        {
            return skill;
        }
        for (int i = 0; i < data.Classes.Count; i++)
        {
            skill = data.FindSkill(i, skillId, level);
            if (skill is not null)
            {
                return skill;
            }
        }
        return null;
    }

    public static bool IsAoHuyDiet(int id) => id is 650 or 652 or 654;
    public static bool IsQuanHuyDiet(int id) => id is 651 or 653 or 655;
    public static bool IsGangHuyDiet(int id) => id is 657 or 659 or 661;
    public static bool IsGiayHuyDiet(int id) => id is 658 or 660 or 662;
    public static bool IsNhanHuyDiet(int id) => id == 656;

    /// <summary>Trang bị Hủy Diệt (id 650..662).</summary>
    public static bool IsHuyDiet(int id)
        => IsAoHuyDiet(id) || IsQuanHuyDiet(id) || IsGangHuyDiet(id) || IsGiayHuyDiet(id) || IsNhanHuyDiet(id);

    /// <summary>Trang bị Hủy Diệt dùng cho cộng chỉ số ngẫu nhiên khi mua.</summary>
    public static bool IsDoHD(int templateId) => IsHuyDiet(templateId);

    /// <summary>Vật phẩm dành riêng cho đệ tử.</summary>
    public static bool IsDeTu(ItemTemplate? template)
    {
        if (template is null)
        {
            return false;
        }
        if (template.Id == 547 || template.Id == 548)
        {
            return false;
        }
        return template.Id == 547 || template.Id == 548 || template.Id == 932 || template.Id == 2254
            || template.Type == 36 || template.Id == 942 || template.Id == 2152;
    }

    /// <summary>Thức ăn dùng để mua đồ Hủy Diệt.</summary>
    public static bool IsFood(int itemId) => itemId is 663 or 664 or 665 or 666 or 667;

    /// <summary>Tìm thức ăn có số lượng từ 99 trở lên trong hành trang.</summary>
    public static int GetThucAn(Player player)
    {
        foreach (var item in player.ItemBag)
        {
            if (item is not null && IsFood(item.Template.Id) && item.Quantity >= 99)
            {
                return item.Template.Id;
            }
        }
        return -1;
    }

    /// <summary>Mã đồ thần linh tương ứng với trang bị Hủy Diệt.</summary>
    public static int ShopBillByGender(int huyDietId)
    {
        return huyDietId is >= 650 and <= 662 ? huyDietId - 95 : 0;
    }

    /// <summary>Kiểm tra người chơi đang sở hữu cải trang Quy Lão Kame vĩnh viễn.</summary>
    public static bool FindQuyLaoKame(Player player)
    {
        return CheckQuyLaoKame(player.ItemBody) || CheckQuyLaoKame(player.ItemBag) || CheckQuyLaoKame(player.ItemBox);
    }

    private static bool CheckQuyLaoKame(Item?[] items)
    {
        foreach (var item in items)
        {
            if (item is not null && item.Template.Id == 710 && !HasOption(item, 93))
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasOption(Item item, int optionId)
    {
        foreach (var option in item.ItemOptions)
        {
            if (option.Id == optionId)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Xử lý gói USE_ITEM từ máy khách.</summary>
    public static void UseItemMessage(Player player, Message message)
    {
        if (player is null || message is null)
        {
            return;
        }
        if (player.IsDead())
        {
            return;
        }
        if (player.IsTrading)
        {
            player.Service.SendThongBao("Không thể thực hiện khi đang giao dịch");
            return;
        }
        var reader = message.Reader;
        if (reader.Available < 3)
        {
            return;
        }
        byte type = reader.ReadByte();
        byte where = reader.ReadByte();
        byte index = reader.ReadByte();
        short templateID = -1;
        if (index == 255 && reader.Available >= 2)
        {
            templateID = reader.ReadShort();
        }
        UseItem(player, type, where, index, templateID);
    }

    /// <summary>Nghiệp vụ dùng vật phẩm (khuôn mẫu Player.useItem).</summary>
    public static void UseItem(Player player, byte type, byte where, byte index, short templateID)
    {
        int lookupIndex = index;
        if (templateID != -1)
        {
            lookupIndex = player.GetIndexBagById(templateID);
        }
        Item? item = null;
        if (lookupIndex >= 0)
        {
            if (where == 0)
            {
                item = lookupIndex < player.ItemBody.Length ? player.ItemBody[lookupIndex] : null;
            }
            else if (where == 1)
            {
                item = lookupIndex < player.ItemBag.Length ? player.ItemBag[lookupIndex] : null;
            }
        }
        if (item is null)
        {
            return;
        }
        int bagIndex = where == 1 ? lookupIndex : 0;

        if (type == 0)
        {
            if (TamThangBaEventService.UseItem(player, item))
            {
                return;
            }
            if (SummerBeachEventService.UseItem(player, item))
            {
                return;
            }
            if (NuocMiaEventService.UseItem(player, item))
            {
                return;
            }
            if (LuaThanEventService.UseItem(player, item))
            {
                return;
            }
            if (QuocKhanhService.UseItem(player, item))
            {
                return;
            }
            if (FishingService.UseItem(player, item))
            {
                return;
            }
            if (UseItemBonus(player, item))
            {
                player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
                player.Service.LoadPoint();
                return;
            }
            if (item.Template.Gender < 3 && item.Template.Gender != player.Gender)
            {
                player.Service.SendThongBao("Vật phẩm không phù hợp với hành tinh của bạn.");
                return;
            }
            if (item.Template.Require > player.Info.Power)
            {
                player.Service.SendThongBao("Sức mạnh không đủ để sử dụng.");
                return;
            }
            if (item.Template.Id == 454)
            {
                int porataIndex = player.GetIndexBagById(2379);
                if (porataIndex != -1)
                {
                    UseItem(player, type, where, (byte)porataIndex, 2379);
                    return;
                }
            }
            if (item.Template.Type == 7)
            {
                HandleSkillBook(player, item);
            }
            else if (item.Template.Type == 6)
            {
                UsePotion(player, item);
            }
            else if (item.Template.Type is 27 or 25)
            {
                TypeOrder(player, item);
            }
            else if (item.Template.Type == 29)
            {
                TypeItemTime(player, item);
            }
            else if (item.Template.Type == 11)
            {
                TypeClan(player, item);
            }
            else if (item.Template.Type == 22)
            {
                TypeItemMap(player, item, 0, type, where, index);
            }
            else if (item.Template.Type == 33)
            {
                UseCollectibleCard(player, item);
            }
            else if (item.Template.Type == 12)
            {
                TypeCallDragon(player, item);
            }
        }
        if (type == 1)
        {
            player.Service.UseItem(type, where, (byte)bagIndex, $"Bạn có chắc muốn hủy bỏ (mất luôn)\n{item.Template.Name} ?");
        }
        if (type == 2)
        {
            if (where == 0)
            {
                if (lookupIndex >= 0 && lookupIndex < player.ItemBody.Length)
                {
                    player.ItemBody[lookupIndex] = null;
                }
                player.Service.SetItemBody();
                player.RefreshEquip(false, false);
            }
            else
            {
                player.RemoveItem(lookupIndex, item.Quantity);
            }
        }
        if (type == 3)
        {
            if (item.Template.Type == 22)
            {
                TypeItemMap(player, item, 1, type, where, index);
            }
            if (item.Template.Type == 7)
            {
                HandleSkillBook(player, item);
            }
        }
        if (where == 1 && lookupIndex >= 0 && lookupIndex < player.ItemBag.Length && player.ItemBag[lookupIndex] is null)
        {
            player.SortBag(lookupIndex, true);
        }
    }

    private static void UsePotion(Player player, Item item)
    {
        long now = JavaTime.CurrentTimeMillis();
        if (now - player.LastUsePotion >= 10000)
        {
            player.LastUsePotion = now;
            int recovery = 0;
            if (item.ItemOptions.Count > 0)
            {
                ItemOption option = item.ItemOptions[0];
                if (option.Id == 48)
                {
                    recovery += option.Param;
                }
                if (option.Id == 2)
                {
                    recovery += option.Param * 1000;
                }
            }
            player.Info.Recovery(PlayerInfo.All, (long)recovery);
            player.Service.LoadHP();
            player.Service.LoadMP();
            DiscipleBotService.BroadcastPlayerLoadHP(player, 1);
            if (player.MyDisciple is { IsDisciple: true } bot && !bot.IsDead())
            {
                DiscipleBotService.HealFromMasterPotion(player, recovery, item);
            }
            player.RemoveItem(item.IndexUI, 1);
        }
    }

    /// <summary>Dùng sách kỹ năng theo ô vật phẩm được máy khách xác nhận.</summary>
    public static void UseBookSkill(Player player, Item item)
    {
        if (player is null || item is null || player.IsDead())
        {
            return;
        }
        HandleSkillBook(player, item);
    }

    private static void HandleSkillBook(Player player, Item item)
    {
        var book = GetSkillBook(item.Id);
        if (book is null)
        {
            return;
        }
        int skillId = book.Id;
        int level = book.Level;
        int indexSkill = -1;
        Skill? skillOld = null;
        for (int i = 0; i < player.Skills.Count; i++)
        {
            Skill skill = player.Skills[i];
            if (skill.Template is not null && skill.Template.Id == skillId)
            {
                skillOld = skill;
                indexSkill = i;
                break;
            }
        }
        if (skillOld is null)
        {
            if (level == 1)
            {
                Skill? skill = FindPlayerSkill(player, skillId, level);
                if (skill is not null)
                {
                    LearnSkill(player, skill, 0, -1, item);
                }
                else
                {
                    player.Service.SendThongBao("Bạn hãy học kỹ năng này trước.");
                }
            }
            else
            {
                player.Service.SendThongBao("Bạn hãy học kỹ năng này trước.");
            }
            return;
        }
        if (skillOld.Point + 1 == level)
        {
            Skill? skillNew = skillOld.Template?.FindSkill(level);
            if (skillNew is not null)
            {
                LearnSkill(player, skillNew, 1, indexSkill, item);
            }
        }
        else
        {
            int plevel = skillOld.Point + 1;
            int maxLevel = skillOld.Template?.Skills.Count ?? 0;
            if (plevel <= maxLevel)
            {
                player.Service.SendThongBao($"Bạn cần học chiêu {skillOld.Template?.Name} cấp {plevel}");
            }
            else
            {
                player.Service.SendThongBao($"{skillOld.Template?.Name} đã đạt cấp tối đa");
            }
        }
    }

    /// <summary>Học hoặc nâng cấp kỹ năng và tiêu hao sách.</summary>
    public static void LearnSkill(Player player, Skill skill, int type, int index, Item item)
    {
        if (type == 0)
        {
            player.Skills.Add(skill.Clone());
        }
        else if (type == 1 && index >= 0 && index < player.Skills.Count)
        {
            player.Skills[index] = skill.Clone();
        }
        player.Info.Recovery(PlayerInfo.All, (long)100);
        player.Service.LoadSkill();
        int itemIndex = item.IndexUI;
        player.RemoveItem(itemIndex, 1);
        player.Service.UpdateBag(itemIndex, 0);
        player.Service.SendThongBao($"Bạn học thành công {skill.Template.Name} cấp {skill.Point}");
        player.SaveData();
    }

    /// <summary>Xử lý dùng viên Ngọc Rồng 1 sao để triệu hồi Rồng Thần.</summary>
    public static void TypeCallDragon(Player player, Item item)
    {
        if (item.Id != 14)
        {
            return;
        }
        int mapId = player.Zone?.MapId ?? player.MapId;
        if (mapId != 0 && mapId != 7 && mapId != 14)
        {
            player.Service.SendThongBao("Hãy về làng để thực hiện");
            return;
        }
        int allBalls = 0;
        foreach (var bagItem in player.ItemBag)
        {
            if (bagItem is not null && bagItem.Id is >= 14 and <= 20)
            {
                allBalls |= 1 << (bagItem.Id - 14);
            }
        }
        if (allBalls == 0x7F)
        {
            player.Menus.Clear();
            player.Menus.Add(new MenuEntry(20006, "Gọi\nRồng Thần\n1 Sao"));
            player.Service.SendOpenUIConfirm(NpcNames.CON_MEO, "Bạn muốn gọi rồng thần ?", player.GetPetAvatar(), player.Menus.Select(m => m.Title).ToArray());
        }
        else
        {
            player.Service.SendThongBao("Hãy tập hợp đủ 7 viên Ngọc Rồng");
        }
    }

    /// <summary>Vật phẩm tiêu hao tăng hiệu ứng trong 10 phút.</summary>
    public static bool UseItemBonus(Player player, Item item)
    {
        if (item is null)
        {
            return false;
        }
        switch (item.Template.Id)
        {
            case 2262:
            case 2263:
            case 2264:
            case 2265:
            case 2266:
            case 2267:
            case 2270:
            case 2274:
            {
                int timeId = item.Template.Id switch
                {
                    2262 => 62,
                    2263 => 63,
                    2264 => 64,
                    2265 => 65,
                    2266 => 66,
                    2267 => 67,
                    2270 => 68,
                    _ => 69
                };
                player.SetItemTime(timeId, item.Template.IconId, 600);
                player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
                player.Service.LoadPoint();
                player.BroadcastLoadBody();
                player.RemoveItem(item.IndexUI, 1);
                return true;
            }
            case 2278:
            case 2279:
            case 2280:
            case 2281:
            case 2282:
            case 2283:
            case 2284:
            case 2285:
                player.SetItemTime(70 + (item.Template.Id - 2278), item.Template.IconId, 600);
                player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
                player.Service.LoadPoint();
                player.RemoveItem(item.IndexUI, 1);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Bán thỏi vàng trong hành trang lấy vàng.</summary>
    public static void SellGoldBar(Player player, long number)
    {
        if (number < 0)
        {
            player.Service.SendThongBao("Vui lòng nhập đúng số lượng");
            return;
        }
        if (number > int.MaxValue)
        {
            return;
        }
        if (player.IsTrading)
        {
            return;
        }
        int index = player.GetIndexBagById(457);
        if (index < 0)
        {
            player.Service.SendThongBao("Không tìm thấy thỏi vàng trong hành trang");
            return;
        }
        Item? item = index < player.ItemBag.Length ? player.ItemBag[index] : null;
        if (item is null)
        {
            return;
        }
        if (number > item.Quantity)
        {
            player.Service.SendThongBao("Số lượng không đủ");
            return;
        }
        player.RemoveItem(index, (int)number);
        long gold = 500_000_000L * number;
        player.AddGold(gold);
        player.Service.SetItemBag();
        player.SaveData();
        player.Service.SendThongBao($"Đã bán {player.Name} thu được {Utils.Utils.CurrencyFormat(gold)} vàng");
    }

    /// <summary>Tách một chồng vật phẩm trong hành trang theo gói NOT_MAP 40 (byte ô, int số lượng tách).</summary>
    public static void ItemSplit(Player player, Message message)
    {
        if (player is null || message is null)
        {
            return;
        }
        try
        {
            var reader = message.Reader;
            if (reader.Available < 5)
            {
                return;
            }
            int index = reader.ReadByte();
            int numSplit = reader.ReadInt();
            if (index < 0 || index >= player.ItemBag.Length)
            {
                return;
            }
            var item = player.ItemBag[index];
            if (item is null || item.IsNull() || item.Quantity <= 1)
            {
                return;
            }
            if (numSplit <= 0 || numSplit >= item.Quantity)
            {
                return;
            }
            int slot = -1;
            for (int i = 0; i < player.ItemBag.Length; i++)
            {
                if (player.ItemBag[i] is null)
                {
                    slot = i;
                    break;
                }
            }
            if (slot < 0)
            {
                player.Service.SendThongBao("Hành trang đã đầy");
                return;
            }
            var clone = item.Clone();
            clone.Quantity = numSplit;
            clone.IndexUI = slot;
            item.Quantity -= numSplit;
            player.ItemBag[slot] = clone;
            player.Service.SetItemBag();
        }
        catch (Exception ex)
        {
            Log.Error("ItemUseService.ItemSplit", ex);
        }
    }

    /// <summary>Sắp xếp hành trang: dồn các ô trống về cuối, cập nhật lại chỉ số ô.</summary>
    public static void BagSort(Player player, Message message)
    {
        if (player is null)
        {
            return;
        }
        int write = 0;
        for (int i = 0; i < player.ItemBag.Length; i++)
        {
            var item = player.ItemBag[i];
            if (item is null)
            {
                continue;
            }
            player.ItemBag[i] = null;
            player.ItemBag[write] = item;
            item.IndexUI = write;
            write++;
        }
        player.Service.SetItemBag();
    }

    /// <summary>Sắp xếp rương đồ: dồn các ô trống về cuối, cập nhật lại chỉ số ô.</summary>
    public static void BoxSort(Player player, Message message)
    {
        if (player is null)
        {
            return;
        }
        int write = 0;
        for (int i = 0; i < player.ItemBox.Length; i++)
        {
            var item = player.ItemBox[i];
            if (item is null)
            {
                continue;
            }
            player.ItemBox[i] = null;
            player.ItemBox[write] = item;
            item.IndexUI = write;
            write++;
        }
        player.Service.SetItemBox();
    }
}
