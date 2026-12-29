// ============================================================================
// Tệp: TopService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý bảng xếp hạng, dựng gói tin TOP và điều hướng menu xếp hạng
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Rankings;

/// <summary>
/// Dịch vụ bảng xếp hạng: đăng ký các bảng, tải dữ liệu, gửi gói tin và xử lý menu.
/// </summary>
public static class TopService
{
    private const byte TypeNone = 1;
    private const byte TypeThachDau = 0;

    private static readonly Dictionary<TopType, TopEntry> Entries = CreateEntries();

    private static Dictionary<TopType, TopEntry> CreateEntries()
    {
        TopEntry[] list =
        {
            new(TopType.Power, "Sức mạnh", TypeNone, 100),
            new(TopType.Exchange, "Đổi Vật phẩm", TypeNone, 100),
            new(TopType.DhvtSieuHang, "Top DHVT Siêu Hạng", TypeThachDau, 100, true),
            new(TopType.RewardDhvtSieuHang, "BXH Nhận thưởng DHVT Siêu Hạng", TypeNone, 50),
            new(TopType.Vqtd, "Top Vòng Quay Thượng Đế", TypeNone, 50),
            new(TopType.Whis, "Top WHIS", TypeNone, 20),
            new(TopType.WhisReward, "Top WHIS Lần trước", TypeNone, 20),
            new(TopType.Task, "Nhiệm Vụ", TypeNone, 100),
            new(TopType.Raiti, "Top Boss Raiti", TypeNone, 100),
            new(TopType.UsingGoldbar, "Top sử dụng thỏi vàng", TypeNone, 100),
            new(TopType.DisciplePower, "Top Sức Mạnh đệ tử", TypeNone, 100),
            new(TopType.KillBoss, "Top Hạ Boss", TypeNone, 100),
            new(TopType.NuocMiaSizeM, "Top dùng Nước mía Size Nhỏ", TypeNone, 100),
            new(TopType.NuocMiaSizeXxl, "Top dùng Nước mía Size Lớn", TypeNone, 100),
            new(TopType.DtMabu, "Top Đệ tử", TypeNone, 100),
            new(TopType.DuocBac, "Top đuốc bạc", TypeNone, 100),
            new(TopType.DuocVang, "Top đuốc vàng", TypeNone, 100),
            new(TopType.HopQuaThuong, "Top Hộp quà thường", TypeNone, 100),
            new(TopType.HopQuaVip, "Top Hộp quà Cao cấp", TypeNone, 100),
            new(TopType.HopQuaDacBiet, "Top Hộp quà Đặc biệt", TypeNone, 100),
            new(TopType.Banh1Trung, "Top Bánh 1 trứng", TypeNone, 100),
            new(TopType.Banh2Trung, "Top Bánh 2 trứng", TypeNone, 100),
            new(TopType.BanhDacBiet, "Top Hộp bánh đặc biệt", TypeNone, 100)
        };

        Dictionary<TopType, TopEntry> map = new(list.Length);
        foreach (TopEntry entry in list)
        {
            map[entry.Id] = entry;
        }

        return map;
    }

    public static TopEntry? GetEntry(TopType type) => Entries.TryGetValue(type, out TopEntry? entry) ? entry : null;

    /// <summary>
    /// Tải toàn bộ bảng xếp hạng và danh sách phần thưởng chờ nhận.
    /// </summary>
    public static void Initialize()
    {
        UpdateAll();
        TopRewardService.LoadRewards();
    }

    /// <summary>
    /// Tải lại dữ liệu một bảng xếp hạng từ cơ sở dữ liệu, sau đó sắp xếp và tính điểm thấp nhất.
    /// </summary>
    public static void Update(TopType type)
    {
        try
        {
            TopEntry? entry = GetEntry(type);
            if (entry is null)
            {
                return;
            }

            List<TopInfo> items;
            if (type == TopType.WhisReward && TopRewardService.TryGetWhisRewardSnapshot(out List<TopInfo> snapshot))
            {
                items = snapshot;
            }
            else
            {
                items = TopLoader.Load(type);
                if (items.Count > entry.Limit)
                {
                    items = items.GetRange(0, entry.Limit);
                }
            }

            entry.Replace(items);
            if (entry.IsFastUpdate)
            {
                TopEntry.MarkFastUpdate();
            }
        }
        catch (Exception ex)
        {
            Log.Error($"TopService.Update({type})", ex);
        }
    }

    /// <summary>
    /// Cập nhật tất cả bảng xếp hạng.
    /// </summary>
    public static void UpdateAll()
    {
        foreach (TopType type in Enum.GetValues<TopType>())
        {
            Update(type);
        }
    }

    /// <summary>
    /// Gửi gói tin Command.TOP hiển thị bảng xếp hạng cho người chơi.
    /// </summary>
    public static void Show(Player player, TopType type)
    {
        if (player is null)
        {
            return;
        }

        try
        {
            TopEntry? entry = GetEntry(type);
            if (entry is null)
            {
                return;
            }

            if (!entry.Loaded)
            {
                Update(type);
            }

            entry.Sort();
            List<TopInfo> elements = entry.GetSnapshot();

            using var ms = new Message(Command.TOP);
            FastDataOutputStream ds = ms.Writer;
            ds.WriteByte(entry.PacketType);
            ds.WriteUTF(entry.Name + "\n" + entry.GetTimeUntilNextUpdate());
            ds.WriteByte(Math.Min(byte.MaxValue, elements.Count));
            int rank = 1;
            foreach (TopInfo info in elements)
            {
                ds.WriteInt(rank++);
                ds.WriteInt(info.PlayerId);
                ds.WriteShort(info.Head);
                ds.WriteShort(info.Body);
                ds.WriteShort(info.Leg);
                ds.WriteUTF(info.Name ?? string.Empty);
                ds.WriteUTF(info.Info ?? string.Empty);
                ds.WriteUTF(info.Info2 ?? string.Empty);
            }

            ds.Flush();
            player.Service.SendMessage(ms);
        }
        catch (Exception ex)
        {
            Log.Error($"TopService.Show({type})", ex);
        }
    }

