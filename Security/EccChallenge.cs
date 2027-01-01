// ============================================================================
// Tệp: EccChallenge.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sinh điểm thử thách ECC trên đường cong NIST P-256 và ghi các tham số
//            đường cong cho máy khách để khởi tạo ECCAuth trước khi gửi FINISH_UPDATE.
// ============================================================================

using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using NgocRongHoanKy.Network;

namespace NgocRongHoanKy.Security;

public sealed class EccChallenge
{
    private static readonly BigInteger P = ParseHex("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF");
    private static readonly BigInteger A = ParseHex("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFC");
    private static readonly BigInteger B = ParseHex("5AC635D8AA3A93E7B3EBBD55769886BC651D06B0CC53B0F63BCE3C3E27D2604B");
    private static readonly BigInteger Gx = ParseHex("6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296");
    private static readonly BigInteger Gy = ParseHex("4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5");

    private static BigInteger ParseHex(string hex) =>
        BigInteger.Parse("0" + hex, NumberStyles.AllowHexSpecifier);

    public readonly record struct Point(BigInteger X, BigInteger Y, bool Infinity);

    private static Point Add(Point left, Point right)
    {
        if (left.Infinity) return right;
        if (right.Infinity) return left;

        BigInteger slope;
        if (left.X == right.X)
        {
            if (((left.Y + right.Y) % P + P) % P == 0)
            {
                return new Point(BigInteger.Zero, BigInteger.Zero, true);
            }
            BigInteger numerator = (3 * left.X * left.X + A) % P;
            BigInteger denominator = (2 * left.Y) % P;
            slope = numerator * ModInverse(denominator) % P;
        }
        else
        {
            BigInteger numerator = ((right.Y - left.Y) % P + P) % P;
            BigInteger denominator = ((right.X - left.X) % P + P) % P;
            slope = numerator * ModInverse(denominator) % P;
        }
        slope = (slope + P) % P;

        BigInteger x = ((slope * slope - left.X - right.X) % P + P) % P;
        BigInteger y = ((slope * (left.X - x) - left.Y) % P + P) % P;
        return new Point(x, y, false);
    }

    private static BigInteger ModInverse(BigInteger value)
    {
        BigInteger normalized = (value % P + P) % P;
        return BigInteger.ModPow(normalized, P - 2, P);
    }

    private static Point Multiply(Point point, BigInteger scalar)
    {
        Point result = new(BigInteger.Zero, BigInteger.Zero, true);
        Point addend = point;
        BigInteger k = scalar;
        while (k > 0)
        {
            if (!k.IsEven)
            {
                result = Add(result, addend);
            }
            addend = Add(addend, addend);
            k >>= 1;
        }
        return result;
    }

    private static Point MultiplyByGenerator(BigInteger scalar) =>
        Multiply(new Point(Gx, Gy, false), scalar);

    public static bool IsOnCurve(Point point)
    {
        if (point.Infinity || point.X < 0 || point.X >= P || point.Y < 0 || point.Y >= P)
        {
            return false;
        }
        BigInteger left = (point.Y * point.Y) % P;
        BigInteger right = ((point.X * point.X % P * point.X + A * point.X + B) % P + P) % P;
        return left == right;
    }

    private readonly BigInteger _secret;

    public Point ChallengePoint { get; }

    public EccChallenge()
    {
        _secret = RandomScalar();
        ChallengePoint = MultiplyByGenerator(_secret);
    }

    public bool Verify(Point r, Point s)
    {
        if (!IsOnCurve(r) || !IsOnCurve(s))
        {
            return false;
        }
        Point expected = Multiply(r, _secret);
        return !expected.Infinity && expected.X == s.X && expected.Y == s.Y;
    }

    private static BigInteger RandomScalar()
    {
        Span<byte> bytes = stackalloc byte[32];
        BigInteger scalar;
        do
        {
            RandomNumberGenerator.Fill(bytes);
            scalar = new BigInteger(bytes, isUnsigned: true, isBigEndian: true) % (P - 1);
        }
        while (scalar <= 0);
        return scalar;
    }

    private static void WriteBigInt(FastDataOutputStream writer, BigInteger value)
    {
        byte[] bytes = value.ToByteArray(isUnsigned: true, isBigEndian: true);
        writer.WriteInt(bytes.Length);
        writer.Write(bytes, 0, bytes.Length);
    }

    public void WriteChallenge(FastDataOutputStream writer)
    {
        WriteBigInt(writer, P);
        WriteBigInt(writer, A);
        WriteBigInt(writer, B);
        WriteBigInt(writer, Gx);
        WriteBigInt(writer, Gy);
        WriteBigInt(writer, ChallengePoint.X);
        WriteBigInt(writer, ChallengePoint.Y);
    }
}
