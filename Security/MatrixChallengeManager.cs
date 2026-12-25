// ============================================================================
// Tệp: MatrixChallengeManager.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Sinh ma trận thử thách, ma trận khóa bí mật và xác thực phản hồi
//            S * C * S theo mô-đun nguyên tố cho hai nhóm thiết bị PC và Mobile.
// ============================================================================

using System.Numerics;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Security;

public static class MatrixChallengeManager
{
    public const int DevicePc = 0;
    public const int DeviceApk = 1;
    public const int DeviceIos = 2;
    public const long DefaultModPc = 4294967291L;
    public const long DefaultModMobile = 4294967291L;

    private const long Seed = 0x5eedfaceL;
    private const long LcgMultiplier = 0x5DEECE66DL;
    private const long LcgAddend = 0xBL;
    private const long LcgMask = (1L << 48) - 1;

    private static long _modPc = DefaultModPc;
    private static long _modMobile = DefaultModMobile;
    private static long[][]? _secretPc;
    private static long[][]? _secretMobile;
    private static readonly object SyncLock = new();

    public static bool IsPc(int device) => device == DevicePc;

    public static string GetDeviceName(int device) => device switch
    {
        DevicePc => "PC",
        DeviceApk => "APK",
        DeviceIos => "iOS",
        _ => $"Unknown({device})"
    };

    public static long ModPc => _modPc;

    public static long ModMobile => _modMobile;

    /// <summary>Cập nhật mô-đun cho PC (từ CSDL) và sinh lại khóa bí mật nếu thay đổi.</summary>
    public static void Configure(long? pcMod, long? mobileMod)
    {
        lock (SyncLock)
        {
            long newPc = pcMod is > 0 ? pcMod.Value : DefaultModPc;
            long newMobile = mobileMod is > 0 ? mobileMod.Value : DefaultModMobile;
            if (newPc != _modPc || _secretPc is null)
            {
                _modPc = newPc;
                _secretPc = GenerateSecret(_modPc);
            }
            if (newMobile != _modMobile || _secretMobile is null)
            {
                _modMobile = newMobile;
                _secretMobile = GenerateSecret(_modMobile);
            }
        }
    }

    public static long[][] GenerateChallenge(int device, ServerConfig config)
    {
        EnsureInitialized(config);
        int size = config.Security.MatrixChallenge.MatrixSize;
        long mod = GetMod(device, config);
        var matrix = new long[size][];
        for (int i = 0; i < size; i++)
        {
            matrix[i] = new long[size];
            for (int j = 0; j < size; j++)
            {
                uint value = (uint)Random.Shared.NextInt64(0, 1L << 32);
                matrix[i][j] = value % mod;
            }
        }
        return matrix;
    }

    public static long[][] GetSecret(int device, ServerConfig config)
    {
        EnsureInitialized(config);
        int size = config.Security.MatrixChallenge.MatrixSize;
        bool isPc = IsPc(device);
        long mod = isPc ? _modPc : _modMobile;
        long[][] source = (isPc ? _secretPc : _secretMobile)!;
        var result = new long[size][];
        for (int i = 0; i < size; i++)
        {
            result[i] = new long[size];
            for (int j = 0; j < size; j++)
            {
                result[i][j] = source[i][j] % mod;
            }
        }
        return result;
    }

    public static long[][] ComputeResponse(long[][] secret, long[][] challenge, long mod)
    {
        var temp = Multiply(secret, challenge, mod);
        return Multiply(temp, secret, mod);
    }

    public static bool Verify(int device, long[][] challenge, long[][] response, ServerConfig config)
    {
        if (challenge.Length != response.Length)
        {
            return false;
        }
        int size = config.Security.MatrixChallenge.MatrixSize;
        if (challenge.Length != size)
        {
            return false;
        }
        long[][] secret = GetSecret(device, config);
        long mod = GetMod(device, config);
        long[][] expected = ComputeResponse(secret, challenge, mod);
        for (int i = 0; i < size; i++)
        {
            if (response[i].Length != size)
            {
                return false;
            }
            for (int j = 0; j < size; j++)
            {
                if (expected[i][j] != response[i][j])
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static long GetMod(int device, ServerConfig config)
    {
        EnsureInitialized(config);
        return IsPc(device) ? _modPc : _modMobile;
    }

    private static void EnsureInitialized(ServerConfig config)
    {
        if (_secretPc is not null && _secretMobile is not null)
        {
            return;
        }
        lock (SyncLock)
        {
            if (_secretPc is null)
            {
                var section = config.Security.MatrixChallenge;
                var pcSection = section.Pc;
                var mobileSection = section.Mobile;
                _modPc = pcSection.Mod > 0 ? pcSection.Mod : section.PcMod > 0 ? section.PcMod : DefaultModPc;
                _modMobile = mobileSection.Mod > 0 ? mobileSection.Mod : section.MobileMod > 0 ? section.MobileMod : DefaultModMobile;
                _secretPc = GenerateSecret(_modPc);
                _secretMobile = GenerateSecret(_modMobile);
            }
        }
    }

    private static long[][] GenerateSecret(long mod)
    {
        long seed = Seed & LcgMask;
        var secret = new long[5][];
        BigInteger bigMod = new(mod);
        for (int i = 0; i < 5; i++)
        {
            secret[i] = new long[5];
            for (int j = 0; j < 5; j++)
            {
                uint hi = NextInt(ref seed);
                uint lo = NextInt(ref seed);
                BigInteger value = ((BigInteger)hi << 32) | lo;
                secret[i][j] = (long)(value % bigMod);
            }
        }
        return secret;
    }

    private static uint NextInt(ref long seed)
    {
        seed = (seed * LcgMultiplier + LcgAddend) & LcgMask;
        return (uint)((seed >> 16) & 0xFFFFFFFFL);
    }

    private static long[][] Multiply(long[][] a, long[][] b, long mod)
    {
        int n = a.Length;
        var result = new long[n][];
        BigInteger bigMod = new(mod);
        for (int i = 0; i < n; i++)
        {
            result[i] = new long[n];
            for (int k = 0; k < n; k++)
            {
                long aik = a[i][k];
                if (aik == 0)
                {
                    continue;
                }
                BigInteger bigAik = new(aik);
                for (int j = 0; j < n; j++)
                {
                    BigInteger product = bigAik * b[k][j] % bigMod;
                    BigInteger sum = result[i][j] + product;
                    result[i][j] = (long)(sum % bigMod);
                }
            }
        }
        return result;
    }
}
