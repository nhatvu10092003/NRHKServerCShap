// ============================================================================
// Tệp: PlayerInfo.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lưu trữ và tính toán chỉ số nhân vật (HP, MP, sát thương, phòng thủ, chí
//            mạng, tốc độ, tiềm năng) từ chỉ số gốc cộng dồn trang bị đang mặc.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.Players;

public sealed class PlayerInfo
{
    public const byte All = 0;
    public const byte HpType = 1;
    public const byte MpType = 2;
    public const int HpFrom1000Potential = 20;
    public const int MpFrom1000Potential = 20;
    public const int DamageFrom1000Potential = 1;
    public const int ExpForOneAdd = 100;

    [JsonPropertyName("hp_goc")] public long OriginalHp { get; set; } = 200;
    [JsonPropertyName("mp_goc")] public long OriginalMp { get; set; } = 100;
    [JsonPropertyName("damage")] public long OriginalDamage { get; set; } = 12;
    [JsonPropertyName("defense")] public int OriginalDefense { get; set; }
    [JsonPropertyName("critical")] public int OriginalCritical { get; set; }
    [JsonPropertyName("power")] public long Power { get; set; } = 1200;
    [JsonPropertyName("potential")] public long Potential { get; set; } = 1200;
    [JsonPropertyName("stamina")] public short Stamina { get; set; }
    [JsonPropertyName("max_stamina")] public short MaxStamina { get; set; }
    [JsonPropertyName("hp")] public long Hp { get; set; }
    [JsonPropertyName("mp")] public long Mp { get; set; }
    [JsonPropertyName("open_power")] public byte NumberOpenLimitedPower { get; set; }
    [JsonPropertyName("active_point")] public int ActivePoint { get; set; }
    [JsonPropertyName("optionDamage")] public List<int> OptionDamage { get; set; } = new();
    [JsonPropertyName("optionHp")] public List<int> OptionHp { get; set; } = new();
    [JsonPropertyName("optionMp")] public List<int> OptionMp { get; set; } = new();

    [JsonIgnore] public long HpFull { get; set; }
    [JsonIgnore] public long MpFull { get; set; }
    [JsonIgnore] public long DamageFull { get; set; }
    [JsonIgnore] public int DefenseFull { get; set; }
    [JsonIgnore] public int CriticalFull { get; set; }
    [JsonIgnore] public byte Speed { get; set; } = 6;
    [JsonIgnore] public int Exactly { get; set; }
    [JsonIgnore] public int PercentExactly { get; set; }
    [JsonIgnore] public int Miss { get; set; }
    [JsonIgnore] public int PercentMiss { get; set; }
    [JsonIgnore] public int Level { get; set; }
    [JsonIgnore] public long LevelPercent { get; set; }
    [JsonIgnore] public int[] Options { get; set; } = Array.Empty<int>();
    [JsonIgnore] public long OptionLaze { get; set; }
    [JsonIgnore] public long OptionTuSat { get; set; }
    [JsonIgnore] public long OptionKame { get; set; }
    [JsonIgnore] public bool IsSetThanLinh { get; set; }
    [JsonIgnore] public bool IsDoSaoPhaLe { get; set; }
    [JsonIgnore] public bool IsRewardTNSMDragonNamek { get; set; }
    [JsonIgnore] public bool IsKhangTDHS { get; set; }
    [JsonIgnore] public bool IsSetCaDic { get; set; }
    [JsonIgnore] public bool IsSetPikkoroDaimao { get; set; }
    [JsonIgnore] public bool IsSetThienXinHang { get; set; }
    [JsonIgnore] public bool IsSetKirin { get; set; }
    [JsonIgnore] public bool IsSetSongoku { get; set; }
    [JsonIgnore] public bool IsSetPicolo { get; set; }
    [JsonIgnore] public bool IsSetOcTieu { get; set; }
    [JsonIgnore] public bool IsSetKakarot { get; set; }
    [JsonIgnore] public bool IsSetNappa { get; set; }
    [JsonIgnore] public bool IsSetHuyDiet { get; set; }

    public PlayerInfo()
    {
        HpFull = OriginalHp;
        MpFull = OriginalMp;
    }

