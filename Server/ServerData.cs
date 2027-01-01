// ============================================================================
// Tệp: ServerData.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nạp và lưu giữ toàn bộ dữ liệu tĩnh của máy chủ trong bộ nhớ, đồng thời
//            đóng gói các gói tin bộ đệm (vật phẩm, kỹ năng, bản đồ, hiệu ứng...) và
//            tính phiên bản tài nguyên theo từng mức thu phóng.
// ============================================================================

using System.Text;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Server;

public sealed class ServerData
{
    public static ServerData? Current { get; private set; }

    public static readonly int[][] ArrHead =
    {
        new[] { 1324, 1345, 1346 },
        new[] { 1327, 1347, 1348 },
        new[] { 1330, 1349, 1350 },
        new[] { 1357, 1358, 1359 }
    };

    public List<ItemOptionTemplate> ItemOptionTemplates { get; private set; } = new();
    public Dictionary<short, ItemTemplate> ItemTemplates { get; private set; } = new();
    public List<ItemTemplate> SortedItemTemplates { get; private set; } = new();
    public List<SkillOptionTemplate> SkillOptionTemplates { get; private set; } = new();
    public List<NClass> Classes { get; private set; } = new();
    public Dictionary<int, TMap> Maps { get; private set; } = new();
    public List<TMap> SortedMaps { get; private set; } = new();
    public List<MobTemplate> MobTemplates { get; private set; } = new();
    public Dictionary<int, MobTemplate> MobTemplateById { get; private set; } = new();
    public List<NpcTemplate> NpcTemplates { get; private set; } = new();
    public List<Part> Parts { get; private set; } = new();
    public List<EffectCharPaint> Effects { get; private set; } = new();
    public List<DartInfo> Darts { get; private set; } = new();
    public List<ArrowPaint> Arrows { get; private set; } = new();
    public List<SkillPaint> SkillPaints { get; private set; } = new();
    public List<int[]> SmallImages { get; private set; } = new();
    public List<long> Powers { get; private set; } = new();
    public List<TaskTemplate> TaskTemplates { get; private set; } = new();
    public List<AchievementTemplate> Achievements { get; private set; } = new();
    public List<SpecialSkillTemplate> SpecialSkills { get; private set; } = new();
    public List<ClanImageInfo> ClanImages { get; private set; } = new();
    public List<GameInfoModel> GameInfos { get; private set; } = new();
    public List<string> ValidDllNames { get; private set; } = new();
    public int[] IdHead { get; private set; } = Array.Empty<int>();
    public int[] IdAvatar { get; private set; } = Array.Empty<int>();

    public byte[][] CacheItem { get; } = new byte[3][];
    public byte[] CacheMap { get; private set; } = Array.Empty<byte>();
    public byte[] CacheSkillTemplate { get; private set; } = Array.Empty<byte>();
    public byte[] CacheDart { get; private set; } = Array.Empty<byte>();
    public byte[] CacheArrow { get; private set; } = Array.Empty<byte>();
    public byte[] CacheEffect { get; private set; } = Array.Empty<byte>();
    public byte[] CacheImage { get; private set; } = Array.Empty<byte>();
    public byte[] CachePart { get; private set; } = Array.Empty<byte>();
    public byte[] CacheSkill { get; private set; } = Array.Empty<byte>();
    public byte[] SmallVersionData { get; private set; } = Array.Empty<byte>();
    public byte[] BackgroundVersionData { get; private set; } = Array.Empty<byte>();
    public byte[][] SmallVersions { get; private set; } = { Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<byte>() };
    public byte[][] BackgroundVersions { get; private set; } = { Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<byte>() };
    public int[] ResVersions { get; private set; } = new int[4];
    public long PartSum { get; private set; }
    public long ItemSum { get; private set; }

    public ServerConfig Config { get; }

    private ServerData(ServerConfig config)
    {
        Config = config;
    }

