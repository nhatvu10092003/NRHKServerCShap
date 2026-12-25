// ============================================================================
// Tệp: Log.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Ghi nhật ký máy chủ ra màn hình và tệp theo ngày trong thư mục Logs,
//            hỗ trợ các mức thông tin, cảnh báo, lỗi và gỡ lỗi.
// ============================================================================

using System.Collections.Concurrent;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Utils;

public static class Log
{
    private static readonly object FileLock = new();
    private static readonly ConcurrentDictionary<string, byte> SeenErrors = new();

    public static void Info(string message) => Write("INFO", message, ConsoleColor.Gray);

    public static void Success(string message) => Write("OK", message, ConsoleColor.Green);

    public static void Warn(string message) => Write("WARN", message, ConsoleColor.Yellow);

    public static void Debug(string message) => Write("DEBUG", message, ConsoleColor.DarkGray);

    public static void Error(string context, Exception? exception = null)
    {
        var detail = exception is null ? context : $"{context}: {exception.Message}";
        Write("ERROR", detail, ConsoleColor.Red);
        if (exception is not null)
        {
            var key = $"{context}|{exception.GetType().Name}|{exception.StackTrace}";
            if (SeenErrors.TryAdd(key, 0))
            {
                AppendToFile($"{detail}{Environment.NewLine}{exception}");
            }
        }
    }

    public static void Error(string message) => Write("ERROR", message, ConsoleColor.Red);

    private static void Write(string level, string message, ConsoleColor color)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] [{level}] {message}";
        var previous = Console.ForegroundColor;
        try
        {
            if (!Console.IsOutputRedirected)
            {
                Console.ForegroundColor = color;
            }
            Console.WriteLine(line);
        }
        finally
        {
            if (!Console.IsOutputRedirected)
            {
                Console.ForegroundColor = previous;
            }
        }
        AppendToFile(line);
    }

    private static void AppendToFile(string line)
    {
        try
        {
            var dir = ServerPaths.LogsDirectory;
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, $"server-{DateTime.Now:yyyyMMdd}.log");
            lock (FileLock)
            {
                File.AppendAllText(file, line + Environment.NewLine);
            }
        }
        catch
        {
            // Không làm gián đoạn máy chủ nếu ghi tệp nhật ký thất bại
        }
    }
}
