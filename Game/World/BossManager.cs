// ============================================================================
// Tệp: BossManager.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Quản lý các boss dạng nhân vật bot (Thần Mèo Karin, Yajirô, Tàu Pảy
//            Pảy): sinh, di chuyển, tấn công, chết, hồi sinh, nhiệm vụ và danh sách boss.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Combat;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.World;

public static class BossManager
{
    private enum BossKind
    {
        Karin,
        Yajiro,
        TaoPaiPai,
        Dhvt,
        Barrack,
        Treasure
    }

    private sealed class BossState
    {
        public Player Bot { get; init; } = null!;
        public BossKind Kind { get; init; }
        public bool TrainingMode { get; set; }
        public bool ShowInEnemyList { get; init; }
        public long ActivateTypePkAt { get; set; }
        public long NextActionAt { get; set; }
        public long LastAttackAt { get; set; }
        public long PendingRemoveAt { get; set; }
        public bool UnhideKarinNpc { get; set; }
        public long RespawnAt { get; set; }
        public short RespawnX { get; set; }
        public short RespawnY { get; set; }
    }

    private static readonly object Sync = new();
    private static readonly Dictionary<int, BossState> BossStates = new();
    private static int _nextBossId = -100000;

    public static void OnPlayerEnterMap(Player player)
    {
        try
        {
            if (player is null || player.IsBot || player.Zone is null)
            {
                return;
            }
            var zone = player.Zone;
            if (zone.MapId == MapNames.THAP_KARIN)
            {
                EnsureKarinTower(zone, player);
            }
            if (zone.MapId == MapNames.RUNG_KARIN)
            {
                EnsureKarinForest(zone, player);
            }
            if (HasActiveKind(zone, BossKind.Karin))
            {
                player.Service.NpcHide((byte)NpcNames.THAN_MEO_KARIN, true);
            }
        }
        catch (Exception ex)
        {
            Log.Error("BossManager.OnPlayerEnterMap", ex);
        }
    }

    public static bool SpawnKarinFromMenu(Player player, bool trainingMode)
    {
        if (player is null)
        {
            return false;
        }
        var zone = player.Zone;
        if (zone is null)
        {
            return false;
        }
        if (HasActiveKind(zone, BossKind.Karin))
        {
            return false;
        }
        var karin = SpawnKarin(zone, trainingMode);
        return karin is not null;
    }

    public static bool ChallengeYajiro(Player player, bool trainingMode)
    {
        if (player is null)
        {
            return false;
        }
        var zone = player.Zone;
        if (zone is null)
        {
            return false;
        }
        var state = FindState(zone, BossKind.Yajiro);
        if (state is null)
        {
            var yajiro = CreateYajiro();
            state = Register(new BossState { Bot = yajiro, Kind = BossKind.Yajiro });
            AttachBot(yajiro, zone, 298, 408);
            yajiro.ChatMap("Ta sẽ đánh hết sức, ngươi cẩn thận nhé");
        }
        else
        {
            if (state.PendingRemoveAt > 0)
            {
                state.PendingRemoveAt = 0;
                state.UnhideKarinNpc = false;
            }
            state.RespawnAt = 0;
            if (state.Bot.Zone is null)
            {
                AttachBot(state.Bot, zone, 298, 408);
            }
            ReviveBot(state.Bot);
        }
        var boss = state.Bot;
        if (boss.TestCharId >= 0 && boss.TestCharId != player.Id)
        {
            var previous = zone.FindCharById(boss.TestCharId);
            previous?.ClearPk();
        }
        state.TrainingMode = trainingMode;
        boss.TestCharId = player.Id;
        player.TestCharId = boss.Id;
        boss.SetTypePk(3);
        player.SetTypePk(3);
        if (boss.Zone is null)
        {
            AttachBot(boss, zone, 298, 408);
        }
        return true;
    }

    public static bool SpawnDhvtBoss(Player owner, string name, short head, short body, short leg,
        long hp, long mp, long damage, int critical, out Player? bot)
    {
        bot = null;
        if (owner is null || owner.Zone is null)
        {
            return false;
        }
        var zone = owner.Zone;
        bot = CreateBot(name, head, body, leg, hp, mp, damage, 3, critical, (0, 1));
        bot.Info.PercentMiss = 20;
        var state = Register(new BossState
        {
            Bot = bot,
            Kind = BossKind.Dhvt,
            TrainingMode = true
        });
        AttachBot(bot, zone, 475, 264);
        state.NextActionAt = JavaTime.CurrentTimeMillis() + 1000;
        return true;
    }