    /// <summary>
    /// Xử lý yêu cầu xem lại bảng xếp hạng từ máy khách (TOP gửi lên).
    /// Tên bảng có thể kèm thời gian đếm ngược sau ký tự xuống dòng.
    /// </summary>
    public static void HandleRequest(Player player, Message message)
    {
        if (player is null || message is null)
        {
            return;
        }
        try
        {
            var reader = message.Reader;
            if (reader.Available <= 0)
            {
                return;
            }
            string rawName = reader.ReadUTF() ?? string.Empty;
            if (reader.Available > 0)
            {
                reader.ReadByte();
            }
            int lineEnd = rawName.IndexOf('\n');
            if (lineEnd >= 0)
            {
                rawName = rawName[..lineEnd];
            }
            rawName = rawName.Trim();
            foreach (TopEntry entry in Entries.Values)
            {
                if (string.Equals(entry.Name, rawName, StringComparison.OrdinalIgnoreCase))
                {
                    Show(player, entry.Id);
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("TopService.HandleRequest", ex);
        }
    }

    /// <summary>
    /// Xử lý phím menu NPC liên quan đến bảng xếp hạng.
    /// Trả về true nếu phím menu đã được xử lý.
    /// </summary>
    public static bool HandleMenu(Player player, int key)
    {
        if (player is null)
        {
            return false;
        }

        try
        {
            switch (key)
            {
                case 522:
                    return ShowFromMenu(player, TopType.Vqtd);
                case 605:
                    return ShowFromMenu(player, TopType.Power);
                case CommandMenu.GIAI_SIEU_HANG_TOP_100:
                    return ShowFromMenu(player, TopType.DhvtSieuHang);
                case CommandMenu.BXH_NHAN_THUONG_DHVT_SIEU_HANG:
                    return ShowFromMenu(player, TopType.RewardDhvtSieuHang);
                case CommandMenu.NHAN_THUONG_DHVT_SIEU_HANG:
                    TopRewardService.ClaimDhvtSieuHangReward(player);
                    return true;
                case 1151:
                    return ShowFromMenu(player, TopType.Whis);
                case 1167:
                    return ShowFromMenu(player, TopType.WhisReward);
                case 1169:
                    return ShowFromMenu(player, TopType.Task);
                case 1172:
                    return ShowFromMenu(player, TopType.Raiti);
                case 1173:
                    return ShowFromMenu(player, TopType.UsingGoldbar);
                case 1174:
                    return ShowFromMenu(player, TopType.DisciplePower);
                case 1177:
                    return ShowFromMenu(player, TopType.KillBoss);
                case 1178:
                    return ShowFromMenu(player, TopType.NuocMiaSizeM);
                case 1179:
                    return ShowFromMenu(player, TopType.NuocMiaSizeXxl);
                case 1192:
                    return ShowFromMenu(player, TopType.DtMabu);
                case 1193:
                    return ShowFromMenu(player, TopType.DuocBac);
                case 1195:
                    return ShowFromMenu(player, TopType.DuocVang);
                case CommandMenu.TOP_HOP_QUA_THUONG:
                    return ShowFromMenu(player, TopType.HopQuaThuong);
                case CommandMenu.TOP_HOP_QUA_VIP:
                    return ShowFromMenu(player, TopType.HopQuaVip);
                case CommandMenu.TOP_HOP_QUA_DACBIET:
                    return ShowFromMenu(player, TopType.HopQuaDacBiet);
                case 2815:
                    return ShowFromMenu(player, TopType.Exchange);
                default:
                    return false;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"TopService.HandleMenu(key={key})", ex);
            return false;
        }
    }

    private static bool ShowFromMenu(Player player, TopType type)
    {
        Update(type);
        Show(player, type);
        return true;
    }

    /// <summary>
    /// Cập nhật bảng xếp hạng sức mạnh trực tiếp khi người chơi tăng sức mạnh (đang online).
    /// </summary>
    public static void UpdatePower(Player player)
    {
        if (player is null)
        {
            return;
        }

        try
        {
            TopEntry? entry = GetEntry(TopType.Power);
            if (entry is null)
            {
                return;
            }

            if (!entry.Loaded)
            {
                Update(TopType.Power);
            }

            long power = player.Info.Power;
            if (power <= entry.LowestScore)
            {
                return;
            }

            string info = $"Sức mạnh: {Utils.Utils.FormatNumber(power)}";
            if (entry.UpdateExisting(player.Id, power, player.Head, player.Body, player.Leg, info))
            {
                entry.UpdateLowestScore();
                return;
            }

            TopInfo top = new()
            {
                PlayerId = player.Id,
                Name = player.Name,
                Head = player.Head,
                Body = player.Body,
                Leg = player.Leg,
                Info = info,
                Info2 = string.Empty,
                Score = power
            };
            entry.AddTopInfo(top);
            entry.UpdateLowestScore();
        }
        catch (Exception ex)
        {
            Log.Error("TopService.UpdatePower", ex);
        }
    }
}
