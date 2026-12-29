// ============================================================================
// Tệp: TopLoader.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Truy vấn cơ sở dữ liệu để tải dữ liệu từng bảng xếp hạng
// ============================================================================

using NgocRongHoanKy.Utils;
using Db = NgocRongHoanKy.Database.Database;

namespace NgocRongHoanKy.Game.Rankings;

/// <summary>
/// Tải danh sách xếp hạng cho từng loại Top từ cơ sở dữ liệu.
/// Mọi lỗi truy vấn được ghi log và trả về danh sách rỗng, không làm gián đoạn máy chủ.
/// </summary>
public static class TopLoader
{
    private static readonly object RewardTableLock = new();
    private static bool _rewardTableReady;

    private static void EnsureRewardDhvtSieuHangTable()
    {
        if (_rewardTableReady)
        {
            return;
        }
        lock (RewardTableLock)
        {
            if (_rewardTableReady)
            {
                return;
            }
            Db.Execute(
                "CREATE TABLE IF NOT EXISTS `nr_dhvt_sieu_hang_reward` ("
                + "`id` int NOT NULL AUTO_INCREMENT, "
                + "`player_id` int NOT NULL DEFAULT 0, "
                + "`point` int NOT NULL DEFAULT 0, "
                + "`reward` int NOT NULL DEFAULT 0, "
                + "`create_date` datetime(6) DEFAULT NULL, "
                + "`modify_date` datetime(6) DEFAULT NULL, "
                + "PRIMARY KEY (`id`), "
                + "KEY `idx_player_id` (`player_id`)"
                + ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4");
            _rewardTableReady = true;
        }
    }

    public static List<TopInfo> Load(TopType type)
    {
        try
        {
            return type switch
            {
                TopType.Power => LoadPower(),
                TopType.Exchange => LoadExchange(),
                TopType.DhvtSieuHang => LoadDhvtSieuHang(),
                TopType.RewardDhvtSieuHang => LoadRewardDhvtSieuHang(),
                TopType.Vqtd => LoadVqtd(),
                TopType.Whis => LoadWhis(),
                TopType.WhisReward => LoadWhisRewardSnapshotFromDb(),
                TopType.Task => LoadTask(),
                TopType.Raiti => LoadEventTet(0, "Số lần hạ: {0}", "raiti"),
                TopType.UsingGoldbar => LoadUseGoldbar(),
                TopType.DisciplePower => LoadDisciplePower(0),
                TopType.KillBoss => LoadEventTet(3, "Điểm hạ Boss: {0}", "boss"),
                TopType.NuocMiaSizeM => LoadEventTet(4, "Số lần sử dụng: {0}", "boss"),
                TopType.NuocMiaSizeXxl => LoadEventTet(5, "Số lần sử dụng: {0}", "boss"),
                TopType.DtMabu => LoadDisciplePower(2),
                TopType.DuocBac => LoadEventTet(6, "Số lần sử dụng: {0}", "boss"),
                TopType.DuocVang => LoadEventTet(7, "Số lần sử dụng: {0}", "boss"),
                TopType.HopQuaThuong => LoadEventTet(8, "Số lần sử dụng: {0}", "boss"),
                TopType.HopQuaVip => LoadEventTet(9, "Số lần sử dụng: {0}", "boss"),
                TopType.HopQuaDacBiet => LoadEventTet(10, "Số lần sử dụng: {0}", "boss"),
                TopType.Banh1Trung => LoadEventTet(11, "Số lần sử dụng: {0}", "boss"),
                TopType.Banh2Trung => LoadEventTet(12, "Số lần sử dụng: {0}", "boss"),
                TopType.BanhDacBiet => LoadEventTet(13, "Số lần sử dụng: {0}", "boss"),
                _ => new List<TopInfo>()
            };
        }
        catch (Exception ex)
        {
            Log.Error($"TopLoader.Load({type})", ex);
            return LoadFallback(type);
        }
    }

    private static List<TopInfo> LoadPower()
    {
        const string sql = "SELECT `id`, `name`, `head2`, `body`, `leg`, "
            + "CAST(JSON_UNQUOTE(JSON_EXTRACT(`info`,'$.power')) AS UNSIGNED) AS power "
            + "FROM `nr_player` ORDER BY power DESC LIMIT 100";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long power = TopRow.Long(row, "power");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Sức mạnh: {Utils.Utils.FormatNumber(power)}",
                Info2 = string.Empty,
                Score = power
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadTask()
    {
        const string sql = "SELECT pl.`id`, pl.`name`, pl.`head2`, pl.`body`, pl.`leg`, "
            + "CAST(JSON_UNQUOTE(JSON_EXTRACT(pl.task, '$.id')) AS UNSIGNED) AS task, "
            + "CAST(JSON_UNQUOTE(JSON_EXTRACT(pl.task, '$.index')) AS UNSIGNED) AS indexTask, "
            + "CAST(JSON_UNQUOTE(JSON_EXTRACT(pl.task, '$.count')) AS UNSIGNED) AS countTask, "
            + "CAST(JSON_UNQUOTE(JSON_EXTRACT(pl.task, '$.lastTask')) AS UNSIGNED) AS lastTask "
            + "FROM `nr_player` pl ORDER BY task DESC, indexTask DESC, countTask DESC, lastTask ASC LIMIT 100";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long mainTask = TopRow.Long(row, "task");
            long subTask = TopRow.Long(row, "indexTask");
            long count = TopRow.Long(row, "countTask");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Nv chính: {mainTask}, Nv phụ: {subTask} - {count}",
                Info2 = string.Empty,
                Score = mainTask
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadUseGoldbar()
    {
        const string sql = "SELECT p.id, p.name, p.head2, p.body, p.leg, "
            + "CAST(JSON_EXTRACT(e.point,'$[2]') AS UNSIGNED) AS goldbar "
            + "FROM nr_event_tet e JOIN nr_player p ON e.player_id=p.id "
            + "ORDER BY goldbar DESC LIMIT 100";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long goldUse = TopRow.Long(row, "goldbar");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Số thỏi vàng đã dùng: {goldUse}",
                Info2 = string.Empty,
                Score = goldUse
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadDisciplePower(int type)
    {
        string sql = "SELECT p.id, p.name, p.head2, p.body, p.leg, "
            + "CAST(JSON_EXTRACT(e.info,'$.power') AS UNSIGNED) AS power "
            + "FROM nr_disciple e JOIN nr_player p ON e.id=-p.id ";
        if (type > 0)
        {
            sql += "WHERE e.type = @type ";
        }

        sql += "ORDER BY power DESC LIMIT 100";
        List<Dictionary<string, object?>> rows = type > 0
            ? Db.Query(sql, Db.Param("@type", type))
            : Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long power = TopRow.Long(row, "power");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Sức mạnh đệ tử : {Utils.Utils.FormatNumber(power)}",
                Info2 = string.Empty,
                Score = power
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadWhis()
    {
        const string sql = "SELECT np.id, np.name, np.head2, np.body, np.leg, neo.current_level AS point "
            + "FROM nr_player np LEFT JOIN nr_whis neo ON np.id = neo.player_id "
            + "ORDER BY point DESC LIMIT 20";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 20));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long point = TopRow.Long(row, "point");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Level cao nhất: {Utils.Utils.FormatNumber(point)}",
                Info2 = string.Empty,
                Score = point
            });
            if (result.Count >= 20)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>
    /// Phương án dự phòng khi chưa có bản chụp danh sách Top WHIS lần trước:
    /// đọc bảng nr_whis_reward đang chờ trao thưởng.
    /// </summary>
    private static List<TopInfo> LoadWhisRewardSnapshotFromDb()
    {
        const string sql = "SELECT p.id, p.name, p.head2, p.body, p.leg, r.point AS point "
            + "FROM nr_whis_reward r JOIN nr_player p ON p.id = r.player_id "
            + "WHERE r.reward = 0 ORDER BY r.point ASC LIMIT 20";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 20));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long point = TopRow.Long(row, "point");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Thứ hạng: {point}",
                Info2 = string.Empty,
                Score = point
            });
            if (result.Count >= 20)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadVqtd()
    {
        const string sql = "SELECT np.id, np.name, np.head2, np.body, np.leg, SUM(neo.point) AS point "
            + "FROM nr_player np LEFT JOIN nr_event_vqtd neo ON np.id = neo.player_name "
            + "GROUP BY np.id, np.name, np.head2, np.body, np.leg ORDER BY point DESC LIMIT 100";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long point = TopRow.Long(row, "point");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Số lượt quay: {Utils.Utils.FormatNumber(point)}",
                Info2 = string.Empty,
                Score = point
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadExchange()
    {
        const string sql = "SELECT np.id, np.name, np.head2, np.body, np.leg, SUM(neo.point) AS point "
            + "FROM nr_player np LEFT JOIN nr_event_open neo ON np.name = neo.player_name "
            + "GROUP BY np.id, np.name, np.head2, np.body, np.leg ORDER BY point DESC LIMIT 100";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long point = TopRow.Long(row, "point");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Số lượng: {Utils.Utils.FormatNumber(point)}",
                Info2 = string.Empty,
                Score = point
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadDhvtSieuHang()
    {
        const string sql = "SELECT np.id, np.name, np.head2, np.body, np.leg, neo.is_reward, neo.top AS point "
            + "FROM nr_player np INNER JOIN nr_top_dhvt_sieu_hang_1 neo ON np.id = neo.player_id "
            + "GROUP BY np.id, np.name, np.head2, np.body, np.leg, neo.is_reward, neo.top "
            + "ORDER BY point ASC LIMIT 100";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long power = TopRow.Long(row, "point");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                IsReward = TopRow.Int(row, "is_reward") == 1,
                Info = $"{Utils.Utils.FormatNumber(DhvtGoldReward(power))} thỏi vàng/ngày",
                Info2 = string.Empty,
                Score = power
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    private static List<TopInfo> LoadRewardDhvtSieuHang()
    {
        EnsureRewardDhvtSieuHangTable();
        const string sql = "SELECT np.id, np.name, np.head2, np.body, np.leg, neo.point AS point "
            + "FROM nr_player np INNER JOIN nr_dhvt_sieu_hang_reward neo ON np.id = neo.player_id "
            + "WHERE neo.point > 0 ORDER BY point DESC LIMIT 50";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 50));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long power = TopRow.Long(row, "point");
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = $"Số thỏi vàng được nhận: {Utils.Utils.FormatNumber(DhvtGoldReward(power))}",
                Info2 = string.Empty,
                Score = power
            });
            if (result.Count >= 50)
            {
                break;
            }
        }

        return result;
    }

    private static short DhvtGoldReward(long rank)
    {
        if (rank == 1)
        {
            return 200;
        }

        if (rank < 10)
        {
            return 50;
        }

        if (rank < 50)
        {
            return 10;
        }

        return 0;
    }

    /// <summary>
    /// Tải bảng xếp hạng sự kiện Tết theo vị trí phần tử trong cột point (mảng JSON).
    /// </summary>
    private static List<TopInfo> LoadEventTet(int index, string infoFormat, string alias)
    {
        string sql = "SELECT p.id, p.name, p.head2, p.body, p.leg, "
            + $"CAST(JSON_EXTRACT(e.point,'$[{index}]') AS UNSIGNED) AS {alias} "
            + "FROM nr_event_tet e JOIN nr_player p ON e.player_id=p.id "
            + $"ORDER BY {alias} DESC LIMIT 100";
        List<Dictionary<string, object?>> rows = Db.Query(sql);
        List<TopInfo> result = new(Math.Min(rows.Count, 100));
        int rank = 1;
        foreach (Dictionary<string, object?> row in rows)
        {
            long point = TopRow.Long(row, alias);
            result.Add(new TopInfo
            {
                Rank = rank++,
                PlayerId = TopRow.Int(row, "id"),
                Name = TopRow.Str(row, "name"),
                Head = TopRow.Short(row, "head2"),
                Body = TopRow.Short(row, "body"),
                Leg = TopRow.Short(row, "leg"),
                Info = string.Format(infoFormat, point),
                Info2 = string.Empty,
                Score = point
            });
            if (result.Count >= 100)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>
    /// Dự phòng cho các bảng xếp hạng cũ lưu trong nr_top_power / nr_top_boss
    /// khi bảng nguồn chính không tồn tại hoặc truy vấn lỗi.
    /// </summary>
    private static List<TopInfo> LoadFallback(TopType type)
    {
        try
        {
            if (type == TopType.Power)
            {
                const string sql = "SELECT p.id, p.name, p.head2, p.body, p.leg, t.point AS power "
                    + "FROM nr_top_power t JOIN nr_player p ON p.id = t.player_name "
                    + "ORDER BY t.point DESC LIMIT 100";
                List<Dictionary<string, object?>> rows = Db.Query(sql);
                List<TopInfo> result = new(Math.Min(rows.Count, 100));
                int rank = 1;
                foreach (Dictionary<string, object?> row in rows)
                {
                    long power = TopRow.Long(row, "power");
                    result.Add(new TopInfo
                    {
                        Rank = rank++,
                        PlayerId = TopRow.Int(row, "id"),
                        Name = TopRow.Str(row, "name"),
                        Head = TopRow.Short(row, "head2"),
                        Body = TopRow.Short(row, "body"),
                        Leg = TopRow.Short(row, "leg"),
                        Info = $"Sức mạnh: {Utils.Utils.FormatNumber(power)}",
                        Info2 = string.Empty,
                        Score = power
                    });
                    if (result.Count >= 100)
                    {
                        break;
                    }
                }

                return result;
            }

            if (type == TopType.KillBoss)
            {
                const string sql = "SELECT p.id, p.name, p.head2, p.body, p.leg, b.point AS boss "
                    + "FROM nr_top_boss b JOIN nr_player p ON p.name = b.player_name "
                    + "ORDER BY b.point DESC LIMIT 100";
                List<Dictionary<string, object?>> rows = Db.Query(sql);
                List<TopInfo> result = new(Math.Min(rows.Count, 100));
                int rank = 1;
                foreach (Dictionary<string, object?> row in rows)
                {
                    long point = TopRow.Long(row, "boss");
                    result.Add(new TopInfo
                    {
                        Rank = rank++,
                        PlayerId = TopRow.Int(row, "id"),
                        Name = TopRow.Str(row, "name"),
                        Head = TopRow.Short(row, "head2"),
                        Body = TopRow.Short(row, "body"),
                        Leg = TopRow.Short(row, "leg"),
                        Info = $"Điểm hạ Boss: {point}",
                        Info2 = string.Empty,
                        Score = point
                    });
                    if (result.Count >= 100)
                    {
                        break;
                    }
                }

                return result;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"TopLoader.LoadFallback({type})", ex);
        }

        return new List<TopInfo>();
    }
}
