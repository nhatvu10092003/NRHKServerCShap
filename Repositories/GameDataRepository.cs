// ============================================================================
// Tệp: GameDataRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nạp toàn bộ dữ liệu tĩnh của game từ cơ sở dữ liệu (vật phẩm, kỹ năng,
//            bản đồ, quái, NPC, hiệu ứng, hình ảnh, nhiệm vụ, thành tựu...) vào bộ nhớ.
// ============================================================================

using System.Globalization;
using System.Text.Json;
using NgocRongHoanKy.Database;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Repositories;

public sealed class GameDataRepository
{
    public List<ItemOptionTemplate> LoadItemOptionTemplates()
    {
        var byId = new Dictionary<int, ItemOptionTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_item_option_template ORDER BY id"))
        {
            var template = new ItemOptionTemplate
            {
                Id = UserData.ToInt(row.GetValueOrDefault("id")),
                Name = UserData.ToStr(row.GetValueOrDefault("name")),
                Type = UserData.ToInt(row.GetValueOrDefault("type"))
            };
            byId[template.Id] = template;
        }
        foreach (var (id, name) in new TemplateResourceRepository().LoadItemOptionTemplates())
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }
            if (byId.TryGetValue(id, out var existing))
            {
                existing.Name = name;
            }
            else
            {
                byId[id] = new ItemOptionTemplate { Id = id, Name = name, Type = 0 };
            }
        }
        return byId.Values.OrderBy(template => template.Id).ToList();
    }

    public (List<int> Heads, List<int> Avatars) LoadAvatarConfig()
    {
        var heads = new List<int>();
        var avatars = new List<int>();
        var row = Database.Database.QueryFirst(
            "SELECT `value` FROM nr_others WHERE `key` = 'avatar' LIMIT 1");
        string? json = row is null ? null : row.GetValueOrDefault("value") as string;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in doc.RootElement.EnumerateArray())
                    {
                        if (el.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }
                        int head = el.TryGetProperty("head", out var headEl) ? ToInt(headEl) : 0;
                        int avatar = el.TryGetProperty("avatar", out var avatarEl) ? ToInt(avatarEl) : 0;
                        heads.Add(head);
                        avatars.Add(avatar);
                    }
                }
            }
            catch (JsonException)
            {
                // Bỏ qua cấu hình avatar không hợp lệ
            }
        }
        var positions = new Dictionary<int, int>();
        for (int i = 0; i < heads.Count; i++)
        {
            positions[heads[i]] = i;
        }
        foreach (var (head, avatar) in new TemplateResourceRepository().LoadHeadAvatars())
        {
            if (positions.TryGetValue(head, out int index))
            {
                avatars[index] = avatar;
            }
            else
            {
                positions[head] = heads.Count;
                heads.Add(head);
                avatars.Add(avatar);
            }
        }
        return (heads, avatars);
    }

    public List<ItemTemplate> LoadItemTemplates()
    {
        var result = new List<ItemTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_item ORDER BY id"))
        {
            var template = new ItemTemplate
            {
                Id = (short)UserData.ToInt(row.GetValueOrDefault("id")),
                Gender = UserData.ToInt(row.GetValueOrDefault("gender")),
                Type = UserData.ToInt(row.GetValueOrDefault("type")),
                Level = UserData.ToByte(row.GetValueOrDefault("level")),
                Name = UserData.ToStr(row.GetValueOrDefault("name")),
                MountId = UserData.ToInt(row.GetValueOrDefault("mount_id")),
                Description = UserData.ToStr(row.GetValueOrDefault("description")),
                Require = UserData.ToLong(row.GetValueOrDefault("require")),
                ResalePrice = UserData.ToInt(row.GetValueOrDefault("resale_price")),
                IconId = (short)UserData.ToInt(row.GetValueOrDefault("icon")),
                Part = (short)UserData.ToInt(row.GetValueOrDefault("part")),
                IsUpToUpFlag = UserData.ToBool(row.GetValueOrDefault("is_up_to_up")),
                Head = row.ContainsKey("head") ? UserData.ToInt(row["head"]) : -1,
                Body = row.ContainsKey("body") ? UserData.ToInt(row["body"]) : -1,
                Leg = row.ContainsKey("leg") ? UserData.ToInt(row["leg"]) : -1,
                Lock = UserData.ToBool(row.GetValueOrDefault("lock"))
            };
            string? optionsJson = row.GetValueOrDefault("options") as string;
            if (!string.IsNullOrWhiteSpace(optionsJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(optionsJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var el in doc.RootElement.EnumerateArray())
                        {
                            int id = GetInt(el, "id");
                            int param = GetInt(el, "param");
                            template.Options.Add(new ItemOption(id, param));
                        }
                    }
                }
                catch (JsonException)
                {
                    // Bỏ qua mẫu vật phẩm có JSON không hợp lệ
                }
            }
            result.Add(template);
        }
        var byId = new Dictionary<short, ItemTemplate>();
        foreach (var template in result)
        {
            byId[template.Id] = template;
        }
        foreach (var resourceTemplate in new TemplateResourceRepository().LoadItemTemplates())
        {
            if (byId.TryGetValue(resourceTemplate.Id, out var existing))
            {
                bool meaningful = !string.IsNullOrWhiteSpace(resourceTemplate.Name) || resourceTemplate.IconId > 0;
                if (!meaningful)
                {
                    continue;
                }
                existing.Type = resourceTemplate.Type;
                existing.Gender = resourceTemplate.Gender;
                existing.Name = resourceTemplate.Name;
                if (!string.IsNullOrWhiteSpace(resourceTemplate.Description))
                {
                    existing.Description = resourceTemplate.Description;
                }
                existing.IconId = resourceTemplate.IconId;
                existing.Part = resourceTemplate.Part;
                existing.IsUpToUpFlag = resourceTemplate.IsUpToUpFlag;
                existing.Require = resourceTemplate.Require;
                existing.BuyGem = resourceTemplate.BuyGem;
                existing.Head = resourceTemplate.Head;
                existing.Body = resourceTemplate.Body;
                existing.Leg = resourceTemplate.Leg;
            }
            else
            {
                byId[resourceTemplate.Id] = resourceTemplate;
            }
        }
        return byId.Values.OrderBy(template => template.Id).ToList();
    }

    public List<SkillOptionTemplate> LoadSkillOptionTemplates()
    {
        var result = new List<SkillOptionTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_skill_option_template ORDER BY id"))
        {
            result.Add(new SkillOptionTemplate
            {
                Id = UserData.ToInt(row.GetValueOrDefault("id")),
                Name = UserData.ToStr(row.GetValueOrDefault("name"))
            });
        }
        return result;
    }

    public List<NClass> LoadClasses()
    {
        var classNames = new[] { "Trái đất", "Namec", "Xayda", "Chưa xác định", "Chưa xác định", "Chưa xác định", "Chưa xác định" };
        var result = new List<NClass>();
        for (int classId = 0; classId < 7; classId++)
        {
            var nClass = new NClass { ClassId = classId, Name = classNames[classId] };
            var rows = Database.Database.Query("SELECT * FROM nr_skill WHERE `class` = @class", Database.Database.Param("@class", classId));
            foreach (var row in rows)
            {
                var template = new SkillTemplate
                {
                    Id = (byte)UserData.ToInt(row.GetValueOrDefault("skill_id")),
                    ClassId = classId,
                    Name = UserData.ToStr(row.GetValueOrDefault("name")),
                    MaxPoint = UserData.ToInt(row.GetValueOrDefault("max_point")),
                    Type = UserData.ToInt(row.GetValueOrDefault("type")),
                    Icon = (short)UserData.ToInt(row.GetValueOrDefault("icon")),
                    Description = UserData.ToStr(row.GetValueOrDefault("description")),
                    DamInfo = UserData.ToStr(row.GetValueOrDefault("info")),
                    ManaUseType = UserData.ToInt(row.GetValueOrDefault("mana_use_type"))
                };
                string? skillsJson = row.GetValueOrDefault("skills") as string;
                if (!string.IsNullOrWhiteSpace(skillsJson))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(skillsJson);
                        if (doc.RootElement.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var el in doc.RootElement.EnumerateArray())
                            {
                                var skill = new Skill
                                {
                                    Template = template,
                                    Id = (short)GetInt(el, "id"),
                                    Point = GetInt(el, "point"),
                                    CoolDown = GetInt(el, "cool_down"),
                                    PowerRequire = GetLong(el, "power_require"),
                                    MaxFight = GetInt(el, "max_fight"),
                                    ManaUse = GetInt(el, "mana_use"),
                                    Dx = GetInt(el, "dx"),
                                    Dy = GetInt(el, "dy"),
                                    Damage = (short)GetInt(el, "damage"),
                                    Price = (short)GetInt(el, "price"),
                                    MoreInfo = GetString(el, "more_info")
                                };
                                template.Skills.Add(skill);
                            }
                        }
                    }
                    catch (JsonException)
                    {
                        // Bỏ qua mẫu kỹ năng lỗi
                    }
                }
                nClass.SkillTemplates.Add(template);
            }
            result.Add(nClass);
        }
        foreach (var resourceTemplate in new TemplateResourceRepository().LoadSkillTemplates())
        {
            if (resourceTemplate.ClassId < 0 || resourceTemplate.ClassId >= result.Count)
            {
                continue;
            }
            var nClass = result[resourceTemplate.ClassId];
            var existing = nClass.SkillTemplates.FirstOrDefault(template =>
                template.Id == resourceTemplate.Id);
            if (existing is null)
            {
                nClass.SkillTemplates.Add(resourceTemplate);
                continue;
            }
            if (!string.IsNullOrWhiteSpace(resourceTemplate.Name))
            {
                existing.Name = resourceTemplate.Name;
            }
            existing.MaxPoint = resourceTemplate.MaxPoint;
            existing.ManaUseType = resourceTemplate.ManaUseType;
            existing.Type = resourceTemplate.Type;
            existing.Icon = resourceTemplate.Icon;
            if (!string.IsNullOrWhiteSpace(resourceTemplate.DamInfo))
            {
                existing.DamInfo = resourceTemplate.DamInfo;
            }
            if (resourceTemplate.Skills.Count > 0)
            {
                foreach (var skill in resourceTemplate.Skills)
                {
                    skill.Template = existing;
                }
                existing.Skills = resourceTemplate.Skills;
            }
        }
        foreach (var nClass in result)
        {
            nClass.SkillTemplates.Sort((left, right) => left.Id.CompareTo(right.Id));
        }
        return result;
    }

    public List<MobTemplate> LoadMobTemplates()
    {
        var result = new List<MobTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_mob_template ORDER BY id"))
        {
            var mob = new MobTemplate
            {
                MobTemplateId = (byte)UserData.ToInt(row.GetValueOrDefault("id")),
                Name = UserData.ToStr(row.GetValueOrDefault("name")),
                Level = UserData.ToByte(row.GetValueOrDefault("level")),
                Hp = UserData.ToLong(row.GetValueOrDefault("hp")),
                RangeMove = UserData.ToByte(row.GetValueOrDefault("range_move")),
                Type = UserData.ToByte(row.GetValueOrDefault("type")),
                Speed = UserData.ToByte(row.GetValueOrDefault("speed")),
                DartType = UserData.ToByte(row.GetValueOrDefault("dart_type")),
                New1 = UserData.ToByte(row.GetValueOrDefault("new"))
            };
            string? imageJson = row.GetValueOrDefault("image") as string;
            if (!string.IsNullOrWhiteSpace(imageJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(imageJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var el in doc.RootElement.EnumerateArray())
                        {
                            mob.Images.Add(new ImageInfo
                            {
                                Id = GetInt(el, "id"),
                                X = GetInt(el, "x"),
                                Y = GetInt(el, "y"),
                                W = GetInt(el, "w"),
                                H = GetInt(el, "h")
                            });
                        }
                    }
                    string? frameJson = row.GetValueOrDefault("frame") as string;
                    if (!string.IsNullOrWhiteSpace(frameJson))
                    {
                        using var fdoc = JsonDocument.Parse(frameJson);
                        if (fdoc.RootElement.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var frameEl in fdoc.RootElement.EnumerateArray())
                            {
                                var frame = new Frame();
                                int count = frameEl.GetArrayLength();
                                frame.Dx = new short[count];
                                frame.Dy = new short[count];
                                frame.IdImg = new sbyte[count];
                                int idx = 0;
                                foreach (var itemEl in frameEl.EnumerateArray())
                                {
                                    frame.Dx[idx] = (short)GetInt(itemEl, "dx");
                                    frame.Dy[idx] = (short)GetInt(itemEl, "dy");
                                    frame.IdImg[idx] = (sbyte)GetInt(itemEl, "image_id");
                                    idx++;
                                }
                                mob.Frames.Add(frame);
                            }
                        }
                    }
                    string? runJson = row.GetValueOrDefault("run") as string;
                    if (!string.IsNullOrWhiteSpace(runJson))
                    {
                        using var rdoc = JsonDocument.Parse(runJson);
                        if (rdoc.RootElement.ValueKind == JsonValueKind.Array)
                        {
                            mob.Run = rdoc.RootElement.EnumerateArray().Select(ToShort).ToArray();
                        }
                    }
                    string? bossJson = row.GetValueOrDefault("frame_boss") as string;
                    if (!string.IsNullOrWhiteSpace(bossJson))
                    {
                        using var bdoc = JsonDocument.Parse(bossJson);
                        if (bdoc.RootElement.ValueKind == JsonValueKind.Array)
                        {
                            var frames = new List<sbyte[]>();
                            foreach (var frameEl in bdoc.RootElement.EnumerateArray())
                            {
                                frames.Add(frameEl.EnumerateArray().Select(ToSByte).ToArray());
                            }
                            mob.FrameBoss = frames.ToArray();
                        }
                    }
                }
                catch (JsonException)
                {
                    // Bỏ qua mẫu quái lỗi
                }
            }
            mob.BuildTemplateData();
            result.Add(mob);
        }
        var byId = new Dictionary<byte, MobTemplate>();
        foreach (var mob in result)
        {
            byId[mob.MobTemplateId] = mob;
        }
        foreach (var resourceMob in new TemplateResourceRepository().LoadMobTemplates())
        {
            if (byId.TryGetValue(resourceMob.MobTemplateId, out var existing))
            {
                if (!string.IsNullOrWhiteSpace(resourceMob.Name))
                {
                    existing.Name = resourceMob.Name;
                }
                existing.Type = resourceMob.Type;
                existing.Hp = resourceMob.Hp;
                existing.RangeMove = resourceMob.RangeMove;
                existing.Speed = resourceMob.Speed;
                existing.DartType = resourceMob.DartType;
            }
            else
            {
                byId[resourceMob.MobTemplateId] = resourceMob;
            }
        }
        return byId.Values.OrderBy(mob => mob.MobTemplateId).ToList();
    }

    public List<NpcTemplate> LoadNpcTemplates()
    {
        var result = new List<NpcTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_npc_template ORDER BY id"))
        {
            var npc = new NpcTemplate
            {
                NpcTemplateId = UserData.ToInt(row.GetValueOrDefault("id")),
                Name = UserData.ToStr(row.GetValueOrDefault("name")),
                HeadId = (short)UserData.ToInt(row.GetValueOrDefault("head")),
                BodyId = (short)UserData.ToInt(row.GetValueOrDefault("body")),
                LegId = (short)UserData.ToInt(row.GetValueOrDefault("leg"))
            };
            string? menuJson = row.GetValueOrDefault("menu") as string;
            if (!string.IsNullOrWhiteSpace(menuJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(menuJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        var menu = new List<string[]>();
                        foreach (var group in doc.RootElement.EnumerateArray())
                        {
                            menu.Add(group.EnumerateArray().Select(ToStringValue).ToArray());
                        }
                        npc.Menu = menu.ToArray();
                    }
                }
                catch (JsonException)
                {
                    // Bỏ qua menu NPC lỗi
                }
            }
            result.Add(npc);
        }
        var byId = new Dictionary<int, NpcTemplate>();
        foreach (var npc in result)
        {
            byId[npc.NpcTemplateId] = npc;
        }
        foreach (var resourceNpc in new TemplateResourceRepository().LoadNpcTemplates())
        {
            if (byId.TryGetValue(resourceNpc.NpcTemplateId, out var existing))
            {
                if (!string.IsNullOrWhiteSpace(resourceNpc.Name))
                {
                    existing.Name = resourceNpc.Name;
                }
                existing.HeadId = resourceNpc.HeadId;
                existing.BodyId = resourceNpc.BodyId;
                existing.LegId = resourceNpc.LegId;
                existing.AvatarId = resourceNpc.AvatarId;
                if (existing.Menu.Length == 0)
                {
                    existing.Menu = resourceNpc.Menu;
                }
            }
            else
            {
                byId[resourceNpc.NpcTemplateId] = resourceNpc;
            }
        }
        return byId.Values.OrderBy(npc => npc.NpcTemplateId).ToList();
    }

    public List<TMap> LoadMaps()
    {
        var result = new List<TMap>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_map ORDER BY id"))
        {
            var map = new TMap
            {
                MapId = UserData.ToInt(row.GetValueOrDefault("id")),
                Name = UserData.ToStr(row.GetValueOrDefault("name")),
                Planet = UserData.ToByte(row.GetValueOrDefault("planet")),
                TileId = UserData.ToByte(row.GetValueOrDefault("tile_id")),
                BgId = UserData.ToByte(row.GetValueOrDefault("bg_id")),
                TypeMap = UserData.ToByte(row.GetValueOrDefault("type")),
                BgType = UserData.ToByte(row.GetValueOrDefault("bg_type")),
                ZoneNumber = row.ContainsKey("zone_number") ? UserData.ToInt(row["zone_number"]) : 15,
                MaxPlayersPerZone = 20
            };
            ParseMapWaypoints(row.GetValueOrDefault("waypoint") as string, map);
            ParseMapMobs(row.GetValueOrDefault("mob") as string, map);
            ParseMapNpcs(row.GetValueOrDefault("npc") as string, map);
            ParseMapBgItems(row.GetValueOrDefault("position_bg_item") as string, map);
            ParseMapEffects(row.GetValueOrDefault("effect") as string, map);
            ParseMapEffects(row.GetValueOrDefault("effect_event") as string, map);
            result.Add(map);
        }
        var byId = new Dictionary<int, TMap>();
        foreach (var map in result)
        {
            byId[map.MapId] = map;
        }
        foreach (var resourceMap in new TemplateResourceRepository().LoadMaps())
        {
            if (byId.TryGetValue(resourceMap.MapId, out var existing))
            {
                if (!string.IsNullOrWhiteSpace(resourceMap.Name))
                {
                    existing.Name = resourceMap.Name;
                }
                existing.Planet = resourceMap.Planet;
                existing.TileId = resourceMap.TileId;
                existing.BgId = resourceMap.BgId;
                existing.TypeMap = resourceMap.TypeMap;
                existing.BgType = resourceMap.BgType;
                continue;
            }
            string mapFile = Path.Combine(ServerPaths.ResourcesDirectory, "map", resourceMap.MapId.ToString());
            if (File.Exists(mapFile))
            {
                byId[resourceMap.MapId] = resourceMap;
            }
        }
        return byId.Values.OrderBy(map => map.MapId).ToList();
    }

    public List<Part> LoadParts()
    {
        var byId = new Dictionary<int, Part>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_part ORDER BY id"))
        {
            try
            {
                int id = UserData.ToInt(row.GetValueOrDefault("id"));
                var type = (sbyte)UserData.ToInt(row.GetValueOrDefault("type"));
                var part = new Part(type);
                string? partJson = row.GetValueOrDefault("part") as string;
                if (!string.IsNullOrWhiteSpace(partJson))
                {
                    using var doc = JsonDocument.Parse(partJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        int index = 0;
                        foreach (var el in doc.RootElement.EnumerateArray())
                        {
                            if (index >= part.Pi.Length)
                            {
                                break;
                            }
                            part.Pi[index] = new PartImage
                            {
                                Id = (short)GetInt(el, "id"),
                                Dx = (sbyte)GetInt(el, "dx"),
                                Dy = (sbyte)GetInt(el, "dy")
                            };
                            index++;
                        }
                    }
                }
                byId[id] = part;
            }
            catch (JsonException)
            {
                // Bỏ qua bộ phận lỗi
            }
        }
        foreach (var (id, part) in new TemplateResourceRepository().LoadParts())
        {
            if (!byId.ContainsKey(id))
            {
                byId[id] = part;
            }
        }
        return byId.OrderBy(pair => pair.Key).Select(pair => pair.Value).ToList();
    }

    public List<EffectCharPaint> LoadEffects()
    {
        var result = new List<EffectCharPaint>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_effect ORDER BY id"))
        {
            try
            {
                var effect = new EffectCharPaint { IdEf = (short)UserData.ToInt(row.GetValueOrDefault("id")) };
                string? infoJson = row.GetValueOrDefault("info") as string;
                if (!string.IsNullOrWhiteSpace(infoJson))
                {
                    using var doc = JsonDocument.Parse(infoJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        var infos = new List<EffectInfoPaint>();
                        foreach (var el in doc.RootElement.EnumerateArray())
                        {
                            infos.Add(new EffectInfoPaint
                            {
                                IdImg = (short)GetInt(el, "id"),
                                Dx = (sbyte)GetInt(el, "dx"),
                                Dy = (sbyte)GetInt(el, "dy")
                            });
                        }
                        effect.ArrEfInfo = infos.ToArray();
                    }
                }
                result.Add(effect);
            }
            catch (JsonException)
            {
                // Bỏ qua hiệu ứng lỗi
            }
        }
        return result;
    }

    public List<DartInfo> LoadDarts()
    {
        var result = new List<DartInfo>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_dart ORDER BY id"))
        {
            try
            {
                var dart = new DartInfo
                {
                    Id = (short)UserData.ToInt(row.GetValueOrDefault("id")),
                    NUpdate = (short)UserData.ToInt(row.GetValueOrDefault("n_update")),
                    Va = (short)UserData.ToInt(row.GetValueOrDefault("va")),
                    XdPercent = (short)UserData.ToInt(row.GetValueOrDefault("xd_percent")),
                    Tail = ParseShortArray(row.GetValueOrDefault("tail") as string),
                    TailBorder = ParseShortArray(row.GetValueOrDefault("tail_border") as string),
                    Xd1 = ParseShortArray(row.GetValueOrDefault("xd1") as string),
                    Xd2 = ParseShortArray(row.GetValueOrDefault("xd2") as string),
                    Head = ParseShortMatrix(row.GetValueOrDefault("head") as string),
                    HeadBorder = ParseShortMatrix(row.GetValueOrDefault("head_border") as string)
                };
                result.Add(dart);
            }
            catch (JsonException)
            {
                // Bỏ qua mẫu đạn lỗi
            }
        }
        return result;
    }

    public List<ArrowPaint> LoadArrows()
    {
        var result = new List<ArrowPaint>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_arrow ORDER BY id"))
        {
            try
            {
                var arrow = new ArrowPaint { Id = (short)UserData.ToInt(row.GetValueOrDefault("id")) };
                string? imgJson = row.GetValueOrDefault("img") as string;
                if (!string.IsNullOrWhiteSpace(imgJson))
                {
                    using var doc = JsonDocument.Parse(imgJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        int index = 0;
                        foreach (var el in doc.RootElement.EnumerateArray())
                        {
                            if (index >= 3)
                            {
                                break;
                            }
                            arrow.ImgId[index++] = ToShort(el);
                        }
                    }
                }
                result.Add(arrow);
            }
            catch (JsonException)
            {
                // Bỏ qua mũi tên lỗi
            }
        }
        return result;
    }

    public List<SkillPaint> LoadSkillPaints()
    {
        var result = new List<SkillPaint>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_skill_paint ORDER BY id"))
        {
            try
            {
                var paint = new SkillPaint
                {
                    Id = (short)UserData.ToInt(row.GetValueOrDefault("skill_id")),
                    EffectHappenOnMob = (short)UserData.ToInt(row.GetValueOrDefault("on_mob")),
                    NumEff = UserData.ToByte(row.GetValueOrDefault("num_eff")),
                    SkillStand = ParseSkillInfoPaints(row.GetValueOrDefault("skill_stand") as string),
                    SkillFly = ParseSkillInfoPaints(row.GetValueOrDefault("skill_fly") as string)
                };
                result.Add(paint);
            }
            catch (JsonException)
            {
                // Bỏ qua hiệu ứng kỹ năng lỗi
            }
        }
        return result;
    }

    public List<int[]> LoadSmallImages()
    {
        var result = new List<int[]>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_image ORDER BY id"))
        {
            try
            {
                string? json = row.GetValueOrDefault("small_image") as string;
                if (string.IsNullOrWhiteSpace(json))
                {
                    continue;
                }
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    // Định dạng gốc (Java Server.initImage): {"id":..,"x":..,"y":..,"w":..,"h":..}
                    var obj = doc.RootElement;
                    result.Add(new[]
                    {
                        GetIntProperty(obj, "id"),
                        GetIntProperty(obj, "x"),
                        GetIntProperty(obj, "y"),
                        GetIntProperty(obj, "w"),
                        GetIntProperty(obj, "h")
                    });
                }
                else if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() >= 5)
                {
                    var arr = doc.RootElement.EnumerateArray().Take(5).Select(ToInt).ToArray();
                    result.Add(arr);
                }
            }
            catch (JsonException)
            {
                // Bỏ qua ảnh nhỏ lỗi
            }
        }
        return result;
    }

    public List<long> LoadPowers()
    {
        var result = new List<long>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_power ORDER BY power ASC"))
        {
            result.Add(UserData.ToLong(row.GetValueOrDefault("power")));
        }
        return result;
    }

    public List<TaskTemplate> LoadTaskTemplates()
    {
        var result = new List<TaskTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_task ORDER BY id"))
        {
            try
            {
                var task = new TaskTemplate
                {
                    Id = UserData.ToInt(row.GetValueOrDefault("id")),
                    Name = UserData.ToStr(row.GetValueOrDefault("name")),
                    Detail = UserData.ToStr(row.GetValueOrDefault("details")),
                    SubNames = ParseStringArray(row.GetValueOrDefault("subnames") as string),
                    Counts = ParseIntArray(row.GetValueOrDefault("counts") as string),
                    Npcs = ParseIntMatrix(row.GetValueOrDefault("npcs") as string),
                    Maps = ParseIntMatrix(row.GetValueOrDefault("maps") as string),
                    Contents = ParseStringMatrix(row.GetValueOrDefault("contents") as string),
                    RewardPower = UserData.ToLong(row.GetValueOrDefault("reward_power")),
                    RewardPotential = UserData.ToLong(row.GetValueOrDefault("reward_potential")),
                    RewardGold = UserData.ToInt(row.GetValueOrDefault("reward_gold")),
                    RewardGem = UserData.ToInt(row.GetValueOrDefault("reward_gem")),
                    RewardGemLock = UserData.ToInt(row.GetValueOrDefault("reward_gem_lock"))
                };
                result.Add(task);
            }
            catch (JsonException)
            {
                // Bỏ qua nhiệm vụ lỗi
            }
        }
        return result;
    }

    public List<AchievementTemplate> LoadAchievementTemplates()
    {
        var result = new List<AchievementTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_achievement ORDER BY id"))
        {
            result.Add(new AchievementTemplate
            {
                Id = UserData.ToInt(row.GetValueOrDefault("id")),
                Name = UserData.ToStr(row.GetValueOrDefault("name")),
                Content = UserData.ToStr(row.GetValueOrDefault("content")),
                MaxCount = UserData.ToInt(row.GetValueOrDefault("count")),
                Reward = UserData.ToStr(row.GetValueOrDefault("reward"))
            });
        }
        return result;
    }

    public List<SpecialSkillTemplate> LoadSpecialSkills()
    {
        var result = new List<SpecialSkillTemplate>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_special_skill ORDER BY id"))
        {
            result.Add(new SpecialSkillTemplate
            {
                Id = UserData.ToInt(row.GetValueOrDefault("id")),
                Info = UserData.ToStr(row.GetValueOrDefault("info")),
                Icon = (short)UserData.ToInt(row.GetValueOrDefault("icon")),
                Min = UserData.ToInt(row.GetValueOrDefault("min")),
                Max = UserData.ToInt(row.GetValueOrDefault("max")),
                Planet = UserData.ToInt(row.GetValueOrDefault("planet"))
            });
        }
        return result;
    }

    public List<ClanImageInfo> LoadClanImages()
    {
        var result = new List<ClanImageInfo>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_clan_image ORDER BY id"))
        {
            try
            {
                var info = new ClanImageInfo
                {
                    Id = UserData.ToInt(row.GetValueOrDefault("id")),
                    Name = UserData.ToStr(row.GetValueOrDefault("name")),
                    Gold = UserData.ToInt(row.GetValueOrDefault("gold")),
                    Gem = UserData.ToInt(row.GetValueOrDefault("gem")),
                    IsSale = UserData.ToBool(row.GetValueOrDefault("is_sale"))
                };
                string? images = row.GetValueOrDefault("images") as string;
                if (!string.IsNullOrWhiteSpace(images))
                {
                    using var doc = JsonDocument.Parse(images);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        info.ImageIds = doc.RootElement.EnumerateArray().Select(ToShort).ToArray();
                    }
                }
                result.Add(info);
            }
            catch (JsonException)
            {
                // Bỏ qua ảnh bang hội lỗi
            }
        }
        return result;
    }

    public string? LoadOtherValue(string key)
    {
        var row = Database.Database.QueryFirst(
            "SELECT `value` FROM nr_others WHERE `key` = @key LIMIT 1",
            Database.Database.Param("@key", key));
        return row is null ? null : row.GetValueOrDefault("value") as string;
    }

    public List<GameInfoModel> LoadGameInfos()
    {
        var result = new List<GameInfoModel>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_game_info ORDER BY id"))
        {
            result.Add(new GameInfoModel
            {
                Id = UserData.ToInt(row.GetValueOrDefault("id")),
                Title = UserData.ToStr(row.GetValueOrDefault("title")),
                Content = UserData.ToStr(row.GetValueOrDefault("content"))
            });
        }
        return result;
    }

    private static void ParseMapWaypoints(string? json, TMap map)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                map.Waypoints.Add(new Waypoint
                {
                    IsEnter = GetBool(el, "enter"),
                    IsOffline = GetBool(el, "offline"),
                    Name = GetString(el, "name"),
                    MinX = (short)GetInt(el, "min_x"),
                    MinY = (short)GetInt(el, "min_y"),
                    MaxX = (short)GetInt(el, "max_x"),
                    MaxY = (short)GetInt(el, "max_y"),
                    Next = GetInt(el, "next"),
                    X = (short)GetInt(el, "x"),
                    Y = (short)GetInt(el, "y")
                });
            }
        }
        catch (JsonException) { }
    }

    private static void ParseMapMobs(string? json, TMap map)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                map.Mobs.Add(new MobCoordinate
                {
                    TemplateId = (byte)GetInt(el, "id"),
                    X = (short)GetInt(el, "x"),
                    Y = (short)GetInt(el, "y"),
                    HpMax = GetLong(el, "hp")
                });
            }
        }
        catch (JsonException) { }
    }

    private static void ParseMapNpcs(string? json, TMap map)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;
            int index = 0;
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                map.Npcs.Add(new NpcPlacement
                {
                    Index = index++,
                    TemplateId = (byte)GetInt(el, "id"),
                    Status = (byte)GetInt(el, "status"),
                    X = (short)GetInt(el, "x"),
                    Y = (short)GetInt(el, "y"),
                    Avatar = (short)GetInt(el, "avatar")
                });
            }
        }
        catch (JsonException) { }
    }

    private static void ParseMapBgItems(string? json, TMap map)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                map.BgItems.Add(new BgItemPosition
                {
                    Id = GetInt(el, "id"),
                    X = (short)GetInt(el, "x"),
                    Y = (short)GetInt(el, "y")
                });
            }
        }
        catch (JsonException) { }
    }

    private static void ParseMapEffects(string? json, TMap map)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                map.Effects.Add(new MapEffect
                {
                    Key = GetString(el, "key"),
                    Value = GetString(el, "value")
                });
            }
        }
        catch (JsonException) { }
    }

    private static short[] ParseShortArray(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<short>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<short>();
        return doc.RootElement.EnumerateArray().Select(ToShort).ToArray();
    }

    private static short[][] ParseShortMatrix(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<short[]>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<short[]>();
        var list = new List<short[]>();
        foreach (var row in doc.RootElement.EnumerateArray())
        {
            if (row.ValueKind == JsonValueKind.Array)
            {
                list.Add(row.EnumerateArray().Select(ToShort).ToArray());
            }
        }
        return list.ToArray();
    }

    private static SkillInfoPaint[] ParseSkillInfoPaints(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<SkillInfoPaint>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<SkillInfoPaint>();
        var list = new List<SkillInfoPaint>();
        foreach (var el in doc.RootElement.EnumerateArray())
        {
            list.Add(new SkillInfoPaint
            {
                Status = (sbyte)GetInt(el, "status"),
                EffS0Id = (short)GetInt(el, "effS0Id"),
                E0Dx = (short)GetInt(el, "e0dx"),
                E0Dy = (short)GetInt(el, "e0dy"),
                EffS1Id = (short)GetInt(el, "effS1Id"),
                E1Dx = (short)GetInt(el, "e1dx"),
                E1Dy = (short)GetInt(el, "e1dy"),
                EffS2Id = (short)GetInt(el, "effS2Id"),
                E2Dx = (short)GetInt(el, "e2dx"),
                E2Dy = (short)GetInt(el, "e2dy"),
                ArrowId = (short)GetInt(el, "arrowId"),
                ADx = (short)GetInt(el, "adx"),
                ADy = (short)GetInt(el, "ady")
            });
        }
        return list.ToArray();
    }

    private static string[] ParseStringArray(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<string>();
        return doc.RootElement.EnumerateArray().Select(ToStringValue).ToArray();
    }

    private static int[] ParseIntArray(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<int>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<int>();
        return doc.RootElement.EnumerateArray().Select(ToInt).ToArray();
    }

    private static int[][] ParseIntMatrix(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<int[]>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<int[]>();
        var list = new List<int[]>();
        foreach (var row in doc.RootElement.EnumerateArray())
        {
            if (row.ValueKind == JsonValueKind.Array)
            {
                list.Add(row.EnumerateArray().Select(ToInt).ToArray());
            }
        }
        return list.ToArray();
    }

    private static string[][] ParseStringMatrix(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string[]>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<string[]>();
        var list = new List<string[]>();
        foreach (var row in doc.RootElement.EnumerateArray())
        {
            if (row.ValueKind == JsonValueKind.Array)
            {
                list.Add(row.EnumerateArray().Select(ToStringValue).ToArray());
            }
        }
        return list.ToArray();
    }

    private static int GetInt(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) ? ToInt(value) : 0;
    }

    private static long GetLong(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) ? ToLong(value) : 0L;
    }

    private static bool GetBool(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && ToBool(value);
    }

    private static string GetString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) ? ToStringValue(value) : string.Empty;
    }

    private static short ToShort(JsonElement element) => unchecked((short)ToInt(element));

    private static sbyte ToSByte(JsonElement element) => unchecked((sbyte)ToInt(element));

    private static int ToInt(JsonElement element)
    {
        return TryToInt64(element, out long value) ? unchecked((int)value) : 0;
    }

    private static int GetIntProperty(JsonElement obj, string name)
    {
        if (obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value))
        {
            return ToInt(value);
        }
        return 0;
    }

    private static long ToLong(JsonElement element)
    {
        return TryToInt64(element, out long value) ? value : 0L;
    }

    private static bool ToBool(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.True)
        {
            return true;
        }
        if (element.ValueKind == JsonValueKind.False)
        {
            return false;
        }
        if (element.ValueKind == JsonValueKind.String &&
            bool.TryParse(element.GetString(), out bool parsedBool))
        {
            return parsedBool;
        }
        return TryToInt64(element, out long value) && value != 0;
    }

    private static string ToStringValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => string.Empty
        };
    }

    private static bool TryToInt64(JsonElement element, out long value)
    {
        value = 0;
        switch (element.ValueKind)
        {
            case JsonValueKind.Number:
                if (element.TryGetInt64(out value))
                {
                    return true;
                }
                if (element.TryGetDouble(out double number) && number >= long.MinValue && number <= long.MaxValue)
                {
                    value = (long)number;
                    return true;
                }
                return false;
            case JsonValueKind.String:
                return long.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
            case JsonValueKind.True:
                value = 1;
                return true;
            case JsonValueKind.False:
                value = 0;
                return true;
            default:
                return false;
        }
    }
}
