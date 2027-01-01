// ============================================================================
// Tệp: Program.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điểm vào chương trình: hiển thị thông tin máy chủ, khởi động máy chủ
//            Ngọc Rồng Hoàn Ký, theo dõi bàn phím điều khiển và dừng an toàn.
// ============================================================================

using System.Runtime.InteropServices;
using System.Text;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy;

internal static class Program
{
    private static ManualResetEventSlim? _quitEvent;
    private static int _shutdownStarted;
    private static readonly ConsoleCtrlDelegate ConsoleCtrlHandlerRef = ConsoleCtrlHandler;

    private delegate bool ConsoleCtrlDelegate(uint ctrlType);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleCtrlHandler(ConsoleCtrlDelegate? handlerRoutine, bool add);

    private static async Task Main(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { }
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

        _quitEvent = new ManualResetEventSlim(false);
        Console.CancelKeyPress += (_, e) =>
        {
            // Giữ tiến trình sống để tự dừng an toàn thay vì bị hủy ngang.
            e.Cancel = true;
            RequestShutdown("Ctrl+C/Ctrl+Break");
        };
        RegisterConsoleCloseHandler();
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try { DragonBallServer.Current.Stop(); } catch { }
        };

        var consoleTask = Task.Run(() => ConsoleLoop(_quitEvent));
        await Task.Run(() => _quitEvent.Wait());

        await ShutdownAsync();
        try { await consoleTask.WaitAsync(TimeSpan.FromSeconds(1)); } catch { }

        // Bảo đảm tiến trình kết thúc và nhả cổng 14445 kể cả khi còn task/thread nền.
        Environment.Exit(0);
    }

    /// <summary>Đánh dấu yêu cầu dừng đúng một lần; mọi luồng gọi đều an toàn.</summary>
    private static void RequestShutdown(string reason)
    {
        if (Interlocked.Exchange(ref _shutdownStarted, 1) == 1)
        {
            return;
        }
        try { Log.Info($"Nhận tín hiệu dừng máy chủ ({reason})."); } catch { }
        try { _quitEvent?.Set(); } catch { }
    }

    /// <summary>Dừng server có giới hạn thời gian để không bị treo khi đóng console.</summary>
    private static async Task ShutdownAsync()
    {
        try
        {
            var stopTask = Task.Run(() =>
            {
                try { DragonBallServer.Current.Stop(); }
                catch (Exception ex) { try { Log.Error("Shutdown.Stop", ex); } catch { } }
            });
            var finished = await Task.WhenAny(stopTask, Task.Delay(TimeSpan.FromSeconds(8)));
            if (!ReferenceEquals(finished, stopTask))
            {
                try { Log.Warn("Dừng máy chủ quá 8 giây, buộc thoát để nhả cổng."); } catch { }
            }
        }
        catch { }
    }

    private static void RegisterConsoleCloseHandler()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        try
        {
            SetConsoleCtrlHandler(ConsoleCtrlHandlerRef, true);
        }
        catch (Exception ex)
        {
            try { Log.Warn("Không đăng ký được console close handler: " + ex.Message); } catch { }
        }
    }

    /// <summary>
    /// Bắt các sự kiện đóng console/đăng xuất/tắt máy. CTRL_C/BREAK để CancelKeyPress xử lý;
    /// riêng CLOSE/LOGOFF/SHUTDOWN hệ thống chỉ cấp thời gian ngắn nên tự dừng và thoát ngay.
    /// </summary>
    private static bool ConsoleCtrlHandler(uint ctrlType)
    {
        switch (ctrlType)
        {
            case 0: // CTRL_C_EVENT
            case 1: // CTRL_BREAK_EVENT
                RequestShutdown("console Ctrl");
                return false; // để CancelKeyPress chạy và giữ tiến trình tới khi dừng xong
            case 2: // CTRL_CLOSE_EVENT
            case 5: // CTRL_LOGOFF_EVENT
            case 6: // CTRL_SHUTDOWN_EVENT
                RequestShutdown("console close/logoff/shutdown");
                try { DragonBallServer.Current.Stop(); } catch { }
                Environment.Exit(0);
                return true;
            default:
                return false;
        }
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
        Console.WriteLine("                 Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        Console.WriteLine("==============================================================");
        Console.ResetColor();
    }

    private static void ConsoleLoop(ManualResetEventSlim quitEvent)
    {
        while (!quitEvent.IsSet)
        {
            string? line;
            try
            {
                line = Console.ReadLine();
            }
            catch (Exception ex)
            {
                // Không có console/input hợp lệ hoặc pipe đầu vào bị đóng.
                // Dừng luôn để không để tiến trình mồ côi giữ cổng 14445.
                try { Log.Warn("Console input không đọc được: " + ex.Message); } catch { }
                RequestShutdown("console input lỗi");
                return;
            }
            if (line is null)
            {
                // Console/terminal/pipe đầu vào đã đóng (bao gồm cả bấm X cửa sổ).
                // Dừng server thay vì để Main chờ vô hạn và giữ cổng.
                RequestShutdown("console stdin closed");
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
                        RequestShutdown("lệnh console stop/exit");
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
