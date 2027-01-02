// ============================================================================
// Tệp: Player.World.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Phần mở rộng của Player cho thế giới: đổi bản đồ theo điểm dịch chuyển,
//            đổi khu vực, di chuyển và kiểm tra di chuyển, dịch chuyển tức thời, tàu
//            vũ trụ, về nhà, nhiệm vụ chuyển bước và trạng thái di chuyển của nhân vật.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.Tasks;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Players;

public sealed partial class Player
{
    public short PreX { get; set; }
    public short PreY { get; set; }
    public int TickMove { get; set; }
    public int NumCheck { get; set; }
    public long LastTick { get; set; }
    public long LastTimeMove { get; set; }
    public long LastPickup { get; set; }
    public long LastTimeRequestChangeZone { get; set; }
    public long LastEnterMap { get; set; }
    public long LastTransport { get; set; }
    public long LastTimeGoto { get; set; }
    public int TransportToMap { get; set; } = -1;
    public int TransportMaxTime { get; set; }
    public byte TransportCmd { get; set; }
    public List<MapTransportInfo>? ListMapTransport { get; set; }

    /// <summary>Nhân vật có thể di chuyển hay không (khuôn mẫu Player.meCanMove).</summary>
    public bool MeCanMove()
    {
        return !IsDeadFlag && !IsBlind && !IsFreeze && !IsSleep && !IsCharge && !IsStone
            && !(Hold is not null && ReferenceEquals(Hold.Detainee, this));
    }

    /// <summary>Chuyển bước nhiệm vụ hiện tại (khuôn mẫu Player.taskNext).</summary>
    public void TaskNext()
    {
        if (TaskMain is null)
        {
            return;
        }
        TaskMain.Index++;
        TaskMain.Count = 0;
        using (var ms = new Message(Command.TASK_NEXT))
        {
            ms.Writer.Flush();
            Service.SendMessage(ms);
        }
        TaskMain.LastTask = unchecked((int)JavaTime.CurrentTimeMillis());
    }

    /// <summary>Cộng số lượng nhiệm vụ và tự chuyển bước khi đủ điều kiện (khuôn mẫu Player.updateTaskCount).</summary>
    public void UpdateTaskCount(int add)
    {
        if (TaskMain is null)
        {
            return;
        }
        TaskMain.Count += add;
        switch (TaskMain.Id)
        {
            case 1:
                Service.SendThongBao($"Bạn đánh được {TaskMain.Count}/5 mộc nhân");
                break;
            case 2:
                Service.SendThongBao($"Bạn nhặt được {TaskMain.Count}/10 Đùi gà");
                break;
        }
        using (var ms = new Message(Command.TASK_UPDATE))
        {
            ms.Writer.WriteShort((short)TaskMain.Count);
            ms.Writer.Flush();
            Service.SendMessage(ms);
        }
        var template = ServerData.Current?.TaskTemplates.FirstOrDefault(t => t.Id == TaskMain.Id);
        int countMax = template is not null && TaskMain.Index >= 0 && TaskMain.Index < template.Counts.Length
            ? template.Counts[TaskMain.Index]
            : 0;
        if (countMax > 0)
        {
            if (TaskMain.Count >= countMax)
            {
                TaskNext();
            }
        }
        else
        {
            TaskNext();
        }
        TaskMain.LastTask = unchecked((int)JavaTime.CurrentTimeMillis());
    }

    /// <summary>Kiểm tra ngưỡng sức mạnh/bang hội để tự chuyển bước nhiệm vụ (khuôn mẫu Player.updateEveryOneSeconds).</summary>
    public void CheckTaskPowerThresholds()
    {
        if (TaskMain is null)
        {
            return;
        }
        long power = Info.Power;
        switch (TaskMain.Id)
        {
            case 7 when TaskMain.Index == 0 && power >= 16000:
                TaskNext();
                break;
            case 8 when TaskMain.Index == 0 && power >= 40000:
                TaskNext();
                break;
            case 12 when TaskMain.Index == 0 && ClanRef is not null:
                TaskNext();
                break;
            case 14 when TaskMain.Index == 0 && power >= 200000:
                TaskNext();
                break;
            case 15 when TaskMain.Index == 0 && power >= 500000:
                TaskNext();
                break;
            case 20 when TaskMain.Index == 0 && power >= 600000000:
                TaskNext();
                break;
            case 21 when TaskMain.Index == 0 && power >= 2000000000:
                TaskNext();
                break;
        }
    }

    /// <summary>Kiểm tra quyền vào bản đồ theo sức mạnh, nhiệm vụ và tài khoản (khuôn mẫu Player.checkCanEnter).</summary>
    public bool CheckCanEnter(int mapId)
    {
        var user = Session?.User;
        if (user is not null && user.Role == 1)
        {
            return true;
        }
        if (mapId >= 156 && mapId <= 158)
        {
            return Info.Power > 40_000_000_000L && user is not null && user.Activated == 1;
        }
        if (mapId >= 168 && mapId <= 182)
        {
            return true;
        }
        if (mapId >= 160 && mapId <= 163)
        {
            return true;
        }
        if (mapId == 155 || mapId == 183 || mapId == 184)
        {
            return true;
        }
        if (mapId >= 105 && mapId <= 110)
        {
            return TaskMain is not null && TaskMain.Id >= 26;
        }
        if (TaskMain is not null && TaskMain.Id >= 26)
        {
            return true;
        }
        if (Info.Power > 110_000_000_000L)
        {
            return true;
        }
        if (mapId == 52 || BuildAccessMapList().Contains(mapId))
        {
            return true;
        }
        var map = ServerData.Current?.GetMap(mapId);
        return map is not null && map.IsMapSpecial();
    }

