// ============================================================================
// Tệp: MultiLayerCryptoSystem.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sinh challenge và xác minh phản hồi xác thực đa lớp (5 lớp:
//            VRF, Commitment, ECC, Pairing, Zero-Knowledge) cho máy khách,
//            chuyển thể từ MultiLayerCryptoSystem.java của bản HoiUc.
// ============================================================================

using System.Numerics;
using System.Security.Cryptography;

namespace NgocRongHoanKy.Security;

/// <summary>Kết quả xác minh đa lớp trả về máy khách.</summary>
public sealed record MultiLayerVerificationResult(bool Success, string Message, long VerificationTime);

/// <summary>Dữ liệu challenge của một lớp (dạng số nguyên lớn).</summary>
public sealed record MultiLayerVrfChallenge(BigInteger P, BigInteger Q, BigInteger G, BigInteger Y, BigInteger X);

/// <summary>Dữ liệu challenge của lớp Commitment.</summary>
public sealed record MultiLayerCommitmentChallenge(
    BigInteger P, BigInteger Q, BigInteger G, BigInteger[] Challenges, BigInteger[] Commitments);

/// <summary>Một điểm ECC (tọa độ mô phỏng theo cách tính của hệ thống gốc).</summary>
public sealed record MultiLayerEccPoint(BigInteger X, BigInteger Y);

/// <summary>Dữ liệu challenge của lớp ECC.</summary>
public sealed record MultiLayerEccChallenge(
    BigInteger P, BigInteger A, BigInteger B, BigInteger Gx, BigInteger Gy,
    BigInteger[] Scalars, MultiLayerEccPoint[] Points);

/// <summary>Dữ liệu challenge của lớp Pairing (mô phỏng).</summary>
public sealed record MultiLayerPairingChallenge(BigInteger[] Group1Elements, BigInteger[] Group2Elements);

/// <summary>Dữ liệu challenge của lớp Zero-Knowledge.</summary>
public sealed record MultiLayerZkChallenge(
    BigInteger P, BigInteger Q, BigInteger G, BigInteger H, BigInteger Commitment, BigInteger Secret);

/// <summary>Toàn bộ challenge của một phiên xác thực đa lớp.</summary>
public sealed record MultiLayerChallengeData(
    string ChallengeId, long Timestamp,
    MultiLayerVrfChallenge VrfChallenge,
    MultiLayerCommitmentChallenge CommitmentChallenge,
    MultiLayerEccChallenge EccChallenge,
    MultiLayerPairingChallenge PairingChallenge,
    MultiLayerZkChallenge ZkChallenge);

/// <summary>Phản hồi của máy khách cho cả 5 lớp.</summary>
public sealed record MultiLayerClientResponse(
    string ChallengeId,
    BigInteger VrfProof,
    BigInteger[] CommitmentProofs,
    MultiLayerEccPoint[] EccResults,
    BigInteger PairingResult,
    BigInteger ZkProof,
    BigInteger ZkChallenge);

/// <summary>Sinh challenge dùng chung của máy chủ và xác minh phản hồi 5 lớp.</summary>
public static class MultiLayerCryptoSystem
{
    private const int PrimeBits = 512;
    private const int VrfProofBits = 256;
    private const int CommitmentLayers = 1;
    private const int CommitmentBits = 160;
    private const int EccOperations = 3;

    private static readonly BigInteger EccP = ParseHex("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF");
    private static readonly BigInteger EccA = ParseHex("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFC");
    private static readonly BigInteger EccB = ParseHex("5AC635D8AA3A93E7B3EBBD55769886BC651D06B0CC53B0F63BCE3C3E27D2604B");
    private static readonly BigInteger EccGx = ParseHex("6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296");
    private static readonly BigInteger EccGy = ParseHex("4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5");

    private static MultiLayerChallengeData? _serverChallenge;
    private static readonly object ChallengeLock = new();

    private static BigInteger ParseHex(string hex) =>
        BigInteger.Parse("0" + hex, System.Globalization.NumberStyles.AllowHexSpecifier);

