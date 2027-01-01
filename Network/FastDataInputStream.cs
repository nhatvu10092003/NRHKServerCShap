// ============================================================================
// Tệp: FastDataInputStream.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Đọc dữ liệu nhị phân đúng chuẩn big-endian từ gói tin máy khách
//            (byte, short, int, long, float, double, chuỗi UTF-8, mảng dữ liệu).
// ============================================================================

using System.Buffers.Binary;
using System.Text;

namespace NgocRongHoanKy.Network;

public sealed class FastDataInputStream : IDisposable
{
    private readonly Stream _input;
    private readonly bool _leaveOpen;
    private bool _disposed;

    public FastDataInputStream(Stream input, bool leaveOpen = true)
    {
        _input = input ?? throw new ArgumentNullException(nameof(input));
        _leaveOpen = leaveOpen;
    }

    public int Available => (int)Math.Max(0, _input.Length - _input.Position);

    public long SavePosition() => _input.Position;

    public void RestorePosition(long position) => _input.Position = position;

    public byte ReadByte()
    {
        int value = _input.ReadByte();
        if (value < 0)
        {
            throw new EndOfStreamException("Hết dữ liệu khi đang đọc gói tin.");
        }
        return (byte)value;
    }

    public bool ReadBoolean() => ReadByte() != 0;

    public short ReadShort()
    {
        Span<byte> buffer = stackalloc byte[2];
        ReadExactly(buffer);
        return BinaryPrimitives.ReadInt16BigEndian(buffer);
    }

    public int ReadInt()
    {
        Span<byte> buffer = stackalloc byte[4];
        ReadExactly(buffer);
        return BinaryPrimitives.ReadInt32BigEndian(buffer);
    }

    public long ReadLong()
    {
        Span<byte> buffer = stackalloc byte[8];
        ReadExactly(buffer);
        return BinaryPrimitives.ReadInt64BigEndian(buffer);
    }

    public float ReadFloat() => BitConverter.Int32BitsToSingle(ReadInt());

    public double ReadDouble() => BitConverter.Int64BitsToDouble(ReadLong());

    public char ReadChar() => (char)ReadShort();

    public string? ReadUTF()
    {
        int length = ReadShort() & 0xFFFF;
        if (length == 0)
        {
            return string.Empty;
        }
        var bytes = new byte[length];
        ReadFully(bytes);
        return Encoding.UTF8.GetString(bytes);
    }

    public void ReadFully(byte[] buffer) => ReadFully(buffer, 0, buffer.Length);

    public void ReadFully(byte[] buffer, int offset, int length)
    {
        if (length == 0)
        {
            return;
        }
        try
        {
            ReadExactly(buffer.AsSpan(offset, length));
        }
        catch (EndOfStreamException)
        {
            throw new EndOfStreamException("Hết dữ liệu khi đang đọc gói tin.");
        }
    }

    public int ReadUnsignedByte() => ReadByte();

    public int ReadUnsignedShort() => ReadShort() & 0xFFFF;

    public int Read()
    {
        try
        {
            return ReadByte();
        }
        catch (EndOfStreamException)
        {
            return -1;
        }
    }

    public int Read(byte[] buffer, int offset, int length)
    {
        if (length == 0)
        {
            return 0;
        }

        int total = 0;
        while (total < length)
        {
            int read = _input.Read(buffer, offset + total, length - total);
            if (read <= 0)
            {
                return total == 0 ? -1 : total;
            }
            total += read;
        }
        return total;
    }

    public long Skip(long count)
    {
        long remaining = count;
        var scratch = new byte[(int)Math.Min(count, 8192)];
        while (remaining > 0)
        {
            int read = _input.Read(scratch, 0, (int)Math.Min(scratch.Length, remaining));
            if (read <= 0)
            {
                break;
            }
            remaining -= read;
        }
        return count - remaining;
    }

    public int[]? ReadInts()
    {
        int length = ReadInt();
        if (length == -1)
        {
            return null;
        }
        ValidateArrayLength(length);
        var result = new int[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = ReadInt();
        }
        return result;
    }

    public long[]? ReadLongs()
    {
        int length = ReadInt();
        if (length == -1)
        {
            return null;
        }
        ValidateArrayLength(length);
        var result = new long[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = ReadLong();
        }
        return result;
    }

    public string?[]? ReadUTFs()
    {
        int length = ReadInt();
        if (length == -1)
        {
            return null;
        }
        ValidateArrayLength(length);
        var result = new string?[length];
        for (int i = 0; i < length; i++)
        {
            short stringLength = ReadShort();
            result[i] = stringLength == -1 ? null : ReadUTF();
        }
        return result;
    }

    public bool[]? ReadBooleans()
    {
        int length = ReadInt();
        if (length == -1)
        {
            return null;
        }
        ValidateArrayLength(length);
        var result = new bool[length];
        if (length <= 32)
        {
            for (int i = 0; i < length; i++)
            {
                result[i] = ReadBoolean();
            }
            return result;
        }

        int currentByte = 0;
        int bitPosition = 0;
        for (int i = 0; i < length; i++)
        {
            if (bitPosition == 0)
            {
                currentByte = ReadByte();
            }
            result[i] = ((currentByte >> bitPosition) & 1) == 1;
            bitPosition = (bitPosition + 1) % 8;
        }
        return result;
    }

    private void ReadExactly(Span<byte> buffer)
    {
        int total = 0;
        while (total < buffer.Length)
        {
            int read = _input.Read(buffer[total..]);
            if (read <= 0)
            {
                throw new EndOfStreamException("Hết dữ liệu khi đang đọc gói tin.");
            }
            total += read;
        }
    }

    private static void ValidateArrayLength(int length)
    {
        if (length < 0 || length > 1_000_000)
        {
            throw new IOException($"Độ dài mảng không hợp lệ: {length}");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        if (!_leaveOpen)
        {
            _input.Dispose();
        }
    }
}
