// ============================================================================
// Tệp: Player.ItemTimeStatus.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Trạng thái hiệu ứng vật phẩm theo thời gian (thức ăn, đan dược,
//            sách đặc biệt) và cập nhật hình dáng túi đeo của nhân vật.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    public bool HasItemTime(int id)
    {
        long now = JavaTime.CurrentTimeMillis();
        foreach (var itemTime in GetItemTimes())
        {
            if (itemTime.Id == id && itemTime.Expires > now)
            {
                return true;
            }
        }
        return false;
    }

    public bool IsSachDacBiet(int index) => HasItemTime(39 + index);

    public bool IsHaveFood()
    {
        if (IsDisciple && Master is not null)
        {
            return Master.IsHaveFood();
        }
        return HasItemTime(16) || HasItemTime(17) || HasItemTime(18) || HasItemTime(19) || HasItemTime(20);
    }

    public bool IsCuongNo => HasItemTime(7);
    public bool IsBoHuyet => HasItemTime(8);
    public bool IsBoKhi => HasItemTime(9);
    public bool IsAnDanh => HasItemTime(ItemTimeNames.AN_DANH);
    public bool IsMayDo => HasItemTime(ItemTimeNames.MAY_DO_CAPSULE_KI_BI);
    public bool IsSetThanLinh => Info.IsSetThanLinh;
    public bool IsDoSaoPhaLe => Info.IsDoSaoPhaLe;
    public bool IsGiapXen => HasItemTime(10);
    public bool IsCuongNo2 => HasItemTime(22);
    public bool IsBoHuyet2 => HasItemTime(23);
    public bool IsBoKhi2 => HasItemTime(24);
    public bool IsUocThienMenh5 => HasItemTime(ItemTimeNames.UOC_THIEN_MENH_5);
    public bool IsUocThienMenhHp => HasItemTime(95);
    public bool IsUocThienMenhKi => HasItemTime(96);
    public bool IsUocThienMenhDame => HasItemTime(97);
    public bool IsUocThienMenhDeTu => HasItemTime(98);
    public bool IsUocThienMenhSuPhu => HasItemTime(99);
    public bool IsUocLocPhat1 => HasItemTime(35);
    public bool IsUocLocPhat2 => HasItemTime(36);
    public bool IsUocLocPhat3 => HasItemTime(37);
    public bool IsUocLocPhat7 => HasItemTime(38);
    public bool IsCaNoiGianActive => HasItemTime(49);
    public bool IsNgocThachActive => HasItemTime(103);
    public bool IsPhieuX2TNSM => HasItemTime(ItemTimeNames.PHIEU_X2_TNSM);
    public bool IsXoai => HasItemTime(ItemTimeNames.XOAI_CHIN);
    public bool IsTraiSung => HasItemTime(ItemTimeNames.TRAI_SUNG);
    public bool IsQuaHongDao => HasItemTime(ItemTimeNames.QUA_HONG_DAO);
    public bool IsTomChienGion => HasItemTime(ItemTimeNames.TOM_CHIEN_GION);
    public bool IsNuocMiaXoai => HasItemTime(ItemTimeNames.NUOC_MIA_XOAI);
    public bool IsNuocMiaTac => HasItemTime(ItemTimeNames.NUOC_MIA_TAC);
    public bool IsBangThach => HasItemTime(ItemTimeNames.BANG_THACH);
    public bool IsKimThach => HasItemTime(ItemTimeNames.KIM_THACH);
    public bool IsHuyetThach => HasItemTime(ItemTimeNames.HUYET_THACH);
    public bool IsBuaMabu2 => HasActiveAmulet(ItemNames._2375);
    public bool IsBuaMabu3 => HasActiveAmulet(ItemNames._2376);
    public bool IsBuaMabu4 => HasActiveAmulet(ItemNames._2377);

    /// <summary>Gỡ các hiệu ứng vật phẩm theo thời gian đã hết hạn và cập nhật trạng thái nhân vật.</summary>
    public void UpdateItemTimeExpiry(long now)
    {
        try
        {
            var list = GetItemTimes();
            if (list.Count == 0)
            {
                return;
            }
            List<ItemTime> expired = list.Where(t => t.Expires <= now).ToList();
            if (expired.Count == 0)
            {
                return;
            }
            list.RemoveAll(t => t.Expires <= now);
            ItemTimeData = JsonSerializer.Serialize(list);
            bool refreshStats = false;
            foreach (ItemTime item in expired)
            {
                ApplyExpiredItemTime(item, ref refreshStats);
            }
            if (refreshStats)
            {
                Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
                Service.LoadPoint();
                if (Zone is not null)
                {
                    BroadcastLoadBody();
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.UpdateItemTimeExpiry", ex);
        }
    }

    private void ApplyExpiredItemTime(ItemTime item, ref bool refreshStats)
    {
        switch (item.Id)
        {
            case ItemTimeNames.KHIEN_NANG_LUONG:
                IsProtected = false;
                if (Zone is not null)
                {
                    Service.SetEffect(Id, SkillHold.RemoveEffect, SkillHold.Character, 33);
                }
                break;
            case ItemTimeNames.HUYT_SAO:
                IsHuytSao = false;
                HpPercent = 0;
                Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
                Service.LoadPoint();
                if (Zone is not null)
                {
                    Service.SetEffect(Id, SkillHold.RemoveEffect, SkillHold.Character, 39);
                    BroadcastLoadBody();
                }
                break;
            case ItemTimeNames.HOP_THE:
                Fusion(1);
                TimeAtSplitFusion = JavaTime.CurrentTimeMillis();
                break;
            case ItemTimeNames.THOI_MIEN:
                IsSleep = false;
                if (Zone is not null)
                {
                    Service.SetEffect(Id, SkillHold.RemoveEffect, SkillHold.Character, 41);
                }
                break;
            case ItemTimeNames.DICH_CHUYEN_TUC_THOI:
                IsBlind = false;
                if (Zone is not null)
                {
                    Service.SetEffect(Id, SkillHold.RemoveEffect, SkillHold.Character, 40);
                }
                break;
            case ItemTimeNames.SOCOLA:
                IsChocolate = false;
                UpdateSkin();
                Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
                Service.LoadPoint();
                if (Zone is not null)
                {
                    BroadcastLoadBody();
                    Service.UpdateBody(0, this);
                }
                break;
            case ItemTimeNames.STONE:
                IsStone = false;
                UpdateSkin();
                using (var effect = Service.BuildSetEffectMessage(Id, SkillHold.RemoveEffect, SkillHold.Character, 42))
                {
                    Service.SendMessage(effect);
                }
                if (Zone is not null)
                {
                    Service.UpdateBody(0, this);
                }
                break;
            case ItemTimeNames.TU_DONG_LUYEN_TAP:
                IsAutoPlay = false;
                Service.SendThongBao("Tự động đánh quái đã tắt");
                Service.AutoPlay(false);
                break;
            default:
                refreshStats = true;
                break;
        }
    }

    /// <summary>Xóa toàn bộ hiệu ứng chiến đấu và vật phẩm tạm thời khi nhân vật gục ngã.</summary>
    public void ClearEffect()
    {
        long now = JavaTime.CurrentTimeMillis();
        var list = GetItemTimes();
        int[] clearIds =
        {
            ItemTimeNames.KHIEN_NANG_LUONG,
            ItemTimeNames.HUYT_SAO,
            ItemTimeNames.THOI_MIEN,
            ItemTimeNames.DICH_CHUYEN_TUC_THOI,
            ItemTimeNames.SOCOLA,
            ItemTimeNames.STONE
        };
        bool changed = false;
        foreach (int id in clearIds)
        {
            var item = list.FirstOrDefault(t => t.Id == id);
            if (item is null)
            {
                continue;
            }
            item.Expires = now - 1;
            changed = true;
            Service.SetItemTime(item.Quantity, 0);
        }
        if (changed)
        {
            ItemTimeData = JsonSerializer.Serialize(list);
        }
        if (Zone is not null)
        {
            Service.SetEffect(Id, SkillHold.RemoveAllEffect, SkillHold.Character, -1);
        }
        UpdateItemTimeExpiry(now);
    }

    public bool HasActiveAmulet(int id)
    {
        long now = JavaTime.CurrentTimeMillis();
        return GetAmulets().Any(amulet => amulet.Id == id && amulet.Expires > now);
    }

    public bool IsRewardClan(int star)
    {
        ClanMemberInfo? member = ClanRef?.GetMember(Id);
        if (member is null || string.IsNullOrWhiteSpace(member.ClanReward))
        {
            return false;
        }
        try
        {
            if (JsonNode.Parse(member.ClanReward) is not JsonArray array)
            {
                return false;
            }
            long now = JavaTime.CurrentTimeMillis();
            foreach (JsonNode? node in array)
            {
                if (node is not JsonObject obj)
                {
                    continue;
                }
                int rewardStar = ReadJsonInt(obj["star"]);
                long timeEnd = ReadJsonLong(obj["time_end"]);
                if (rewardStar == star && timeEnd > now)
                {
                    return true;
                }
            }
        }
        catch
        {
        }
        return false;
    }

    private static int ReadJsonInt(JsonNode? node)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<int>(out int intValue))
            {
                return intValue;
            }
            if (value.TryGetValue<long>(out long longValue))
            {
                return (int)longValue;
            }
        }
        return 0;
    }

    private static long ReadJsonLong(JsonNode? node)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<long>(out long longValue))
            {
                return longValue;
            }
            if (value.TryGetValue<int>(out int intValue))
            {
                return intValue;
            }
        }
        return 0;
    }

    public void UpdateBag()
    {
        short bag = Bag;
        var bagItem = ItemBody is not null && ItemBody.Length > 8 ? ItemBody[8] : null;
        if (ItemLoot is not null)
        {
            short mapped = BagAppearanceByItem(ItemLoot.Id);
            if (mapped != -1)
            {
                bag = mapped;
            }
        }
        else if (bagItem?.Template is not null)
        {
            if (bagItem.Template.Part != -1)
            {
                bag = (short)bagItem.Template.Part;
            }
            else
            {
                short mapped = BagAppearanceByItem(bagItem.Id);
                if (mapped != -1)
                {
                    bag = mapped;
                }
            }
        }
        else if (ClanRef is not null)
        {
            bag = (short)ClanRef.ImgId;
        }
        else
        {
            bag = TaskMain is not null && TaskMain.Id == 3 && TaskMain.Index == 2
                ? (short)ClanImageNames.DUA_BE_51
                : (short)-1;
        }
        Bag = bag;
        Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
        Service.LoadPoint();
        BroadcastLoadBody();
        Service.UpdateBagPlayer(this);
    }

    private static short BagAppearanceByItem(int itemId)
    {
        return itemId switch
        {
            372 => 61,
            373 => 62,
            374 => 63,
            375 => 64,
            376 => 65,
            377 => 66,
            378 => 80,
            353 => 52,
            354 => 53,
            355 => 54,
            356 => 55,
            357 => 56,
            358 => 57,
            359 => 58,
            740 => 72,
            741 => 73,
            745 => 74,
            800 => 37,
            801 => 38,
            802 => 39,
            803 => 40,
            804 => 41,
            805 => 42,
            814 => 43,
            815 => 44,
            816 => 45,
            817 => 46,
            822 => 47,
            823 => 48,
            852 => 49,
            865 => 50,
            966 => 77,
            982 => 78,
            983 => 79,
            994 => 81,
            995 => 82,
            996 => 83,
            997 => 84,
            998 => 85,
            999 => 86,
            1000 => 87,
            1001 => 88,
            1007 => 89,
            2041 => 97,
            2021 => 95,
            2105 => 102,
            2115 => 103,
            2132 => 104,
            2133 => 105,
            2136 => 106,
            2228 => 107,
            _ => -1
        };
    }
}
