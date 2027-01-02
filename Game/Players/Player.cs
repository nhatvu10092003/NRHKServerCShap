// ============================================================================
// Tệp: Player.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Đại diện cho nhân vật đang chơi: nạp và lưu dữ liệu, tính chỉ số
//            chiến đấu, vào/rời khu vực bản đồ và đồng bộ dữ liệu với cơ sở dữ liệu.
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    private readonly Service _localService;
    private bool _loggedOut;

    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte Gender { get; set; }
    public byte ClassId { get; set; }
    public short Head { get; set; }
    public short HeadDefault { get; set; }
    public short Body { get; set; } = -1;
    public short Leg { get; set; } = -1;
    public short Bag { get; set; } = -1;
    public short X { get; set; }
    public short Y { get; set; }
    public int MapId { get; set; } = 21;
    public int LastZoneId { get; set; }
    public byte PointPk { get; set; }
    public byte TypePk { get; set; }
    public byte Flag { get; set; }
    public byte Teleport { get; set; }
    public BabidiPoint? AccumulatedPoint { get; set; }
    public short MapPhuHo { get; set; } = -1;
    public short PercentPhuHo { get; set; }
    public int ClanId { get; set; } = -1;
    public int TaskIndex { get; set; }
    public bool IsNewMember { get; set; }
    public short IdAuraEff { get; set; } = -1;
    public short IdEffSetItem { get; set; } = -1;
    public short Eff5BuffHp { get; set; }
    public short Eff5BuffMp { get; set; }
    public short PetAvatar { get; set; }

    public long Gold { get; set; }
    public long BoxCoin { get; set; }
    public int Diamond { get; set; }
    public int DiamondLock { get; set; }
    public int NumberCellBag { get; set; } = 20;
    public int NumberCellBox { get; set; } = 20;

    public PlayerInfo Info { get; set; } = new();
    public VoiceSetting VoiceSetting { get; } = new();
    public TaskState TaskMain { get; set; } = new();
    public MagicTree MagicTree { get; set; } = new();
    public List<Skill> Skills { get; set; } = new();
    public short[] ItemDrop { get; set; } = new short[6];
    public Item?[] ItemBody { get; set; } = new Item?[15];
    public Item?[] ItemBag { get; set; } = new Item?[20];
    public Item?[] ItemBox { get; set; } = new Item?[20];
    public int[] Shortcut { get; set; } = { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };
    public List<Friend> Friends { get; set; } = new();
    public List<Achievement> Achievements { get; set; } = new();
    public List<EffectChar> Effects { get; set; } = new();
    public string BoxCrackBall { get; set; } = "[]";
    public string DataDHVT23 { get; set; } = "[0,0,0,0,0,0,0,0,0,0,0,0,0]";
    public byte RoundDhvt23 { get; set; }
    public int TimesOfDhvt23 { get; set; }
    public bool IsGetChest { get; set; }
    public int CountDhvtSieuHang { get; set; }
    public string DropItem { get; set; } = "{}";
    public int Thoivang { get; set; }
    public int CountNumberOfSpecialSkillChanges { get; set; }
    public string? CollectionBook { get; set; }
    public string? SpecialSkill { get; set; }
    public int ShipData { get; set; }
    public bool IsAutoPlay { get; set; }
    public int NumberVongQuay { get; set; }
    public int RewardMoc { get; set; }
    public bool IsNoNeedToConfirm { get; set; }
    public int FusionType { get; set; } = 1;
    public int TypePorata { get; set; }
    public string? ItemTimeData { get; set; }
    public string? AmuletData { get; set; }
    public string? StudyingData { get; set; }
    public string? EnemyData { get; set; }
    public string? AchievementData { get; set; }
    public DateTime? ResetTime { get; set; }

    public long LastSaveData { get; set; } = JavaTime.CurrentTimeMillis();
    public int TimePlayed { get; set; }
    public int TypeTrainning { get; set; }
    public MabuEggState? MabuEgg { get; set; }
    public MiniDiscipleState? MiniDisciple { get; set; }
    public int PointBoMong { get; set; }
    public int CountNhiemVuBoMong { get; set; }
    public long LastResetNvBoMong { get; set; }
    public int LastCoinValue { get; set; }
    public int CountTaskCompletedToday { get; set; }
    public BoMongMission? CurrentNhiemVuBoMong { get; set; }
    public long TrainStartTime { get; set; }
    public long TrainDurationAccumulated { get; set; }

    public bool IsBot { get; set; }
    public bool IsDisciple { get; set; }
    public Player? MyDisciple { get; set; }
    public byte SkillOpened { get; set; }
    public byte PetBonus { get; set; }
    public byte DiscipleStatus { get; set; }
    public bool IsAttacking { get; set; }
    public long DiscipleDeadTime { get; set; }
    public long TimeAtSplitFusion { get; set; }
    public long LastTimeUsePorata { get; set; }
    public int TestCharId { get; set; } = -1;
    public int KillCharId { get; set; } = -1;
    public int BaiSuId { get; set; } = -1;

    public Session? Session { get; private set; }
    public Service Service => (Session?.Service as Service) ?? _localService;
    public Zone? Zone { get; set; }
    public TMap? Map => ServerData.Current?.GetMap(MapId);
    public bool IsHuman => !IsBot;
    public bool IsOnline => Session is not null;

    public Player()
    {
        _localService = new Service(this);
    }

    public void AttachSession(Session session)
    {
        Session = session;
    }

    public static Player FromData(PlayerData data)
    {
        var player = new Player
        {
            Id = data.Id,
            UserId = data.UserId,
            Name = data.Name,
            Gender = (byte)data.Gender,
            ClassId = (byte)data.ClassId,
            Head = (short)data.Head,
            HeadDefault = (short)data.Head,
            Gold = data.Gold,
            Diamond = data.Gem,
            DiamondLock = data.GemLock,
            ClanId = data.Clan,
            NumberCellBag = data.NumberCellBag > 0 ? data.NumberCellBag : 20,
            NumberCellBox = data.NumberCellBox > 0 ? data.NumberCellBox : 20,
            BoxCrackBall = string.IsNullOrEmpty(data.BoxCrackBall) ? "[]" : data.BoxCrackBall,
            DataDHVT23 = string.IsNullOrEmpty(data.DataDHVT23) ? "[0,0,0,0,0,0,0,0,0,0,0,0,0]" : data.DataDHVT23,
            DropItem = string.IsNullOrEmpty(data.DropItem) ? "{}" : data.DropItem,
            Thoivang = data.Thoivang,
            CountNumberOfSpecialSkillChanges = data.CountNumberOfSpecialSkillChanges,
            CollectionBook = data.CollectionBook,
            SpecialSkill = data.SpecialSkill,
            ShipData = data.Ship,
            FusionType = data.Fusion,
            TypePorata = data.Porata,
            IsNhapThe = data.Fusion == 4,
            TimeAtSplitFusion = data.TimeAtSplitFusion,
            ItemTimeData = data.ItemTime,
            AmuletData = data.Amulet,
            StudyingData = data.Studying,
            EnemyData = data.Enemy,
            AchievementData = data.Achievement,
            TimePlayed = data.TimePlayed,
            TypeTrainning = data.TypeTrainning,
            ResetTime = data.ResetTime,
            PointBoMong = data.PointBoMong,
            CountNhiemVuBoMong = data.CountNhiemVuBoMong,
            LastResetNvBoMong = data.LastResetNvBoMong,
            LastCoinValue = data.LastCoinValue,
            CountTaskCompletedToday = data.CountTaskCompletedToday
        };

        player.ItemBody = new Item?[15];
        player.ItemBag = new Item?[player.NumberCellBag];
        player.ItemBox = new Item?[player.NumberCellBox];
        player.ParseDhvt23Data();

        try
        {
            player.Info = string.IsNullOrWhiteSpace(data.Info)
                ? new PlayerInfo(player.Gender)
                : JsonSerializer.Deserialize<PlayerInfo>(data.Info) ?? new PlayerInfo(player.Gender);
        }
        catch
        {
            player.Info = new PlayerInfo(player.Gender);
        }
        if (player.Info.Power <= 0)
        {
            player.Info.Power = 1500000;
        }

        LoadItems(player.ItemBody, data.ItemBody, true);
        LoadItems(player.ItemBag, data.ItemBag, false);
        LoadItems(player.ItemBox, data.ItemBox, false);
        player.Info.SetInfo(player.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, player);
        if (player.Info.Hp <= 0)
        {
            player.Info.Hp = player.Info.HpFull;
        }
        else if (player.Info.Hp > player.Info.HpFull)
        {
            player.Info.Hp = player.Info.HpFull;
        }
        if (player.Info.Mp <= 0)
        {
            player.Info.Mp = player.Info.MpFull;
        }
        else if (player.Info.Mp > player.Info.MpFull)
        {
            player.Info.Mp = player.Info.MpFull;
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(data.Skill))
            {
                using var doc = JsonDocument.Parse(data.Skill);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var element in doc.RootElement.EnumerateArray())
                    {
                        int templateId;
                        int point = 1;
                        long lastTimeUse = 0;
                        if (element.ValueKind == JsonValueKind.Number)
                        {
                            templateId = (int)element.GetDouble();
                        }
                        else if (element.ValueKind == JsonValueKind.Array)
                        {
                            var values = element.EnumerateArray().ToArray();
                            if (values.Length == 0 || !values[0].TryGetInt32(out templateId))
                            {
                                continue;
                            }
                            point = values.Length > 1 && values[1].TryGetInt32(out int arrayPoint)
                                ? arrayPoint
                                : 1;
                            lastTimeUse = values.Length > 2 && values[2].TryGetInt64(out long arrayLastUse)
                                ? arrayLastUse
                                : 0;
                        }
                        else if (element.ValueKind == JsonValueKind.Object)
                        {
                            templateId = element.TryGetProperty("id", out var idProp) ? idProp.GetInt32()
                                : element.TryGetProperty("templateId", out var tp) ? tp.GetInt32() : 0;
                            if (element.TryGetProperty("level", out var levelProp))
                            {
                                point = levelProp.GetInt32();
                            }
                            else if (element.TryGetProperty("point", out var pProp))
                            {
                                point = pProp.GetInt32();
                            }
                            if (element.TryGetProperty("last_time_use", out var lastUseProp) && lastUseProp.ValueKind == JsonValueKind.Number)
                            {
                                lastTimeUse = lastUseProp.GetInt64();
                            }
                        }
                        else
                        {
                            continue;
                        }
                        Skill? skill = point > 0
                            ? ServerData.Current?.FindSkill(player.ClassId, templateId, point)?.Clone()
                            : ServerData.Current?.FindSkill(player.ClassId, templateId, 1)?.Clone();
                        if (skill is not null && point <= 0)
                        {
                            skill.Point = 0;
                            skill.Id = -1;
                        }
                        if (skill is not null)
                        {
                            if (player.Id != 1)
                            {
                                skill.LastTimeUseThisSkill = lastTimeUse;
                            }
                            player.Skills.Add(skill);
                        }
                    }
                }
            }
        }
        catch
        {
            // Bỏ qua dữ liệu kỹ năng hỏng
        }
        if (player.Skills.Count == 0)
        {
            player.LoadDefaultSkills();
        }

        if (!string.IsNullOrWhiteSpace(data.Task))
        {
            try
            {
                player.TaskMain = JsonSerializer.Deserialize<TaskState>(data.Task) ?? TaskState.Initial;
            }
            catch
            {
                player.TaskMain = TaskState.Initial;
            }
        }
        else
        {
            player.TaskMain = TaskState.Initial;
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(data.MagicTree))
            {
                player.MagicTree = JsonSerializer.Deserialize<MagicTree>(data.MagicTree) ?? new MagicTree();
            }
        }
        catch
        {
            player.MagicTree = new MagicTree();
        }
        // Dữ liệu cũ hoặc JSON thiếu level không được làm cây đậu mới/rỗng về cấp 0.
        if (player.MagicTree.Level < 1)
        {
            player.MagicTree.Level = 1;
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(data.Friend))
            {
                player.Friends = JsonSerializer.Deserialize<List<Friend>>(data.Friend) ?? new List<Friend>();
            }
        }
        catch
        {
            player.Friends = new List<Friend>();
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(data.Shortcut))
            {
                var arr = JsonSerializer.Deserialize<int[]>(data.Shortcut);
                if (arr is not null && arr.Length > 0)
                {
                    player.Shortcut = arr;
                }
            }
        }
        catch
        {
            // Giữ mặc định
        }

        foreach (int shortcut in player.Shortcut)
        {
            var skill = player.Skills.FirstOrDefault(s => s.Template.Id == shortcut && s.Point > 0 && s.Id >= 0);
            if (skill is not null)
            {
                player.Select = skill;
                break;
            }
        }
        player.Select ??= player.Skills.FirstOrDefault(s => s.Point > 0 && s.Template.IsAttackSkill());

        // Nhân vật cũ có thể chưa từng lưu shortcut hoặc shortcut chỉ chứa
        // kỹ năng đã reset. Chuẩn hóa ô đầu tiên theo kỹ năng chiến đấu đã
        // học để client luôn có kỹ năng hợp lệ ngay lần đăng nhập đầu tiên.
        var firstLearnedAttack = player.Skills.FirstOrDefault(s => s.Point > 0 && s.Id >= 0 && s.Template.IsAttackSkill());
        if (firstLearnedAttack is not null &&
            (player.Shortcut is null || player.Shortcut.Length < 10 || !player.Shortcut.Any(s =>
                player.Skills.Any(skill => skill.Template.Id == s && skill.Point > 0 && skill.Id >= 0))))
        {
            player.Shortcut = Enumerable.Repeat(-1, 10).ToArray();
            player.Shortcut[0] = firstLearnedAttack.Template.Id;
        }

        ParsePosition(player, data.Map);
        player.HeadDefault = (short)(data.Head > 0 ? data.Head : data.Head2 > 0 ? data.Head2 : player.Head);
        player.Head = (short)(data.Head2 > 0 ? data.Head2 : player.HeadDefault);
        if (data.Body > 0) player.Body = (short)data.Body;
        if (data.Leg > 0) player.Leg = (short)data.Leg;
        return player;
    }

    private void LoadDefaultSkills()
    {
        var data = ServerData.Current;
        if (data is null)
        {
            return;
        }
        int[] defaultSkillIds = Gender switch
        {
            0 => new[] { 0, 1, 6, 9, 10, 20, 22, 19, 24 },
            1 => new[] { 2, 3, 7, 11, 12, 17, 18, 19, 26 },
            _ => new[] { 4, 5, 8, 13, 14, 21, 23, 19, 25 }
        };
        for (int i = 0; i < defaultSkillIds.Length; i++)
        {
            var templateSkill = data.FindSkill(ClassId, defaultSkillIds[i], 1)?.Clone();
            if (templateSkill is not null)
            {
                if (i > 0)
                {
                    templateSkill.Point = 0;
                    templateSkill.Id = -1;
                }
                Skills.Add(templateSkill);
            }
        }
    }

    private static int MapBodySlot(int type)
    {
        int slot = type;
        if (type == 32)
        {
            slot = 6;
        }
        else if (type == 23 || type == 24)
        {
            slot = 7;
        }
        else if (type == 11)
        {
            slot = 8;
        }
        else if (type == 37)
        {
            slot = 9;
        }
        else if (type == Item.TypePetTheo)
        {
            slot = 10;
        }
        else if (type == Item.TypePetBay || type == Item.TypePetBayBac1 || type == Item.TypePetBayBac2)
        {
            slot = 11;
        }
        else if (type == Item.TypeDanhHieu)
        {
            slot = 12;
        }
        else if (type == Item.TypeNgocBoi)
        {
            slot = 13;
        }
        else if (type == Item.TypeHaoQuang)
        {
            slot = 14;
        }
        if (slot > 35)
        {
            slot = 17;
        }
        return slot;
    }

    private static void LoadItems(Item?[] slots, string? json, bool isBody)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }
        List<Item> items;
        try
        {
            items = ItemJson.ParseArray(json);
        }
        catch
        {
            return;
        }
        foreach (var item in items)
        {
            if (item is null || item.IsNull())
            {
                continue;
            }
            int slot = isBody ? MapBodySlot(item.Template.Type) : item.IndexUI;
            if (slot < 0)
            {
                slot = item.IndexUI;
            }
            if (slot < 0 || slot >= slots.Length)
            {
                slot = Array.IndexOf(slots, null);
            }
            if (slot >= 0 && slot < slots.Length)
            {
                slots[slot] = item;
            }
        }
    }

    private static void ParsePosition(Player player, string? mapJson)
    {
        if (string.IsNullOrWhiteSpace(mapJson))
        {
            ApplyDefaultPosition(player);
            return;
        }
        try
        {
            using var doc = JsonDocument.Parse(mapJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Number)
            {
                player.MapId = doc.RootElement.GetInt32();
                ApplyDefaultPosition(player);
                return;
            }
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                var arr = doc.RootElement;
                if (arr.GetArrayLength() >= 1) player.MapId = arr[0].GetInt32();
                if (arr.GetArrayLength() >= 2) player.X = (short)arr[1].GetInt32();
                if (arr.GetArrayLength() >= 3) player.Y = (short)arr[2].GetInt32();
                return;
            }
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (TryGetInt(doc.RootElement, out int mapId, "map", "mapId", "id"))
                {
                    player.MapId = mapId;
                }
                if (TryGetInt(doc.RootElement, out int zoneId, "zone", "zoneId"))
                {
                    player.LastZoneId = zoneId;
                }
                if (TryGetInt(doc.RootElement, out int x, "x"))
                {
                    player.X = (short)x;
                }
                if (TryGetInt(doc.RootElement, out int y, "y"))
                {
                    player.Y = (short)y;
                }
                if (player.X == 0 && player.Y == 0)
                {
                    ApplyDefaultPosition(player);
                }
                return;
            }
        }
        catch
        {
            // Rơi xuống vị trí mặc định
        }
        ApplyDefaultPosition(player);
    }

    private static bool TryGetInt(JsonElement element, out int value, params string[] names)
    {
        value = 0;
        foreach (string name in names)
        {
            if (element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.Number)
            {
                value = prop.GetInt32();
                return true;
            }
        }
        return false;
    }

    private static void ApplyDefaultPosition(Player player)
    {
        short[] defX = { 100, 100, 100 };
        short[] defY = { 384, 384, 384 };
        int g = Math.Clamp((int)player.Gender, 0, 2);
        if (player.X == 0) player.X = defX[g];
        if (player.Y == 0) player.Y = defY[g];
    }

    private int GetStartingMapId()
    {
        return Gender switch
        {
            0 => 39,
            1 => 40,
            _ => 41
        };
    }

    public string MapPositionJson()
    {
        return JsonSerializer.Serialize(new[] { MapId, (int)X, (int)Y });
    }

    public PlayerData ToData()
    {
        return new PlayerData
        {
            Id = Id,
            UserId = UserId,
            Name = Name,
            Gender = Gender,
            ClassId = ClassId,
            Head = HeadDefault,
            Task = JsonSerializer.Serialize(TaskMain),
            Gold = Gold,
            Gem = Diamond,
            GemLock = DiamondLock,
            ItemBag = ItemJson.ToJson(ItemBag.Where(i => i is not null).Select(i => i!)),
            ItemBody = ItemJson.ToJson(ItemBody.Where(i => i is not null).Select(i => i!)),
            ItemBox = ItemJson.ToJson(ItemBox.Where(i => i is not null).Select(i => i!)),
            BoxCrackBall = BoxCrackBall,
            Map = MapPositionJson(),
            Skill = JsonSerializer.Serialize(Skills.Select(s => new
            {
                id = s.Template.Id,
                level = s.Point,
                last_time_use = s.LastTimeUseThisSkill
            })),
            Info = JsonSerializer.Serialize(Info),
            Clan = ClanId,
            Shortcut = JsonSerializer.Serialize(Shortcut),
            MagicTree = JsonSerializer.Serialize(MagicTree),
            NumberCellBag = NumberCellBag,
            NumberCellBox = NumberCellBox,
            Friend = JsonSerializer.Serialize(Friends),
            Enemy = EnemyData,
            Ship = ShipData,
            Fusion = FusionType,
            Porata = TypePorata,
            TimeAtSplitFusion = TimeAtSplitFusion,
            ItemTime = ItemTimeData,
            Amulet = AmuletData,
            Achievement = AchievementData,
            Studying = StudyingData,
            TimePlayed = TimePlayed,
            TypeTrainning = TypeTrainning,
            Head2 = Head,
            Body = Body,
            Leg = Leg,
            CollectionBook = CollectionBook,
            CountNumberOfSpecialSkillChanges = CountNumberOfSpecialSkillChanges,
            SpecialSkill = SpecialSkill,
            ResetTime = ResetTime ?? DateTime.Now,
            DataDHVT23 = BuildDhvt23Data(),
            Thoivang = Thoivang,
            DropItem = DropItem,
            PointBoMong = PointBoMong,
            CountNhiemVuBoMong = CountNhiemVuBoMong,
            LastResetNvBoMong = LastResetNvBoMong,
            LastCoinValue = LastCoinValue,
            CountTaskCompletedToday = CountTaskCompletedToday
        };
    }

    public void ParseDhvt23Data()
    {
        RoundDhvt23 = 0;
        TimesOfDhvt23 = 0;
        IsGetChest = false;
        CountDhvtSieuHang = 0;
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(DataDHVT23) ? "[0,0,0,0]" : DataDHVT23);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return;
            }
            JsonElement root = doc.RootElement;
            if (root.GetArrayLength() > 0 && root[0].TryGetInt32(out int round))
            {
                RoundDhvt23 = (byte)Math.Clamp(round, 0, byte.MaxValue);
            }
            if (root.GetArrayLength() > 1 && root[1].TryGetInt32(out int times))
            {
                TimesOfDhvt23 = Math.Max(0, times);
            }
            if (root.GetArrayLength() > 2 && root[2].TryGetInt32(out int chest))
            {
                IsGetChest = chest == 1;
            }
            if (root.GetArrayLength() > 3 && root[3].TryGetInt32(out int count))
            {
                CountDhvtSieuHang = Math.Max(0, count);
            }
        }
        catch
        {
            RoundDhvt23 = 0;
            TimesOfDhvt23 = 0;
            IsGetChest = false;
            CountDhvtSieuHang = 0;
        }
    }

    public string BuildDhvt23Data() =>
        $"[{(int)RoundDhvt23},{TimesOfDhvt23},{(IsGetChest ? 1 : 0)},{CountDhvtSieuHang}]";

    public void SaveData()
    {
        try
        {
            LastSaveData = JavaTime.CurrentTimeMillis();
            new PlayerRepository().Save(ToData());
            MabuEggService.SaveIfPresent(this);
            DiscipleBotService.Persist(this);
        }
        catch (Exception ex)
        {
            Log.Error("Player.SaveData", ex);
        }
    }

    public void Enter()
    {
        if (_loggedOut)
        {
            return;
        }
        if (IsHuman)
        {
            MabuEgg = MabuEggService.Load(this);
            BoMongService.LoadMission(this);
            BoMongService.SyncDatSm(this);
        }
        var map = Map;
        if (map is null)
        {
            int startingMapId = GetStartingMapId();
            _ = Task.Run(async () =>
            {
                try
                {
                    var data = new PlayerRepository().FindById(Id);
                    if (data is not null)
                    {
                        MapId = startingMapId;
                        ApplyDefaultPosition(this);
                    }
                }
                catch { }
                await Task.CompletedTask;
            });
            MapId = startingMapId;
        }
        map = Map ?? ServerData.Current?.GetMap(GetStartingMapId());
        if (IsHuman)
        {
            if (FusionType == 4 && !HasItemTime(ItemTimeNames.HOP_THE))
            {
                IsNhapThe = true;
                AddItemTime(ItemTimeNames.HOP_THE, Gender == 1 ? 3901 : 3790, 10);
            }
            DiscipleBotService.RestoreOnLogin(this);
            BaiSuId = NgocRongHoanKy.Game.Social.BaiSuService.LoadPartnerId(Id);
        }
        if (map is not null)
        {
            if (map.IsBlackDragonBall())
            {
                if (!BlackDragonBallExpansion.IsActive || !BlackDragonBallExpansion.TryJoin(map, this, out _))
                {
                    int homeMapId = Gender switch
                    {
                        0 => MapNames.NHA_GOHAN,
                        1 => MapNames.NHA_MOORI,
                        _ => MapNames.NHA_BROLY
                    };
                    MapId = homeMapId;
                    X = 100;
                    Y = 336;
                    map = ServerData.Current?.GetMap(homeMapId) ?? map;
                    if (map.IsBlackDragonBall())
                    {
                        map = ServerData.Current?.GetMap(MapNames.NHA_GOHAN) ?? map;
                    }
                    if (map is not null)
                    {
                        ZoneManager.Join(map, this);
                    }
                }
            }
            else
            {
                ZoneManager.Join(map, this);
            }
        }

        if (IsHuman)
        {
            BoMongService.CheckDatSmAfterLogin(this);
        }
        new PlayerRepository().SetOnline(Id, 1);
        LastSaveData = JavaTime.CurrentTimeMillis();

        if (Session is null)
        {
            return;
        }
        var service = Service;
        NgocRongHoanKy.Game.Minigames.LuckyRoundService.LoadPoint(this);
        service.LoadAll();
        service.LoadPoint();
        service.LoadSkill();
        service.LoadHP();
        service.LoadMP();
        service.SetItemBody();
        service.SetItemBag();
        service.SetTask();
        service.GameInfo();
        service.SetTileSet();
        service.SendMapRuntimeInfo();
        if (Shortcut is not null && Shortcut.Length >= 10 && Shortcut.Any(s => s != -1))
        {
            var shortcutData = new byte[10];
            for (int i = 0; i < 10; i++)
            {
                shortcutData[i] = (byte)Shortcut[i];
            }
            service.ChangeOnSkill(shortcutData);
        }
        if (MabuEgg is not null && Zone?.MapId == 21 + Gender)
        {
            MabuEggService.Send(this);
        }
        service.UpdateSkill();
        service.UpdateMap();
        service.UpdateItem(100);
        service.UpdateData();
        NgocRongHoanKy.Game.Social.ClanService.ReceivePendingItems(this);
        if (IsHuman)
        {
            NgocRongHoanKy.Game.Rankings.TopRewardService.CheckAndReward(this);
            NgocRongHoanKy.Game.Rankings.TopRewardService.ScheduleWhisRewardCheck(this);
            NgocRongHoanKy.Game.Rankings.TopRewardService.ScheduleSuperRankRewardCheck(this);
        }

        if (Zone is not null)
        {
            foreach (var other in Zone.Players.ToList())
            {
                if (other == this || other.Session is null)
                {
                    continue;
                }
                other.Session.SendMessage(Service.BuildPlayerAddMessage(this));
            }
            if (Zone.IsBlackDragonBallZone)
            {
                Zone.HandleBlackDragonBallEnter(this);
            }
        }
    }

    public void ChatMap(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        if (text.Length > 100)
        {
            text = text[..100];
        }
        if (MyDisciple is not null && !IsNhapThe)
        {
            string tmp = Utils.Utils.Unaccent(text).Trim();
            if (tmp.Equals("di theo", StringComparison.OrdinalIgnoreCase)
                || tmp.Equals("follow", StringComparison.OrdinalIgnoreCase))
            {
                DiscipleBotService.PetStatus(this, 0);
                return;
            }
            if (tmp.Equals("bao ve", StringComparison.OrdinalIgnoreCase)
                || tmp.Equals("protect", StringComparison.OrdinalIgnoreCase))
            {
                DiscipleBotService.PetStatus(this, 1);
                return;
            }
            if (tmp.Equals("tan cong", StringComparison.OrdinalIgnoreCase)
                || tmp.Equals("attack", StringComparison.OrdinalIgnoreCase))
            {
                DiscipleBotService.PetStatus(this, 2);
                return;
            }
            if (tmp.Equals("ve nha", StringComparison.OrdinalIgnoreCase)
                || tmp.Equals("go home", StringComparison.OrdinalIgnoreCase))
            {
                DiscipleBotService.PetStatus(this, 3);
                return;
            }
            const string renamePrefix = "ten con la ";
            if (tmp.StartsWith(renamePrefix, StringComparison.OrdinalIgnoreCase))
            {
                string name = text.Substring(renamePrefix.Length).Trim();
                if (string.IsNullOrWhiteSpace(tmp) || name.Length < 5 || name.Length > 15)
                {
                    Service.SendThongBao("Tên không hợp lệ!");
                    return;
                }
                int index = GetIndexBagById(400);
                if (index == -1)
                {
                    return;
                }
                RemoveItem(index, 1);
                Player bot = MyDisciple;
                bot.Name = name;
                if (Zone is not null)
                {
                    foreach (var other in Zone.Players.ToArray())
                    {
                        other.Service.PlayerLoadAll(bot);
                    }
                }
                Service.SendChatById(bot.Id, "Cảm ơn sư phụ, tên con từ nay sẽ là " + name);
                DiscipleBotService.Persist(this);
                return;
            }
        }
        if (Zone is not null)
        {
            foreach (var other in Zone.Players.ToList())
            {
                other.Service.Chat(this, text);
            }
        }
    }

    public void Move(short x, short y)
    {
        X = x;
        Y = y;
        DiscipleBotService.OnOwnerMove(this);
        if (Zone is not null)
        {
            foreach (var other in Zone.Players.ToList())
            {
                if (other != this)
                {
                    other.Service.Move(this);
                }
            }
        }
    }

    public void Logout()
    {
        if (_loggedOut)
        {
            return;
        }
        _loggedOut = true;
        try
        {
            SaveData();
            if (ItemLoot is not null && IsDragonBallNamecId(ItemLoot.Id))
            {
                DropItemLoot();
            }
            var zone = Zone;
            if (zone is not null)
            {
                MiniDiscipleService.Detach(this);
                DiscipleBotService.Detach(this, false);
                BossManager.OnPlayerLeaveMap(this);
                Game.Combat.DuelService.ResolveOnLeave(this);
                zone.RuntimeRemovePlayer(this);
            }
            ClearAmbientEffect();
            new PlayerRepository().SetOffline(Id);
        }
        catch (Exception ex)
        {
            Log.Error("Player.Logout", ex);
        }
        Session = null;
    }
}