    public PlayerInfo(int planet)
    {
        switch (planet)
        {
            case 0:
                OriginalHp = 200;
                OriginalMp = 100;
                OriginalDamage = 12;
                break;
            case 1:
                OriginalHp = 100;
                OriginalMp = 200;
                OriginalDamage = 12;
                break;
            case 2:
                OriginalHp = 100;
                OriginalMp = 100;
                OriginalDamage = 15;
                break;
            default:
                OriginalHp = 200;
                OriginalMp = 100;
                OriginalDamage = 12;
                break;
        }
        Power = 1200;
        Potential = 1200;
        HpFull = OriginalHp;
        MpFull = OriginalMp;
    }

    public void SetStamina()
    {
        Stamina = 10000;
        MaxStamina = 10000;
    }

    public void SetMaxStamina() => MaxStamina = (short)(50 * Level + 450);

    public void UpdateStamina(int add)
    {
        int value = Stamina + add;
        if (value > MaxStamina)
        {
            value = MaxStamina;
        }
        if (value < 0)
        {
            value = 0;
        }
        Stamina = (short)value;
    }

    public void Recovery(byte type, int percent)
    {
        long hpAdd = HpFull * percent / 100;
        long mpAdd = MpFull * percent / 100;
        if (type is All or HpType)
        {
            Hp = Math.Min(HpFull, Hp + hpAdd);
        }
        if (type is All or MpType)
        {
            Mp = Math.Min(MpFull, Mp + mpAdd);
        }
    }

    public void Recovery(byte type, long number)
    {
        if (type is All or HpType)
        {
            Hp = Math.Min(HpFull, Hp + number);
        }
        if (type is All or MpType)
        {
            Mp = Math.Min(MpFull, Mp + number);
        }
    }

    private void ApplyClanRewardBuffs(Player owner, ref long hpFullTemp, ref long mpFullTemp)
    {
        ClanMemberInfo? member = owner.ClanRef?.GetMember(owner.Id);
        if (member is null || string.IsNullOrWhiteSpace(member.ClanReward))
        {
            return;
        }
        JsonArray? array;
        try
        {
            array = JsonNode.Parse(member.ClanReward) as JsonArray;
        }
        catch (JsonException)
        {
            return;
        }
        if (array is null)
        {
            return;
        }
        long now = Utils.JavaTime.CurrentTimeMillis();
        foreach (JsonNode? node in array)
        {
            if (node is not JsonObject obj)
            {
                continue;
            }
            int star = ReadRewardInt(obj["star"]);
            long timeEnd = ReadRewardLong(obj["time_end"]);
            if (now >= timeEnd)
            {
                continue;
            }
            switch (star)
            {
                case 1:
                    DamageFull += DamageFull * 20 / 100;
                    hpFullTemp += hpFullTemp * 20 / 100;
                    mpFullTemp += mpFullTemp * 20 / 100;
                    break;
                case 4:
                    AddOption(101, 10);
                    break;
                case 8:
                    hpFullTemp += hpFullTemp * 5 / 100;
                    mpFullTemp += mpFullTemp * 5 / 100;
                    break;
                case 9:
                    DamageFull += DamageFull * 5 / 100;
                    break;
                case 10:
                    IsRewardTNSMDragonNamek = true;
                    break;
            }
        }
    }

    private static int ReadRewardInt(JsonNode? node)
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

    private static long ReadRewardLong(JsonNode? node)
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

