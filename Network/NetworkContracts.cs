// ============================================================================
// Tệp: ISession.cs / IService.cs / IMessageHandler.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Khai báo các giao diện chuẩn cho phiên kết nối, dịch vụ gửi/nhận gói tin
//            và bộ xử lý lệnh; giúp tách biệt tầng mạng khỏi tầng nghiệp vụ game.
// ============================================================================

namespace NgocRongHoanKy.Network;

public interface ISession
{
    bool IsConnected { get; }
    void SetHandler(IMessageHandler messageHandler);
    void SendMessage(Message message);
    void SetService(IService service);
    void Close();
    void Disconnect();
}

public interface IService
{
    void Close();
}

public interface IMessageHandler
{
    void SetService(IService service);
    void SetChar(Game.Players.Player player);
    void OnMessage(Message message);
    void OnConnectOk();
    void OnDisconnected();
    void Close();
}