    public static ServerData Load(ServerConfig config)
    {
        var data = new ServerData(config);
        var repository = new GameDataRepository();
        data.ItemOptionTemplates = repository.LoadItemOptionTemplates();
        data.SortedItemTemplates = repository.LoadItemTemplates();
        data.ItemTemplates = new Dictionary<short, ItemTemplate>();
        foreach (var template in data.SortedItemTemplates)
        {
            data.ItemTemplates[template.Id] = template;
        }
        data.SkillOptionTemplates = repository.LoadSkillOptionTemplates();
        data.Classes = repository.LoadClasses();
        data.SortedMaps = repository.LoadMaps();
        data.Maps = new Dictionary<int, TMap>();
        foreach (var map in data.SortedMaps)
        {
            data.Maps[map.MapId] = map;
        }
        data.MobTemplates = repository.LoadMobTemplates();
        data.MobTemplateById = new Dictionary<int, MobTemplate>();
        foreach (var mob in data.MobTemplates)
        {
            data.MobTemplateById[mob.MobTemplateId] = mob;
        }
        data.NpcTemplates = repository.LoadNpcTemplates();
        data.Parts = repository.LoadParts();
        data.Effects = repository.LoadEffects();
        data.Darts = repository.LoadDarts();
        data.Arrows = repository.LoadArrows();
        data.SkillPaints = repository.LoadSkillPaints();
        data.SmallImages = repository.LoadSmallImages();
        data.Powers = repository.LoadPowers();
        data.TaskTemplates = repository.LoadTaskTemplates();
        data.Achievements = repository.LoadAchievementTemplates();
        data.SpecialSkills = repository.LoadSpecialSkills();
        data.ClanImages = repository.LoadClanImages();
        data.GameInfos = repository.LoadGameInfos();
        try
        {
            TileSetStore.LoadFromJson(repository.LoadOtherValue("tile_set"));
        }
        catch (Exception ex)
        {
            Log.Warn($"Không đọc được cấu hình tile_set: {ex.Message}");
        }
        try
        {
            var (heads, avatars) = repository.LoadAvatarConfig();
            data.IdHead = heads.ToArray();
            data.IdAvatar = avatars.ToArray();
        }
        catch (Exception ex)
        {
            Log.Warn($"Không đọc được cấu hình avatar: {ex.Message}");
        }
        if (data.IdHead.Length == 0)
        {
            var fallback = new List<int>();
            foreach (var arrHead in ArrHead)
            {
                fallback.AddRange(arrHead);
            }
            data.IdHead = fallback.ToArray();
            data.IdAvatar = fallback.ToArray();
        }
        try
        {
            data.ValidDllNames = new SecurityRepository().FindValidDllNames();
        }
        catch (Exception ex)
        {
            Log.Warn($"Không đọc được danh sách DLL hợp lệ: {ex.Message}");
        }

        data.BuildCaches();
        data.InitVersions();
        Current = data;
        return data;
    }

    public ItemTemplate? GetItemTemplate(int id) =>
        ItemTemplates.TryGetValue((short)id, out var template) ? template : null;

    public TMap? GetMap(int id) => Maps.TryGetValue(id, out var map) ? map : null;

