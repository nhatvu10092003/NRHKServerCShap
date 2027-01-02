// ============================================================================
// Tệp: ClanService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý bang hội trong bộ nhớ và xử lý các gói tin bang hội: ảnh bang,
//            tìm kiếm, xem thành viên, tạo/cập nhật bang, tin nhắn, mời, xin đậu,
//            đuổi/phong chức, rời bang và nhận vật phẩm được gửi khi offline.
// ============================================================================

using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Social;

public static class ClanService
{
    private const byte NpcMeo = 5;
    private const int MinTaskId = 12;
    private const int MaxSearchResult = 20;
    private const int RequestPeanCooldownSeconds = 300;
    private const int MaxClanMemberDefault = 10;
    private const int ClanNameMaxLength = 30;
    private const byte LevelMax = 20;
    private const long RenameCooldownMs = 60_000L;

    private static readonly object Sync = new();
    private static readonly Dictionary<int, ClanInfo> Clans = new();
    private static readonly ClanRepository Repository = new();
    private static readonly PlayerRepository PlayerRepo = new();
    private static bool _loaded;

    public static void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }
        lock (Sync)
        {
            if (_loaded)
            {
                return;
            }
            try
            {
                List<ClanInfo> clans = Repository.LoadClans();
                Clans.Clear();
                foreach (ClanInfo clan in clans)
                {
                    Clans[clan.Id] = clan;
                }
                foreach (var (clanId, member) in Repository.LoadMembers())
                {
                    if (Clans.TryGetValue(clanId, out ClanInfo? clan))
                    {
                        clan.AddMember(member);
                    }
                    else
                    {
                        try
                        {
                            Repository.DeleteMemberById(member.Id);
                        }
                        catch (Exception ex)
                        {
                            Log.Error("ClanService.EnsureLoaded.DeleteOrphan", ex);
                        }
                    }
                }
                foreach (ClanInfo clan in Clans.Values)
                {
                    clan.SortMembers();
                }
            }
            catch (Exception ex)
            {
                Log.Error("ClanService.EnsureLoaded", ex);
            }
            _loaded = true;
        }
    }

    public static ClanInfo? FindClanById(int clanId)
    {
        EnsureLoaded();
        lock (Sync)
        {
            return Clans.TryGetValue(clanId, out ClanInfo? clan) ? clan : null;
        }
    }

    public static ClanInfo? FindClanByName(string name)
    {
        EnsureLoaded();
        lock (Sync)
        {
            return Clans.Values.FirstOrDefault(c => c.Name == name);
        }
    }

    public static List<ClanInfo> Search(string text)
    {
        EnsureLoaded();
        var result = new List<ClanInfo>();
        lock (Sync)
        {
            foreach (ClanInfo clan in Clans.Values)
            {
                if (!string.IsNullOrEmpty(clan.Name) && clan.Name.Contains(text, StringComparison.Ordinal))
                {
                    result.Add(clan);
                    if (result.Count >= MaxSearchResult)
                    {
                        break;
                    }
                }
            }
        }
        return result;
    }

    public static void AddClan(ClanInfo clan)
    {
        lock (Sync)
        {
            Clans[clan.Id] = clan;
        }
    }

    public static void EnsureClanForPlayer(Player player)
    {
        EnsureLoaded();
        if (player.ClanId == -1)
        {
            player.ClanRef = null;
            return;
        }
        ClanInfo? clan = player.ClanRef;
        if (clan is not null && clan.Id == player.ClanId && clan.GetMember(player.Id) is not null)
        {
            return;
        }
        clan = FindClanById(player.ClanId);
        if (clan is null || clan.GetMember(player.Id) is null)
        {
            player.ClanId = -1;
            player.ClanRef = null;
            SetClanIdInDb(player.Id, -1);
            return;
        }
        player.ClanRef = clan;
    }

    public static void SaveAll()
    {
        EnsureLoaded();
        List<ClanInfo> snapshot;
        lock (Sync)
        {
            snapshot = Clans.Values.ToList();
        }
        foreach (ClanInfo clan in snapshot)
        {
            PersistClan(clan);
            foreach (ClanMemberInfo member in clan.GetMembersSnapshot())
            {
                PersistMember(member);
            }
        }
    }

    public static void PersistClan(ClanInfo clan)
    {
        try
        {
            Repository.UpdateClan(clan);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.PersistClan", ex);
        }
    }

    public static void PersistMember(ClanMemberInfo member)
    {
        try
        {
            Repository.UpdateMember(member);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.PersistMember", ex);
        }
    }

    private static void SetClanIdInDb(int playerId, int clanId)
    {
        try
        {
            PlayerRepo.SetClan(playerId, clanId);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.SetClanIdInDb", ex);
        }
    }

    public static void BroadcastClanUpdate(ClanInfo clan, byte type, ClanMemberInfo? member, int deleteId)
    {
        foreach (ClanMemberInfo clanMember in clan.GetMembersSnapshot())
        {
            Player? online = SessionManager.FindChar(clanMember.PlayerId);
            if (online is null)
            {
                continue;
            }
            online.Service.SendClanUpdate(type, member, deleteId);
        }
    }

    public static void BroadcastClanMessage(ClanInfo clan, ClanMessageInfo message, bool store)
    {
        if (store)
        {
            clan.StoreMessage(message);
        }
        foreach (ClanMemberInfo clanMember in clan.GetMembersSnapshot())
        {
            Player? online = SessionManager.FindChar(clanMember.PlayerId);
            if (online is null)
            {
                continue;
            }
            online.Service.SendClanMessageTo(message);
        }
    }

    public static void BroadcastClanInfo(ClanInfo clan)
    {
        foreach (ClanMemberInfo clanMember in clan.GetMembersSnapshot())
        {
            Player? online = SessionManager.FindChar(clanMember.PlayerId);
            if (online is null)
            {
                continue;
            }
            online.Service.SendClanInfo(online);
        }
    }

    public static void BroadcastPlayerLoadAll(Player player)
    {
        Zone? zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        foreach (Player other in zone.Players.ToList())
        {
            if (ReferenceEquals(other, player))
            {
                continue;
            }
            other.Service.PlayerLoadAll(player);
        }
    }

    public static void BroadcastPlayerUpdateBag(Player player)
    {
        Zone? zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        foreach (Player other in zone.Players.ToList())
        {
            other.Service.SendUpdateBagOf(player);
        }
    }

    public static void ClanUpdateBag(ClanInfo clan)
    {
        foreach (ClanMemberInfo clanMember in clan.GetMembersSnapshot())
        {
            Player? online = SessionManager.FindChar(clanMember.PlayerId);
            if (online is null)
            {
                continue;
            }
            online.Bag = clan.ImgId;
            BroadcastPlayerUpdateBag(online);
        }
    }

    public static bool DeleteMember(ClanInfo clan, ClanMemberInfo member)
    {
        try
        {
            Repository.DeleteMemberById(member.Id);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.DeleteMember", ex);
            return false;
        }
        clan.RemoveMember(member.PlayerId);
        BroadcastClanUpdate(clan, 1, null, member.PlayerId);
        return true;
    }

    public static void HandleClanImage(Player player, FastDataInputStream reader)
    {
        try
        {
            byte id = reader.ReadByte();
            ClanImageInfo? image = ServerData.Current?.ClanImages.FirstOrDefault(x => x.Id == id);
            if (image is not null)
            {
                player.Service.SendClanImage(image);
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleClanImage", ex);
        }
    }

    public static void HandleSearchClan(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            string text = reader.ReadUTF() ?? string.Empty;
            player.Service.SendClanSearch(Search(text));
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleSearchClan", ex);
        }
    }

    public static void HandleViewClanMember(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            int clanId = reader.ReadInt();
            ClanInfo? clan = FindClanById(clanId);
            if (clan is not null)
            {
                player.Service.SendClanMemberList(clan);
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleViewClanMember", ex);
        }
    }

    public static void HandleCreateClan(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            byte action = reader.ReadByte();
            if (action == 2)
            {
                EnsureClanForPlayer(player);
                if (player.ClanRef is not null)
                {
                    return;
                }
                int imgId = reader.ReadUnsignedByte();
                string name = reader.ReadUTF() ?? string.Empty;
                if (name.Length == 0)
                {
                    player.Service.SendThongBao("Tên không được bỏ trống");
                    return;
                }
                if (name.Length > ClanNameMaxLength)
                {
                    player.Service.SendThongBao("Tên bang hội tối đa 30 ký tự");
                    return;
                }
                ClanImageInfo? image = ServerData.Current?.ClanImages.FirstOrDefault(x => x.Id == imgId);
                if (image is null || !image.IsSale)
                {
                    player.Service.SendThongBao("Có lỗi xảy ra");
                    return;
                }
                int gold = image.Gold;
                int gem = image.Gem;
                if (gold > 0 && gold > player.Gold)
                {
                    player.Service.SendThongBao("Bạn không đủ vàng để thực hiện.");
                    return;
                }
                if (gem > 0 && gem > player.SocialGetTotalGem())
                {
                    player.Service.SendThongBao("Bạn không đủ ngọc để thực hiện.");
                    return;
                }
                if (gold > 0)
                {
                    player.SocialAddGold(-gold);
                }
                if (gem > 0)
                {
                    player.SocialSubDiamond(gem);
                }
                var gameConfig = DragonBallServer.Current.Config.Game;
                var clan = new ClanInfo
                {
                    Name = name,
                    Abbreviation = gameConfig.Abbreviation,
                    LeaderId = player.Id,
                    LeaderName = player.Name,
                    Slogan = gameConfig.Slogan,
                    ImgId = (byte)image.Id,
                    ClanPoint = 0,
                    MaxMember = MaxClanMemberDefault,
                    PowerPoint = 0,
                    Level = 1,
                    ItemBox = "[]",
                    CreateTime = DateTime.Now
                };
                int clanId = 0;
                try
                {
                    clanId = Repository.InsertClan(clan);
                }
                catch (Exception ex)
                {
                    Log.Error("ClanService.HandleCreateClan.InsertClan", ex);
                }
                if (clanId <= 0)
                {
                    player.Service.SendThongBao("Có lỗi xảy ra");
                    return;
                }
                clan.Id = clanId;
                var member = new ClanMemberInfo
                {
                    PlayerId = player.Id,
                    Name = player.Name,
                    Role = 0,
                    Head = player.Head,
                    Body = player.Body,
                    Leg = player.Leg,
                    PowerPoint = player.Info.Power,
                    JoinTime = DateTime.Now
                };
                try
                {
                    member.Id = Repository.InsertMember(clan.Id, member);
                }
                catch (Exception ex)
                {
                    Log.Error("ClanService.HandleCreateClan.InsertMember", ex);
                }
                AddClan(clan);
                clan.AddMember(member);
                player.ClanId = clan.Id;
                player.ClanRef = clan;
                SetClanIdInDb(player.Id, clan.Id);
                ClanUpdateBag(clan);
                player.Service.SendClanInfo(player);
            }
            if (action == 4)
            {
                UpdateClanSloganOrImage(player, reader);
            }
            player.Service.SendCreateClanInfo(action, player);
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleCreateClan", ex);
        }
    }

    private static void UpdateClanSloganOrImage(Player player, FastDataInputStream reader)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return;
        }
        int imgId = reader.ReadUnsignedByte();
        string text = reader.ReadUTF() ?? string.Empty;
        ClanMemberInfo? member = clan.GetMember(player.Id);
        if (member is null)
        {
            return;
        }
        byte role = member.Role;
        if (text.Length > 0)
        {
            if (role == 0 || role == 1)
            {
                clan.Slogan = text;
                PersistClan(clan);
            }
            return;
        }
        if (role != 0)
        {
            return;
        }
        if (imgId == clan.ImgId)
        {
            return;
        }
        ClanImageInfo? image = ServerData.Current?.ClanImages.FirstOrDefault(x => x.Id == imgId);
        if (image is null || !image.IsSale)
        {
            return;
        }
        int gold = image.Gold;
        int gem = image.Gem;
        if (gold > 0 && gold > player.Gold)
        {
            player.Service.SendThongBao("Bạn không đủ vàng để thực hiện.");
            return;
        }
        if (gem > 0 && gem > player.SocialGetTotalGem())
        {
            player.Service.SendThongBao("Bạn không đủ ngọc để thực hiện.");
            return;
        }
        if (gold > 0)
        {
            player.SocialAddGold(-gold);
        }
        if (gem > 0)
        {
            player.SocialSubDiamond(gem);
        }
        clan.ImgId = (byte)imgId;
        PersistClan(clan);
        ClanUpdateBag(clan);
    }

    public static void HandleJoinClan(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            ClanMemberInfo? self = clan.GetMember(player.Id);
            if (self is null || self.Role != 0)
            {
                return;
            }
            int id = reader.ReadInt();
            byte action = reader.ReadByte();
            ClanMessageInfo? message = clan.GetMessage(id);
            if (message is null)
            {
                return;
            }
            if (action == 0)
            {
                if (clan.GetNumberMember() >= clan.MaxMember)
                {
                    player.Service.SendThongBao("Thành viên đã đạt tối đa");
                    return;
                }
                if (message.Type != 2)
                {
                    return;
                }
                string name = message.PlayerName;
                int playerId = message.PlayerId;
                Player? target = SessionManager.FindChar(playerId);
                if (target is null)
                {
                    player.Service.SendThongBao("Người chơi này đang offline");
                    return;
                }
                EnsureClanForPlayer(target);
                if (target.ClanRef is not null)
                {
                    player.Service.SendThongBao("Người chơi này đã ở bang hội khác");
                    return;
                }
                var member = new ClanMemberInfo
                {
                    PlayerId = target.Id,
                    Name = target.Name,
                    Role = 2,
                    Head = target.Head,
                    Body = target.Body,
                    Leg = target.Leg,
                    PowerPoint = target.Info.Power,
                    JoinTime = DateTime.Now
                };
                try
                {
                    member.Id = Repository.InsertMember(clan.Id, member);
                }
                catch (Exception ex)
                {
                    Log.Error("ClanService.HandleJoinClan.InsertMember", ex);
                }
                target.ClanId = clan.Id;
                target.ClanRef = clan;
                SetClanIdInDb(target.Id, clan.Id);
                clan.AddMember(member);
                BroadcastClanUpdate(clan, 0, member, -1);
                message.Role = self.Role;
                message.Type = 0;
                message.Chat = "Chấp nhận " + name + " vào bang";
                message.Color = 1;
                message.PlayerId = player.Id;
                message.PlayerName = player.Name;
                message.IsNewMessage = false;
                BroadcastClanMessage(clan, message, true);
                player.Service.SendClanInfo(player);
                target.Service.SendClanInfo(target);
                BroadcastPlayerLoadAll(target);
                target.Bag = clan.ImgId;
                BroadcastPlayerUpdateBag(target);
                target.Service.SendThongBao("Bạn đã tham gia bang hội " + clan.Name);
            }
            if (action == 1)
            {
                message.Role = self.Role;
                message.Type = 0;
                message.Chat = "Từ chối " + message.PlayerName + " vào bang";
                message.Color = 1;
                message.PlayerId = player.Id;
                message.PlayerName = player.Name;
                message.IsNewMessage = false;
                BroadcastClanMessage(clan, message, true);
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleJoinClan", ex);
        }
    }

    public static void HandleClanMessage(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            byte type = reader.ReadByte();
            if (type == 0)
            {
                ClanInfo? clan = player.ClanRef;
                if (clan is null)
                {
                    return;
                }
                ClanMemberInfo? mem = clan.GetMember(player.Id);
                if (mem is null)
                {
                    return;
                }
                string text = reader.ReadUTF() ?? string.Empty;
                var message = new ClanMessageInfo
                {
                    Type = 0,
                    PlayerId = player.Id,
                    PlayerName = player.Name,
                    Role = mem.Role,
                    Color = 0,
                    Chat = text,
                    IsNewMessage = true
                };
                BroadcastClanMessage(clan, message, true);
            }
            if (type == 1)
            {
                ClanInfo? clan = player.ClanRef;
                if (clan is null)
                {
                    return;
                }
                ClanMemberInfo? mem = clan.GetMember(player.Id);
                if (mem is null)
                {
                    return;
                }
                long now = JavaTime.CurrentTimeMillis();
                int seconds = (int)((now - player.LastRequestPean) / 1000);
                if (seconds >= RequestPeanCooldownSeconds)
                {
                    player.LastRequestPean = now;
                    ClanMessageInfo? message = clan.GetMessage(player.Id, 1);
                    if (message is not null)
                    {
                        message.IsNewMessage = true;
                        if (message.Receive >= message.MaxCap)
                        {
                            message.Receive = 0;
                        }
                        message.Role = mem.Role;
                        message.Time = (int)(JavaTime.CurrentTimeMillis() / 1000);
                        BroadcastClanMessage(clan, message, true);
                    }
                    else
                    {
                        message = new ClanMessageInfo
                        {
                            Type = 1,
                            Receive = 0,
                            MaxCap = 5,
                            PlayerId = player.Id,
                            PlayerName = player.Name,
                            Role = mem.Role,
                            IsNewMessage = true
                        };
                        BroadcastClanMessage(clan, message, true);
                    }
                }
                else
                {
                    player.Service.SendThongBao("Vui lòng xin đậu sau " + Utils.Utils.TimeAgo(RequestPeanCooldownSeconds - seconds));
                }
            }
            if (type == 2)
            {
                if (player.ClanRef is not null)
                {
                    return;
                }
                if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
                {
                    return;
                }
                int clanId = reader.ReadInt();
                ClanInfo? clan = FindClanById(clanId);
                if (clan is null)
                {
                    return;
                }
                if (clan.GetNumberMember() >= clan.MaxMember)
                {
                    player.Service.SendThongBao("Thành viên đã đạt tối đa");
                    return;
                }
                var message = new ClanMessageInfo
                {
                    Type = 2,
                    PlayerId = player.Id,
                    PlayerName = player.Name,
                    Role = 2,
                    Power = player.Info.Power,
                    IsNewMessage = true
                };
                message.SetFashion(player.Head, player.Body, player.Leg);
                BroadcastClanMessage(clan, message, true);
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleClanMessage", ex);
        }
    }

    public static void HandleClanInvite(Player player, FastDataInputStream reader)
    {
        try
        {
            byte action = reader.ReadByte();
            if (action == 0)
            {
                InviteAction(player, reader);
            }
            else if (action == 1)
            {
                JoinFromInvite(player, reader);
            }
            else if (action == 3)
            {
                int playerId = reader.ReadInt();
                if (playerId < 0)
                {
                    return;
                }
                Player? target = player.Zone?.FindCharById(playerId);
                if (target is not null)
                {
                    BaiSuService.Action(player, target);
                }
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleClanInvite", ex);
        }
    }

    private static void InviteAction(Player player, FastDataInputStream reader)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return;
        }
        int playerId = reader.ReadInt();
        if (playerId < 0)
        {
            return;
        }
        Zone? zone = player.Zone;
        Player? target = zone?.Players.ToList().FirstOrDefault(p => p.Id == playerId);
        if (target is null)
        {
            return;
        }
        if (target.TaskMain is null || target.TaskMain.Id < MinTaskId)
        {
            player.Service.SendThongBao("Người chơi chưa thể vào bang lúc này");
            return;
        }
        if (clan.GetNumberMember() >= clan.MaxMember)
        {
            player.Service.SendThongBao("Thành viên đã đạt tối đa");
            return;
        }
        EnsureClanForPlayer(target);
        if (target.ClanRef is not null)
        {
            player.Service.SendThongBao("Người chơi đã tham gia bang hội khác");
            return;
        }
        ClanMemberInfo? self = clan.GetMember(player.Id);
        if (self is null || self.Role == 2)
        {
            return;
        }
        if (target.SocialHasInvite("clan", clan.Id))
        {
            player.Service.SendThongBao("Không thể mời vào bang hội liên tục");
            return;
        }
        target.SocialAddInvite("clan", clan.Id, 15);
        target.Service.SendClanInvite(
            $"{player.Name} mời bạn gia nhập bang {clan.Name}, bạn có muốn gia nhập không?",
            clan.Id, player.Id);
    }

    private static void JoinFromInvite(Player player, FastDataInputStream reader)
    {
        EnsureClanForPlayer(player);
        if (player.ClanRef is not null)
        {
            player.Service.SendThongBao("Bạn đã tham gia bang hội khác");
            return;
        }
        int clanId = reader.ReadInt();
        ClanInfo? clan = FindClanById(clanId);
        if (clan is null)
        {
            return;
        }
        if (clan.GetNumberMember() >= clan.MaxMember)
        {
            player.Service.SendThongBao("Thành viên đã đạt tối đa");
            return;
        }
        var member = new ClanMemberInfo
        {
            PlayerId = player.Id,
            Name = player.Name,
            Role = 2,
            Head = player.Head,
            Body = player.Body,
            Leg = player.Leg,
            PowerPoint = player.Info.Power,
            JoinTime = DateTime.Now
        };
        try
        {
            member.Id = Repository.InsertMember(clan.Id, member);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.JoinFromInvite.InsertMember", ex);
        }
        clan.AddMember(member);
        BroadcastClanUpdate(clan, 0, member, -1);
        player.ClanId = clanId;
        player.ClanRef = clan;
        SetClanIdInDb(player.Id, clanId);
        player.Service.SendClanInfo(player);
        player.Bag = clan.ImgId;
        BroadcastPlayerUpdateBag(player);
        player.Service.SendThongBao($"Bạn đã gia nhập bang {clan.Name} thành công");
        BroadcastPlayerLoadAll(player);
    }

    public static void HandleClanDonate(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            int id = reader.ReadInt();
            ClanMessageInfo? message = clan.GetMessage(id);
            if (message is null)
            {
                return;
            }
            if (message.Receive >= message.MaxCap)
            {
                return;
            }
            int index = player.SocialGetIndexItemBoxByType(6);
            if (index == -1)
            {
                player.Service.SendThongBao("Bạn đã hết đậu thần, hãy thu hoạch thêm");
                return;
            }
            Item? boxItem = player.ItemBox[index];
            if (boxItem is null)
            {
                return;
            }
            var item = new Item(boxItem.Id);
            item.SetDefaultOptions();
            item.Quantity = 1;
            ClanMemberInfo? member = clan.GetMember(player.Id);
            if (member is not null)
            {
                member.Donate++;
                PersistMember(member);
            }
            Achievement? achievement = player.Achievements.FirstOrDefault(a => a.Id == 9 || a.Index == 9);
            if (achievement is not null)
            {
                achievement.Count++;
            }
            Player? target = SessionManager.FindChar(message.PlayerId);
            if (target is null)
            {
                ClanMemberInfo? targetMember = clan.GetMember(message.PlayerId);
                if (targetMember is not null)
                {
                    targetMember.AddPendingItem(player.Name, item);
                }
            }
            else
            {
                target.SocialAddItem(item);
                target.Service.SendThongBao($"Bạn nhận được {item.Template.Name} từ {player.Name}");
            }
            player.SocialRemoveItemBox(index, 1);
            message.Receive++;
            message.IsNewMessage = false;
            BroadcastClanMessage(clan, message, true);
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleClanDonate", ex);
        }
    }

    public static void HandleClanRemote(Player player, FastDataInputStream reader)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            int id = reader.ReadInt();
            byte rawType = reader.ReadByte();
            ClanMemberInfo? remoter = clan.GetMember(player.Id);
            ClanMemberInfo? clanMember = clan.GetMember(id);
            if (remoter is null || clanMember is null)
            {
                return;
            }
            int type = rawType == 255 ? -1 : rawType;
            if (type == -1)
            {
                if (clanMember.Role > remoter.Role && DeleteMember(clan, clanMember))
                {
                    var message = new ClanMessageInfo
                    {
                        Type = 0,
                        Color = 1,
                        PlayerId = remoter.PlayerId,
                        PlayerName = remoter.Name,
                        Role = remoter.Role,
                        IsNewMessage = true,
                        Chat = "Đã đuổi " + clanMember.Name + " ra khỏi bang"
                    };
                    BroadcastClanMessage(clan, message, true);
                    Player? target = SessionManager.FindChar(id);
                    if (target is not null)
                    {
                        target.ClanRef = null;
                        target.ClanId = -1;
                        target.Bag = -1;
                        BroadcastPlayerUpdateBag(target);
                        target.Service.SendClanInfo(target);
                        BroadcastPlayerLoadAll(target);
                        SetClanIdInDb(target.Id, -1);
                    }
                    else
                    {
                        SetClanIdInDb(id, -1);
                    }
                }
            }
            if (type == 0)
            {
                if (remoter.Role == 0)
                {
                    player.Service.SendOpenUIConfirm(NpcMeo,
                        $"Bạn có đồng ý nhường chức bang chủ cho {clanMember.Name}?",
                        player.SocialGetPetAvatar(), "Đồng ý", "Từ chối");
                }
            }
            if (type == 1)
            {
                if (clanMember.Role == 2 && remoter.Role <= 1)
                {
                    clanMember.Role = 1;
                    PersistMember(clanMember);
                    BroadcastClanUpdate(clan, 2, clanMember, -1);
                    var message = new ClanMessageInfo
                    {
                        Type = 0,
                        Color = 1,
                        PlayerId = remoter.PlayerId,
                        PlayerName = remoter.Name,
                        Role = remoter.Role,
                        IsNewMessage = true,
                        Chat = "Đã phong phó bang cho " + clanMember.Name
                    };
                    BroadcastClanMessage(clan, message, true);
                }
            }
            if (type == 2)
            {
                if (remoter.Role == 0)
                {
                    clanMember.Role = 2;
                    PersistMember(clanMember);
                    BroadcastClanUpdate(clan, 2, clanMember, -1);
                    var message = new ClanMessageInfo
                    {
                        Type = 0,
                        Color = 1,
                        PlayerId = remoter.PlayerId,
                        PlayerName = remoter.Name,
                        Role = remoter.Role,
                        IsNewMessage = true,
                        Chat = "Đã giáng chức " + clanMember.Name
                    };
                    BroadcastClanMessage(clan, message, true);
                }
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleClanRemote", ex);
        }
    }

    public static void RequestLeaveClan(Player player)
    {
        try
        {
            if (player.TaskMain is null || player.TaskMain.Id < MinTaskId)
            {
                return;
            }
            EnsureClanForPlayer(player);
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            ClanMemberInfo? member = clan.GetMember(player.Id);
            if (member is null || member.Role == 0)
            {
                return;
            }
            player.Service.SendOpenUIConfirm(NpcMeo,
                "Bạn có chắc chắn muốn rời bang hội không?",
                player.SocialGetPetAvatar(), "OK", "Từ chối");
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.RequestLeaveClan", ex);
        }
    }

    public static void ConfirmLeaveClan(Player player)
    {
        try
        {
            EnsureClanForPlayer(player);
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            ClanMemberInfo? member = clan.GetMember(player.Id);
            if (member is null || member.Role == 0)
            {
                return;
            }
            if (!DeleteMember(clan, member))
            {
                return;
            }
            var message = new ClanMessageInfo
            {
                Type = 0,
                PlayerId = player.Id,
                PlayerName = player.Name,
                Role = member.Role,
                IsNewMessage = true,
                Chat = "Đã rời bang",
                Color = 1
            };
            BroadcastClanMessage(clan, message, true);
            BroadcastPlayerLoadAll(player);
            player.ClanRef = null;
            player.ClanId = -1;
            player.Bag = -1;
            SetClanIdInDb(player.Id, -1);
            BroadcastPlayerUpdateBag(player);
            player.Service.SendClanInfo(player);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.ConfirmLeaveClan", ex);
        }
    }

    public static void DisbandClan(Player player)
    {
        try
        {
            EnsureClanForPlayer(player);
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            if (clan.GetNumberMember() > 1 && clan.GetMember(clan.LeaderId) is not null)
            {
                return;
            }
            List<ClanMemberInfo> members = clan.GetMembersSnapshot();
            foreach (ClanMemberInfo clanMember in members)
            {
                Player? online = SessionManager.FindChar(clanMember.PlayerId);
                if (online is not null)
                {
                    online.ClanRef = null;
                    online.ClanId = -1;
                    SetClanIdInDb(online.Id, -1);
                    if (online.Bag == clan.ImgId)
                    {
                        online.Bag = -1;
                    }
                    BroadcastPlayerLoadAll(online);
                    BroadcastPlayerUpdateBag(online);
                    online.Service.SendClanInfo(online);
                    online.Service.SendThongBao("Bang hội đã bị giải tán");
                    online.SaveData();
                }
                else
                {
                    SetClanIdInDb(clanMember.PlayerId, -1);
                }
            }
            try
            {
                Repository.DeleteClan(clan.Id);
            }
            catch (Exception ex)
            {
                Log.Error("ClanService.DisbandClan.DeleteClan", ex);
            }
            lock (Sync)
            {
                Clans.Remove(clan.Id);
            }
            player.ClanRef = null;
            player.ClanId = -1;
            player.Bag = -1;
            BroadcastPlayerUpdateBag(player);
            player.Service.SendClanInfo(player);
            player.SaveData();
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.DisbandClan", ex);
        }
    }

    public static void ConfirmTransferLeader(Player player, int memberId)
    {
        try
        {
            EnsureClanForPlayer(player);
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            ClanMemberInfo? remoter = clan.GetMember(player.Id);
            ClanMemberInfo? clanMember = clan.GetMember(memberId);
            if (remoter is null || clanMember is null)
            {
                player.Service.SendThongBao("Có lỗi xảy ra");
                return;
            }
            if (remoter.Role != 0)
            {
                return;
            }
            clanMember.Role = 0;
            clan.LeaderId = clanMember.PlayerId;
            clan.LeaderName = clanMember.Name;
            PersistMember(clanMember);
            BroadcastClanUpdate(clan, 2, clanMember, -1);
            remoter.Role = 2;
            PersistMember(remoter);
            BroadcastClanUpdate(clan, 2, remoter, -1);
            PersistClan(clan);
            var message = new ClanMessageInfo
            {
                Type = 0,
                Color = 1,
                PlayerId = remoter.PlayerId,
                PlayerName = remoter.Name,
                Role = remoter.Role,
                IsNewMessage = true,
                Chat = "Đã chuyển chủ bang cho " + clanMember.Name
            };
            BroadcastClanMessage(clan, message, true);
            BroadcastClanInfo(clan);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.ConfirmTransferLeader", ex);
        }
    }

    public static void HandleClanInfo(Player player)
    {
        try
        {
            EnsureClanForPlayer(player);
            player.Service.SendClanInfo(player);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.HandleClanInfo", ex);
        }
    }

    public static void ReceivePendingItems(Player player)
    {
        try
        {
            EnsureClanForPlayer(player);
            ClanInfo? clan = player.ClanRef;
            if (clan is null)
            {
                return;
            }
            ClanMemberInfo? member = clan.GetMember(player.Id);
            if (member is null)
            {
                return;
            }
            List<ClanPendingItem> pending = member.TakePendingItems();
            if (pending.Count == 0)
            {
                return;
            }
            foreach (ClanPendingItem item in pending)
            {
                member.ReceiveDonate++;
                player.SocialAddItem(item.Item);
                player.Service.SendThongBao($"Bạn nhận được {item.Item.Template.Name} từ {item.Giver}");
            }
            PersistMember(member);
        }
        catch (Exception ex)
        {
            Log.Error("ClanService.ReceivePendingItems", ex);
        }
    }

    public static bool CanRenameClan(Player player)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return false;
        }
        long elapsed = JavaTime.CurrentTimeMillis() - clan.LastTimeRename;
        if (elapsed < RenameCooldownMs)
        {
            int seconds = (int)Math.Max(0, (RenameCooldownMs - elapsed) / 1000);
            player.Service.SendThongBao($"Vui lòng đợi {Utils.Utils.TimeAgo(seconds)} nữa");
            return false;
        }
        return true;
    }

    public static void RenameClan(Player player, string? rawName)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null)
        {
            return;
        }
        ClanMemberInfo? member = clan.GetMember(player.Id);
        if (member is null || member.Role != 0)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        long elapsed = now - clan.LastTimeRename;
        if (elapsed < RenameCooldownMs)
        {
            int seconds = (int)Math.Max(0, (RenameCooldownMs - elapsed) / 1000);
            player.Service.SendThongBao($"Vui lòng đợi {Utils.Utils.TimeAgo(seconds)} nữa");
            return;
        }
        string name = rawName ?? string.Empty;
        bool validChars = name.Length is >= 2 and <= 4
            && name.All(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'));
        if (!validChars)
        {
            player.Service.DialogMessage("Chỉ chấp nhận các ký tự a-z, 0-9 và chiều dài từ 2 đến 4 ký tự");
            return;
        }
        string upper = name.ToUpperInvariant();
        clan.Abbreviation = upper;
        clan.LastTimeRename = now;
        PersistClan(clan);
        player.Service.SendThongBao($"[{upper}] OK");
    }

    public static void RandomRenameClan(Player player)
    {
        if (player.ClanRef is null)
        {
            return;
        }
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        int length = Utils.Utils.NextInt(2, 4);
        char[] buffer = new char[length];
        for (int i = 0; i < length; i++)
        {
            buffer[i] = chars[Utils.Utils.NextInt(chars.Length)];
        }
        RenameClan(player, new string(buffer));
    }

    public static bool CanUpgradeClan(Player player)
    {
        ClanInfo? clan = player.ClanRef;
        return clan is not null && clan.Level < LevelMax;
    }

    public static void UpgradeClan(Player player)
    {
        ClanInfo? clan = player.ClanRef;
        if (clan is null || clan.Level >= LevelMax)
        {
            return;
        }
        ClanMemberInfo? member = clan.GetMember(player.Id);
        if (member is null || member.Role != 0)
        {
            return;
        }
        int pointNeedUpgrade = clan.Level * 10000;
        if (clan.ClanPoint < pointNeedUpgrade)
        {
            player.Service.SendThongBao(
                $"Không đủ capsule bang. cần {Utils.Utils.FormatNumber(pointNeedUpgrade - clan.ClanPoint)} capsule bang nữa.");
            return;
        }
        clan.ClanPoint -= pointNeedUpgrade;
        clan.Level++;
        if (clan.MaxMember < 20)
        {
            clan.MaxMember++;
        }
        PersistClan(clan);
        BroadcastClanInfo(clan);
        player.Service.SendThongBao($"Đã nâng cấp bang hội lên cấp {clan.Level}");
    }
}
