// ============================================================================
// Tệp: WorldModels.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Tập hợp mô hình dữ liệu thế giới game: bản đồ, điểm dịch chuyển, quái,
//            NPC, bộ phận nhân vật, hiệu ứng, đạn, kỹ năng và các mẫu nhiệm vụ.
// ============================================================================

using System.Text.Json.Serialization;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.World;

public sealed class Waypoint
{
    public short MinX { get; set; }
    public short MinY { get; set; }
    public short MaxX { get; set; }
    public short MaxY { get; set; }
    public bool IsEnter { get; set; }
    public bool IsOffline { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Next { get; set; }
    public short X { get; set; }
    public short Y { get; set; }
}

public sealed class MobCoordinate
{
    public byte TemplateId { get; set; }
    public short X { get; set; }
    public short Y { get; set; }
    public long HpMax { get; set; }
    public int Level { get; set; }
    public int Status { get; set; }
}

public sealed class NpcPlacement
{
    public int Index { get; set; }
    public byte Status { get; set; }
    public byte TemplateId { get; set; }
    public short X { get; set; }
    public short Y { get; set; }
    public short Avatar { get; set; }
}

public sealed class BgItemPosition
{
    public int Id { get; set; }
    public short X { get; set; }
    public short Y { get; set; }
}

public sealed class MapEffect
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public sealed class TMap
{
    public int MapId { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte Planet { get; set; }
    public byte TileId { get; set; }
    public byte BgId { get; set; }
    public byte TypeMap { get; set; }
    public byte BgType { get; set; }
    public int ZoneNumber { get; set; } = 15;
    public byte Teleport { get; set; }
    public bool IsDoubleMap { get; set; }
    public int MaxPlayersPerZone { get; set; } = 20;
    public List<Waypoint> Waypoints { get; set; } = new();
    public List<MobCoordinate> Mobs { get; set; } = new();
    public List<NpcPlacement> Npcs { get; set; } = new();
    public List<BgItemPosition> BgItems { get; set; } = new();
    public List<MapEffect> Effects { get; set; } = new();

    public bool IsHome() => MapId is 21 or 22 or 23;
    public bool IsBarrack() => MapId is >= 53 and <= 62;
    public bool IsBaseBabidi() => MapId is MapNames.CONG_PHI_THUYEN or MapNames.PHONG_CHO or MapNames.CUA_AI_1 or MapNames.CUA_AI_3 or MapNames.PHONG_CHI_HUY;
    public bool IsTreasure() => MapId is MapNames.DONG_HAI_TAC or MapNames.CANG_HAI_TAC or MapNames.HANG_BACH_TUOC or MapNames.DONG_KHO_BAU;
    public bool IsClanTerritory() => MapId == MapNames.LANH_DIA_BANG_HOI;
    public bool IsBlackDragonBall() => MapId is MapNames.HANH_TINH_M_2 or MapNames.HANH_TINH_POLARIS
        or MapNames.HANH_TINH_CRETACEOUS or MapNames.HANH_TINH_MONMAASU;
    public bool IsNguHanhSon() => MapId is MapNames.NGU_HANH_SON or MapNames.NGU_HANH_SON_2 or MapNames.NGU_HANH_SON_3;
    public bool IsDauTruong() => MapId == MapNames.DAU_TRUONG;
    public bool IsMapSpecial() => IsBarrack() || IsBaseBabidi() || IsTreasure() || IsClanTerritory()
        || IsBlackDragonBall() || IsNguHanhSon() || IsDauTruong();
    public bool IsCold() => MapId is >= 105 and <= 110;
    public bool IsNappa() => MapId is >= 63 and <= 77 or >= 79 and <= 83;
    public bool IsMapTet() => MapId is >= 168 and <= 170;
    public bool IsMapPet() => MapId == 155;
    public bool IsMapThoiKhong() => MapId is >= 160 and <= 163;
    public bool IsFuture() => MapId is 102 or 92 or 93 or 94 or 96 or 97 or 98 or 99 or 100 or 103;
    public bool IsMapDeTu() => MapId is 178 or 179 or 180;
    public bool IsMapPorata2() => MapId is 156 or 157 or 158;
    public bool IsMapSingle() => MapId is 21 or 22 or 23 or 39 or 40 or 41 or 45 or 46 or 47 or 48 or 49 or 50 or 111 or 154;
    public bool IsCantChangeZone() => IsMapSingle() || IsBarrack() || IsBaseBabidi() || IsTreasure() || IsClanTerritory() || IsDauTruong() || MapId is 126 or 127;
    public bool IsUnableToTeleport() => IsMapSingle() || IsBarrack() || IsBaseBabidi() || IsTreasure() || IsClanTerritory() || IsBlackDragonBall() || IsDauTruong();
    public bool IsCantGoBack() => IsBarrack() || IsBaseBabidi() || IsTreasure() || IsClanTerritory() || IsDauTruong();
    public bool IsCantOffline() => IsBarrack() || IsBaseBabidi() || IsTreasure() || IsClanTerritory() || IsBlackDragonBall() || IsNguHanhSon() || IsDauTruong();

    private const int TileTop = 2;
    private const int TileBridge = 1024;
    private readonly object _tileLock = new();
    private bool _tileLoaded;
    private int[] _maps = Array.Empty<int>();
    private int[] _types = Array.Empty<int>();
    private bool[] _blocks = Array.Empty<bool>();
    [JsonIgnore] public int Tmw { get; private set; }
    [JsonIgnore] public int Tmh { get; private set; }
    [JsonIgnore] public int Width => Tmw * 24;
    [JsonIgnore] public int Height => Tmh * 24;

    private void EnsureTileData()
    {
        if (_tileLoaded)
        {
            return;
        }
        lock (_tileLock)
        {
            if (_tileLoaded)
            {
                return;
            }
            _tileLoaded = true;
            try
            {
                string root = Path.Combine(ServerPaths.ResourcesDirectory, "map");
                string mapPath = Path.Combine(root, MapId.ToString());
                if (File.Exists(mapPath))
                {
                    byte[] data = File.ReadAllBytes(mapPath);
                    if (data.Length >= 2)
                    {
                        Tmw = data[0];
                        Tmh = data[1];
                        int count = data.Length - 2;
                        _maps = new int[count];
                        _types = new int[count];
                        _blocks = new bool[count];
                        for (int i = 0; i < count; i++)
                        {
                            _maps[i] = data[i + 2];
                        }
                        LoadTileTypes();
                    }
                }
                string blockPath = Path.Combine(root, "block", MapId.ToString());
                if (File.Exists(blockPath) && _blocks.Length > 0)
                {
                    byte[] blockData = File.ReadAllBytes(blockPath);
                    int count = Math.Min(blockData.Length, _blocks.Length);
                    for (int i = 0; i < count; i++)
                    {
                        _blocks[i] = blockData[i] == 1;
                    }
                }
            }
            catch
            {
                // Nếu tài nguyên bản đồ lỗi, giữ dữ liệu tile rỗng để các hàm va chạm tự bỏ qua
            }
        }
    }

    private void LoadTileTypes()
    {
        if (TileId == 0 || !TileSetStore.HasData)
        {
            return;
        }
        int index = TileId - 1;
        var tileIndex = TileSetStore.TileIndex;
        var tileType = TileSetStore.TileType;
        if (index < 0 || index >= tileIndex.Length || index >= tileType.Length)
        {
            return;
        }
        int[][] indexGroup = tileIndex[index];
        int[] typeGroup = tileType[index];
        int groupLength = Math.Min(indexGroup.Length, typeGroup.Length);
        int lent = Math.Min(Tmw * Tmh, _maps.Length);
        for (int i = 0; i < lent; i++)
        {
            int tile = _maps[i];
            int type = 0;
            for (int j = 0; j < groupLength; j++)
            {
                int[] mapIds = indexGroup[j];
                for (int k = 0; k < mapIds.Length; k++)
                {
                    if (tile == mapIds[k])
                    {
                        type |= typeGroup[j];
                        break;
                    }
                }
            }
            _types[i] = type;
        }
    }

    public int TileAtPixel(short px, short py)
    {
        EnsureTileData();
        if (px < 0 || py < 0 || Tmw <= 0)
        {
            return 1000;
        }
        int index = (py / 24) * Tmw + px / 24;
        if (index < 0 || index >= _maps.Length)
        {
            return 1000;
        }
        return _maps[index];
    }

    public int TileTypeAtPixel(short px, short py)
    {
        EnsureTileData();
        if (px < 0 || py < 0 || Tmw <= 0)
        {
            return 1000;
        }
        int index = (py / 24) * Tmw + px / 24;
        if (index < 0 || index >= _types.Length)
        {
            return 1000;
        }
        return _types[index];
    }

    public bool CheckBlock(short px, short py)
    {
        EnsureTileData();
        if (px < 0 || py < 0 || Tmw <= 0)
        {
            return false;
        }
        int index = (py / 24) * Tmw + px / 24;
        if (index < 0 || index >= _blocks.Length)
        {
            return false;
        }
        return _blocks[index];
    }

    /// <summary>Tìm tọa độ Y của mặt đất tại cột X (khuôn mẫu TMap.collisionLand).</summary>
    public short CollisionLand(short x, short y)
    {
        EnsureTileData();
        if (Tmw <= 0)
        {
            return y;
        }
        y = (short)(y / 24 * 24);
        int guard = 0;
        while (true)
        {
            int type = TileTypeAtPixel(x, y);
            if (((type & TileTop) == TileTop || (type & TileBridge) == TileBridge) && !CheckBlock(x, y))
            {
                return y;
            }
            y += 24;
            if (y >= Width || ++guard > 10000)
            {
                return 24;
            }
        }
    }

    public Waypoint? FindWaypoint(short x, short y)
    {
        foreach (var waypoint in Waypoints)
        {
            if (x >= waypoint.MinX && x <= waypoint.MaxX && y >= waypoint.MinY && y <= waypoint.MaxY)
            {
                return waypoint;
            }
        }
        return null;
    }

    public Waypoint? GetWaypointByNextId(int nextId)
    {
        foreach (var waypoint in Waypoints)
        {
            if (waypoint.Next == nextId)
            {
                return waypoint;
            }
        }
        return null;
    }

    /// <summary>Xóa bộ đệm tile/va chạm để lần truy cập sau đọc lại tệp map và block từ đĩa.</summary>
    public void ResetTileCache()
    {
        lock (_tileLock)
        {
            _tileLoaded = false;
            _maps = Array.Empty<int>();
            _types = Array.Empty<int>();
            _blocks = Array.Empty<bool>();
            Tmw = 0;
            Tmh = 0;
        }
    }

    /// <summary>Cập nhật nội dung bản đồ tại chỗ để các zone đang giữ tham chiếu TMap thấy dữ liệu mới.</summary>
    public void CopyFrom(TMap other)
    {
        lock (_tileLock)
        {
            MapId = other.MapId;
            Name = other.Name;
            Planet = other.Planet;
            TileId = other.TileId;
            BgId = other.BgId;
            TypeMap = other.TypeMap;
            BgType = other.BgType;
            ZoneNumber = other.ZoneNumber;
            Teleport = other.Teleport;
            IsDoubleMap = other.IsDoubleMap;
            MaxPlayersPerZone = other.MaxPlayersPerZone;
            Waypoints = other.Waypoints;
            Mobs = other.Mobs;
            Npcs = other.Npcs;
            BgItems = other.BgItems;
            Effects = other.Effects;
            _tileLoaded = false;
            _maps = Array.Empty<int>();
            _types = Array.Empty<int>();
            _blocks = Array.Empty<bool>();
            Tmw = 0;
            Tmh = 0;
        }
    }
}

public sealed class ImageInfo
{
    public int Id { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }
}

public sealed class Frame
{
    public short[] Dx { get; set; } = Array.Empty<short>();
    public short[] Dy { get; set; } = Array.Empty<short>();
    public sbyte[] IdImg { get; set; } = Array.Empty<sbyte>();
}

public sealed class MobTemplate
{
    public byte MobTemplateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte Level { get; set; }
    public long Hp { get; set; }
    public byte RangeMove { get; set; }
    public byte Type { get; set; }
    public byte Speed { get; set; }
    public byte DartType { get; set; }
    public byte New1 { get; set; }
    public List<ImageInfo> Images { get; set; } = new();
    public List<Frame> Frames { get; set; } = new();
    public short[] Run { get; set; } = Array.Empty<short>();
    public sbyte[][] FrameBoss { get; set; } = Array.Empty<sbyte[]>();
    public byte[] Data { get; private set; } = Array.Empty<byte>();
    public byte[]? DataBoss { get; private set; }

    public void BuildTemplateData()
    {
        if (Images.Count == 0)
        {
            return;
        }
        using (var stream = new MemoryStream())
        {
            using (var writer = new FastDataOutputStream(stream, leaveOpen: true))
            {
                writer.WriteByte(Images.Count);
                foreach (var image in Images)
                {
                    writer.WriteByte(image.Id);
                    if (New1 == 0 || New1 == 1)
                    {
                        writer.WriteByte(image.X);
                        writer.WriteByte(image.Y);
                    }
                    else
                    {
                        writer.WriteShort(image.X);
                        writer.WriteShort(image.Y);
                    }
                    writer.WriteByte(image.W);
                    writer.WriteByte(image.H);
                }
                writer.WriteShort(Frames.Count);
                foreach (var frame in Frames)
                {
                    int count = Math.Min(frame.Dx.Length, Math.Min(frame.Dy.Length, frame.IdImg.Length));
                    writer.WriteByte(count);
                    for (int i = 0; i < count; i++)
                    {
                        writer.WriteShort(frame.Dx[i]);
                        writer.WriteShort(frame.Dy[i]);
                        writer.WriteByte(frame.IdImg[i]);
                    }
                }
                writer.WriteShort(Run.Length);
                foreach (short value in Run)
                {
                    writer.WriteShort(value);
                }
                writer.Flush();
            }
            Data = stream.ToArray();
        }
        if (FrameBoss.Length == 0)
        {
            DataBoss = null;
            return;
        }
        using var bossStream = new MemoryStream();
        using (var bossWriter = new FastDataOutputStream(bossStream, leaveOpen: true))
        {
            bossWriter.WriteByte(FrameBoss.Length);
            foreach (var frame in FrameBoss)
            {
                bossWriter.WriteByte(frame.Length);
                foreach (sbyte value in frame)
                {
                    bossWriter.WriteByte(value);
                }
            }
            bossWriter.Flush();
        }
        DataBoss = bossStream.ToArray();
    }
}

public sealed class NpcTemplate
{
    public int NpcTemplateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public short HeadId { get; set; }
    public short BodyId { get; set; }
    public short LegId { get; set; }
    public short AvatarId { get; set; }
    public string[][] Menu { get; set; } = Array.Empty<string[]>();
}

public sealed class PartImage
{
    public short Id { get; set; }
    public sbyte Dx { get; set; }
    public sbyte Dy { get; set; }
}

public sealed class Part
{
    public sbyte Type { get; set; }
    public PartImage[] Pi { get; set; } = Array.Empty<PartImage>();

    public Part()
    {
        Pi = CreateImages(0);
    }

    public Part(sbyte type)
    {
        Type = type;
        Pi = CreateImages(type);
    }

    private static PartImage[] CreateImages(int type)
    {
        int length = type switch
        {
            0 => 3,
            1 => 17,
            2 => 14,
            3 => 2,
            _ => 5
        };
        return Enumerable.Range(0, length).Select(_ => new PartImage()).ToArray();
    }
}

public sealed class EffectInfoPaint
{
    public short IdImg { get; set; }
    public sbyte Dx { get; set; }
    public sbyte Dy { get; set; }
}

public sealed class EffectCharPaint
{
    public short IdEf { get; set; }
    public EffectInfoPaint[] ArrEfInfo { get; set; } = Array.Empty<EffectInfoPaint>();
}

public sealed class DartInfo
{
    public short Id { get; set; }
    public short NUpdate { get; set; }
    public short Va { get; set; }
    public short XdPercent { get; set; }
    public short[] Tail { get; set; } = Array.Empty<short>();
    public short[] TailBorder { get; set; } = Array.Empty<short>();
    public short[] Xd1 { get; set; } = Array.Empty<short>();
    public short[] Xd2 { get; set; } = Array.Empty<short>();
    public short[][] Head { get; set; } = Array.Empty<short[]>();
    public short[][] HeadBorder { get; set; } = Array.Empty<short[]>();
}

public sealed class ArrowPaint
{
    public short Id { get; set; }
    public short[] ImgId { get; set; } = new short[3];
}

public sealed class SkillInfoPaint
{
    public sbyte Status { get; set; }
    public short EffS0Id { get; set; }
    public short E0Dx { get; set; }
    public short E0Dy { get; set; }
    public short EffS1Id { get; set; }
    public short E1Dx { get; set; }
    public short E1Dy { get; set; }
    public short EffS2Id { get; set; }
    public short E2Dx { get; set; }
    public short E2Dy { get; set; }
    public short ArrowId { get; set; }
    public short ADx { get; set; }
    public short ADy { get; set; }
}

public sealed class SkillPaint
{
    public short Id { get; set; }
    public short EffectHappenOnMob { get; set; }
    public byte NumEff { get; set; }
    public SkillInfoPaint[] SkillStand { get; set; } = Array.Empty<SkillInfoPaint>();
    public SkillInfoPaint[] SkillFly { get; set; } = Array.Empty<SkillInfoPaint>();
}

public sealed class TaskTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string[] SubNames { get; set; } = Array.Empty<string>();
    public int[] Counts { get; set; } = Array.Empty<int>();
    public int[][] Npcs { get; set; } = Array.Empty<int[]>();
    public int[][] Maps { get; set; } = Array.Empty<int[]>();
    public string[][] Contents { get; set; } = Array.Empty<string[]>();
    public long RewardPower { get; set; }
    public long RewardPotential { get; set; }
    public int RewardGold { get; set; }
    public int RewardGem { get; set; }
    public int RewardGemLock { get; set; }
}

public sealed class AchievementTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int MaxCount { get; set; }
    public string Reward { get; set; } = string.Empty;
}

public sealed class SpecialSkillTemplate
{
    public int Id { get; set; }
    public string Info { get; set; } = string.Empty;
    public short Icon { get; set; }
    public int Min { get; set; }
    public int Max { get; set; }
    public int Planet { get; set; }
}

public sealed class ClanImageInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public short[] ImageIds { get; set; } = Array.Empty<short>();
    public int Gold { get; set; }
    public int Gem { get; set; }
    public bool IsSale { get; set; }
}

public sealed class GameInfoModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public sealed class CollectionBookTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public short Icon { get; set; }
    public int Rank { get; set; }
    public int MaxAmount { get; set; }
    public int Type { get; set; }
    public int TemplateId { get; set; }
    public int Head { get; set; } = -1;
    public int Body { get; set; } = -1;
    public int Leg { get; set; } = -1;
    public int Bag { get; set; } = -1;
    public int Aura { get; set; } = -1;
    public List<ItemOption> Options { get; set; } = new();
}

public sealed class LuckyWheelTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }
    public int ItemId { get; set; }
    public int Quantity { get; set; }
    public double Rate { get; set; }
    public long Expire { get; set; }
}

public enum MobItemType
{
    None,
    Gold,
    Item,
    Equip,
    Gem,
    Card,
    Event
}
