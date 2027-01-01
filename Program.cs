// ============================================================================
// Tệp: Program.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điểm vào chương trình: hiển thị thông tin máy chủ, khởi động máy chủ
//            Ngọc Rồng Hoàn Ký, theo dõi bàn phím điều khiển và dừng an toàn.
// ============================================================================

using System.Text;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        PrintBanner();

        string? configDir = args.Length > 0 ? args[0] : null;
        try
        {
            DragonBallServer.Current.Start(configDir);
        }
        catch (Exception ex)
        {
            Log.Error("Khởi động máy chủ thất bại", ex);
            Console.WriteLine("Nhấn Enter để thoát...");
            try { Console.ReadLine(); } catch { }
            return;
        }

        using var quitEvent = new ManualResetEventSlim(false);
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            quitEvent.Set();
        };

        var consoleTask = Task.Run(() => ConsoleLoop(quitEvent));
        await Task.Run(() => quitEvent.Wait());

        DragonBallServer.Current.Stop();
        try { await consoleTask.WaitAsync(TimeSpan.FromSeconds(1)); } catch { }
    }

    private static void PrintBanner()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("==============================================================");
        Console.WriteLine("                 NGỌC RỒNG HOÀN KÝ SERVER");
        Console.WriteLine("                 Nền tảng: C# / .NET 10");
        Console.WriteLine("                 Tác giả: Nhật Vũ");
        Console.WriteLine("                 Điện thoại: 0348253995");
        Console.WriteLine("                 Email: nhatvu.nvstudio@gmail.com");
        Console.WriteLine("==============================================================");
        Console.ResetColor();
    }

    private static void ConsoleLoop(ManualResetEventSlim quitEvent)
    {
        while (!quitEvent.IsSet)
        {
            string? line = Console.ReadLine();
            if (line is null)
            {
                return;
            }
            line = line.Trim();
            if (line.Length == 0)
            {
                continue;
            }
            string[] parts = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            string command = parts[0].ToLowerInvariant();
            string argument = parts.Length > 1 ? parts[1] : string.Empty;
            try
            {
                switch (command)
                {
                    case "help":
                    case "?":
                        Console.WriteLine("Lệnh: help | online | ping | test | save | reloadmaps | chat <nội dung> | big <nội dung> | confirm | sendtele | stop");
                        break;
                    case "reloadmaps":
                        if (ServerData.Current is null)
                        {
                            Console.WriteLine("❌ Dữ liệu máy chủ chưa sẵn sàng.");
                            break;
                        }
                        if (ServerData.Current.ReloadMaps(out string reloadMessage))
                        {
                            Console.WriteLine($"✅ {reloadMessage}");
                        }
                        else
                        {
                            Console.WriteLine($"❌ {reloadMessage}");
                        }
                        break;
                    case "online":
                        Console.WriteLine($"Đang online: {SessionManager.GetOnlinePlayerCount()} người chơi, {SessionManager.AllSessions.Count} kết nối.");
                        break;
                    case "ping":
                        Console.WriteLine($"✅ Server phản hồi: {SessionManager.AllSessions.Count} sessions active, {SessionManager.GetOnlinePlayerCount()} người chơi online");
                        break;
                    case "save":
                        SessionManager.SaveAll();
                        Console.WriteLine("Đã lưu dữ liệu người chơi.");
                        break;
                    case "test":
                        try
                        {
                            long onlineCount = SessionManager.GetOnlinePlayerCount();
                            int sessionCount = (int)SessionManager.AllSessions.Count;
                            Console.WriteLine($"🔍 Test kết nối:");
                            Console.WriteLine($"   - Sessions active: {sessionCount}");
                            Console.WriteLine($"   - Players online: {onlineCount}");
                            Console.WriteLine($"   - Server: {(onlineCount >= 0 ? "✅ Đang chạy" : "❌ Lỗi")} cổng 14445");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"❌ Lỗi test: {ex.Message}");
                        }
                        break;
                    case "chat":
                        if (argument.Length > 0)
                        {
                            SessionManager.ServerMessage(argument);
                        }
                        break;
                    case "big":
                        if (argument.Length > 0)
                        {
                            SessionManager.AddBigMessageAll(argument);
                        }
                        break;
                    case "confirm":
                        SessionManager.SendConfirmToAll();
                        Console.WriteLine("Đã gửi xác nhận phiên.");
                        break;
                    case "sendtele":
                        TelegramNotifier.SendCcuInBackground();
                        Console.WriteLine("Đang gửi thông báo CCU tới Telegram.");
                        break;
                    case "stop":
                    case "exit":
                        quitEvent.Set();
                        break;
                    default:
                        Console.WriteLine("Không rõ lệnh. Gõ help để xem danh sách lệnh.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Lệnh console '{command}'", ex);
            }
        }
    }
}