    /// <summary>Tải lại bản đồ, mẫu quái/NPC và tile_set từ MySQL mà không cần khởi động lại máy chủ.</summary>
    public bool ReloadMaps(out string message)
    {
        var repository = new GameDataRepository();
        List<TMap> loadedMaps;
        List<MobTemplate> mobTemplates;
        List<NpcTemplate> npcTemplates;
        try
        {
            loadedMaps = repository.LoadMaps();
            mobTemplates = repository.LoadMobTemplates();
            npcTemplates = repository.LoadNpcTemplates();
            try
            {
                TileSetStore.LoadFromJson(repository.LoadOtherValue("tile_set"));
            }
            catch (Exception ex)
            {
                Log.Warn($"Không đọc được cấu hình tile_set: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            message = $"Không tải lại được bản đồ từ MySQL: {ex.Message}";
            return false;
        }

        int updated = 0;
        int added = 0;
        var previousMaps = Maps;
        var newMaps = new Dictionary<int, TMap>(loadedMaps.Count);
        var sortedMaps = new List<TMap>(loadedMaps.Count);
        foreach (var map in loadedMaps)
        {
            if (previousMaps.TryGetValue(map.MapId, out var existing))
            {
                existing.CopyFrom(map);
                newMaps[map.MapId] = existing;
                sortedMaps.Add(existing);
                updated++;
            }
            else
            {
                newMaps[map.MapId] = map;
                sortedMaps.Add(map);
                added++;
            }
        }
        int removed = 0;
        foreach (var pair in previousMaps)
        {
            if (!newMaps.ContainsKey(pair.Key))
            {
                pair.Value.ResetTileCache();
                removed++;
            }
        }

        SortedMaps = sortedMaps;
        Maps = newMaps;
        MobTemplates = mobTemplates;
        MobTemplateById = new Dictionary<int, MobTemplate>(mobTemplates.Count);
        foreach (var mob in mobTemplates)
        {
            MobTemplateById[mob.MobTemplateId] = mob;
        }
        NpcTemplates = npcTemplates;
        CacheMap = BuildCacheMap();
        message = $"Đã tải lại {loadedMaps.Count} bản đồ ({updated} cập nhật, {added} mới, {removed} gỡ khỏi DB), "
            + $"{mobTemplates.Count} mẫu quái, {npcTemplates.Count} mẫu NPC.";
        return true;
    }

    public MobTemplate? GetMobTemplate(int id) =>
        MobTemplateById.TryGetValue(id, out var mob) ? mob : null;

    public Skill? FindSkill(int classId, int templateId, int level)
    {
        if (classId < 0 || classId >= Classes.Count)
        {
            return null;
        }
        foreach (var template in Classes[classId].SkillTemplates)
        {
            if (template.Id == templateId)
            {
                return template.FindSkill(level);
            }
        }
        return null;
    }

    private void BuildCaches()
    {
        for (int type = 0; type < 3; type++)
        {
            CacheItem[type] = BuildCacheItem(type);
        }
        CacheMap = BuildCacheMap();
        CacheSkillTemplate = BuildCacheSkillTemplate();
        CacheDart = BuildCacheDart();
        CacheArrow = BuildCacheArrow();
        CacheEffect = BuildCacheEffect();
        CacheImage = BuildCacheImage();
        CachePart = BuildCachePart();
        CacheSkill = BuildCacheSkill();
    }

    private byte[] BuildCacheItem(int type)
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        byte newVItem = (byte)Math.Abs(ItemOptionTemplates.Count + ItemTemplates.Count + Config.Versions.ItemVersion + ArrHead.Length);
        writer.WriteByte(newVItem);
        writer.WriteByte(type);
        if (type == 0)
        {
            writer.WriteShort(ItemOptionTemplates.Count);
            foreach (var option in ItemOptionTemplates)
            {
                writer.WriteShort(option.Id);
                writer.WriteUTF(option.Name);
                writer.WriteByte(option.Type);
            }
        }
        else if (type == 1)
        {
            const int split = 800;
            writer.WriteShort(split);
            for (int i = 0; i < split; i++)
            {
                WriteItemTemplate(writer, SortedItemTemplates[i]);
            }
        }
        else
        {
            const int split = 800;
            writer.WriteShort(split);
            writer.WriteShort(SortedItemTemplates.Count);
            for (int i = split; i < SortedItemTemplates.Count; i++)
            {
                WriteItemTemplate(writer, SortedItemTemplates[i]);
            }
        }
        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteItemTemplate(FastDataOutputStream writer, ItemTemplate template)
    {
        writer.WriteShort(template.Id);
        writer.WriteByte(template.Type);
        writer.WriteByte(template.Gender);
        writer.WriteUTF(template.Name);
        writer.WriteUTF(template.Description);
        writer.WriteByte(template.Level);
        writer.WriteInt((int)template.Require);
        writer.WriteShort(template.IconId);
        writer.WriteShort(template.Part);
        writer.WriteBoolean(template.IsUpToUpFlag);
    }

    private byte[] BuildCacheMap()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteByte(Config.Versions.MapVersion);
        writer.Write(BuildTMapData());
        writer.Write(BuildNpcData());
        writer.Write(BuildMobData());
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildTMapData()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(SortedMaps.Count);
        foreach (var map in SortedMaps)
        {
            writer.WriteUTF(map.Name);
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildNpcData()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteByte(NpcTemplates.Count);
        foreach (var npc in NpcTemplates)
        {
            writer.WriteUTF(npc.Name);
            writer.WriteShort(npc.HeadId);
            writer.WriteShort(npc.BodyId);
            writer.WriteShort(npc.LegId);
            writer.WriteByte(npc.Menu.Length);
            foreach (var group in npc.Menu)
            {
                writer.WriteByte(group.Length);
                foreach (var option in group)
                {
                    writer.WriteUTF(option);
                }
            }
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildMobData()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteByte(MobTemplates.Count);
        foreach (var mob in MobTemplates)
        {
            writer.WriteByte(mob.MobTemplateId);
            writer.WriteByte(mob.Type);
            writer.WriteUTF(mob.Name);
            writer.WriteLong(mob.Hp);
            writer.WriteByte(mob.RangeMove);
            writer.WriteByte(mob.Speed);
            writer.WriteByte(mob.DartType);
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildCacheSkillTemplate()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteByte(Config.Versions.SkillVersion);
        writer.WriteByte(SkillOptionTemplates.Count);
        foreach (var option in SkillOptionTemplates)
        {
            writer.WriteUTF(option.Name);
        }
        writer.WriteByte(Classes.Count);
        foreach (var nClass in Classes)
        {
            writer.WriteUTF(nClass.Name);
            writer.WriteByte(nClass.SkillTemplates.Count);
            foreach (var template in nClass.SkillTemplates)
            {
                writer.WriteByte(template.Id);
                writer.WriteUTF(template.Name);
                writer.WriteByte(template.MaxPoint);
                writer.WriteByte(template.ManaUseType);
                writer.WriteByte(template.Type);
                writer.WriteShort(template.Icon);
                writer.WriteUTF(template.DamInfo);
                writer.WriteUTF(template.Description);
                writer.WriteByte(template.Skills.Count);
                foreach (var skill in template.Skills)
                {
                    writer.WriteShort(skill.Id);
                    writer.WriteByte(skill.Point);
                    writer.WriteLong(skill.PowerRequire);
                    writer.WriteShort(skill.ManaUse);
                    writer.WriteInt(skill.CoolDown);
                    writer.WriteShort(skill.Dx);
                    writer.WriteShort(skill.Dy);
                    writer.WriteByte(skill.MaxFight);
                    writer.WriteShort(skill.Damage);
                    writer.WriteShort(skill.Price);
                    writer.WriteUTF(skill.MoreInfo);
                }
            }
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildCacheDart()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(Darts.Count);
        foreach (var dart in Darts)
        {
            writer.WriteShort(dart.Id);
            writer.WriteShort(dart.NUpdate);
            writer.WriteShort(dart.Va);
            writer.WriteShort(dart.XdPercent);
            WriteShortArray(writer, dart.Tail);
            WriteShortArray(writer, dart.TailBorder);
            WriteShortArray(writer, dart.Xd1);
            WriteShortArray(writer, dart.Xd2);
            WriteShortMatrix(writer, dart.Head);
            WriteShortMatrix(writer, dart.HeadBorder);
        }
        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteShortArray(FastDataOutputStream writer, short[] values)
    {
        writer.WriteShort(values.Length);
        foreach (short value in values)
        {
            writer.WriteShort(value);
        }
    }

    private static void WriteShortMatrix(FastDataOutputStream writer, short[][] rows)
    {
        writer.WriteShort(rows.Length);
        foreach (var row in rows)
        {
            WriteShortArray(writer, row);
        }
    }

    private byte[] BuildCacheArrow()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(Arrows.Count);
        foreach (var arrow in Arrows)
        {
            writer.WriteShort(arrow.Id);
            writer.WriteShort(arrow.ImgId[0]);
            writer.WriteShort(arrow.ImgId[1]);
            writer.WriteShort(arrow.ImgId[2]);
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildCacheEffect()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(Effects.Count);
        foreach (var effect in Effects)
        {
            writer.WriteShort(effect.IdEf);
            writer.WriteByte(effect.ArrEfInfo.Length);
            foreach (var info in effect.ArrEfInfo)
            {
                writer.WriteShort(info.IdImg);
                writer.WriteByte(info.Dx);
                writer.WriteByte(info.Dy);
            }
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildCacheImage()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(SmallImages.Count);
        foreach (var image in SmallImages)
        {
            writer.WriteByte(image[0]);
            writer.WriteShort(image[1]);
            writer.WriteShort(image[2]);
            writer.WriteShort(image[3]);
            writer.WriteShort(image[4]);
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildCachePart()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(Parts.Count);
        foreach (var part in Parts)
        {
            writer.WriteByte(part.Type);
            foreach (var image in part.Pi)
            {
                writer.WriteShort(image.Id);
                writer.WriteByte(image.Dx);
                writer.WriteByte(image.Dy);
            }
        }
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] BuildCacheSkill()
    {
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(SkillPaints.Count);
        foreach (var paint in SkillPaints)
        {
            writer.WriteShort(paint.Id);
            writer.WriteShort(paint.EffectHappenOnMob);
            writer.WriteByte(paint.NumEff);
            writer.WriteByte(paint.SkillStand.Length);
            foreach (var info in paint.SkillStand)
            {
                WriteSkillInfoPaint(writer, info);
            }
            writer.WriteByte(paint.SkillFly.Length);
            foreach (var info in paint.SkillFly)
            {
                WriteSkillInfoPaint(writer, info);
            }
        }
        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteSkillInfoPaint(FastDataOutputStream writer, SkillInfoPaint info)
    {
        writer.WriteByte(info.Status);
        writer.WriteShort(info.EffS0Id);
        writer.WriteShort(info.E0Dx);
        writer.WriteShort(info.E0Dy);
        writer.WriteShort(info.EffS1Id);
        writer.WriteShort(info.E1Dx);
        writer.WriteShort(info.E1Dy);
        writer.WriteShort(info.EffS2Id);
        writer.WriteShort(info.E2Dx);
        writer.WriteShort(info.E2Dy);
        writer.WriteShort(info.ArrowId);
        writer.WriteShort(info.ADx);
        writer.WriteShort(info.ADy);
    }

    private void InitVersions()
    {
        string imageRoot = Path.Combine(ServerPaths.ResourcesDirectory, "image");
        for (int zoom = 1; zoom <= 4; zoom++)
        {
            SmallVersions[zoom - 1] = BuildFileSizeVersion(Path.Combine(imageRoot, zoom.ToString(), "small"), "Small");
            string backgroundFolder = Config.Game.Features.ModeMapNoel
                ? "background_noel"
                : Config.Game.Features.ModeMapTet ? "background_newyear" : "background";
            BackgroundVersions[zoom - 1] = BuildMergedFileSizeVersion(
                Path.Combine(imageRoot, zoom.ToString(), backgroundFolder),
                Path.Combine(imageRoot, zoom.ToString(), "background"),
                string.Empty);
            string dataFolder = Path.Combine(ServerPaths.ResourcesDirectory, "data", zoom.ToString());
            ResVersions[zoom - 1] = (int)GetFolderSize(dataFolder);
        }
        SmallVersionData = PackSmallVersion(SmallVersions);
        BackgroundVersionData = PackSmallVersion(BackgroundVersions);
        PartSum = ComputeTableChecksum("nr_part");
        ItemSum = ComputeTableChecksum("nr_item") + ComputeTableChecksum("nr_item_option_template");
    }

    private static byte[] BuildFileSizeVersion(string folder, string prefix)
    {
        var entries = new Dictionary<int, string>();
        CollectFileSizeEntries(entries, folder, prefix);
        return PackFileSizeEntries(entries);
    }

    private static byte[] BuildMergedFileSizeVersion(string primaryFolder, string fallbackFolder, string prefix)
    {
        var entries = new Dictionary<int, string>();
        CollectFileSizeEntries(entries, fallbackFolder, prefix);
        CollectFileSizeEntries(entries, primaryFolder, prefix);
        return PackFileSizeEntries(entries);
    }

    private static void CollectFileSizeEntries(Dictionary<int, string> entries, string folder, string prefix)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }
        foreach (var file in Directory.GetFiles(folder, "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            if (!string.IsNullOrEmpty(prefix) && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                name = name[prefix.Length..];
            }
            if (int.TryParse(name, out int id))
            {
                entries[id] = file;
            }
        }
    }

    private static byte[] PackFileSizeEntries(Dictionary<int, string> entries)
    {
        if (entries.Count == 0)
        {
            return Array.Empty<byte>();
        }
        int max = entries.Keys.Max();
        var version = new byte[max + 1];
        foreach (var entry in entries)
        {
            version[entry.Key] = (byte)(new FileInfo(entry.Value).Length % 127);
        }
        return version;
    }

    private static byte[] PackSmallVersion(byte[][] versions)
    {
        int zoomIndex = 0;
        int maxLength = 0;
        for (int i = 0; i < versions.Length; i++)
        {
            if (versions[i].Length > maxLength)
            {
                maxLength = versions[i].Length;
                zoomIndex = i;
            }
        }
        if (versions[zoomIndex].Length == 0)
        {
            return Array.Empty<byte>();
        }
        using var stream = new MemoryStream();
        using var writer = new FastDataOutputStream(stream, leaveOpen: true);
        writer.WriteShort(versions[zoomIndex].Length);
        writer.Write(versions[zoomIndex]);
        writer.Flush();
        return stream.ToArray();
    }

    private static long GetFolderSize(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return 0;
        }
        long total = 0;
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            total += new FileInfo(file).Length;
        }
        return total;
    }

    private static long ComputeTableChecksum(string table)
    {
        try
        {
            var row = Database.Database.QueryFirst($"CHECKSUM TABLE `{table}`");
            if (row is not null && row.Values.FirstOrDefault() is not null)
            {
                return Convert.ToInt64(row.Values.First());
            }
        }
        catch (Exception)
        {
            // Bỏ qua lỗi checksum
        }
        return 0;
    }

    public byte[]? LoadImageFile(int zoomLevel, string relativePath)
    {
        string path = Path.Combine(ServerPaths.ResourcesDirectory, "image", zoomLevel.ToString(), relativePath);
        if (!File.Exists(path))
        {
            return null;
        }
        return File.ReadAllBytes(path);
    }

    public string GetBackgroundFolder()
    {
        if (Config.Game.Features.ModeMapNoel)
        {
            return "background_noel";
        }
        if (Config.Game.Features.ModeMapTet)
        {
            return "background_newyear";
        }
        return "background";
    }
}