    private HashSet<int> BuildAccessMapList()
    {
        var list = new HashSet<int> { 21, 52 };
        if (IsBot || TaskMain is null)
        {
            return list;
        }
        if (Gender == 0)
        {
            list.Add(21);
        }
        if (Gender == 1)
        {
            list.Add(22);
        }
        if (Gender == 2)
        {
            list.Add(23);
        }
        int id = TaskMain.Id;
        int index = TaskMain.Index;
        if (id >= 1)
        {
            list.Add(0);
            list.Add(7);
            list.Add(14);
        }
        if (id >= 2)
        {
            list.Add(1);
            list.Add(8);
            list.Add(15);
        }
        if (id > 3 || (id == 3 && index >= 1))
        {
            list.Add(42);
            list.Add(43);
            list.Add(44);
        }
        if (id >= 6)
        {
            list.Add(2);
            list.Add(9);
            list.Add(16);
            list.Add(24);
            list.Add(25);
            list.Add(26);
            list.Add(84);
        }
        if (id >= 7)
        {
            list.Add(3);
            list.Add(11);
            list.Add(17);
        }
        if (id >= 8)
        {
            list.Add(4);
            list.Add(12);
            list.Add(18);
        }
        if (id > 8 || (id == 8 && index >= 3))
        {
            list.Add(47);
        }
        if (id > 9 || (id == 9 && index >= 2))
        {
            list.Add(46);
            list.Add(45);
        }
        if (id >= 11)
        {
            list.Add(5);
            list.Add(13);
            list.Add(20);
        }
        if (id >= 13)
        {
            list.Add(27);
            list.Add(28);
            list.Add(29);
            list.Add(31);
            list.Add(32);
            list.Add(33);
            list.Add(35);
            list.Add(36);
            list.Add(37);
        }
        if (id >= 15)
        {
            list.Add(30);
            list.Add(34);
            list.Add(38);
        }
        if (TypeTrainning >= 2)
        {
            list.Add(45);
        }
        if (id >= 16)
        {
            list.Add(6);
            list.Add(10);
            list.Add(19);
        }
        if (id >= 18)
        {
            list.Add(68);
            list.Add(69);
            list.Add(70);
            list.Add(71);
            list.Add(72);
            list.Add(64);
            list.Add(65);
        }
        if (id >= 19)
        {
            list.Add(63);
            list.Add(66);
            list.Add(67);
            list.Add(73);
            list.Add(74);
            list.Add(75);
            list.Add(76);
            list.Add(77);
        }
        if (id >= 20)
        {
            list.Add(79);
            list.Add(81);
            list.Add(82);
            list.Add(83);
        }
        if (id >= 21)
        {
            list.Add(102);
            list.Add(80);
            list.Add(92);
            list.Add(93);
        }
        if (id >= 22)
        {
            list.Add(94);
            list.Add(95);
            list.Add(96);
        }
        if (id >= 23)
        {
            list.Add(97);
            list.Add(104);
        }
        if (id >= 24)
        {
            list.Add(98);
            list.Add(99);
        }
        if (id >= 25)
        {
            list.Add(100);
        }
        if (id >= 26)
        {
            for (int i = 1; i <= 200; i++)
            {
                list.Add(i);
            }
        }
        if (Info.Power < 1_500_000L)
        {
            list.Add(111);
        }
        return list;
    }

