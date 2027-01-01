// ============================================================================
// Tệp: MultiLayerMessageHandler.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý gói xin challenge (59) và trả lời xác thực đa lớp (60)
//            từ máy khách, chuyển thể từ MultiLayerMessageHandler.java.
// ============================================================================

using System.Numerics;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Security;

/// <summary>Ghi nhật ký hệ đa lớp ra tệp MultiLayerLog.txt như bản Java.</summary>
public static class MultiLayerLogger
{
    private static readonly object Sync = new();

    public static void Log(string message)
    {
        try
        {
            lock (Sync)
            {
                File.AppendAllText("MultiLayerLog.txt",
                    $"[{DateTime.UtcNow:o}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Ghi log tệp là phụ trợ, không làm gián đoạn xử lý.
        }
    }
}

/// <summary>Xử lý thông điệp xác thực đa lớp từ máy khách.</summary>
public static class MultiLayerMessageHandler
{
    public static void HandleMessage(Session session, Message message)
    {
        try
        {
            switch (message.Command)
            {
                case Constants.Command.MULTI_LAYER_CHALLENGE:
                    HandleChallengeRequest(session);
                    break;
                case Constants.Command.MULTI_LAYER_RESPONSE:
                    HandleResponse(session, message);
                    break;
                default:
                    Log.Warn($"MultiLayer: lệnh không rõ {message.Command}");
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error("MultiLayerMessageHandler.HandleMessage", ex);
        }
    }

    private static void HandleChallengeRequest(Session session)
    {
        try
        {
            long startTime = Environment.TickCount64;
            MultiLayerChallengeData challenge = MultiLayerCryptoSystem.GetChallenge();
            MultiLayerLogger.Log($"sendChallenge: id={challenge.ChallengeId}, ts={challenge.Timestamp}");

            SendChallenge(session, challenge);

            long endTime = Environment.TickCount64;
            Log.Info($"MultiLayer challenge sent in {endTime - startTime}ms");
            MultiLayerLogger.Log($"sendChallenge: done in {endTime - startTime}ms");
        }
        catch (Exception ex)
        {
            Log.Error("MultiLayerMessageHandler.HandleChallengeRequest", ex);
            SendError(session, "Failed to create challenge");
        }
    }

    private static void HandleResponse(Session session, Message message)
    {
        try
        {
            long startTime = Environment.TickCount64;
            MultiLayerClientResponse response = ReadClientResponse(message);
            MultiLayerLogger.Log($"handleResponse: recv for id={response.ChallengeId}");

            MultiLayerVerificationResult result =
                MultiLayerCryptoSystem.VerifyResponse(response.ChallengeId, response);
            session.MultiLayerResult = result;
            MultiLayerLogger.Log(
                $"verifyResult: success={result.Success}, msg={result.Message}, time={result.VerificationTime}ms");

            // Bản Java lưu kết quả vào phiên mà chưa gửi lại; tại đây gửi luôn
            // để máy khách chốt trạng thái xác thực (định dạng đã có sẵn ở client).
            SendVerificationResult(session, result);

            long endTime = Environment.TickCount64;
            Log.Info($"MultiLayer verified in {endTime - startTime}ms. Success: {result.Success}");
        }
        catch (Exception ex)
        {
            Log.Error("MultiLayerMessageHandler.HandleResponse", ex);
            SendError(session, "Failed to verify response");
        }
    }

    private static void SendChallenge(Session session, MultiLayerChallengeData challenge)
    {
        using var response = new Message(Constants.Command.MULTI_LAYER_CHALLENGE);
        var writer = response.Writer;

        writer.WriteUTF(challenge.ChallengeId);
        writer.WriteLong(challenge.Timestamp);

        var vrf = challenge.VrfChallenge;
        writer.WriteUTF(vrf.P.ToString());
        writer.WriteUTF(vrf.Q.ToString());
        writer.WriteUTF(vrf.G.ToString());
        writer.WriteUTF(vrf.Y.ToString());
        writer.WriteUTF(vrf.X.ToString());

        var commitment = challenge.CommitmentChallenge;
        writer.WriteUTF(commitment.P.ToString());
        writer.WriteUTF(commitment.Q.ToString());
        writer.WriteUTF(commitment.G.ToString());
        writer.WriteInt(commitment.Challenges.Length);
        foreach (BigInteger c in commitment.Challenges)
        {
            writer.WriteUTF(c.ToString());
        }
        foreach (BigInteger c in commitment.Commitments)
        {
            writer.WriteUTF(c.ToString());
        }

        var ecc = challenge.EccChallenge;
        writer.WriteUTF(ecc.P.ToString());
        writer.WriteUTF(ecc.A.ToString());
        writer.WriteUTF(ecc.B.ToString());
        writer.WriteUTF(ecc.Gx.ToString());
        writer.WriteUTF(ecc.Gy.ToString());
        writer.WriteInt(ecc.Scalars.Length);
        foreach (BigInteger s in ecc.Scalars)
        {
            writer.WriteUTF(s.ToString());
        }
        foreach (MultiLayerEccPoint point in ecc.Points)
        {
            writer.WriteUTF(point.X.ToString());
            writer.WriteUTF(point.Y.ToString());
        }

        var pairing = challenge.PairingChallenge;
        writer.WriteInt(pairing.Group1Elements.Length);
        foreach (BigInteger e in pairing.Group1Elements)
        {
            writer.WriteUTF(e.ToString());
        }
        writer.WriteInt(pairing.Group2Elements.Length);
        foreach (BigInteger e in pairing.Group2Elements)
        {
            writer.WriteUTF(e.ToString());
        }

        var zk = challenge.ZkChallenge;
        writer.WriteUTF(zk.P.ToString());
        writer.WriteUTF(zk.Q.ToString());
        writer.WriteUTF(zk.G.ToString());
        writer.WriteUTF(zk.H.ToString());
        writer.WriteUTF(zk.Commitment.ToString());
        writer.WriteUTF(zk.Secret.ToString());

        writer.Flush();
        session.SendMessage(response);
    }

    private static void SendVerificationResult(Session session, MultiLayerVerificationResult result)
    {
        using var response = new Message(Constants.Command.MULTI_LAYER_RESPONSE);
        var writer = response.Writer;
        writer.WriteBoolean(result.Success);
        writer.WriteUTF(result.Message);
        writer.WriteLong(result.VerificationTime);
        writer.Flush();
        session.SendMessage(response);
    }

    private static void SendError(Session session, string errorMessage)
    {
        try
        {
            using var response = new Message(Constants.Command.MULTI_LAYER_RESPONSE);
            var writer = response.Writer;
            writer.WriteBoolean(false);
            writer.WriteUTF(errorMessage);
            writer.WriteLong(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            writer.Flush();
            session.SendMessage(response);
        }
        catch (Exception ex)
        {
            Log.Error("MultiLayerMessageHandler.SendError", ex);
        }
    }

    private static MultiLayerClientResponse ReadClientResponse(Message message)
    {
        var reader = message.Reader;
        string challengeId = reader.ReadUTF() ?? string.Empty;

        BigInteger vrfProof = BigInteger.Parse(reader.ReadUTF() ?? "0");

        int commitmentCount = reader.ReadInt();
        var commitmentProofs = new BigInteger[commitmentCount];
        for (int i = 0; i < commitmentCount; i++)
        {
            commitmentProofs[i] = BigInteger.Parse(reader.ReadUTF() ?? "0");
        }

        int eccCount = reader.ReadInt();
        var eccResults = new MultiLayerEccPoint[eccCount];
        for (int i = 0; i < eccCount; i++)
        {
            BigInteger x = BigInteger.Parse(reader.ReadUTF() ?? "0");
            BigInteger y = BigInteger.Parse(reader.ReadUTF() ?? "0");
            eccResults[i] = new MultiLayerEccPoint(x, y);
        }

        BigInteger pairingResult = BigInteger.Parse(reader.ReadUTF() ?? "0");
        BigInteger zkProof = BigInteger.Parse(reader.ReadUTF() ?? "0");
        BigInteger zkChallenge = BigInteger.Parse(reader.ReadUTF() ?? "0");

        return new MultiLayerClientResponse(
            challengeId, vrfProof, commitmentProofs, eccResults, pairingResult, zkProof, zkChallenge);
    }
}
