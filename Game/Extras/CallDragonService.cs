// ============================================================================
// Tệp: CallDragonService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý gọi Rồng Thần 1 sao và Rồng Thần Namek: thời gian chờ, tiêu hao Ngọc Rồng, menu điều ước, trao thưởng.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Nghiệp vụ gọi Rồng Thần và thực hiện điều ước.</summary>
public static class CallDragonService
{
    // Các khóa menu hộp thoại xác nhận của Rồng Thần.
    public const int MenuMore = 20000;
    public const int MenuAccept = 20001;
    public const int MenuDeny = 20002;
    public const int MenuSelect = 20004;
    public const int MenuCallDragon1Star = 20006;
    public const int MenuCallDragonNamek = 20008;

    // Loại điều ước Rồng Thần 1 sao.
    public const int WishProtectStone = 0;
    public const int WishGoldBar = 1;
    public const int WishHongNgoc = 2;
    public const int WishAddCritical = 3;
    public const int WishAvatarVip = 4;
    public const int WishChangeSkill2 = 5;
    public const int WishChangeSkill3 = 6;

    // Loại điều ước Rồng Thần Namek.
    public const int NamekWishHpKi = 0;
    public const int NamekWishDamage = 1;
    public const int NamekWishX2Tnsm = 5;
    public const int NamekWishGoldBar = 6;
    public const int NamekWishLuckyBalls = 7;

    /// <summary>Thời gian chờ giữa hai lần gọi Rồng Thần 1 sao (10 phút).</summary>
    public const long CallDragonCooldownMs = 10 * 60 * 1000L;

    /// <summary>Thời gian chờ tối thiểu giữa hai lần gọi Rồng Thần Namek (giây).</summary>
    public const int NamekCallDelaySeconds = 10;

    private const int CriticalCap = 25;
    private const string BagFullMessage = "Hành trang đã đầy, vui lòng chọn điều ước khác";
    private const string MaxCriticalMessage = "Chí mạng của bạn đã đạt mức tối đa";
    private const string NoDiscipleMessage = "Bạn không có đệ tử, vui lòng chọn điều ước khác";
    private const string CannotWishMessage = "Không thể thực hiện, vui lòng chọn điều ước khác";
    private const string DiscipleSkillUnsupportedMessage = "Chức năng đổi chiêu đệ tử chưa được hỗ trợ, vui lòng chọn điều ước khác";
    private const string ClanOnlyMessage = "Chỉ tiếp các bang hội, miễn tiếp khách vãng lai";
    private const string NeedNamekOneStarMessage = "Bạn phải có viên ngọc rồng Namếc 1 sao";
    private const string NamekMapOnlyMessage = "Hãy đến làng Mori để gọi Rồng Thần Namek";
    private const string MissingBallsMessage = "Hãy tập hợp đủ 7 viên Ngọc Rồng";

    // Thời điểm gọi Rồng Thần 1 sao gần nhất, dùng chung toàn máy chủ giống biến
    // static lastTimeCallDragon của bản gốc nên mọi người chơi dùng chung một nhịp chờ.
    private static long _lastTimeCallDragon;

    // Mốc thời gian của lần gọi Rồng Thần Namek gần nhất (0 = chưa từng gọi),
    // dùng chung toàn máy chủ giống delayToCallDragonNamek của bản gốc.
    private static long _lastCallDragonNamek;

    // Bảy viên Ngọc Rồng Namek (353..359) và vị trí/người giữ gần nhất, dùng cho
    // bộ dò Ngọc Rồng Namek và việc thu hồi ngọc khi gọi Rồng Thần Namek.
    private const int NamekBallCount = 7;
    private static readonly object NamekLocationSync = new();
    private static readonly int[] MapNrNamec = { -1, -1, -1, -1, -1, -1, -1 };
    private static readonly string[] NameNrNamec = { "", "", "", "", "", "", "" };
    private static readonly int[] ZoneNrNamec = { -1, -1, -1, -1, -1, -1, -1 };
    private static readonly string[] PNrNamec = { "", "", "", "", "", "", "" };
    private static readonly int[] IdpNrNamec = { -1, -1, -1, -1, -1, -1, -1 };