    private void ApplyBonusLevelItem(Player owner, ref long hpFullTemp, ref long mpFullTemp)
    {
        if (owner.ItemBody is null)
        {
            return;
        }
        int[] num = new int[10];
        foreach (var item in owner.ItemBody)
        {
            if (item is null || item.IsNull() || item.Template is null || item.Template.Type >= 5)
            {
                continue;
            }
            int count = item.GetOptionParam(72);
            if (count == -1)
            {
                continue;
            }
            for (int i = 0; i < count && i < num.Length; i++)
            {
                num[i]++;
            }
        }
        for (int i = 7; i <= num.Length; i++)
        {
            if (num[i - 1] != 5)
            {
                continue;
            }
            int bonus = i switch
            {
                6 => 2,
                7 => 4,
                8 => 6,
                9 => 20,
                10 => 30,
                _ => 0
            };
            hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, bonus);
            mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, bonus);
            DamageFull += Utils.Utils.PercentOf(DamageFull, bonus);
        }
    }

    private void ApplyClanZoneOptions(Player owner, ref long hpFullTemp, ref long mpFullTemp)
    {
        int paramHp = GetOption(223);
        int paramMp = GetOption(224);
        int paramSd = GetOption(225);
        if (owner.ClanId != -1 && owner.Zone is not null)
        {
            foreach (var member in owner.Zone.GetPlayersSnapshot())
            {
                if (member is null || member.ClanId != owner.ClanId)
                {
                    continue;
                }
                paramHp += member.Info.GetOption(223);
                paramMp += member.Info.GetOption(224);
                paramSd += member.Info.GetOption(225);
            }
        }
        paramHp = Math.Min(5, paramHp);
        paramMp = Math.Min(5, paramMp);
        paramSd = Math.Min(5, paramSd);
        hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, paramHp);
        mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, paramMp);
        DamageFull += Utils.Utils.PercentOf(DamageFull, paramSd);
        if (owner.IsHuman && owner.MyDisciple?.Info is { } petInfo)
        {
            int option = petInfo.GetOption(226);
            hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, option);
            mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, option);
            DamageFull += Utils.Utils.PercentOf(DamageFull, option);
        }
    }

    public void SetInfo(Item?[]? itemBody, int optionTemplateCount, Player? owner = null)
    {
        IsRewardTNSMDragonNamek = false;
        int count = Math.Max(optionTemplateCount, 256);
        if (Options.Length != optionTemplateCount)
        {
            Options = new int[optionTemplateCount];
        }
        else
        {
            Array.Clear(Options);
        }
        OptionDamage.Clear();
        OptionHp.Clear();
        OptionMp.Clear();
        Speed = 6;
        OptionLaze = 0;
        OptionTuSat = 0;
        OptionKame = 0;
        long hpFullTemp = OriginalHp;
        long mpFullTemp = OriginalMp;
        DamageFull = OriginalDamage;
        CriticalFull = OriginalCritical;
        DefenseFull = OriginalDefense * 4;

        bool setThanLinh = false;
        bool doSaoPhaLe = false;
        bool khangTdhs = false;
        bool isVoHinh = false;
        bool isUnaffectedCold = false;
        bool isHaveEquipTeleport = false;
        bool isHaveEquipSelfExplosion = false;
        bool isHaveEquipInvisible = false;
        bool isHaveEquipTransformIntoChocolate = false;
        bool isHaveEquipTransformIntoStone = false;
        bool isHaveEquipXinbato = false;
        bool isHaveEquipBuiBui = false;
        bool isHaveEquipBulma = false;
        bool isHaveEquipMiNuong = false;
        int giapLuyenTap = -1;
        bool isMacGiapLuyenTap = false;
        int setThienXinHang = 0;
        int setKirin = 0;
        int setSongoku = 0;
        int setPicolo = 0;
        int setOcTieu = 0;
        int setPikkoroDaimao = 0;
        int setKakarot = 0;
        int setCaDic = 0;
        int setNappa = 0;
        int setHuyDiet = 0;
        if (itemBody is not null)
        {
            foreach (var item in itemBody)
            {
                if (item is null || item.IsNull())
                {
                    continue;
                }
                if (item.IsNhapThe && !(owner?.IsNhapThe ?? false))
                {
                    continue;
                }
                if (item.Template.Type == 32 && giapLuyenTap == -1)
                {
                    giapLuyenTap = item.Id;
                    isMacGiapLuyenTap = true;
                }
                if (item.Template.IsThanLinh())
                {
                    setThanLinh = true;
                }
                if (item.Id is ItemNames.CAI_TRANG_THO_BUNMA or ItemNames.CAI_TRANG_THO_BUNMA_SEXY)
                {
                    isHaveEquipBulma = true;
                }
                if (item.Id == ItemNames.CAI_TRANG_MI_NUONG)
                {
                    isHaveEquipMiNuong = true;
                }
                if (item.Id == ItemNames.CAI_TRANG_XINBATO)
                {
                    isHaveEquipXinbato = true;
                }
                if (item.Id == ItemNames.CAI_TRANG_BUI_BUI)
                {
                    isHaveEquipBuiBui = true;
                }
                if (item.Template.IsHuyDiet())
                {
                    setHuyDiet++;
                }
                foreach (var option in item.ItemOptions)
                {
                    AddOption(option.Id, option.Param);
                    if (option.Id == 196)
                    {
                        OptionTuSat += option.Param;
                    }
                    else if (option.Id == 197)
                    {
                        OptionLaze += option.Param;
                    }
                    else if (option.Id == 221)
                    {
                        OptionKame += option.Param;
                    }
                    if (option.Id == 110)
                    {
                        doSaoPhaLe = true;
                    }
                    else if (option.Id == 116)
                    {
                        khangTdhs = true;
                    }
                    else if (option.Id == 25)
                    {
                        isHaveEquipInvisible = true;
                    }
                    else if (option.Id == 26)
                    {
                        isHaveEquipTransformIntoStone = true;
                    }
                    else if (option.Id == 29)
                    {
                        isHaveEquipTransformIntoChocolate = true;
                    }
                    else if (option.Id == 33)
                    {
                        isHaveEquipTeleport = true;
                    }
                    else if (option.Id == 105)
                    {
                        isVoHinh = true;
                    }
                    else if (option.Id == 106)
                    {
                        isUnaffectedCold = true;
                    }
                    else if (option.Id == 153)
                    {
                        isHaveEquipSelfExplosion = true;
                    }
                    else if (option.Id == 127)
                    {
                        setThienXinHang++;
                    }
                    else if (option.Id == 128)
                    {
                        setKirin++;
                    }
                    else if (option.Id == 129)
                    {
                        setSongoku++;
                    }
                    else if (option.Id == 130)
                    {
                        setPicolo++;
                    }
                    else if (option.Id == 131)
                    {
                        setOcTieu++;
                    }
                    else if (option.Id == 132)
                    {
                        setPikkoroDaimao++;
                    }
                    else if (option.Id == 133)
                    {
                        setKakarot++;
                    }
                    else if (option.Id == 134)
                    {
                        setCaDic++;
                    }
                    else if (option.Id == 135)
                    {
                        setNappa++;
                    }
                }
            }
        }
        IsSetThanLinh = setThanLinh;
        IsDoSaoPhaLe = doSaoPhaLe;
        IsKhangTDHS = khangTdhs;
        IsSetThienXinHang = setThienXinHang == 5;
        IsSetPikkoroDaimao = setPikkoroDaimao == 5;
        IsSetCaDic = setCaDic == 5;
        IsSetKirin = setKirin == 5;
        IsSetSongoku = setSongoku == 5;
        IsSetPicolo = setPicolo == 5;
        IsSetOcTieu = setOcTieu == 5;
        IsSetKakarot = setKakarot == 5;
        IsSetNappa = setNappa == 5;
        IsSetHuyDiet = setHuyDiet == 5;
        if (owner is not null)
        {
            owner.IsVoHinh = isVoHinh;
            owner.IsUnaffectedCold = isUnaffectedCold;
            owner.IsHaveEquipTeleportFlag = isHaveEquipTeleport;
            owner.IsHaveEquipSelfExplosion = isHaveEquipSelfExplosion;
            owner.IsHaveEquipInvisible = isHaveEquipInvisible;
            owner.IsHaveEquipTransformIntoChocolate = isHaveEquipTransformIntoChocolate;
            owner.IsHaveEquipTransformIntoStone = isHaveEquipTransformIntoStone;
            owner.IsHaveEquipXinbato = isHaveEquipXinbato;
            owner.IsHaveEquipBuiBui = isHaveEquipBuiBui;
            owner.IsHaveEquipBulma = isHaveEquipBulma;
            owner.IsHaveEquipMiNuong = isHaveEquipMiNuong;
        }

        if (owner is not null)
        {
            if (owner.IsNhapThe && owner.MyDisciple is not null)
            {
                if (owner.TypePorata > 0)
                {
                    Item? porata = owner.GetItemInBag(ItemNames.BONG_TAI_PORATA_CAP_3)
                        ?? owner.GetItemInBag(ItemNames.BONG_TAI_PORATA_CAP_2);
                    if (porata is not null)
                    {
                        foreach (var option in porata.ItemOptions)
                        {
                            AddOption(option.Id, option.Param);
                        }
                    }
                }
                byte petBonus = owner.MyDisciple.PetBonus;
                if (petBonus > 0)
                {
                    DamageFull += Utils.Utils.PercentOf(DamageFull, petBonus);
                    hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, petBonus);
                    mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, petBonus);
                }
            }
            if (owner.IsHuman)
            {
                Item? capsuleVip = owner.GetItemInBag(ItemNames.CAPSULE_VIPPRO);
                if (capsuleVip is not null && capsuleVip.ItemOptions.Count > 0)
                {
                    var option = capsuleVip.ItemOptions[0];
                    AddOption(option.Id, option.Param);
                }
            }
        }
        if (owner is not null)
        {
            foreach (var ambient in owner.GetAmbientEffectsSnapshot())
            {
                int[] option = ambient.GetItemOption();
                AddOption(option[0], option[1]);
            }
            if (owner.IsDisciple && owner.Master is not null)
            {
                if (owner.Master.IsUocLocPhat7)
                {
                    OptionHp.Add(5);
                    OptionMp.Add(5);
                    OptionDamage.Add(5);
                }
                if (owner.Master.IsUocThienMenh5)
                {
                    OptionHp.Add(10);
                    OptionMp.Add(10);
                    OptionDamage.Add(10);
                }
            }
        }
        DamageFull += GetOption(0);
        hpFullTemp += (GetOption(2) + GetOption(22)) * 1000L + GetOption(6) + GetOption(48);
        mpFullTemp += (GetOption(2) + GetOption(23)) * 1000L + GetOption(7) + GetOption(48);
        CriticalFull += GetOption(14) + GetOption(192);
        foreach (int param in OptionDamage)
        {
            DamageFull += DamageFull * param / 100;
        }
        foreach (int param in OptionHp)
        {
            hpFullTemp += hpFullTemp * param / 100;
        }
        foreach (int param in OptionMp)
        {
            mpFullTemp += mpFullTemp * param / 100;
        }
        if (owner is not null && owner.IsMonkey)
        {
            CriticalFull += 100;
        }
        DefenseFull += GetOption(47);
        if (owner is not null && owner.ItemBag is not null)
        {
            foreach (var bagItem in owner.ItemBag)
            {
                if (bagItem is null || bagItem.Template.Type != 32)
                {
                    continue;
                }
                if (giapLuyenTap != -1)
                {
                    break;
                }
                foreach (var option in bagItem.ItemOptions)
                {
                    if (option.Id == 9)
                    {
                        if (option.Param > 0)
                        {
                            giapLuyenTap = bagItem.Id;
                        }
                        break;
                    }
                }
                break;
            }
        }
        int dameAdd = giapLuyenTap switch
        {
            529 or 534 => 10,
            530 or 535 => 20,
            531 or 536 => 30,
            2268 => 40,
            _ => 0
        };
        if (isMacGiapLuyenTap)
        {
            dameAdd = -dameAdd;
        }
        Exactly = GetOption(10);
        PercentExactly = GetOption(18);
        Miss = GetOption(17);
        PercentMiss = GetOption(108);
        DamageFull += Utils.Utils.PercentOf(DamageFull, dameAdd - (owner?.DameDown ?? 0));
        if (GetOption(155) > 0)
        {
            hpFullTemp /= 2;
            mpFullTemp /= 2;
            DamageFull /= 2;
        }
        if (owner is not null && owner.PhuX > 0 && owner.Zone?.Map?.IsBlackDragonBall() == true)
        {
            hpFullTemp *= owner.PhuX;
            mpFullTemp *= owner.PhuX;
        }
        if (owner is not null)
        {
            if (IsSetNappa)
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 80);
            }
            if (IsSetPicolo)
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 80);
            }
            if (IsSetHuyDiet)
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
            }
            if (owner.IsMonkey)
            {
                hpFullTemp *= 2;
                mpFullTemp *= 2;
                int skillLevel = owner.GetSkill(SkillIds.BienHinh)?.Point ?? 1;
                DamageFull += Utils.Utils.PercentOf(DamageFull, skillLevel * 5L);
                Speed += 2;
            }
            if (owner.IsBoHuyet)
            {
                hpFullTemp *= 2;
            }
            if (owner.IsBoKhi)
            {
                mpFullTemp *= 2;
            }
            if (owner.IsCuongNo)
            {
                DamageFull *= 2;
            }
            if (owner.IsBoHuyet2)
            {
                hpFullTemp += hpFullTemp * 120 / 100;
            }
            if (owner.IsBoKhi2)
            {
                mpFullTemp += mpFullTemp * 120 / 100;
            }
            if (owner.IsCuongNo2)
            {
                DamageFull += DamageFull * 120 / 100;
            }
            if (owner.HasItemTime(78))
            {
                hpFullTemp += hpFullTemp * 15 / 100;
                mpFullTemp += mpFullTemp * 15 / 100;
            }
            if (owner.HasItemTime(79))
            {
                DamageFull += DamageFull * 15 / 100;
            }
            if (owner.IsUocLocPhat2)
            {
                hpFullTemp += hpFullTemp * 10 / 100;
                mpFullTemp += mpFullTemp * 10 / 100;
            }
            if (owner.IsUocLocPhat3)
            {
                DamageFull += DamageFull * 15 / 100;
            }
            if (owner.IsCaNoiGianActive)
            {
                DamageFull += DamageFull * 5 / 100;
            }
            if (owner.IsUocThienMenhHp)
            {
                hpFullTemp += hpFullTemp * 15 / 100;
            }
            if (owner.IsUocThienMenhKi)
            {
                mpFullTemp += mpFullTemp * 15 / 100;
            }
            if (owner.IsUocThienMenhDame)
            {
                DamageFull += DamageFull * 15 / 100;
            }
            if (owner.IsSachDacBiet(2))
            {
                DamageFull += DamageFull * 5 / 100;
            }
            if (owner.IsSachDacBiet(3))
            {
                hpFullTemp += hpFullTemp * 5 / 100;
            }
            if (owner.IsSachDacBiet(4))
            {
                mpFullTemp += mpFullTemp * 5 / 100;
            }
            if (owner.IsSachDacBiet(5))
            {
                AddOption(5, 5);
            }
            if (owner.IsSachDacBiet(6))
            {
                AddOption(94, 5);
            }
            if (owner.IsNgocThachActive)
            {
                AddOption(94, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.DA_MA_THUAT_SELECT1))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 15);
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 15);
            }
            if (owner.HasItemTime(ItemTimeNames.DA_MA_THUAT_SELECT2))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 15);
            }
            if (owner.IsDisciple && owner.Master?.HasItemTime(ItemTimeNames.DA_MA_THUAT_SELECT3) == true)
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_CUPCAKE))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 5);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_DONUT))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 5);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_KEM_NHO))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 5);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_TRAI_CAY))
            {
                AddOption(94, 5);
            }
            if (owner.HasItemTime(ItemTimeNames.BUA_TRANG_RAM))
            {
                AddOption(94, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_SEN_HONG))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.KEO_HUONG_NHAI))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.TRA_SEN))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_PIA))
            {
                AddOption(94, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.KEO_GUNG))
            {
                AddOption(5, 5);
            }
            if (owner.HasItemTime(ItemTimeNames.KEO_TONG_HOP))
            {
                AddOption(223, 3);
                AddOption(224, 3);
                AddOption(225, 3);
            }
            if (owner.HasItemTime(ItemTimeNames.CUA_RANG_ME))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.BACH_TUOC_NUONG))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.TOM_TAM_BOT_CHIEN_XU))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.MU_COI))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.SEN_HONG))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.NGOI_SAO_HI_VONG))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.SAO_VANG))
            {
                AddOption(101, 30);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_DEO_THO_NGOC))
            {
                AddOption(101, 30);
            }
            if (owner.HasItemTime(ItemTimeNames.NU_HOA_SEN))
            {
                AddOption(101, 100);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_DEO_HANG_NGA))
            {
                AddOption(101, 100);
            }
            if (owner.HasItemTime(ItemTimeNames.KEO_DEM_RAM))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.BANH_NUONG_RONG_TRANG))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
            }
            if (owner.IsHaveFood())
            {
                DamageFull += DamageFull / 10;
            }
            if (owner.HasItemTime(ItemTimeNames.DUA_XANH))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.HAT_DAU_VANG))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 5);
            }
            if (owner.HasItemTime(ItemTimeNames.DU_DU))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.NUOC_TANG_CUONG))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 5);
            }
            if (owner.HasItemTime(ItemTimeNames.NUOC_MIA_SAU_RIENG))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.NUOC_MIA_THOM))
            {
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.NUOC_MIA_KHONG_LO))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.MANG_CAU))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.TINH_THACH))
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, 10);
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, 10);
            }
            if (owner.HasItemTime(ItemTimeNames.HOA_THACH))
            {
                DamageFull += Utils.Utils.PercentOf(DamageFull, 10);
            }
            if (owner.MapPhuHo == 113)
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, owner.PercentPhuHo);
                mpFullTemp += Utils.Utils.PercentOf(mpFullTemp, owner.PercentPhuHo);
                DamageFull += Utils.Utils.PercentOf(DamageFull, owner.PercentPhuHo);
            }
            if (owner.MapPhuHo == 127)
            {
                hpFullTemp += 5_000_000;
                mpFullTemp += 5_000_000;
                DamageFull += 100_000;
            }
            ApplyClanRewardBuffs(owner, ref hpFullTemp, ref mpFullTemp);
            ApplyBonusLevelItem(owner, ref hpFullTemp, ref mpFullTemp);
            ApplyClanZoneOptions(owner, ref hpFullTemp, ref mpFullTemp);
            if (owner.IsHuytSao)
            {
                hpFullTemp += Utils.Utils.PercentOf(hpFullTemp, owner.HpPercent);
            }
            if (owner.Zone?.Map?.IsCold() == true && !owner.IsUnaffectedCold && !owner.IsBoss)
            {
                hpFullTemp /= 2;
                DamageFull /= 2;
            }
        }
        if (hpFullTemp <= 0)
        {
            hpFullTemp = 1;
        }
        if (mpFullTemp <= 0)
        {
            mpFullTemp = 1;
        }
        if (owner is not null && owner.IsNhapThe && owner.MyDisciple?.Info is { } fusedDiscipleInfo)
        {
            hpFullTemp += fusedDiscipleInfo.HpFull;
            mpFullTemp += fusedDiscipleInfo.MpFull;
            DamageFull += fusedDiscipleInfo.DamageFull;
        }
        HpFull = hpFullTemp;
        MpFull = mpFullTemp;
        if (Hp > HpFull)
        {
            Hp = HpFull;
        }
        if (Mp > MpFull)
        {
            Mp = MpFull;
        }
        if (Options.Length > 94)
        {
            Options[94] = Math.Min(Options[94], 85);
        }
        PercentMiss = Math.Min(PercentMiss, 85);
    }

    public void ApplyCharLevelPercent(List<long> powers)
    {
        if (powers.Count == 0)
        {
            return;
        }
        long range = 1;
        long offset = 0;
        int level = 0;
        for (int i = powers.Count - 1; i >= 0; i--)
        {
            if (Power >= powers[i])
            {
                range = i == powers.Count - 1 ? 1 : powers[i + 1] - powers[i];
                offset = Power - powers[i];
                level = i;
                break;
            }
        }
        Level = level;
        LevelPercent = range > 0 ? offset * 10000L / range : 0;
    }

    public int GetOption(int id) => id >= 0 && id < Options.Length ? Options[id] : 0;

    private void AddOption(int id, int param)
    {
        switch (id)
        {
            case 77:
                OptionHp.Add(param);
                break;
            case 103:
                OptionMp.Add(param);
                break;
            case 49:
            case 50:
            case 147:
            case 195:
                OptionDamage.Add(param);
                break;
            case 16:
            case 148:
            case 114:
                Speed = (byte)(Speed + Speed * param / 100);
                break;
            default:
                if (id >= 0 && id < Options.Length)
                {
                    Options[id] += param;
                }
                break;
        }
    }

    public void AddPotentialStats(int type)
    {
        Potential += ExpForOneAdd;
    }
}
