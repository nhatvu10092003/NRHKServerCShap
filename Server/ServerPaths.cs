// ============================================================================
// Tệp: ServerPaths.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xác định đường dẫn gốc của máy chủ và các thư mục tài nguyên
//            (Config, Data, Logs) để mọi thành phần truy cập nhất quán.
// ============================================================================

namespace NgocRongHoanKy.Server;

public static class ServerPaths
{
    public static string RootDirectory { get; } = ResolveRootDirectory();

    public static string ConfigDirectory => Path.Combine(RootDirectory, "Config");
    public static string DataDirectory => Path.Combine(RootDirectory, "Data");
    public static string TemplatesDirectory => Path.Combine(DataDirectory, "Templates");
    public static string GameDataDirectory => Path.Combine(DataDirectory, "GameData");
    public static string ResourcesDirectory => Path.Combine(DataDirectory, "Resources");
    public static string ClientResourceDataDirectory => Path.Combine(ResourcesDirectory, "data");
    public static string DatabaseScriptsDirectory => Path.Combine(DataDirectory, "Database");
    public static string LogsDirectory => Path.Combine(RootDirectory, "Logs");

    public static string Resolve(params string[] parts)
    {
        var combined = new string[parts.Length + 1];
        combined[0] = RootDirectory;
        Array.Copy(parts, 0, combined, 1, parts.Length);
        return Path.GetFullPath(Path.Combine(combined));
    }

    private static string ResolveRootDirectory()
    {
        var candidates = new List<string>
        {
            Directory.GetCurrentDirectory(),
            AppContext.BaseDirectory
        };

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && dir is not null; i++, dir = dir.Parent)
        {
            candidates.Add(dir.FullName);
        }

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "Config", "server.json")) &&
                Directory.Exists(Path.Combine(candidate, "Data")))
            {
                return candidate;
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
