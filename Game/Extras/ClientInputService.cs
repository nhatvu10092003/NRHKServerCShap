// ============================================================================
// Tệp: ClientInputService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý hộp thoại nhập liệu từ máy khách (CLIENT_INPUT): mở hộp thoại,
//            nhận dữ liệu các ô nhập và xử lý đổi giftcode (kiểm tra hạn, lịch
//            sử, cộng vật phẩm, vàng, ngọc và hiển thị phần quà đã nhận).
// ============================================================================

using System.Globalization;
using System.Text;
using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Một phần quà vật phẩm trong mã giftcode.</summary>
public sealed class GiftItemEntry
{
    public short Id { get; set; }
    public int Quantity { get; set; } = 1;
    public int Expire { get; set; }
    public bool HasExpire { get; set; }
    public List<ItemOption> Options { get; set; } = new();
}

public static class ClientInputService
{
    private const int GiftCodeMinLength = 5;
    private const int GiftCodeMaxLength = 30;
    private const long GiftCodeCooldownMs = 5000;
    private const int GiftItemsPerLine = 10;

    private const string GiftDialogTitle = "Nhập Giftcode muốn dùng";
    private const string GiftFieldTitle = "Nhập Giftcode";

    /// <summary>Mở hộp thoại nhập giftcode cho nhân vật.</summary>
    public static void ShowGiftCodeInput(Player? player)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        var fields = new List<InputField>
        {
            new InputField(GiftFieldTitle, InputField.InputTypeAny)
        };
        OpenTextBox(p, CommandTextBox.GIFT_CODE, GiftDialogTitle, fields);
    }

    /// <summary>Mở hộp thoại nhập số lượng thỏi vàng muốn bán cho nhân vật.</summary>
    public static void ShowSellGoldBarInput(Player? player)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        var fields = new List<InputField>
        {
            new InputField("Số lượng muốn bán", InputField.InputTypeNumeric)
        };
        OpenTextBox(p, CommandTextBox.SELL_GOLD_BAR, "Bán thỏi vàng", fields);
    }

    /// <summary>Mở hộp thoại nhập tên viết tắt bang hội cho trưởng bang.</summary>
    public static void ShowRenameClanInput(Player? player)
    {
        var p = player;
        if (p is null || p.ClanRef is null)
        {
            return;
        }
        var fields = new List<InputField>
        {
            new InputField("Tên viết tắt từ 2 đến 4 ký tự", InputField.InputTypeAny)
        };
        OpenTextBox(p, CommandTextBox.RENAME_CLAN, "Nhập tên viết tắt bang hội", fields);
    }

    /// <summary>Mở hộp thoại nhập cấp độ hang kho báu của bang hội.</summary>
    public static void ShowTreasureInput(Player? player)
    {
        var p = player;
        if (p is null || p.ClanRef is null)
        {
            return;
        }
        var fields = new List<InputField>
        {
            new InputField("Cấp độ", InputField.InputTypeNumeric)
        };
        OpenTextBox(p, CommandTextBox.TREASURE, "Hãy chọn cấp độ hang kho báu từ 1-110", fields);
    }

    /// <summary>Mở hộp thoại báo cáo người chơi kèm mã xác nhận ngẫu nhiên.</summary>
    public static void ShowReportInput(Player? player, int targetId, string targetName)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        p.PlayerReportedId = targetId;
        p.PlayerReportedName = targetName ?? string.Empty;
        p.ReportCaptcha = GenerateCaptcha(5);
        string title = $"Báo cáo {p.PlayerReportedName}";
        p.Service.ServerMessage2(title);
        var fields = new List<InputField>
        {
            new InputField("Vấn đề báo cáo", InputField.InputTypeAny),
            new InputField("Nội dung cáo", InputField.InputTypeAny),
            new InputField($"Nhập mã: {p.ReportCaptcha}", InputField.InputTypeAny)
        };
        OpenTextBox(p, CommandTextBox.REPORT, title, fields);
    }

    private static string GenerateCaptcha(int length)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
        var buffer = new char[length];
        for (int i = 0; i < length; i++)
        {
            buffer[i] = chars[Random.Shared.Next(chars.Length)];
        }
        return new string(buffer);
    }

    /// <summary>Lưu hộp thoại nhập liệu đang chờ và gửi yêu cầu hiển thị tới máy khách.</summary>
    public static void OpenTextBox(Player? player, byte type, string title, IReadOnlyList<InputField> fields)
    {
        var p = player;
        if (p is null)
        {
            return;
        }
        var dialog = new PendingInputDialog
        {
            Type = type,
            Title = title ?? string.Empty
        };
        foreach (var field in fields)
        {
            dialog.Fields.Add(new InputField(field.Title ?? string.Empty, field.Type));
        }
        p.PendingInput = dialog;
        p.Service.SendOpenTextBox(dialog.Title, dialog.Fields);
    }

    /// <summary>Xử lý gói tin trả lời hộp thoại nhập liệu (CLIENT_INPUT).</summary>
    public static void Handle(Player? player, Message? message)
    {
        var p = player;
        if (p is null || message is null)
        {
            return;
        }
        var pending = p.PendingInput;
        if (pending is null)
        {
            return;
        }
        try
        {
            var reader = message.Reader;
            int size = reader.ReadByte();
            int count = Math.Min(size, pending.Fields.Count);
            for (int i = 0; i < count; i++)
            {
                pending.Fields[i].Text = reader.ReadUTF() ?? string.Empty;
            }
            if (size > pending.Fields.Count)
            {
                // Đọc bỏ các ô dư thừa để không lệch luồng dữ liệu.
                for (int i = pending.Fields.Count; i < size; i++)
                {
                    reader.ReadUTF();
                }
            }
            switch (pending.Type)
            {
                case CommandTextBox.GIFT_CODE:
                    UseGiftCode(p, pending);
                    break;
                case CommandTextBox.SELL_GOLD_BAR:
                    ItemUseService.SellGoldBar(p, pending.GetLong());
                    break;
                case CommandTextBox.REPORT:
                    HandleReport(p, pending);
                    break;
                case CommandTextBox.RENAME_CLAN:
                    ClanService.RenameClan(p, pending.GetText());
                    break;
                case CommandTextBox.TREASURE:
                    HandleTreasure(p, pending);
                    break;

                default:
                    p.Service.SendThongBao("Tính năng đang bảo trì.");
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error("ClientInputService.Handle", ex);
            p.Service.SendThongBao("Có lỗi xảy ra!");
        }
        finally
        {
            p.PendingInput = null;
        }
    }

    /// <summary>Hiển thị hộp thoại xác nhận vào hang kho báu theo cấp độ vừa nhập.</summary>
    public static void HandleTreasure(Player player, PendingInputDialog dialog)
    {
        int level = dialog.GetInt();
        if (level < 1 || level > TreasureSession.MaxLevel)
        {
            return;
        }
        string text = $"Con có chắc muốn đến\nhang kho báu cấp độ {level} ?";
        player.Menus.Clear();
        player.Menus.Add(new MenuEntry(610, "Đồng ý", level));
        player.Menus.Add(new MenuEntry(CommandMenu.CANCEL, "Từ chối", null));
        player.Service.SendOpenUIConfirm((short)NpcNames.QUY_LAO_KAME, text, player.Head,
            player.Menus.Select(m => m.Title).ToArray());
    }

    /// <summary>Kiểm tra mã xác nhận và ghi nhận báo cáo người chơi.</summary>
    public static void HandleReport(Player player, PendingInputDialog dialog)
    {
        string title = dialog.GetText(0);
        string content = dialog.GetText(1);
        string captcha = dialog.GetText(2);
        if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(content) || string.IsNullOrEmpty(captcha))
        {
            return;
        }
        if (string.Equals(player.ReportCaptcha, captcha, StringComparison.Ordinal))
        {
            player.Service.DialogMessage("Báo cáo thành công!");
            player.PlayerReportedId = -1;
            player.PlayerReportedName = string.Empty;
            player.ReportCaptcha = string.Empty;
        }
        else
        {
            player.Service.DialogMessage("Nhập mã không hợp lệ!");
        }
    }

    /// <summary>Xử lý đổi giftcode theo mã người chơi vừa nhập.</summary>
    public static void UseGiftCode(Player player, PendingInputDialog dialog)
    {
        lock (player.ExtrasActionLock)
        {
            try
            {
                long now = JavaTime.CurrentTimeMillis();
                if (now - player.LastTimeUseGiftCode < GiftCodeCooldownMs)
                {
                    player.Service.DialogMessage("Thao tác quá nhanh");
                    return;
                }
                player.LastTimeUseGiftCode = now;

                string code = dialog.GetText().ToLowerInvariant();
                if (string.IsNullOrEmpty(code) || code.Length < GiftCodeMinLength || code.Length > GiftCodeMaxLength)
                {
                    player.Service.DialogMessage("Mã quà tặng có chiều dài từ 5 đến 30 ký tự");
                    return;
                }

                var row = Database.Database.QueryFirst(
                    "SELECT * FROM nr_gift_code WHERE LOWER(code) = @code LIMIT 1",
                    Database.Database.Param("@code", code));
                if (row is null)
                {
                    player.Service.DialogMessage("Mã quà tặng không tồn tại");
                    return;
                }

                int giftId = UserData.ToInt(row.GetValueOrDefault("id"));
                long gold = UserData.ToLong(row.GetValueOrDefault("gold"));
                int diamond = UserData.ToInt(row.GetValueOrDefault("diamond"));
                int diamondLock = UserData.ToInt(row.GetValueOrDefault("diamond_lock"));
                string itemsJson = UserData.ToStr(row.GetValueOrDefault("items"));
                DateTime? created = UserData.ToDateTime(row.GetValueOrDefault("created_at"));
                DateTime? expires = UserData.ToDateTime(row.GetValueOrDefault("expires_at"));
                if (created is null || expires is null)
                {
                    player.Service.DialogMessage("Mã quà tặng không tồn tại hoặc đã hết hạn");
                    return;
                }
                if (JavaTime.ToMillis(created.Value) > now || now > JavaTime.ToMillis(expires.Value))
                {
                    player.Service.DialogMessage("Mã quà tặng không tồn tại hoặc đã hết hạn");
                    return;
                }

                var historyRow = Database.Database.QueryFirst(
                    "SELECT id FROM nr_gift_code_history WHERE gift_code_id = @gift_code_id AND player_id = @player_id LIMIT 1",
                    Database.Database.Param("@gift_code_id", giftId),
                    Database.Database.Param("@player_id", player.Id));
                if (historyRow is not null)
                {
                    player.Service.DialogMessage("Mỗi người chỉ được sử dụng 1 lần");
                    return;
                }

                var entries = ParseGiftItems(itemsJson);
                if (entries.Count > player.GetSlotNullInBag())
                {
                    player.Service.DialogMessage("Bạn không đủ chỗ trống trong hành trang");
                    return;
                }

                Database.Database.Execute(
                    "INSERT INTO nr_gift_code_history (player_id, gift_code_id, created_at) VALUES (@player_id, @gift_code_id, @created_at)",
                    Database.Database.Param("@player_id", player.Id),
                    Database.Database.Param("@gift_code_id", giftId),
                    Database.Database.Param("@created_at", JavaTime.FromMillis(now)));

                var sb = new StringBuilder();
                sb.Append("Chúc mừng, bạn đã được tặng").Append('\b');
                foreach (var entry in entries)
                {
                    var newItem = new Item(entry.Id)
                    {
                        Quantity = entry.Quantity
                    };
                    newItem.SetDefaultOptions();
                    if (entry.HasExpire && entry.Expire > 0)
                    {
                        newItem.AddItemOption(new ItemOption(93, entry.Expire));
                    }
                    foreach (var option in entry.Options)
                    {
                        newItem.AddItemOption(new ItemOption(option.Id, option.Param));
                    }
                    player.AddItem(newItem);
                    sb.Append($"- x{Utils.Utils.CurrencyFormat(newItem.Quantity)} {newItem.Template.Name}").Append('\b');
                }
                if (gold > 0)
                {
                    player.AddGold(gold);
                    sb.Append($"- {Utils.Utils.CurrencyFormat(gold)} vàng").Append('\b');
                }
                if (diamond > 0)
                {
                    player.AddDiamond(diamond);
                    sb.Append($"- {Utils.Utils.CurrencyFormat(diamond)} ngọc xanh").Append('\b');
                }
                if (diamondLock > 0)
                {
                    player.AddDiamondLock(diamondLock);
                    sb.Append($"- {Utils.Utils.CurrencyFormat(diamondLock)} hồng ngọc").Append('\b');
                }

                string text = BuildGiftText(sb.ToString());
                player.Service.SendOpenUISay((short)NpcNames.CON_MEO, text, player.GetPetAvatar());
                player.SaveData();
            }
            catch (Exception ex)
            {
                Log.Error("ClientInputService.UseGiftCode", ex);
            }
        }
    }

    /// <summary>Chia danh sách phần quà thành các dòng, mỗi dòng tối đa 10 mục.</summary>
    private static string BuildGiftText(string text)
    {
        string[] sections = text.Split('\b', StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder();
        for (int i = 0; i < sections.Length; i++)
        {
            sb.Append(sections[i]);
            if (i % GiftItemsPerLine == 0 && i != 0 && i != sections.Length - 1)
            {
                sb.Append('\n');
            }
            else
            {
                sb.Append('\b');
            }
        }
        return sb.ToString();
    }

    /// <summary>Đọc danh sách vật phẩm phần thưởng của giftcode từ chuỗi JSON.</summary>
    public static List<GiftItemEntry> ParseGiftItems(string? json)
    {
        var result = new List<GiftItemEntry>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return result;
            }
            foreach (var element in doc.RootElement.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }
                int id = ReadJsonPropertyInt(element, "id", 0);
                if (id <= 0)
                {
                    continue;
                }
                var entry = new GiftItemEntry
                {
                    Id = (short)id,
                    Quantity = ReadJsonPropertyInt(element, "quantity", 1)
                };
                if (entry.Quantity <= 0)
                {
                    entry.Quantity = 1;
                }
                if (element.TryGetProperty("expire", out var expireEl))
                {
                    entry.HasExpire = true;
                    entry.Expire = ReadJsonInt(expireEl, 0);
                }
                if (element.TryGetProperty("options", out var optionsEl) && optionsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var optionEl in optionsEl.EnumerateArray())
                    {
                        if (optionEl.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }
                        int optionId = ReadJsonPropertyInt(optionEl, "id", 0);
                        int optionParam = ReadJsonPropertyInt(optionEl, "param", 0);
                        entry.Options.Add(new ItemOption(optionId, optionParam));
                    }
                }
                result.Add(entry);
            }
        }
        catch (JsonException ex)
        {
            Log.Error("ClientInputService.ParseGiftItems", ex);
        }
        return result;
    }

    private static int ReadJsonPropertyInt(JsonElement element, string name, int fallback)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value))
        {
            return fallback;
        }
        return ReadJsonInt(value, fallback);
    }

    private static int ReadJsonInt(JsonElement value, int fallback)
    {
        if (value.ValueKind == JsonValueKind.Number)
        {
            if (value.TryGetInt32(out int number))
            {
                return number;
            }
            if (value.TryGetDouble(out double d))
            {
                return (int)d;
            }
        }
        if (value.ValueKind == JsonValueKind.String)
        {
            string? text = value.GetString();
            if (!string.IsNullOrWhiteSpace(text))
            {
                string trimmed = text.Trim();
                if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    return parsed;
                }
            }
        }
        return fallback;
    }
}
