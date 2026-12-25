// ============================================================================
// Tệp: FastDataOutputStream.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Ghi dữ liệu nhị phân theo thứ tự big-endian (byte, short, int, long,
//            float, double, chuỗi UTF-8 có tiền tố độ dài 2 byte, mảng dữ liệu)
//            đúng chuẩn gói tin mà máy khách Ngọc Rồng Hoàn Ký mong đợi.
// ============================================================================

using System.Buffers.Binary;
using System.Text;

namespace NgocRongHoanKy.Network;

public sealed class FastDataOutputStream : IDisposable
{
    private readonly Stream _output;
    private readonly bool _leaveOpen;
    private bool _disposed;

    public FastDataOutputStream(Stream output, bool leaveOpen = true)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _leaveOpen = leaveOpen;
    }

    public void WriteByte(int value)
    {
        _output.WriteByte((byte)value);
    }

    public void WriteBoolean(bool value)
    {
        _output.WriteByte(value ? (byte)1 : (byte)0);
    }

    public void WriteShort(int value)
    {
        Span<byte> buffer = stackalloc byte[2];
        BinaryPrimitives.WriteInt16BigEndian(buffer, (short)value);
        _output.Write(buffer);
    }

    public void WriteInt(int value)
    {
        Span<byte> buffer = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(buffer, value);
        _output.Write(buffer);
    }

    public void WriteLong(long value)
    {
        Span<byte> buffer = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(buffer, value);
        _output.Write(buffer);
    }

    public void WriteFloat(float value)
    {
        WriteInt(BitConverter.SingleToInt32Bits(value));
    }

    public void WriteDouble(double value)
    {
        WriteLong(BitConverter.DoubleToInt64Bits(value));
    }

    public void WriteChar(int value)
    {
        WriteShort(value);
    }

    public void WriteUTF(string? value)
    {
        if (value is null)
        {
            WriteShort(-1);
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        if (bytes.Length > ushort.MaxValue)
        {
            throw new InvalidOperationException($"Chuỗi UTF vượt quá giới hạn 65535 byte: {bytes.Length}");
        }
        WriteShort(bytes.Length);
        Write(bytes, 0, bytes.Length);
    }

    public void Write(byte[] value) => Write(value, 0, value.Length);

    public void Write(byte[] value, int offset, int length)
    {
        ArgumentNullException.ThrowIfNull(value);
        _output.Write(value, offset, length);
    }

    public void WriteInts(short[]? values)
    {
        if (values is null)
        {
            WriteInt(-1);
            return;
        }
        WriteInt(values.Length);
        foreach (var value in values)
        {
            WriteInt(value);
        }
    }

    public void WriteInts(int[]? values)
    {
        if (values is null)
        {
            WriteInt(-1);
            return;
        }
        WriteInt(values.Length);
        foreach (var value in values)
        {
            WriteInt(value);
        }
    }

    public void WriteLongs(long[]? values)
    {
        if (values is null)
        {
            WriteInt(-1);
            return;
        }
        WriteInt(values.Length);
        foreach (var value in values)
        {
            WriteLong(value);
        }
    }

    public void WriteUTFs(string?[]? values)
    {
        if (values is null)
        {
            WriteInt(-1);
            return;
        }
        WriteInt(values.Length);
        foreach (var value in values)
        {
            WriteUTF(value);
        }
    }

    public void WriteBooleans(bool[]? values)
    {
        if (values is null)
        {
            WriteInt(-1);
            return;
        }
        WriteInt(values.Length);
        if (values.Length <= 32)
        {
            foreach (var value in values)
            {
                WriteBoolean(value);
            }
            return;
        }

        int currentByte = 0;
        int bitPosition = 0;
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i])
            {
                currentByte |= 1 << bitPosition;
            }
            bitPosition++;
            if (bitPosition == 8 || i == values.Length - 1)
            {
                WriteByte(currentByte);
                currentByte = 0;
                bitPosition = 0;
            }
        }
    }

    public void Flush() => _output.Flush();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        Flush();
        if (!_leaveOpen)
        {
            _output.Dispose();
        }
    }
}