    public static bool SpawnBarrackBoss(Zone zone, string name, short head, short body, short leg,
        long hp, long mp, long damage, int defense, int critical, int percentMiss, short x, short y,
        (int TemplateId, int Point)[] skillSpecs)
    {
        if (zone is null)
        {
            return false;
        }
        var bot = CreateBot(name, head, body, leg, hp, mp, damage, defense, critical,
            skillSpecs.Length > 0 ? skillSpecs : new[] { (0, 7), (1, 7) });
        bot.Info.PercentMiss = percentMiss;
        bot.TypePk = 5;
        var state = Register(new BossState { Bot = bot, Kind = BossKind.Barrack, TrainingMode = true });
        AttachBot(bot, zone, x, y);
        state.NextActionAt = JavaTime.CurrentTimeMillis() + 1000;
        return true;
    }

    public static bool SpawnTreasureBoss(Zone zone, string name, short head, short body, short leg,
        long hp, long mp, long damage, int defense, int critical, int percentMiss, short x, short y,
        (int TemplateId, int Point)[] skillSpecs)
    {
        if (zone is null)
        {
            return false;
        }
        var bot = CreateBot(name, head, body, leg, hp, mp, damage, defense, critical,
            skillSpecs.Length > 0 ? skillSpecs : new[] { (0, 7), (1, 7), (6, 3) });
        bot.Info.PercentMiss = percentMiss;
        bot.TypePk = 5;
        var state = Register(new BossState { Bot = bot, Kind = BossKind.Treasure, TrainingMode = true });
        AttachBot(bot, zone, x, y);
        state.NextActionAt = JavaTime.CurrentTimeMillis() + 1000;
        return true;
    }

    public static void DespawnBosses(Zone? zone)
    {
        if (zone is null)
        {
            return;
        }
        List<BossState> states;
        lock (Sync)
        {
            states = BossStates.Values.Where(s => ReferenceEquals(s.Bot.Zone, zone)).ToList();
        }
        foreach (var state in states)
        {
            RemoveState(state, zone);
        }
    }

    public static void DespawnDhvtBoss(Player? bot)
    {
        if (bot is null)
        {
            return;
        }
        var state = FindStateByBot(bot);
        if (state is null)
        {
            return;
        }
        var zone = bot.Zone;
        if (zone is not null)
        {
            RemoveState(state, zone);
            return;
        }
        lock (Sync)
        {
            BossStates.Remove(bot.Id);
        }
    }

    public static void TickZone(Zone zone, long now)
    {
        List<BossState> states;
        lock (Sync)
        {
            states = BossStates.Values.Where(s => s.Bot.Zone == zone).ToList();
        }
        foreach (var state in states)
        {
            try
            {
                TickState(state, zone, now);
            }
            catch (Exception ex)
            {
                Log.Error("BossManager.TickZone", ex);
            }
        }
    }

    public static void HandlePlayerDeath(Player attacker, Player victim)
    {
        try
        {
            if (attacker is not null && attacker.IsBot)
            {
                OnBotKilledPlayer(attacker, victim);
            }
            if (victim is not null && victim.IsBot)
            {
                HandleBotKilled(victim, attacker);
            }
        }
        catch (Exception ex)
        {
            Log.Error("BossManager.HandlePlayerDeath", ex);
        }
    }

    public static List<(short Head, string Name, string MapName)> GetBossInfo(Player viewer)
    {
        var result = new List<(short, string, string)>();
        bool showZone = viewer?.Session?.User?.Role == 1;
        List<BossState> states;
        lock (Sync)
        {
            states = BossStates.Values.ToList();
        }
        foreach (var state in states)
        {
            var bot = state.Bot;
            if (!state.ShowInEnemyList || bot.Zone?.Map is null || bot.IsDeadFlag)
            {
                continue;
            }
            string mapName = bot.Zone.Map.Name;
            if (showZone)
            {
                mapName += " - " + bot.Zone.ZoneId;
            }
            result.Add((bot.Head, bot.Name, mapName));
        }
        return result;
    }

    public static bool IsBotInZone(Zone zone, Player player) =>
        player is not null && zone is not null && player.Zone == zone && player.IsBot;

