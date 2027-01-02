// ============================================================================
// Tệp: TemplateResourceRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Đọc bộ tài nguyên mẫu dạng JSON trong thư mục Data/Templates (vật phẩm,
//            kỹ năng, bản đồ, quái, NPC, bộ phận, tùy chọn, avatar) để bổ sung và
//            đồng bộ dữ liệu tĩnh cho máy chủ.
// ============================================================================

using System.Globalization;
using System.Text.Json;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Repositories;

public sealed class TemplateResourceRepository
{
    private readonly string _directory;

    public TemplateResourceRepository(string? directory = null)
    {
        _directory = directory ?? ServerPaths.TemplatesDirectory;
    }

    public List<ItemTemplate> LoadItemTemplates()
    {
        return ReadArray("item_template", element =>
        {
            var template = new ItemTemplate
            {
                Id = unchecked((short)GetInt(element, "id")),
                Type = GetInt(element, "TYPE"),
                Gender = GetInt(element, "gender"),
                Name = GetString(element, "NAME"),
                Description = GetString(element, "description"),
                IconId = unchecked((short)GetInt(element, "icon_id")),
                Part = unchecked((short)GetInt(element, "part")),
                IsUpToUpFlag = GetInt(element, "is_up_to_up") != 0,
                Require = GetLong(element, "power_require"),
                BuyGem = GetInt(element, "gem", GetInt(element, "buyGem")),
                Head = GetInt(element, "head", -1),
                Body = GetInt(element, "body", -1),
                Leg = GetInt(element, "leg", -1)
            };
            return template;
        });
    }

    public List<(int Id, string Name)> LoadItemOptionTemplates()
    {
        return ReadArray("item_option_template", element => (
            GetInt(element, "id"),
            GetString(element, "NAME")));
    }

    public List<MobTemplate> LoadMobTemplates()
    {
        return ReadArray("mob_template", element => new MobTemplate
        {
            MobTemplateId = unchecked((byte)GetInt(element, "id")),
            Name = GetString(element, "NAME"),
            Hp = GetLong(element, "hp"),
            RangeMove = unchecked((byte)GetInt(element, "range_move")),
            Type = unchecked((byte)GetInt(element, "TYPE")),
            Speed = unchecked((byte)GetInt(element, "speed")),
            DartType = unchecked((byte)GetInt(element, "dart_type"))
        });
    }

    public List<NpcTemplate> LoadNpcTemplates()
    {
        return ReadArray("npc_template", element =>
        {
            var npc = new NpcTemplate
            {
                NpcTemplateId = GetInt(element, "id"),
                Name = GetString(element, "NAME"),
                HeadId = unchecked((short)GetInt(element, "head")),
                BodyId = unchecked((short)GetInt(element, "body")),
                LegId = unchecked((short)GetInt(element, "leg")),
                AvatarId = unchecked((short)GetInt(element, "avatar")),
                Menu = new[] { new[] { "Nói chuyện" } }
            };
            return npc;
        });
    }

    public Dictionary<byte, short> LoadNpcAvatars()
    {
        var result = new Dictionary<byte, short>();
        foreach (var npc in LoadNpcTemplates())
        {
            if (npc.NpcTemplateId is >= 0 and <= byte.MaxValue)
            {
                result[(byte)npc.NpcTemplateId] = npc.AvatarId;
            }
        }
        return result;
    }

    public List<SkillTemplate> LoadSkillTemplates()
    {
        return ReadArray("skill_template", element =>
        {
            var template = new SkillTemplate
            {
                Id = unchecked((byte)GetInt(element, "id")),
                ClassId = GetInt(element, "nclass_id"),
                Name = GetString(element, "NAME"),
                MaxPoint = GetInt(element, "max_point"),
                ManaUseType = GetInt(element, "mana_use_type"),
                Type = GetInt(element, "TYPE"),
                Icon = unchecked((short)GetInt(element, "icon_id")),
                DamInfo = GetString(element, "dam_info")
            };
            ParseSkills(GetString(element, "skills"), template);
            return template;
        });
    }

    public List<(int Head, int Avatar)> LoadHeadAvatars()
    {
        return ReadArray("head_avatar", element => (
            GetInt(element, "head_id"),
            GetInt(element, "avatar_id")));
    }