    /// <summary>Người chơi đi qua điểm dịch chuyển trên bản đồ (khuôn mẫu Player.requestChangeMap).</summary>
    public void RequestChangeMap()
    {
        try
        {
            if (IsDeadFlag)
            {
                return;
            }
            var zone = Zone;
            var map = zone?.Map;
            if (zone is null || map is null)
            {
                return;
            }
            var way = map.FindWaypoint(X, Y);
            if (way is null)
            {
                return;
            }
            int mapId = way.Next;
            var nextMap = ServerData.Current?.GetMap(mapId);
            if (nextMap is null)
            {
                return;
            }
            if (map.IsBarrack() || map.IsTreasure())
            {
                // Doanh trại / kho báu: chỉ đi tiếp khi đã hạ hết quái và boss (khuôn mẫu Player.requestChangeMap)
                if (zone.HasAliveMob() || zone.HasBoss())
                {
                    var back2 = nextMap.GetWaypointByNextId(map.MapId);
                    if (back2 is not null)
                    {
                        X = back2.X;
                        Y = back2.Y;
                    }
                    else
                    {
                        X = PreX;
                        Y = PreY;
                    }
                    Service.ResetPoint();
                    Service.SendThongBao("Chưa hạ hết đối thủ");
                    return;
                }
                X = way.X;
                Y = way.Y;
                if (nextMap.IsBarrack())
                {
                    if (BarrackService.TryGetChangeMapZone(zone, nextMap.MapId, out Zone? barrackZone)
                        && barrackZone is not null)
                    {
                        TeleportToMap(nextMap.MapId, way.X, way.Y, barrackZone.ZoneId);
                        return;
                    }
                    GoHome();
                    return;
                }
                if (nextMap.IsTreasure())
                {
                    if (TreasureService.TryGetChangeMapZone(zone, nextMap.MapId, out Zone? treasureZone)
                        && treasureZone is not null)
                    {
                        TeleportToMap(nextMap.MapId, way.X, way.Y, treasureZone.ZoneId);
                        return;
                    }
                    GoHome();
                    return;
                }
                ChangeMapTo(nextMap, way.X, way.Y);
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            if ((ItemLoot is not null && IsDragonBallNamecId(ItemLoot.Id)) || NamekDragonBallId != -1)
            {
                if (mapId is 21 or 22 or 23 or 24 or 25 or 26)
                {
                    Service.SendThongBao("Không thực hiện được");
                    return;
                }
                int timeWaitWithDragonBallNamec = (int)((now - LastTimePickUpDragonBallNamec) / 1000);
                if (timeWaitWithDragonBallNamec < 60)
                {
                    X = PreX;
                    Y = PreY;
                    Service.ResetPoint();
                    Service.SendThongBao($"Chưa thể chuyển khu vực lúc này vui lòng chờ {60 - timeWaitWithDragonBallNamec} giây nữa");
                    return;
                }
            }
            LastTimePickUpDragonBallNamec = now;
            if (!CheckCanEnter(mapId))
            {
                var back = nextMap.GetWaypointByNextId(map.MapId);
                if (back is not null)
                {
                    X = back.X;
                    Y = back.Y;
                }
                else
                {
                    X = PreX;
                    Y = PreY;
                }
                Service.ResetPoint();
                Service.SendThongBao("Bạn chưa thể đến khu vực này");
                return;
            }
            ChangeMapTo(nextMap, way.X, way.Y);
        }
        catch (Exception ex)
        {
            Log.Error("Player.RequestChangeMap", ex);
        }
    }

    /// <summary>Người chơi đi bộ giữa hai bản đồ liên kết (khuôn mẫu Player.mapOffline).</summary>
    public void MapOffline()
    {
        try
        {
            if (IsDeadFlag)
            {
                return;
            }
            var zone = Zone;
            var map = zone?.Map;
            if (zone is null || map is null)
            {
                return;
            }
            int mapId = 0;
            short x = 0;
            short y = 0;
            if ((Gender == 0 && map.MapId == MapNames.LANG_ARU)
                || (Gender == 1 && map.MapId == MapNames.LANG_MORI)
                || (Gender == 2 && map.MapId == MapNames.LANG_KAKAROT))
            {
                switch (Gender)
                {
                    case 0:
                        mapId = MapNames.NHA_GOHAN;
                        x = 456;
                        y = 336;
                        break;
                    case 1:
                        mapId = MapNames.NHA_MOORI;
                        x = 168;
                        y = 336;
                        break;
                    case 2:
                        mapId = MapNames.NHA_BROLY;
                        x = 432;
                        y = 336;
                        break;
                }
            }
            if (map.MapId == MapNames.NHA_GOHAN)
            {
                mapId = MapNames.LANG_ARU;
                x = 288;
                y = 432;
            }
            if (map.MapId == MapNames.NHA_MOORI)
            {
                mapId = MapNames.LANG_MORI;
                x = 384;
                y = 432;
            }
            if (map.MapId == MapNames.NHA_BROLY)
            {
                mapId = MapNames.LANG_KAKAROT;
                x = 540;
                y = 408;
            }
            if (map.MapId == 39)
            {
                mapId = MapNames.NHA_GOHAN;
                x = 100;
                y = 336;
            }
            if (map.MapId == 40)
            {
                mapId = MapNames.NHA_MOORI;
                x = 100;
                y = 336;
            }
            if (map.MapId == 41)
            {
                mapId = MapNames.NHA_BROLY;
                x = 100;
                y = 336;
            }
            var nextMap = ServerData.Current?.GetMap(mapId);
            if (nextMap is null)
            {
                return;
            }
            if ((ItemLoot is not null && IsDragonBallNamecId(ItemLoot.Id)) || NamekDragonBallId != -1)
            {
                if (mapId is 21 or 22 or 23 or 24 or 25 or 26)
                {
                    Service.SendThongBao("Không thực hiện được");
                    return;
                }
            }
            ChangeMapTo(nextMap, x, y);
        }
        catch (Exception ex)
        {
            Log.Error("Player.MapOffline", ex);
        }
    }

    /// <summary>Người chơi đổi khu vực trên cùng bản đồ (khuôn mẫu Player.requestChangeZone).</summary>
    public void RequestChangeZone(Message message)
    {
        try
        {
            if (IsDeadFlag)
            {
                return;
            }
            var zone = Zone;
            var map = zone?.Map;
            if (zone is null || map is null)
            {
                return;
            }
            var reader = message.Reader;
            if (reader.Available < 1)
            {
                return;
            }
            int index = unchecked((sbyte)reader.ReadByte());
            long now = JavaTime.CurrentTimeMillis();
            if (map.IsCantChangeZone())
            {
                Service.DialogMessage("Không thể chuyển khu vực.");
                return;
            }
            if (map.IsBlackDragonBall() && !BlackDragonBallExpansion.IsActive)
            {
                Service.ServerMessage2("Đã kết thúc");
                return;
            }
            if (ItemLoot is not null && IsDragonBallNamecId(ItemLoot.Id))
            {
                int timeWaitWithDragonBallNamec = (int)((now - LastTimePickUpDragonBallNamec) / 1000);
                if (timeWaitWithDragonBallNamec < 60)
                {
                    Service.AddBigMessage(PetAvatar, $"Chưa thể chuyển khu vực lúc này vui lòng chờ {60 - timeWaitWithDragonBallNamec} giây nữa", 0, null, null);
                    return;
                }
            }
            int zoneCount = map.IsBlackDragonBall()
                ? BlackDragonBallExpansion.GetZoneCount(map.MapId)
                : Math.Max(1, map.ZoneNumber);
            if (zoneCount <= 0)
            {
                return;
            }
            int zoneId;
            if (index == -1)
            {
                if (!IsAutoPlay)
                {
                    return;
                }
                zoneId = Utils.Utils.NextInt(zoneCount);
            }
            else
            {
                if (index < 0 || index >= zoneCount)
                {
                    return;
                }
                zoneId = index;
            }
            var targetZone = map.IsBlackDragonBall()
                ? BlackDragonBallExpansion.ResolveZone(map, zoneId, zone.ZoneId)
                : ZoneManager.GetZone(map, zoneId);
            if (targetZone is null)
            {
                if (map.IsBlackDragonBall())
                {
                    Service.ServerMessage2("Đã kết thúc");
                }
                return;
            }
            int delaySeconds = (IsSachDacBiet(7) || HasItemTime(ItemTimeNames.KEO_MUT_XOAN)) ? 7 : 15;
            int seconds = (int)((now - LastTimeRequestChangeZone) / 1000);
            var user = Session?.User;
            if (seconds < delaySeconds && (user is null || user.Role != 1))
            {
                Service.AddBigMessage(PetAvatar, $"Chưa thể chuyển khu vực lúc này vui lòng chờ {delaySeconds - seconds} giây nữa", 0, null, null);
                return;
            }
            if (targetZone.IsFull && (user is null || user.Role != 1))
            {
                Service.ServerMessage2("Khu vực đã đầy.");
                return;
            }
            LastTimeRequestChangeZone = now;
            LastTimePickUpDragonBallNamec = now;
            LeaveZoneRuntime(zone);
            JoinZoneRuntime(targetZone, X, Y);
        }
        catch (Exception ex)
        {
            Log.Error("Player.RequestChangeZone", ex);
        }
    }

    /// <summary>Xử lý gói PLAYER_MOVE (khuôn mẫu Player.move).</summary>
    public void Move(Message message)
    {
        try
        {
            var zone = Zone;
            var map = zone?.Map;
            TickMove++;
            if (TickMove > 105)
            {
                NumCheck++;
            }
            if (TickMove == 1)
            {
                LastTick = JavaTime.CurrentTimeMillis();
            }
            if (IsRecoveryEnergy)
            {
                StopRecoveryEnergy();
            }
            if (!MeCanMove())
            {
                return;
            }
            if (zone is null || map is null)
            {
                return;
            }
            // Nhiệm vụ mở đầu chỉ hoàn thành khi đi tới mũi tên ở cuối Vách núi,
            // không được nhảy bước ngay khi phát sinh gói di chuyển đầu tiên.
            if (TaskMain is not null
                && TaskMain.Id == 0
                && TaskMain.Index == 0
                && map.MapId is 39 or 40 or 41
                && X >= 635)
            {
                var template = ServerData.Current?.TaskTemplates.FirstOrDefault(t => t.Id == 0);
                string say = string.Empty;
                if (template is not null && template.Contents.Length > 0)
                {
                    var texts = template.Contents[0];
                    if (texts.Length > 0)
                    {
                        int g = Math.Clamp((int)Gender, 0, texts.Length - 1);
                        say = texts[g];
                    }
                }
                if (!string.IsNullOrEmpty(say))
                {
                    Service.SendOpenUISay((short)NpcNames.CON_MEO, say, PetAvatar);
                }
                TaskNext();
            }
            if (Hold is not null)
            {
                if (ReferenceEquals(Hold.Holder, this))
                {
                    Hold.Close();
                }
                else
                {
                    return;
                }
            }
            var reader = message.Reader;
            if (reader.Available < 5)
            {
                return;
            }
            byte type = reader.ReadByte(); // 0: đi dưới đất, 1: bay
            PreX = X;
            PreY = Y;
            short newY = reader.ReadShort();
            short newX = reader.ReadShort();
            if (MobMe is not null)
            {
                MobMe.X = newX;
                MobMe.Y = (short)(newY - 40);
            }
            if (type == 0)
            {
                X = newX;
                Y = zone.Map?.CollisionLand(newX, newY) ?? newY;
            }
            else
            {
                X = newX;
                Y = newY;
                if (zone.Map is not null && zone.Map.TileTypeAtPixel(X, Y) == 0)
                {
                    bool hasMount = ItemBody.Length > 6 && ItemBody[6] is not null;
                    if (!hasMount)
                    {
                        long mpUse = Info.OriginalMp / 100 * (IsMonkey ? 2 : 1);
                        Info.Mp = Math.Max(0, Info.Mp - mpUse);
                    }
                }
            }
            LastTimeMove = JavaTime.CurrentTimeMillis();
            MiniDiscipleService.MoveOnOwnerMove(this);
            DiscipleBotService.OnOwnerMove(this);
            Service.PlayerMove(this);
            int width = map.Width;
            int height = map.Height;
            bool outOfBounds = width > 0 && height > 0
                ? (X <= 24 || X >= width - 24 || Y < 0 || Y >= height - 24)
                : (X < 0 || Y < 0);
            if (outOfBounds && map.FindWaypoint(X, Y) is null)
            {
                X = PreX;
                Y = PreY;
                Service.SetPosition(this, 0);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.Move", ex);
        }
    }

    /// <summary>Xử lý gói CHECK_MOVE chống di chuyển bất thường (khuôn mẫu Player.checkMove).</summary>
    public void CheckMove(Message message)
    {
        try
        {
            var reader = message.Reader;
            if (reader.Available < 4)
            {
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            int s = (int)(now - LastTick) / 1000;
            int seconds = reader.ReadInt();
            int m = 100 / Math.Max(1, Info.Speed / 2);
            if (TickMove != 100 || Math.Abs(seconds - s) > 2 || s < m)
            {
                NumCheck++;
            }
            TickMove = 0;
        }
        catch (Exception ex)
        {
            Log.Error("Player.CheckMove", ex);
        }
    }

    /// <summary>Dịch chuyển tới chỗ người chơi khác khi có trang bị dịch chuyển (khuôn mẫu Player.gotoPlayer).</summary>
    public void GotoPlayer(Message message)
    {
        try
        {
            var reader = message.Reader;
            if (reader.Available < 4)
            {
                return;
            }
            int playerId = reader.ReadInt();
            if (!IsHaveEquipTeleport())
            {
                Service.SendThongBao("Cần trang bị có khả năng dịch chuyển");
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            if (now - LastTimeGoto <= 10000)
            {
                Service.SendThongBao("Hãy đợi 1 lát nữa...");
                return;
            }
            var target = SessionManager.FindChar(playerId);
            if (target is null)
            {
                Service.SendThongBao("Người này không online");
                return;
            }
            var targetZone = target.Zone;
            var map = targetZone?.Map;
            if (targetZone is null || map is null)
            {
                Service.SendThongBao("Người này không online");
                return;
            }
            if (targetZone.IsFull)
            {
                Service.SendThongBao("Khu vực đã đầy");
                return;
            }
            if (!CheckCanEnter(map.MapId))
            {
                Service.SendThongBao("Bạn chưa thể đến nơi này");
                return;
            }
            if (map.IsUnableToTeleport())
            {
                Service.SendThongBao("Bạn không thể tới đây");
                return;
            }
            LastTimeGoto = now;
            var oldZone = Zone;
            if (oldZone is not null)
            {
                LeaveZoneRuntime(oldZone);
            }
            MapId = map.MapId;
            X = target.X;
            Y = target.Y;
            JoinZoneRuntime(targetZone, target.X, target.Y);
            Service.SetPosition(this, 0, target.X, target.Y);
        }
        catch (Exception ex)
        {
            Log.Error("Player.GotoPlayer", ex);
        }
    }

    /// <summary>Hoàn tất tải bản đồ phía máy khách (khuôn mẫu Player.finishLoadMap).</summary>
    public void FinishLoadMap()
    {
        try
        {
            var zone = Zone;
            if (zone is null)
            {
                return;
            }
            int mapID = zone.MapId;
            int gender = Math.Clamp((int)Gender, 0, 2);
            if (mapID is 39 or 40 or 41)
            {
                string[] petNames = { "Puaru", "Piano", "Icarus" };
                Service.SendOpenUISay((short)NpcNames.CON_MEO,
                    $"Chào mừng bạn đến với thế giới Ngọc Rồng!\nMình là {petNames[gender]} sẽ đồng hành cùng bạn ở thế giới này\nĐể di chuyển, hãy chạm 1 lần vào nơi muốn đến",
                    PetAvatar);
            }
            if (TaskMain is not null)
            {
                if (TaskMain.Id == 0 && TaskMain.Index == 1)
                {
                    int[] taskMaps = TaskService.GetMaps(TaskService.GetTemplate(0), gender);
                    if (taskMaps.Length > 1 && taskMaps[1] == mapID)
                    {
                        Service.SendOpenUISay((short)NpcNames.CON_MEO, TaskText.TASK_0_1[gender], PetAvatar);
                        TaskNext();
                    }
                }
                if (mapID == 47 && TaskMain.Id == 8 && TaskMain.Index == 3)
                {
                    TaskService.UpdateTask(this, 9);
                }
                if (mapID == 46 && TaskMain.Id == 9 && TaskMain.Index == 2)
                {
                    TaskNext();
                }
                if (TaskMain.Id == 11 && TaskMain.Index == 0)
                {
                    int[] task11Maps = { 5, 13, 20 };
                    if (mapID == task11Maps[gender])
                    {
                        TaskNext();
                    }
                }
                if (mapID == 93 && TaskMain.Id == 22 && TaskMain.Index == 1)
                {
                    TaskNext();
                }
                if (mapID == 97 && TaskMain.Id == 24 && TaskMain.Index == 0)
                {
                    TaskNext();
                }
                if (mapID == 104 && TaskMain.Id == 23 && TaskMain.Index == 0)
                {
                    TaskNext();
                }
                if (mapID == 100 && TaskMain.Id == 25 && TaskMain.Index == 0)
                {
                    TaskNext();
                }
                if (mapID == 103 && TaskMain.Id == 26 && TaskMain.Index == 1)
                {
                    TaskNext();
                }
                if (mapID == MapNames.CUA_AI_1 && TaskMain.Id == 27 && TaskMain.Index == 0)
                {
                    TaskNext();
                }
            }
            if (TaskMain is not null && TaskMain.Id == 4 && TaskMain.Index == 0)
            {
                TaskNext();
            }
            var players = zone.GetPlayersSnapshot();
            var mobs = zone.GetMobsSnapshot();
            var freezePlayers = new List<Player>();
            foreach (var other in players)
            {
                if (!ReferenceEquals(other, this) && other.IsFreeze)
                {
                    freezePlayers.Add(other);
                }
            }
            var freezeMobs = new List<MobRuntime>();
            foreach (var mob in mobs)
            {
                if (mob.IsFreeze)
                {
                    freezeMobs.Add(mob);
                }
            }
            using (var freezeMs = Service.BuildSkillNotFocusMessage(0, Id, 42, freezeMobs, freezePlayers, 0))
            {
                Service.SendMessage(freezeMs);
            }
            foreach (var mob in mobs)
            {
                if (mob.Status == 0)
                {
                    continue;
                }
                if (mob.IsBlind)
                {
                    using var effectMs = Service.BuildSetEffectMessage(mob.MobId, SkillHold.AddEffect, SkillHold.Monster, 40);
                    Service.SendMessage(effectMs);
                }
                if (mob.IsSleep)
                {
                    using var effectMs = Service.BuildSetEffectMessage(mob.MobId, SkillHold.AddEffect, SkillHold.Monster, 41);
                    Service.SendMessage(effectMs);
                }
                if (mob.IsChangeBody)
                {
                    using var bodyMs = Service.BuildChangeBodyMobMessage(mob, 1);
                    Service.SendMessage(bodyMs);
                }
            }
            if (MobMe is not null)
            {
                using var ownMobMeMs = Service.BuildMobMeUpdateMessage(this, null, -1, 255, 0);
                Service.SendMessage(ownMobMeMs);
            }
            Service.SendUpdateBagOf(this);
            foreach (var other in players)
            {
                if (ReferenceEquals(other, this))
                {
                    continue;
                }
                Service.PlayerAdd(other);
                if (other.IsSleep)
                {
                    SendEffectToSelf(other.Id, 41);
                }
                if (other.IsProtected)
                {
                    SendEffectToSelf(other.Id, 33);
                }
                if (other.IsBlind)
                {
                    SendEffectToSelf(other.Id, 40);
                }
                if (other.IsRecoveryEnergy && other.Select is not null)
                {
                    using var recoveryMs = Service.BuildSkillNotFocusMessage(1, other.Id, other.Select.Id, null, null, 0);
                    Service.SendMessage(recoveryMs);
                }
                if (other.IsHeld && other.Hold is not null && ReferenceEquals(other.Hold.Holder, other))
                {
                    int detaineeId = -1;
                    byte detaineeType = SkillHold.Character;
                    if (other.Hold.Detainee is MobRuntime holdMob)
                    {
                        detaineeId = holdMob.MobId;
                        detaineeType = SkillHold.Monster;
                    }
                    else if (other.Hold.Detainee is Player holdPlayer)
                    {
                        detaineeId = holdPlayer.Id;
                        detaineeType = SkillHold.Character;
                    }
                    if (detaineeId != -1)
                    {
                        using var holdMs = Service.BuildSetEffectMessage(detaineeId, SkillHold.AddEffect, detaineeType, 32, other.Id);
                        Service.SendMessage(holdMs);
                    }
                }
                if (other.IsCharge && other.Select is not null)
                {
                    byte chargeType = other.Select.Template.Id switch
                    {
                        SkillIds.QuaCauKenhKhi or SkillIds.Makankosappo => (byte)4,
                        SkillIds.BienHinh => (byte)6,
                        SkillIds.TuPhatNo => (byte)7,
                        _ => 0
                    };
                    if (chargeType != 0)
                    {
                        short seconds = (short)(chargeType is 4 or 7 ? Seconds : 0);
                        using var chargeMs = Service.BuildSkillNotFocusMessage(chargeType, other.Id, other.Select.Id, null, null, seconds);
                        Service.SendMessage(chargeMs);
                    }
                }
                if (other.MobMe is not null)
                {
                    using var mobMeMs = Service.BuildMobMeUpdateMessage(other, null, -1, 255, 0);
                    Service.SendMessage(mobMeMs);
                }
            }
            if (IsAutoPlay)
            {
                Service.AutoPlay(true);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.FinishLoadMap", ex);
        }
    }

    /// <summary>Xử lý gói TRANSPORT: kết thúc hành trình tàu vũ trụ (khuôn mẫu Player.transportNow).</summary>
    public void TransportNow()
    {
        try
        {
            if (TransportToMap < 0)
            {
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            int seconds = (int)((now - LastEnterMap) / 1000);
            if (seconds < TransportMaxTime)
            {
                if (GetTotalGem() >= 1)
                {
                    if (Diamond > 0)
                    {
                        Diamond--;
                    }
                    else
                    {
                        DiamondLock--;
                    }
                }
                else
                {
                    return;
                }
            }
            int mapId = TransportToMap;
            TransportToMap = -1;
            TransportMaxTime = 0;
            var map = ServerData.Current?.GetMap(mapId);
            if (map is null)
            {
                Teleport = 0;
                return;
            }
            if (map.IsTreasure())
            {
                var treasure = ClanRef?.Treasure;
                if (treasure is not null && treasure.Running)
                {
                    short landY = map.CollisionLand(100, 0);
                    TeleportToMap(mapId, 100, landY);
                }
                else
                {
                    GoHome();
                }
                Teleport = 0;
                return;
            }
            TeleportToMap(mapId, 100, 0);
            Teleport = 0;
        }
        catch (Exception ex)
        {
            Log.Error("Player.TransportNow", ex);
        }
    }

    /// <summary>Chọn điểm đến trên tàu vũ trụ (khuôn mẫu Player.mapTransport).</summary>
    public void MapTransport(Message message)
    {
        try
        {
            var list = ListMapTransport;
            if (list is null)
            {
                return;
            }
            if (NamekDragonBallId != -1)
            {
                Service.SendThongBao("Không thể thực hiện");
                return;
            }
            long now = JavaTime.CurrentTimeMillis();
            if (now - LastTransport < 500)
            {
                Service.SendThongBao("Thao tác quá nhanh...");
                return;
            }
            if (Zone?.Map?.IsBlackDragonBall() == true && ItemLoot is not null)
            {
                Service.SendThongBao("Không thể thực hiện");
                return;
            }
            var reader = message.Reader;
            if (reader.Available < 1)
            {
                return;
            }
            int index = reader.ReadByte();
            if (index < 0 || index >= list.Count)
            {
                return;
            }
            if (TransportCmd == 0)
            {
                if (IsDeadFlag)
                {
                    return;
                }
                // Cần Capsule trong hành trang; chỉ Capsule thường (193) bị tiêu hao (khuôn mẫu Player.mapTransport)
                int capsuleIndex = -1;
                for (int i = 0; i < ItemBag.Length; i++)
                {
                    var bagItem = ItemBag[i];
                    if (bagItem is null || bagItem.Quantity <= 0)
                    {
                        continue;
                    }
                    if (bagItem.Id == ItemNames.GOI_10_VIEN_CAPSULE
                        || bagItem.Id == ItemNames.VIEN_CAPSULE_DAC_BIET
                        || bagItem.Id == ItemNames.CAPSULE_VIPPRO)
                    {
                        capsuleIndex = i;
                        break;
                    }
                }
                if (capsuleIndex < 0)
                {
                    return;
                }
                if (ItemBag[capsuleIndex] is not null && ItemBag[capsuleIndex]!.Id == ItemNames.GOI_10_VIEN_CAPSULE)
                {
                    ConsumeOneBagItem(capsuleIndex);
                }
                var entry = list[index];
                LastTransport = now;
                ListMapTransport = null;
                TeleportToMap(entry.MapId, 100, 0);
            }
            else if (TransportCmd == 1)
            {
                if (IsDeadFlag)
                {
                    return;
                }
                if (!BlackDragonBallExpansion.IsActive)
                {
                    Service.ServerMessage2("Đã kết thúc");
                    return;
                }
                var entry = list[index];
                var targetMap = ServerData.Current?.GetMap(entry.MapId);
                if (targetMap is null)
                {
                    return;
                }
                short x = 100;
                short y = 336;
                if (targetMap.Mobs.Count > 0)
                {
                    x = targetMap.Mobs[0].X;
                    y = targetMap.Mobs[0].Y;
                }
                else if (targetMap.Waypoints.Count > 0)
                {
                    x = targetMap.Waypoints[0].X;
                    y = targetMap.Waypoints[0].Y;
                }
                LastTransport = now;
                TeleportToMap(entry.MapId, x, y);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Player.MapTransport", ex);
        }
    }

    /// <summary>Bắt đầu hành trình vận chuyển tới bản đồ đích (khuôn mẫu Player.transport).</summary>
    public void Transport(int mapId, byte type, int time)
    {
        if (type == 0)
        {
            if (ShipData == 1)
            {
                Teleport = 3;
                Info.Recovery(PlayerInfo.All, 100);
            }
            else
            {
                Teleport = 1;
            }
            if (Zone is not null)
            {
                Zone.BroadcastToZone(() => Service.BuildTeleportMessage(Id, Teleport));
            }
        }
        TransportMaxTime = time;
        TransportToMap = mapId;
        LastEnterMap = JavaTime.CurrentTimeMillis();
        var zone = Zone;
        if (zone is not null)
        {
            LeaveZoneRuntime(zone, clearMap: false);
        }
        Service.Transport((short)time, type);
    }

    /// <summary>Dịch chuyển tới bản đồ chỉ định, giữ hiệu ứng dịch chuyển (khuôn mẫu Player.teleport).</summary>
    public void TeleportToMap(int mapId, short x, short y = 0, int zoneId = -1)
    {
        var map = ServerData.Current?.GetMap(mapId);
        if (map is null)
        {
            return;
        }
        Service.AddTeleport(Id, Teleport);
        ChangeMapTo(map, x, y, zoneId);
    }

    /// <summary>Đưa người chơi về nhà theo hệ (khuôn mẫu Player.goHome).</summary>
    public void GoHome()
    {
        int mapId = Gender switch
        {
            0 => MapNames.NHA_GOHAN,
            1 => MapNames.NHA_MOORI,
            _ => MapNames.NHA_BROLY
        };
        TeleportToMap(mapId, 100, 336);
    }

    /// <summary>Đổi bản đồ: rời khu cũ, cập nhật vị trí, vào khu mới và gửi thông tin bản đồ.</summary>
    private void ChangeMapTo(TMap map, short x, short y, int zoneId = -1)
    {
        var newZone = ResolveZone(map, zoneId);
        if (newZone is null)
        {
            if (map.IsBlackDragonBall())
            {
                Service.ServerMessage2("Đã kết thúc");
            }
            return;
        }
        var oldZone = Zone;
        if (oldZone is not null)
        {
            LeaveZoneRuntime(oldZone);
        }
        MapId = map.MapId;
        X = x;
        Y = y;
        JoinZoneRuntime(newZone, x, y);
    }

    /// <summary>Chọn khu vực đích: khu chỉ định hoặc khu ít người nhất (khuôn mẫu TMap.getZoneID).</summary>
    private Zone? ResolveZone(TMap map, int zoneId)
    {
        if (map.IsTreasure())
        {
            return TreasureService.ResolveZone(map, this);
        }
        if (map.IsBlackDragonBall())
        {
            return BlackDragonBallExpansion.ResolveZone(map, zoneId, LastZoneId);
        }
        int zoneCount = Math.Max(1, map.ZoneNumber);
        if (zoneId >= 0)
        {
            Zone? assigned = ZoneManager.FindZone(map.MapId, zoneId);
            if (assigned?.IsBarrackZone == true)
            {
                return assigned;
            }
        }
        if (zoneId >= 0 && zoneId < zoneCount)
        {
            return ZoneManager.GetZone(map, zoneId);
        }
        // Bản đồ đơn (typeMap == 2): máy chủ gốc tạo khu riêng cho từng người; bản C# dùng chung khu 0
        if (map.IsMapSingle())
        {
            return ZoneManager.GetZone(map, 0);
        }
        Zone? best = null;
        for (int i = 0; i < zoneCount; i++)
        {
            var candidate = ZoneManager.GetZone(map, i);
            if (candidate.IsFull)
            {
                continue;
            }
            if (best is null || candidate.Players.Count < best.Players.Count)
            {
                best = candidate;
            }
        }
        return best ?? ZoneManager.GetZone(map, Math.Clamp(LastZoneId, 0, zoneCount - 1));
    }

    /// <summary>Rời khu vực hiện tại: gỡ nhân vật, dọn cảnh và thông báo cho người còn lại.</summary>
    private void LeaveZoneRuntime(Zone zone, bool clearMap = true)
    {
        MiniDiscipleService.Detach(this);
        DiscipleBotService.LeaveWithOwner(this);
        BossManager.OnPlayerLeaveMap(this);
        DuelService.ResolveOnLeave(this);
        if (MobMe is not null)
        {
            zone.BroadcastToZone(() => Service.BuildMobMeUpdateMessage(this, null, -1, 255, 7));
        }
        IsHeld = false;
        Hold?.Close();
        ReleaseAllEffects();
        ClearAmbientEffect();
        zone.RuntimeRemovePlayer(this);
        if (zone.IsTreasureZone)
        {
            TreasureService.OnLeaveZone(this, zone);
        }
        ResetCombineState();
        if (clearMap)
        {
            Service.ClearMap();
        }
    }

    /// <summary>Vào khu vực: cập nhật vị trí, thêm nhân vật và gửi thông tin bản đồ (khuôn mẫu Zone.enter).</summary>
    private void JoinZoneRuntime(Zone zone, short x, short y)
    {
        var map = zone.Map ?? ServerData.Current?.GetMap(zone.MapId);
        if (map is null)
        {
            return;
        }
        X = x;
        Y = y;
        MapId = map.MapId;
        LastEnterMap = JavaTime.CurrentTimeMillis();
        IsFreeze = false;
        FreezSeconds = 0;
        if (IsDeadFlag)
        {
            // Khuôn mẫu Zone.enter: hồi sinh nhẹ khi vào khu mới
            StatusMe = 1;
            IsDeadFlag = false;
            Info.Hp = Math.Min(Info.HpFull, 100);
        }
        zone.RuntimeAddPlayer(this);
        if (IsHuman)
        {
            DiscipleBotService.EnterWithOwner(this, zone);
        }
        Service.MapChange();
        if (zone.IsTreasureZone)
        {
            TreasureService.OnEnterZone(this, zone);
        }
        bool wasCold = IsCold;
        bool nowCold = map.IsCold();
        IsCold = nowCold;
        UpdateSkin();
        Info.SetInfo(ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, this);
        if (Session is not null)
        {
            Service.LoadPoint();
            BroadcastLoadBody();
            Service.UpdateBody(0, this);
        }
        if (IsHuman && wasCold != nowCold)
        {
            if (nowCold)
            {
                Service.ServerMessage2("Bạn đã đến hành tinh Cold");
                Service.ServerMessage2("Sức tấn công và HP của bạn bị giảm 50% vì lạnh");
            }
            else
            {
                Service.ServerMessage2("Sức tấn công và HP của bạn đã trở lại bình thường");
            }
        }
        if (zone.IsBlackDragonBallZone)
        {
            zone.HandleBlackDragonBallEnter(this);
        }
        BossManager.OnPlayerEnterMap(this);
        if (map.IsBaseBabidi())
        {
            BabidiService.ShowNextFloorMenuIfReady(this);
        }
    }

    /// <summary>Xóa các trạng thái khống chế khi rời khu vực.</summary>
    private void ReleaseAllEffects()
    {
        IsFreeze = false;
        IsSleep = false;
        IsBlind = false;
        IsStone = false;
        IsCharge = false;
        IsRecoveryEnergy = false;
        IsSkillSpecial = false;
        IsCritFirstHit = false;
        Seconds = 0;
        FreezSeconds = 0;
    }

    /// <summary>Kiểm tra trang bị đang mang có tùy chọn dịch chuyển (mã 33, khuôn mẫu Info.isHaveEquipTeleport).</summary>
    private bool IsHaveEquipTeleport()
    {
        foreach (var item in ItemBody)
        {
            if (item is not null && item.GetOptionParam(33) > 0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Tiêu hao một vật phẩm tại ô hành trang.</summary>
    private void ConsumeOneBagItem(int index)
    {
        if (index < 0 || index >= ItemBag.Length)
        {
            return;
        }
        var bagItem = ItemBag[index];
        if (bagItem is null)
        {
            return;
        }
        if (bagItem.Quantity > 1)
        {
            bagItem.Quantity--;
            Service.UpdateBag(index, bagItem.Quantity);
        }
        else
        {
            ItemBag[index] = null;
            Service.SetItemBag();
        }
    }

    /// <summary>Gửi hiệu ứng HOLD (SET_EFFECT) tới riêng máy khách của mình.</summary>
    private void SendEffectToSelf(int targetId, short effId)
    {
        using var ms = Service.BuildSetEffectMessage(targetId, 1, 0, effId);
        Service.SendMessage(ms);
    }
}

/// <summary>Một điểm đến trên tàu vũ trụ (khuôn mẫu KeyValue trong listMapTransport).</summary>
public sealed class MapTransportInfo
{
    public int MapId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Planet { get; set; } = string.Empty;
}
