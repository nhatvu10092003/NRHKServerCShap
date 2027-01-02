// ============================================================================
// Tệp: FriendService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý bạn bè và kẻ thù: gửi lời mời kết bạn, xem/xóa bạn bè,
//            xem danh sách kẻ thù, xóa kẻ thù và luồng trả thù.
// ============================================================================

using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Social;

public static class FriendService
{
    private const int MaxFriendFree = 5;
    private const int AddFriendGemCost = 5;
    private const byte NpcMeo = 5;
    private const long RevengeCooldownMs = 300_000L;

    public static void HandleFriend(Player player, FastDataInputStream reader)
    {
        try
        {
            byte action = reader.ReadByte();
            int playerId = reader.Available >= 4 ? reader.ReadInt() : 0;
            if (playerId < 0)
            {
                return;
            }
            switch (action)
            {
                case 1:
                    RequestFriend(player, playerId);
                    break;
                case 0:
                    ViewFriends(player);
                    break;
                case 2:
                    RemoveFriend(player, playerId);
                    break;
            }
        }
        catch (EndOfStreamException)
        {
            // Gói tin thiếu dữ liệu
        }
        catch (Exception ex)
        {
            Log.Error("FriendService.HandleFriend", ex);
        }
    }

    public static void HandleFriendInvite(Player player, FastDataInputStream reader)
    {
        try
        {
            int playerId = reader.Available >= 4 ? reader.ReadInt() : 0;
            if (playerId > 0)
            {
                RequestFriend(player, playerId);
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("FriendService.HandleFriendInvite", ex);
        }
    }

    public static void HandleFriendAdd(Player player, FastDataInputStream reader)
    {
        try
        {
            int playerId = reader.Available >= 4 ? reader.ReadInt() : 0;
            if (playerId > 0)
            {
                ConfirmAddFriend(player, playerId);
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("FriendService.HandleFriendAdd", ex);
        }
    }

    public static void RequestFriend(Player player, int playerId)
    {
        Player? target = SessionManager.FindChar(playerId);
        if (target is null || ReferenceEquals(target, player))
        {
            return;
        }
        if (player.Friends.Any(f => f.Name == target.Name))
        {
            player.Service.ServerMessage2("Đã có trong danh sách bạn bè.");
            return;
        }
        string text = player.Friends.Count >= MaxFriendFree
            ? $"Bạn có muốn kết bạn với {target.Name} với phí {AddFriendGemCost} ngọc ?"
            : $"Bạn có muốn kết bạn với {target.Name} ?";
        player.Service.SendOpenUIConfirm(NpcMeo, text, player.SocialGetPetAvatar(), "Đồng ý", "Từ chối");
    }

    public static void ConfirmAddFriend(Player player, int friendId)
    {
        Player? target = SessionManager.FindChar(friendId);
        if (target is null || ReferenceEquals(target, player))
        {
            player.Service.SendThongBao("Người này đã offline.");
            return;
        }
        if (player.Friends.Any(f => f.Name == target.Name))
        {
            player.Service.ServerMessage2("Đã có trong danh sách bạn bè.");
            return;
        }
        if (player.Friends.Count >= MaxFriendFree)
        {
            if (player.SocialGetTotalGem() >= AddFriendGemCost)
            {
                player.SocialSubDiamond(AddFriendGemCost);
            }
            else
            {
                player.Service.SendThongBao("Không đủ ngọc để thực hiện.");
                return;
            }
        }
        AddFriend(player, target);
    }

    public static void AddFriend(Player player, Player target)
    {
        if (player.Friends.Any(f => f.Name == target.Name))
        {
            return;
        }
        player.Friends.Add(new Friend
        {
            Id = target.Id,
            Name = target.Name,
            Head = target.Head,
            Body = target.Body,
            Bag = target.Bag,
            Leg = target.Leg,
            Power = target.Info.Power
        });
        player.Service.ServerMessage2("Kết bạn thành công.");
        ChatService.ChatPrivateTo(player, target, $"{player.Name} vừa mời kết bạn với {target.Name}");
        player.SaveData();
    }

    public static void ViewFriends(Player player)
    {
        List<Friend> snapshot = player.Friends.ToList();
        player.Service.SendFriendList(snapshot);
    }

    public static void RemoveFriend(Player player, int friendId)
    {
        if (friendId <= 0)
        {
            return;
        }
        Friend? friend = player.Friends.FirstOrDefault(f => f.Id == friendId);
        if (friend is null)
        {
            return;
        }
        player.Friends.Remove(friend);
        player.Service.SendFriendRemove(friendId);
        player.Service.SendThongBao($"Đã xóa thành công {friend.Name} ra khỏi danh sách bạn bè.");
        BaiSuService.UnlinkIfPartner(player, friendId);
        player.SaveData();
    }

    public static void HandleEnemy(Player player, FastDataInputStream reader)
    {
        try
        {
            byte action = reader.ReadByte();
            if (action == 1 || action == 2)
            {
                int playerID = reader.ReadInt();
                List<Friend> enemies = player.SocialGetEnemies();
                Friend? enemy = enemies.FirstOrDefault(f => f.Id == playerID);
                if (enemy is not null)
                {
                    if (action == 2)
                    {
                        enemies.Remove(enemy);
                        player.SocialSaveEnemies(enemies);
                    }
                    else if (action == 1)
                    {
                        Player? target = SessionManager.FindChar(playerID);
                        if (target is not null && !ReferenceEquals(target, player))
                        {
                            if (target.Zone is not null)
                            {
                                TMap? map = target.Zone.Map;
                                if (map is null || map.IsUnableToTeleport() || player.SocialIsDead() || target.SocialIsDead())
                                {
                                    player.Service.SendThongBao("Chưa thể đến lúc này, vui lòng thử lại sau ít phút");
                                }
                                else
                                {
                                    long now = JavaTime.CurrentTimeMillis();
                                    if (now - player.LastTimeRevenge < RevengeCooldownMs)
                                    {
                                        Revenge(player, target);
                                    }
                                    else
                                    {
                                        player.Service.SendOpenUIConfirm(NpcMeo,
                                            "Bạn muốn đến ngay chỗ hắn, phí là 1 ngọc và được tìm thoải mái trong 5 phút nhé",
                                            player.SocialGetPetAvatar(), "OK", "Từ chối");
                                    }
                                }
                            }
                        }
                        else
                        {
                            player.Service.SendThongBao("Đang offline");
                        }
                    }
                }
            }
            if (action == 0 || action == 2)
            {
                player.Service.SendEnemyList(player.SocialGetEnemies());
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("FriendService.HandleEnemy", ex);
        }
    }

    public static void Revenge(Player player, Player target)
    {
        player.Service.SendThongBao("Chức năng tạm đóng");
    }

    public static void AddEnemy(Player player, Player enemy)
    {
        if (ReferenceEquals(player, enemy))
        {
            return;
        }
        List<Friend> enemies = player.SocialGetEnemies();
        if (enemies.Any(f => f.Name == enemy.Name))
        {
            return;
        }
        enemies.Add(new Friend
        {
            Id = enemy.Id,
            Name = enemy.Name,
            Head = enemy.Head,
            Body = enemy.Body,
            Bag = enemy.Bag,
            Leg = enemy.Leg,
            Power = enemy.Info.Power
        });
        player.SocialSaveEnemies(enemies);
    }

    public static void RemoveEnemy(Player player, Player enemy)
    {
        List<Friend> enemies = player.SocialGetEnemies();
        Friend? found = enemies.FirstOrDefault(f => f.Id == enemy.Id);
        if (found is null)
        {
            return;
        }
        enemies.Remove(found);
        player.SocialSaveEnemies(enemies);
    }
}