    public List<(int Id, Part Part)> LoadParts()
    {
        return ReadArray("part", element =>
        {
            int id = GetInt(element, "id");
            sbyte type = unchecked((sbyte)GetInt(element, "TYPE"));
            var part = new Part(type);
            string raw = GetString(element, "DATA").Replace("\"", string.Empty);
            using var doc = ParseJson(raw);
            if (doc is not null && doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                int index = 0;
                foreach (var imageElement in doc.RootElement.EnumerateArray())
                {
                    if (index >= part.Pi.Length)
                    {
                        break;
                    }
                    if (imageElement.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }
                    part.Pi[index++] = new PartImage
                    {
                        Id = unchecked((short)ArrayInt(imageElement, 0)),
                        Dx = unchecked((sbyte)ArrayInt(imageElement, 1)),
                        Dy = unchecked((sbyte)ArrayInt(imageElement, 2))
                    };
                }
            }
            return (id, part);
        });
    }

    public List<TMap> LoadMaps()
    {
        var npcAvatars = LoadNpcAvatars();
        return ReadArray("map_template", element =>
        {
            var map = new TMap
            {
                MapId = GetInt(element, "id"),
                Name = GetString(element, "NAME"),
                ZoneNumber = Math.Max(1, GetInt(element, "zones", 15)),
                MaxPlayersPerZone = Math.Max(1, GetInt(element, "max_player", 20)),
                TypeMap = unchecked((byte)GetInt(element, "type")),
                Planet = unchecked((byte)GetInt(element, "planet_id")),
                BgType = unchecked((byte)GetInt(element, "bg_type")),
                TileId = unchecked((byte)GetInt(element, "tile_id")),
                BgId = unchecked((byte)GetInt(element, "bg_id"))
            };
            ParseMapWaypoints(GetString(element, "waypoints"), map);
            ParseMapMobs(GetString(element, "mobs"), map);
            ParseMapNpcs(GetString(element, "npcs"), map, npcAvatars);
            return map;
        });
    }

