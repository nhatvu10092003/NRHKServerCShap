// ============================================================================
// Tệp: User.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ tài khoản người chơi: xác thực đăng nhập, kiểm tra khóa
//            tài khoản, chế độ bảo trì và khởi tạo nhân vật mới với dữ liệu mặc định.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed class User
{
    private static readonly short[][] HairIds =
    {
        new short[] { 64, 30, 31 },
        new short[] { 9, 29, 32 },
        new short[] { 6, 27, 28 }
    };

    private static readonly short[][] Locations =
    {
        // Đồng bộ NROServerNodejs: nhân vật mới bắt đầu tại Vách núi theo hành tinh.
        // Nhiệm vụ 0 sẽ dẫn người chơi về nhà tương ứng (21/22/23).
        new short[] { 39, 100, 384 },
        new short[] { 40, 100, 384 },
        new short[] { 41, 100, 384 }
    };

    private readonly UserRepository _repository = new();
    private readonly PlayerRepository _playerRepository = new();

    public int Id { get; private set; }
    public string Username { get; private set; }
    public string Password { get; private set; }
    public int Status { get; private set; }
    public int GoldBar { get; private set; }
    public int Role { get; private set; }
    public int Activated { get; private set; }
    public DateTime? LockTime { get; private set; }
    public Session? Session { get; private set; }

    public User(string username, string password, Session session)
    {
        Username = username.ToLowerInvariant();
        Password = password;
        Session = session;
    }

    public int Login()
    {
        var config = DragonBallServer.Current.Config;
        if (config.Game.Features.Maintenance)
        {
            return 5;
        }
        if (!Username.StartsWith("@guest.ingame_", StringComparison.Ordinal))
        {
            foreach (char c in Username)
            {
                bool allowed = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '@' or '_';
                if (!allowed)
                {
                    return 6;
                }
            }
        }

        UserData? data;
        try
        {
            data = _repository.FindByUsername(Username);
        }
        catch (Exception ex)
        {
            Utils.Log.Error("User.Login (truy vấn tài khoản)", ex);
            return 0;
        }
        if (data is null)
        {
            return 0;
        }
        bool passwordOk = Utils.Utils.CheckPassword(data.Password, Password)
            || string.Equals(data.Password, Password, StringComparison.Ordinal);
        if (!passwordOk)
        {
            return 0;
        }

        var flags = config.Game.Features;
        if (flags.ModeComingSoon && data.Role != 1)
        {
            var releaseTime = new DateTime(flags.ComingSoonYear, flags.ComingSoonMonth, flags.ComingSoonDay,
                flags.ComingSoonHour, flags.ComingSoonMinute, 0);
            if (DateTime.Now < releaseTime)
            {
                return 7;
            }
        }
        if (flags.ModeAdmin && data.Role != 1)
        {
            return 8;
        }

        Id = data.Id;
        Status = data.Status;
        LockTime = data.LockTime;
        GoldBar = data.GoldBar;
        Role = data.Role;
        Activated = data.Activated;

        var existing = SessionManager.FindUser(Username);
        if (existing.Count > 0)
        {
            foreach (var old in existing)
            {
                old.Session?.Disconnect();
            }
            return 3;
        }
        if (Status == 1)
        {
            return 2;
        }
        if (LockTime is not null)
        {
            return 4;
        }
        return 1;
    }

    public byte CreateChar(string name, byte gender, short hair)
    {
        try
        {
            int length = name.Length;
            if (length < 5 || length > 15)
            {
                return 1;
            }
            if (name.Contains("admin", StringComparison.Ordinal) || name.Contains("server", StringComparison.Ordinal))
            {
                return 5;
            }
            foreach (char c in name)
            {
                if (c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9')))
                {
                    return 2;
                }
            }
            if (_playerRepository.FindByName(name) is not null)
            {
                return 4;
            }
            if (gender > 2)
            {
                gender = 0;
            }
            short[] hairs = HairIds[gender];
            short chosenHair = hairs[0];
            foreach (short h in hairs)
            {
                if (h == hair)
                {
                    chosenHair = h;
                    break;
                }
            }
            short[] location = Locations[gender];
            var info = new PlayerInfo(gender);
            info.Recovery(PlayerInfo.All, 100);
            info.SetStamina();
            info.Power = 1_500_000;
            info.Potential = 1_500_000;

            var body = new List<Item>();
            var equipmentFirst = new Item((short)gender) { IndexUI = 0, Quantity = 1 };
            equipmentFirst.SetDefaultOptions();
            body.Add(equipmentFirst);
            var equipmentSecond = new Item((short)(gender + 6)) { IndexUI = 1, Quantity = 1 };
            equipmentSecond.SetDefaultOptions();
            body.Add(equipmentSecond);

            var box = new List<Item>();
            var boxItem0 = new Item(12) { IndexUI = 0, Quantity = 1 };
            boxItem0.SetDefaultOptions();
            box.Add(boxItem0);
            var boxItem1 = new Item(457) { IndexUI = 1, Quantity = 10 };
            boxItem1.SetDefaultOptions();
            boxItem1.AddItemOption(new ItemOption(30, 0));
            box.Add(boxItem1);
            var boxItem2 = new Item(595) { IndexUI = 2, Quantity = 999999 };
            boxItem2.SetDefaultOptions();
            box.Add(boxItem2);
            var boxItem3 = new Item(454) { IndexUI = 3, Quantity = 1 };
            boxItem3.SetDefaultOptions();
            box.Add(boxItem3);

            var bag = new List<Item>();
            var bagItem = new Item(194) { IndexUI = 0, Quantity = 1 };
            bagItem.SetDefaultOptions();
            bag.Add(bagItem);

            var achievements = new List<Achievement>();
            var achievementTemplates = ServerData.Current?.Achievements ?? new List<World.AchievementTemplate>();
            for (int i = 0; i < achievementTemplates.Count; i++)
            {
                achievements.Add(new Achievement(i));
            }

            int[] defaultSkillIds = gender switch
            {
                0 => new[] { 0, 1, 6, 9, 10, 20, 22, 19, 24 },
                1 => new[] { 2, 3, 7, 11, 12, 17, 18, 19, 26 },
                _ => new[] { 4, 5, 8, 13, 14, 21, 23, 19, 25 }
            };
            string defaultSkills = System.Text.Json.JsonSerializer.Serialize(
                defaultSkillIds.Select((id, index) => new
                {
                    id,
                    level = index == 0 ? 1 : 0,
                    last_time_use = 0L
                }));
            var data = new PlayerData
            {
                UserId = Id,
                ServerId = DragonBallServer.Current.Config.Server.Id,
                Name = name,
                Gender = gender,
                ClassId = gender,
                Head = chosenHair,
                Task = "{\"id\":0,\"index\":0,\"count\":0,\"lastTask\":0}",
                Gold = 10_000_000_000L,
                Gem = 500000,
                GemLock = 0,
                ItemBag = ItemJson.ToJson(bag),
                ItemBody = ItemJson.ToJson(body),
                ItemBox = ItemJson.ToJson(box),
                BoxCrackBall = "[]",
                Map = $"[{location[0]},{location[1]},{location[2]}]",
                Skill = defaultSkills,
                Info = System.Text.Json.JsonSerializer.Serialize(info),
                Clan = -1,
                Shortcut = $"[{defaultSkillIds[0]},-1,-1,-1,-1,-1,-1,-1,-1,-1]",
                MagicTree = "{\"level\":1,\"upgrade\":0,\"upgrade_time\":0,\"last_harvest\":0}",
                NumberCellBag = 100,
                NumberCellBox = 100,
                Friend = "[]",
                Enemy = "[]",
                Ship = 0,
                Fusion = 1,
                Porata = 0,
                ItemTime = "[]",
                Amulet = "[]",
                Achievement = System.Text.Json.JsonSerializer.Serialize(achievements),
                TimePlayed = 0,
                TypeTrainning = 0,
                Online = 0,
                TimeAtSplitFusion = 0,
                Head2 = -1,
                Body = -1,
                Leg = -1,
                CollectionBook = "[]",
                DataDHVT23 = "[0,0,0,0,0,0,0,0,0,0,0,0,0]",
                Thoivang = 0,
                DropItem = "{}",
                CountNumberOfSpecialSkillChanges = 0,
                CreateTime = DateTime.Now,
                ResetTime = DateTime.Now
            };
            _playerRepository.Create(data);
            return 0;
        }
        catch (Exception ex)
        {
            Utils.Log.Error("User.CreateChar", ex);
            return 3;
        }
    }

    public void Close()
    {
        Session = null;
        Password = string.Empty;
    }

    /// <summary>Đưa số thỏi vàng đã rút về 0 sau khi nhận vào hành trang.</summary>
    public void TakeGoldBar()
    {
        GoldBar = 0;
    }
}
