// ============================================================================
// Tệp: Service.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xây dựng và gửi toàn bộ gói tin nghiệp vụ từ máy chủ tới máy khách:
//            thông tin nhân vật, hành trang, kỹ năng, bản đồ, khu vực, nhiệm vụ,
//            tài nguyên hình ảnh và các gói đẩy dữ liệu tĩnh.
// ============================================================================

using System.Collections.Concurrent;
using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Network;

public sealed partial class Service : IService
{
    public static readonly int[][] PetIds =
    {
        new[] { 281, 361, 351 },
        new[] { 512, 513, 536 },
        new[] { 514, 515, 537 }
    };

    public static readonly short[] ListTypeBody = { 35, 36, 37, 21, 38 };

    private static readonly ConcurrentDictionary<string, sbyte> ImgByNameFrames = new(StringComparer.OrdinalIgnoreCase);

    private readonly Session? _session;
    private Player? _player;
    private byte[] _small = Array.Empty<byte>();
    private byte[] _background = Array.Empty<byte>();
    private string _lastText = string.Empty;
    private long _lastThongBao;

    public Service(Session session)
    {
        _session = session;
    }

    public Service(Player player)
    {
        _player = player;
    }

    public void SetChar(Player player) => _player = player;

    public void Close()
    {
        _small = Array.Empty<byte>();
        _background = Array.Empty<byte>();
        _player = null;
    }

    public void SendMessage(Message message)
    {
        if (_session is not null)
        {
            _session.SendMessage(message);
        }
    }

    private static readonly object Dummy = new();

    public void SetResource()
    {
        if (_session is null)
        {
            return;
        }
        int zoom = _session.ResourceZoomLevel;
        var data = ServerData.Current;
        if (data is null)
        {
            return;
        }
        _small = data.SmallVersions[zoom - 1];
        _background = data.BackgroundVersions[zoom - 1];
    }

    public void SetLinkListServer()
    {
        var config = DragonBallServer.Current.Config;
        using var ms = Service.MessageNotLogin(Command.CLIENT_INFO);
        var writer = ms.Writer;
        string listServers = string.Join(",", config.Cluster.Servers.Select(s =>
        {
            string host = s.Host;
            if (string.IsNullOrWhiteSpace(host) || host == "0.0.0.0" || host == "::")
            {
                host = "127.0.0.1";
            }
            return $"{s.Name}:{host}:{s.Port}:{s.Flag}";
        }));
        writer.WriteUTF(listServers);
        writer.WriteInts(ListTypeBody);
        writer.WriteLong(ServerData.Current?.PartSum ?? 0);
        writer.WriteLong(ServerData.Current?.ItemSum ?? 0);
        writer.Flush();
        SendMessage(ms);
    }

