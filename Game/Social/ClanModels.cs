// ============================================================================
// Tệp: ClanModels.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Định nghĩa mô hình bang hội trong bộ nhớ gồm bang hội, thành viên và
//            tin nhắn bang hội kèm các hàm truy cập an toàn đa luồng.
// ============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Social;

public sealed class ClanMessageInfo
{
    private static int _autoIncrease;

    public int Id { get; set; }
    public int Type { get; set; }
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public int Time { get; set; }
    public string Chat { get; set; } = string.Empty;
    public byte Color { get; set; }
    public byte Role { get; set; }
    public int Receive { get; set; }
    public int MaxCap { get; set; }
    public bool IsNewMessage { get; set; }
    public short Head { get; set; }
    public short Body { get; set; }
    public short Leg { get; set; }
    public long Power { get; set; }

    public ClanMessageInfo()
    {
        Id = Interlocked.Increment(ref _autoIncrease) - 1;
        Time = (int)(JavaTime.CurrentTimeMillis() / 1000 - 1000000000L);
    }

    public void SetFashion(short head, short body, short leg)
    {
        Head = head;
        Body = body;
        Leg = leg;
    }
}

public sealed class ClanPendingItem
{
    public string Giver { get; set; } = string.Empty;
    public Item Item { get; set; } = new();
}

public sealed class ClanMemberInfo
{
    private readonly object _pendingLock = new();
    private readonly List<ClanPendingItem> _pendingItems = new();

    public long Id { get; set; }
    public int PlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public short Head { get; set; }
    public short Body { get; set; }
    public short Leg { get; set; }
    public byte Role { get; set; }
    public long PowerPoint { get; set; }
    public int Donate { get; set; }
    public int ReceiveDonate { get; set; }
    public int ClanPoint { get; set; }
    public int CurrClanPoint { get; set; }
    public DateTime JoinTime { get; set; } = DateTime.Now;
    public string ClanReward { get; set; } = "[]";

    public string GetStrJoinTime() => JoinTime.ToString("HH:mm:ss dd-MM-yyyy");

    /// <summary>Số ngày trọn vẹn kể từ khi thành viên gia nhập bang hội.</summary>
    public int GetNumberOfDaysJoinClan()
    {
        long nowMs = JavaTime.CurrentTimeMillis();
        long joinMs = new DateTimeOffset(DateTime.SpecifyKind(JoinTime, DateTimeKind.Local)).ToUnixTimeMilliseconds();
        return (int)Math.Max(0, (nowMs - joinMs) / 1000 / 60 / 60 / 24);
    }

    public void AddPendingItem(string giver, Item item)
    {
        lock (_pendingLock)
        {
            _pendingItems.Add(new ClanPendingItem { Giver = giver, Item = item });
        }
    }

    public List<ClanPendingItem> TakePendingItems()
    {
        lock (_pendingLock)
        {
            var result = _pendingItems.ToList();
            _pendingItems.Clear();
            return result;
        }
    }
}

public sealed class ClanInfo
{
    private readonly object _sync = new();
    private readonly List<ClanMemberInfo> _members = new();
    private readonly List<ClanMessageInfo> _messages = new();

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Abbreviation { get; set; } = string.Empty;
    public int LeaderId { get; set; }
    public string LeaderName { get; set; } = string.Empty;
    public string Slogan { get; set; } = string.Empty;
    public byte ImgId { get; set; }
    public byte Level { get; set; } = 1;
    public int ClanPoint { get; set; }
    public long PowerPoint { get; set; }
    public byte MaxMember { get; set; } = 10;
    public DateTime CreateTime { get; set; } = DateTime.Now;
    public string ItemBox { get; set; } = "[]";
    public long LastTimeRename { get; set; }
    public int RemainingTimesCanEnterTreasure { get; set; }
    public long LastTimeEnterTreasure { get; set; } = -1;
    public TreasureSession? Treasure { get; set; }

    public string GetStrCreateTime() => CreateTime.ToString("HH:mm:ss dd-MM-yyyy");