    private static int NamekBallIndex(int itemId)
    {
        if (itemId < ItemNames.NGOC_RONG_NAMEK_1_SAO || itemId > ItemNames.NGOC_RONG_NAMEK_7_SAO)
        {
            return -1;
        }
        return itemId - ItemNames.NGOC_RONG_NAMEK_1_SAO;
    }

    /// <summary>Ghi nhận nhân vật vừa nhặt một viên Ngọc Rồng Namek và vị trí hiện tại của viên ngọc.</summary>
    public static void RegisterNamekDragonBallPickup(Player player, int itemId)
    {
        int index = NamekBallIndex(itemId);
        if (player is null || index < 0 || index >= NamekBallCount)
        {
            return;
        }
        Zone? zone = player.Zone;
        TMap? map = zone?.Map ?? player.Map;
        lock (NamekLocationSync)
        {
            MapNrNamec[index] = map?.MapId ?? zone?.MapId ?? player.MapId;
            NameNrNamec[index] = map?.Name ?? string.Empty;
            ZoneNrNamec[index] = zone?.ZoneId ?? -1;
            PNrNamec[index] = player.Name;
            IdpNrNamec[index] = player.Id;
        }
        player.LastTimePickUpDragonBallNamec = JavaTime.CurrentTimeMillis();
    }

    /// <summary>Ghi nhận viên Ngọc Rồng Namek vừa được thả xuống đất tại khu vực hiện tại.</summary>
    public static void RegisterNamekDragonBallDrop(Player player, int itemId)
    {
        int index = NamekBallIndex(itemId);
        if (player is null || index < 0 || index >= NamekBallCount)
        {
            return;
        }
        Zone? zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        TMap? map = zone.Map ?? player.Map;
        lock (NamekLocationSync)
        {
            MapNrNamec[index] = zone.MapId;
            NameNrNamec[index] = map?.Name ?? string.Empty;
            ZoneNrNamec[index] = zone.ZoneId;
            PNrNamec[index] = string.Empty;
            IdpNrNamec[index] = -1;
        }
    }

    /// <summary>Đặt lại mốc thời gian gọi Rồng Thần Namek khi ngọc bị thả khỏi người (khuôn mẫu dropItemSpe).</summary>
    public static void NotifyNamekDragonBallDropped()
    {
        long now = JavaTime.CurrentTimeMillis();
        long last = Interlocked.Read(ref _lastCallDragonNamek);
        if (last > 0 && last < now)
        {
            Interlocked.Exchange(ref _lastCallDragonNamek, now);
        }
    }

    /// <summary>Tìm vị trí hiện tại của một viên Ngọc Rồng Namek (khuôn mẫu Player.getDis).</summary>
    public static string GetNamekDragonBallLocation(int index, short itemId)
    {
        if (index < 0 || index >= NamekBallCount)
        {
            return "?";
        }
        int mapId;
        int zoneId;
        lock (NamekLocationSync)
        {
            mapId = MapNrNamec[index];
            zoneId = ZoneNrNamec[index];
        }
        if (mapId < 0 || zoneId < 0)
        {
            return "?";
        }
        TMap? map = ServerData.Current?.GetMap(mapId);
        if (map is null || zoneId >= Math.Max(1, map.ZoneNumber))
        {
            return "?";
        }
        Zone? zone = ZoneManager.FindZone(mapId, zoneId);
        if (zone is null)
        {
            return "?";
        }
        foreach (var itemMap in zone.GetItemsSnapshot())
        {
            if (itemMap.Item is not null && itemMap.Item.Id == itemId)
            {
                return $"Map: {map.Name}, Khu: {zone.ZoneId}";
            }
        }
        foreach (Player holder in zone.Players.ToList())
        {
            if (holder.ItemLoot is not null && holder.ItemLoot.Id == itemId)
            {
                return $"Map: {map.Name}, Khu: {zone.ZoneId}[{holder.Name}]";
            }
        }
        return "?";
    }