    public void SendValidDll()
    {
        var data = ServerData.Current?.ValidDllNames ?? new List<string>();
        using var ms = Service.MessageNotLogin(3);
        ms.Writer.WriteInt(data.Count);
        foreach (string name in data)
        {
            ms.Writer.WriteUTF(name);
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendResVersion()
    {
        if (_session is null || ServerData.Current is null)
        {
            return;
        }
        int zoom = _session.ResourceZoomLevel;
        using var ms = new Message(Command.GET_IMAGE_SOURCE);
        ms.Writer.WriteByte(0);
        ms.Writer.WriteInt(ServerData.Current.ResVersions[zoom - 1]);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendSmallVersion()
    {
        using var ms = new Message(Command.SMALLIMAGE_VERSION);
        ms.Writer.WriteShort(_small.Length);
        ms.Writer.Write(_small);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendBGSmallVersion()
    {
        using var ms = new Message(Command.BGITEM_VERSION);
        ms.Writer.WriteShort(_background.Length);
        ms.Writer.Write(_background);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendVersion()
    {
        if (ServerData.Current is null)
        {
            return;
        }
        var config = DragonBallServer.Current.Config;
        var data = ServerData.Current;
        byte newVItem = (byte)Math.Abs(data.ItemOptionTemplates.Count + data.ItemTemplates.Count + config.Versions.ItemVersion + ServerData.ArrHead.Length);
        using var ms = Service.MessageNotMap(Command.UPDATE_VERSION);
        var writer = ms.Writer;
        writer.WriteByte(config.Versions.DataVersion);
        writer.WriteByte(config.Versions.MapVersion);
        writer.WriteByte(config.Versions.SkillVersion);
        writer.WriteByte(newVItem);
        writer.WriteByte((byte)Math.Min(255, data.Powers.Count));
        foreach (long power in data.Powers)
        {
            writer.WriteLong(power);
        }
        writer.Flush();
        SendMessage(ms);
    }

    public void DialogMessage(string text)
    {
        using var ms = new Message(Command.DIALOG_MESSAGE);
        ms.Writer.WriteUTF(text);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendThongBao(string text)
    {
        long now = Utils.JavaTime.CurrentTimeMillis();
        if (string.Equals(_lastText, text, StringComparison.Ordinal) && now - _lastThongBao < 1000)
        {
            return;
        }
        _lastText = text;
        _lastThongBao = now;
        using var ms = new Message(Command.SERVER_MESSAGE);
        ms.Writer.WriteUTF(text);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendConfirm()
    {
        using var ms = new Message(48);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void AddBigMessage(short avatar, string text, byte type, string? p, string? caption)
    {
        using var ms = new Message(Command.BIG_MESSAGE);
        ms.Writer.WriteShort(avatar);
        ms.Writer.WriteUTF(text);
        ms.Writer.WriteByte(type);
        if (type == 1)
        {
            ms.Writer.WriteUTF(p ?? string.Empty);
            ms.Writer.WriteUTF(caption ?? string.Empty);
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void ChatVip(string text)
    {
        using var ms = new Message(Command.CHAT_VIP);
        ms.Writer.WriteUTF(text);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void PlayGuest(string username)
    {
        using var ms = new Message(Command.LOGIN2);
        ms.Writer.WriteUTF(username);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void ServerMessage2(string text)
    {
        using var ms = Service.MessageNotMap(35);
        ms.Writer.WriteUTF(text);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendMessAllPlayerInMap(Message message)
    {
        var zone = _player?.Zone;
        if (zone is null)
        {
            return;
        }
        foreach (var player in zone.Players)
        {
            if (player.Session is not null && player.Session != _session)
            {
                player.Session.SendMessage(message);
            }
        }
    }

    public void LoadInfo()
    {
        if (_player is null) return;
        using var ms = Service.MessageSubCommand(Command.ME_LOAD_INFO);
        ms.Writer.WriteLong(_player.Gold);
        ms.Writer.WriteInt(_player.Diamond);
        ms.Writer.WriteLong(_player.Info.Hp);
        ms.Writer.WriteLong(_player.Info.Mp);
        ms.Writer.WriteInt(_player.DiamondLock);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void LoadSkill()
    {
        if (_player is null) return;
        using var ms = Service.MessageSubCommand(Command.ME_LOAD_SKILL);
        var learnedSkills = _player.Skills.Where(skill => skill.Point > 0 && skill.Id >= 0).ToList();
        ms.Writer.WriteByte(learnedSkills.Count);
        foreach (var skill in learnedSkills)
        {
            ms.Writer.WriteShort(skill.Id);
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void LoadPoint()
    {
        if (_player is null) return;
        var info = _player.Info;
        using var ms = new Message(Command.ME_LOAD_POINT);
        var writer = ms.Writer;
        writer.WriteLong(info.OriginalHp);
        writer.WriteLong(info.OriginalMp);
        writer.WriteLong(info.OriginalDamage);
        writer.WriteLong(info.HpFull);
        writer.WriteLong(info.MpFull);
        writer.WriteLong(info.Hp);
        writer.WriteLong(info.Mp);
        writer.WriteByte(info.Speed);
        writer.WriteByte(PlayerInfo.HpFrom1000Potential);
        writer.WriteByte(PlayerInfo.MpFrom1000Potential);
        writer.WriteByte(PlayerInfo.DamageFrom1000Potential);
        writer.WriteLong(info.DamageFull);
        writer.WriteInt(info.DefenseFull);
        writer.WriteByte(info.CriticalFull);
        writer.WriteLong(info.Potential);
        writer.WriteShort(PlayerInfo.ExpForOneAdd);
        writer.WriteShort(info.OriginalDefense);
        writer.WriteByte(info.OriginalCritical);
        writer.Flush();
        SendMessage(ms);
    }

    public void LoadHP()
    {
        if (_player is null) return;
        using var ms = Service.MessageSubCommand(Command.ME_LOAD_HP);
        ms.Writer.WriteLong(_player.Info.Hp);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void LoadMP()
    {
        if (_player is null) return;
        using var ms = Service.MessageSubCommand(Command.ME_LOAD_MP);
        ms.Writer.WriteLong(_player.Info.Mp);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void LoadAll()
    {
        if (_player is null) return;
        using var ms = Service.MessageSubCommand(Command.ME_LOAD_ALL);
        var writer = ms.Writer;
        writer.WriteInt(_player.Id);
        writer.WriteByte(_player.TaskMain.Id);
        writer.WriteByte(_player.Gender);
        writer.WriteShort(_player.Head);
        writer.WriteUTF(_player.Name);
        writer.WriteByte(_player.PointPk);
        writer.WriteByte(_player.TypePk);
        writer.WriteLong(_player.Info.Power);
        writer.WriteShort(_player.Eff5BuffHp);
        writer.WriteShort(_player.Eff5BuffMp);
        writer.WriteByte(_player.ClassId);
        var learnedSkills = _player.Skills.Where(skill => skill.Point > 0 && skill.Id >= 0).ToList();
        writer.WriteByte(learnedSkills.Count);
        foreach (var skill in learnedSkills)
        {
            writer.WriteShort(skill.Id);
        }
        writer.WriteLong(_player.Gold);
        writer.WriteInt(_player.DiamondLock);
        writer.WriteInt(_player.Diamond);
        WriteItemArray(writer, _player.ItemBody);
        WriteItemArray(writer, _player.ItemBag);
        WriteItemArray(writer, _player.ItemBox);
        int[] idHead = ServerData.Current?.IdHead ?? Array.Empty<int>();
        int[] idAvatar = ServerData.Current?.IdAvatar ?? Array.Empty<int>();
        writer.WriteShort(idHead.Length);
        for (int i = 0; i < idHead.Length; i++)
        {
            writer.WriteShort(idHead[i]);
            writer.WriteShort(i < idAvatar.Length ? idAvatar[i] : 0);
        }
        int[] pet = PetIds[Math.Clamp((int)_player.ClassId, 0, 2)];
        writer.WriteShort(pet[0]);
        writer.WriteShort(pet[1]);
        writer.WriteShort(pet[2]);
        writer.WriteBoolean(false);
        writer.WriteInt(0);
        writer.WriteBoolean(_player.IsNewMember);
        writer.WriteShort(_player.IdAuraEff);
        writer.WriteByte(-1);
        writer.WriteShort(_player.IdEffSetItem);
        writer.Flush();
        SendMessage(ms);
    }

    private static void WriteItemArray(FastDataOutputStream writer, Item?[] items)
    {
        writer.WriteByte(items.Length);
        foreach (var item in items)
        {
            if (item is null || item.IsNull())
            {
                writer.WriteShort(-1);
                continue;
            }
            WriteItem(writer, item);
        }
    }

    private static void WriteItem(FastDataOutputStream writer, Item item)
    {
        writer.WriteShort(item.Id);
        writer.WriteInt(item.Quantity);
        writer.WriteUTF(item.Info ?? string.Empty);
        writer.WriteUTF(item.Content ?? string.Empty);
        IReadOnlyList<ItemOption> options = item.ItemOptions.Count > 0
            ? item.ItemOptions
            : new[] { new ItemOption(73, 0) };
        writer.WriteByte(options.Count);
        foreach (var option in options)
        {
            var formatted = option.Clone();
            int param = formatted.FormatParam();
            writer.WriteShort(formatted.Id);
            writer.WriteInt(param);
        }
    }

    public void SetItemBody()
    {
        if (_player is null) return;
        using var ms = new Message(Command.BODY);
        ms.Writer.WriteByte(0);
        ms.Writer.WriteShort(_player.Head);
        WriteItemArray(ms.Writer, _player.ItemBody);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SetItemBag()
    {
        if (_player is null) return;
        using var ms = new Message(Command.BAG);
        ms.Writer.WriteByte(0);
        WriteItemArray(ms.Writer, _player.ItemBag);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void UpdateBag(int index, int quantity)
    {
        using var ms = new Message(Command.BAG);
        ms.Writer.WriteByte(2);
        ms.Writer.WriteByte(index);
        ms.Writer.WriteInt(quantity);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SetDataBG()
    {
        using var ms = new Message(Command.ITEM_BACKGROUND);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SetTileSet()
    {
        using var ms = new Message(Command.TILE_SET);
        var writer = ms.Writer;
        if (!Game.World.TileSetStore.HasData)
        {
            writer.WriteByte(0);
        }
        else
        {
            var index = Game.World.TileSetStore.TileIndex;
            var type = Game.World.TileSetStore.TileType;
            int len1 = index.Length;
            writer.WriteByte(len1);
            for (int i = 0; i < len1; i++)
            {
                int len2 = index[i].Length;
                writer.WriteByte(len2);
                for (int j = 0; j < len2; j++)
                {
                    int tileType = i < type.Length && j < type[i].Length ? type[i][j] : 0;
                    writer.WriteInt(tileType);
                    int len3 = index[i][j].Length;
                    writer.WriteByte(len3);
                    for (int k = 0; k < len3; k++)
                    {
                        writer.WriteByte(index[i][j][k]);
                    }
                }
            }
        }
        writer.Flush();
        SendMessage(ms);
    }

    public void SetTask()
    {
        if (_player is null) return;
        using var ms = new Message(Command.TASK_GET);
        var writer = ms.Writer;
        var task = _player.TaskMain;
        writer.WriteShort((short)task.Id);
        writer.WriteByte((byte)task.Index);
        var template = ServerData.Current?.TaskTemplates.FirstOrDefault(t => t.Id == task.Id);
        writer.WriteUTF(template?.Name ?? string.Empty);
        writer.WriteUTF(template?.Detail ?? string.Empty);
        string[] subNames = template?.SubNames ?? Array.Empty<string>();
        int count = subNames.Length;
        writer.WriteByte((byte)count);
        for (int i = 0; i < count; i++)
        {
            writer.WriteUTF(subNames[i]);
            writer.WriteByte(0);
            writer.WriteShort((short)(template is not null && i < template.Maps.Length && template.Maps[i].Length > 0 ? template.Maps[i][0] : 0));
            string content = template is not null && i < template.Contents.Length && template.Contents[i].Length > 0 ? template.Contents[i][0] : string.Empty;
            writer.WriteUTF(content);
        }
        writer.WriteShort((short)task.Count);
        for (int i = 0; i < count; i++)
        {
            writer.WriteShort((short)(template is not null && i < template.Counts.Length ? template.Counts[i] : 0));
        }
        writer.Flush();
        SendMessage(ms);
    }

    public void UpdateActivePoint()
    {
        if (_player is null) return;
        using var ms = new Message(Command.UPDATE_ACTIVEPOINT);
        ms.Writer.WriteInt(_player.Info.ActivePoint);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void ChangeOnSkill(byte[] data)
    {
        using var ms = new Message(Command.CHANGE_ONSKILL);
        ms.Writer.Write(data);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void UpdateCoolDown(IEnumerable<Skill> skills)
    {
        long now = Utils.JavaTime.CurrentTimeMillis();
        using var ms = new Message(Command.UPDATE_COOLDOWN);
        foreach (var skill in skills)
        {
            ms.Writer.WriteShort(skill.Id);
            ms.Writer.WriteInt(skill.GetRemainingCooldown(now));
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void GameInfo()
    {
        var infos = ServerData.Current?.GameInfos ?? new List<GameInfoModel>();
        using var ms = new Message(Command.GAME_INFO);
        ms.Writer.WriteByte((byte)infos.Count);
        foreach (var info in infos)
        {
            ms.Writer.WriteShort((short)info.Id);
            ms.Writer.WriteUTF(info.Title);
            ms.Writer.WriteUTF(info.Content);
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void PlayerLoadAll(Player player)
    {
        using var ms = Service.MessageSubCommand(Command.PLAYER_LOAD_ALL);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteInt(player.ClanId);
        WriteCharInfo(ms.Writer, player);
        ms.Writer.WriteShort(player.IdAuraEff);
        ms.Writer.WriteShort(player.IdEffSetItem);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void PlayerAdd(Player player)
    {
        SendMessage(BuildPlayerAddMessage(player));
    }

    public static Message BuildPlayerAddMessage(Player player)
    {
        var ms = new Message(Command.PLAYER_ADD);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteInt(player.ClanId);
        WriteCharInfo(ms.Writer, player);
        ms.Writer.WriteByte(player.Teleport);
        ms.Writer.WriteBoolean(false);
        ms.Writer.WriteShort(0);
        ms.Writer.WriteByte(player.Flag);
        ms.Writer.WriteBoolean(false);
        ms.Writer.WriteShort(player.IdAuraEff);
        ms.Writer.WriteShort(player.IdEffSetItem);
        ms.Writer.Flush();
        return ms;
    }

    public void PlayerRemove(Player player)
    {
        using var ms = new Message(Command.PLAYER_REMOVE);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void PlayerLoadBody(Player player)
    {
        using var ms = BuildPlayerLoadBodyMessage(player);
        SendMessage(ms);
    }

    public static Message BuildPlayerLoadBodyMessage(Player player)
    {
        var ms = new Message(Command.PLAYER_LOAD_BODY);
        ms.Writer.WriteInt(player.Id);
        WriteCharInfo(ms.Writer, player);
        ms.Writer.Flush();
        return ms;
    }

    public static void WriteCharInfo(FastDataOutputStream writer, Player player)
    {
        writer.WriteByte((byte)player.Info.Level);
        writer.WriteBoolean(player.IsInvisible);
        writer.WriteByte(player.TypePk);
        writer.WriteByte((byte)player.ClassId);
        writer.WriteByte((byte)player.Gender);
        writer.WriteShort(player.Head);
        writer.WriteUTF(player.Name);
        writer.WriteLong(player.Info.Hp);
        writer.WriteLong(player.Info.HpFull);
        writer.WriteShort(player.Body);
        writer.WriteShort(player.Leg);
        writer.WriteByte(player.Bag);
        writer.WriteByte(0);
        writer.WriteShort(player.X);
        writer.WriteShort(player.Y);
        writer.WriteShort(player.Eff5BuffHp);
        writer.WriteShort(player.Eff5BuffMp);
        writer.WriteByte(0);
    }

    public void Chat(Player player, string text)
    {
        using var ms = new Message(Command.CHAT_MAP);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteUTF(text);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void Move(Player player)
    {
        using var ms = new Message(Command.PLAYER_MOVE);
        ms.Writer.WriteInt(player.Id);
        ms.Writer.WriteShort(player.X);
        ms.Writer.WriteShort(player.Y);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void ClearMap()
    {
        using var ms = new Message(Command.MAP_CLEAR);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SetMapInfo()
    {
        if (_player is null) return;
        var zone = _player.Zone;
        var map = _player.Map;
        if (zone is null || map is null) return;
        using var ms = new Message(Command.MAP_INFO);
        var writer = ms.Writer;
        writer.WriteByte(map.MapId);
        writer.WriteByte(map.Planet);
        writer.WriteByte(map.TileId);
        writer.WriteByte(map.BgId);
        writer.WriteByte(map.TypeMap);
        writer.WriteUTF(map.Name);
        writer.WriteByte(zone.ZoneId);
        writer.WriteShort(_player.X);
        writer.WriteShort(_player.Y);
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
        writer.WriteByte(0);
        writer.WriteByte(0); // byte trống bắt buộc theo giao thức, nằm giữa danh sách quái và NPC
        writer.WriteByte((byte)map.Npcs.Count);
        foreach (var npc in map.Npcs)
        {
            writer.WriteByte(npc.Status);
            writer.WriteShort(npc.X);
            writer.WriteShort(npc.Y);
            writer.WriteByte(npc.TemplateId);
            writer.WriteShort(npc.Avatar);
        }
        writer.WriteShort(0);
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
        writer.WriteByte(playerTeleport(_player));
        writer.WriteBoolean(map.IsDoubleMap);
        writer.Flush();
        SendMessage(ms);
    }

    private static byte playerTeleport(Player player) => 0;

    public void OpenUIZone()
    {
        if (_player?.Map is null) return;
        var map = _player.Map;
        if (map.IsCantChangeZone())
        {
            DialogMessage("Không thể chuyển khu vực.");
            return;
        }
        using var ms = new Message(Command.OPEN_UI_ZONE);
        var writer = ms.Writer;
        writer.WriteByte(0);
        writer.WriteByte((byte)map.ZoneNumber);
        for (int zoneId = 0; zoneId < map.ZoneNumber; zoneId++)
        {
            int count = _player.Zone is not null && _player.Zone.ZoneId == zoneId ? _player.Zone.Players.Count : 0;
            writer.WriteByte((byte)zoneId);
            writer.WriteByte(0);
            writer.WriteByte((byte)Math.Min(255, count));
            writer.WriteShort((short)map.MaxPlayersPerZone);
            writer.WriteByte(0);
        }
        writer.Flush();
        SendMessage(ms);
    }

    public void UpdateData()
    {
        if (ServerData.Current is null) return;
        var data = ServerData.Current;
        var config = DragonBallServer.Current.Config;
        using var ms = new Message(Command.UPDATE_DATA);
        var writer = ms.Writer;
        writer.WriteByte(config.Versions.DataVersion);
        WriteSized(writer, data.CacheDart);
        WriteSized(writer, data.CacheArrow);
        WriteSized(writer, data.CacheEffect);
        WriteSized(writer, data.CacheImage);
        WriteSized(writer, data.CachePart);
        WriteSized(writer, data.CacheSkill);
        writer.Flush();
        SendMessage(ms);
    }

    private static void WriteSized(FastDataOutputStream writer, byte[] data)
    {
        writer.WriteInt(data.Length);
        writer.Write(data);
    }

    public void UpdateMap()
    {
        if (ServerData.Current is null) return;
        using var ms = Service.MessageNotMap(Command.UPDATE_MAP);
        ms.Writer.Write(ServerData.Current.CacheMap);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void UpdateSkill()
    {
        if (ServerData.Current is null) return;
        using var ms = Service.MessageNotMap(Command.UPDATE_SKILL);
        ms.Writer.Write(ServerData.Current.CacheSkillTemplate);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void UpdateItem(byte type)
    {
        if (ServerData.Current is null) return;
        var data = ServerData.Current;
        var config = DragonBallServer.Current.Config;
        using var ms = Service.MessageNotMap(Command.UPDATE_ITEM);
        var writer = ms.Writer;
        if (type != 100)
        {
            if (type < data.CacheItem.Length)
            {
                writer.Write(data.CacheItem[type]);
            }
        }
        else
        {
            byte newVItem = (byte)Math.Abs(data.ItemOptionTemplates.Count + data.ItemTemplates.Count + config.Versions.ItemVersion + ServerData.ArrHead.Length);
            writer.WriteByte(newVItem);
            writer.WriteByte(100);
            writer.WriteShort(ServerData.ArrHead.Length);
            foreach (var arrHead in ServerData.ArrHead)
            {
                writer.WriteByte(arrHead.Length);
                foreach (int value in arrHead)
                {
                    writer.WriteShort(value);
                }
            }
        }
        writer.Flush();
        SendMessage(ms);
    }

    public void RequestMapTemplate(int mapId)
    {
        var map = ServerData.Current?.GetMap(mapId);
        if (map is null) return;
        byte[] mapData = ReadResourceFile(Path.Combine("map", mapId.ToString()));
        if (mapData.Length == 0)
        {
            return;
        }
        Utils.Utils.SetTimeout(() =>
        {
            using var ms = Service.MessageNotMap(Command.REQUEST_MAPTEMPLATE);
            ms.Writer.Write(mapData);
            ms.Writer.Flush();
            SendMessage(ms);
        }, 50);
    }

    public void RequestMapTemplate2(int mapId)
    {
        byte[] mapData = ReadResourceFile(Path.Combine("map", mapId.ToString()));
        if (mapData.Length == 0) return;
        using var ms = Service.MessageNotMap(11);
        ms.Writer.WriteInt(mapId);
        ms.Writer.Write(mapData);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void RequestIcon(int id)
    {
        if (_session is null) return;
        int zoom = _session.ResourceZoomLevel;
        byte[] data = ReadResourceFile(Path.Combine("image", zoom.ToString(), "small", $"Small{id}.png"));
        if (data.Length == 0) return;
        using var ms = new Message(Command.REQUEST_ICON);
        ms.Writer.WriteInt(id);
        ms.Writer.WriteInt(data.Length);
        ms.Writer.Write(data);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void RequestBackgroundItem(int id)
    {
        if (_session is null || ServerData.Current is null) return;
        int zoom = _session.ResourceZoomLevel;
        string folder = ServerData.Current.GetBackgroundFolder();
        byte[] data = ReadResourceFile(Path.Combine("image", zoom.ToString(), folder, $"{id}.png"));
        if (data.Length == 0 && !string.Equals(folder, "background", StringComparison.OrdinalIgnoreCase))
        {
            data = ReadResourceFile(Path.Combine("image", zoom.ToString(), "background", $"{id}.png"));
        }
        if (data.Length == 0) return;
        using var ms = new Message(Command.BACKGROUND_TEMPLATE);
        ms.Writer.WriteShort(id);
        ms.Writer.WriteInt(data.Length);
        ms.Writer.Write(data);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void RequestEffectData(int id)
    {
        if (_session is null) return;
        try
        {
            byte[]? data = Game.Effects.EffectDataStore.GetData(id);
            if (data is null) return;
            int zoom = _session.ResourceZoomLevel;
            byte[] image = ReadResourceFile(Path.Combine("image", zoom.ToString(), "effect", $"{id}.png"));
            using var ms = new Message(Command.GET_EFFDATA);
            ms.Writer.WriteShort((short)id);
            ms.Writer.WriteInt(data.Length);
            ms.Writer.Write(data);
            ms.Writer.WriteByte(0);
            ms.Writer.WriteInt(image.Length);
            ms.Writer.Write(image);
            ms.Writer.Flush();
            SendMessage(ms);
        }
        catch (Exception ex)
        {
            Utils.Log.Error("Service.RequestEffectData", ex);
        }
    }

    public void RequestMobTemplate(byte id)
    {
        var template = ServerData.Current?.GetMobTemplate(id);
        if (template is null) return;
        if (_session is null) return;
        int zoom = _session.ResourceZoomLevel;
        if (template.MobTemplateId == 70 || template.MobTemplateId >= 80)
        {
            int mobTemplateId = template.MobTemplateId;
            byte[] raw = ReadGameDataFile(Path.Combine("mob", $"x{zoom}", mobTemplateId.ToString()));
            if (raw.Length == 0)
            {
                raw = ReadResourceFile(Path.Combine("data", "mob", $"x{zoom}", mobTemplateId.ToString()));
            }
            if (raw.Length == 0) return;
            using var ms = new Message(11);
            ms.Writer.WriteByte((byte)mobTemplateId);
            ms.Writer.Write(raw);
            ms.Writer.Flush();
            SendMessage(ms);
            return;
        }
        if (template.Data.Length == 0 || template.Images.Count == 0)
        {
            template.BuildTemplateData();
        }
        if (template.Data.Length == 0) return;
        byte[] image = ReadResourceFile(Path.Combine("image", zoom.ToString(), "mob", $"{template.MobTemplateId}.png"));
        if (image.Length == 0) return;
        using (var ms = new Message(11))
        {
            var writer = ms.Writer;
            writer.WriteByte(template.MobTemplateId);
            writer.WriteByte(template.New1);
            writer.WriteInt(template.Data.Length);
            writer.Write(template.Data);
            writer.WriteInt(image.Length);
            writer.Write(image);
            if (template.DataBoss is { Length: > 0 })
            {
                writer.WriteByte(1);
                writer.Write(template.DataBoss);
            }
            else
            {
                writer.WriteByte(0);
            }
            writer.Flush();
            SendMessage(ms);
        }
    }

    public void GetImgByName(string name)
    {
        if (_session is null) return;
        int zoom = _session.ResourceZoomLevel;
        string fileName = Utils.Utils.CutPng(name);
        byte[] data = ReadResourceFile(Path.Combine("image", zoom.ToString(), "imgbyname", $"{fileName}.png"));
        if (data.Length == 0) return;
        using var ms = new Message(Command.GET_IMG_BY_NAME);
        ms.Writer.WriteUTF(fileName);
        ms.Writer.WriteByte((byte)GetImgByNameFrame(fileName));
        ms.Writer.WriteInt(data.Length);
        ms.Writer.Write(data);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendCharList(IReadOnlyList<PlayerData> players)
    {
        using var ms = new Message(Command.LOGIN);
        var writer = ms.Writer;
        writer.WriteByte((byte)Math.Min(players.Count, byte.MaxValue));
        foreach (var player in players)
        {
            writer.WriteInt(player.Id);
            writer.WriteUTF(player.Name);
            writer.WriteShort((short)player.Head);
            writer.WriteShort((short)player.Body);
            writer.WriteShort((short)player.Leg);
            writer.WriteLong(ReadPower(player.Info));
        }
        writer.Flush();
        SendMessage(ms);
    }

    private static long ReadPower(string? info)
    {
        if (string.IsNullOrWhiteSpace(info))
        {
            return 0;
        }
        try
        {
            return JsonSerializer.Deserialize<PlayerInfo>(info)?.Power ?? 0;
        }
        catch
        {
            return 0;
        }
    }

    public void CreateChar()
    {
        using var ms = new Message(Command.CREATE_PLAYER);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void SendImageSourceData()
    {
        if (_session is null) return;
        int zoom = _session.ResourceZoomLevel;
        string root = Path.Combine(ServerPaths.ResourcesDirectory, "data", zoom.ToString());
        var files = Directory.Exists(root)
            ? Directory.GetFiles(root, "*", SearchOption.AllDirectories).ToList()
            : new List<string>();
        if (!Directory.Exists(root) || files.Count == 0)
        {
            Utils.Log.Warn($"Thiếu tài nguyên x{zoom} tại {root} (files={files.Count})");
        }
        using (var sizeMs = new Message(Command.GET_IMAGE_SOURCE))
        {
            sizeMs.Writer.WriteByte(1);
            sizeMs.Writer.WriteShort((short)Math.Min(short.MaxValue, files.Count));
            sizeMs.Writer.Flush();
            SendMessage(sizeMs);
        }
        string prefix = $"resources/data/{zoom}";
        foreach (string file in files)
        {
            string relative = file.Replace('\\', '/');
            int idx = relative.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                relative = relative[(idx + prefix.Length)..];
            }
            relative = Utils.Utils.CutPng(relative);
            byte[] raw = File.ReadAllBytes(file);
            using var ms = new Message(Command.GET_IMAGE_SOURCE);
            ms.Writer.WriteByte(2);
            ms.Writer.WriteUTF(relative);
            ms.Writer.WriteInt(raw.Length);
            ms.Writer.Write(raw);
            ms.Writer.Flush();
            SendMessage(ms);
        }
        if (ServerData.Current is not null)
        {
            foreach (var map in ServerData.Current.SortedMaps)
            {
                RequestMapTemplate2(map.MapId);
            }
        }
        using (var okMs = new Message(Command.GET_IMAGE_SOURCE))
        {
            okMs.Writer.WriteByte(3);
            var resVersions = ServerData.Current?.ResVersions;
            int resVersion = resVersions != null && zoom >= 1 && zoom <= resVersions.Length ? resVersions[zoom - 1] : 0;
            okMs.Writer.WriteInt(resVersion);
            okMs.Writer.Flush();
            SendMessage(okMs);
        }
        SetLinkListServer();
    }

    public void GetBag(byte id)
    {
        var images = ServerData.Current?.ClanImages.FirstOrDefault(x => x.Id == id);
        if (images is null) return;
        using var ms = new Message(Command.GET_BAG);
        ms.Writer.WriteByte(id);
        int len = Math.Max(0, images.ImageIds.Length - 1);
        ms.Writer.WriteByte(len);
        for (int i = 1; i < images.ImageIds.Length; i++)
        {
            ms.Writer.WriteShort(images.ImageIds[i]);
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void UpdateCaption(byte planet)
    {
        using var ms = new Message(Command.UPDATE_CAPTION);
        ms.Writer.WriteByte(0);
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public void StartYesNoDlg(byte type, string name, string key)
    {
        using var ms = new Message(-98);
        ms.Writer.WriteByte(type);
        if (type == 0)
        {
            ms.Writer.WriteUTF(name);
            ms.Writer.WriteUTF(key);
        }
        ms.Writer.Flush();
        SendMessage(ms);
    }

    public static Message MessageNotLogin(int command)
    {
        var ms = new Message(Command.NOT_LOGIN);
        ms.Writer.WriteByte(command);
        return ms;
    }

    public static Message MessageNotMap(int command)
    {
        var ms = new Message(Command.NOT_MAP);
        ms.Writer.WriteByte(command);
        return ms;
    }

    public static Message MessageSubCommand(int command)
    {
        var ms = new Message(Command.SUB_COMMAND);
        ms.Writer.WriteByte(command);
        return ms;
    }

    private static sbyte GetImgByNameFrame(string name)
    {
        if (ImgByNameFrames.TryGetValue(name, out sbyte cached))
        {
            return cached;
        }
        sbyte frame = 0;
        try
        {
            var row = Database.Database.QueryFirst(
                "SELECT `n_frame` FROM `nr_image_by_name` WHERE `filename` = @filename LIMIT 1",
                Database.Database.Param("@filename", name + ".png"));
            if (row?.GetValueOrDefault("n_frame") is { } value)
            {
                frame = Convert.ToSByte(value);
            }
        }
        catch (Exception ex)
        {
            Utils.Log.Error("Service.GetImgByNameFrame", ex);
        }
        ImgByNameFrames[name] = frame;
        return frame;
    }

    private static byte[] ReadResourceFile(string relativePath)
    {
        string path = Path.Combine(ServerPaths.ResourcesDirectory, relativePath);
        return File.Exists(path) ? File.ReadAllBytes(path) : Array.Empty<byte>();
    }

    private static byte[] ReadGameDataFile(string relativePath)
    {
        string path = Path.Combine(ServerPaths.GameDataDirectory, relativePath);
        return File.Exists(path) ? File.ReadAllBytes(path) : Array.Empty<byte>();
    }
}