    private static Player? SpawnKarin(Zone zone, bool trainingMode)
    {
        var karin = CreateBot("Karin", 89, 90, 91, 500, 20000, 20, 3, 5, (0, 1), (1, 1));
        var state = Register(new BossState
        {
            Bot = karin,
            Kind = BossKind.Karin,
            TrainingMode = trainingMode,
            ActivateTypePkAt = JavaTime.CurrentTimeMillis() + 3000
        });
        AttachBot(karin, zone, 300, 408);
        zone.BroadcastNpcHide((byte)NpcNames.THAN_MEO_KARIN, true);
        karin.ChatMap("Ta sẽ đánh hết sức, ngươi cẩn thận nhé");
        state.NextActionAt = JavaTime.CurrentTimeMillis() + 1000;
        return karin;
    }

    private static void EnsureKarinTower(Zone zone, Player player)
    {
        if (player.TypeTrainning < 1)
        {
            return;
        }
        if (FindState(zone, BossKind.Yajiro) is not null)
        {
            return;
        }
        var yajiro = CreateYajiro();
        Register(new BossState { Bot = yajiro, Kind = BossKind.Yajiro });
        AttachBot(yajiro, zone, 298, 408);
    }

    public static bool AppearTaoPaiPai(Player player)
    {
        if (player?.Zone is null || player.Zone.MapId != MapNames.RUNG_KARIN)
        {
            return false;
        }
        var zone = player.Zone;
        if (HasActiveKind(zone, BossKind.TaoPaiPai))
        {
            return false;
        }
        var tao = CreateBot("Tàu Pảy Pảy", 92, 93, 94, 50000, 100000, 100, 5, 10, (0, 7));
        var state = Register(new BossState
        {
            Bot = tao,
            Kind = BossKind.TaoPaiPai,
            ActivateTypePkAt = JavaTime.CurrentTimeMillis() + 5000
        });
        AttachBot(tao, zone, 300, 408);
        state.NextActionAt = JavaTime.CurrentTimeMillis() + 1000;
        return true;
    }

    private static void EnsureKarinForest(Zone zone, Player player)
    {
        int taskId = player.TaskMain.Id;
        int taskIndex = player.TaskMain.Index;
        bool forestTask = (taskId == 9 && (taskIndex == 2 || taskIndex == 3))
            || (taskId == 10 && (taskIndex == 0 || taskIndex == 1));
        if (!forestTask || HasActiveKind(zone, BossKind.TaoPaiPai))
        {
            return;
        }
        long hp;
        long damage;
        int defense;
        int crit;
        if (taskId == 10 && taskIndex == 1)
        {
            hp = 1000;
            damage = Math.Max(1, player.Info.HpFull / 50);
            defense = 0;
            crit = 5;
        }
        else
        {
            hp = 50000;
            damage = 100;
            defense = 5;
            crit = 10;
        }
        var tao = CreateBot("Tàu Pảy Pảy", 92, 93, 94, hp, 100000, damage, defense, crit, (0, 7));
        var state = Register(new BossState
        {
            Bot = tao,
            Kind = BossKind.TaoPaiPai,
            ActivateTypePkAt = JavaTime.CurrentTimeMillis() + 5000
        });
        AttachBot(tao, zone, 300, 408);
        state.NextActionAt = JavaTime.CurrentTimeMillis() + 1000;
    }

    private static Player CreateYajiro()
    {
        var yajiro = CreateBot("Yajiro", 77, 78, 79, 1000, 20000, 50, 5, 5, (0, 1), (1, 1));
        yajiro.TypePk = 0;
        return yajiro;
    }

    private static Player CreateBot(
        string name,
        short head,
        short body,
        short leg,
        long hp,
        long mp,
        long damage,
        int defense,
        int critical,
        params (int TemplateId, int Point)[] skillSpecs)
    {
        var bot = new Player
        {
            Id = Interlocked.Decrement(ref _nextBossId),
            Name = name,
            Gender = 0,
            ClassId = 0,
            Head = head,
            Body = body,
            Leg = leg,
            Bag = -1,
            IsBot = true,
            IsBoss = true,
            TypePk = 0,
            TestCharId = -1,
            KillCharId = -1
        };
        bot.ItemBody = new Item?[15];
        bot.ItemBag = new Item?[20];
        bot.ItemBox = new Item?[20];
        var info = new PlayerInfo(0)
        {
            OriginalHp = hp,
            OriginalMp = mp,
            OriginalDamage = damage,
            OriginalDefense = defense,
            OriginalCritical = critical,
            Power = Math.Max(1500000, Math.Min(hp * 100, 50000000000L))
        };
        bot.Info = info;
        info.SetInfo(bot.ItemBody, ServerData.Current?.ItemOptionTemplates.Count ?? 0, bot);
        info.HpFull = hp;
        info.MpFull = mp;
        info.Hp = hp;
        info.Mp = mp;
        info.PercentMiss = 10;
        info.ApplyCharLevelPercent(ServerData.Current?.Powers ?? new List<long>());
        bot.Skills = BuildBotSkills(skillSpecs);
        bot.Select = bot.Skills.FirstOrDefault(s => s.Template.Type == 1) ?? bot.Skills.FirstOrDefault();
        return bot;
    }

