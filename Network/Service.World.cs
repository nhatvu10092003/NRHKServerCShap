// ============================================================================
// Tệp: Service.World.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Phần mở rộng của Service cho thế giới: MAP_INFO đầy đủ kèm quái/vật phẩm
//            động, vật phẩm trên đất, dịch chuyển, vị trí, xe vận chuyển và teleport.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class Service
{
    /// <summary>Gửi MAP_INFO đầy đủ kèm danh sách quái và vật phẩm đang có trong khu vực.</summary>
    public void SendMapRuntimeInfo()
    {
        var p = _player;
        if (p is null)
        {
            return;
        }
        var zone = p.Zone;
        var map = p.Map;
        if (zone is null || map is null)
        {
            return;
        }
        try
        {
            zone.EnsureRuntime();
            var mobs = zone.GetMobsSnapshot();
            var items = zone.GetVisibleItemsSnapshot();
            using var ms = new Message(Command.MAP_INFO);
            var writer = ms.Writer;
            writer.WriteByte(map.MapId);
            writer.WriteByte(map.Planet);
            writer.WriteByte(map.TileId);
            writer.WriteByte(map.BgId);
            writer.WriteByte(map.TypeMap);
            writer.WriteUTF(map.Name);
            writer.WriteByte(zone.ZoneId);
            writer.WriteShort(p.X);
            writer.WriteShort(p.Y);
            writer.WriteByte(map.Waypoints.Count);
            foreach (var waypoint in map.Waypoints)
            {
                writer.WriteShort(waypoint.MinX);
                writer.WriteShort(waypoint.MinY);
                writer.WriteShort(waypoint.MaxX);
                writer.WriteShort(waypoint.MaxY);
                writer.WriteBoolean(waypoint.IsEnter);
                writer.WriteBoolean(waypoint.IsOffline);
                writer.WriteUTF(waypoint.Name);
            }
            writer.WriteByte(mobs.Count);
            foreach (var mob in mobs)
            {
                writer.WriteInt(mob.MobId);
                writer.WriteBoolean(mob.IsDisable);
                writer.WriteBoolean(mob.IsDontMove);
                writer.WriteBoolean(mob.IsFire);
                writer.WriteBoolean(mob.IsIce);
                writer.WriteBoolean(mob.IsWind);
                writer.WriteByte(mob.TemplateId);
                writer.WriteByte(mob.Sys);
                writer.WriteLong(mob.Hp);
                writer.WriteByte(mob.Level);
                writer.WriteLong(mob.MaxHp);
                writer.WriteShort(mob.X);
                writer.WriteShort(mob.Y);
                writer.WriteByte(mob.Status);
                writer.WriteByte(mob.LevelBoss);
                writer.WriteBoolean(mob.IsBoss);
            }
            writer.WriteByte(0);
            writer.WriteByte((byte)map.Npcs.Count);
            foreach (var npc in map.Npcs)
            {
                writer.WriteByte(npc.Status);
                writer.WriteShort(npc.X);
                writer.WriteShort(npc.Y);
                writer.WriteByte(npc.TemplateId);
                writer.WriteShort(npc.Avatar);
            }
            writer.WriteShort((short)Math.Min(items.Count, short.MaxValue));
            foreach (var item in items)
            {
                writer.WriteShort((short)item.Id);
                writer.WriteShort(item.Item.Id);
                writer.WriteShort(item.X);
                writer.WriteShort(item.Y);
                writer.WriteInt(item.PlayerId);
                if (item.PlayerId == -2)
                {
                    writer.WriteShort(item.R);
                }
            }
            writer.WriteShort(map.BgItems.Count);
            foreach (var bg in map.BgItems)
            {
                writer.WriteShort((short)bg.Id);
                writer.WriteShort(bg.X);
                writer.WriteShort(bg.Y);
            }
            writer.WriteShort(map.Effects.Count);
            foreach (var effect in map.Effects)
            {
                writer.WriteUTF(effect.Key);
                writer.WriteUTF(effect.Value);
            }
            writer.WriteByte(map.BgType);
            writer.WriteByte(p.Teleport);
            writer.WriteBoolean(map.IsDoubleMap);
            writer.Flush();
            SendMessage(ms);
        }
        catch (Exception ex)
        {
            Log.Error("Service.SendMapRuntimeInfo", ex);
        }
    }

    /// <summary>Thêm quái vào khu vực: máy chủ gốc không có gói riêng nên làm mới MAP_INFO.</summary>
    public void SpawnMob(MobRuntime mob)
    {
        _ = mob;
        SendMapRuntimeInfo();
    }

    /// <summary>Xóa quái khỏi khu vực: quái chết đã được báo bằng NPC_DIE nên không có gói riêng.</summary>
    public void RemoveMob(MobRuntime mob)
    {
        _ = mob;
    }

    /// <summary>Quái di chuyển: máy khách tự nội suy, máy chủ gốc không gửi gói tin di chuyển quái.</summary>
    public void MobMove(MobRuntime mob)
    {
        _ = mob;
    }

    /// <summary>Gửi NPC_ATTACK_ME tới chính người chơi của dịch vụ này (khuôn mẫu Mob.attack notify).</summary>
    public void MobAttack(MobRuntime mob, long dameHp, int dameMp)
    {
        if (mob is null)
        {
            return;
        }
        using var ms = BuildNpcAttackMeMessage(mob.MobId, dameHp, dameMp);
        SendMessage(ms);
    }

    /// <summary>Gửi NPC_ATTACK_ME cho nạn nhân (dịch vụ của nạn nhân gọi hàm này).</summary>
    public void MobAttackPlayer(MobRuntime mob, Player victim, long dameHp, int dameMp)
    {
        _ = victim;
        MobAttack(mob, dameHp, dameMp);
    }

    /// <summary>Phát PLAYER_MOVE của một người chơi tới những người xung quanh trong tầm nhìn.</summary>
    public void PlayerMove(Player player)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        const int viewDistance = 1024;
        var zone = p.Zone;
        if (zone is null)
        {
            return;
        }
        foreach (var other in zone.GetPlayersSnapshot())
        {
            if (ReferenceEquals(other, p) || other.Session is null)
            {
                continue;
            }
            int distance = Utils.Utils.GetDistance(p.X, p.Y, other.X, other.Y);
            if (distance <= viewDistance)
            {
                other.Service.Move(p);
            }
        }
    }

    /// <summary>Làm mới bản đồ sau khi đổi bản đồ: xóa cảnh cũ, gửi MAP_INFO và quái/vật phẩm động.</summary>
    public void MapChange()
    {
        ClearMap();
        SetTileSet();
        SendMapRuntimeInfo();
    }

    /// <summary>Phát SET_POS của người chơi tới cả khu vực.</summary>
    public void SetPosition(Player player, byte type)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        var zone = p.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(() => BuildSetPositionMessage(p, type));
            return;
        }
        using var ms = BuildSetPositionMessage(p, type);
        SendMessage(ms);
    }

    /// <summary>Cập nhật tọa độ người chơi rồi phát SET_POS tới cả khu vực.</summary>
    public void SetPosition(Player player, byte type, int x, int y)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        p.X = (short)x;
        p.Y = (short)y;
        SetPosition(p, type);
    }

    /// <summary>Gửi RESET_POINT để máy khách đưa nhân vật về vị trí hiện tại của máy chủ.</summary>
    public void ResetPoint()
    {
        var p = _player;
        if (p is null)
        {
            return;
        }
        using var ms = new Message(Command.RESET_POINT);
        ms.Writer.WriteShort(p.X);
        ms.Writer.WriteShort(p.Y);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    /// <summary>Dựng gói TELEPORT (hiệu ứng dịch chuyển tức thời) cho nhân vật.</summary>
    public static Message BuildTeleportMessage(int id, byte type)
    {
        var ms = new Message(Command.TELEPORT);
        ms.Writer.WriteInt(id);
        ms.Writer.WriteByte(type);
        ms.Writer.Flush();
        return ms;
    }

    /// <summary>Gửi TELEPORT (hiệu ứng dịch chuyển tức thời).</summary>
    public void AddTeleport(int id, byte type)
    {
        using var ms = BuildTeleportMessage(id, type);
        SendMessage(ms);
    }

    /// <summary>Gửi danh sách điểm vận chuyển (MAP_TRASPORT) tới máy khách.</summary>
    public void MapTransport(IReadOnlyList<(string Name, string Planet)> list)
    {
        using var ms = new Message(Command.MAP_TRASPORT);
        int count = Math.Min(list.Count, byte.MaxValue);
        ms.Writer.WriteByte(count);
        for (int i = 0; i < count; i++)
        {
            ms.Writer.WriteUTF(list[i].Name);
            ms.Writer.WriteUTF(list[i].Planet);
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    /// <summary>Gửi TRANSPORT (thời gian tối đa và loại xe vận chuyển).</summary>
    public void Transport(short maxTime, byte type)
    {
        using var ms = new Message(Command.TRANSPORT);
        ms.Writer.WriteShort(maxTime);
        ms.Writer.WriteByte(type);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    /// <summary>Phát ITEMMAP_ADD của vật phẩm trên đất tới cả khu vực.</summary>
    public void ItemMapAdd(ItemMapRuntime item)
    {
        if (item is null)
        {
            return;
        }
        var zone = _player?.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(() => BuildItemMapAddMessage(item));
            return;
        }
        using var ms = BuildItemMapAddMessage(item);
        SendMessage(ms);
    }

    /// <summary>Phát ITEMMAP_REMOVE của vật phẩm trên đất tới cả khu vực.</summary>
    public void ItemMapRemove(ItemMapRuntime item)
    {
        if (item is null)
        {
            return;
        }
        var zone = _player?.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(() => BuildItemMapRemoveMessage(item));
            return;
        }
        using var ms = BuildItemMapRemoveMessage(item);
        SendMessage(ms);
    }

    /// <summary>Thông báo nhặt vật phẩm: ITEMMAP_MYPICK cho người nhặt, ITEMMAP_PLAYERPICK cho người khác.</summary>
    public void PickItem(ItemMapRuntime item, Player picker, string notification)
    {
        var p = picker;
        if (item is null || p is null)
        {
            return;
        }
        using (var ms = new Message(Command.ITEMMAP_MYPICK))
        {
            ms.Writer.WriteInt(item.Id);
            ms.Writer.WriteUTF(notification ?? string.Empty);
            ms.Writer.WriteInt(item.Item.Quantity);
            ms.Writer.Flush();
            p.Service.SendMessage(ms);
        }
        if (item.Item.Id != ItemNames.DUA_BE)
        {
            p.Zone?.BroadcastToZone(() => BuildPlayerPickMessage(item, p), p);
        }
    }

    /// <summary>Gửi ME_THROW cho người ném và PLAYER_THROW cho những người khác trong khu vực.</summary>
    public void ThrowItem(Player thrower, ItemMapRuntime item)
    {
        var p = thrower;
        if (p is null || item is null)
        {
            return;
        }
        using (var ms = new Message(Command.ME_THROW))
        {
            ms.Writer.WriteByte(item.Item.IndexUI);
            ms.Writer.WriteShort(item.Id);
            ms.Writer.WriteShort(item.X);
            ms.Writer.WriteShort(item.Y);
            ms.Writer.Flush();
            p.Service.SendMessage(ms);
        }
        p.Zone?.BroadcastToZone(() =>
        {
            var ms = new Message(Command.PLAYER_THROW);
            ms.Writer.WriteInt(p.Id);
            ms.Writer.WriteShort(item.Id);
            ms.Writer.WriteShort(item.Item.Id);
            ms.Writer.WriteShort(item.X);
            ms.Writer.WriteShort(item.Y);
            ms.Writer.Flush();
            return ms;
        }, p);
    }

    /// <summary>Phát RETURN_POINT_MAP (hồi sinh tại chỗ) cho những người khác trong khu vực.</summary>
    public void PlayerLoadLive(Player player)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        var zone = p.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(() => BuildReturnPointMapMessage(p), p);
            return;
        }
        using var ms = BuildReturnPointMapMessage(p);
        SendMessage(ms);
    }

    // ------------------------- Bộ dựng gói tin tĩnh -------------------------

    public static Message BuildItemMapAddMessage(ItemMapRuntime item)
    {
        var ms = new Message(Command.ITEMMAP_ADD);
        ms.Writer.WriteShort(item.Id);
        ms.Writer.WriteShort(item.Item.Id);
        ms.Writer.WriteShort(item.X);
        ms.Writer.WriteShort(item.Y);
        ms.Writer.WriteInt(item.PlayerId);
        if (item.PlayerId == -2)
        {
            ms.Writer.WriteShort(item.R);
        }
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildItemMapRemoveMessage(ItemMapRuntime item)
    {
        var ms = new Message(Command.ITEMMAP_REMOVE);
        ms.Writer.WriteShort(item.Id);
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildPlayerPickMessage(ItemMapRuntime item, Player picker)
    {
        var ms = new Message(Command.ITEMMAP_PLAYERPICK);
        ms.Writer.WriteShort(item.Id);
        ms.Writer.WriteInt(picker.Id);
        ms.Writer.Flush();
        return ms;
    }

    /// <summary>Cập nhật ngoại hình nhân vật cho cả khu vực (hoặc riêng người chơi ở bản đồ đơn).</summary>
    public void UpdateBody(byte type, Player player)
    {
        if (player is null)
        {
            return;
        }
        var zone = player.Zone;
        if (zone is null || zone.Map?.IsMapSingle() == true)
        {
            using var ms = BuildUpdateBodyMessage(type, player);
            player.Service.SendMessage(ms);
            return;
        }
        zone.BroadcastToZone(() => BuildUpdateBodyMessage(type, player));
    }

    public static Message BuildUpdateBodyMessage(byte type, Player player)
    {
        var ms = new Message(Command.UPDATE_BODY);
        var writer = ms.Writer;
        writer.WriteByte(type);
        writer.WriteInt(player.Id);
        if (type != unchecked((byte)-1))
        {
            writer.WriteShort(player.Head);
            writer.WriteShort(player.Body);
            writer.WriteShort(player.Leg);
            writer.WriteBoolean(player.IsMonkey);
        }
        writer.WriteByte(0);
        writer.Flush();
        return ms;
    }

    public static Message BuildSetPositionMessage(Player player, byte type)
    {
        var ms = new Message(Command.SET_POS);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteShort(player.X);
        ms.Writer.WriteShort(player.Y);
        ms.Writer.WriteByte(type);
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildMobMeUpdateMessage(Player player, object? target, long dame, byte skillId, byte type)
    {
        var ms = new Message(Command.MOB_ME_UPDATE);
        var writer = ms.Writer;
        writer.WriteByte(type);
        if (type == 0)
        {
            writer.WriteInt(player.Id);
            var mobMe = player.MobMe;
            writer.WriteShort(mobMe?.TemplateId ?? 0);
            writer.WriteLong(mobMe?.Hp ?? 0);
        }
        if (type == 1 && target is MobRuntime mob1)
        {
            writer.WriteInt(player.Id);
            writer.WriteInt(mob1.MobId);
        }
        if (type == 2 && target is Player targetPlayer)
        {
            writer.WriteInt(player.Id);
            writer.WriteInt(targetPlayer.Id);
            writer.WriteLong(dame);
            writer.WriteLong(targetPlayer.Info.Hp);
        }
        if (type == 3 && target is MobRuntime mob3)
        {
            writer.WriteInt(player.Id);
            writer.WriteInt(mob3.MobId);
            writer.WriteLong(mob3.Hp);
            writer.WriteLong(dame);
        }
        if (type == 5 && target is MobRuntime mob5)
        {
            writer.WriteInt(player.Id);
            writer.WriteByte(skillId);
            writer.WriteInt(mob5.MobId);
            writer.WriteLong(dame);
            writer.WriteLong(mob5.Hp);
        }
        if (type == 6 || type == 7)
        {
            writer.WriteInt(player.Id);
        }
        writer.Flush();
        return ms;
    }

    public static Message BuildNpcAttackMeMessage(int mobId, long dameHp, int dameMp)
    {
        var ms = new Message(Command.NPC_ATTACK_ME);
        ms.Writer.WriteInt(mobId);
        ms.Writer.WriteLong(dameHp);
        if (dameMp > 0)
        {
            ms.Writer.WriteInt(dameMp);
        }
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildNpcAttackPlayerMessage(int mobId, int playerId, long hp, int dameMp)
    {
        var ms = new Message(Command.NPC_ATTACK_PLAYER);
        ms.Writer.WriteInt(mobId);
        ms.Writer.WriteInt(playerId);
        ms.Writer.WriteLong(hp);
        if (dameMp > 0)
        {
            ms.Writer.WriteLong(dameMp);
        }
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildPlayerMoveMessage(Player player)
    {
        var ms = new Message(Command.PLAYER_MOVE);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteShort(player.X);
        ms.Writer.WriteShort(player.Y);
        ms.Writer.Flush();
        return ms;
    }
}