    /// <summary>
    /// Xử lý các khóa menu của Rồng Thần. Trả về true nếu khóa thuộc phạm vi tính năng.
    /// Với khóa 20004, payload là mã loại điều ước (int) của dòng menu đã chọn.
    /// </summary>
    public static bool HandleMenu(Player player, int key, object? payload)
    {
        if (player is null)
        {
            return false;
        }
        switch (key)
        {
            case MenuMore:
                player.CallDragon?.More(player);
                return true;
            case MenuAccept:
            {
                CallDragonState? state = player.CallDragon;
                CallDragonWish? wish = state?.Selected;
                if (state is not null && wish is not null)
                {
                    AcceptWish(player, state, wish);
                }
                return true;
            }
            case MenuDeny:
                player.CallDragon?.Deny(player);
                return true;
            case MenuSelect:
                HandleSelect(player, payload);
                return true;
            case MenuCallDragon1Star:
                RequestCallDragon1Star(player);
                return true;
            case MenuCallDragonNamek:
                RequestCallDragonNamek(player);
                return true;
            default:
                return false;
        }
    }

    private static void HandleSelect(Player player, object? payload)
    {
        CallDragonState? state = player.CallDragon;
        if (state is null)
        {
            return;
        }
        int wishType = ParseWishType(payload);
        if (wishType < 0)
        {
            return;
        }
        CallDragonWish? wish = state.FindWish(wishType);
        if (wish is null)
        {
            return;
        }
        state.Confirm(player, wish);
    }

    private static int ParseWishType(object? payload)
    {
        return payload switch
        {
            int value => value,
            short value => value,
            byte value => value,
            long value when value is >= int.MinValue and <= int.MaxValue => (int)value,
            string text when int.TryParse(text, out int parsed) => parsed,
            _ => -1
        };
    }

    private static void AcceptWish(Player player, CallDragonState state, CallDragonWish wish)
    {
        bool success = state.IsNamek
            ? AcceptNamekWish(player, state, wish.WishType)
            : Accept1StarWish(player, state, wish.WishType);
        if (!success)
        {
            return;
        }
        player.Service.SendOpenUISay((short)wish.WishType, CallDragonState.DoneSay, state.Avatar);
        state.Close(player);
    }

