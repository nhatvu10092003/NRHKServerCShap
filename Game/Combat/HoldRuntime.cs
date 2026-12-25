// ============================================================================
// Tệp: HoldRuntime.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý trạng thái khống chế (kỹ năng Trói) giữa người thi triển và
//            mục tiêu là người chơi hoặc quái trong thời gian hiệu lực.
// ============================================================================

using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;

namespace NgocRongHoanKy.Game.Combat;

/// <summary>Phiên khống chế một mục tiêu cho tới khi hết giờ, người thi triển bị khống chế hoặc di chuyển.</summary>
public sealed class HoldRuntime
{
    private readonly object _sync = new();
    private readonly Zone? _zone;
    private readonly Player _holder;
    private readonly object _detainee;
    private int _seconds;
    private bool _closed;

    public Player Holder => _holder;
    public object Detainee => _detainee;
    public bool IsClosed => _closed;

    public HoldRuntime(Zone? zone, Player holder, object detainee, int seconds)
    {
        _zone = zone;
        _holder = holder;
        _detainee = detainee;
        _seconds = seconds;
    }

    public void Start()
    {
        _holder.Hold = this;
        _holder.IsHeld = true;
        if (_detainee is MobRuntime mob)
        {
            mob.Hold = this;
            mob.IsHeld = true;
            BroadcastHolderEffect(mob.MobId, SkillHold.AddEffect, SkillHold.Monster);
        }
        else if (_detainee is Player target)
        {
            target.Hold = this;
            target.IsHeld = true;
            BroadcastHolderEffect(target.Id, SkillHold.AddEffect, SkillHold.Character);
        }
        _ = RunAsync();
    }

    private async Task RunAsync()
    {
        while (!_closed)
        {
            Update();
            if (_closed)
            {
                break;
            }
            try
            {
                await Task.Delay(1000).ConfigureAwait(false);
            }
            catch
            {
                break;
            }
        }
    }

    private void Update()
    {
        _seconds--;
        if (_holder.IsFreeze || _holder.IsSleep || _holder.IsStone || _holder.IsBlind || _seconds <= 0)
        {
            Close();
        }
    }

    public void Close()
    {
        lock (_sync)
        {
            if (_closed)
            {
                return;
            }
            _closed = true;
        }
        _holder.IsHeld = false;
        if (_zone is not null)
        {
            _zone.BroadcastSetEffect(_holder.Id, SkillHold.RemoveEffect, SkillHold.Character, 32);
        }
        if (_detainee is MobRuntime mob)
        {
            mob.IsHeld = false;
            mob.Hold = null;
            if (_zone is not null)
            {
                _zone.BroadcastSetEffect(mob.MobId, SkillHold.RemoveEffect, SkillHold.Monster, 32);
            }
        }
        else if (_detainee is Player target)
        {
            target.IsHeld = false;
            if (_zone is not null)
            {
                _zone.BroadcastSetEffect(target.Id, SkillHold.RemoveEffect, SkillHold.Character, 32);
            }
            target.Hold = null;
        }
        if (ReferenceEquals(_holder.Hold, this))
        {
            _holder.Hold = null;
        }
    }

    private void BroadcastHolderEffect(int targetId, byte status, byte type)
    {
        if (_zone is null)
        {
            return;
        }
        _zone.BroadcastSetEffect(targetId, status, type, 32, _holder.Id);
    }
}