    /// <summary>Khởi tạo challenge dùng chung duy nhất của máy chủ (như bản Java).</summary>
    public static void Init()
    {
        _serverChallenge = GenerateChallengeData();
    }

    /// <summary>Lấy challenge của máy chủ; tự khởi tạo đồng bộ nếu nền chưa xong.</summary>
    public static MultiLayerChallengeData GetChallenge()
    {
        lock (ChallengeLock)
        {
            _serverChallenge ??= GenerateChallengeData();
            return _serverChallenge;
        }
    }

    /// <summary>Khởi tạo challenge trên luồng nền để không chậm khởi động máy chủ.</summary>
    public static void BeginInitialize()
    {
        _ = Task.Run(() =>
        {
            try
            {
                lock (ChallengeLock)
                {
                    _serverChallenge ??= GenerateChallengeData();
                }
                Utils.Log.Info("MultiLayer challenge sẵn sàng");
            }
            catch (Exception ex)
            {
                Utils.Log.Warn($"Không khởi tạo được MultiLayer: {ex.Message}");
            }
        });
    }

    private static MultiLayerChallengeData GenerateChallengeData()
    {
        return new MultiLayerChallengeData(
            Guid.NewGuid().ToString(),
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreateVrfChallenge(),
            CreateCommitmentChallenge(),
            CreateEccChallenge(),
            CreatePairingChallenge(),
            CreateZkChallenge());
    }

    /// <summary>Xác minh phản hồi của máy khách qua cả 5 lớp.</summary>
    public static MultiLayerVerificationResult VerifyResponse(string challengeId, MultiLayerClientResponse response)
    {
        long start = Environment.TickCount64;
        MultiLayerChallengeData challenge = GetChallenge();
        if (!string.Equals(challenge.ChallengeId, challengeId, StringComparison.Ordinal))
        {
            return new MultiLayerVerificationResult(false, "Challenge not found or expired", 0);
        }

        try
        {
            if (!VerifyVrfLayer(challenge.VrfChallenge, response.VrfProof))
            {
                return new MultiLayerVerificationResult(false, "VRF verification failed", Environment.TickCount64 - start);
            }
            if (!VerifyCommitmentLayer(challenge.CommitmentChallenge, response.CommitmentProofs))
            {
                return new MultiLayerVerificationResult(false, "Commitment verification failed", Environment.TickCount64 - start);
            }
            if (!VerifyEccLayer(challenge.EccChallenge, response.EccResults))
            {
                return new MultiLayerVerificationResult(false, "ECC verification failed", Environment.TickCount64 - start);
            }
            if (!VerifyPairingLayer(challenge.PairingChallenge, response.PairingResult))
            {
                return new MultiLayerVerificationResult(false, "Pairing verification failed", Environment.TickCount64 - start);
            }
            if (!VerifyZkLayer(challenge.ZkChallenge, response.ZkProof, response.ZkChallenge))
            {
                return new MultiLayerVerificationResult(false, "ZK verification failed", Environment.TickCount64 - start);
            }
            return new MultiLayerVerificationResult(true, "All layers verified successfully", Environment.TickCount64 - start);
        }
        catch (Exception ex)
        {
            return new MultiLayerVerificationResult(false, $"Verification error: {ex.Message}", Environment.TickCount64 - start);
        }
    }

    // ==================== Lớp 1: VRF ====================

    private static MultiLayerVrfChallenge CreateVrfChallenge()
    {
        BigInteger p = GenerateSafePrime(PrimeBits);
        BigInteger q = (p - BigInteger.One) / 2;
        BigInteger g = FindGenerator(p, q);
        BigInteger x = RandomBits(VrfProofBits) % q;
        BigInteger y = BigInteger.ModPow(g, x, p);
        return new MultiLayerVrfChallenge(p, q, g, y, x);
    }

    private static bool VerifyVrfLayer(MultiLayerVrfChallenge challenge, BigInteger proof) =>
        BigInteger.ModPow(challenge.G, proof, challenge.P) == challenge.Y;

    // ==================== Lớp 2: Commitment ====================

