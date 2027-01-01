// ============================================================================
// Tệp: ServerConfig.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nạp và quản lý toàn bộ cấu hình máy chủ từ các tệp JSON riêng biệt
//            trong thư mục Config (mạng, cơ sở dữ liệu, game, tỷ lệ, bảo mật, telegram).
// ============================================================================

using System.Text.Json;
using System.Text.Json.Serialization;

namespace NgocRongHoanKy.Server;

public sealed class ServerConfig
{
    public ServerSection Server { get; set; } = new();
    public VersionSection Versions { get; set; } = new();
    public ClusterSection Cluster { get; set; } = new();

    public DatabaseSection Database { get; set; } = new();
    public GameSection Game { get; set; } = new();
    public RateSection Rates { get; set; } = new();
    public SecuritySection Security { get; set; } = new();
    public TelegramSection Telegram { get; set; } = new();

    [JsonIgnore]
    public string ConfigDirectory { get; private set; } = string.Empty;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static ServerConfig Load(string? configDirectory = null)
    {
        var dir = configDirectory ?? Path.Combine(ServerPaths.RootDirectory, "Config");
        if (!Directory.Exists(dir))
        {
            throw new DirectoryNotFoundException($"Không tìm thấy thư mục cấu hình: {dir}");
        }

        var config = new ServerConfig { ConfigDirectory = dir };
        config.Server = Read<ServerSection>(Path.Combine(dir, "server.json")) ?? new ServerSection();
        config.Database = Read<DatabaseSection>(Path.Combine(dir, "database.json")) ?? new DatabaseSection();
        config.Game = Read<GameSection>(Path.Combine(dir, "game.json")) ?? new GameSection();
        config.Rates = Read<RateSection>(Path.Combine(dir, "rates.json")) ?? new RateSection();
        config.Security = Read<SecuritySection>(Path.Combine(dir, "security.json")) ?? new SecuritySection();
        config.Telegram = Read<TelegramSection>(Path.Combine(dir, "telegram.json")) ?? new TelegramSection();

        var serverFile = Read<ServerDocument>(Path.Combine(dir, "server.json"));
        if (serverFile?.Versions is not null)
        {
            config.Versions = serverFile.Versions;
        }
        if (serverFile?.Cluster is not null)
        {
            config.Cluster = serverFile.Cluster;
        }
        if (serverFile?.Server is not null)
        {
            config.Server = serverFile.Server;
        }

        return config;
    }

    private static T? Read<T>(string path) where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<T>(json, JsonOptions);
    }

    private sealed class ServerDocument
    {
        public ServerSection? Server { get; set; }
        public VersionSection? Versions { get; set; }
        public ClusterSection? Cluster { get; set; }
    }
}

public sealed class ServerSection
{
    public int Id { get; set; } = 1;
    public string Name { get; set; } = "Ngọc Rồng Hoàn Ký";
    public string Host { get; set; } = "0.0.0.0";
    public int Port { get; set; } = 14445;
    public int VoicePort { get; set; } = 14446;
    public bool Redirect { get; set; }
    public int Backlog { get; set; } = 10000;
    public int MaxSessionsPerIp { get; set; } = 50;
    public string WhitelistIp { get; set; } = string.Empty;
    public long AutoSaveDelayMs { get; set; } = 300000;
    public int PingIntervalMs { get; set; } = 600000;
    public int TimeoutMs { get; set; } = 600000;
    public int HeartbeatIntervalSeconds { get; set; } = 5;
    public int SendQueueLimit { get; set; } = 4096;
    public int SendBatchWindowMs { get; set; } = 2;
    public int SendBatchMaxMessages { get; set; } = 50;
}

public sealed class VersionSection
{
    public string ClientVersionPc { get; set; } = "0.0.7";
    public string ClientVersionMobile { get; set; } = "0.0.7";
    public byte DataVersion { get; set; } = 1;
    public byte ItemVersion { get; set; } = 1;
    public byte MapVersion { get; set; } = 4;
    public byte SkillVersion { get; set; } = 1;
}

public sealed class ClusterSection
{
    public List<ClusterServerInfo> Servers { get; set; } = new();
}

public sealed class ClusterServerInfo
{
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 14445;
    public int Flag { get; set; }
}

public sealed class DatabaseSection
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 3306;
    public string Database { get; set; } = "ngocrong";
    public string User { get; set; } = "root";
    public string Password { get; set; } = string.Empty;
    public DatabasePoolSection Pool { get; set; } = new();
    public string Charset { get; set; } = "utf8mb4";

    public string BuildConnectionString() =>
        $"Server={Host};Port={Port};Database={Database};User ID={User};Password={Password};" +
        $"CharSet={Charset};SslMode=Preferred;AllowUserVariables=true;Pooling=true;" +
        $"MinimumPoolSize={Pool.MinSize};MaximumPoolSize={Pool.MaxSize};" +
        $"ConnectionTimeout={Pool.ConnectionTimeoutMs / 1000};ConnectionIdleTimeout={Pool.IdleTimeoutMs / 1000};" +
        $"ConnectionLifeTime={Pool.MaxLifetimeMs / 1000};";
}

