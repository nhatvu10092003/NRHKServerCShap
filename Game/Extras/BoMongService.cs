// ============================================================================
// Tệp: BoMongService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ NPC Bò Mộng: tạo và quản lý nhiệm vụ theo độ khó, tính điểm
//            thưởng, theo dõi tiến độ theo loại nhiệm vụ, cộng điểm và lưu trạng thái.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Models;
using NgocRongHoanKy.Repositories;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Extras;

/// <summary>Nghiệp vụ nhiệm vụ Bò Mộng (tương đương BoMongService và các hàm BoMong của Player).</summary>
public static class BoMongService
{
    public const int LoaiKillMob = 1;
    public const int LoaiNapTien = 2;
    public const int LoaiDatSm = 3;
    public const int LoaiKillBoss = 4;
    public const int LoaiNangTrangBi = 5;
    public const int LoaiTrain = 6;
    public const int LoaiLamTask = 7;

    public const int DoKhoEasy = 0;
    public const int DoKhoNormal = 1;
    public const int DoKhoHard = 2;

    private const int MaxNhiemVuPerDay = 10;
    private const int MaxPointDisplay = 1000;
    private const int MaxRetryRandom = 50;
    private static readonly int[] Milestones = { 20, 40, 60, 80 };

    private sealed class MissionConfig
    {
        public int LoaiNv { get; init; }
        public int DoKho { get; init; }
        public int YeuCauMin { get; set; }
        public int YeuCauMax { get; set; }
        public int DiemMin { get; init; }
        public int DiemMax { get; init; }
    }

    private static readonly object ConfigSync = new();
    private static List<MissionConfig> _missionConfigs = new();
    private static bool _configLoaded;
    private static int _maxTaskId = 26;
    private static int _tyLeEasy = 50;
    private static int _tyLeNormal = 35;
    private static int _tyLeHard = 15;