    private static MultiLayerCommitmentChallenge CreateCommitmentChallenge()
    {
        BigInteger p = GenerateSafePrime(CommitmentBits);
        BigInteger q = (p - BigInteger.One) / 2;
        BigInteger g = FindGenerator(p, q);
        var challenges = new BigInteger[CommitmentLayers];
        var commitments = new BigInteger[CommitmentLayers];
        for (int i = 0; i < CommitmentLayers; i++)
        {
            challenges[i] = RandomBits(PrimeBits) % q;
            commitments[i] = BigInteger.ModPow(g, challenges[i], p);
        }
        return new MultiLayerCommitmentChallenge(p, q, g, challenges, commitments);
    }

    private static bool VerifyCommitmentLayer(MultiLayerCommitmentChallenge challenge, BigInteger[] proofs)
    {
        if (proofs.Length < CommitmentLayers)
        {
            return false;
        }
        for (int i = 0; i < CommitmentLayers; i++)
        {
            if (BigInteger.ModPow(challenge.G, proofs[i], challenge.P) != challenge.Commitments[i])
            {
                return false;
            }
        }
        return true;
    }

    // ==================== Lớp 3: ECC ====================

    private static MultiLayerEccChallenge CreateEccChallenge()
    {
        var scalars = new BigInteger[EccOperations];
        var points = new MultiLayerEccPoint[EccOperations];
        for (int i = 0; i < EccOperations; i++)
        {
            scalars[i] = RandomBits(256) % EccP;
            points[i] = new MultiLayerEccPoint(EccGx, EccGy);
        }
        return new MultiLayerEccChallenge(EccP, EccA, EccB, EccGx, EccGy, scalars, points);
    }

    private static bool VerifyEccLayer(MultiLayerEccChallenge challenge, MultiLayerEccPoint[] results)
    {
        if (results.Length < EccOperations)
        {
            return false;
        }
        for (int i = 0; i < EccOperations; i++)
        {
            // Phép nhân "điểm" mô phỏng của hệ gốc: lũy thừa từng tọa độ modulo p.
            var expected = ScalarMultiply(challenge.Points[i], challenge.Scalars[i], challenge.P);
            if (!expected.Equals(results[i]))
            {
                return false;
            }
        }
        return true;
    }

    private static MultiLayerEccPoint ScalarMultiply(MultiLayerEccPoint point, BigInteger scalar, BigInteger p) =>
        new(BigInteger.ModPow(point.X, scalar, p), BigInteger.ModPow(point.Y, scalar, p));

    // ==================== Lớp 4: Pairing (mô phỏng) ====================

    private static MultiLayerPairingChallenge CreatePairingChallenge()
    {
        var group1 = new BigInteger[2];
        var group2 = new BigInteger[2];
        for (int i = 0; i < 2; i++)
        {
            group1[i] = RandomBits(256);
            group2[i] = RandomBits(256);
        }
        return new MultiLayerPairingChallenge(group1, group2);
    }

    private static bool VerifyPairingLayer(MultiLayerPairingChallenge challenge, BigInteger pairingResult)
    {
        BigInteger expected = challenge.Group1Elements[0] * challenge.Group1Elements[1]
            + challenge.Group2Elements[0] * challenge.Group2Elements[1];
        return pairingResult == expected;
    }

    // ==================== Lớp 5: Zero-Knowledge ====================

    private static MultiLayerZkChallenge CreateZkChallenge()
    {
        BigInteger p = GenerateSafePrime(PrimeBits);
        BigInteger q = (p - BigInteger.One) / 2;
        BigInteger g = FindGenerator(p, q);
        BigInteger h = FindGenerator(p, q);
        BigInteger secret = RandomBits(PrimeBits) % q;
        BigInteger commitment = BigInteger.ModPow(g, secret, p);
        return new MultiLayerZkChallenge(p, q, g, h, commitment, secret);
    }

