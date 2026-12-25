// ============================================================================
// Tệp: VoiceChatService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý trò chuyện bằng giọng nói trong bang hội, khu vực và kênh
//            toàn máy chủ, lưu trữ tin nhắn thoại gần đây và cấu hình nhận thoại.
// ============================================================================

using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Cấu hình nhận tin nhắn thoại của nhân vật.</summary>
public sealed class VoiceSetting
{
    public bool EnableSpeakZone { get; set; }
    public bool EnableSpeakClan { get; set; }
    public bool EnableMicMap { get; set; }
    public bool EnableMicBang { get; set; }

    public void ReadFrom(FastDataInputStream reader)
    {
        EnableSpeakClan = reader.ReadBoolean();
        EnableSpeakZone = reader.ReadBoolean();
        EnableMicBang = reader.ReadBoolean();
        EnableMicMap = reader.ReadBoolean();
    }
}

/// <summary>Tin nhắn thoại đã lưu trong bộ đệm toàn máy chủ.</summary>
public sealed class StoredVoiceMessage
{
    public int Id { get; init; }
    public int CharId { get; init; }
    public short Head { get; init; }
    public short Body { get; init; }
    public short Leg { get; init; }
    public short Bag { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Time { get; init; } = string.Empty;
    public string TimeStr { get; init; } = string.Empty;
    public byte[] Data { get; init; } = Array.Empty<byte>();
}

/// <summary>Kho lưu trữ và phát sóng tin nhắn thoại toàn máy chủ.</summary>
public static class VoiceGlobalChatService
{
    private const int MaxMessages = 20;
    private static readonly object Sync = new();
    private static readonly LinkedList<StoredVoiceMessage> Messages = new();
    private static int _nextId = 1;

    public static int AddMessage(Player sender, byte[] data, string timeStr)
    {
        StoredVoiceMessage message;
        lock (Sync)
        {
            message = new StoredVoiceMessage
            {
                Id = _nextId++,
                CharId = sender.Id,
                Head = sender.Head,
                Body = sender.Body,
                Leg = sender.Leg,
                Bag = sender.Bag,
                Name = sender.Name,
                Time = DateTime.Now.ToString("HH:mm:ss"),
                TimeStr = timeStr,
                Data = data
            };
            Messages.AddLast(message);
            if (Messages.Count > MaxMessages)
            {
                Messages.RemoveFirst();
            }
        }
        BroadcastNotification(message);
        return message.Id;
    }

    public static StoredVoiceMessage? GetMessage(int id)
    {
        lock (Sync)
        {
            foreach (StoredVoiceMessage message in Messages)
            {
                if (message.Id == id)
                {
                    return message;
                }
            }
        }
        return null;
    }

    private static void BroadcastNotification(StoredVoiceMessage voice)
    {
        foreach (Player player in SessionManager.GetPlayers())
        {
            try
            {
                var message = Service.MessageSubCommand(-99);
                FastDataOutputStream writer = message.Writer;
                writer.WriteByte(13);
                writer.WriteInt(voice.Id);
                writer.WriteInt(voice.CharId);
                writer.WriteInt(voice.Head);
                writer.WriteInt(voice.Body);
                writer.WriteInt(voice.Leg);
                writer.WriteInt(voice.Bag);
                writer.WriteUTF(voice.Name);
                writer.WriteUTF(voice.Time);
                writer.WriteUTF(voice.TimeStr);
                player.Service.SendMessage(message);
            }
            catch (Exception ex)
            {
                Log.Error("VoiceGlobalChatService.BroadcastNotification", ex);
            }
        }
    }

    /// <summary>Gửi lại dữ liệu một tin nhắn thoại toàn máy chủ cho nhân vật yêu cầu.</summary>
    public static void SendStoredMessage(Player player, int messageId)
    {
        StoredVoiceMessage? stored = GetMessage(messageId);
        if (stored is null)
        {
            return;
        }
        var message = Service.MessageSubCommand(-99);
        FastDataOutputStream writer = message.Writer;
        writer.WriteByte(10);
        writer.WriteInt(stored.CharId);
        writer.WriteByte(4);
        writer.WriteInt(stored.Data.Length);
        writer.Write(stored.Data);
        player.Service.SendMessage(message);
    }
}

/// <summary>Chuyển tiếp dữ liệu giọng nói giữa các nhân vật theo phạm vi.</summary>
public static class VoiceChatService
{
    public const byte VoiceClan = 1;
    public const byte VoiceZone = 2;
    public const byte VoiceAll = 3;
    private const int MaxVoiceDataLength = 1_000_000;

