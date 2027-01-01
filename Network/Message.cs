// ============================================================================
// Tệp: Message.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Biểu diễn một gói tin giao thức gồm mã lệnh và phần dữ liệu; cung cấp
//            bộ ghi (Writer) để tạo gói gửi đi và bộ đọc (Reader) để phân tích gói nhận.
// ============================================================================

namespace NgocRongHoanKy.Network;

public sealed class Message : IDisposable
{
    private readonly MemoryStream _writeBuffer;
    private readonly FastDataOutputStream _writer;
    private MemoryStream? _readBuffer;
    private FastDataInputStream? _reader;
    private byte[]? _outboundPayload;

    public byte Command { get; set; }

    public Message(int command) : this((byte)command)
    {
    }

    public Message(byte command)
    {
        Command = command;
        _writeBuffer = new MemoryStream(256);
        _writer = new FastDataOutputStream(_writeBuffer, leaveOpen: true);
    }

    public Message(byte command, byte[] data)
    {
        Command = command;
        _writeBuffer = new MemoryStream(256);
        _writer = new FastDataOutputStream(_writeBuffer, leaveOpen: true);
        _readBuffer = new MemoryStream(data, writable: false);
        _reader = new FastDataInputStream(_readBuffer, leaveOpen: true);
    }

    public FastDataInputStream Reader =>
        _reader ?? throw new InvalidOperationException("Gói tin này không có dữ liệu để đọc.");

    public FastDataOutputStream Writer => _writer;

    public byte[] GetData() => _outboundPayload ?? _writeBuffer.ToArray();

    public static Message FromOutboundPayload(byte command, byte[] payload)
    {
        var message = new Message(command);
        message._outboundPayload = payload;
        return message;
    }

    public void Cleanup()
    {
        _writer.Flush();
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _writer.Dispose();
        _readBuffer?.Dispose();
        _writeBuffer.Dispose();
    }
}
