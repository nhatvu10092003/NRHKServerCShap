// ============================================================================
// Tệp: MiniDiscipleService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý thú cưng nhỏ (mini disciple) đi theo nhân vật: tạo hình từ
//            vật phẩm thú cưng, thêm/bớt khỏi khu vực và cập nhật vị trí mỗi 5 giây.
// ============================================================================

using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Trạng thái thú cưng nhỏ đang đi theo một nhân vật.</summary>
public sealed class MiniDiscipleState
{
    public Player Bot { get; set; } = null!;
    public Item Item { get; set; } = null!;
    public long LastMove { get; set; }
}

/// <summary>Nghiệp vụ thú cưng nhỏ (tương đương MiniDisciple và Player.setMiniDisciple).</summary>
public static class MiniDiscipleService
{
    private const int FollowDelayMs = 5000;
    private static int _nextMiniId = -2_000_000_000;

    /// <summary>Bật/tắt thú cưng nhỏ theo vật phẩm trong hành trang.</summary>
    public static void Toggle(Player owner, Item item)
    {
        if (owner.Zone is null)
        {
            return;
        }
        MiniDiscipleState? old = owner.MiniDisciple;
        if (old is null)
        {
            Player bot = CreateBot(owner, item);
            var state = new MiniDiscipleState
            {
                Bot = bot,
                Item = item,
                LastMove = JavaTime.CurrentTimeMillis()
            };
            owner.MiniDisciple = state;
            owner.Zone.RuntimeAddPlayer(bot);
            Move(owner, state, owner.Zone);
        }
        else
        {
            Detach(owner);
            if (!ReferenceEquals(old.Item, item))
            {
                Toggle(owner, item);
                return;
            }
        }
        RefreshOwnerStats(owner);
    }

    /// <summary>Cập nhật vị trí thú cưng nhỏ ngay khi chủ nhân di chuyển (khuôn mẫu Player.move).</summary>
    public static void MoveOnOwnerMove(Player owner)
    {
        MiniDiscipleState? state = owner.MiniDisciple;
        if (state is not null && state.Bot.Zone is not null)
        {
            Move(owner, state, state.Bot.Zone);
        }
    }

    private static void RefreshOwnerStats(Player owner)
    {
        owner.Info.SetInfo(owner.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, owner);
        owner.Service.LoadPoint();
    }

    /// <summary>Gỡ thú cưng nhỏ khỏi khu vực hiện tại của chủ nhân.</summary>
    public static void Detach(Player owner)
    {
        MiniDiscipleState? state = owner.MiniDisciple;
        if (state is null)
        {
            return;
        }
        owner.MiniDisciple = null;
        if (state.Bot.Zone is Zone zone)
        {
            zone.RuntimeRemovePlayer(state.Bot);
        }
    }

    /// <summary>Cập nhật vị trí thú cưng nhỏ mỗi 5 giây theo chủ nhân.</summary>
    public static void Tick(Zone zone, long now)
    {
        foreach (var owner in zone.GetPlayersSnapshot())
        {
            if (owner.IsBot)
            {
                continue;
            }
            MiniDiscipleState? state = owner.MiniDisciple;
            if (state is null || state.Bot.Zone != zone)
            {
                continue;
            }
            if (now - state.LastMove < FollowDelayMs)
            {
                continue;
            }
            Move(owner, state, zone);
        }
    }

    private static void Move(Player owner, MiniDiscipleState state, Zone zone)
    {
        Player bot = state.Bot;
        int x = owner.X + Utils.Utils.NextInt(-50, 51);
        short posX = (short)Math.Clamp(x, short.MinValue, short.MaxValue);
        bot.X = posX;
        bot.Y = owner.Y;
        state.LastMove = JavaTime.CurrentTimeMillis();
        bot.Service.PlayerMove(bot);
    }

    private static Player CreateBot(Player owner, Item item)
    {
        ItemTemplate template = item.Template;
        var bot = new Player
        {
            Id = Interlocked.Decrement(ref _nextMiniId),
            Name = string.Empty,
            Gender = owner.Gender,
            ClassId = 0,
            Head = (short)Math.Max(template.Head, 0),
            Body = (short)Math.Max(template.Body, 0),
            Leg = (short)Math.Max(template.Leg, 0),
            Bag = -1,
            IsBot = true,
            IsMiniDisciple = true,
            Master = owner,
            TypePk = 0,
            TestCharId = -1,
            KillCharId = -1,
            MapId = owner.MapId,
            X = owner.X,
            Y = owner.Y
        };
        bot.ItemBody = new Item?[15];
        bot.ItemBag = new Item?[20];
        bot.ItemBox = new Item?[20];
        var info = new PlayerInfo(0);
        bot.Info = info;
        info.SetInfo(bot.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
        info.ApplyCharLevelPercent(ServerData.Current?.Powers ?? new List<long>());
        info.PercentMiss = 10;
        bot.Skills = new List<NgocRongHoanKy.Game.Skills.Skill>();
        return bot;
    }
}