    private static List<Skill> BuildBotSkills((int TemplateId, int Point)[] specs)
    {
        var result = new List<Skill>();
        var data = ServerData.Current;
        if (data is not null)
        {
            foreach (var (templateId, point) in specs)
            {
                Skill? chosen = data.FindSkill(0, templateId, point);
                if (chosen is null)
                {
                    foreach (var nClass in data.Classes)
                    {
                        foreach (var template in nClass.SkillTemplates)
                        {
                            if (template.Id != templateId)
                            {
                                continue;
                            }
                            chosen = template.FindSkill(point) ?? template.Skills.LastOrDefault();
                            if (chosen is not null)
                            {
                                break;
                            }
                        }
                        if (chosen is not null)
                        {
                            break;
                        }
                    }
                }
                if (chosen is null)
                {
                    foreach (var nClass in data.Classes)
                    {
                        foreach (var template in nClass.SkillTemplates)
                        {
                            if (template.Type != 1 || template.Skills.Count == 0)
                            {
                                continue;
                            }
                            chosen = template.Skills[0];
                            break;
                        }
                        if (chosen is not null)
                        {
                            break;
                        }
                    }
                }
                if (chosen is not null)
                {
                    result.Add(chosen.Clone());
                }
            }
        }
        if (result.Count == 0)
        {
            var template = new SkillTemplate
            {
                Id = 0,
                ClassId = 0,
                Name = "Đấm",
                Type = 1,
                ManaUseType = 0
            };
            var fallback = new Skill
            {
                Template = template,
                Id = 0,
                Point = 1,
                CoolDown = 0,
                Dx = 80,
                Dy = 0,
                Damage = 100,
                ManaUse = 0
            };
            template.Skills.Add(fallback);
            result.Add(fallback.Clone());
        }
        return result;
    }

    private static BossState Register(BossState state)
    {
        lock (Sync)
        {
            BossStates[state.Bot.Id] = state;
        }
        return state;
    }

    private static void AttachBot(Player bot, Zone zone, short x, short y)
    {
        bot.X = x;
        bot.Y = y;
        bot.MapId = zone.MapId;
        bot.StatusMe = 1;
        bot.IsDeadFlag = false;
        zone.RuntimeAddPlayer(bot);
    }

    private static BossState? FindState(Zone zone, BossKind kind)
    {
        lock (Sync)
        {
            return BossStates.Values.FirstOrDefault(s => s.Kind == kind && s.Bot.Zone == zone);
        }
    }

    private static bool HasActiveKind(Zone zone, BossKind kind)
    {
        lock (Sync)
        {
            return BossStates.Values.Any(s => s.Kind == kind && s.Bot.Zone == zone
                && !s.Bot.IsDeadFlag && s.PendingRemoveAt == 0);
        }
    }

    private static BossState? FindStateByBot(Player bot)
    {
        lock (Sync)
        {
            return BossStates.TryGetValue(bot.Id, out var state) ? state : null;
        }
    }

    private static void TickState(BossState state, Zone zone, long now)
    {
        var bot = state.Bot;
        if (bot.Zone != zone)
        {
            return;
        }
        if (state.ActivateTypePkAt > 0 && now >= state.ActivateTypePkAt)
        {
            state.ActivateTypePkAt = 0;
            if (!bot.IsDeadFlag)
            {
                bot.SetTypePk(5);
            }
        }
        if (state.PendingRemoveAt > 0 && now >= state.PendingRemoveAt)
        {
            RemoveState(state, zone);
            return;
        }
        if (state.RespawnAt > 0 && now >= state.RespawnAt)
        {
            state.RespawnAt = 0;
            bot.X = state.RespawnX;
            bot.Y = state.RespawnY;
            bool wasDead = bot.IsDeadFlag;
            ReviveBot(bot);
            if (wasDead)
            {
                zone.BroadcastReturnPointMap(bot);
            }
            else
            {
                zone.BroadcastSetPosition(bot, 0);
            }
        }
        if (bot.IsDeadFlag)
        {
            return;
        }
        if (now < state.NextActionAt)
        {
            return;
        }
        state.NextActionAt = now + 1000;
        bot.Info.Mp = bot.Info.MpFull;
        UpdateBotCombat(state, zone, now);
    }