public sealed class DatabasePoolSection
{
    public int MinSize { get; set; } = 32;
    public int MaxSize { get; set; } = 128;
    public int ConnectionTimeoutMs { get; set; } = 30000;
    public int IdleTimeoutMs { get; set; } = 600000;
    public int MaxLifetimeMs { get; set; } = 1800000;
}

public sealed class GameSection
{
    public int Exp { get; set; } = 5;
    public int ItemQuantityMax { get; set; } = 1000000;
    public byte DataVersion { get; set; } = 1;
    public byte ItemVersion { get; set; } = 1;
    public byte MapVersion { get; set; } = 4;
    public byte SkillVersion { get; set; } = 1;
    public string DisplayServerVersion { get; set; } = "nv_1.0.0-beta";
    public string WebsiteUrl { get; set; } = "nrhk.nvstudio.site";
    public string Slogan { get; set; } = "Chào mừng bạn đến với Ngọc Rồng Hoàn Ký";
    public string Abbreviation { get; set; } = "NRHK";
    public FeatureFlags Features { get; set; } = new();
    public MessageSettings Messages { get; set; } = new();
}

public sealed class FeatureFlags
{
    public bool Maintenance { get; set; }
    public bool ModeAdmin { get; set; }
    public bool ModeComingSoon { get; set; }
    public int ComingSoonYear { get; set; } = 2025;
    public int ComingSoonMonth { get; set; } = 8;
    public int ComingSoonDay { get; set; } = 31;
    public int ComingSoonHour { get; set; } = 17;
    public int ComingSoonMinute { get; set; } = 30;
    public bool NpcBoMong { get; set; } = true;
    public bool ModeMapTet { get; set; } = true;
    public bool ModeMapNoel { get; set; }
    public bool GuestLoginEnabled { get; set; } = true;
    public string GuestLoginMessage { get; set; } = string.Empty;
}

public sealed class MessageSettings
{
    public string RegisterAtWebsite { get; set; } = string.Empty;
    public string InputCard { get; set; } = string.Empty;
    public string ModeAdmin { get; set; } = string.Empty;
    public string ComingSoon { get; set; } = string.Empty;
    public string Login2 { get; set; } = string.Empty;
}

public sealed class RateSection
{
    public int ExperienceRate { get; set; } = 2500;
    public int MobRewardRate { get; set; } = 250;
    public int BossRewardRate { get; set; } = 100;
    public StarRateSection StarRates { get; set; } = new();
    public ColdRateSection ColdRates { get; set; } = new();
    public string LegacyIniFile { get; set; } = "rates.ini";
}

public sealed class StarRateSection
{
    public int Count { get; set; } = 12;
    public Dictionary<string, string> Tables { get; set; } = new();
}

public sealed class ColdRateSection
{
    public int DoThanCold { get; set; } = 50000;
    public int HuyDietCold { get; set; } = 10000;
    public int DoCuoiCold { get; set; } = 20000;
}

public sealed class SecuritySection
{
    public MatrixChallengeSection MatrixChallenge { get; set; } = new();
    public EccSection Ecc { get; set; } = new();
    public MultiLayerCryptoSection MultiLayerCrypto { get; set; } = new();
    public bool ValidDllCheck { get; set; } = true;
    public bool BcryptEnabled { get; set; }
}

public sealed class MatrixChallengeSection
{
    public bool Enabled { get; set; } = true;
    public int MatrixSize { get; set; } = 5;
    public long PcMod { get; set; } = 4294967291;
    public long MobileMod { get; set; } = 4294967291;
    public string PcSecret { get; set; } = string.Empty;
    public string MobileSecret { get; set; } = string.Empty;
    public MatrixDeviceSection Pc { get; set; } = new();
    public MatrixDeviceSection Mobile { get; set; } = new();
}

public sealed class MatrixDeviceSection
{
    public List<int> DeviceIds { get; set; } = new();
    public long Mod { get; set; } = 4294967291;
    public string KeyFile { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
}

public sealed class EccSection
{
    public bool Enabled { get; set; }
    public string Curve { get; set; } = "NIST P-256";
}

public sealed class MultiLayerCryptoSection
{
    public bool Enabled { get; set; } = true;
    public int ChallengeTimeoutSeconds { get; set; } = 30;
    public int MaxFailures { get; set; } = 5;
}

public sealed class TelegramSection
{
    public bool Enabled { get; set; }
    public string BotToken { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    public bool LogCcu { get; set; }
}