    private static bool Accept1StarWish(Player player, CallDragonState state, int wishType)
    {
        switch (wishType)
        {
            case WishProtectStone:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    state.Back(player, BagFullMessage);
                    return false;
                }
                var item = new Item((short)ItemNames.DA_BAO_VE_987) { Quantity = 10 };
                item.SetDefaultOptions();
                player.AddItem(item);
                return true;
            }
            case WishGoldBar:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    state.Back(player, BagFullMessage);
                    return false;
                }
                var item = new Item((short)ItemNames.THOI_VANG) { Quantity = 20 };
                item.SetDefaultOptions();
                player.AddItem(item);
                return true;
            }
            case WishHongNgoc:
                player.AddDiamondLock(1500);
                return true;
            case WishAddCritical:
            {
                if (player.Info.OriginalCritical >= CriticalCap)
                {
                    state.Back(player, MaxCriticalMessage);
                    return false;
                }
                player.Info.OriginalCritical = Math.Min(CriticalCap, player.Info.OriginalCritical + 2);
                player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0);
                player.Service.LoadPoint();
                player.Service.SendThongBao("Bạn đã được cộng 2% chí mạng");
                return true;
            }
            case WishAvatarVip:
            {
                if (player.GetSlotNullInBag() == 0)
                {
                    state.Back(player, BagFullMessage);
                    return false;
                }
                int avatarItemId = ItemNames.AVATAR_VIP_TRAI_DAT;
                if (player.Gender == 1)
                {
                    avatarItemId = ItemNames.AVATAR_VIP_NAMEC;
                }
                else if (player.Gender == 2)
                {
                    avatarItemId = ItemNames.AVATAR_VIP_XAYDA;
                }
                var item = new Item((short)avatarItemId) { Quantity = 1 };
                item.AddItemOption(new ItemOption(77, Utils.Utils.NextInt(10, 25)));
                item.AddItemOption(new ItemOption(97, Utils.Utils.NextInt(5, 10)));
                player.AddItem(item);
                return true;
            }
            case WishChangeSkill2:
                return TryChangeDiscipleSkill(player, state, 2);
            case WishChangeSkill3:
                return TryChangeDiscipleSkill(player, state, 3);
            default:
                return false;
        }
    }

    /// <summary>Đổi chiêu đệ tử theo điều ước: chọn ngẫu nhiên chiêu trong bảng kỹ năng đệ tử.</summary>
    private static bool TryChangeDiscipleSkill(Player player, CallDragonState state, int requiredSkillOpened)
    {
        DiscipleRecord? disciple = DiscipleService.LoadDisciple(player.Id);
        if (disciple is null)
        {
            state.Back(player, NoDiscipleMessage);
            return false;
        }
        if (disciple.SkillOpened < requiredSkillOpened)
        {
            state.Back(player, CannotWishMessage);
            return false;
        }
        int skillIndex = requiredSkillOpened - 1;
        var petSkills = DiscipleService.GetPetSkills();
        if (skillIndex < 0 || skillIndex >= petSkills.Count || petSkills[skillIndex].Skills.Count == 0)
        {
            state.Back(player, CannotWishMessage);
            return false;
        }
        var candidates = petSkills[skillIndex].Skills;
        int templateId = candidates[Utils.Utils.NextInt(candidates.Count)];
        if (!DiscipleService.SetDiscipleSkill(player.Id, skillIndex, templateId))
        {
            state.Back(player, CannotWishMessage);
            return false;
        }
        return true;
    }

    private static bool AcceptNamekWish(Player player, CallDragonState state, int wishType)
    {
        ClanInfo? clan = GetClan(player);
        if (clan is null)
        {
            player.Service.SendOpenUISay((short)NpcNames.CON_MEO, ClanOnlyMessage, player.GetPetAvatar());
            return false;
        }
        List<ClanMemberInfo> members = clan.GetMembersSnapshot();
        int rewardNo = -1;
        switch (wishType)
        {
            case NamekWishHpKi:
                rewardNo = 0;
                break;
            case NamekWishDamage:
                rewardNo = 1;
                break;
            case NamekWishX2Tnsm:
                rewardNo = 2;
                break;
            case NamekWishGoldBar:
                foreach (ClanMemberInfo member in members)
                {
                    Player? target = SessionManager.FindChar(member.PlayerId);
                    if (target is null)
                    {
                        continue;
                    }
                    int amount = Utils.Utils.GetParamByRandom(10, 20);
                    target.AddItem(new Item((short)ItemNames.THOI_VANG) { Quantity = amount });
                    target.Service.SendThongBao($"Bạn nhận {amount} thỏi vàng");
                }
                break;
            case NamekWishLuckyBalls:
                foreach (ClanMemberInfo member in members)
                {
                    Player? target = SessionManager.FindChar(member.PlayerId);
                    if (target is null)
                    {
                        continue;
                    }
                    for (int itemId = ItemNames.NGOC_RONG_LOC_PHAT_1_SAO; itemId <= ItemNames.NGOC_RONG_LOC_PHAT_7_SAO; itemId++)
                    {
                        target.AddItem(new Item((short)itemId) { Quantity = 1 });
                    }
                    target.Service.SendThongBao("Bạn nhận 1 bộ ngọc rồng lộc phát");
                }
                break;
            default:
                return false;
        }
        if (members.Count > 0 && rewardNo >= 0)
        {
            AddClanRewardForMembers(clan, rewardNo + 8);
        }
        return true;
    }

    /// <summary>
    /// Ghi nhận phần thưởng bang hội theo sao cho toàn bộ thành viên (cùng cấu trúc JSON
    /// ClanReward của bản gốc); việc nhận thưởng tại NPC Rồng Omega sẽ dùng dữ liệu này.
    /// </summary>
    private static void AddClanRewardForMembers(ClanInfo clan, int star)
    {
        long now = JavaTime.CurrentTimeMillis();
        bool direct = star is 1 or 4 or 8 or 9 or 10;
        foreach (ClanMemberInfo member in clan.GetMembersSnapshot())
        {
            member.ClanReward = UpsertClanReward(member.ClanReward, star, now, direct);
            ClanService.PersistMember(member);
        }
    }

    private static string UpsertClanReward(string? json, int star, long now, bool direct)
    {
        JsonArray source;
        try
        {
            source = string.IsNullOrWhiteSpace(json) ? new JsonArray() : JsonNode.Parse(json) as JsonArray ?? new JsonArray();
        }
        catch (JsonException)
        {
            source = new JsonArray();
        }

        var reward = new JsonObject
        {
            ["star"] = star,
            ["time_start"] = now,
            ["time_end"] = now + 24L * 3600 * 1000,
            ["delay"] = 3600000L,
            ["receive_time"] = 0L,
            ["number_of_times_received"] = 24,
            ["can_be_received_directly"] = direct
        };

        var result = new JsonArray();
        bool replaced = false;
        foreach (JsonNode? node in source)
        {
            if (node is JsonObject obj && obj["star"] is JsonValue starValue &&
                starValue.TryGetValue<int>(out int existingStar) && existingStar == star)
            {
                result.Add(reward);
                replaced = true;
            }
            else if (node is not null)
            {
                result.Add(node.DeepClone());
            }
        }
        if (!replaced)
        {
            result.Add(reward);
        }
        return result.ToJsonString();
    }

    private static ClanInfo? GetClan(Player player)
    {
        if (player.ClanRef is not null)
        {
            return player.ClanRef;
        }
        if (player.ClanId < 0)
        {
            return null;
        }
        return ClanService.FindClanById(player.ClanId);
    }

    /// <summary>Xử lý khóa 20006: gọi Rồng Thần 1 sao khi hành trang có đủ 7 viên Ngọc Rồng.</summary>
    public static void RequestCallDragon1Star(Player player)
    {
        if (player is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        long last = Interlocked.Read(ref _lastTimeCallDragon);
        long elapsed = now - last;
        if (elapsed < CallDragonCooldownMs)
        {
            int seconds = (int)((CallDragonCooldownMs - elapsed) / 1000);
            player.Service.SendThongBao($"Vui lòng đợi {Utils.Utils.TimeAgo(seconds)} nữa");
            return;
        }

        int[] ballIndexes = new int[7];
        for (int i = 0; i < ballIndexes.Length; i++)
        {
            int ballId = ItemNames.NGOC_RONG_1_SAO + i;
            ballIndexes[i] = player.GetIndexBagById(ballId);
            if (ballIndexes[i] < 0)
            {
                player.Service.SendThongBao(MissingBallsMessage);
                return;
            }
        }

        Interlocked.Exchange(ref _lastTimeCallDragon, now);
        foreach (int index in ballIndexes)
        {
            player.RemoveItem(index, 1);
        }

        var state = CallDragonState.Create1Star(player.X, player.Y);
        player.CallDragon = state;
        state.AppearDragon(player);
        state.Show(player);

        Zone? zone = player.Zone;
        string mapName = zone?.Map?.Name ?? string.Empty;
        int zoneId = zone?.ZoneId ?? 0;
        SessionManager.ServerMessage($"{player.Name} vừa gọi rồng thần tại {mapName} khu {zoneId}");
    }

    /// <summary>
    /// Xử lý khóa 20008: gọi Rồng Thần Namek khi đang ở làng Mori và mang Ngọc Rồng
    /// Namek 1 sao trên người (Player.NamekDragonBallId == 353).
    /// </summary>
    public static void RequestCallDragonNamek(Player player)
    {
        if (player is null)
        {
            return;
        }
        ClanInfo? clan = GetClan(player);
        if (clan is null)
        {
            player.Service.SendOpenUISay((short)NpcNames.CON_MEO, ClanOnlyMessage, player.GetPetAvatar());
            return;
        }
        if (player.NamekDragonBallId != ItemNames.NGOC_RONG_NAMEK_1_SAO)
        {
            player.Service.SendOpenUISay((short)NpcNames.CON_MEO, NeedNamekOneStarMessage, player.GetPetAvatar());
            return;
        }
        int mapId = player.Zone?.MapId ?? player.MapId;
        if (mapId != MapNames.LANG_MORI)
        {
            player.Service.SendThongBao(NamekMapOnlyMessage);
            return;
        }

        long now = JavaTime.CurrentTimeMillis();
        long last = Interlocked.Read(ref _lastCallDragonNamek);
        if (last > 0)
        {
            int delay = (int)((now - last) / 1000);
            if (delay < NamekCallDelaySeconds)
            {
                player.Service.SendThongBao($"Bạn cần chờ {NamekCallDelaySeconds - delay} giây nữa để gọi rồng thần");
                return;
            }
        }

        var state = CallDragonState.CreateNamek(player.X, player.Y);
        player.CallDragon = state;
        state.AppearDragon(player);
        state.Show(player);
        ResetNamekDragonBalls();
        Interlocked.Exchange(ref _lastCallDragonNamek, now);

        Zone? zone = player.Zone;
        string mapName = zone?.Map?.Name ?? string.Empty;
        int zoneId = zone?.ZoneId ?? 0;
        SessionManager.ServerMessage($"Bang hội {clan.Name} vừa gọi rồng thần Namek tại {mapName} khu {zoneId}");
    }

    /// <summary>
    /// Trả toàn bộ Ngọc Rồng Namek đang mang trên người về trạng thái chưa có (trả ngọc
    /// của những người chơi đang trực tuyến đang giữ một trong 7 viên Ngọc Rồng Namek).
    /// </summary>
    /// <summary>
    /// Thu hồi toàn bộ Ngọc Rồng Namek đang mang trên người khi gọi Rồng Thần Namek
    /// (khuôn mẫu Player.doneDragonNamec): xóa ngọc khỏi người giữ, cập nhật hành trang
    /// và đưa về trạng thái chưa mang ngọc.
    /// </summary>
    private static void ResetNamekDragonBalls()
    {
        int[] holderIds;
        lock (NamekLocationSync)
        {
            holderIds = (int[])IdpNrNamec.Clone();
        }
        var cleared = new HashSet<int>();
        foreach (int holderId in holderIds)
        {
            if (holderId < 0 || !cleared.Add(holderId))
            {
                continue;
            }
            Player? holder = SessionManager.FindChar(holderId);
            if (holder is not null)
            {
                ClearNamekBallFromPlayer(holder);
            }
        }
        foreach (Player other in SessionManager.GetPlayers())
        {
            if (other.NamekDragonBallId != -1
                || (other.ItemLoot is not null && IsDragonBallNamecId(other.ItemLoot.Id)))
            {
                ClearNamekBallFromPlayer(other);
            }
        }
        lock (NamekLocationSync)
        {
            for (int i = 0; i < NamekBallCount; i++)
            {
                PNrNamec[i] = string.Empty;
                IdpNrNamec[i] = -1;
            }
        }
    }

    private static void ClearNamekBallFromPlayer(Player player)
    {
        player.NamekDragonBallId = -1;
        player.TypePk = 0;
        if (player.ItemLoot is not null && IsDragonBallNamecId(player.ItemLoot.Id))
        {
            player.ItemLoot = null;
            player.UpdateBag();
        }
    }

    private static bool IsDragonBallNamecId(int itemId)
        => itemId >= ItemNames.NGOC_RONG_NAMEK_1_SAO && itemId <= ItemNames.NGOC_RONG_NAMEK_7_SAO;
}