    private static void UpdateBotCombat(BossState state, Zone zone, long now)
    {
        var bot = state.Bot;
        if ((state.Kind == BossKind.Yajiro || state.Kind == BossKind.Dhvt) && bot.TypePk == 0)
        {
            return;
        }
        var skill = ChooseAttackSkill(bot, now);
        if (skill is null)
        {
            return;
        }
        bot.Select = skill;
        var target = FindTarget(bot, state, zone);
        if (target is null)
        {
            if (state.Kind == BossKind.Karin || (state.Kind == BossKind.Yajiro && bot.TypePk != 0))
            {
                MoveRandomKarin(bot, zone);
            }
            else if (state.Kind == BossKind.TaoPaiPai)
            {
                MoveRandomWide(bot, zone);
            }
            return;
        }
        int range = Math.Max(40, Utils.Utils.GetDistance(0, 0, skill.Dx, skill.Dy));
        int offset = range > 0 ? Utils.Utils.NextInt(-range, range + 1) : 0;
        short targetX = (short)Math.Clamp(target.X + offset, 50, 660);
        short targetY = target.Y;
        if (bot.X != targetX || bot.Y != targetY)
        {
            bot.Move(targetX, targetY);
        }
        if (now - state.LastAttackAt < 1000)
        {
            return;
        }
        state.LastAttackAt = now;
        bot.Select = skill;
        CombatService.AttackPlayer(zone, bot, target);
    }

    private static Skill? ChooseAttackSkill(Player bot, long now)
    {
        Skill? fallback = null;
        foreach (var skill in bot.Skills)
        {
            if (skill.Template.Type != 1 || skill.IsCooldown(now))
            {
                continue;
            }
            fallback = skill;
            break;
        }
        return fallback;
    }

    private static Player? FindTarget(Player bot, BossState state, Zone zone)
    {
        var candidates = new List<Player>();
        int limit = state.Kind is BossKind.TaoPaiPai or BossKind.Treasure ? -1 : 400;
        foreach (var other in zone.GetPlayersSnapshot())
        {
            if (ReferenceEquals(other, bot) || other.IsBot || other.IsDeadFlag)
            {
                continue;
            }
            if (limit >= 0 && Utils.Utils.GetDistance(bot.X, bot.Y, other.X, other.Y) >= limit)
            {
                continue;
            }
            if (bot.MeCanAttackOtherPlayer(other))
            {
                candidates.Add(other);
            }
        }
        if (candidates.Count == 0)
        {
            return null;
        }
        return candidates[Utils.Utils.NextInt(candidates.Count)];
    }

    private static void MoveRandomKarin(Player bot, Zone zone)
    {
        short x = (short)Utils.Utils.NextInt(225, 490);
        const short y = 408;
        if (bot.X != x || bot.Y != y)
        {
            bot.Move(x, y);
        }
    }

    private static void MoveRandomWide(Player bot, Zone zone)
    {
        int dx = Utils.Utils.NextInt(-100, 100);
        short x = (short)Math.Clamp(bot.X + dx, 50, 660);
        if (bot.X != x)
        {
            bot.Move(x, bot.Y);
        }
    }

