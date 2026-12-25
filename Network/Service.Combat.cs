// ============================================================================
// Tệp: Service.Combat.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Phần mở rộng của Service cho chiến đấu: gói tin sát thương quái/người chơi,
//            quái chết/hồi sinh, hiệu ứng kỹ năng, kinh nghiệm, hiệu ứng HOLD và biến hình quái.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;

namespace NgocRongHoanKy.Network;

public sealed partial class Service
{
    /// <summary>Gửi kết quả đánh quái: NPC_MISS khi né hoặc MOB_HP khi trúng đòn.</summary>
    public void AttackNpc(long damage, bool isCrit, MobRuntime mob, byte eff)
    {
        if (mob is null)
        {
            return;
        }
        SendToZoneOrSelf(() => BuildAttackNpcMessage(mob, damage, isCrit, eff));
    }

    /// <summary>Phát HAVE_ATTACK_PLAYER khi một người chơi bị đánh trúng.</summary>
    public void AttackPlayer(Player target, long dameHit, bool isCrit, byte eff)
    {
        if (target is null)
        {
            return;
        }
        SendToZoneOrSelf(() => BuildAttackPlayerMessage(target, dameHit, isCrit, eff));
    }

    /// <summary>MOB_HP đặc biệt cho Hirudegarn (mất 1 HP mỗi đòn, không hiển thị sát thương thật).</summary>
    public void AttackHirudegarn(MobRuntime mob)
    {
        if (mob is null)
        {
            return;
        }
        SendToZoneOrSelf(() =>
        {
            var ms = new Message(Command.MOB_HP);
            ms.Writer.WriteInt(mob.TemplateId);
            ms.Writer.WriteInt(mob.MobId);
            ms.Writer.WriteLong(mob.Hp);
            ms.Writer.WriteLong(1);
            ms.Writer.Flush();
            return ms;
        });
    }

    /// <summary>Phát hiệu ứng người chơi đánh quái (PLAYER_ATTACK_NPC).</summary>
    public void SetSkillPaint1(MobRuntime mob, Player player, byte skillId)
    {
        if (mob is null || player is null)
        {
            return;
        }
        SendToZoneOrSelf(() =>
        {
            var ms = new Message(Command.PLAYER_ATTACK_NPC);
            ms.Writer.WriteInt(player.Id);
            ms.Writer.WriteByte(skillId);
            ms.Writer.WriteInt(mob.MobId);
            ms.Writer.Flush();
            return ms;
        });
    }

    /// <summary>Phát hiệu ứng người chơi đánh người chơi (PLAYER_ATTACK_PLAYER).</summary>
    public void SetSkillPaint2(Player player, IReadOnlyList<Player> targets, byte skillId)
    {
        if (player is null || targets is null)
        {
            return;
        }
        SendToZoneOrSelf(() =>
        {
            var ms = new Message(Command.PLAYER_ATTACK_PLAYER);
            ms.Writer.WriteInt(player.Id);
            ms.Writer.WriteByte(skillId);
            ms.Writer.WriteByte((byte)Math.Min(targets.Count, byte.MaxValue));
            foreach (var target in targets)
            {
                ms.Writer.WriteInt(target.Id);
            }
            ms.Writer.WriteBoolean(false);
            ms.Writer.Flush();
            return ms;
        });
    }

    /// <summary>Phát NPC_DIE kèm danh sách vật phẩm quái rơi.</summary>
    public void MobDie(MobRuntime mob, long dame, bool isCrit, IReadOnlyList<ItemMapRuntime> items)
    {
        if (mob is null)
        {
            return;
        }
        SendToZoneOrSelf(() => BuildMobDieMessage(mob, dame, isCrit, items));
    }

    /// <summary>Phát NPC_LIVE khi quái hồi sinh.</summary>
    public void MobLive(MobRuntime mob)
    {
        if (mob is null)
        {
            return;
        }
        SendToZoneOrSelf(() => BuildMobLiveMessage(mob));
    }

