// ============================================================================
// Tệp: ServerStats.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Theo dõi số lượng phiên kết nối theo địa chỉ IP và trạng thái vận hành
//            của máy chủ (bảo trì, phiên đang chơi, thống kê truy cập).
// ============================================================================

using System.Collections.Concurrent;

namespace NgocRongHoanKy.Server;

public static class ServerStats
{
    private static readonly ConcurrentDictionary<string, int> IpSessionCounts = new();

    public static int GetIpSessionCount(string ip) =>
        IpSessionCounts.TryGetValue(ip, out var count) ? count : 0;

    public static void IncrementIp(string ip) =>
        IpSessionCounts.AddOrUpdate(ip, 1, (_, old) => old + 1);

    public static void DecrementIp(string ip)
    {
        IpSessionCounts.AddOrUpdate(ip, 0, (_, old) => Math.Max(0, old - 1));
        if (IpSessionCounts.TryGetValue(ip, out var count) && count <= 0)
        {
            IpSessionCounts.TryRemove(ip, out _);
        }
    }

    public static int TotalSessions => IpSessionCounts.Values.Sum();
}