    public ClanMemberInfo? GetMember(int playerId)
    {
        lock (_sync)
        {
            return _members.FirstOrDefault(m => m.PlayerId == playerId);
        }
    }

    public int GetNumberMember()
    {
        lock (_sync)
        {
            return _members.Count;
        }
    }

    public void AddMember(ClanMemberInfo member)
    {
        lock (_sync)
        {
            if (_members.All(m => m.PlayerId != member.PlayerId))
            {
                _members.Add(member);
            }
        }
    }

    public ClanMemberInfo? RemoveMember(int playerId)
    {
        lock (_sync)
        {
            var member = _members.FirstOrDefault(m => m.PlayerId == playerId);
            if (member is not null)
            {
                _members.Remove(member);
            }
            return member;
        }
    }

    public List<ClanMemberInfo> GetMembersSnapshot()
    {
        lock (_sync)
        {
            foreach (var member in _members)
            {
                Player? online = SessionManager.FindChar(member.PlayerId);
                if (online is not null && online.Info is not null)
                {
                    member.Head = online.Head;
                    member.Body = online.Body;
                    member.Leg = online.Leg;
                    member.PowerPoint = online.Info.Power;
                }
            }
            return _members.ToList();
        }
    }

    public void SortMembers()
    {
        lock (_sync)
        {
            var sorted = _members.OrderBy(m => m.Role).ToList();
            _members.Clear();
            _members.AddRange(sorted);
        }
    }

    /// <summary>
    /// Cộng điểm bang và phát phần thưởng Ngọc Rồng Sao Đen cho toàn bộ thành viên
    /// (khuôn mẫu Clan.addClanRewardForMember kèm cộng điểm cho người giữ ngọc).
    /// </summary>
    public void AwardBlackDragonBall(int star, int holderPlayerId)
    {
        lock (_sync)
        {
            ClanPoint += 1;
            ClanMemberInfo? holder = _members.FirstOrDefault(m => m.PlayerId == holderPlayerId);
            if (holder is not null)
            {
                holder.ClanPoint += 1000;
                holder.CurrClanPoint += 1000;
            }
            long now = JavaTime.CurrentTimeMillis();
            bool receiveDirectly = star is 1 or 4 or 8 or 9 or 10;
            foreach (ClanMemberInfo member in _members)
            {
                JsonArray rewards;
                try
                {
                    rewards = JsonNode.Parse(member.ClanReward) as JsonArray ?? new JsonArray();
                }
                catch (JsonException)
                {
                    rewards = new JsonArray();
                }
                rewards.Add(new JsonObject
                {
                    ["star"] = star,
                    ["time_start"] = now,
                    ["time_end"] = now + 24L * 3600 * 1000,
                    ["delay"] = 3600L * 1000,
                    ["receive_time"] = 0,
                    ["number_of_times_received"] = 24,
                    ["can_be_received_directly"] = receiveDirectly
                });
                member.ClanReward = rewards.ToJsonString();
            }
        }
    }

    public int MessageCount
    {
        get
        {
            lock (_sync)
            {
                return _messages.Count;
            }
        }
    }

    public List<ClanMessageInfo> GetMessagesSnapshot()
    {
        lock (_sync)
        {
            return _messages.ToList();
        }
    }

    public ClanMessageInfo? GetMessage(int messageId)
    {
        lock (_sync)
        {
            return _messages.FirstOrDefault(m => m.Id == messageId);
        }
    }

    public ClanMessageInfo? GetMessage(int playerId, int type)
    {
        lock (_sync)
        {
            return _messages.FirstOrDefault(m => m.PlayerId == playerId && m.Type == type);
        }
    }

    public void StoreMessage(ClanMessageInfo message)
    {
        if (!message.IsNewMessage)
        {
            return;
        }
        lock (_sync)
        {
            _messages.RemoveAll(m => ReferenceEquals(m, message) || m.Id == message.Id);
            if (_messages.Count > 30 && _messages.Count > 29)
            {
                _messages.RemoveAt(29);
            }
            _messages.Insert(0, message);
        }
    }
}