    /// <summary>Phát PLAYER_DIE cho những người khác trong khu vực.</summary>
    public void PlayerDie(Player victim)
    {
        var p = victim;
        if (p is null)
        {
            return;
        }
        var zone = p.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(() => BuildPlayerDieMessage(p), p);
            return;
        }
        using var ms = BuildPlayerDieMessage(p);
        SendMessage(ms);
    }

    /// <summary>Gửi ME_LIVE (rỗng) để báo người chơi đã hồi sinh.</summary>
    public void PlayerLive(Player player)
    {
        _ = player;
        using var ms = new Message(Command.ME_LIVE);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    /// <summary>Gửi PLAYER_UP_EXP (loại cộng điểm và lượng kinh nghiệm vừa nhận).</summary>
    public void AddExp(byte type, long exp)
    {
        using var ms = new Message(Command.PLAYER_UP_EXP);
        ms.Writer.WriteByte(type);
        ms.Writer.WriteLong(exp);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    /// <summary>Phát MOB_ME_UPDATE (trạng thái quái phụ thể) tới khu vực.</summary>
    public void MobMeUpdate(Player player, object? target, long dame, byte skillId, byte type)
    {
        if (player is null)
        {
            return;
        }
        SendToZoneOrSelf(() => BuildMobMeUpdateMessage(player, target, dame, skillId, type));
    }

    /// <summary>Phát SKILL_NOT_FOCUS (hiệu ứng choáng/đóng băng của kỹ năng không cần chọn mục tiêu).</summary>
    public void SkillNotFocus(byte type, int charId, short skillId, IReadOnlyList<MobRuntime> mobs, IReadOnlyList<Player> players, short seconds)
    {
        SendToZoneOrSelf(() => BuildSkillNotFocusMessage(type, charId, skillId, mobs, players, seconds));
    }

    /// <summary>Phát HOLD (thêm/xóa hiệu ứng trên nhân vật hoặc quái).</summary>
    public void SetEffect(int id, byte status, byte type, short effId, int? holderId = null)
    {
        SendToZoneOrSelf(() => BuildSetEffectMessage(id, status, type, effId, holderId));
    }

    /// <summary>Phát CHAGE_MOD_BODY khi quái biến hình hoặc trở lại bình thường.</summary>
    public void ChangeBodyMob(MobRuntime mob, byte type)
    {
        if (mob is null)
        {
            return;
        }
        SendToZoneOrSelf(() => BuildChangeBodyMobMessage(mob, type));
    }

    /// <summary>Phát UPDATE_BAG (cập nhật hành trang của một người chơi) cho cả khu vực.</summary>
    public void UpdateBagPlayer(Player player)
    {
        if (player is null)
        {
            return;
        }
        SendToZoneOrSelf(() =>
        {
            var ms = new Message(Command.UPDATE_BAG);
            ms.Writer.WriteInt(player.Id);
            ms.Writer.WriteByte(player.Bag);
            ms.Writer.Flush();
            return ms;
        });
    }

    /// <summary>Gửi gói tin tới cả khu vực của người chơi; nếu chưa vào khu thì gửi cho chính mình.</summary>
    private void SendToZoneOrSelf(Func<Message> build)
    {
        var zone = _player?.Zone;
        if (zone is not null)
        {
            zone.BroadcastToZone(build);
            return;
        }
        var ms = build();
        ms.Writer.Flush();
        SendMessage(ms);
    }

    // ------------------------- Bộ dựng gói tin tĩnh -------------------------

    public static Message BuildAttackNpcMessage(MobRuntime mob, long damage, bool isCrit, byte eff)
    {
        if (damage <= -1)
        {
            var miss = new Message(Command.NPC_MISS);
            miss.Writer.WriteInt(mob.MobId);
            miss.Writer.WriteLong(mob.Hp);
            miss.Writer.Flush();
            return miss;
        }
        var ms = new Message(Command.MOB_HP);
        ms.Writer.WriteInt(mob.TemplateId);
        ms.Writer.WriteInt(mob.MobId);
        ms.Writer.WriteLong(mob.Hp);
        ms.Writer.WriteLong(damage);
        ms.Writer.WriteBoolean(isCrit);
        ms.Writer.WriteByte(eff);
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildAttackPlayerMessage(Player target, long dameHit, bool isCrit, byte eff)
    {
        var ms = new Message(Command.HAVE_ATTACK_PLAYER);
        ms.Writer.WriteInt(target.Id);
        ms.Writer.WriteLong(target.Info.Hp);
        ms.Writer.WriteLong(dameHit);
        ms.Writer.WriteBoolean(isCrit);
        ms.Writer.WriteByte(eff);
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildMobDieMessage(MobRuntime mob, long dame, bool isCrit, IReadOnlyList<ItemMapRuntime> items)
    {
        var ms = new Message(Command.NPC_DIE);
        ms.Writer.WriteInt(mob.MobId);
        ms.Writer.WriteLong(dame);
        ms.Writer.WriteBoolean(isCrit);
        int count = Math.Min(items.Count, byte.MaxValue);
        ms.Writer.WriteByte(count);
        for (int i = 0; i < count; i++)
        {
            var item = items[i];
            ms.Writer.WriteShort((short)item.Id);
            ms.Writer.WriteShort(item.Item.Id);
            ms.Writer.WriteShort(item.X);
            ms.Writer.WriteShort(item.Y);
            ms.Writer.WriteInt(item.PlayerId);
        }
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildMobLiveMessage(MobRuntime mob)
    {
        var ms = new Message(Command.NPC_LIVE);
        ms.Writer.WriteInt(mob.MobId);
        ms.Writer.WriteByte(mob.Sys);
        ms.Writer.WriteByte(mob.LevelBoss);
        ms.Writer.WriteLong(mob.Hp);
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildSetEffectMessage(int id, byte status, byte type, short effId, int? holderId = null)
    {
        var ms = new Message(Command.HOLD);
        var writer = ms.Writer;
        writer.WriteByte(status);
        writer.WriteByte(type);
        if (type == 0)
        {
            if (status == 2)
            {
                writer.WriteInt(id);
            }
            writer.WriteByte(effId);
            writer.WriteInt(id);
            if (effId == 32 && status == 1 && holderId.HasValue)
            {
                writer.WriteInt(holderId.Value);
            }
        }
        if (type == 1)
        {
            writer.WriteByte(effId);
            writer.WriteInt(id);
            if (effId == 32 && status == 1 && holderId.HasValue)
            {
                writer.WriteInt(holderId.Value);
            }
        }
        writer.Flush();
        return ms;
    }

    public static Message BuildChangeBodyMobMessage(MobRuntime mob, byte type)
    {
        var ms = new Message(Command.CHAGE_MOD_BODY);
        ms.Writer.WriteByte(type);
        ms.Writer.WriteInt(mob.MobId);
        if (type == 1)
        {
            ms.Writer.WriteShort(mob.Body);
        }
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildPlayerDieMessage(Player victim)
    {
        var ms = new Message(Command.PLAYER_DIE);
        ms.Writer.WriteInt(victim.Id);
        ms.Writer.WriteByte(victim.TypePk);
        ms.Writer.WriteShort(victim.X);
        ms.Writer.WriteShort(victim.Y);
        ms.Writer.Flush();
        return ms;
    }

    public void SendPlayerVsPlayer(byte type, int playerId, int gold, string info)
    {
        using var ms = new Message(Command.PLAYER_VS_PLAYER);
        var writer = ms.Writer;
        writer.WriteByte(type);
        writer.WriteInt(playerId);
        writer.WriteInt(gold);
        writer.WriteUTF(info);
        writer.Flush();
        SendMessage(ms);
    }

    public static Message BuildUpdateTypePkMessage(Player player)
    {
        var ms = MessageSubCommand(Command.UPDATE_TYPE_PK);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteByte(player.TypePk);
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildNpcHideMessage(byte npcId, bool isHide)
    {
        var ms = new Message(Command.NPC_ADD_REMOVE);
        ms.Writer.WriteByte(npcId);
        ms.Writer.WriteByte(isHide ? (byte)0 : (byte)1);
        ms.Writer.Flush();
        return ms;
    }

    public void UpdateTypePk(Player player)
    {
        using var ms = BuildUpdateTypePkMessage(player);
        SendMessage(ms);
    }

    public void NpcHide(byte npcId, bool isHide)
    {
        using var ms = BuildNpcHideMessage(npcId, isHide);
        SendMessage(ms);
    }

    public static Message BuildReturnPointMapMessage(Player player)
    {
        var ms = new Message(Command.RETURN_POINT_MAP);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteShort(player.X);
        ms.Writer.WriteShort(player.Y);
        ms.Writer.Flush();
        return ms;
    }

    public static Message BuildSkillNotFocusMessage(byte type, int charId, short skillId, IReadOnlyList<MobRuntime>? mobs, IReadOnlyList<Player>? players, short seconds)
    {
        var ms = new Message(Command.SKILL_NOT_FOCUS);
        var writer = ms.Writer;
        writer.WriteByte(type);
        writer.WriteInt(charId);
        writer.WriteShort(skillId);
        if (type == 0)
        {
            var mobList = mobs ?? Array.Empty<MobRuntime>();
            var playerList = players ?? Array.Empty<Player>();
            int mobCount = Math.Min(mobList.Count, byte.MaxValue);
            writer.WriteByte(mobCount);
            for (int i = 0; i < mobCount; i++)
            {
                writer.WriteInt(mobList[i].MobId);
                writer.WriteByte(mobList[i].Seconds);
            }
            int playerCount = Math.Min(playerList.Count, byte.MaxValue);
            writer.WriteByte(playerCount);
            for (int i = 0; i < playerCount; i++)
            {
                writer.WriteInt(playerList[i].Id);
                writer.WriteByte(playerList[i].FreezSeconds);
            }
        }
        if (type == 4 || type == 7)
        {
            writer.WriteShort(seconds);
        }
        writer.Flush();
        return ms;
    }
}
