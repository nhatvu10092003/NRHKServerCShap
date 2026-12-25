// ============================================================================
// Tệp: JavaTime.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Cung cấp mốc thời gian theo mili-giây tính từ Unix epoch theo giờ UTC,
//            tương thích hoàn toàn với giá trị thời gian lưu trong cơ sở dữ liệu.
// ============================================================================

namespace NgocRongHoanKy.Utils;

public static class JavaTime
{
    public static long CurrentTimeMillis() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public static DateTime FromMillis(long millis) =>
        DateTimeOffset.FromUnixTimeMilliseconds(millis).LocalDateTime;

    public static long ToMillis(DateTime time) =>
        new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Local)).ToUnixTimeMilliseconds();
}