    private static void OnBotKilledPlayer(Player bot, Player victim)
    {
        if (bot is null || victim is null)
        {
            return;
        }
        var state = FindStateByBot(bot);
        if (state is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        switch (state.Kind)
        {
            case BossKind.Karin:
                bot.ChatMap("Ngươi hãy tập luyện thêm");
                if (victim.TypePk == 3 || bot.TestCharId == victim.Id)
                {
                    victim.ClearPk();
                    bot.TestCharId = -1;
                }
                ScheduleRemove(state, now + 1000, true);
                break;
            case BossKind.Yajiro:
                bot.ChatMap("Ngươi hãy tập luyện thêm");
                if (bot.TestCharId == victim.Id || victim.TestCharId == bot.Id)
                {
                    victim.ClearPk();
                    bot.ClearPk();
                }
                state.RespawnAt = now + 3000;
                state.RespawnX = 298;
                state.RespawnY = 408;
                break;
            case BossKind.Dhvt:
                if (bot.TestCharId == victim.Id || victim.TestCharId == bot.Id)
                {
                    victim.ClearPk();
                    bot.ClearPk();
                }
                Dhvt23Service.OnPlayerDefeated(bot, victim);
                break;
            case BossKind.Barrack:
                break;
            case BossKind.Treasure:
                break;
        }
    }

    private static void HandleBotKilled(Player bot, Player? killer)
    {
        if (bot is null)
        {
            return;
        }
        var state = FindStateByBot(bot);
        if (state is null)
        {
            return;
        }
        long now = JavaTime.CurrentTimeMillis();
        bot.TypePk = 0;
        switch (state.Kind)
        {
            case BossKind.Karin:
                bot.ChatMap("Ngươi khá lắm");
                if (killer is not null && killer.IsHuman && !state.TrainingMode)
                {
                    if (killer.TaskMain.Id == 10 && killer.TaskMain.Index == 0)
                    {
                        killer.TaskNext();
                    }
                    killer.SetTypeTrainning(1);
                }
                ScheduleRemove(state, now + 1000, true);
                break;
            case BossKind.Yajiro:
                bot.ChatMap("Ngươi khá lắm");
                if (killer is not null)
                {
                    killer.ClearPk();
                    bot.TestCharId = -1;
                    if (!state.TrainingMode)
                    {
                        if (killer.TaskMain.Id == 10 && killer.TaskMain.Index == 0)
                        {
                            killer.TaskNext();
                        }
                        killer.SetTypeTrainning(2);
                    }
                }
                state.RespawnAt = now + 3000;
                state.RespawnX = 298;
                state.RespawnY = 408;
                break;
            case BossKind.TaoPaiPai:
                bot.ChatMap("Ngươi hãy chờ đấy");
                if (killer is not null && killer.TaskMain.Id == 10 && killer.TaskMain.Index == 1)
                {
                    killer.TaskNext();
                }
                ScheduleRemove(state, now + 1000, false);
                break;
            case BossKind.Dhvt:
                ScheduleRemove(state, now + 1000, false);
                if (killer is not null)
                {
                    killer.ClearPk();
                }
                Dhvt23Service.OnBossDefeated(bot, killer);
                break;
            case BossKind.Barrack:
                ScheduleRemove(state, now + 1000, false);
                if (killer is not null)
                {
                    killer.ClearPk();
                    BarrackService.OnBossKilled(bot, killer);
                }
                break;
            case BossKind.Treasure:
                ScheduleRemove(state, now + 1000, false);
                if (killer is not null)
                {
                    killer.ClearPk();
                    TreasureService.OnBossKilled(bot, killer);
                }
                break;
        }
        if (killer is not null && killer.IsHuman && !state.TrainingMode)
        {
            NgocRongHoanKy.Game.Extras.BoMongService.OnBossKilled(killer, bot.Name);
        }
    }

    private static void ScheduleRemove(BossState state, long at, bool unhideKarinNpc)
    {
        state.PendingRemoveAt = at;
        state.UnhideKarinNpc = unhideKarinNpc;
    }

    private static void RemoveState(BossState state, Zone zone)
    {
        lock (Sync)
        {
            if (!BossStates.Remove(state.Bot.Id))
            {
                return;
            }
        }
        var bot = state.Bot;
        if (bot.Zone is not null)
        {
            zone.RuntimeRemovePlayer(bot);
        }
        bot.Zone = null;
        if (state.UnhideKarinNpc)
        {
            zone.BroadcastNpcHide((byte)NpcNames.THAN_MEO_KARIN, false);
        }
        state.PendingRemoveAt = 0;
        state.UnhideKarinNpc = false;
    }

    private static void ReviveBot(Player bot)
    {
        bot.StatusMe = 1;
        bot.IsDeadFlag = false;
        bot.Info.Hp = bot.Info.HpFull;
        bot.Info.Mp = bot.Info.MpFull;
        bot.LastWakeUp = JavaTime.CurrentTimeMillis();
        bot.Select = bot.Skills.FirstOrDefault(s => s.Template.Type == 1) ?? bot.Skills.FirstOrDefault();
    }

    public static void OnPlayerLeaveMap(Player player)
    {
        if (player is null || player.IsBot || player.Zone is null)
        {
            return;
        }
        if (player.TypePk != 3)
        {
            return;
        }
        var boss = player.Zone.FindCharById(player.TestCharId);
        if (boss is not null && boss.IsBot)
        {
            boss.ClearPk();
            player.ClearPk();
        }
    }
}