    public static void Action(byte type, Player? sender, byte[]? voiceData)
    {
        if (sender is null || voiceData is null || voiceData.Length == 0)
        {
            return;
        }
        HashSet<Player> recipients = GetRecipients(type, sender);
        if (recipients.Count == 0)
        {
            return;
        }
        int sent = 0;
        foreach (Player recipient in recipients)
        {
            if (!CanSendVoice(sender, recipient, type))
            {
                continue;
            }
            try
            {
                var message = Service.MessageSubCommand(-99);
                FastDataOutputStream writer = message.Writer;
                writer.WriteByte(10);
                writer.WriteInt(sender.Id);
                writer.WriteUTF(sender.Name);
                writer.WriteByte(type);
                writer.WriteInt(voiceData.Length);
                writer.Write(voiceData);
                recipient.Service.SendMessage(message);
                sent++;
            }
            catch (Exception ex)
            {
                Log.Error($"VoiceChatService.Action player={recipient.Id}", ex);
            }
        }
        Log.Info($"Voice chat: Player {sender.Id} sent {voiceData.Length} bytes to {sent} recipients (type={type})");
    }

    public static void HandleClientPacket(Player player, byte typeVoice, FastDataInputStream reader)
    {
        string time = string.Empty;
        if (typeVoice == 4)
        {
            time = reader.ReadUTF() ?? string.Empty;
        }
        int length = reader.ReadInt();
        if (length <= 0 || length > MaxVoiceDataLength)
        {
            return;
        }
        var data = new byte[length];
        reader.ReadFully(data);
        if (typeVoice == 4)
        {
            VoiceGlobalChatService.AddMessage(player, data, time);
        }
        else
        {
            Action(typeVoice, player, data);
        }
    }

    private static HashSet<Player> GetRecipients(byte type, Player sender)
    {
        var recipients = new HashSet<Player>();
        switch (type)
        {
            case VoiceClan:
                AddClanMembers(recipients, sender);
                break;
            case VoiceZone:
                AddZoneMembers(recipients, sender);
                break;
            case VoiceAll:
                AddClanMembers(recipients, sender);
                AddZoneMembers(recipients, sender);
                break;
        }
        recipients.Remove(sender);
        return recipients;
    }

    private static void AddClanMembers(HashSet<Player> recipients, Player sender)
    {
        if (sender.ClanRef is null)
        {
            return;
        }
        foreach (var member in sender.ClanRef.GetMembersSnapshot())
        {
            Player? online = SessionManager.FindChar(member.PlayerId);
            if (online is not null)
            {
                recipients.Add(online);
            }
        }
    }

    private static void AddZoneMembers(HashSet<Player> recipients, Player sender)
    {
        if (sender.Zone is null)
        {
            return;
        }
        foreach (Player player in sender.Zone.GetPlayersSnapshot())
        {
            recipients.Add(player);
        }
    }

    private static bool CanSendVoice(Player sender, Player receiver, byte type)
    {
        switch (type)
        {
            case VoiceClan:
                return sender.ClanRef is not null
                    && receiver.ClanRef is not null
                    && ReferenceEquals(sender.ClanRef, receiver.ClanRef)
                    && receiver.VoiceSetting.EnableSpeakClan;
            case VoiceZone:
                return sender.Zone is not null
                    && receiver.Zone is not null
                    && ReferenceEquals(sender.Zone, receiver.Zone)
                    && receiver.VoiceSetting.EnableSpeakZone;
            case VoiceAll:
                return CanSendVoice(sender, receiver, VoiceClan)
                    || CanSendVoice(sender, receiver, VoiceZone);
            default:
                return false;
        }
    }
}
