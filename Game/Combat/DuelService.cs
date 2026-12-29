// ============================================================================
// Tệp: DuelService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý thách đấu và cược vàng giữa người chơi: gửi lời mời, chọn mức
//            cược, nhận thách đấu, trừ tiền cược và phân định thắng thua khi kiệt
//            sức hoặc rời khu vực.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Combat;

public static class DuelService
{
    private const long InviteWaitMs = 25000;

    public static void HandlePlayerVsPlayer(Player player, Message message)
    {
        try
        {
            if (player.IsDeadFlag)
            {
                return;
            }
            var zone = player.Zone;
            if (zone?.Map is null)
            {
                return;
            }
            if (zone.Map.IsBaseBabidi())
            {
                player.Service.ServerMessage2("Không thể thực hiện");
                return;
            }
            var reader = message.Reader;
            if (reader.Available < 6)
            {
                return;
            }
            byte action = reader.ReadByte();
            byte type = reader.ReadByte();
            int playerId = reader.ReadInt();
            if (type != 3 && type != 4)
            {
                return;
            }
            Player? target = zone.FindCharById(playerId);
            if (target is null)
            {
                player.Service.ServerMessage2("Người này không còn trong khu vực.");
                return;
            }
            lock (zone.SyncRoot)
            {
                if (player.TestCharId != -1)
                {
                    player.Service.ServerMessage2("Bạn đang thách đấu người khác");
                    return;
                }
                if (target.IsDeadFlag)
                {
                    player.Service.ServerMessage2("Nhân vật này đã kiệt sức");
                    return;
                }
                if (target.TestCharId != -1)
                {
                    player.Service.ServerMessage2("Người này đang thách đấu người khác");
                    return;
                }
                if (action == 0)
                {
                    OpenBetSelection(player, target);
                }
                else if (action == 1)
                {
                    AcceptDuel(player, target);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("DuelService.HandlePlayerVsPlayer", ex);
        }
    }

    /// <summary>
    /// Xử lý lời thách đấu từ bảng xếp hạng DHVT (THACHDAU gửi lên kèm mã nhân vật).
    /// </summary>
    public static void ChallengeFromTop(Player challenger, int targetId)
    {
        if (challenger is null || targetId < 0)
        {
            return;
        }
        try
        {
            if (challenger.IsDeadFlag)
            {
                return;
            }
            var zone = challenger.Zone;
            if (zone?.Map is null || zone.Map.IsBaseBabidi())
            {
                challenger.Service.ServerMessage2("Không thể thực hiện");
                return;
            }
            if (targetId == challenger.Id)
            {
                return;
            }
            Player? target = zone.FindCharById(targetId);
            if (target is null)
            {
                challenger.Service.ServerMessage2("Người này không còn trong khu vực.");
                return;
            }
            lock (zone.SyncRoot)
            {
                if (challenger.TestCharId != -1)
                {
                    challenger.Service.ServerMessage2("Bạn đang thách đấu người khác");
                    return;
                }
                if (target.IsDeadFlag)
                {
                    challenger.Service.ServerMessage2("Nhân vật này đã kiệt sức");
                    return;
                }
                if (target.TestCharId != -1)
                {
                    challenger.Service.ServerMessage2("Người này đang thách đấu người khác");
                    return;
                }
                challenger.BetAmount = 0;
                target.AddDuelInvite(challenger.Id, InviteWaitMs);
                string info = string.Format(
                    "{0} (Sức mạnh: {1}) Muốn thách đấu với bạn?",
                    challenger.Name,
                    Utils.Utils.FormatNumber(challenger.Info.Power));
                target.Service.SendPlayerVsPlayer(3, challenger.Id, 0, info);
            }
        }
        catch (Exception ex)
        {
            Log.Error("DuelService.ChallengeFromTop", ex);
        }
    }

    public static void HandleBetSelection(Player challenger, int menuKey, int targetId)
    {
        try
        {
            var zone = challenger.Zone;
            Player? target = zone?.FindCharById(targetId);
            if (zone is null || target is null)
            {
                challenger.Service.SendThongBao("Người này không còn trong khu vực");
                return;
            }
            lock (zone.SyncRoot)
            {
                if (challenger.TestCharId != -1)
                {
                    challenger.Service.ServerMessage2("Bạn đang thách đấu người khác");
                    return;
                }
                if (target.IsDeadFlag)
                {
                    challenger.Service.ServerMessage2("Nhân vật này đã kiệt sức");
                    return;
                }
                if (target.TestCharId != -1)
                {
                    challenger.Service.ServerMessage2("Người này đang thách đấu người khác");
                    return;
                }
                int gold = menuKey switch
                {
                    301 => 10000,
                    302 => 100000,
                    _ => 1000
                };
                challenger.BetAmount = gold;
                target.AddDuelInvite(challenger.Id, InviteWaitMs);
                string info = string.Format(
                    "{0} (Sức mạnh: {1}) Muốn thách đấu với bạn cược {2} vàng?",
                    challenger.Name,
                    Utils.Utils.FormatNumber(challenger.Info.Power),
                    Utils.Utils.CurrencyFormat(gold));
                target.Service.SendPlayerVsPlayer(3, challenger.Id, gold, info);
            }
        }
        catch (Exception ex)
        {
            Log.Error("DuelService.HandleBetSelection", ex);
        }
    }

    public static void ResolveOnDeath(Player victim)
    {
        if (victim.TypePk != 3 || victim.PkCommand != CommandPk.THACH_DAU)
        {
            return;
        }
        var zone = victim.Zone;
        if (zone is null)
        {
            return;
        }
        Player? opponent = zone.FindCharById(victim.TestCharId);
        if (opponent is null || opponent.IsBot)
        {
            return;
        }
        lock (zone.SyncRoot)
        {
            victim.ClearPk();
            opponent.ClearPk();
            victim.ResultPk(1);
            opponent.ResultPk(0);
        }
    }

    public static void ResolveOnLeave(Player player)
    {
        if (player.TypePk != 3 || player.PkCommand != CommandPk.THACH_DAU)
        {
            return;
        }
        var zone = player.Zone;
        if (zone is null)
        {
            return;
        }
        Player? opponent = zone.FindCharById(player.TestCharId);
        if (opponent is not null && opponent.IsBot)
        {
            return;
        }
        lock (zone.SyncRoot)
        {
            if (opponent is not null)
            {
                player.ClearPk();
                opponent.ClearPk();
                player.ResultPk(3);
                opponent.ResultPk(2);
            }
            else
            {
                player.ClearPk();
                player.ResultPk(3);
            }
        }
    }

    private static void OpenBetSelection(Player player, Player target)
    {
        if (target.HasDuelInvite(player.Id))
        {
            player.Service.ServerMessage2("Vui lòng thử lại sau ít phút");
            return;
        }
        player.Menus.Clear();
        player.Menus.Add(new MenuEntry(300, "1000 vàng", target.Id));
        player.Menus.Add(new MenuEntry(301, "10000 vàng", target.Id));
        player.Menus.Add(new MenuEntry(302, "100000 vàng", target.Id));
        string say = string.Format(
            "{0} (Sức mạnh: {1})\n Bạn muốn cược bao nhiêu vàng?",
            target.Name,
            Utils.Utils.FormatNumber(target.Info.Power));
        player.Service.SendOpenUIConfirm(NpcNames.CON_MEO, say, player.GetPetAvatar(),
            player.Menus.Select(m => m.Title).ToArray());
    }

    private static void AcceptDuel(Player player, Player target)
    {
        if (!player.HasDuelInvite(target.Id))
        {
            return;
        }
        if (player.TestCharId != -1 || target.TestCharId != -1)
        {
            return;
        }
        if (player.IsDeadFlag || target.IsDeadFlag)
        {
            return;
        }
        player.RemoveDuelInvite(target.Id);
        player.PkCommand = CommandPk.THACH_DAU;
        target.PkCommand = CommandPk.THACH_DAU;
        player.TestCharId = target.Id;
        target.TestCharId = player.Id;
        player.SetTypePk(3);
        target.SetTypePk(3);
        player.BetAmount = target.BetAmount;
        player.AddGold(-player.BetAmount);
        target.AddGold(-target.BetAmount);
    }
}