    private static bool VerifyZkLayer(MultiLayerZkChallenge challenge, BigInteger proof, BigInteger responseChallenge)
    {
        BigInteger leftSide = BigInteger.ModPow(challenge.G, proof, challenge.P);
        BigInteger rightSide = challenge.Commitment * BigInteger.ModPow(challenge.H, responseChallenge, challenge.P)
            % challenge.P;
        return leftSide == rightSide;
    }

    // ==================== Sinh số nguyên tố an toàn ====================

    private static readonly long[] SievePrimes = BuildSievePrimes(541);

    private static long[] BuildSievePrimes(int limit)
    {
        var composite = new bool[limit + 1];
        var primes = new List<long>();
        for (long i = 2; i <= limit; i++)
        {
            if (composite[i]) continue;
            primes.Add(i);
            for (long j = i * i; j <= limit; j += i) composite[j] = true;
        }
        return primes.ToArray();
    }

    private static BigInteger GenerateSafePrime(int bits)
    {
        while (true)
        {
            BigInteger p = RandomOddWithBits(bits);
            // q = (p-1)/2 là số nguyên tố lẻ ⇒ p ≡ 3 (mod 4).
            if (p % 4 != 3)
            {
                continue;
            }
            BigInteger q = (p - BigInteger.One) / 2;
            bool sieved = false;
            foreach (long sp in SievePrimes)
            {
                if (p % sp == 0 || q % sp == 0)
                {
                    sieved = true;
                    break;
                }
            }
            if (sieved)
            {
                continue;
            }
            if (IsProbablePrime(p, 8) && IsProbablePrime(q, 8)
                && IsProbablePrime(p, 40) && IsProbablePrime(q, 40))
            {
                return p;
            }
        }
    }

    private static BigInteger FindGenerator(BigInteger p, BigInteger q)
    {
        while (true)
        {
            BigInteger g = RandomBits(p.ToByteArray(isUnsigned: true, isBigEndian: true).Length * 8) % p;
            if (g == BigInteger.Zero || g == BigInteger.One)
            {
                continue;
            }
            if (BigInteger.ModPow(g, q, p) == BigInteger.One)
            {
                return g;
            }
        }
    }

    private static BigInteger RandomBits(int bits)
    {
        int byteCount = (bits + 7) / 8;
        byte[] bytes = new byte[byteCount];
        RandomNumberGenerator.Fill(bytes);
        int excess = byteCount * 8 - bits;
        if (excess > 0)
        {
            bytes[0] &= (byte)(0xFF >> excess);
        }
        return new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
    }

    private static BigInteger RandomOddWithBits(int bits)
    {
        int byteCount = (bits + 7) / 8;
        byte[] bytes = new byte[byteCount];
        RandomNumberGenerator.Fill(bytes);
        int excess = byteCount * 8 - bits;
        if (excess > 0)
        {
            bytes[0] &= (byte)(0xFF >> excess);
        }
        bytes[0] |= (byte)(0x80 >> excess); // đặt bit cao nhất = đúng độ dài bits
        bytes[^1] |= 1; // số lẻ
        return new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
    }

    private static bool IsProbablePrime(BigInteger n, int rounds)
    {
        if (n < 2) return false;
        long[] smallPrimes = { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37 };
        foreach (long sp in smallPrimes)
        {
            if (n == sp) return true;
            if (n % sp == 0) return false;
        }

        BigInteger d = n - BigInteger.One;
        int r = 0;
        while (d.IsEven)
        {
            d /= 2;
            r++;
        }

        for (int i = 0; i < rounds; i++)
        {
            BigInteger a = RandomBits((int)(n.GetBitLength() - 1)) % (n - 3) + 2;
            if (a < 2 || a > n - 2)
            {
                continue;
            }
            BigInteger x = BigInteger.ModPow(a, d, n);
            if (x == BigInteger.One || x == n - BigInteger.One)
            {
                continue;
            }
            bool composite = true;
            for (int j = 0; j < r - 1; j++)
            {
                x = x * x % n;
                if (x == n - BigInteger.One)
                {
                    composite = false;
                    break;
                }
            }
            if (composite)
            {
                return false;
            }
        }
        return true;
    }
}
