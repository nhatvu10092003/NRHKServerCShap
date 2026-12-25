// ============================================================================
// Tệp: TopEntry.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Lưu trữ, sắp xếp và tính thời gian cập nhật của một bảng xếp hạng
// ============================================================================

using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Rankings;

/// <summary>
/// Một bảng xếp hạng trong bộ nhớ: danh sách người chơi, điểm thấp nhất, thời gian cập nhật.
/// </summary>
public sealed class TopEntry
{
    private readonly object _sync = new();
    private readonly List<TopInfo> _elements = new();

    public TopType Id { get; }
    public string Name { get; }
    public byte PacketType { get; }
    public int Limit { get; }
    public bool IsToggle { get; }
    public bool Loaded { get; private set; }
    public long LowestScore { get; private set; } = -1;

    public bool IsFastUpdate => Id is TopType.Raiti or TopType.UsingGoldbar;

    public static long LastFastUpdateTime { get; private set; } = JavaTime.CurrentTimeMillis();

    public TopEntry(TopType id, string name, byte packetType, int limit, bool isToggle = false)
    {
        Id = id;
        Name = name;
        PacketType = packetType;
        Limit = Math.Max(0, limit);
        IsToggle = isToggle;
    }

    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _elements.Count;
            }
        }
    }

    public static void MarkFastUpdate()
    {
        LastFastUpdateTime = JavaTime.CurrentTimeMillis();
    }

    /// <summary>
    /// Thay toàn bộ danh sách xếp hạng bằng dữ liệu mới tải về và sắp xếp lại.
    /// </summary>
    public void Replace(IEnumerable<TopInfo> items)
    {
        lock (_sync)
        {
            _elements.Clear();
            if (items is not null)
            {
                _elements.AddRange(items);
            }

            SortUnsafe();
            LowestScore = ComputeLowestScoreUnsafe();
            Loaded = true;
        }
    }

    public void Sort()
    {
        lock (_sync)
        {
            SortUnsafe();
        }
    }

    public void UpdateLowestScore()
    {
        lock (_sync)
        {
            LowestScore = ComputeLowestScoreUnsafe();
        }
    }

    public List<TopInfo> GetSnapshot()
    {
        lock (_sync)
        {
            return new List<TopInfo>(_elements);
        }
    }

    public TopInfo? GetTopInfo(int playerId)
    {
        lock (_sync)
        {
            return _elements.FirstOrDefault(x => x.PlayerId == playerId);
        }
    }

    /// <summary>
    /// Cập nhật thông tin người chơi đã có trong bảng, nếu chưa có thì thêm mới.
    /// </summary>
    public void AddTopInfo(TopInfo info)
    {
        if (info is null)
        {
            return;
        }

        lock (_sync)
        {
            if (_elements.Count >= Limit && Limit > 0)
            {
                _elements[Limit - 1] = info;
            }
            else
            {
                _elements.Add(info);
            }
        }
    }

    /// <summary>
    /// Cập nhật điểm và thông tin hiển thị của một người chơi đã có trong bảng.
    /// </summary>
    public bool UpdateExisting(int playerId, long score, int head, int body, int leg, string info)
    {
        lock (_sync)
        {
            TopInfo? existing = _elements.FirstOrDefault(x => x.PlayerId == playerId);
            if (existing is null)
            {
                return false;
            }

            existing.Score = score;
            existing.Head = head;
            existing.Body = body;
            existing.Leg = leg;
            existing.Info = info;
            return true;
        }
    }

    private void SortUnsafe()
    {
        if (IsToggle)
        {
            _elements.Sort(static (a, b) => a.Score.CompareTo(b.Score));
        }
        else
        {
            _elements.Sort(static (a, b) => b.Score.CompareTo(a.Score));
        }
    }

    private long ComputeLowestScoreUnsafe()
    {
        if (_elements.Count < Limit)
        {
            return 0;
        }

        if (_elements.Count == 0)
        {
            return 0;
        }

        long lowest = long.MaxValue;
        foreach (TopInfo top in _elements)
        {
            if (top.Score < lowest)
            {
                lowest = top.Score;
            }
        }

        return lowest == long.MaxValue ? 0 : lowest;
    }

    /// <summary>
    /// Chuỗi thời gian cập nhật kế tiếp hiển thị trên tiêu đề bảng xếp hạng.
    /// </summary>
    public string GetTimeUntilNextUpdate()
    {
        if (IsFastUpdate)
        {
            long remaining = 30000 - (JavaTime.CurrentTimeMillis() - LastFastUpdateTime);
            if (remaining <= 0)
            {
                return "Thời gian cập nhật lại : 0 giây";
            }

            return $"Thời gian cập nhật lại : {remaining / 1000} giây";
        }

        DateTime now = DateTime.Now;
        int minute = now.Minute;
        int nextMinute = minute < 15 ? 15 : minute < 30 ? 30 : minute < 45 ? 45 : 60;
        int remainingMinutes = nextMinute - minute - 1;
        int remainingSeconds = 59 - now.Second;
        return $"Thời gian cập nhật lại : {remainingMinutes}p{remainingSeconds}s";
    }
}