    private void ParseSkills(string raw, SkillTemplate template)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return;
        }
        const string emptyArray = "[]";
        string prepared = raw == emptyArray
            ? raw
            : raw.Replace("[\"", "[").Replace("\"]", "]");
        using var doc = ParseLegacyJson(prepared);
        if (doc is null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return;
        }
        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            JsonDocument? nested = null;
            JsonElement skillElement = entry;
            if (entry.ValueKind == JsonValueKind.String)
            {
                nested = ParseJson(entry.GetString() ?? string.Empty);
                if (nested is null)
                {
                    continue;
                }
                skillElement = nested.RootElement;
            }
            if (skillElement.ValueKind == JsonValueKind.Object)
            {
                template.Skills.Add(new Skill
                {
                    Template = template,
                    Id = unchecked((short)GetInt(skillElement, "id")),
                    Point = GetInt(skillElement, "point"),
                    CoolDown = GetInt(skillElement, "cool_down"),
                    PowerRequire = GetLong(skillElement, "power_require"),
                    MaxFight = GetInt(skillElement, "max_fight"),
                    ManaUse = GetInt(skillElement, "mana_use"),
                    Dx = GetInt(skillElement, "dx"),
                    Dy = GetInt(skillElement, "dy"),
                    Damage = unchecked((short)GetInt(skillElement, "damage")),
                    Price = unchecked((short)GetInt(skillElement, "price")),
                    MoreInfo = GetString(skillElement, "info")
                });
            }
            nested?.Dispose();
        }
    }

    private static void ParseMapWaypoints(string raw, TMap map)
    {
        using var doc = ParseLegacyJson(raw);
        if (doc is null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return;
        }
        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            JsonDocument? nested = null;
            JsonElement waypointElement = entry;
            if (entry.ValueKind == JsonValueKind.String)
            {
                nested = ParseLegacyJson(entry.GetString() ?? string.Empty);
                if (nested is null)
                {
                    continue;
                }
                waypointElement = nested.RootElement;
            }
            if (waypointElement.ValueKind == JsonValueKind.Array)
            {
                map.Waypoints.Add(new Waypoint
                {
                    Name = ArrayString(waypointElement, 0),
                    MinX = unchecked((short)ArrayInt(waypointElement, 1)),
                    MinY = unchecked((short)ArrayInt(waypointElement, 2)),
                    MaxX = unchecked((short)ArrayInt(waypointElement, 3)),
                    MaxY = unchecked((short)ArrayInt(waypointElement, 4)),
                    IsEnter = ArrayInt(waypointElement, 5) == 1,
                    IsOffline = ArrayInt(waypointElement, 6) == 1,
                    Next = ArrayInt(waypointElement, 7),
                    X = unchecked((short)ArrayInt(waypointElement, 8)),
                    Y = unchecked((short)ArrayInt(waypointElement, 9))
                });
            }
            nested?.Dispose();
        }
    }

    private static void ParseMapMobs(string raw, TMap map)
    {
        string cleaned = raw.Replace("\"", string.Empty);
        using var doc = ParseLegacyJson(cleaned);
        if (doc is null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return;
        }
        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Array)
            {
                continue;
            }
            map.Mobs.Add(new MobCoordinate
            {
                TemplateId = unchecked((byte)ArrayInt(entry, 0)),
                Level = ArrayInt(entry, 1),
                HpMax = ArrayLong(entry, 2),
                X = unchecked((short)ArrayInt(entry, 3)),
                Y = unchecked((short)ArrayInt(entry, 4))
            });
        }
    }

    private static void ParseMapNpcs(string raw, TMap map, IReadOnlyDictionary<byte, short> npcAvatars)
    {
        string cleaned = raw.Replace("\"", string.Empty);
        using var doc = ParseLegacyJson(cleaned);
        if (doc is null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return;
        }
        int index = 0;
        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Array)
            {
                continue;
            }
            byte templateId = unchecked((byte)ArrayInt(entry, 0));
            short avatar = npcAvatars.TryGetValue(templateId, out short value) ? value : (short)0;
            map.Npcs.Add(new NpcPlacement
            {
                Index = index++,
                TemplateId = templateId,
                X = unchecked((short)ArrayInt(entry, 1)),
                Y = unchecked((short)ArrayInt(entry, 2)),
                Avatar = avatar
            });
        }
    }

    private List<T> ReadArray<T>(string fileName, Func<JsonElement, T> map)
    {
        var result = new List<T>();
        string path = Path.Combine(_directory, fileName + ".json");
        if (!File.Exists(path))
        {
            return result;
        }
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return result;
            }
            foreach (var element in doc.RootElement.EnumerateArray())
            {
                try
                {
                    result.Add(map(element));
                }
                catch (JsonException)
                {
                    // Bỏ qua dòng dữ liệu không hợp lệ
                }
            }
        }
        catch (IOException)
        {
            // Thiếu hoặc không đọc được tệp mẫu: trả về danh sách rỗng
        }
        catch (JsonException)
        {
            // Tệp mẫu không hợp lệ: trả về danh sách rỗng
        }
        return result;
    }

    private static JsonDocument? ParseLegacyJson(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        var direct = ParseJson(raw);
        if (direct is not null)
        {
            return direct;
        }
        string normalized = raw
            .Replace("[\"[", "[[")
            .Replace("]\"]", "]]")
            .Replace("\",\"", ",");
        return ParseJson(normalized);
    }

    private static JsonDocument? ParseJson(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        try
        {
            return JsonDocument.Parse(raw);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static int GetInt(JsonElement element, string name, int fallback = 0)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return fallback;
        }
        return TryToInt64(value, out long result) ? unchecked((int)result) : fallback;
    }

    private static long GetLong(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return 0;
        }
        return TryToInt64(value, out long result) ? result : 0;
    }

    private static string GetString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return string.Empty;
        }
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Number => value.GetRawText(),
            _ => string.Empty
        };
    }

    private static int ArrayInt(JsonElement array, int index)
    {
        if (index < 0 || index >= array.GetArrayLength())
        {
            return 0;
        }
        return TryToInt64(array[index], out long result) ? unchecked((int)result) : 0;
    }

    private static long ArrayLong(JsonElement array, int index)
    {
        if (index < 0 || index >= array.GetArrayLength())
        {
            return 0;
        }
        return TryToInt64(array[index], out long result) ? result : 0;
    }

    private static string ArrayString(JsonElement array, int index)
    {
        if (index < 0 || index >= array.GetArrayLength())
        {
            return string.Empty;
        }
        var value = array[index];
        return value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : value.GetRawText();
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