    /// <summary>Mở menu trò chuyện của NPC Bò Mộng.</summary>
    public static void OpenMenu(Player player, short npcId, short avatar)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        CheckReset(player);
        var menus = new List<(int Key, string Title)>
        {
            (CommandMenu.BO_MONG_XEM_DIEM, "Xem Điểm")
        };
        if (player.CurrentNhiemVuBoMong is not null)
        {
            menus.Add((CommandMenu.BO_MONG_XEM_NV, "Xem Nhiệm Vụ"));
            menus.Add((CommandMenu.BO_MONG_HUY_NV, "Hủy Nhiệm Vụ"));
        }
        else if (player.CountNhiemVuBoMong < MaxNhiemVuPerDay)
        {
            menus.Add((CommandMenu.BO_MONG_NHAN_NV, "Nhận Nhiệm Vụ"));
        }
        menus.Add((CommandMenu.BO_MONG_NO_HU, "Nổ Hũ"));
        ShowConfirm(player, npcId, avatar, "Ta là Bò Mộng, ngươi muốn làm gì?", menus.ToArray());
    }

    /// <summary>Xử lý các lựa chọn xác nhận thuộc hệ thống Bò Mộng.</summary>
    public static bool HandleConfirm(Player player, int key)
    {
        switch (key)
        {
            case CommandMenu.BO_MONG_NHAN_NV:
                HandleNhanNv(player);
                return true;
            case CommandMenu.BO_MONG_XEM_NV:
                HandleXemNv(player);
                return true;
            case CommandMenu.BO_MONG_XEM_DIEM:
                HandleXemDiem(player);
                return true;
            case CommandMenu.BO_MONG_HUY_NV:
                HandleHuyNv(player);
                return true;
            case CommandMenu.BO_MONG_HUY_NV_CONFIRM:
                HandleHuyNvConfirm(player);
                return true;
            case CommandMenu.BO_MONG_NO_HU:
                ShowSay(player, "Tính năng nổ hũ tạm thời chưa có!\nHãy quay lại sau.");
                return true;
            default:
                return false;
        }
    }

    /// <summary>Đặt lại số nhiệm vụ trong ngày khi sang ngày mới.</summary>
    public static void CheckReset(Player player)
    {
        if (player is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        if (player.LastResetNvBoMong == 0)
        {
            player.LastResetNvBoMong = now;
            return;
        }
        long today = now / 86_400_000L;
        long lastDay = player.LastResetNvBoMong / 86_400_000L;
        if (today > lastDay)
        {
            bool hadMission = player.CurrentNhiemVuBoMong is not null;
            player.CountNhiemVuBoMong = 0;
            player.CountTaskCompletedToday = 0;
            player.LastResetNvBoMong = now;
            player.CurrentNhiemVuBoMong = null;
            if (hadMission && !player.IsBot && player.Id > 0)
            {
                try
                {
                    new BoMongRepository().DeleteActiveMission(player.Id);
                }
                catch (Exception ex)
                {
                    Log.Error("BoMongService.CheckReset", ex);
                }
            }
        }
    }

    private static void HandleNhanNv(Player player)
    {
        CheckReset(player);
        if (player.CountNhiemVuBoMong >= MaxNhiemVuPerDay)
        {
            ShowSay(player, "Ngươi đã làm hết 10 nhiệm vụ hôm nay rồi!\nHãy quay lại vào ngày mai để nhận nhiệm vụ mới.");
            return;
        }
        if (player.CurrentNhiemVuBoMong is not null)
        {
            ShowSay(player, "Ngươi đang có nhiệm vụ chưa hoàn thành!\nHãy hoàn thành nhiệm vụ hiện tại trước khi nhận nhiệm vụ mới.");
            return;
        }
        long currentPower = player.Info.Power;
        int currentTaskId = player.TaskMain?.Id ?? 0;
        bool canUpgradeEquipment = CanUpgradeEquipment(player);
        BoMongMission? nv = RandomMission(currentPower, currentTaskId, canUpgradeEquipment);
        if (nv is null)
        {
            ShowSay(player, "Ta không thể tạo nhiệm vụ cho ngươi lúc này.\nVui lòng thử lại sau!");
            return;
        }
        player.CurrentNhiemVuBoMong = nv;
        player.TrainStartTime = 0;
        player.TrainDurationAccumulated = 0;
        if (nv.LoaiNv == LoaiNapTien && player.Session?.User is not null)
        {
            try
            {
                UserData? userData = new UserRepository().FindById(player.Session.User.Id);
                if (userData is not null)
                {
                    int currentCoin = userData.Coin;
                    if (player.LastCoinValue == 0)
                    {
                        player.LastCoinValue = currentCoin;
                        SaveLastCoinValue(player);
                    }
                    nv.TienDo = Math.Max(0, currentCoin - player.LastCoinValue);
                }
            }
            catch (Exception ex)
            {
                Log.Error("BoMongService.HandleNhanNv (nạp tiền)", ex);
            }
        }
        if (nv.LoaiNv == LoaiDatSm)
        {
            nv.TienDo = (int)Math.Min(currentPower, nv.YeuCau);
        }
        if (nv.LoaiNv == LoaiDatSm && nv.TienDo >= nv.YeuCau)
        {
            CompleteMission(player);
            return;
        }
        SaveMission(player);
        ShowSay(player, "Ngươi đã nhận nhiệm vụ mới!\nHãy xem nhiệm vụ để biết chi tiết.");
    }

    private static void HandleXemNv(Player player)
    {
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is null)
        {
            ShowConfirm(player, (short)NpcNames.BO_MONG, 0,
                "Ngươi chưa có nhiệm vụ nào!\nHãy nhận nhiệm vụ để bắt đầu.",
                (CommandMenu.CANCEL, "Đóng"));
            return;
        }
        ShowConfirm(player, (short)NpcNames.BO_MONG, 0,
            GetMissionInfo(nv),
            (CommandMenu.CANCEL, "Đóng"));
    }

    private static void HandleXemDiem(Player player)
    {
        string text = "Điểm tích lũy hiện tại của ngươi:\n"
            + $"{player.PointBoMong}/{MaxPointDisplay} điểm"
            + "\n\nDùng điểm để nổ hũ và nhận quà!";
        ShowConfirm(player, (short)NpcNames.BO_MONG, 0, text, (CommandMenu.CANCEL, "Đóng"));
    }

    private static void HandleHuyNv(Player player)
    {
        if (player.CurrentNhiemVuBoMong is null)
        {
            ShowSay(player, "Ngươi chưa có nhiệm vụ nào!\nHãy nhận nhiệm vụ để bắt đầu.");
            return;
        }
        string text = "Ngươi có chắc muốn hủy nhiệm vụ này không?\nKhi hủy, ngươi sẽ nhận quà dựa trên số điểm hiện có.\n"
            + $"Điểm hiện tại: {player.PointBoMong}/{MaxPointDisplay}";
        ShowConfirm(player, (short)NpcNames.BO_MONG, 0, text,
            (CommandMenu.BO_MONG_HUY_NV_CONFIRM, "Xác nhận"),
            (CommandMenu.CANCEL, "Hủy"));
    }

    private static void HandleHuyNvConfirm(Player player)
    {
        if (player.CurrentNhiemVuBoMong is null)
        {
            return;
        }
        player.CurrentNhiemVuBoMong = null;
        player.TrainStartTime = 0;
        player.TrainDurationAccumulated = 0;
        SaveMission(player);
        ShowSay(player, "Ngươi đã hủy nhiệm vụ!\nHãy quay lại menu để nhận nhiệm vụ mới.");
    }

    /// <summary>Tạo nhiệm vụ ngẫu nhiên theo tỷ lệ độ khó và điều kiện hiện tại của nhân vật.</summary>
    public static BoMongMission? RandomMission(long currentPower, int currentTaskId, bool canUpgradeEquipment)
    {
        BoMongMission? result;
        lock (ConfigSync)
        {
            EnsureConfigLocked();
            if (_missionConfigs.Count == 0)
            {
                return null;
            }
            int random = Utils.Utils.NextInt(100);
            int doKho;
            if (random < _tyLeEasy)
            {
                doKho = DoKhoEasy;
            }
            else if (random < _tyLeEasy + _tyLeNormal)
            {
                doKho = DoKhoNormal;
            }
            else
            {
                doKho = DoKhoHard;
            }

            MissionConfig? config = null;
            int loaiNv = 0;
            for (int retry = 0; retry < MaxRetryRandom; retry++)
            {
                loaiNv = Utils.Utils.NextInt(7) + 1;
                if (!CanDoLoaiNvLocked(loaiNv, currentPower, currentTaskId, canUpgradeEquipment))
                {
                    continue;
                }
                foreach (MissionConfig c in _missionConfigs)
                {
                    if (c.LoaiNv != loaiNv || c.DoKho != doKho)
                    {
                        continue;
                    }
                    if (loaiNv == LoaiDatSm)
                    {
                        if (currentPower >= c.YeuCauMax)
                        {
                            continue;
                        }
                        if (currentPower >= c.YeuCauMin)
                        {
                            c.YeuCauMin = (int)Math.Min(currentPower + 1, c.YeuCauMax);
                        }
                    }
                    if (loaiNv == LoaiLamTask)
                    {
                        int taskConLai = _maxTaskId - currentTaskId;
                        if (taskConLai < c.YeuCauMin)
                        {
                            continue;
                        }
                        if (taskConLai < c.YeuCauMax)
                        {
                            c.YeuCauMax = Math.Max(c.YeuCauMin, taskConLai);
                        }
                    }
                    config = c;
                    break;
                }
                if (config is not null)
                {
                    break;
                }
            }
            if (config is null)
            {
                return null;
            }
            int yeuCau = NextInclusive(config.YeuCauMin, config.YeuCauMax);
            result = new BoMongMission
            {
                LoaiNv = loaiNv,
                DoKho = doKho,
                YeuCau = yeuCau,
                TienDo = 0,
                DiemThuong = TinhDiemThuongLocked(loaiNv, doKho),
                CreatedAt = JavaTime.CurrentTimeMillis()
            };
            if (loaiNv == LoaiDatSm && currentPower >= result.YeuCau)
            {
                result.TienDo = result.YeuCau;
            }
        }
        if (result is not null && result.LoaiNv == LoaiKillBoss)
        {
            result.BossIds = GetBossNamesByDifficulty(result.DoKho);
        }
        return result;
    }

    private static int NextInclusive(int min, int max)
    {
        if (max <= min)
        {
            return min;
        }
        long range = (long)max - min + 1;
        if (range <= 0 || range > int.MaxValue)
        {
            range = int.MaxValue;
        }
        return min + Utils.Utils.NextInt((int)range);
    }

    private static bool CanDoLoaiNvLocked(int loaiNv, long currentPower, int currentTaskId, bool canUpgradeEquipment)
    {
        switch (loaiNv)
        {
            case LoaiLamTask:
            {
                if (currentTaskId >= _maxTaskId)
                {
                    return false;
                }
                int taskConLai = _maxTaskId - currentTaskId;
                foreach (MissionConfig c in _missionConfigs)
                {
                    if (c.LoaiNv == LoaiLamTask && taskConLai >= c.YeuCauMin)
                    {
                        return true;
                    }
                }
                return false;
            }
            case LoaiDatSm:
                foreach (MissionConfig c in _missionConfigs)
                {
                    if (c.LoaiNv == LoaiDatSm && currentPower < c.YeuCauMax)
                    {
                        return true;
                    }
                }
                return false;
            case LoaiNangTrangBi:
                return canUpgradeEquipment;
            default:
                return true;
        }
    }

    private static int TinhDiemThuongLocked(int loaiNv, int doKho)
    {
        foreach (MissionConfig c in _missionConfigs)
        {
            if (c.LoaiNv == loaiNv && c.DoKho == doKho)
            {
                return NextInclusive(c.DiemMin, c.DiemMax);
            }
        }
        return 1;
    }

    private static void EnsureConfigLocked()
    {
        if (_configLoaded && _missionConfigs.Count > 0)
        {
            return;
        }
        try
        {
            var repository = new BoMongRepository();
            _missionConfigs = repository.LoadMissionConfigs()
                .Select(row => new MissionConfig
                {
                    LoaiNv = row.LoaiNv,
                    DoKho = row.DoKho,
                    YeuCauMin = row.YeuCauMin,
                    YeuCauMax = row.YeuCauMax,
                    DiemMin = row.DiemMin,
                    DiemMax = row.DiemMax
                })
                .ToList();
            Dictionary<string, string> values = repository.LoadConfigValues();
            _tyLeEasy = ReadConfigInt(values, "ty_le_easy", 50);
            _tyLeNormal = ReadConfigInt(values, "ty_le_normal", 35);
            _tyLeHard = ReadConfigInt(values, "ty_le_hard", 15);
            _maxTaskId = ReadConfigInt(values, "max_task_id", 26);
            _configLoaded = true;
        }
        catch (Exception ex)
        {
            Log.Error("BoMongService.LoadConfig", ex);
        }
    }

    private static int ReadConfigInt(Dictionary<string, string> values, string key, int fallback)
    {
        return values.TryGetValue(key, out string? raw) && int.TryParse(raw, out int value) ? value : fallback;
    }

    /// <summary>Lấy danh sách tên boss hợp lệ theo độ khó từ bảng cấu hình boss.</summary>
    public static string[] GetBossNamesByDifficulty(int doKho)
    {
        try
        {
            return new BoMongRepository().LoadBossNames(doKho);
        }
        catch (Exception ex)
        {
            Log.Error("BoMongService.GetBossNamesByDifficulty", ex);
            return Array.Empty<string>();
        }
    }

    private static bool CanUpgradeEquipment(Player player)
    {
        foreach (Item? item in player.ItemBody)
        {
            if (CanUpgradeItem(item))
            {
                return true;
            }
        }
        foreach (Item? item in player.ItemBag)
        {
            if (CanUpgradeItem(item))
            {
                return true;
            }
        }
        return false;
    }

    private static bool CanUpgradeItem(Item? item)
    {
        if (item is null || item.Template.Type >= 5)
        {
            return false;
        }
        int upgrade = 0;
        foreach (ItemOption option in item.ItemOptions)
        {
            if (option is not null && option.Id == 72)
            {
                upgrade = option.Param;
                break;
            }
        }
        return upgrade < 8;
    }

    /// <summary>Nạp nhiệm vụ đang làm từ cơ sở dữ liệu khi nhân vật vào game.</summary>
    public static void LoadMission(Player player)
    {
        if (player is null || player.IsBot || player.Id <= 0)
        {
            return;
        }
        try
        {
            BoMongMissionRecord? record = new BoMongRepository().FindActiveMission(player.Id);
            if (record is null)
            {
                player.CurrentNhiemVuBoMong = null;
                return;
            }
            var mission = new BoMongMission
            {
                LoaiNv = record.LoaiNv,
                DoKho = record.DoKho,
                YeuCau = record.YeuCau,
                TienDo = record.TienDo,
                DiemThuong = record.DiemThuong,
                CreatedAt = record.CreatedAt
            };
            if (mission.LoaiNv == LoaiKillBoss)
            {
                mission.BossIds = GetBossNamesByDifficulty(mission.DoKho);
            }
            player.CurrentNhiemVuBoMong = mission;
        }
        catch (Exception ex)
        {
            Log.Error("BoMongService.LoadMission", ex);
        }
    }

    /// <summary>Lưu nhiệm vụ hiện tại; nếu không có nhiệm vụ thì xóa bản ghi cũ.</summary>
    public static void SaveMission(Player player)
    {
        if (player is null || player.IsBot || player.Id <= 0)
        {
            return;
        }
        try
        {
            var repository = new BoMongRepository();
            if (player.CurrentNhiemVuBoMong is null)
            {
                repository.DeleteActiveMission(player.Id);
            }
            else
            {
                repository.SaveActiveMission(player.Id, player.CurrentNhiemVuBoMong);
            }
        }
        catch (Exception ex)
        {
            Log.Error("BoMongService.SaveMission", ex);
        }
    }

    public static void SaveLastCoinValue(Player player)
    {
        if (player is null || player.IsBot || player.Id <= 0)
        {
            return;
        }
        try
        {
            new BoMongRepository().SaveLastCoinValue(player.Id, player.LastCoinValue);
        }
        catch (Exception ex)
        {
            Log.Error("BoMongService.SaveLastCoinValue", ex);
        }
    }

    /// <summary>Thông báo các mốc tiến độ 20%, 40%, 60%, 80% một lần cho mỗi mốc.</summary>
    public static void CheckProgress(Player player, BoMongMission nv)
    {
        if (player is null || nv is null || nv.YeuCau <= 0)
        {
            return;
        }
        long percent = (long)nv.TienDo * 100 / nv.YeuCau;
        foreach (int milestone in Milestones)
        {
            if (percent >= milestone && nv.NotifiedMilestones.Add(milestone))
            {
                player.Service.SendThongBao($"Tiến độ nhiệm vụ {milestone}% ({nv.TienDo}/{nv.YeuCau})");
            }
        }
    }

    /// <summary>Hoàn thành nhiệm vụ hiện tại: cộng điểm, tăng bộ đếm và xóa nhiệm vụ.</summary>
    public static void CompleteMission(Player player)
    {
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is null)
        {
            return;
        }
        player.PointBoMong += nv.DiemThuong;
        player.CountNhiemVuBoMong++;
        if (nv.LoaiNv == LoaiLamTask)
        {
            player.CountTaskCompletedToday++;
        }
        player.CurrentNhiemVuBoMong = null;
        player.TrainStartTime = 0;
        player.TrainDurationAccumulated = 0;
        SaveMission(player);
        player.SaveData();
        player.Service.SendThongBao("Chúc mừng! Bạn đã hoàn thành nhiệm vụ Bò Mộng!\n"
            + $"Bạn nhận được {nv.DiemThuong} điểm Bò Mộng");
    }

    /// <summary>Ghi nhận hạ quái thường hoặc boss theo nhiệm vụ hiện tại của người hạ.</summary>
    public static void OnKillMob(Player killer, MobRuntime mob)
    {
        if (killer is null || killer.IsBot || mob is null)
        {
            return;
        }
        BoMongMission? nv = killer.CurrentNhiemVuBoMong;
        if (nv is null)
        {
            return;
        }
        if (nv.LoaiNv == LoaiKillMob && !mob.IsBoss)
        {
            Advance(killer, nv);
        }
        else if (nv.LoaiNv == LoaiKillBoss && mob.IsBoss && MatchesBoss(mob, nv.BossIds))
        {
            Advance(killer, nv);
        }
    }

    /// <summary>Ghi nhận hạ boss dạng nhân vật bot theo tên boss.</summary>
    public static void OnBossKilled(Player killer, string? bossName)
    {
        if (killer is null || killer.IsBot || string.IsNullOrWhiteSpace(bossName))
        {
            return;
        }
        BoMongMission? nv = killer.CurrentNhiemVuBoMong;
        if (nv is null || nv.LoaiNv != LoaiKillBoss || nv.BossIds.Length == 0)
        {
            return;
        }
        foreach (string bossId in nv.BossIds)
        {
            if (string.Equals(bossId, bossName, StringComparison.OrdinalIgnoreCase))
            {
                Advance(killer, nv);
                return;
            }
        }
    }

    private static bool MatchesBoss(MobRuntime mob, string[] bossIds)
    {
        if (bossIds.Length == 0)
        {
            return false;
        }
        foreach (string bossId in bossIds)
        {
            if (string.IsNullOrWhiteSpace(bossId))
            {
                continue;
            }
            if (string.Equals(bossId, mob.Name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (!string.IsNullOrWhiteSpace(mob.BossClassName)
                && string.Equals(bossId, mob.BossClassName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Ghi nhận nâng cấp trang bị thành công cho nhiệm vụ nâng trang bị.</summary>
    public static void OnEquipmentUpgraded(Player player)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is not null && nv.LoaiNv == LoaiNangTrangBi)
        {
            Advance(player, nv);
        }
    }

    /// <summary>Ghi nhận nhận nhiệm vụ chính mới cho nhiệm vụ làm task.</summary>
    public static void OnTaskAssigned(Player player)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is not null && nv.LoaiNv == LoaiLamTask)
        {
            Advance(player, nv);
        }
    }

    private static void Advance(Player player, BoMongMission nv)
    {
        nv.TienDo++;
        CheckProgress(player, nv);
        SaveMission(player);
        if (nv.TienDo >= nv.YeuCau)
        {
            CompleteMission(player);
        }
    }

    /// <summary>Cập nhật tiến độ nhiệm vụ đạt sức mạnh khi sức mạnh thay đổi.</summary>
    public static void CheckDatSm(Player player, byte type)
    {
        if (player is null || player.IsBot || type != 0)
        {
            return;
        }
        SyncDatSm(player);
    }

    /// <summary>Đồng bộ tiến độ nhiệm vụ đạt sức mạnh theo sức mạnh hiện tại.</summary>
    public static void SyncDatSm(Player player)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is null || nv.LoaiNv != LoaiDatSm)
        {
            return;
        }
        int oldTienDo = nv.TienDo;
        nv.TienDo = (int)Math.Min(Math.Max(player.Info.Power, 0), nv.YeuCau);
        if (oldTienDo != nv.TienDo)
        {
            CheckProgress(player, nv);
            SaveMission(player);
        }
        if (nv.TienDo >= nv.YeuCau)
        {
            CompleteMission(player);
        }
    }

    /// <summary>Kiểm tra nhiệm vụ đạt sức mạnh sau khi nhân vật đăng nhập vào bản đồ.</summary>
    public static void CheckDatSmAfterLogin(Player player)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is not null && nv.LoaiNv == LoaiDatSm)
        {
            SyncDatSm(player);
        }
    }

    /// <summary>Cập nhật nhiệm vụ theo thời gian mỗi giây: luyện tập và nạp tiền.</summary>
    public static void Tick(Player player, long now)
    {
        if (player is null || player.IsBot)
        {
            return;
        }
        try
        {
            CheckTrain(player, now);
            CheckNapTien(player);
        }
        catch (Exception ex)
        {
            Log.Error("BoMongService.Tick", ex);
        }
    }

    private static void CheckTrain(Player player, long now)
    {
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is null || nv.LoaiNv != LoaiTrain)
        {
            return;
        }
        bool online = player.Session is not null && player.Session.User is not null;
        if (online)
        {
            if (player.TrainStartTime == 0)
            {
                player.TrainStartTime = now;
                SaveMission(player);
            }
            long trainTime = (now - player.TrainStartTime) / 1000;
            if (trainTime < 0)
            {
                trainTime = 0;
            }
            int oldTienDo = nv.TienDo;
            player.TrainDurationAccumulated = trainTime;
            nv.TienDo = (int)Math.Min(trainTime, int.MaxValue);
            if (oldTienDo != nv.TienDo)
            {
                CheckProgress(player, nv);
                SaveMission(player);
            }
            if (player.TrainDurationAccumulated >= nv.YeuCau)
            {
                CompleteMission(player);
                player.TrainStartTime = 0;
                player.TrainDurationAccumulated = 0;
            }
        }
        else
        {
            if (player.TrainStartTime > 0)
            {
                long elapsed = Math.Max(0, (now - player.TrainStartTime) / 1000);
                player.TrainDurationAccumulated += elapsed;
                nv.TienDo = (int)Math.Min(player.TrainDurationAccumulated, int.MaxValue);
                SaveMission(player);
            }
            player.TrainStartTime = 0;
        }
    }

    private static void CheckNapTien(Player player)
    {
        BoMongMission? nv = player.CurrentNhiemVuBoMong;
        if (nv is null || nv.LoaiNv != LoaiNapTien)
        {
            return;
        }
        if (player.Session?.User is null)
        {
            return;
        }
        UserData? userData;
        try
        {
            userData = new UserRepository().FindById(player.Session.User.Id);
        }
        catch (Exception ex)
        {
            Log.Error("BoMongService.CheckNapTien", ex);
            return;
        }
        if (userData is null)
        {
            return;
        }
        int currentCoin = userData.Coin;
        if (player.LastCoinValue == 0)
        {
            player.LastCoinValue = currentCoin;
            SaveLastCoinValue(player);
            nv.TienDo = 0;
            SaveMission(player);
            return;
        }
        int oldTienDo = nv.TienDo;
        nv.TienDo = Math.Max(0, currentCoin - player.LastCoinValue);
        if (oldTienDo != nv.TienDo)
        {
            CheckProgress(player, nv);
            SaveMission(player);
        }
        if (nv.TienDo >= nv.YeuCau)
        {
            CompleteMission(player);
        }
    }

    private static string GetMissionInfo(BoMongMission nv)
    {
        if (nv is null)
        {
            return "Không có nhiệm vụ";
        }
        string tenLoai = string.Empty;
        string yeuCau = string.Empty;
        switch (nv.LoaiNv)
        {
            case LoaiKillMob:
                tenLoai = "Giết Quái";
                yeuCau = $"Giết {nv.YeuCau} quái";
                break;
            case LoaiNapTien:
                tenLoai = "Nạp Tiền";
                yeuCau = $"Nạp {Utils.Utils.FormatNumber(nv.YeuCau)} coin";
                break;
            case LoaiDatSm:
                tenLoai = "Đạt Sức Mạnh";
                yeuCau = $"Đạt {Utils.Utils.FormatNumber(nv.YeuCau)} sức mạnh";
                break;
            case LoaiKillBoss:
                tenLoai = "Diệt Boss";
                if (nv.BossIds.Length > 0)
                {
                    yeuCau = $"Diệt {nv.YeuCau} boss: {string.Join(", ", nv.BossIds)}";
                }
                else
                {
                    yeuCau = $"Diệt {nv.YeuCau} boss";
                }
                break;
            case LoaiNangTrangBi:
                tenLoai = "Nâng Trang Bị";
                yeuCau = $"Nâng cấp trang bị {nv.YeuCau} lần";
                break;
            case LoaiTrain:
                tenLoai = "Luyện Tập";
                yeuCau = $"Luyện tập {nv.YeuCau} giây";
                break;
            case LoaiLamTask:
                tenLoai = "Làm Nhiệm Vụ";
                yeuCau = $"Hoàn thành {nv.YeuCau} nhiệm vụ";
                break;
        }
        string tenDoKho = nv.DoKho switch
        {
            DoKhoEasy => "Dễ",
            DoKhoNormal => "Thường",
            DoKhoHard => "Khó",
            _ => string.Empty
        };
        return $"Nhiệm vụ: {tenLoai}\n"
            + $"Độ khó: {tenDoKho}\n"
            + $"Yêu cầu: {yeuCau}\n"
            + $"Tiến độ: {nv.TienDo}/{nv.YeuCau}\n"
            + $"Thưởng: {nv.DiemThuong} điểm";
    }

    private static void ShowSay(Player player, string say)
    {
        player.Service.SendOpenUISay((short)NpcNames.BO_MONG, say, 0);
    }

    private static void ShowConfirm(Player player, short npcId, short avatar, string say,
        params (int Key, string Title)[] items)
    {
        player.Menus.Clear();
        foreach (var item in items)
        {
            player.Menus.Add(new MenuEntry(item.Key, item.Title));
        }
        player.Service.SendOpenUIConfirm(npcId, say, avatar, items.Select(i => i.Title).ToArray());
    }
}
