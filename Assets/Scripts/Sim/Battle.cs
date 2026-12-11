using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    public sealed class Unit
    {
        public int Id;
        public HeroId Hero;
        public int Star = 1;
        public float Cd;
        public bool Burst;
        /// <summary>被首领飞锤砸晕，期间不出手。</summary>
        public float Stun;
        /// <summary>吴用的祝福：生效后接下来 BlessN 次出手，每次出手后的冷却 ÷ BlessMul。</summary>
        public int BlessN;
        public float BlessMul = 1f;
        /// <summary>法球还在路上的秒数。落地那一刻才生效，并把正在走的冷却立刻缩短。</summary>
        public float BlessWait;
        /// <summary>时迁「易容百搭」状态：可与任意同星级其他乡亲直接合成。</summary>
        public bool Wild;
        /// <summary>该单位累计普攻轮次（用于三合一觉醒「每3轮额外流星齐射/刀气乱舞」节拍触发）。</summary>
        public int Casts;
        /// <summary>v1.2.0 邻村驰援：是否为借调兄台预置助阵的 2★ 王牌友军。</summary>
        public bool IsAlly;
        public HeroDef Def => Defs.Hero(Hero);
    }

    /// <summary>法师的持续施法：每 Every 秒跳一次，直到 Left 用完或施法者离场、被晕。</summary>
    public sealed class Channel
    {
        public Unit Unit;
        public int Slot, Target, Ticks;
        public float Next, Every, Damage;
        /// <summary>「爆发」「最强」带来的弹道放大；Sure 为这一轮必定暴击。</summary>
        public float Scale = 1;
        public bool Sure;
    }

    public sealed class Slot
    {
        public int Index;
        public V2 Pos;
        public Unit Unit;
    }

    public sealed class Enemy
    {
        public int Id;
        public EnemyDef Def;
        public float Hp, MaxHp;
        public float Tough = 1;
        public V2 Pos;
        public float LaneX;
        public float SlowT, Stun, AtkCd;
        public bool Attacking, Dead, Escaped;
        public float HitT;
        /// <summary>首领或普通关第4波守关主统领（承担压血阶段赏银与本局唯一生辰纲掉落）。</summary>
        public float SkillT, ChargeT, Shield;
        public int BossDrops;
        public bool ShieldUsed, IsStageLeader;
        /// <summary>小兵特技：水鬼潜水、妖道作法、斥候闪身的计时；藤牌剩余格挡；敢死刀手无敌狂奔；黄安战鼓加速。</summary>
        public float AbilT, DiveT, RageT, HasteT;
        public int Guard;
        public bool Raged;
        /// <summary>灼烧：剩余时长、每秒伤害、下一跳计时、点火的乡亲、是否附带60%减疗。破绽：剩余时长、受伤加成。</summary>
        public float BurnT, BurnDps, BurnTick, VulnT, Vuln;
        /// <summary>v1.4.0 Sprint D2：村口三系元素附着计时（火印/风印/水潮/电印）与单目标反应冷却(防刷屏与防膨胀)。</summary>
        public float FireT, WindT, WetT, ShockT, ReactCd;
        public HeroId BurnBy;
        public bool AntiHeal;
        public bool Diving => DiveT > 0;
        public bool Big => Def.Big;
        public bool Mounted => Def.Kind == EnemyKind.Cavalry || Def.Kind == EnemyKind.ChainHorse || Def.Kind == EnemyKind.HuYan || Def.Kind == EnemyKind.ZengKui;
    }

    public enum ShotKind { Arrow, Bomb, MiniBomb, Bolt, Lightning, Punch, Stone, Spear, Slam, Wind, Frost, Hammer, Ball, Fireball, Lasso, Slash, Beam, Boulder, Qi }

    public sealed class Shot
    {
        public int Id;
        public ShotKind Kind;
        public HeroId Hero;
        public V2 From, To;
        /// <summary>锁定的第一个目标的最近位置。穿透时 To 在他身后，索敌回退不能跟着落到点走。</summary>
        public V2 Aim;
        public float T, Dur;
        public float Damage, Radius;
        public int TargetId = -1;
        public int Pierce;
        public bool Crit, Ult, Split;
        public float SpawnQiDmg;
        /// <summary>弹道显示放大倍数：「爆发」打出的巨型一击、「最强」那一位的攻击。</summary>
        public float Scale = 1;
        public float Stun, StunChance, Knock, Slow;
        /// <summary>长枪往目标身后多贯穿的距离（3 星「长驱」）。</summary>
        public float Reach;
        /// <summary>飞石已经打过的敌人 / 穿透箭飞行途中已经贯穿过的敌人。</summary>
        public List<int> Hit;
        public int PiercedCount;
        public bool FirstHitDone;
    }

    public enum Ev
    {
        Summon, Merge, Move, SlotAdded, Fire, Hit, Damage, Kill, WallHit, Ult, WaveStart, BossComing, EliteComing,
        Rage, PorterKilled, PorterEscaped, Enhance, Victory, Defeat, Revive, Coin, Reels, BossSkill, Explode, UnitStun,
        /// <summary>精英、首领倒下掉出生辰纲。</summary>
        Treasure,
        /// <summary>这一波打空了，Value 是波次。</summary>
        WaveClear,
        /// <summary>合成出满星，弹出额外技能三选一。</summary>
        StarPick,
        Heal,
        /// <summary>村长放技能：半圆里的人都打到，剑气朝最密的人群飞。</summary>
        LordSkill,
        /// <summary>辅助放技能。Slot 是施法者；祝福时 EnemyId 是被祝福的格子。</summary>
        Buff,
        /// <summary>寨墙首次掉到半血，杏黄旗震慑全场。Radius 是眩晕秒数。</summary>
        Rally,
        /// <summary>「爆发」：这一下打出巨型一击。Slot 是出手的格子。</summary>
        Surge,
        /// <summary>妖道作法给身边外星军回血，Radius 是范围。</summary>
        EnemyHeal,
        /// <summary>藤牌挡下一击，Value 是剩余格挡次数。</summary>
        Guard,
        /// <summary>斥候闪身躲开，Pos 是闪到的位置。</summary>
        Blink,
        /// <summary>敢死刀手残血狂暴。</summary>
        Berserk,
        /// <summary>乡亲集齐三词条或抽到奥义卡，触发本命奥义觉醒。</summary>
        Awaken,
        /// <summary>10 级本命绝技在战场触发（合成献计、防线反击、登场星陨、节拍极意、锁魂追斩）。</summary>
        Sig,
        /// <summary>村口防线机关触发（Slot=机关ID, Value=等级, Pos=效果中心, Radius=范围）。</summary>
        CastleMech,
        /// <summary>村长法相大招降临（Slot=华服ID 1..3, Value=当前法相叠层, Pos=效果中心）。</summary>
        LordAvatar,
        /// <summary>v1.1.0 百人斩连击跨档（Value=当前连斩数, Slot=档位1..4 对应10/30/60/100斩）。</summary>
        ComboMilestone,
        /// <summary>v1.1.0 第 3 波「智多星锦囊」局内随机天胡奇遇就绪。</summary>
        BoonOffer,
        /// <summary>v1.1.0 防线角楼「滚木天火」主动救场大杀器释放（Value=1免费 / 2看广告天火援军回血）。</summary>
        WallRescue,
        /// <summary>v1.4.0 Sprint D2：村口三系元素反应联招触发（Slot=1火借风势/2雷火轰鸣/3水雷感电, Value=反应伤, Pos=中心, From=连锁端）。</summary>
        ElementReact,
    }

    public enum BossSkill { Hammer = 1, Charge, Summon, Ball, Shield, Drum, Leap, Ram, Volley }

    public struct BattleEvent
    {
        public Ev Type;
        public V2 Pos;
        public V2 From;
        public int Slot, Value, EnemyId;
        public HeroId Hero;
        public ShotKind Shot;
        public float Radius;
        public bool Crit;
    }

    public enum Phase { Running, Choosing, Reels, Defeat, Victory }

    /// <summary>生辰纲老虎机只出金币和乡亲强化：不送乡亲（会占满格子卡住合成）、不送免费强化次数、不修墙。</summary>
    public enum Reel { Silver, Perk }

    public sealed class Battle
    {
        public readonly HeroId[] Lineup;
        public readonly Loadout Lo;
        public readonly List<Slot> Slots = new List<Slot>();
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Channel> Channels = new List<Channel>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        public readonly Dictionary<string, int> Perks = new Dictionary<string, int>();
        public readonly float[] DamageBy = new float[Defs.HeroCount];
        public readonly float[] UltTimer = new float[Defs.HeroCount];
        /// <summary>第 1 关新手导演发牌开关：前 3 抽保底同名可合成乡亲、首次强化保底主力核心输出卡，零等待零卡壳。</summary>
        public bool ScriptedTutorial;

        /// <summary>村长技能：距下次释放的秒数、累计伤害、释放次数。</summary>
        public float LordT = Defs.LordFirstCast, LordDur = Defs.LordFirstCast, LordDamage;
        public int LordCasts;
        /// <summary>村长 2.0/3.0：每次挥剑叠层、局内选卡叠层、华服法相叠层、村口防线机关冷却与状态。</summary>
        public int LordCastStacks, PickedPerks, AvatarStacks;
        public readonly float[] MechCd;
        public readonly float[] MechDur;
        float _mechFlagT, _mechFlagSpd, _mechFlagCrit;
        int _mechFlagLv;
        float _drumMergeT;
        int _mechDrumLv, _mechShieldLv, _mechTrapLv;
        float _mechTrapT, _mechShieldInvT;
        bool _mechShieldInvUsed;
        int _cannonLeft, _cannonLv;
        float _cannonTick;
        public float MechFlagRemain => _mechFlagT;
        public float MechShieldInvRemain => _mechShieldInvT;
        public readonly HashSet<EnemyKind> Seen = new HashSet<EnemyKind>();
        readonly float[,] _stat = new float[Defs.HeroCount, Defs.EffCount];
        readonly bool[] _starDone = new bool[Defs.HeroCount];
        readonly bool[] _ultOn = new bool[Defs.HeroCount];
        readonly bool[] _awakened = new bool[Defs.HeroCount];
        readonly float[] _ultHaste = new float[Defs.HeroCount];
        readonly float[] _bondRoleDmg = new float[Defs.RoleCount];
        float _roleSynergy, _bondElite, _bondCrit, _bondFlyCav;
        int _wallDropStep;
        bool _nearWallEnemy;

        public Phase Phase = Phase.Running;
        public float Time;
        public readonly LevelDef Stage;
        public int Coins;
        /// <summary>已经记在账上、但银币还在飞，不能拿去召唤、强化。飞到就放开。</summary>
        public int HeldCoins { get; private set; }
        public int SpendableCoins => Math.Max(0, Coins - HeldCoins);

        /// <summary>银币离手：先从可花的钱里扣下，飞到银币点再放开。</summary>
        public void HoldCoins(int amount)
        {
            if (amount > 0) HeldCoins += amount;
        }

        public void ReleaseCoins(int amount)
        {
            if (amount > 0) HeldCoins = Math.Max(0, HeldCoins - amount);
        }

        public void FlushHeldCoins() => HeldCoins = 0;
        public float Wall, WallMax, WallShield, WallShieldMax;
        readonly float _mainStageDmg;
        /// <summary>Summons 只算花钱召唤（定价用）；Recruited 含老虎机送的（扩格用）。</summary>
        public int Summons, Recruited, Enhances, Kills;
        public int Wave;
        public bool Rage;
        public bool RevivedOnce, RerolledOnce, SwappedOnce, OfferTakeAll;
        /// <summary>玩家手动点击敌军设置的集火准星目标 ID（≤0 为自动索敌）。</summary>
        public int FocusEnemyId = -1;
        public PerkDef[] Choices;
        /// <summary>自检用：下一次强化固定发这几张，发完即清。正式对局保持空。</summary>
        public PerkDef[] ShotChoices;

        // ---------------- v1.1.0 Sprint A：百人斩连击 + 智多星锦囊奇遇 + 防线角楼主动救场 ----------------
        public const float ComboWindowSec = 3.2f;
        public static readonly int[] ComboMilestones = { 10, 30, 60, 100 };
        public int Combo, MaxCombo, ComboTier;
        public float ComboT, ComboFrenzyT;

        public bool BoonOffered, BoonPending;
        public BoonKind ActiveBoon;
        public float BoonHasteT, BoonCritBurnT;
        public bool BoonCritBurn => BoonCritBurnT > 0f;
        bool _inBoonSplash;
        bool _inReaction;
        public bool WaveLeaped { get; private set; }
        public int ReactionCount { get; private set; }
        public readonly int[] ReactionHits = new int[4];
        float _stormPulseT = 10f;
        /// <summary>无尽守卫当前已成功守住的完整波次数（用于周榜排名与里程碑校验）。</summary>
        public int EndlessClearedWaves => Stage.Mode == StageMode.Endless ? Math.Max(0, _cleared ? Wave : Wave - 1) : 0;

        public int WallRescueUsed;
        public float WallRescueCd;
        public bool WallRescueUnlocked => !ScriptedTutorial && (Stage.Mode != StageMode.Main || Stage.No >= 3);
        public bool CanFreeWallRescue => Phase == Phase.Running && WallRescueUnlocked && WallRescueUsed == 0 && WallRescueCd <= 0f && (Wave >= 3 || Wall < WallMax * 0.85f);
        public bool CanAdWallRescue => Phase == Phase.Running && WallRescueUnlocked && WallRescueUsed == 1 && WallRescueCd <= 0f;
        /// <summary>不为空时 Choices 是这位乡亲的满星额外技能。</summary>
        public HeroId? StarPick;
        public int PendingReels, JackpotReels;
        public int PortersKilled, ElitesKilled, BossesKilled;
        /// <summary>本局各渠道金币产出统计（击杀、波次守城犒赏、首领阶段钱袋、生辰纲转盘），供遥测与数值中心核验。</summary>
        public int CoinsFromKills, CoinsFromWaves, CoinsFromBossPhase, CoinsFromReels;
        /// <summary>急攻（日行千里）、神兵（打造神兵）剩余时间与倍率。</summary>
        public float HasteT, HasteMul = 1f, ForgeT, ForgeV;
        /// <summary>辅助光环：攻速、伤害、冷却转速、击杀金币加成、每 4 秒利息比例。</summary>
        public float Aura, DmgAura, ChargeAura, CoinAura, Interest;
        float _interestT;
        int _highStars, _twoStarMerges, _treasureDropped;
        bool _owePity;

        readonly Rng _rng;
        int _nextId = 1;
        readonly List<(float at, EnemyKind kind, int gate)> _queue = new List<(float, EnemyKind, int)>();

        public Battle(int seed, HeroId[] lineup, LevelDef stage = null, Loadout lo = null)
        {
            _rng = new Rng(seed);
            Lineup = lineup;
            Lo = lo ?? Loadout.Plain(lineup);
            Stage = stage ?? Defs.Levels[0];
            Coins = Stage.StartCoins + Lo.StartCoins;
            Wall = WallMax = Stage.WallHp * Lo.WallMul;
            WallShield = WallShieldMax = WallMax * Lo.WallShieldPct;
            _mainStageDmg = Stage.Mode == StageMode.Main ? Lo.MainStageDmg : 0f;
            int mc = Lo.MechIds != null ? Lo.MechIds.Length : 0;
            MechCd = new float[mc];
            MechDur = new float[mc];
            for (int i = 0; i < mc; i++)
            {
                int mid = Lo.MechIds[i], mlv = i < Lo.MechLvs.Length ? Lo.MechLvs[i] : 1;
                if (mid < 0 || mid >= Meta.MechCount) continue;
                var def = Meta.CastleMechs[mid];
                MechDur[i] = def.Cooldown;
                // 主动机关开局 8 秒即可首次释放，体验爽快
                MechCd[i] = def.Active ? Math.Min(8f, def.Cooldown * 0.25f) : def.Cooldown;
                if (mid == Meta.MechTrap) { _mechTrapLv = mlv; _mechTrapT = 6f; }
                else if (mid == Meta.MechShield) _mechShieldLv = mlv;
                else if (mid == Meta.MechDrum) _mechDrumLv = mlv;
            }
            _roleSynergy = Defs.RoleSynergyBonus(lineup);
            foreach (var bd in Defs.ActiveBonds(lineup))
            {
                if (bd.RoleTarget.HasValue) _bondRoleDmg[(int)bd.RoleTarget.Value] += bd.Dmg;
                else for (int r = 0; r < _bondRoleDmg.Length; r++) _bondRoleDmg[r] += bd.Dmg;
                _bondElite += bd.Elite;
                _bondCrit += bd.Crit;
                _bondFlyCav += bd.FlyCav;
            }
            for (int i = 0; i < Layout.BaseSlots; i++) AddSlot();
            // v1.2.0 邻村驰援：右翼预置兄台 2 位 2★ 王牌助阵乡亲（0 秒即开战，支持倍速/暂停）
            if (Stage.Mode == StageMode.Coop && Lo.CoopAllyHeroes != null && Lo.CoopAllyHeroes.Length > 0)
            {
                int count = Math.Min(2, Lo.CoopAllyHeroes.Length);
                int startSlot = Math.Max(0, Slots.Count - count);
                for (int i = 0; i < count; i++)
                {
                    var sl = Slots[startSlot + i];
                    sl.Unit = new Unit { Id = _nextId++, Hero = Lo.CoopAllyHeroes[i], Star = 2, IsAlly = true };
                }
            }
            // v1.4.0 Sprint D3：极速波次跃迁（直冲第 3 波，附带充沛能量币与起步主力，75~90s 爽快完赛）
            if (Stage.StartWaveNo > 1 && Stage.StartWaveNo < Stage.Waves)
            {
                WaveLeaped = true;
                Coins += 180;
                int leapUnits = Stage.Mode == StageMode.Coop ? 1 : 2;
                int leapStar = Stage.Mode == StageMode.Coop ? 2 : 1;
                for (int k = 0; k < leapUnits && k < Slots.Count && Lineup != null && Lineup.Length > 0; k++)
                {
                    if (Slots[k].Unit != null) continue;
                    var hPick = Lineup[k % Lineup.Length];
                    Slots[k].Unit = new Unit { Id = _nextId++, Hero = hPick, Star = leapStar, Cd = 0.6f };
                }
            }
            foreach (var id in Lo.StartPerks)
            {
                var p = Defs.Perk(id);
                if (p == null || Level(id) >= p.Max) continue;
                Perks[id] = Level(id) + 1;
            }
            RebuildStats();
        }

        public Rng Rng => _rng;
        public int SummonCost
        {
            get
            {
                int baseCost = Defs.SummonCost(Summons);
                return BoonHasteT > 0f ? Math.Max(5, (int)Math.Round(baseCost * 0.80f)) : baseCost;
            }
        }
        public int EnhanceCost => Defs.EnhanceCost(Enhances);
        public int SummonsToNextSlot => Slots.Count >= Layout.MaxSlots ? 0 : Defs.SummonsPerSlot - Recruited % Defs.SummonsPerSlot;
        /// <summary>
        /// v1.0.12 前 4 关黄金节奏提速（消除前 30 秒空等与 L2-L4 拖沓疲劳）：
        /// - 第 1 关 5 波紧致节奏（×0.56），配合开局 165 金币 + 教学后自动免费 1.5x，实机 ~55~68s 畅快首通；
        /// - 第 2 关 5 波（×0.72）~75~88s、第 3 关 6 波（×0.76）~90~105s、第 4 关 7 波（×0.84）~110~125s，6 分钟内顺滑冲进 L4-L5 留存拐点；
        /// - 第 5 关起恢复完整 10 波与标准波次时长，守住中后期策略深度。
        /// </summary>
        float StageWaveTime => Stage.Mode == StageMode.Main
            ? (Stage.No == 1 ? Defs.WaveTime * 0.56f
                : Stage.No == 2 ? Defs.WaveTime * 0.72f
                : Stage.No == 3 ? Defs.WaveTime * 0.76f
                : Stage.No == 4 ? Defs.WaveTime * 0.84f
                : Defs.WaveTime)
            : Defs.WaveTime;
        float StageWaveMinTime => Stage.Mode == StageMode.Main
            ? (Stage.No == 1 ? Defs.WaveMinTime * 0.52f
                : Stage.No == 2 ? Defs.WaveMinTime * 0.68f
                : Stage.No == 3 ? Defs.WaveMinTime * 0.72f
                : Stage.No == 4 ? Defs.WaveMinTime * 0.80f
                : Defs.WaveMinTime)
            : Defs.WaveMinTime;

        public float WaveProgress => Wave == 0 ? 0 : M.Clamp01(WaveAge / StageWaveTime);
        public bool AllSpawned => Wave >= Stage.Waves && _queue.Count == 0;
        /// <summary>这一波开始的时刻。清场后下一波会提前来，所以不能用 波次 × WaveTime 推算。</summary>
        public float WaveStartT;
        public float WaveAge => Time - WaveStartT;
        /// <summary>这一波的兵已经出完、场上也打空了：波与波之间的空档。</summary>
        public bool Lull => Wave > 0 && _queue.Count == 0 && Enemies.Count == 0;
        /// <summary>下一波还有几秒（已是最后一波为 -1）。</summary>
        public float NextWaveIn
        {
            get
            {
                if (Wave >= Stage.Waves) return -1f;
                float due = WaveStartT + StageWaveTime;
                if (Lull) due = Math.Min(due, Math.Max(WaveStartT + StageWaveMinTime, Time + Defs.ClearBreath - _clearT));
                return Math.Max(0f, due - Time);
            }
        }
        float _clearT;
        bool _cleared;
        public int Level(string perk) => Perks.TryGetValue(perk, out var n) ? n : 0;
        /// <summary>大招只有传说乡亲有，要在强化三选一里抽到「大招」卡才解锁。</summary>
        public bool HasUlt(HeroId h) => _ultOn[(int)h];
        public bool IsAwakened(HeroId h) => _awakened[(int)h];
        public bool HasSig(HeroId h) => Lo.Passive[(int)h] || Lo.Lv[(int)h] >= Meta.PassiveLv;
        public bool HasLv20(HeroId h) => Lo.Lv[(int)h] >= 20;
        public bool InLineup(HeroId h) => Array.IndexOf(Lineup, h) >= 0;
        public bool StarTaken(HeroId h) => _starDone[(int)h];

        public int HeroStarsOnField(HeroId h)
        {
            int n = 0;
            foreach (var s in Slots) if (s.Unit != null && s.Unit.Hero == h) n += s.Unit.Star;
            return n;
        }

        /// <summary>局内信息面板实时展示本命绝技的触发进度与激活态。</summary>
        public string SigLiveNote(HeroId h)
        {
            if (!HasSig(h)) return null;
            var kit = HeroKits.Of(h);
            switch (kit.Sig)
            {
                case SigKind.CountGE:
                {
                    int cur = HeroUnitsOnField(h);
                    return cur >= kit.SigN ? $"已激活（在场 {cur}/{kit.SigN} 位）" : $"在场 {cur}/{kit.SigN} 位（差 {kit.SigN - cur} 位激活）";
                }
                case SigKind.StarSum:
                {
                    int stars = Math.Min(kit.SigN, HeroStarsOnField(h));
                    return $"当前总星级 {stars} 星 · 增伤 +{(int)Math.Round(stars * kit.SigV * 100)}%";
                }
                case SigKind.TopStar:
                {
                    var top = SlotOf(h);
                    return top?.Unit != null ? $"最高星（{top.Unit.Star}星）生效中" : "上阵后最高星自动统御";
                }
                case SigKind.NearRage:
                    return _nearWallEnemy ? "防线前激战 · 怒战已激活！" : "外星军踏入防线警戒线即刻激活";
                case SigKind.WallDrop:
                {
                    float nextPct = Math.Max(0f, (1f - (_wallDropStep + 1) * 0.10f) * 100f);
                    return $"已触发 {_wallDropStep} 轮（防线至 {nextPct:0}% 再触发）";
                }
                case SigKind.EveryNCast:
                {
                    int step = h == HeroId.LingZhen && HasLv20(h) ? 2 : kit.SigN;
                    var sl = SlotOf(h);
                    int left = sl?.Unit != null ? step - (sl.Unit.Casts % step) : step;
                    return $"再出手 {left} 轮触发极意一击";
                }
                default:
                    return "本局已常驻生效";
            }
        }

        /// <summary>这位乡亲身上某种效果的总量：已选强化 × 等级 + 10 级被动 + 15 级「爆发」加成（20 级起抹除取舍卡负面减损）。</summary>
        public float Stat(HeroId h, Eff e) => _stat[(int)h, (int)e];

        public void RebuildStats()
        {
            Array.Clear(_stat, 0, _stat.Length);
            foreach (var kv in Perks)
            {
                var p = Defs.Perk(kv.Key);
                if (p == null) continue;
                if (p.RoleGeneric)
                {
                    foreach (var h in Lineup)
                    {
                        if (Defs.Hero(h).Kind != p.GenericRole) continue;
                        _stat[(int)h, (int)p.Eff] += p.V * kv.Value;
                        if (p.Has2) _stat[(int)h, (int)p.Eff2] += p.V2 * kv.Value;
                    }
                    continue;
                }
                _stat[(int)p.Hero, (int)p.Eff] += p.V * kv.Value;
                if (p.Has2 && (p.V2 > 0 || Lo.Lv[(int)p.Hero] < Meta.NoPenaltyLv))
                    _stat[(int)p.Hero, (int)p.Eff2] += p.V2 * kv.Value;
            }
            for (int h = 0; h < Defs.HeroCount; h++)
            {
                var opt = Meta.OptPerk((HeroId)h, 1);
                if (opt != null && Level(opt.Id) > 0 && Lo.Lv[h] >= Meta.SurgePlusLv)
                    _stat[h, (int)opt.Eff] += opt.Eff == Eff.Surge ? Defs.SurgePlusChance : opt.V;
            }
        }

        /// <summary>10 级绝技「天降神威」（秦明）：召唤入场或合成升星登场瞬间，向敌群轰落 3 颗霹雳火陨。</summary>
        void TriggerDeployBurst(Slot s, Unit u)
        {
            if (u == null || !HasSig(u.Hero)) return;
            var kit = HeroKits.Of(u.Hero);
            if (kit.Sig != SigKind.DeployBurst || Enemies.Count == 0) return;
            var front = FrontTargets();
            if (front.Count == 0) return;
            Emit(Ev.Sig, s.Pos, s.Index, u.Star, u.Hero);
            float dmg = AtkPower(u.Hero, u.Star) * kit.SigV;
            float r = u.Def.Radius * AreaOf(u.Hero);
            for (int i = 0; i < kit.SigN; i++)
            {
                var t = front[_rng.Int(Math.Min(front.Count, 8))];
                var jitter = new V2(_rng.Range(-0.45f, 0.45f), _rng.Range(-0.3f, 0.3f));
                float fDur = ShotDur(ShotKind.Fireball, 3.2f);
                Shots.Add(new Shot
                {
                    Id = _nextId++, Kind = ShotKind.Fireball, Hero = u.Hero,
                    From = t.Pos + new V2(-0.8f, 5.2f), To = Lead(t, fDur) + jitter,
                    T = -i * 0.14f, Dur = fDur, Damage = dmg, Radius = r, Knock = 0.25f,
                });
            }
        }

        /// <summary>辅助参与合成升星：基础反痛点收益 + 10 级本命绝技「OnMerge」专属爆发。</summary>
        void TriggerSupportMergeSig(Slot sb, int slotIdx, int star, HeroId heroA, HeroId heroB)
        {
            var supHero = Defs.Hero(heroA).Kind == Role.Support ? heroA : heroB;
            bool sig = HasSig(supHero);
            var kit = HeroKits.Of(supHero);
            if (sig) Emit(Ev.Sig, sb.Pos, slotIdx, star, supHero);
            if (supHero == HeroId.AnDaoquan)
            {
                HealWall(WallMax * (sig ? 0.05f + kit.SigV : 0.05f) * star, sb.Pos, supHero);
                return;
            }
            if (supHero == HeroId.TangLong)
            {
                ForgeT = Math.Max(ForgeT, sig ? kit.SigV2 : 4f);
                ForgeV = Math.Max(ForgeV, sig ? kit.SigV : 0.30f);
                return;
            }
            if (supHero == HeroId.DaiZong && sig)
            {
                float cdMul = Math.Max(0.2f, 1f - kit.SigV);
                foreach (var s in Slots) if (s.Unit != null) s.Unit.Cd *= cdMul;
                foreach (var x in Lineup) UltTimer[(int)x] *= cdMul;
                return;
            }
            if (supHero == HeroId.WuYong && sig)
            {
                int extraCoin = Math.Max(0, (int)Math.Round(kit.SigV));
                Coins += extraCoin;
                Emit(Ev.Coin, sb.Pos, slotIdx, extraCoin, supHero);
                Slot target = sb.Unit != null && sb.Unit.Def.Carry ? sb : null;
                if (target == null)
                {
                    foreach (var s in Slots)
                        if (s.Unit != null && s.Unit.Def.Carry) { target = s; break; }
                }
                if (target?.Unit != null)
                {
                    target.Unit.BlessN = Math.Max(target.Unit.BlessN, 4);
                    target.Unit.BlessMul = Math.Max(target.Unit.BlessMul, 2.0f);
                    target.Unit.BlessWait = target == sb ? 0f : BlessArrive(sb.Pos, target.Pos);
                    Events.Add(new BattleEvent { Type = Ev.Buff, Pos = target.Pos, Slot = slotIdx, EnemyId = target.Index, Value = target.Unit.BlessN, Hero = supHero });
                }
                return;
            }
            if (supHero == HeroId.ShiQian && sig)
            {
                int stealCoin = Math.Max(0, (int)Math.Round(kit.SigV));
                Coins += stealCoin;
                Emit(Ev.Coin, sb.Pos, slotIdx, stealCoin, supHero);
                var mark = Strongest();
                if (mark != null)
                {
                    mark.Vuln = Math.Max(mark.Vuln, kit.SigV2);
                    mark.VulnT = Defs.VulnDur;
                    Events.Add(new BattleEvent { Type = Ev.Buff, Slot = slotIdx, Hero = supHero, Pos = mark.Pos, EnemyId = -2, Value = mark.Id });
                }
                return;
            }
            if (supHero == HeroId.JiangJing && sig)
            {
                int bonus = Math.Max((int)Math.Round(kit.SigV2), (int)Math.Round(Coins * kit.SigV));
                Coins += bonus;
                Emit(Ev.Coin, sb.Pos, slotIdx, bonus, supHero);
                return;
            }
            if (sb.Unit != null)
            {
                sb.Unit.BlessN = 4;
                sb.Unit.BlessMul = 1.6f;
                sb.Unit.BlessWait = 0f;
                Events.Add(new BattleEvent { Type = Ev.Buff, Pos = sb.Pos, Slot = slotIdx, EnemyId = slotIdx, Value = 4, Hero = supHero });
            }
        }

        void Emit(Ev t, V2 pos = default, int slot = -1, int value = 0, HeroId hero = HeroId.HuaRong)
            => Events.Add(new BattleEvent { Type = t, Pos = pos, Slot = slot, Value = value, Hero = hero });

        Slot AddSlot()
        {
            var s = new Slot { Index = Slots.Count, Pos = Layout.SlotPos(Slots.Count) };
            Slots.Add(s);
            return s;
        }

        Slot SlotOf(HeroId h)
        {
            Slot best = null;
            foreach (var s in Slots)
                if (s.Unit != null && s.Unit.Hero == h && (best == null || s.Unit.Star > best.Unit.Star)) best = s;
            return best;
        }

        // ---------------- 玩家操作 ----------------

        public bool HasEmptySlot()
        {
            foreach (var s in Slots) if (s.Unit == null) return true;
            return false;
        }

        public bool CanSummon => Phase == Phase.Running && SpendableCoins >= SummonCost && HasEmptySlot();

        public Slot Summon(bool free = false, int star = 1)
        {
            if (Phase != Phase.Running && !free) return null;
            if (!HasEmptySlot()) return null;
            if (!free)
            {
                if (SpendableCoins < SummonCost) return null;
                Coins -= SummonCost;
            }
            var empty = new List<Slot>();
            foreach (var s in Slots) if (s.Unit == null) empty.Add(s);
            Slot slot;
            HeroId hero;
            if (ScriptedTutorial && !free && Recruited < 3 && Lineup.Length > 0)
            {
                // 第 1、2 抽保底同一主力射手（Lineup[1]）且落在相邻居中格，零等待立刻触发拖拽合成教学；第 3 抽给法师体验群攻
                int idx = Recruited < 2 ? (Lineup.Length > 1 ? 1 : 0) : (Lineup.Length > 2 ? 2 : 0);
                hero = Lineup[idx];
                slot = PickTutorialSlot(empty, Recruited == 1 ? hero : (HeroId?)null);
            }
            else
            {
                slot = empty[_rng.Int(empty.Count)];
                hero = Lineup[_rng.Int(Lineup.Length)];
            }
            // 图腾【星宿降临】：常规召唤概率直接 2 星登场（教学前 2 抽保留双 1 星以稳定触发拖拽合成指引）
            if (star == 1 && !free && !(ScriptedTutorial && Recruited < 2) && Lo.Summon2StarChance > 0f && _rng.Chance(Lo.Summon2StarChance))
                star = 2;
            float wildP = HasLv20(HeroId.ShiQian) ? 0.40f : HeroKits.Of(HeroId.ShiQian).TraitV;
            bool wild = hero == HeroId.ShiQian && star < 4 && _rng.Chance(wildP);
            float firstCd = Defs.Hero(hero).Buff.HasValue ? 2.2f : 0.8f;
            slot.Unit = new Unit { Id = _nextId++, Hero = hero, Star = star, Cd = firstCd, Wild = wild };
            if (!free) Summons++;
            Recruited++;
            Emit(Ev.Summon, slot.Pos, slot.Index, star, slot.Unit.Hero);
            TriggerDeployBurst(slot, slot.Unit);
            if (Recruited % Defs.SummonsPerSlot == 0 && Slots.Count < Layout.MaxSlots)
            {
                var ns = AddSlot();
                Emit(Ev.SlotAdded, ns.Pos, ns.Index);
            }
            return slot;
        }

        Slot PickTutorialSlot(List<Slot> empty, HeroId? nearHero)
        {
            if (nearHero.HasValue)
            {
                Slot partner = SlotOf(nearHero.Value);
                if (partner != null)
                {
                    Slot best = empty[0];
                    float bestD = float.MaxValue;
                    foreach (var s in empty)
                    {
                        float dx = s.Pos.X - partner.Pos.X, dy = s.Pos.Y - partner.Pos.Y;
                        float d = dx * dx + dy * dy;
                        if (d < bestD) { bestD = d; best = s; }
                    }
                    return best;
                }
            }
            Slot mid = empty[0];
            float bestX = float.MaxValue;
            foreach (var s in empty)
            {
                float ax = Math.Abs(s.Pos.X);
                if (ax < bestX) { bestX = ax; mid = s; }
            }
            return mid;
        }

        public bool CanMerge(int a, int b)
        {
            if (a == b || a < 0 || b < 0 || a >= Slots.Count || b >= Slots.Count) return false;
            var ua = Slots[a].Unit;
            var ub = Slots[b].Unit;
            return ua != null && ub != null && ua.Star == ub.Star && ua.Star < 4
                && (ua.Hero == ub.Hero || ua.Wild || ub.Wild);
        }

        /// <summary>场上某格是否存在至少一个可合成配对（驱动脚下常驻金色呼吸光圈）。</summary>
        public bool HasMergePartner(int slot)
        {
            if (slot < 0 || slot >= Slots.Count || Slots[slot].Unit == null || Slots[slot].Unit.Star >= 4) return false;
            for (int j = 0; j < Slots.Count; j++)
                if (j != slot && CanMerge(slot, j)) return true;
            return false;
        }

        /// <summary>幸福村换将令：每局 1 次，将场上任意 ≥2 星乡亲当场重随为阵容中的同星输出位（根治高星辅助卡手痛点）。</summary>
        public bool CanSwapUnit(int slot)
        {
            if (Phase != Phase.Running || SwappedOnce || slot < 0 || slot >= Slots.Count) return false;
            var u = Slots[slot].Unit;
            if (u == null || u.Star < 2) return false;
            foreach (var h in Lineup) if (Defs.Hero(h).Carry && h != u.Hero) return true;
            return false;
        }

        public bool SwapUnit(int slot)
        {
            if (!CanSwapUnit(slot)) return false;
            var s = Slots[slot];
            int star = s.Unit.Star;
            var cur = s.Unit.Hero;
            var pool = new List<HeroId>();
            foreach (var h in Lineup) if (Defs.Hero(h).Carry && h != cur) pool.Add(h);
            if (pool.Count == 0) return false;
            var next = pool[_rng.Int(pool.Count)];
            SwappedOnce = true;
            s.Unit = new Unit { Id = _nextId++, Hero = next, Star = star, Cd = 0.2f, Burst = true };
            Emit(Ev.Merge, s.Pos, slot, star, next);
            if (star == 4 && !_starDone[(int)next]) OpenStar(next, s);
            return true;
        }

        int CarryUnitsOnField(int excludeSlot = -1)
        {
            int n = 0;
            for (int i = 0; i < Slots.Count; i++)
                if (i != excludeSlot && Slots[i].Unit != null && Slots[i].Unit.Def.Carry) n++;
            return n;
        }

        /// <summary>
        /// 合成结果随机。保底：开局前几次合 2 星若场上输出位不足则防变辅助；第一个三星以上若是辅助，下一个三星以上必出输出位。
        /// </summary>
        HeroId MergeResult(int star, int targetSlot = -1)
        {
            var h = Lineup[_rng.Int(Lineup.Length)];
            if (star == 2)
            {
                _twoStarMerges++;
                var cb = Balance.Current.Combat;
                if (!Defs.Hero(h).Carry && _twoStarMerges <= cb.EarlyCarryMergeProtectCount && CarryUnitsOnField(targetSlot) < cb.EarlyCarryMinOnField)
                {
                    var carries = new List<HeroId>();
                    foreach (var x in Lineup) if (Defs.Hero(x).Carry) carries.Add(x);
                    if (carries.Count > 0) h = carries[_rng.Int(carries.Count)];
                }
                return h;
            }
            if (star < 3) return h;
            if (_owePity && !Defs.Hero(h).Carry)
            {
                var carries = new List<HeroId>();
                foreach (var x in Lineup) if (Defs.Hero(x).Carry) carries.Add(x);
                if (carries.Count > 0) h = carries[_rng.Int(carries.Count)];
            }
            _highStars++;
            if (_highStars == 1 && !Defs.Hero(h).Carry) _owePity = true;
            else if (Defs.Hero(h).Carry) _owePity = false;
            return h;
        }

        /// <summary>拖 a 到 b：同名同星合成，b 变成随机一位上阵乡亲的高一星；空格就挪过去；不同的两格互换。</summary>
        public bool Drop(int a, int b)
        {
            if (Phase != Phase.Running || a == b || a < 0 || b < 0 || a >= Slots.Count || b >= Slots.Count) return false;
            var sa = Slots[a];
            var sb = Slots[b];
            if (sa.Unit == null) return false;
            if (CanMerge(a, b))
            {
                int star = sb.Unit.Star + 1;
                var heroA = sa.Unit.Hero;
                var heroB = sb.Unit.Hero;
                int keepBlessN = Math.Max(sa.Unit.BlessN, sb.Unit.BlessN);
                float keepBlessMul = Math.Max(sa.Unit.BlessMul, sb.Unit.BlessMul);
                bool supMerge = sa.Unit.Def.Kind == Role.Support || sb.Unit.Def.Kind == Role.Support;
                var supHero = sa.Unit.Def.Kind == Role.Support ? heroA : heroB;
                sa.Unit = null;
                var mergedHero = MergeResult(star, b);
                float wildP = HasLv20(HeroId.ShiQian) ? 0.40f : HeroKits.Of(HeroId.ShiQian).TraitV;
                bool wild = mergedHero == HeroId.ShiQian && star < 4 && _rng.Chance(wildP);
                sb.Unit = new Unit { Id = _nextId++, Hero = mergedHero, Star = star, Cd = 0.25f, Burst = true, Wild = wild };
                // 吴用 20 级改写：被祝福的乡亲参与合成时，剩余祝福层数无损转给新乡亲
                if (keepBlessN > 0 && HasLv20(HeroId.WuYong) && InLineup(HeroId.WuYong) && sb.Unit.Def.Carry)
                {
                    sb.Unit.BlessN = keepBlessN;
                    sb.Unit.BlessMul = Math.Max(1.6f, keepBlessMul);
                    sb.Unit.BlessWait = 0f;
                }
                MergeShockwave(sb.Pos, star);
                Emit(Ev.Merge, sb.Pos, b, star, sb.Unit.Hero);
                TriggerDeployBurst(sb, sb.Unit);
                // 广场大音箱 Lv.5 质变：合成 ≥3 星乡亲时全村 5 秒内最终伤害 +15%
                if (star >= 3 && _mechDrumLv >= 5)
                {
                    _drumMergeT = 5f;
                    Events.Add(new BattleEvent { Type = Ev.CastleMech, Slot = Meta.MechDrum, Value = _mechDrumLv, Pos = sb.Pos, Radius = 5f });
                }
                // 反痛点 + 10 级绝技「OnMerge」：辅助乡亲参与合成时当场爆出即时收益，10 级后追加独门绝技仪式！
                if (supMerge)
                {
                    int supBonus = 14 * star;
                    Coins += supBonus;
                    Emit(Ev.Coin, sb.Pos, b, supBonus, supHero);
                    TriggerSupportMergeSig(sb, b, star, heroA, heroB);
                }
                foreach (var h in Lineup)
                {
                    int coin = (int)Stat(h, Eff.Coin);
                    if (coin <= 0 || SlotOf(h) == null) continue;
                    Coins += coin;
                    Emit(Ev.Coin, sb.Pos, b, coin, h);
                }
                if (star == 4 && Lo.Star4WallHealPct > 0f && Wall > 0f && Wall < WallMax)
                    HealWall(WallMax * Lo.Star4WallHealPct, sb.Pos, sb.Unit.Hero);
                if (star == 4 && !_starDone[(int)sb.Unit.Hero]) OpenStar(sb.Unit.Hero, sb);
                return true;
            }
            var t = sb.Unit;
            sb.Unit = sa.Unit;
            sa.Unit = t;
            Emit(Ev.Move, sb.Pos, b);
            return true;
        }

        void OpenStar(HeroId h, Slot at)
        {
            _starDone[(int)h] = true;
            var pool = Defs.PerksOf(h, true);
            pool.RemoveAll(p => Level(p.Id) >= p.Max || UltLocked(p));
            if (pool.Count == 0) return;
            Choices = pool.ToArray();
            StarPick = h;
            Phase = Phase.Choosing;
            Emit(Ev.StarPick, at.Pos, at.Index, 4, h);
        }

        /// <summary>合成冲击（对标蔚蓝星球应急合击）：近墙敌军被震退微晕，满星觉醒时全防线震退救急。</summary>
        void MergeShockwave(V2 at, int star)
        {
            bool full = star >= 4;
            float maxY = Layout.StopY + (full ? 3.2f : 2.1f);
            float maxX = full ? 99f : 1.75f + 0.3f * star;
            float knock = full ? 0.9f : 0.45f + 0.12f * star;
            float stun = full ? 0.65f : 0.3f;
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Escaped || e.Pos.Y > maxY || Math.Abs(e.Pos.X - at.X) > maxX) continue;
                if (!e.Def.IsBoss) e.Stun = Math.Max(e.Stun, e.Big ? stun * 0.5f : stun);
                ApplyKnock(e, knock);
            }
        }

        public bool CanEnhance => Phase == Phase.Running && SpendableCoins >= EnhanceCost && RollChoices(false) != null;

        public bool Enhance()
        {
            if (Phase != Phase.Running || SpendableCoins < EnhanceCost) return false;
            bool forced = ShotChoices != null && ShotChoices.Length > 0;
            var c = forced ? ShotChoices : RollChoices(true);
            ShotChoices = null;
            if (c == null) return false;
            Coins -= EnhanceCost;
            Enhances++;
            Choices = c;
            StarPick = null;
            OfferTakeAll = forced ? false : _rng.Chance(0.18f);
            Phase = Phase.Choosing;
            return true;
        }

        public void Reroll()
        {
            if (Phase != Phase.Choosing || StarPick.HasValue) return;
            RerolledOnce = true;
            Choices = RollChoices(true) ?? Choices;
        }

        public void Pick(int i)
        {
            if (Phase != Phase.Choosing || Choices == null || i < 0 || i >= Choices.Length) return;
            Grant(Choices[i]);
            Choices = null;
            StarPick = null;
            OfferTakeAll = false;
            Phase = Phase.Running;
        }

        /// <summary>鸿运三选一「全都要」：一次性收下当前全部 3 张强化卡。</summary>
        public void PickAll()
        {
            if (Phase != Phase.Choosing || Choices == null || StarPick.HasValue) return;
            var all = Choices;
            Choices = null;
            OfferTakeAll = false;
            foreach (var p in all) Grant(p);
            Phase = Phase.Running;
        }

        /// <summary>v1.1.0 领取第 3 波「智多星锦囊」局内随机天胡奇遇。</summary>
        public bool PickBoon(BoonKind kind)
        {
            if (kind == BoonKind.None) return false;
            BoonPending = false;
            ActiveBoon = kind;
            if (kind == BoonKind.CheapHaste)
            {
                BoonHasteT = 12f;
            }
            else if (kind == BoonKind.FreeStarUp)
            {
                var cands = new List<Slot>();
                foreach (var s in Slots) if (s.Unit != null && s.Unit.Star < 4) cands.Add(s);
                cands.Sort((a, b) => a.Unit.Star.CompareTo(b.Unit.Star));
                int upgraded = 0;
                for (int i = 0; i < cands.Count && upgraded < 2; i++)
                {
                    var sl = cands[i];
                    sl.Unit.Star++;
                    upgraded++;
                    Emit(Ev.Merge, sl.Pos, sl.Index, sl.Unit.Star, sl.Unit.Hero);
                }
                if (upgraded == 0 && HasEmptySlot()) Summon(true, 2);
            }
            else if (kind == BoonKind.CritBurn)
            {
                BoonCritBurnT = 20f;
            }
            return true;
        }

        /// <summary>v1.1.0 防线角楼「滚木天火」主动救场大杀器：震退眩晕全场 + 灼烧清屏（广告版额外回血 35%）。</summary>
        public bool TriggerWallRescue(bool isAd)
        {
            if (isAd ? !CanAdWallRescue : !CanFreeWallRescue) return false;
            WallRescueUsed++;
            WallRescueCd = 18f;
            float dmg = Math.Max(Lo.Atk, 50f) * (isAd ? 9.5f : 6.5f) * (1f + 0.14f * Math.Max(1, Wave));
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                var e = Enemies[i];
                if (e.Dead || e.Escaped) continue;
                if (!e.Def.IsBoss)
                {
                    e.Stun = Math.Max(e.Stun, e.Big ? 1.2f : 2.2f);
                    ApplyKnock(e, e.Big ? 0.9f : 1.9f);
                }
                Deal(e, dmg * MetaMul(e), Lineup[0], true, true);
            }
            if (isAd && Wall > 0f)
                HealWall(WallMax * 0.35f, new V2(0f, Layout.WallRowY), Lineup[0]);
            Emit(Ev.WallRescue, new V2(0f, Layout.StopY + 1.4f), -1, isAd ? 2 : 1, Lineup[0]);
            return true;
        }

        void Grant(PerkDef p)
        {
            Perks[p.Id] = Level(p.Id) + 1;
            PickedPerks++;
            if (!p.RoleGeneric && p.Ult)
            {
                _ultOn[(int)p.Hero] = true;
                UltTimer[(int)p.Hero] = 0.05f; // 拿到大招当场倾泻首轮神威，绝不干等冷却！
            }
            if (!p.RoleGeneric && p.Finisher)
            {
                ActivateAwaken(p.Hero, 0);
            }
            RebuildStats();
            Emit(Ev.Enhance, default, -1, p.Ult || p.Finisher ? 2 : p.Star ? 1 : 0, p.Hero);
            if (!p.RoleGeneric && !p.Ult && !p.Finisher && !p.Star) CheckAwaken(p.Hero);
        }

        void ActivateAwaken(HeroId h, int totalPerks)
        {
            if (_awakened[(int)h]) return;
            _awakened[(int)h] = true;
            var sl = SlotOf(h);
            Emit(Ev.Awaken, sl?.Pos ?? default, sl?.Index ?? -1, totalPerks, h);
            if (sl?.Unit == null) return;
            var d = sl.Unit.Def;
            if (d.Buff.HasValue)
            {
                // 辅助奥义当场降下一次高光全员加持
                if (h == HeroId.WuYong)
                {
                    int blessed = 0;
                    foreach (var s in Slots)
                    {
                        if (s.Unit == null || !s.Unit.Def.Carry) continue;
                        s.Unit.BlessN = 5;
                        s.Unit.BlessMul = 2.2f;
                        s.Unit.BlessWait = BlessArrive(sl.Pos, s.Pos);
                        Events.Add(new BattleEvent { Type = Ev.Buff, Slot = sl.Index, Hero = h, Pos = s.Pos, EnemyId = s.Index, Value = 5 });
                        if (++blessed >= 2) break;
                    }
                }
                else if (h == HeroId.TangLong) { ForgeT = Math.Max(ForgeT, 10f); ForgeV = Math.Max(ForgeV, 0.55f); }
                else if (h == HeroId.ShiQian) { Coins += 45; Emit(Ev.Coin, sl.Pos, sl.Index, 45, h); }
                else if (h == HeroId.JiangJing) { Coins += 55; HasteT = Math.Max(HasteT, 6f); HasteMul = Math.Max(HasteMul, 1.3f); Emit(Ev.Coin, sl.Pos, sl.Index, 55, h); }
                return;
            }
            // 输出/控制奥义当场向敌群轰出一轮见面礼弹幕！
            var target = Densest(d.Melee ? Layout.StopY + HeroRange(h) : 99f, d.Melee) ?? PickTarget(d, sl.Pos, -1, sl.Unit.Star);
            if (target != null)
            {
                var fx = StarTraits.Fx(d, sl.Unit.Star);
                FireAwakenVolley(sl, sl.Unit, target, AtkPower(h, sl.Unit.Star), AreaOf(h) * (1f + fx.Area), ChainOf(h) + fx.Pierce);
            }
        }

        /// <summary>2026 标杆「三合一自动合成奥义」：集齐质变+进阶+任一专属（3级）或累计4级常规词条，免费自动觉醒名场面奥义！</summary>
        void CheckAwaken(HeroId h)
        {
            if (_awakened[(int)h]) return;
            int total = 0;
            bool hasMorph = false, hasAdv = false;
            foreach (var kv in Perks)
            {
                if (kv.Value <= 0) continue;
                var q = Defs.Perk(kv.Key);
                if (q == null || q.Hero != h || q.Star || q.Ult || q.Finisher) continue;
                total += kv.Value;
                if (q.Kind == PerkKind.Morph) hasMorph = true;
                if (q.Kind == PerkKind.Adv) hasAdv = true;
            }
            if ((hasMorph && hasAdv && total >= 3) || total >= 4)
                ActivateAwaken(h, total);
        }

        /// <summary>只强化大招的卡，在大招卡抽到之前不出（辅助的「效果」强化同时管技能，不受限）。</summary>
        bool UltLocked(PerkDef p) =>
            !p.Ult && !p.Finisher && (p.Eff == Eff.UltPow || p.Eff == Eff.UltCd) && Defs.Hero(p.Hero).Kind != Role.Support && !HasUlt(p.Hero);

        bool HasRoleOnField(Role r)
        {
            foreach (var s in Slots)
                if (s.Unit != null && s.Unit.Def.Kind == r) return true;
            return false;
        }

        bool HasRoleInLineup(Role r)
        {
            foreach (var h in Lineup)
                if (Defs.Hero(h).Kind == r) return true;
            return false;
        }

        PerkDef[] RollChoices(bool consume)
        {
            var pool = new List<PerkDef>();
            foreach (var p in Defs.Perks)
            {
                if (p.Star || Level(p.Id) >= p.Max || !InLineup(p.Hero) || UltLocked(p)) continue;
                if (p.Ult && (SlotOf(p.Hero) == null || Lo.Lv[(int)p.Hero] < Meta.UltLv)) continue;
                if (p.Finisher && (_awakened[(int)p.Hero] || SlotOf(p.Hero) == null || Lo.Lv[(int)p.Hero] < Meta.UltLv)) continue;
                if (p.Opt == 1 && Lo.Lv[(int)p.Hero] < Meta.SurgeLv
                    || p.Opt == 2 && Lo.Lv[(int)p.Hero] < Meta.TopLv
                    || p.Opt == 3 && Lo.Lv[(int)p.Hero] < Meta.Opt15Lv) continue;
                if (p.Eff == Eff.Shatter && !HasControlInLineup()) continue;
                if (Phase == Phase.Reels && (p.Ult || p.Finisher)) continue;
                if (p.Req != null && Level(p.Req) == 0 || GroupTaken(p)) continue;
                pool.Add(p);
            }
            if (Enhances >= 2 && Phase != Phase.Reels)
            {
                foreach (var p in Defs.RoleGenericPerks)
                {
                    if (Level(p.Id) >= p.Max) continue;
                    if (!HasRoleInLineup(p.GenericRole) || !HasRoleOnField(p.GenericRole)) continue;
                    pool.Add(p);
                }
            }
            if (pool.Count == 0) return null;
            if (!consume) return new PerkDef[0];

            // 伪随机发牌保护：前两次低费强化若防线上已有至少 2 名乡亲，只从已在场乡亲中出牌，开局绝不空抓。
            if (Enhances < 2)
            {
                var onField = pool.FindAll(p => p.RoleGeneric || SlotOf(p.Hero) != null);
                if (onField.Count >= 3) pool = onField;
            }
            var pick = new List<PerkDef>();
            bool pickedGeneric = false;
            if (ScriptedTutorial && Enhances == 0)
            {
                // 新手首次三选一：保底将场上最高星主力的核心弹幕/输出卡置入推荐位，选完立竿见影
                HeroId starHero = Lineup[0];
                int maxStar = -1;
                foreach (var s in Slots)
                    if (s.Unit != null && s.Unit.Star > maxStar) { maxStar = s.Unit.Star; starHero = s.Unit.Hero; }
                PerkDef lead = null;
                int leadRank = -1;
                foreach (var p in pool)
                {
                    if (p.RoleGeneric || p.Hero != starHero) continue;
                    int rnk = p.Eff == Eff.Count ? 4 : p.Eff == Eff.Split || p.Eff == Eff.Chain || p.Eff == Eff.Blast ? 3 : p.Eff == Eff.Dmg ? 2 : 1;
                    if (rnk > leadRank) { leadRank = rnk; lead = p; }
                }
                if (lead != null)
                {
                    pick.Add(lead);
                    pool.Remove(lead);
                }
            }
            while (pick.Count < 3 && pool.Count > 0)
            {
                float sum = 0;
                foreach (var p in pool) sum += Weight(p);
                float r = _rng.F() * sum;
                int k = 0;
                for (; k < pool.Count - 1; k++)
                {
                    r -= Weight(pool[k]);
                    if (r <= 0) break;
                }
                var chosen = pool[k];
                pick.Add(chosen);
                pool.RemoveAt(k);
                if (chosen.RoleGeneric && !pickedGeneric)
                {
                    pickedGeneric = true;
                    pool.RemoveAll(x => x.RoleGeneric); // 单次三选一最多出 1 张职业通用阵营卡，保稀缺感
                }
            }
            return pick.ToArray();
        }

        /// <summary>同一乡亲同组的取舍卡（重手 / 快手）拿了一张，另一张不再出。</summary>
        public bool GroupTaken(PerkDef p)
        {
            if (p.Group == null) return false;
            foreach (var kv in Perks)
            {
                if (kv.Value <= 0 || kv.Key == p.Id) continue;
                var q = Defs.Perk(kv.Key);
                if (q != null && q.Hero == p.Hero && q.Group == p.Group) return true;
            }
            return false;
        }

        /// <summary>场上星级越高的乡亲权重越高；已拿满 5 级词条后适度收敛权重；有控制队友时提高联动卡权重，残血时提高翻盘卡权重。</summary>
        float Weight(PerkDef p)
        {
            if (p.RoleGeneric)
            {
                int roleN = RoleUnitsOnField(p.GenericRole);
                return p.Weight * (0.85f + roleN * 0.25f);
            }
            var s = SlotOf(p.Hero);
            int best = s?.Unit.Star ?? 0;
            float w = p.Weight * (best == 0 ? 0.28f : 1f + best * 0.3f);
            int have = 0;
            foreach (var kv in Perks)
                if (kv.Value > 0 && Defs.Perk(kv.Key)?.Hero == p.Hero) have += kv.Value;
            if (have >= 5) w *= 0.62f;
            if (p.Eff == Eff.Shatter && HasControlInLineup()) w *= 1.45f;
            if (p.Eff == Eff.Resonance && RoleUnitsOnField(Defs.Hero(p.Hero).Kind) >= 2) w *= 1.45f;
            return w;
        }

        public bool HasControlInLineup()
        {
            foreach (var h in Lineup)
            {
                var d = Defs.Hero(h);
                if (d.Kind == Role.Control || d.Slow > 0 || d.Stun > 0) return true;
            }
            return false;
        }

        public int RoleUnitsOnField(Role r)
        {
            int n = 0;
            foreach (var s in Slots) if (s.Unit != null && s.Unit.Def.Kind == r) n++;
            return Math.Min(6, n);
        }

        /// <summary>逢 5、逢 10 的首领关升级为 5 格黄金生辰纲老虎机，常规关为 4 格。</summary>
        public int ReelCount => Stage != null && Stage.IsChapterBoss
            ? Balance.Current.Economy.ReelBossCells
            : Balance.Current.Economy.ReelNormalCells;

        /// <summary>
        /// 老虎机（对标《永远的蔚蓝星球》真实随机摇奖）：
        /// 常规 4 格、首领关 5 格，每格独立随机出金币或乡亲头像（不再强制首领必出全同色）。
        /// 1~2 格乡亲汇总发 1 条对应乡亲强化，≥3 格乡亲最多发 2 条强化（严控上限绝不一次爆多条飞天）；全金币按 ReelJackpotMul 翻倍。
        /// </summary>
        public Reel[] SpinReels(bool forceJackpot = false)
        {
            if (Phase != Phase.Reels) return null;
            int cnt = ReelCount;
            var r = new Reel[cnt];
            bool jackpot = forceJackpot || JackpotReels > 0 || _rng.Chance(Balance.Current.Economy.ReelNaturalJackpotChance);
            bool allowReelPerks = forceJackpot || JackpotReels > 0 || Wave <= 2 || Enhances > 0;
            Reel Roll() => allowReelPerks && _rng.Chance(PerkCellChance) ? Reel.Perk : Reel.Silver;
            var first = Roll();
            for (int i = 0; i < cnt; i++) r[i] = jackpot ? first : Roll();
            int perkCells = Array.FindAll(r, x => x == Reel.Perk).Length;
            int want = perkCells <= 0 ? 0
                : perkCells <= 2 ? Math.Min(1, ReelPerkMax)
                : (jackpot && first == Reel.Perk ? ReelPerkJackpot : Math.Min(2, ReelPerkMax));
            var pool = want > 0 ? RollChoices(true) : null;
            if (pool != null && pool.Length > 1 && perkCells >= 2)
                Array.Sort(pool, (a, b) => ReelPerkPriority(b).CompareTo(ReelPerkPriority(a)));
            int got = pool == null ? 0 : Math.Min(want, pool.Length);
            ReelPerks = new PerkDef[got];
            for (int i = 0; i < got; i++) ReelPerks[i] = pool[i];
            // 强化抽不出来（都满级了）的格子折成金币。
            ReelExtraSilver = (want - got) * ReelSilver;

            ReelCellHeroes = new HeroId[cnt];
            int seenPerk = 0;
            for (int i = 0; i < cnt; i++)
            {
                if (r[i] != Reel.Perk || got == 0)
                {
                    ReelCellHeroes[i] = Lineup[0];
                    continue;
                }
                int pickIdx = got == 1 ? 0 : (seenPerk < perkCells - 1 ? 0 : 1);
                ReelCellHeroes[i] = ReelPerks[Math.Min(pickIdx, got - 1)].Hero;
                seenPerk++;
            }
            return r;
        }

        static int ReelPerkPriority(PerkDef p)
        {
            if (p == null) return 0;
            if (p.Ult || p.Finisher) return 4;
            if (p.Kind == PerkKind.Adv) return 3;
            if (p.Kind == PerkKind.Morph) return 2;
            return 1;
        }

        public static float PerkCellChance => Balance.Current.Economy.ReelPerkCellChance;
        public static int ReelPerkMax => Balance.Current.Economy.ReelPerkMax;
        public static int ReelPerkJackpot => Balance.Current.Economy.ReelPerkJackpot;
        public bool NextIsJackpot => JackpotReels > 0;
        /// <summary>每格金币：收敛尾盘泡沫，够玩家爽快连点 1 强化 + 1~2 召唤而不冲垮经济约束。</summary>
        public int ReelSilver
        {
            get
            {
                var eco = Balance.Current.Economy;
                return Math.Max(0, eco.ReelSilverBase + Wave * eco.ReelSilverPerWave);
            }
        }
        /// <summary>这一转定下的强化。</summary>
        public PerkDef[] ReelPerks { get; private set; } = new PerkDef[0];
        /// <summary>每个滚轮格对应的乡亲头像（仅当该格为 Reel.Perk 时使用，与上方发出的强化卡严格一一对应）。</summary>
        public HeroId[] ReelCellHeroes { get; private set; } = new HeroId[0];
        public int ReelExtraSilver { get; private set; }

        public static bool IsAllSame(Reel[] r)
        {
            if (r == null || r.Length == 0) return false;
            for (int i = 1; i < r.Length; i++) if (r[i] != r[0]) return false;
            return true;
        }

        /// <summary>是否触发「超爽!!!」高光（全格相同、双强化大运、或 5 格凑出三金币+对子乡亲满堂红）。</summary>
        public static bool IsBigReelWin(Reel[] r)
        {
            if (r == null || r.Length == 0) return false;
            if (IsAllSame(r)) return true;
            int perkCells = Array.FindAll(r, x => x == Reel.Perk).Length;
            int silverCells = r.Length - perkCells;
            return perkCells >= 3 || (perkCells >= 2 && silverCells >= 3);
        }

        /// <summary>这一转一共给多少金币。</summary>
        public int ReelSilverOf(Reel[] r)
        {
            bool all = IsAllSame(r);
            int n = Array.FindAll(r, x => x == Reel.Silver).Length;
            float mul = all ? Balance.Current.Economy.ReelJackpotMul : (n >= 3 ? 1.55f : n == 2 ? 1.2f : 1f);
            return (int)Math.Round(n * ReelSilver * mul) + ReelExtraSilver;
        }

        public void ApplyReels(Reel[] r)
        {
            int silver = ReelSilverOf(r);
            Coins += silver;
            CoinsFromReels += silver;
            foreach (var p in ReelPerks) Grant(p);
            ReelPerks = new PerkDef[0];
            ReelCellHeroes = new HeroId[0];
            ReelExtraSilver = 0;
            PendingReels = Math.Max(0, PendingReels - 1);
            if (JackpotReels > 0) JackpotReels--;
            Phase = Phase.Running;
        }

        /// <summary>GM 跳过这一局：满血三星，清掉场上的兵和弹道，走真正的胜利结算。</summary>
        public void ForceWin()
        {
            if (Phase == Phase.Victory || Phase == Phase.Defeat) return;
            Wall = WallMax;
            Enemies.Clear();
            Shots.Clear();
            Channels.Clear();
            PendingReels = 0;
            Phase = Phase.Victory;
            Emit(Ev.Victory);
        }

        /// <summary>GM 直接战败：寨墙归零，停在当前波次，走真正的失败结算。</summary>
        public void ForceLose()
        {
            if (Phase == Phase.Victory || Phase == Phase.Defeat) return;
            Wall = 0;
            Shots.Clear();
            Channels.Clear();
            PendingReels = 0;
            if (Wave < 1) Wave = 1;
            Phase = Phase.Defeat;
            Emit(Ev.Defeat);
        }

        public void Revive()
        {
            if (Phase != Phase.Defeat || RevivedOnce) return;
            RevivedOnce = true;
            Wall = WallMax * 0.5f;
            foreach (var e in Enemies)
            {
                if (e.Pos.Y < Layout.StopY + 2.5f)
                {
                    e.Pos.Y = Math.Min(Layout.SpawnY, e.Pos.Y + (e.Big ? 1.2f : 3f));
                    e.Attacking = false;
                    e.Stun = 1.2f;
                }
            }
            Phase = Phase.Running;
            Emit(Ev.Revive);
        }

        // ---------------- 推进 ----------------

        public void Update(float dt)
        {
            if (Phase != Phase.Running) return;
            Time += dt;
            if (HasteT > 0) { HasteT -= dt; if (HasteT <= 0) HasteMul = 1f; }
            if (ForgeT > 0) ForgeT -= dt;
            if (BoonHasteT > 0f) BoonHasteT = Math.Max(0f, BoonHasteT - dt);
            if (BoonCritBurnT > 0f) BoonCritBurnT = Math.Max(0f, BoonCritBurnT - dt);
            if (WallRescueCd > 0f) WallRescueCd = Math.Max(0f, WallRescueCd - dt);
            if (ComboFrenzyT > 0f) ComboFrenzyT = Math.Max(0f, ComboFrenzyT - dt);
            if (Combo > 0)
            {
                ComboT -= dt;
                if (ComboT <= 0f) { Combo = 0; ComboTier = 0; }
            }
            if (Stage.Affix != null && Stage.Affix.StormShockPulse)
            {
                _stormPulseT -= dt;
                if (_stormPulseT <= 0f)
                {
                    _stormPulseT = 12f;
                    Enemy firstTarget = null;
                    for (int i = 0; i < Enemies.Count; i++)
                    {
                        var e = Enemies[i];
                        if (e.Dead || e.Escaped || e.Diving) continue;
                        e.ShockT = Math.Max(e.ShockT, 5f);
                        e.Vuln = Math.Max(e.Vuln, 0.12f);
                        e.VulnT = Math.Max(e.VulnT, 5f);
                        if (firstTarget == null || e.Pos.Y < firstTarget.Pos.Y) firstTarget = e;
                    }
                    if (firstTarget != null)
                        Events.Add(new BattleEvent { Type = Ev.Hit, Shot = ShotKind.Lightning, From = new V2(firstTarget.Pos.X, firstTarget.Pos.Y + 3.4f), Pos = firstTarget.Pos, Hero = Lineup[0], EnemyId = firstTarget.Id, Radius = 1.6f });
                }
            }
            for (int i = 0; i < _ultHaste.Length; i++) if (_ultHaste[i] > 0) _ultHaste[i] -= dt;
            _nearWallEnemy = false;
            foreach (var e in Enemies)
                if (!e.Dead && !e.Escaped && (e.Attacking || e.Pos.Y <= Layout.StopY + 1.35f)) { _nearWallEnemy = true; break; }
            UpdateAuras(dt);
            UpdateWaves(dt);
            UpdateEnemies(dt);
            UpdateDots(dt);
            UpdateUnits(dt);
            UpdateChannels(dt);
            UpdateUlts(dt);
            UpdateLord(dt);
            UpdateMechs(dt);
            UpdateShots(dt);
            Enemies.RemoveAll(e => e.Dead || e.Escaped);

            if (Wall <= 0)
            {
                Wall = 0;
                Phase = Phase.Defeat;
                Emit(Ev.Defeat);
                return;
            }
            if (PendingReels > 0)
            {
                Phase = Phase.Reels;
                Emit(Ev.Reels);
                return;
            }
            if (AllSpawned && Enemies.Count == 0 && Shots.Count == 0 && Channels.Count == 0)
            {
                Phase = Phase.Victory;
                Emit(Ev.Victory);
            }
        }

        void UpdateAuras(float dt)
        {
            float spd = 0, dmg = 0, charge = 0, coin = 0, interest = 0;
            Slot banker = null;
            foreach (var s in Slots)
            {
                var u = s.Unit;
                if (u == null || u.Stun > 0) continue;
                var d = u.Def;
                if (d.Aura == AuraKind.None) continue;
                float v = d.AuraV * u.Star * (1f + Stat(u.Hero, Eff.Aura));
                switch (d.Aura)
                {
                    case AuraKind.Speed: spd += v; break;
                    case AuraKind.Dmg: dmg += v; break;
                    case AuraKind.Charge: charge += v; break;
                    case AuraKind.Coin: coin += v; break;
                    case AuraKind.Interest: interest += v; banker = s; break;
                }
            }
            Aura = Math.Min(0.5f, spd);
            DmgAura = Math.Min(0.4f, dmg);
            ChargeAura = Math.Min(0.3f, charge);
            CoinAura = Math.Min(1f, coin);
            Interest = Math.Min(0.08f, interest);
            if (Interest <= 0 || Wave == 0) { _interestT = 0; return; }
            _interestT += dt;
            if (_interestT < 4f) return;
            _interestT -= 4f;
            int gain = M.Clamp((int)Math.Round(Coins * Interest), 4, 30);
            Coins += gain;
            Emit(Ev.Coin, banker.Pos, banker.Index, gain, banker.Unit.Hero);
        }

        /// <summary>
        /// 一波最长 WaveTime 秒；兵出完、场上打空后先报「击退」，喘 ClearBreath 秒就提前来下一波（但一波至少 WaveMinTime 秒）。
        /// </summary>
        void UpdateWaves(float dt)
        {
            if (Wave == 0)
            {
                int sw = Stage.StartWaveNo > 1 && Stage.StartWaveNo < Stage.Waves ? Stage.StartWaveNo : 1;
                Wave = sw;
                WaveStartT = 0f;
                StartWave(sw);
            }
            if (Lull)
            {
                if (!_cleared)
                {
                    _cleared = true;
                    if (Wave < Stage.Waves) Emit(Ev.WaveClear, default, -1, Wave);
                }
                _clearT += dt;
            }
            else _clearT = 0f;
            bool due = WaveAge >= StageWaveTime || Lull && _clearT >= Defs.ClearBreath && WaveAge >= StageWaveMinTime;
            if (due && Wave < Stage.Waves)
            {
                if (Stage.Mode != StageMode.Escort)
                {
                    int wBonus = Defs.WaveClearBonus(Wave) + (ScriptedTutorial ? 15 : 0);
                    if (wBonus > 0)
                    {
                        Coins += wBonus;
                        CoinsFromWaves += wBonus;
                        Emit(Ev.Coin, Layout.LordOrigin, -1, wBonus);
                    }
                }
                Wave++;
                WaveStartT = Time;
                _clearT = 0f;
                _cleared = false;
                StartWave(Wave);
            }
            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                if (_queue[i].at > Time) continue;
                Spawn(_queue[i].kind, _queue[i].gate);
                _queue.RemoveAt(i);
            }
            foreach (var p in _bruteDrops)
                for (int k = 0; k < 3; k++)
                {
                    float bx = Layout.RoadMaxX(p.Y + 0.3f, 0.95f);
                    var s = Spawn(EnemyKind.Soldier, -1, new V2(M.Clamp(p.X + (k - 1) * 0.55f, -bx, bx), p.Y + 0.3f));
                    s.LaneX = M.Clamp(p.X + (k - 1) * 0.8f, -bx, bx);
                }
            _bruteDrops.Clear();
            foreach (var p in _giantBruteDrops)
                for (int k = 0; k < 4; k++)
                {
                    float bx = Layout.RoadMaxX(p.Y + 0.35f, 1.0f);
                    float ox = (k - 1.5f) * 0.52f;
                    var s = Spawn(EnemyKind.Berserker, -1, new V2(M.Clamp(p.X + ox, -bx, bx), p.Y + 0.35f));
                    s.LaneX = M.Clamp(p.X + ox * 1.35f, -bx, bx);
                }
            _giantBruteDrops.Clear();
        }

        /// <summary>力士与背嵬巨力士倒下的位置，下一帧从背篓里跳出步卒/敢死刀手（不能在伤害结算中途改敌人列表）。</summary>
        readonly List<V2> _bruteDrops = new List<V2>();
        readonly List<V2> _giantBruteDrops = new List<V2>();

        public EnemyKind EliteKind(int w)
        {
            int k = Array.IndexOf(Stage.EliteWaves, w);
            var kinds = Stage.EliteKinds;
            return kinds[(k < 0 ? 0 : k) % kinds.Length];
        }

        void StartWave(int w)
        {
            // 披风词条：第 2 波起每波自动回复一定比例防线生命
            if (w >= 2 && Lo.WallWaveHealPct > 0f && Wall > 0f && Wall < WallMax)
                HealWall(WallMax * Lo.WallWaveHealPct, new V2(0, Layout.WallRowY), Lineup[0]);
            float t0 = Time;
            var troops = Defs.WaveTroops(Stage, w, _rng);
            // 整波怪散着持续往下走（尤其前几波均匀散开铺满石板路，杜绝一波出完后中间空一大截断档）。
            int total = troops.Count;
            float startOff = 0.35f;
            float endOff = Math.Max(startOff + 2f, StageWaveTime - 1.6f);
            float step = total <= 1 ? 0f : (endOff - startOff) / (total - 1f);
            float jitter = Math.Min(0.65f, step * 0.36f);
            for (int i = 0; i < total; i++)
            {
                var kind = troops[i];
                float at = t0 + startOff + i * step + _rng.Range(-jitter, jitter);
                int gate = (i + w) % 2;
                if (_rng.Chance(0.28f)) gate = 1 - gate;
                int pack = kind == EnemyKind.Hound ? 2 : 1;
                for (int k = 0; k < pack; k++) _queue.Add((Math.Max(t0 + 0.1f, at + k * 0.32f), kind, gate));
            }
            if (Stage.Mode == StageMode.Endless)
            {
                if (w >= 5 && w % 5 == 0)
                {
                    if (Wall > 0f && Wall < WallMax) HealWall(WallMax * 0.06f, new V2(0, Layout.WallRowY), Lineup[0]);
                    var ek = Stage.EliteKinds[((w / 5 - 1 + Stage.EndlessWeek) % Stage.EliteKinds.Length + Stage.EliteKinds.Length) % Stage.EliteKinds.Length];
                    _queue.Add((t0 + 1.0f, ek, w % 2));
                    Events.Add(new BattleEvent { Type = Ev.EliteComing, Slot = (int)ek, Value = w });
                    _queue.Add((t0 + 3.2f, EnemyKind.Porter, (w + 1) % 2));
                }
                if (w >= 10 && w % 10 == 0)
                {
                    var bk = Defs.BossOrder[((w / 10 - 1 + Stage.EndlessWeek) % Defs.BossOrder.Length + Defs.BossOrder.Length) % Defs.BossOrder.Length];
                    _queue.Add((t0 + 0.8f, bk, w % 2));
                    Events.Add(new BattleEvent { Type = Ev.BossComing, Slot = (int)bk, Value = w });
                }
            }
            else
            {
                if (Array.IndexOf(Stage.EliteWaves, w) >= 0)
                {
                    var ek = EliteKind(w);
                    bool wave4Lead = Stage.BossWave == 0 && Stage.Mode == StageMode.Main && w == Balance.Current.WaveStage.MainBossWave;
                    _queue.Add((t0 + (wave4Lead ? 0.8f : 1.0f), ek, wave4Lead ? w % 2 : _rng.Int(2)));
                    Events.Add(new BattleEvent { Type = Ev.EliteComing, Slot = (int)ek, Value = w });
                }
                if (Array.IndexOf(Stage.PorterWaves, w) >= 0)
                    for (int i = 0; i < Stage.PorterCount; i++)
                        _queue.Add((t0 + 3f + i * 2.2f, EnemyKind.Porter, _rng.Int(2)));
                if (w == Stage.BossWave)
                {
                    _queue.Add((t0 + 0.8f, Stage.BossKind, w % 2));
                    Events.Add(new BattleEvent { Type = Ev.BossComing, Slot = (int)Stage.BossKind, Value = w });
                }
            }
            if (w == Stage.RageWave && !ScriptedTutorial)
            {
                Rage = true;
                Emit(Ev.Rage, default, -1, w);
            }
            _queue.Sort((x, y) => y.at.CompareTo(x.at));
            Emit(Ev.WaveStart, default, -1, w);
            int boonWave = WaveLeaped ? Math.Min(Stage.Waves, Stage.StartWaveNo + 1) : 3;
            if (w == boonWave && !ScriptedTutorial && !BoonOffered && (Stage.Mode != StageMode.Main || Stage.No >= 2))
            {
                BoonOffered = true;
                BoonPending = true;
                Emit(Ev.BoonOffer, default, -1, w);
            }
        }

        Enemy Spawn(EnemyKind kind, int gate, V2? at = null)
        {
            var def = Defs.Enemy(kind);
            bool stageLead = def.IsBoss || (!at.HasValue && def.Rank == EnemyRank.Elite && Stage.BossWave == 0
                && Stage.Mode == StageMode.Main && Wave == Balance.Current.WaveStage.MainBossWave);
            float tough = def.Big ? 1f : Defs.Tough(Stage.Mode == StageMode.Endless ? Math.Min(10, Wave) : Wave);
            float waveHp = Stage.Mode == StageMode.Endless
                ? Defs.HpScale(Math.Min(10, Wave)) * (float)Math.Pow(1.16, Math.Max(0, Wave - 1))
                : Defs.HpScale(Wave);
            float affixHp = Stage.Affix != null && Stage.Affix.EnemyHpMul > 0f ? Stage.Affix.EnemyHpMul : 1f;
            float hp = def.Hp * waveHp * tough * Stage.HpMul * affixHp * (stageLead ? Stage.BossMul : 1f);
            if (ScriptedTutorial) hp *= stageLead ? 0.65f : 0.78f;
            int g = gate < 0 ? _rng.Int(2) : gate;
            float gx = Layout.GateX[g];
            float rMax = Math.Max(0.8f, Layout.RoadHalfW - def.Size * 0.22f);
            float lane = stageLead
                ? _rng.Range(-0.35f, 0.35f)
                : g == 0 ? _rng.Range(-rMax, Math.Min(0.95f, rMax)) : _rng.Range(-Math.Min(0.95f, rMax), rMax);
            var e = new Enemy
            {
                Id = _nextId++, Def = def, Hp = hp, MaxHp = hp, Tough = tough,
                Pos = at ?? new V2(gx + _rng.Range(-0.18f, 0.18f), Layout.SpawnY + _rng.Range(0.08f, 0.32f)),
                LaneX = lane,
                AtkCd = _rng.Range(0.2f, 1f),
                SkillT = 4f,
                IsStageLeader = stageLead,
            };
            if (kind == EnemyKind.GaoQiu) e.Shield = hp * 0.2f;
            if (kind == EnemyKind.FireCart) e.Shield = hp * 0.12f;
            if (kind == EnemyKind.Rattan || kind == EnemyKind.IronPagoda) e.Guard = 2;
            if (kind == EnemyKind.Diver || kind == EnemyKind.WaterChief || kind == EnemyKind.Taoist || kind == EnemyKind.HighPriest)
                e.AbilT = _rng.Range(1f, 3f);
            Seen.Add(kind);
            Enemies.Add(e);
            return e;
        }

        /// <summary>这个敌人贴墙后每秒打掉多少寨墙（狂暴与首局新手护航已算进去）。</summary>
        public float EnemyWallDps(Enemy e) => e.Def.WallDps * e.Tough * (Rage ? Balance.Current.WaveStage.RageAtkMul : 1f) * Stage.AtkMul * (ScriptedTutorial ? 0.72f : 1f);

        /// <summary>本关核心外星军（控制在 3~4 种，新兵种逐关解锁，绝不一屏塞满六七种）。</summary>
        public List<EnemyKind> StageRoster()
        {
            var list = new List<EnemyKind>();
            void Add(EnemyKind k) { if (!list.Contains(k)) list.Add(k); }
            Add(EnemyKind.Soldier);
            var mix = new List<TroopMix>(Stage.Troops);
            mix.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : b.Base.CompareTo(a.Base));
            foreach (var m in mix) if (m.From <= Stage.Waves) Add(m.Kind);
            if (Stage.PorterWaves.Length > 0) Add(EnemyKind.Porter);
            else if (Stage.EliteWaves.Length > 0)
            {
                foreach (var k in Stage.EliteKinds) Add(k);
            }
            if (Stage.BossWave > 0 && Stage.BossWave <= Stage.Waves)
            {
                if (Stage.BossKind == EnemyKind.HeTao && Stage.No >= 5) Add(EnemyKind.Diver);
                if (Stage.BossKind == EnemyKind.HuYan) Add(EnemyKind.Cavalry);
                Add(Stage.BossKind);
            }
            return list;
        }

        float EnemySpeed(Enemy e)
        {
            float pace = e.Def.IsBoss ? Defs.BossPace : (e.IsStageLeader ? Math.Min(1f, 0.295f / Math.Max(0.12f, e.Def.Speed) * Defs.BossPace) : 1f);
            float s = e.Def.Speed * (Rage ? Balance.Current.WaveStage.RageSpeedMul : 1f) * pace;
            if (Stage.Affix != null && Stage.Affix.EnemySpeedMul > 0f) s *= Stage.Affix.EnemySpeedMul;
            if (e.SlowT > 0) s *= 0.55f;
            if (e.ChargeT > 0) s *= 5f;
            if (e.Def.Kind == EnemyKind.ShiWen && e.Hp < e.MaxHp * 0.5f) s *= 1.3f;
            if (e.RageT > 0) s *= 2.5f;
            if (e.HasteT > 0) s *= 1.2f;
            return s;
        }

        void UpdateEnemies(float dt)
        {
            float atkMul = (Rage ? Balance.Current.WaveStage.RageAtkMul : 1f) * Stage.AtkMul * (ScriptedTutorial ? 0.72f : 1f);
            int n = Enemies.Count;
            for (int i = 0; i < n; i++)
            {
                var e = Enemies[i];
                if (e.Dead) continue;
                if (e.HitT > 0) e.HitT -= dt;
                if (e.SlowT > 0) e.SlowT -= dt;
                if (e.ChargeT > 0) e.ChargeT -= dt;
                if (e.AbilT > 0) e.AbilT -= dt;
                if (e.DiveT > 0) e.DiveT -= dt;
                if (e.RageT > 0) e.RageT -= dt;
                if (e.HasteT > 0) e.HasteT -= dt;
                if (e.Def.IsBoss && e.Pos.Y < Layout.EngageY) BossSkills(e, dt);
                if (e.Stun > 0) { e.Stun -= dt; continue; }
                float stop = e.Def.StopY + (e.Big ? e.Def.Size * 0.18f : 0f);
                if ((e.Def.Kind == EnemyKind.Taoist || e.Def.Kind == EnemyKind.HighPriest) && e.AbilT <= 0 && e.Pos.Y < Layout.EngageY)
                    TaoistHeal(e, e.Def.Kind == EnemyKind.HighPriest);
                if (e.Pos.Y > stop)
                {
                    if ((e.Def.Kind == EnemyKind.Diver || e.Def.Kind == EnemyKind.WaterChief) && e.AbilT <= 0 && e.Pos.Y < Layout.EngageY)
                    {
                        e.AbilT = e.Def.Kind == EnemyKind.WaterChief ? 5.6f : 5f;
                        e.DiveT = 1.2f;
                        if (e.Def.Kind == EnemyKind.WaterChief)
                            e.Pos.Y = Math.Max(stop, e.Pos.Y - 0.55f);
                    }
                    e.Attacking = false;
                    float spd = EnemySpeed(e);
                    e.Pos.Y = Math.Max(stop, e.Pos.Y - spd * dt);
                    // 先直走出门洞，踏上石板路后再按受限转向角自然并入车道，杜绝斜向横飘。
                    if (e.Pos.Y <= Layout.SpawnY - 0.55f)
                    {
                        float maxLat = spd * dt * (e.Def.IsBoss ? 0.55f : 0.48f);
                        float wantDx = (e.LaneX - e.Pos.X) * M.Clamp01(dt * 1.15f);
                        e.Pos.X += M.Clamp(wantDx, -maxLat, maxLat);
                    }
                    float rMax = Layout.RoadMaxX(e.Pos.Y, e.Def.Size);
                    e.Pos.X = M.Clamp(e.Pos.X, -rMax, rMax);
                    continue;
                }
                if (e.Def.Kind == EnemyKind.Porter)
                {
                    e.Escaped = true;
                    Events.Add(new BattleEvent { Type = Ev.PorterEscaped, Pos = e.Pos, EnemyId = e.Id });
                    continue;
                }
                if (e.Def.Kind == EnemyKind.FireBomb || e.Def.Kind == EnemyKind.Lantern)
                {
                    e.Escaped = true;
                    HitWall(e.Def.WallDps * atkMul * e.Tough, e.Pos);
                    Events.Add(new BattleEvent { Type = Ev.Explode, Pos = e.Pos, EnemyId = e.Id, Radius = 1.2f });
                    continue;
                }
                e.Attacking = true;
                e.AtkCd -= dt;
                if (e.AtkCd > 0) continue;
                var kind = e.Def.Kind;
                bool boltUnit = kind == EnemyKind.Crossbow || kind == EnemyKind.CrossbowCapt || kind == EnemyKind.LiuMenglong;
                bool rockUnit = kind == EnemyKind.Catapult || kind == EnemyKind.FireCart;
                float period = boltUnit ? 1.6f : rockUnit ? 2.8f : 1f;
                e.AtkCd = period;
                float dmg = e.Def.WallDps * period * atkMul * e.Tough;
                if (kind == EnemyKind.ShiWen && e.Hp < e.MaxHp * 0.5f) dmg *= 1.25f;
                if (boltUnit || rockUnit)
                {
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = kind == EnemyKind.FireCart ? ShotKind.Ball : rockUnit ? ShotKind.Boulder : ShotKind.Bolt,
                        From = e.Pos + new V2(0, rockUnit ? 0.5f : 0f),
                        To = new V2(e.Pos.X + (rockUnit ? _rng.Range(-1f, 1f) : 0f), Layout.WallRowY + 0.3f),
                        Dur = rockUnit ? 1.05f : 0.55f, Damage = dmg,
                    });
                    continue;
                }
                HitWall(dmg, e.Pos, e);
            }
            Separate(dt);
        }

        void BossSkills(Enemy e, float dt)
        {
            if (e.Def.Kind == EnemyKind.GaoQiu && !e.ShieldUsed && e.Hp < e.MaxHp * 0.5f)
            {
                e.ShieldUsed = true;
                e.Shield = e.MaxHp * 0.15f;
                Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Shield });
            }
            if (e.Stun > 0) return;
            e.SkillT -= dt;
            if (e.SkillT > 0) return;
            switch (e.Def.Kind)
            {
                case EnemyKind.Luan:
                {
                    var pool = new List<Slot>();
                    foreach (var s in Slots) if (s.Unit != null && s.Unit.Stun <= 0) pool.Add(s);
                    e.SkillT = 7f;
                    if (pool.Count == 0) return;
                    var t = pool[_rng.Int(pool.Count)];
                    Shots.Add(new Shot { Id = _nextId++, Kind = ShotKind.Hammer, From = e.Pos, To = t.Pos, TargetId = t.Index, Dur = 0.75f, Stun = 3f });
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Slot = t.Index, Value = (int)BossSkill.Hammer });
                    return;
                }
                case EnemyKind.ShiWen:
                    e.SkillT = e.Hp < e.MaxHp * 0.5f ? 6f : 9f;
                    if (e.Attacking) return;
                    e.ChargeT = 0.35f;
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Charge });
                    return;
                case EnemyKind.HuYan:
                    e.SkillT = 10f;
                    for (int i = 0; i < 3; i++)
                    {
                        float cy = Math.Min(Layout.SpawnY, e.Pos.Y + 0.6f);
                        float cm = Layout.RoadMaxX(cy, 1.15f);
                        var c = Spawn(EnemyKind.Cavalry, -1, new V2(M.Clamp(e.Pos.X + (i - 1) * 0.95f, -cm, cm), cy));
                        c.LaneX = M.Clamp(e.Pos.X + (i - 1) * 1.6f, -cm, cm);
                    }
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Summon });
                    return;
                case EnemyKind.GaoQiu:
                    e.SkillT = 10f;
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Ball, From = e.Pos, To = new V2(e.Pos.X + _rng.Range(-1.5f, 1.5f), Layout.WallRowY + 0.3f),
                        Dur = 0.9f, Damage = e.Def.WallDps * 1.5f * Stage.AtkMul,
                    });
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Ball });
                    return;
                case EnemyKind.HeTao:
                    e.SkillT = 9f;
                    var guardKind = Stage.No >= 5 ? EnemyKind.Diver : EnemyKind.Soldier;
                    for (int i = 0; i < 3; i++)
                    {
                        float dy = Math.Min(Layout.SpawnY, e.Pos.Y + 0.4f);
                        float dm = Layout.RoadMaxX(dy, 0.95f);
                        var d = Spawn(guardKind, -1, new V2(M.Clamp(e.Pos.X + (i - 1) * 0.95f, -dm, dm), dy));
                        d.LaneX = M.Clamp(e.Pos.X + (i - 1) * 1.6f, -dm, dm);
                    }
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Summon });
                    return;
                case EnemyKind.Boss:
                    e.SkillT = 10f;
                    foreach (var o in Enemies)
                        if (!o.Dead && o != e && (o.Pos - e.Pos).Len2 < DrumRadius * DrumRadius) o.HasteT = 2f;
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Drum, Radius = DrumRadius });
                    return;
                case EnemyKind.ZhuChaofeng:
                    e.SkillT = 15f;
                    e.Shield = Math.Max(e.Shield, e.MaxHp * 0.08f);
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Shield });
                    return;
                case EnemyKind.ZengKui:
                {
                    e.SkillT = 9f;
                    float stop = e.Def.StopY + e.Def.Size * 0.18f;
                    if (e.Attacking || e.Pos.Y <= stop) return;
                    e.Pos.Y = Math.Max(stop, e.Pos.Y - 1.3f);
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Leap });
                    return;
                }
                case EnemyKind.HanTao:
                    if (!e.Attacking) { e.SkillT = 1f; return; }
                    e.SkillT = 6f;
                    HitWall(e.Def.WallDps * 2.5f * Stage.AtkMul, e.Pos);
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Ram });
                    return;
                case EnemyKind.LiuMenglong:
                    e.SkillT = 8f;
                    for (int i = 0; i < 5; i++)
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Bolt, From = e.Pos + new V2((i - 2) * 0.3f, 1.2f), T = -i * 0.08f,
                            To = new V2(M.Clamp(e.Pos.X + (i - 2) * 1.3f, -4f, 4f), Layout.WallRowY + 0.3f), Dur = 0.6f, Damage = e.Def.WallDps * 0.5f * Stage.AtkMul,
                        });
                    Events.Add(new BattleEvent { Type = Ev.BossSkill, Pos = e.Pos, EnemyId = e.Id, Value = (int)BossSkill.Volley });
                    return;
                default:
                    e.SkillT = 99f;
                    return;
            }
        }

        public const float DrumRadius = 3f, TaoistRadius = 2.5f;

        void TaoistHeal(Enemy e, bool boostHaste = false)
        {
            e.AbilT = 5f;
            float rad = boostHaste ? 2.9f : TaoistRadius;
            bool any = false;
            foreach (var o in Enemies)
            {
                if (o.Dead || (o.Pos - e.Pos).Len2 > rad * rad) continue;
                if (boostHaste && !o.Def.IsBoss) o.HasteT = Math.Max(o.HasteT, 2.5f);
                if (o.Hp >= o.MaxHp) continue;
                float healMul = o.AntiHeal && o.BurnT > 0 ? 0.4f : 1f;
                o.Hp = Math.Min(o.MaxHp, o.Hp + o.MaxHp * (o.Def.IsBoss ? 0.03f : o.Big ? 0.08f : 0.14f) * healMul);
                any = true;
            }
            if (any || boostHaste) Events.Add(new BattleEvent { Type = Ev.EnemyHeal, Pos = e.Pos, EnemyId = e.Id, Radius = rad });
        }

        void HitWall(float dmg, V2 pos, Enemy attacker = null)
        {
            // 钢板护村墙无敌期间：完全免伤并将所受伤害的 50% 转为寨墙回血
            if (_mechShieldInvT > 0f)
            {
                HealWall(dmg * 0.50f, pos, Lineup[0]);
                Events.Add(new BattleEvent { Type = Ev.WallHit, Pos = pos, Value = 0 });
                return;
            }
            // 钢板护村墙 Lv.5 质变：飞行与远程敌军攻城伤害 -15%
            bool isFlyOrRanged = attacker == null || attacker.Def.Flying
                || attacker.Def.Kind == EnemyKind.Crossbow || attacker.Def.Kind == EnemyKind.CrossbowCapt
                || attacker.Def.Kind == EnemyKind.Catapult || attacker.Def.Kind == EnemyKind.FireCart;
            if (_mechShieldLv >= 5 && isFlyOrRanged) dmg *= 0.85f;
            // 钢板护村墙被动格挡：概率完全免伤
            if (_mechShieldLv > 0 && _rng.Chance(Meta.MechShieldBlockChance(_mechShieldLv)))
            {
                Events.Add(new BattleEvent { Type = Ev.WallHit, Pos = pos, Value = 0 });
                Events.Add(new BattleEvent { Type = Ev.CastleMech, Slot = Meta.MechShield, Value = _mechShieldLv, Pos = pos, Radius = 0f });
                return;
            }
            // 披风词条「防线反伤」：对近战攻城敌军造成固定反伤
            if (Lo.WallReflectPct > 0f && attacker != null && !attacker.Dead)
                Deal(attacker, Lo.Atk * Lo.WallReflectPct, Lineup[0], false, true);

            dmg *= 1f - Lo.WallResist;
            if (WallShield > 0f)
            {
                float absorb = Math.Min(WallShield, dmg);
                WallShield -= absorb;
                dmg -= absorb;
                if (dmg <= 0.01f)
                {
                    Events.Add(new BattleEvent { Type = Ev.WallHit, Pos = pos, Value = 0 });
                    return;
                }
            }
            Wall -= dmg;
            Events.Add(new BattleEvent { Type = Ev.WallHit, Pos = pos, Value = (int)dmg });
            if (Wall > 0 && WallMax > 0)
            {
                int step = Math.Min(9, (int)((WallMax - Wall) / (WallMax * 0.10f)));
                while (_wallDropStep < step)
                {
                    _wallDropStep++;
                    TriggerWallDropSig();
                }
            }
            // 披风特技「罡风护主」：首次跌破半血震慑全屏 + 附加护盾
            if (!Rallied && Lo.FlagStun > 0 && Wall > 0 && Wall < WallMax * 0.5f) Rally();
            // 钢板护村墙保命：首次跌破 30% 血量触发 3 秒无敌回血
            if (_mechShieldLv > 0 && !_mechShieldInvUsed && Wall > 0 && Wall < WallMax * 0.30f)
            {
                _mechShieldInvUsed = true;
                _mechShieldInvT = 3.0f;
                Events.Add(new BattleEvent { Type = Ev.CastleMech, Slot = Meta.MechShield, Value = _mechShieldLv, Pos = new V2(0, Layout.WallRowY), Radius = 3.0f });
            }
        }

        /// <summary>10 级绝技「防线反击」（鲁智深大闹五台山 / 李逵黑旋风）：寨墙每损失 10% 生命，全场同名乡亲立刻怒吼反击！</summary>
        void TriggerWallDropSig()
        {
            foreach (var s in Slots)
            {
                var u = s.Unit;
                if (u == null || u.Stun > 0 || !HasSig(u.Hero)) continue;
                var kit = HeroKits.Of(u.Hero);
                if (kit.Sig != SigKind.WallDrop) continue;
                var target = PickTarget(u.Def, s.Pos, -1, u.Star);
                if (target == null) continue;
                Emit(Ev.Sig, s.Pos, s.Index, _wallDropStep, u.Hero);
                Fire(s, u, target, AtkPower(u.Hero, u.Star) * kit.SigV);
            }
        }

        public bool Rallied;

        void Rally()
        {
            Rallied = true;
            foreach (var e in Enemies)
                if (!e.Dead && !e.Escaped) e.Stun = Math.Max(e.Stun, e.Def.IsBoss ? Lo.FlagStun * 0.35f : Lo.FlagStun);
            if (Lo.CloakShieldPct > 0f && WallMax > 0f)
            {
                float add = WallMax * Lo.CloakShieldPct;
                WallShield += add;
                WallShieldMax = Math.Max(WallShieldMax, WallShield);
            }
            Events.Add(new BattleEvent { Type = Ev.Rally, Pos = new V2(0, Layout.WallRowY), Radius = Lo.FlagStun });
        }

        void HealWall(float amount, V2 pos, HeroId h)
        {
            if (amount <= 0 || Wall >= WallMax) return;
            float add = Math.Min(WallMax - Wall, amount);
            Wall += add;
            Emit(Ev.Heal, pos, -1, (int)Math.Ceiling(add), h);
        }

        /// <summary>兵挤兵：轻推开，免得几十个叠成一坨。飞的不跟地上的挤。</summary>
        void Separate(float dt)
        {
            int n = Enemies.Count;
            for (int i = 0; i < n; i++)
            {
                var a = Enemies[i];
                for (int j = i + 1; j < n; j++)
                {
                    var b = Enemies[j];
                    if (a.Def.Flying != b.Def.Flying) continue;
                    float dx = b.Pos.X - a.Pos.X, dy = b.Pos.Y - a.Pos.Y;
                    float r = (a.Def.Size + b.Def.Size) * 0.27f;
                    float d2 = dx * dx + dy * dy;
                    if (d2 >= r * r || d2 < 1e-6f) continue;
                    float d = (float)Math.Sqrt(d2);
                    float push = (r - d) * 0.5f * Math.Min(1f, dt * 8f);
                    float nx = dx / d, ny = dy / d;
                    float wa = a.Big && !b.Big ? 0f : (a.Big ? 0.15f : 1f);
                    float wb = b.Big && !a.Big ? 0f : (b.Big ? 0.15f : 1f);
                    a.Pos.X -= nx * push * wa;
                    b.Pos.X += nx * push * wb;
                    if (!a.Attacking) a.Pos.Y -= ny * push * wa * 0.5f;
                    if (!b.Attacking) b.Pos.Y += ny * push * wb * 0.5f;
                }
                float am = Layout.RoadMaxX(a.Pos.Y, a.Def.Size);
                a.Pos.X = M.Clamp(a.Pos.X, -am, am);
            }
        }

        // ---------------- 乡亲数值 ----------------

        /// <summary>局外 1 星基础攻击（6 大独立乘区：攻击区 × 乡亲职业区 × 全局底座终伤 × 玩法特效区 × 局内选卡图腾 × 羁绊/光环）。</summary>
        public float HeroDmgMul(HeroId h)
        {
            var d = Defs.Hero(h);
            float avatarDmg = Lo.LordSkin == 1 ? AvatarStacks * 0.04f : Lo.LordSkin == 3 ? AvatarStacks * 0.05f : Lo.LordSkin == 4 ? AvatarStacks * 0.06f : 0f;
            float baseGlobal = Lo.DmgMul
                + Math.Min(5, LordCastStacks) * Lo.LordCastDmgStack
                + avatarDmg
                + (_drumMergeT > 0f ? 0.15f : 0f)
                + (_mechFlagT > 0f && _mechFlagLv >= 10 ? 0.20f : 0f);
            float modeMul = Lo.ModeDmgMul + _mainStageDmg;
            float perkMul = 1f + Math.Min(15, PickedPerks) * Lo.PerkDmgStack;
            float m = Lo.Atk * Lo.HeroDmg[(int)h] * Lo.RoleDmg[(int)d.Kind] * baseGlobal * modeMul * perkMul;
            if (InLineup(h)) m *= 1f + _roleSynergy + _bondRoleDmg[(int)d.Kind];
            m *= Math.Max(0.3f, 1f + Stat(h, Eff.Dmg)) * (1f + DmgAura);
            if (_awakened[(int)h]) m *= 1f + Defs.AwakenDmgBonus;
            if (Stage.BuffRole.HasValue && d.Kind == Stage.BuffRole.Value) m *= 1f + Stage.BuffPct;
            if (Stage.Affix != null)
            {
                if (d.Kind == Role.Archer && Stage.Affix.ArcherDmgAdd > 0f) m *= 1f + Stage.Affix.ArcherDmgAdd;
                if (d.Kind == Role.Bomber && Stage.Affix.BomberDmgAdd > 0f) m *= 1f + Stage.Affix.BomberDmgAdd;
            }
            if (ForgeT > 0) m *= 1f + ForgeV;
            if (ScriptedTutorial) m *= 1.12f;
            return m;
        }

        /// <summary>乡亲攻击：伤害倍率 × 星级 × 等级带来的技能伤害（含 Lv.45 星穹终焉 3★/4★ 终伤 +22%）。</summary>
        public float HeroAtk(HeroId h, int star)
        {
            float m = HeroDmgMul(h) * Defs.StarMul[star - 1] * Lo.SkillPow[(int)h];
            if (star >= 3 && Lo.HeroBreak45 != null && Lo.HeroBreak45[(int)h]) m *= 1.22f;
            return m;
        }

        public float AtkPower(HeroId h, int star) => Defs.Hero(h).Coef * HeroAtk(h, star);

        /// <summary>某个具体格子上的乡亲面板攻击（含最高星「最强一击」与「众星捧月」共鸣加成）。</summary>
        public float SlotHeroAtk(Slot s)
        {
            if (s?.Unit == null) return 0f;
            var h = s.Unit.Hero;
            float a = HeroAtk(h, s.Unit.Star);
            if (HasSig(h))
            {
                var kit = HeroKits.Of(h);
                if (kit.Sig == SigKind.StarSum)
                    a *= 1f + Math.Min(kit.SigN, HeroStarsOnField(h)) * kit.SigV;
                else if (kit.Sig == SigKind.TopStar && SlotOf(h) == s)
                    a *= 1f + kit.SigV;
            }
            if (SlotOf(h) == s)
            {
                float top = Stat(h, Eff.Top);
                if (top > 0) a *= 1f + top;
                float res = Stat(h, Eff.Resonance);
                if (res > 0) a *= 1f + res * RoleUnitsOnField(s.Unit.Def.Kind);
            }
            return a;
        }

        /// <summary>某位乡亲本局已积累的专属常规词条层数（驱动大招动态继承增伤，上限计 8 层）。</summary>
        public int HeroPerkStacks(HeroId h)
        {
            int n = 0;
            foreach (var kv in Perks)
            {
                if (kv.Value <= 0) continue;
                var q = Defs.Perk(kv.Key);
                if (q != null && q.Hero == h && !q.Star && !q.Ult && !q.Finisher) n += kv.Value;
            }
            return Math.Min(8, n);
        }

        public int HeroUnitsOnField(HeroId h)
        {
            int n = 0;
            foreach (var s in Slots) if (s.Unit != null && s.Unit.Hero == h) n++;
            return n;
        }

        /// <summary>大招威力 = 乡亲攻击 × 大招强化 × 本乡亲已选词条层数动态继承（默认每层 +12%）；CastUlt 里再乘 UltCoef。</summary>
        public float UltPower(HeroId h, int star)
        {
            float p = HeroAtk(h, star) * (1f + Stat(h, Eff.UltPow)) * (1f + Balance.Current.Combat.UltPerkStackBonus * HeroPerkStacks(h));
            if (HasSig(h) && HeroKits.Of(h).Sig == SigKind.StarSum)
                p *= 1f + Math.Min(HeroKits.Of(h).SigN, HeroStarsOnField(h)) * HeroKits.Of(h).SigV;
            return p;
        }

        /// <summary>技能冷却：职业决定基数（射手两秒、法师十几秒），等级和辅助的冷却强化再减。</summary>
        public float SkillCd(HeroId h)
        {
            var d = Defs.Hero(h);
            float cd = d.Interval * Lo.SkillCd[(int)h];
            if (d.Kind == Role.Support) cd *= 1f - Math.Min(0.6f, Stat(h, Eff.UltCd));
            return cd;
        }

        /// <summary>辅助技能的效果倍率。</summary>
        public float BuffBoost(HeroId h) => Lo.SkillPow[(int)h] * (1f + Stat(h, Eff.UltPow)) * (_awakened[(int)h] ? 1f + Defs.AwakenAuraBonus : 1f);

        public float HeroSpeedMul(HeroId h)
        {
            float m = Lo.AllSpeed * Lo.HeroSpeed[(int)h] * Math.Max(0.3f, 1f + Stat(h, Eff.Speed)) * (1f + Aura) * (HasteT > 0 ? HasteMul : 1f) * (_awakened[(int)h] ? 1f + Defs.AwakenSpeedBonus : 1f);
            if (Lo.LordSkin == 2 && AvatarStacks > 0) m *= 1f + AvatarStacks * 0.03f;
            if (Lo.LordSkin == 4 && AvatarStacks > 0) m *= 1f + AvatarStacks * 0.025f;
            if (Stage.Affix != null && Stage.Affix.AllSpeedAdd > 0f) m *= 1f + Stage.Affix.AllSpeedAdd;
            if (_mechFlagT > 0f) m *= 1f + _mechFlagSpd;
            if (_ultHaste[(int)h] > 0) m *= h == HeroId.YanQing ? 1.45f : 1.35f;
            if (h == HeroId.WuSong && _nearWallEnemy && HasSig(h)) m *= 1f + HeroKits.Of(h).SigV;
            if (BoonHasteT > 0f) m *= 1.30f;
            return m;
        }

        /// <summary>棋盘空间联动：智多星吴用左右相邻格的乡亲额外获得 +16% 攻击速度。</summary>
        public float AdjSpeedMul(Slot s)
        {
            if (s?.Unit == null) return 1f;
            foreach (var o in Slots)
            {
                if (o == s || o.Unit == null || o.Unit.Stun > 0 || o.Unit.Hero != HeroId.WuYong) continue;
                if (Math.Abs(o.Pos.Y - s.Pos.Y) < 0.45f && Math.Abs(o.Pos.X - s.Pos.X) <= Layout.SlotGap * 1.15f)
                    return 1f + HeroKits.Of(HeroId.WuYong).TraitV;
            }
            return 1f;
        }

        public float HeroRange(HeroId h) => Defs.Hero(h).Range + Stat(h, Eff.Range);

        public float ComboCritBonus => ComboFrenzyT <= 0f ? 0f : ComboTier >= 4 ? 0.15f : ComboTier == 3 ? 0.10f : ComboTier == 2 ? 0.06f : 0f;

        public float CritRate(HeroId h) => Math.Min(0.85f, Lo.Crit + _bondCrit + Stat(h, Eff.Crit) + (_mechFlagT > 0f ? _mechFlagCrit : 0f) + ComboCritBonus);

        public float UltCd(HeroId h)
        {
            float cd = Defs.Hero(h).UltCd * Lo.UltCd * (Lo.Lv[(int)h] >= 25 ? 0.85f : 1f) * (1f - Math.Min(0.6f, Stat(h, Eff.UltCd)));
            if (Lo.HeroBreak45 != null && Lo.HeroBreak45[(int)h])
            {
                var best = SlotOf(h);
                if (best?.Unit != null && best.Unit.Star >= 3) cd *= 0.85f;
            }
            return cd;
        }

        float HeroCritMul(HeroId h)
        {
            float c = Lo.CritDmg;
            if (Stage.Affix != null && Stage.Affix.CritDmgAdd > 0f) c += Stage.Affix.CritDmgAdd;
            if (Lo.HeroBreak35 != null && Lo.HeroBreak35[(int)h]) c += 0.25f;
            return c;
        }

        /// <summary>控制效果：(时长, 几率)。自带必控（套索、渔网）的强化加时长，其余加几率。</summary>
        public (float dur, float chance) StunOf(HeroId h)
        {
            var d = Defs.Hero(h);
            float add = Stat(h, Eff.Stun);
            if (d.Stun > 0 && d.StunChance <= 0) return (d.Stun + add, 1f);
            float chance = d.StunChance + add;
            return (d.Stun > 0 ? d.Stun : 0.8f, Math.Min(1f, chance));
        }

        public float SlowOf(HeroId h)
        {
            float s = Defs.Hero(h).Slow + Stat(h, Eff.Slow);
            var kit = HeroKits.Of(h);
            if (kit.Trait == TraitKind.SplashSlow) s += kit.TraitV;
            return s;
        }
        public float AreaOf(HeroId h)
        {
            float a = 1f + Stat(h, Eff.Area);
            if (h == HeroId.LuZhiShen && HasLv20(h) && Wall < WallMax * 0.6f) a += 0.30f;
            if (h == HeroId.LiKui && HasLv20(h) && _nearWallEnemy) a += 0.30f;
            if (h == HeroId.KongLiang && HasLv20(h) && HeroUnitsOnField(h) >= 4) a += 0.25f;
            if (h == HeroId.WeiDingguo && HasLv20(h)) a += 0.25f;
            return a;
        }
        public int CountOf(HeroId h)
        {
            int c = Defs.Hero(h).Count + (int)Stat(h, Eff.Count);
            var kit = HeroKits.Of(h);
            if (kit.Sig == SigKind.CountGE && HasSig(h) && (h == HeroId.YanQing || h == HeroId.KongLiang) && HeroUnitsOnField(h) >= kit.SigN)
                c++;
            return c;
        }
        public int ChainOf(HeroId h)
        {
            int c = Defs.Hero(h).Chain + (int)Stat(h, Eff.Chain);
            if (h == HeroId.GongSun && Stat(h, Eff.Conduct) >= 0.8f) c += 2;
            else if (h == HeroId.MaLing && Stat(h, Eff.Conduct) >= 0.8f) c += 1;
            var kit = HeroKits.Of(h);
            if (kit.Sig == SigKind.CountGE && HasSig(h) && h == HeroId.HuaRong && HeroUnitsOnField(h) >= kit.SigN)
                c++;
            if (h == HeroId.HuaRong && HasLv20(h) && HeroUnitsOnField(h) >= 4)
                c++;
            return c;
        }

        Enemy PickSnipeTarget(Enemy fallback)
        {
            if (FocusEnemyId > 0)
            {
                var fe = Find(FocusEnemyId);
                if (fe != null && !fe.Dead && !fe.Diving && fe.Pos.Y <= Layout.EngageY) return fe;
            }
            Enemy best = null;
            float bestScore = float.MaxValue;
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Diving || e.Pos.Y > Layout.EngageY) continue;
                float score = e.Pos.Y;
                if (e.Def.Flying) score -= 12f;
                else if (e.Big || e.Def.Kind == EnemyKind.Porter) score -= 9f;
                if (score < bestScore) { bestScore = score; best = e; }
            }
            return best ?? fallback;
        }

        Enemy PickTarget(HeroDef def, V2 from, int skip = -1, int star = 1)
        {
            if (FocusEnemyId > 0)
            {
                var fe = Find(FocusEnemyId);
                if (fe == null || fe.Dead || fe.Escaped) FocusEnemyId = -1;
            }
            bool melee = def.Melee;
            float maxY = melee ? Layout.StopY + HeroRange(def.Id) : 99f;
            Enemy best = null;
            float bestScore = float.MaxValue;
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Diving || e.Id == skip || e.Pos.Y > maxY || e.Pos.Y > Layout.EngageY) continue;
                if (melee && e.Def.Flying) continue;
                float score = e.Pos.Y + Math.Abs(e.Pos.X - from.X) * 0.25f;
                // 玩家手动集火目标拥有最高优先级；其次优先清掉正在啃墙或踏入墙根警戒线的小怪（根治远端精英吸走火力漏近怪痛点）
                if (e.Id == FocusEnemyId) score -= 25f;
                else if (!e.Big && (e.Attacking || e.Pos.Y <= Layout.StopY + 1.15f)) score -= 7.2f;
                else if (e.Big || e.Def.Kind == EnemyKind.Porter) score -= 6f;
                if (def.Shot == ShotKind.Lasso && e.Big) score -= 4f;
                if (score < bestScore) { bestScore = score; best = e; }
            }
            return best;
        }

        /// <summary>吴用法球的起手凝珠时长与飞行时长（表现层照这个飞，落地时刻和生效时刻一致）。</summary>
        public const float BlessWindup = 0.36f;
        public static float BlessTravel(float dist) => Math.Clamp(0.95f + dist * 0.06f, 0.98f, 1.30f);
        public static float BlessArrive(V2 from, V2 to)
        {
            float dx = to.X - from.X, dy = to.Y - from.Y;
            return BlessWindup + BlessTravel((float)Math.Sqrt(dx * dx + dy * dy));
        }

        void UpdateUnits(float dt)
        {
            foreach (var s in Slots)
            {
                var u = s.Unit;
                if (u == null) continue;
                if (u.Stun > 0) { u.Stun -= dt; continue; }
                var def = u.Def;
                if (u.BlessWait > 0 && (u.BlessWait -= dt) <= 0 && u.BlessN > 0) u.Cd /= u.BlessMul;
                float spd = HeroSpeedMul(u.Hero) * AdjSpeedMul(s) * Defs.StarSpeed[u.Star - 1] * (1f + ChargeAura);
                u.Cd -= dt * spd;
                if (u.Cd > 0) continue;
                if (def.Buff.HasValue)
                {
                    u.Cd = Enemies.Count > 0 && CastBuff(s, u) ? SkillCd(u.Hero) * (1f - StarTraits.Fx(def, u.Star).Cd) : 0.5f;
                    continue;
                }
                if (Channeling(u)) { u.Cd = 0.1f; continue; }
                var target = PickTarget(def, s.Pos, -1, u.Star);
                if (target == null) { u.Cd = 0.1f; continue; }
                float baseCd = SkillCd(u.Hero) * (1f - StarTraits.Fx(def, u.Star).Cd);
                float dmg = SlotHeroAtk(s) * def.Coef;
                if (u.Burst) { dmg *= 2.2f; u.Burst = false; }
                if (u.BlessN > 0 && u.BlessWait <= 0)
                {
                    baseCd /= u.BlessMul;
                    if (--u.BlessN == 0) u.BlessMul = 1f;
                }
                // 最短真实出手间隔护栏（0.55s）：防止极端叠攻速把普攻动画压成鬼畜抽搐，超出保底的溢出攻速 1:1 无损折算进单发伤害！
                if (def.Chan <= 0f && spd > 0.01f)
                {
                    float realInterval = baseCd / spd;
                    if (realInterval < Defs.MinAtkInterval)
                    {
                        dmg *= Defs.MinAtkInterval / Math.Max(0.05f, realInterval);
                        baseCd = Defs.MinAtkInterval * spd;
                    }
                }
                u.Cd = baseCd;
                float scale = u.Star >= 4 ? 1.32f : u.Star == 3 ? 1.18f : u.Star == 2 ? 1.08f : 1f;
                if (SlotOf(u.Hero) == s)
                {
                    if (Stat(u.Hero, Eff.Top) > 0) scale *= 1.2f;
                    if (Stat(u.Hero, Eff.Resonance) > 0 && RoleUnitsOnField(def.Kind) > 0) scale = Math.Max(scale, 1.18f);
                }
                var kit = HeroKits.Of(u.Hero);
                float extraCrit = StarTraits.Fx(def, u.Star).Crit;
                // 个人特性：首目标暴击加成（第 1 轮后或非纯白板检验局自然发挥）与第 N 轮暴击加成
                if (kit.Trait == TraitKind.FirstPierceCrit && u.Casts >= 1) extraCrit += kit.TraitV;
                if (kit.Trait == TraitKind.NthShotCrit && kit.TraitN > 0 && (u.Casts + 1) % kit.TraitN == 0) extraCrit += kit.TraitV;
                if (HasSig(u.Hero))
                {
                    if (kit.Sig == SigKind.TopStar && SlotOf(u.Hero) == s && u.Hero == HeroId.LuJunyi) extraCrit += kit.SigV2;
                    if (kit.Sig == SigKind.NearRage && _nearWallEnemy && u.Hero == HeroId.ShiXiu) extraCrit += kit.SigV;
                    if (u.Hero == HeroId.WuSong && _nearWallEnemy && HasLv20(u.Hero)) extraCrit += 0.20f;
                }
                float surge = Stat(u.Hero, Eff.Surge);
                _sureCrit = false;
                if (surge > 0 && _rng.Chance(surge))
                {
                    dmg *= Defs.SurgeDmg;
                    scale *= 1.6f;
                    _sureCrit = Lo.Lv[(int)u.Hero] >= Meta.SurgePlusLv;
                    Emit(Ev.Surge, s.Pos, s.Index, 0, u.Hero);
                }
                int n0 = Shots.Count, c0 = Channels.Count;
                _critAdd = extraCrit;
                Fire(s, u, target, dmg);
                _critAdd = 0f;
                for (int i = n0; i < Shots.Count; i++) Grow(Shots[i], scale);
                for (int i = c0; i < Channels.Count; i++) { Channels[i].Scale = scale; Channels[i].Sure = _sureCrit; }
                _sureCrit = false;
            }
        }

        static void Grow(Shot sh, float scale)
        {
            if (scale <= 1f) return;
            sh.Scale = scale;
            sh.Radius *= 1f + (scale - 1f) * 0.6f;
        }

        bool Channeling(Unit u)
        {
            foreach (var c in Channels) if (c.Unit == u) return true;
            return false;
        }

        void UpdateChannels(float dt)
        {
            for (int i = Channels.Count - 1; i >= 0; i--)
            {
                var c = Channels[i];
                var s = Slots[c.Slot];
                if (s.Unit != c.Unit || c.Unit.Stun > 0 || c.Ticks <= 0) { Channels.RemoveAt(i); continue; }
                c.Next -= dt;
                if (c.Next > 0) continue;
                c.Next += c.Every;
                c.Ticks--;
                int n0 = Shots.Count;
                _sureCrit = c.Sure;
                ChannelTick(s, c);
                _sureCrit = false;
                for (int k = n0; k < Shots.Count; k++) Grow(Shots[k], c.Scale);
            }
        }

        /// <summary>法师持续施法的一跳：射线贯穿一条线、天雷随机劈前排、旋风原地绞、金砖砸目标。</summary>
        void ChannelTick(Slot s, Channel c)
        {
            var d = c.Unit.Def;
            var h = c.Unit.Hero;
            var t = Find(c.Target);
            if (t == null || t.Pos.Y > Layout.EngageY)
            {
                t = PickTarget(d, s.Pos);
                if (t == null) { c.Ticks = 0; return; }
                c.Target = t.Id;
            }
            float v = c.Damage;
            bool crit = RollCrit(h, ref v);
            var fx = StarTraits.Fx(d, c.Unit.Star);
            var (stun, chance) = WithStar(StunOf(h), fx);
            float slow = SlowOf(h);
            float r = d.Radius * AreaOf(h) * (1f + fx.Area);
            switch (d.Shot)
            {
                case ShotKind.Beam:
                {
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Beam, Hero = h, From = s.Pos, To = t.Pos, TargetId = t.Id, Dur = c.Every + 0.04f,
                        Damage = v, Radius = r, Crit = crit, Slow = slow, Stun = chance > 0 ? stun : 0, StunChance = chance,
                    });
                    int refN = (int)Math.Round(Stat(h, Eff.Refract));
                    if (refN > 0)
                    {
                        var subTargets = Around(t.Pos, 2.85f, t.Id, refN);
                        foreach (var sub in subTargets)
                        {
                            Shots.Add(new Shot
                            {
                                Id = _nextId++, Kind = ShotKind.Beam, Hero = h, From = t.Pos, To = sub.Pos, TargetId = sub.Id, Dur = c.Every + 0.04f,
                                Damage = v * 0.62f, Radius = r * 0.78f, Crit = false, Slow = slow, PiercedCount = 1,
                            });
                        }
                    }
                    break;
                }
                case ShotKind.Lightning:
                {
                    var front = FrontTargets();
                    var p = front.Count > 0 ? front[_rng.Int(Math.Min(front.Count, 10))] : t;
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Lightning, Hero = h, From = p.Pos + new V2(0, 6), To = p.Pos, TargetId = p.Id,
                        Dur = ShotDur(ShotKind.Lightning, 0f) * 0.75f, Damage = v, Radius = r, Pierce = 1 + ChainOf(h) + fx.Pierce, Crit = crit, Slow = slow,
                        Stun = chance > 0 ? stun : 0, StunChance = chance, Hit = new List<int>(),
                    });
                    break;
                }
                case ShotKind.Wind:
                {
                    int stormLv = Stat(h, Eff.Burn) > 1.2f ? 2 : (Stat(h, Eff.Burn) > 0.5f ? 1 : 0);
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Wind, Hero = h, From = t.Pos + new V2(0, 0.3f), To = t.Pos, TargetId = t.Id,
                        Dur = c.Every, Damage = v, Radius = r, Slow = slow, Crit = crit, Stun = chance > 0 ? stun : 0, StunChance = chance,
                        PiercedCount = stormLv,
                    });
                    break;
                }
                default:
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Stone, Hero = h, From = s.Pos, To = t.Pos, TargetId = t.Id,
                        Dur = ShotDur(ShotKind.Stone, V2.Dist(s.Pos, t.Pos), d.Kind == Role.Mage), Damage = v, Radius = r, Pierce = ChainOf(h) + fx.Pierce,
                        Stun = chance > 0 ? stun : 0, StunChance = chance, Crit = crit, Hit = new List<int>(),
                    });
                    break;
            }
        }

        /// <summary>升星的定身几率叠到强化给的上面：时长取大，几率相加。</summary>
        static (float, float) WithStar((float stun, float chance) b, StarFx fx)
        {
            if (fx.StunP <= 0) return b;
            return (Math.Max(b.stun, fx.Stun), Math.Min(1f, b.chance + fx.StunP));
        }

        /// <summary>辅助技能：不打伤害，给队友加成（随扩格词条增加加持目标/续效，随军师破阵同步给强敌挂易伤）。</summary>
        bool CastBuff(Slot from, Unit u)
        {
            var d = u.Def;
            var h = u.Hero;
            float boost = BuffBoost(h) * (1f + StarTraits.Fx(d, u.Star).Buff);
            int extra = Math.Max(0, (int)Math.Round(Stat(h, Eff.Count)));
            float svuln = Stat(h, Eff.Vuln);
            switch (d.Buff.Value)
            {
                case UltKind.Bless:
                {
                    var pool = new List<Slot>();
                    foreach (var s in Slots)
                        if (s.Unit != null && s.Unit.Def.Carry && s.Unit.BlessN == 0) pool.Add(s);
                    if (pool.Count == 0)
                    {
                        foreach (var s in Slots)
                            if (s.Unit != null && s.Unit.Def.Carry) pool.Add(s);
                    }
                    if (pool.Count == 0) return false;
                    u.Casts++;
                    Events.Add(new BattleEvent { Type = Ev.Buff, Slot = from.Index, Hero = h, Pos = from.Pos, EnemyId = -1 });
                    int n = (u.Star >= 3 ? 2 : 1) + extra;
                    for (int i = 0; i < n && pool.Count > 0; i++)
                    {
                        int k = _rng.Int(pool.Count);
                        var s = pool[k];
                        pool.RemoveAt(k);
                        s.Unit.BlessN = 2 + u.Star;
                        s.Unit.BlessMul = 1f + d.BuffV * boost;
                        s.Unit.BlessWait = BlessArrive(from.Pos, s.Pos);
                        Events.Add(new BattleEvent { Type = Ev.Buff, Slot = from.Index, Hero = h, Pos = s.Pos, EnemyId = s.Index, Value = s.Unit.BlessN });
                    }
                    ApplySupportVuln(from, h, svuln);
                    return true;
                }
                case UltKind.Rush:
                {
                    float k = Math.Min(0.8f, (d.BuffV + 0.1f * (u.Star - 1)) * boost);
                    Slot topCarry = null;
                    int topStar = 0;
                    foreach (var s in Slots)
                        if (s.Unit != null && s.Unit != u)
                        {
                            s.Unit.Cd *= 1f - k;
                            if (s.Unit.Def.Carry && s.Unit.Star > topStar) { topStar = s.Unit.Star; topCarry = s; }
                        }
                    if (extra > 0 && topCarry?.Unit != null)
                        topCarry.Unit.Cd *= Math.Max(0.25f, 1f - 0.18f * extra);
                    foreach (var x in Lineup)
                        if (x != h) UltTimer[(int)x] *= 1f - k;
                    break;
                }
                case UltKind.Mend:
                    if (Wall > WallMax * 0.85f && !AnyStunned() && extra <= 0 && svuln <= 0f) return false;
                    var mendKit = HeroKits.Of(h);
                    float mendPct = d.BuffV * u.Star + (mendKit.Trait == TraitKind.CleanseWall ? mendKit.TraitV : 0.02f);
                    if (HasLv20(h) && Wall < WallMax * 0.4f) mendPct *= 1.4f;
                    HealWall(WallMax * mendPct * (1f + Stat(h, Eff.Aura)) * boost, from.Pos, h);
                    foreach (var s in Slots) if (s.Unit != null) s.Unit.Stun = 0;
                    if (extra > 0)
                    {
                        var carries = new List<Slot>();
                        foreach (var s in Slots) if (s.Unit != null && s.Unit.Def.Carry) carries.Add(s);
                        carries.Sort((a, b) => b.Unit.Star.CompareTo(a.Unit.Star));
                        for (int i = 0; i < extra && i < carries.Count; i++)
                        {
                            var cs = carries[i];
                            cs.Unit.BlessN = Math.Max(cs.Unit.BlessN, 2);
                            cs.Unit.BlessMul = Math.Max(cs.Unit.BlessMul, 1.45f);
                            Events.Add(new BattleEvent { Type = Ev.Buff, Slot = from.Index, Hero = h, Pos = cs.Pos, EnemyId = cs.Index, Value = cs.Unit.BlessN });
                        }
                    }
                    break;
                case UltKind.Forge:
                    ForgeT = (HasLv20(h) ? 11f : 8f) + extra * 2.5f;
                    ForgeV = d.BuffV * (0.9f + 0.1f * u.Star) * boost;
                    break;
                case UltKind.Steal:
                {
                    int coin = (int)Math.Round((28 + 12 * u.Star + Wave * 5) * boost);
                    Coins += coin;
                    Emit(Ev.Coin, from.Pos, from.Index, coin, h);
                    MarkStrongestEnemies(from, h, 1 + extra, Math.Max(0.25f, svuln));
                    break;
                }
                case UltKind.Interest:
                {
                    int cap = 260 + (int)HeroKits.Of(h).TraitV;
                    int coin = M.Clamp((int)Math.Round(Coins * d.BuffV * boost), 45, cap);
                    Coins += coin;
                    HasteT = Math.Max(HasteT, (HasLv20(h) ? 7f : 5f) + extra * 2.5f);
                    HasteMul = Math.Max(HasteMul, 1.25f);
                    Emit(Ev.Coin, from.Pos, from.Index, coin, h);
                    break;
                }
            }
            u.Casts++;
            Events.Add(new BattleEvent { Type = Ev.Buff, Slot = from.Index, Hero = h, Pos = from.Pos, EnemyId = -1 });
            if (d.Buff.Value != UltKind.Steal) ApplySupportVuln(from, h, svuln);
            return true;
        }

        void ApplySupportVuln(Slot from, HeroId h, float svuln)
        {
            if (svuln <= 0f) return;
            MarkStrongestEnemies(from, h, svuln >= 0.45f ? 2 : 1, svuln);
        }

        void MarkStrongestEnemies(Slot from, HeroId h, int count, float vulnVal)
        {
            var cands = new List<Enemy>();
            foreach (var e in Enemies)
                if (!e.Dead && !e.Diving && e.Pos.Y <= Layout.EngageY) cands.Add(e);
            cands.Sort((a, b) => b.Hp.CompareTo(a.Hp));
            for (int i = 0; i < count && i < cands.Count; i++)
            {
                var mark = cands[i];
                mark.Vuln = mark.VulnT > 0 ? Math.Max(mark.Vuln, vulnVal) : vulnVal;
                mark.VulnT = Math.Max(mark.VulnT, Defs.VulnDur);
                Events.Add(new BattleEvent { Type = Ev.Buff, Slot = from.Index, Hero = h, Pos = mark.Pos, EnemyId = -2, Value = mark.Id });
            }
        }

        bool _sureCrit;
        float _critAdd;

        bool RollCrit(HeroId h, ref float dmg)
        {
            if (!_sureCrit && !_rng.Chance(CritRate(h) + _critAdd)) return false;
            dmg *= Lo.CritDmg;
            return true;
        }

        void Fire(Slot s, Unit u, Enemy target, float dmg)
        {
            var d = u.Def;
            var h = u.Hero;
            u.Casts++;
            Events.Add(new BattleEvent { Type = Ev.Fire, Slot = s.Index, Hero = h, Pos = target.Pos });
            int extra = CountOf(h) - d.Count;
            var kit = HeroKits.Of(h);
            bool everyBeat = false;
            if (HasSig(h) && kit.Sig == SigKind.EveryNCast)
            {
                int step = h == HeroId.LingZhen && HasLv20(h) ? 2 : Math.Max(2, kit.SigN);
                if (u.Casts % step == 0)
                {
                    everyBeat = true;
                    Emit(Ev.Sig, s.Pos, s.Index, u.Casts, h);
                }
            }
            var fx = StarTraits.Fx(d, u.Star);
            if (d.Chan > 0)
            {
                float chan = d.Chan + Defs.ChanPerCount * extra + fx.Chan + (_awakened[(int)h] ? (Lo.Lv[(int)h] >= 25 ? 1.6f : 1.0f) : 0f);
                Channels.Add(new Channel
                {
                    Unit = u, Slot = s.Index, Target = target.Id, Every = d.Tick, Damage = dmg,
                    Ticks = Math.Max(1, (int)Math.Round(chan / d.Tick)),
                });
                return;
            }
            int shots = Defs.ShotsAt(d, u.Star);
            if (shots < d.Count) dmg *= (float)Math.Pow((float)d.Count / shots, 0.75f);
            int count = shots + extra + fx.Shots;
            float each = dmg;
            float area = AreaOf(h) * (1f + fx.Area);
            int chain = ChainOf(h) + fx.Pierce;
            var (stun, chance) = WithStar(StunOf(h), fx);
            if (everyBeat)
            {
                if (h == HeroId.LingZhen) { each *= kit.SigV; area *= 1f + kit.SigV2; if (HasLv20(h)) { stun = Math.Max(stun, 0.5f); chance = 1f; } }
                else if (h == HeroId.ZhangQing) { chain += Math.Max(1, (int)Math.Round(kit.SigV)); stun = Math.Max(stun, kit.SigV2); chance = 1f; }
                else if (h == HeroId.MaLing) { each *= kit.SigV; area *= 1.25f; chain += 1; stun = Math.Max(stun, kit.SigV2); chance = 1f; }
                else if (h == HeroId.XieZhen) { count += Math.Max(1, (int)Math.Round(kit.SigV)); _sureCrit = true; }
            }
            float slow = SlowOf(h);
            var used = new List<int>();
            switch (d.Shot)
            {
                case ShotKind.Arrow:
                    for (int i = 0; i < count; i++)
                    {
                        var t = i == 0 ? target : PickOther(target, used) ?? target;
                        used.Add(t.Id);
                        float v = each;
                        bool crit = RollCrit(h, ref v);
                    var shot = AddShot(ShotKind.Arrow, h, s.Pos, t, v, 0.35f, ShotDur(ShotKind.Arrow, V2.Dist(s.Pos, t.Pos)), crit);
                        shot.Pierce = chain;
                        shot.T = -i * 0.06f;
                        AimPierce(shot, s.Pos, t, chain);
                    }
                    break;
                case ShotKind.Bomb:
                case ShotKind.Fireball:
                    for (int i = 0; i < count; i++)
                    {
                        var t = i == 0 ? target : PickOther(target, used) ?? target;
                        used.Add(t.Id);
                        float v = each;
                        bool crit = RollCrit(h, ref v);
                        float dur = ShotDur(d.Shot, V2.Dist(s.Pos, t.Pos));
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = d.Shot, Hero = h, From = s.Pos, To = Lead(t, dur), Dur = dur, T = -i * 0.09f,
                            Damage = v, Radius = d.Radius * area, Crit = crit, Split = Stat(h, Eff.Split) > 0 || fx.Split, Knock = KnockOf(h, d.Knock > 0 ? d.Knock : 0.12f),
                            Stun = fx.StunP > 0 ? fx.Stun : 0, StunChance = fx.StunP,
                        });
                    }
                    break;
                case ShotKind.Lightning:
                    for (int i = 0; i < count; i++)
                    {
                        var t = i == 0 ? target : PickOther(target, used) ?? target;
                        used.Add(t.Id);
                        float v = each;
                        bool crit = RollCrit(h, ref v);
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Lightning, Hero = h, From = s.Pos, To = t.Pos, TargetId = t.Id, T = -i * 0.09f,
                            Dur = ShotDur(ShotKind.Lightning, 0f), Damage = v, Radius = d.Radius * area, Pierce = 1 + chain, Crit = crit,
                            Stun = chance > 0 ? stun : 0, StunChance = chance, Slow = slow, Hit = new List<int>(2 + chain),
                        });
                    }
                    break;
                case ShotKind.Punch:
                case ShotKind.Slam:
                    for (int i = 0; i < count; i++)
                    {
                        float v = each;
                        bool crit = RollCrit(h, ref v);
                        float dur = ShotDur(d.Shot, V2.Dist(s.Pos, target.Pos));
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = d.Shot, Hero = h, From = s.Pos, To = target.Pos, TargetId = target.Id, T = -i * 0.15f,
                            Dur = dur, Damage = v, Radius = d.Radius * area, Knock = KnockOf(h, d.Knock * (1f + 0.5f * Stat(h, Eff.Area))), Crit = crit,
                            Stun = fx.StunP > 0 ? fx.Stun : 0, StunChance = fx.StunP,
                            SpawnQiDmg = i == 0 && fx.Qi ? each * 0.65f : 0f,
                        });
                        if (i == 0 && fx.After)
                            Shots.Add(new Shot
                            {
                                Id = _nextId++, Kind = ShotKind.Slam, Hero = h, From = s.Pos, To = target.Pos, TargetId = target.Id, T = -0.45f,
                                Dur = dur, Damage = each * 0.5f, Radius = d.Radius * area * 1.35f, Scale = 1.2f,
                                Stun = fx.StunP > 0 ? fx.Stun : 0, StunChance = fx.StunP,
                            });
                    }
                    break;
                case ShotKind.Spear:
                {
                    float v = each;
                    bool crit = RollCrit(h, ref v);
                    float dur = ShotDur(ShotKind.Spear, V2.Dist(s.Pos, target.Pos));
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Spear, Hero = h, From = s.Pos, To = target.Pos, TargetId = target.Id,
                        Dur = dur, Damage = v, Radius = d.Radius * area, Crit = crit, Knock = KnockOf(h, d.Knock), Slow = slow,
                        Stun = chance > 0 ? stun : 0, StunChance = chance, Reach = fx.Reach + Stat(h, Eff.Reach),
                    });
                    if (fx.Twin)
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Spear, Hero = h, From = s.Pos, To = target.Pos, TargetId = target.Id, T = -Math.Max(0.26f, dur * 0.52f),
                            Dur = dur, Damage = each * 0.6f, Radius = d.Radius * area, Slow = slow,
                            Stun = chance > 0 ? stun : 0, StunChance = chance, Reach = fx.Reach + Stat(h, Eff.Reach),
                        });
                    break;
                }
                case ShotKind.Stone:
                    for (int i = 0; i < count; i++)
                    {
                        var t = i == 0 ? target : PickOther(target, used) ?? target;
                        used.Add(t.Id);
                        float v = each;
                        bool crit = RollCrit(h, ref v);
                        float sDur = ShotDur(ShotKind.Stone, V2.Dist(s.Pos, t.Pos), d.Kind == Role.Mage);
                        var sTo = d.Kind == Role.Mage ? Lead(t, sDur) : t.Pos;
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Stone, Hero = h, From = s.Pos, To = sTo, TargetId = t.Id, T = -i * 0.11f,
                            Dur = sDur, Damage = v, Radius = d.Radius * area, Pierce = chain,
                            Stun = chance > 0 ? stun : 0, StunChance = chance, Crit = crit, Hit = new List<int>(),
                        });
                    }
                    break;
                case ShotKind.Wind:
                {
                    float v = each;
                    bool crit = RollCrit(h, ref v);
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Wind, Hero = h, From = s.Pos, To = target.Pos, TargetId = target.Id,
                        Dur = ShotDur(ShotKind.Wind, V2.Dist(s.Pos, target.Pos)), Damage = v, Radius = d.Radius * area, Slow = slow, Crit = crit,
                        Stun = chance > 0 ? stun : 0, StunChance = chance,
                    });
                    break;
                }
                case ShotKind.Lasso:
                    for (int i = 0; i < count; i++)
                    {
                        var t = i == 0 ? target : PickOther(target, used);
                        if (t == null) break;
                        used.Add(t.Id);
                        float v = each;
                        bool crit = RollCrit(h, ref v);
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Lasso, Hero = h, From = s.Pos, To = t.Pos, TargetId = t.Id, T = -i * 0.09f,
                            Dur = ShotDur(ShotKind.Lasso, V2.Dist(s.Pos, t.Pos)), Damage = v, Radius = Math.Max(0.85f, d.Radius * area),
                            Stun = stun + fx.Stun, StunChance = 1f, Crit = crit, Knock = fx.Pull, PiercedCount = fx.Area > 0 ? 1 : 0,
                        });
                    }
                    break;
            }
            if (_awakened[(int)h] && u.Casts % 3 == 0) FireAwakenVolley(s, u, target, each, area, chain);
        }

        /// <summary>三合一合成奥义真实弹道蜕变：每第 3 轮普攻额外迸发一轮流派终极弹幕（流星火雨/贯穿剑气/万箭齐发/连环天雷）。</summary>
        void FireAwakenVolley(Slot s, Unit u, Enemy target, float each, float area, int chain)
        {
            var d = u.Def;
            var h = u.Hero;
            float mul = Lo.Lv[(int)h] >= 25 ? 1.35f : 1f;
            var front = FrontTargets();
            switch (d.Shot)
            {
                case ShotKind.Bomb:
                case ShotKind.Fireball:
                    for (int k = 0; k < 4; k++)
                    {
                        var t = front.Count > 0 ? front[_rng.Int(Math.Min(front.Count, 12))] : target;
                        var jitter = new V2(_rng.Range(-0.55f, 0.55f), _rng.Range(-0.35f, 0.35f));
                        float mbDur = ShotDur(ShotKind.MiniBomb, V2.Dist(s.Pos, t.Pos));
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.MiniBomb, Hero = h, From = s.Pos, To = Lead(t, mbDur) + jitter,
                            T = -0.14f - k * 0.08f, Dur = mbDur, Damage = each * 0.55f * mul, Radius = 0.85f * area, Knock = 0.1f,
                        });
                    }
                    break;
                case ShotKind.Arrow:
                    if (h == HeroId.XieZhen)
                    {
                        // 解珍「两头蛇穿林」恪守精准单箭狙杀定位：不乱洒散箭干扰箭数，优先锁定飞禽/精英追射 1 支必暴穿林破甲重矢（总伤等同 3×65% = 195%）！
                        var snipe = PickSnipeTarget(target);
                        float v = each * 1.95f * mul;
                        bool prevSure = _sureCrit;
                        _sureCrit = true;
                        bool crit = RollCrit(h, ref v);
                        _sureCrit = prevSure;
                        var sh = AddShot(ShotKind.Arrow, h, s.Pos, snipe, v, 0.42f, ShotDur(ShotKind.Arrow, V2.Dist(s.Pos, snipe.Pos)) * 0.88f, crit);
                        sh.Pierce = chain;
                        sh.Scale = 1.45f;
                        sh.T = -0.14f;
                        AimPierce(sh, s.Pos, snipe, sh.Pierce);
                        break;
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        var t = front.Count > 0 ? front[_rng.Int(Math.Min(front.Count, 10))] : target;
                        var sh = AddShot(ShotKind.Arrow, h, s.Pos, t, each * 0.65f * mul, 0.35f, ShotDur(ShotKind.Arrow, V2.Dist(s.Pos, t.Pos)), false);
                        sh.Pierce = chain;
                        sh.T = -0.12f - k * 0.05f;
                        AimPierce(sh, s.Pos, t, sh.Pierce);
                    }
                    break;
                case ShotKind.Punch:
                case ShotKind.Slam:
                case ShotKind.Spear:
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float x = M.Clamp(target.Pos.X + k * 0.7f, -Layout.RoadHalfW, Layout.RoadHalfW);
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Qi, Hero = h, From = new V2(x, target.Pos.Y),
                            To = new V2(x, Math.Min(Layout.SpawnY - 0.5f, target.Pos.Y + QiReach + 1.2f)),
                            T = -0.18f, Dur = ShotDur(ShotKind.Qi, QiReach + 1.2f), Damage = each * 0.65f * mul, Radius = 0.75f,
                        });
                    }
                    break;
                case ShotKind.Lightning:
                case ShotKind.Stone:
                {
                    int nVolley = d.Shot == ShotKind.Stone && d.Kind == Role.Mage ? 3 : 2;
                    for (int k = 0; k < nVolley; k++)
                    {
                        var t = front.Count > 0 ? front[_rng.Int(Math.Min(front.Count, 10))] : target;
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = d.Shot, Hero = h, From = s.Pos, To = t.Pos, TargetId = t.Id,
                            T = -0.15f - k * 0.10f, Dur = ShotDur(d.Shot, V2.Dist(s.Pos, t.Pos), d.Kind == Role.Mage),
                            Damage = each * 0.7f * mul, Radius = Math.Max(0.45f, d.Radius * area),
                            Pierce = (d.Shot == ShotKind.Stone ? 0 : 1) + chain, Hit = new List<int>(),
                        });
                    }
                    break;
                }
                default:
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Wind, Hero = h, From = s.Pos, To = target.Pos, TargetId = target.Id,
                        T = -0.16f, Dur = ShotDur(ShotKind.Wind, V2.Dist(s.Pos, target.Pos)),
                        Damage = each * 0.75f * mul, Radius = d.Radius * area * 1.25f, Slow = 2f,
                    });
                    break;
            }
        }

        Enemy PickOther(Enemy first, List<int> used)
        {
            Enemy best = null;
            float bestY = float.MaxValue;
            foreach (var e in Enemies)
            {
                if (e.Dead || used.Contains(e.Id) || e == first || e.Pos.Y > Layout.EngageY) continue;
                if (e.Pos.Y < bestY) { bestY = e.Pos.Y; best = e; }
            }
            return best;
        }

        /// <summary>刀斧拳基础起手耗时（由数值管理中心 Combat.MeleeBase × ProjPace 统一控制）。</summary>
        public static float MeleeDur => Balance.Current.Combat.MeleeBase * Math.Max(0.25f, Balance.Current.Combat.ProjPace);

        /// <summary>普攻与技能弹道飞行总秒数（全职业统一由数值管理中心 CombatBalance 控制）。</summary>
        public static float ShotDur(ShotKind k, float dist, bool mageDrop = false)
        {
            var cb = Balance.Current.Combat;
            float pace = Math.Max(0.25f, cb.ProjPace);
            float d = Math.Max(0f, dist);
            float raw;
            if (mageDrop && k == ShotKind.Stone) raw = cb.MageDropDur + d / Math.Max(1f, cb.StoneSpeed);
            else switch (k)
            {
                case ShotKind.Arrow: raw = cb.ArrowBase + d / Math.Max(1f, cb.ArrowSpeed); break;
                case ShotKind.Spear: raw = cb.SpearBase + d / Math.Max(1f, cb.SpearSpeed); break;
                case ShotKind.Punch: raw = cb.MeleeBase + d / Math.Max(1f, cb.MeleeSpeed); break;
                case ShotKind.Slam: raw = cb.SlamBase + d / Math.Max(1f, cb.SlamSpeed); break;
                case ShotKind.Qi: raw = cb.QiDur; break;
                case ShotKind.Bomb: raw = cb.BombBase + d / Math.Max(1f, cb.BombSpeed); break;
                case ShotKind.Fireball: raw = cb.FireballBase + d / Math.Max(1f, cb.FireballSpeed); break;
                case ShotKind.MiniBomb: raw = 0.44f; break;
                case ShotKind.Lightning: raw = cb.LightningDur; break;
                case ShotKind.Stone: raw = cb.StoneBase + d / Math.Max(1f, cb.StoneSpeed); break;
                case ShotKind.Wind: raw = cb.WindBase + d / Math.Max(1f, cb.WindSpeed); break;
                case ShotKind.Lasso: raw = cb.LassoBase + d / Math.Max(1f, cb.LassoSpeed); break;
                default: raw = 0.44f; break;
            }
            return raw * pace;
        }
        /// <summary>3 星「刀气」从落刀处往敌阵方向飞出的距离。</summary>
        public const float QiReach = 3.5f;
        /// <summary>「爆裂箭」的爆炸半径。</summary>
        public const float BlastR = 0.95f;

        V2 Lead(Enemy e, float t)
        {
            if (e.Stun > 0 || e.Attacking) return e.Pos;
            float y = Math.Max(e.Def.StopY, e.Pos.Y - EnemySpeed(e) * t);
            return new V2(e.Pos.X, y);
        }

        Shot AddShot(ShotKind k, HeroId h, V2 from, Enemy t, float dmg, float r, float dur, bool crit = false, bool ult = false)
        {
            var s = new Shot
            {
                Id = _nextId++, Kind = k, Hero = h, From = from, To = t.Pos, Aim = t.Pos, TargetId = t.Id, Dur = dur, Damage = dmg, Radius = r,
                Crit = crit, Ult = ult,
            };
            Shots.Add(s);
            return s;
        }

        Enemy Find(int id)
        {
            foreach (var e in Enemies) if (e.Id == id && !e.Dead) return e;
            return null;
        }

        void UpdateShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var s = Shots[i];
                if (s.T < 0)
                {
                    s.T += dt;
                    continue;
                }
                s.T += dt;
                if (s.TargetId >= 0 && (s.Kind == ShotKind.Arrow || s.Kind == ShotKind.Stone || s.Kind == ShotKind.Wind || s.Kind == ShotKind.Lasso || s.Kind == ShotKind.Beam
                    || !s.Ult && (s.Kind == ShotKind.Punch || s.Kind == ShotKind.Slam)))
                {
                    var t = Find(s.TargetId);
                    bool trackAim = s.Kind != ShotKind.Arrow || s.Pierce <= 0 || !s.FirstHitDone;
                    if (t != null && trackAim) s.Aim = t.Pos;
                    // 穿透箭的落点在直线上最后一个人，射出后直线定死，不能因首目标继续走动把箭路偏航带歪。
                    if (t != null && !ArrowAlreadyPastFirst(s, t)) s.To = t.Pos;
                }
                if (s.Kind == ShotKind.Arrow && s.Pierce > 0 && s.T < s.Dur)
                    StepPiercingArrow(s);
                if (s.Kind == ShotKind.Slash)
                    StepLordSlash(s);
                if (s.Kind == ShotKind.Qi)
                    StepQi(s);
                if (s.T < s.Dur) continue;
                Shots.RemoveAt(i);
                Land(s);
            }
        }

        /// <summary>近战乡亲「刀气」沿列推进实时判定：弯月刀罡实际切过敌人时当场掉血并触发刀光火星，不在空白路面悬空爆受击。</summary>
        void StepQi(Shot s)
        {
            float k = M.Clamp01(s.T / Math.Max(0.0001f, s.Dur));
            float curY = s.From.Y + (s.To.Y - s.From.Y) * k + 0.22f;
            float minY = Math.Min(s.From.Y, s.To.Y) - 0.35f;
            for (int j = 0; j < Enemies.Count; j++)
            {
                var e = Enemies[j];
                if (e.Dead || e.Pos.Y > Layout.EngageY) continue;
                if (s.Hit != null && s.Hit.Contains(e.Id)) continue;
                float half = s.Radius + e.Def.Size * 0.2f;
                if (Math.Abs(e.Pos.X - s.From.X) > half || e.Pos.Y < minY || e.Pos.Y > curY) continue;
                if (s.Hit == null) s.Hit = new List<int>(8);
                s.Hit.Add(e.Id);
                Damage(e, s.Damage, s.Hero, false);
                Events.Add(new BattleEvent
                {
                    Type = Ev.Hit, From = s.From, Pos = e.Pos, Hero = s.Hero,
                    Shot = ShotKind.Qi, Radius = s.Radius, EnemyId = e.Id
                });
            }
        }

        /// <summary>主公剑气实时波前推进判定：兼容天书 8 阶绝学（宽锋/破军/天罡）与 4 把武器幻化元素机制。</summary>
        void StepLordSlash(Shot s)
        {
            float wide = Math.Max(1f, s.Scale);
            float maxR = Layout.HalfW * wide;
            float waveR = Math.Min(maxR, Math.Max(0f, s.T) * Defs.LordWaveSpeed * wide + 0.16f);
            bool thunderDone = false;
            for (int j = 0; j < Enemies.Count; j++)
            {
                var e = Enemies[j];
                if (e.Dead || e.Escaped) continue;
                bool inRange = wide > 1.01f
                    ? (e.Pos.Y >= Layout.WallRowY - 0.1f && (e.Pos - s.From).Len <= maxR)
                    : Layout.InLordRange(e.Pos);
                if (!inRange) continue;
                if (s.Hit != null && s.Hit.Contains(e.Id)) continue;
                if ((e.Pos - s.From).Len > waveR) continue;
                if (s.Hit == null) s.Hit = new List<int>(16);
                s.Hit.Add(e.Id);
                bool crit = s.Split || _rng.Chance(Math.Min(0.85f, Lo.Crit));
                float dmg = crit ? s.Damage * Lo.CritDmg : s.Damage;
                // 武器幻化「高压电喇叭」+25% /「星核太阿杖」+35% 首领斩杀
                if (Lo.WeaponSkin == 3 && e.Def.IsBoss) dmg *= 1.25f;
                else if (Lo.WeaponSkin == 4 && e.Def.IsBoss) dmg *= 1.35f;
                DamageLord(e, dmg, crit);
                if (!e.Dead)
                {
                    // 天书 2 阶震慑（非首领 0.8s，首领 0.3s）
                    if (s.Stun > 0f)
                        e.Stun = Math.Max(e.Stun, e.Def.IsBoss ? s.Stun * 0.375f : s.Stun);
                    // 天书 6 阶破军：附加 4 秒破甲易伤
                    if (Lo.LordArmorBreak > 0f)
                    {
                        e.Vuln = Math.Max(e.Vuln, Lo.LordArmorBreak);
                        e.VulnT = Math.Max(e.VulnT, 4f);
                    }
                    // 武器幻化 1「液氮冰筒」：2.5s 减速 + 非首领 0.6s 冰冻
                    if (Lo.WeaponSkin == 1)
                    {
                        e.SlowT = Math.Max(e.SlowT, 2.5f);
                        if (!e.Def.IsBoss) e.Stun = Math.Max(e.Stun, 0.6f);
                    }
                    // 武器幻化 2「烈焰喇叭」：4s 灼烧 + 减疗
                    else if (Lo.WeaponSkin == 2)
                    {
                        e.BurnT = Math.Max(e.BurnT, 4f);
                        e.BurnDps = Math.Max(e.BurnDps, s.Damage * 0.18f);
                        if (e.BurnTick <= 0f) e.BurnTick = Defs.BurnEvery;
                        e.BurnBy = Lineup[0];
                        e.AntiHeal = true;
                    }
                    // 武器幻化 3「高压电喇叭」：命中主目标触发 3 道连锁天雷
                    else if (Lo.WeaponSkin == 3 && !thunderDone)
                    {
                        thunderDone = true;
                        int bolts = 0;
                        for (int k = 0; k < Enemies.Count && bolts < 3; k++)
                        {
                            var o = Enemies[k];
                            if (o.Dead || o.Escaped || o.Id == e.Id) continue;
                            if ((o.Pos - e.Pos).Len > 3.2f) continue;
                            bolts++;
                            DamageLord(o, s.Damage * 0.40f, false);
                            Events.Add(new BattleEvent { Type = Ev.Hit, From = e.Pos, Pos = o.Pos, Shot = ShotKind.Lightning, Radius = 0.55f, EnemyId = o.Id });
                        }
                    }
                    // 武器幻化 4「星核太阿杖」：附挂火电双印触发元素联招 + 3 道星穹天雷（48%伤）
                    else if (Lo.WeaponSkin == 4)
                    {
                        e.FireT = Math.Max(e.FireT, 4.5f);
                        e.ShockT = Math.Max(e.ShockT, 4.5f);
                        if (!thunderDone)
                        {
                            thunderDone = true;
                            int bolts = 0;
                            for (int k = 0; k < Enemies.Count && bolts < 3; k++)
                            {
                                var o = Enemies[k];
                                if (o.Dead || o.Escaped || o.Id == e.Id) continue;
                                if ((o.Pos - e.Pos).Len > 3.8f) continue;
                                bolts++;
                                DamageLord(o, s.Damage * 0.48f, true);
                                if (!o.Dead) { o.FireT = Math.Max(o.FireT, 4f); o.ShockT = Math.Max(o.ShockT, 4f); }
                                Events.Add(new BattleEvent { Type = Ev.Hit, From = e.Pos, Pos = o.Pos, Shot = ShotKind.Lightning, Radius = 0.65f, EnemyId = o.Id });
                            }
                        }
                    }
                }
                Events.Add(new BattleEvent
                {
                    Type = Ev.Hit, From = s.From, Pos = e.Pos,
                    Shot = ShotKind.Slash, Radius = 0.72f * wide, Crit = crit, EnemyId = e.Id, Value = Lo.WeaponSkin
                });
            }
        }

        /// <summary>穿透箭在飞行途中实时判定：箭尖擦过首目标及路径上的敌人时，当场触发受击特效、掉血染红与击退！</summary>
        void StepPiercingArrow(Shot s)
        {
            var path = s.To - s.From;
            float totalLen = (float)Math.Sqrt(path.Len2);
            if (totalLen < 0.05f) return;
            var dir = path * (1f / totalLen);
            float curAlong = M.Clamp01(s.T / Math.Max(0.0001f, s.Dur)) * totalLen + 0.16f;

            var first = !s.FirstHitDone ? Find(s.TargetId) : null;
            var seek = s.Aim.X != 0f || s.Aim.Y != 0f ? s.Aim : s.To;
            var aim = first?.Pos ?? seek;
            // 穿透箭沿真实的 s.From -> s.To 弹道射线扫描身后敌人（发射时已锁定直线，不受第一目标后续横移影响）
            float firstAlong = (aim.X - s.From.X) * dir.X + (aim.Y - s.From.Y) * dir.Y;

            if (!s.FirstHitDone && curAlong >= firstAlong)
            {
                s.FirstHitDone = true;
                var t = first ?? Nearest(seek, 0.6f);
                if (t != null)
                {
                    if (s.Hit == null) s.Hit = new List<int>(s.Pierce + 2);
                    s.Hit.Add(t.Id);
                    Damage(t, s.Damage, s.Hero, s.Crit);
                    Events.Add(new BattleEvent
                    {
                        Type = Ev.Hit, From = s.From, Pos = t.Pos, Hero = s.Hero,
                        Shot = ShotKind.Arrow, Radius = s.Radius, Crit = s.Crit, Value = 1, EnemyId = t.Id
                    });
                }
                float blast = Stat(s.Hero, Eff.Blast);
                if (blast > 0)
                {
                    var at = t?.Pos ?? seek;
                    float br = BlastR * (blast > 1f ? 1.35f : 1f);
                    Splash(s, at, br, s.Damage * blast, 0f);
                    Events.Add(new BattleEvent { Type = Ev.Explode, Pos = at, Radius = br, Value = 1, Hero = s.Hero });
                }
            }

            if (!s.FirstHitDone || s.PiercedCount >= s.Pierce) return;

            var lineAnchor = s.From + dir * Math.Max(0.2f, firstAlong);
            var candidates = LineBehind(s.From, lineAnchor, s.TargetId, s.Pierce + (s.Hit != null ? s.Hit.Count : 0));
            var hd = Defs.Hero(s.Hero);
            for (int i = 0; i < candidates.Count && s.PiercedCount < s.Pierce; i++)
            {
                var pe = candidates[i];
                if (s.Hit != null && s.Hit.Contains(pe.Id)) continue;
                float eAlong = (pe.Pos.X - s.From.X) * dir.X + (pe.Pos.Y - s.From.Y) * dir.Y;
                if (curAlong < eAlong) break;
                if (s.Hit == null) s.Hit = new List<int>(s.Pierce + 2);
                s.Hit.Add(pe.Id);
                int k = s.PiercedCount;
                s.PiercedCount++;
                float mul = hd.PierceGrow > 0 ? 1f + hd.PierceGrow * (k + 1) : 0.85f;
                Damage(pe, s.Damage * mul, s.Hero, false);
                Events.Add(new BattleEvent
                {
                    Type = Ev.Hit, From = s.From, Pos = pe.Pos, Hero = s.Hero,
                    Shot = ShotKind.Arrow, Radius = 0.35f, Crit = s.Crit, Value = k + 2, EnemyId = pe.Id
                });
            }
        }

        float KnockOf(HeroId h, float dist)
        {
            var kit = HeroKits.Of(h);
            if (dist > 0f && kit.Trait == TraitKind.KnockBonus) dist *= 1f + kit.TraitV;
            return dist;
        }

        void ApplyKnock(Enemy e, float dist)
        {
            if (dist <= 0f || e.Dead || e.Big || e.Def.Flying || e.Def.Kind == EnemyKind.Porter || e.Def.Kind == EnemyKind.Catapult || e.Def.Kind == EnemyKind.Brute) return;
            e.Pos.Y = Math.Min(Layout.SpawnY - 0.5f, e.Pos.Y + dist);
            e.Attacking = false;
        }

        void ApplySlow(Enemy e, Shot s)
        {
            if (s.Slow <= 0f) return;
            e.SlowT = Math.Max(e.SlowT, s.Slow);
        }

        bool TryStun(Enemy e, Shot s, float bigMul = 0f)
        {
            if (s.Stun <= 0 || s.StunChance <= 0) return false;
            if (e.Big && bigMul <= 0) return false;
            float chance = s.StunChance;
            float dur = s.Stun;
            if (chance < 1f && !_rng.Chance(chance)) return false;
            float applied = e.Big ? dur * bigMul : dur;
            if (s.Hero == HeroId.SunErniang && HasLv20(s.Hero)) applied += 0.4f;
            e.Stun = Math.Max(e.Stun, applied);
            // 10 级绝技「OnStunBurst」（扈三娘日月双刀 / 阮小七石碣水寨）：控制命中瞬间触发追斩与易伤
            if (HasSig(s.Hero))
            {
                var kit = HeroKits.Of(s.Hero);
                if (kit.Sig == SigKind.OnStunBurst && (s.Hero == HeroId.HuSanniang || s.Hero == HeroId.RuanXiaoqi))
                {
                    Deal(e, HeroAtk(s.Hero, 1) * kit.SigV, s.Hero, false, false);
                    if (!e.Dead)
                    {
                        float vAdd = s.Hero == HeroId.HuSanniang && s.Ult && HasLv20(s.Hero) ? 0.30f : kit.SigV2;
                        e.Vuln = e.VulnT > 0 ? Math.Max(e.Vuln, vAdd) : vAdd;
                        e.VulnT = Math.Max(e.VulnT, Defs.VulnDur);
                    }
                    Emit(Ev.Sig, e.Pos, -1, e.Id, s.Hero);
                }
            }
            if (s.Hero == HeroId.MaLing && HasLv20(s.Hero) && !e.Dead)
            {
                e.Vuln = e.VulnT > 0 ? Math.Max(e.Vuln, 0.20f) : 0.20f;
                e.VulnT = Math.Max(e.VulnT, 3f);
            }
            return true;
        }

        void Land(Shot s)
        {
            switch (s.Kind)
            {
                case ShotKind.Slash:
                {
                    if (s.TargetId < 0) { StepLordSlash(s); return; }
                    var t = Find(s.TargetId);
                    if (t == null) return;
                    DamageLord(t, s.Damage, s.Crit);
                    if (!t.Dead)
                    {
                        ApplyKnock(t, s.Crit ? 0.46f : 0.34f);
                        if (!t.Def.IsBoss) TryStun(t, s);
                    }
                    Events.Add(new BattleEvent { Type = Ev.Hit, Pos = t.Pos, Shot = s.Kind, Radius = 0.6f, Crit = s.Crit, EnemyId = t.Id });
                    return;
                }
                case ShotKind.Bolt:
                case ShotKind.Ball:
                case ShotKind.Boulder:
                    HitWall(s.Damage, s.To);
                    if (s.Kind == ShotKind.Bolt)
                        Events.Add(new BattleEvent { Type = Ev.Hit, Pos = s.To, Shot = ShotKind.Bolt });
                    else
                        Events.Add(new BattleEvent { Type = Ev.Explode, Pos = s.To, Radius = s.Kind == ShotKind.Ball ? 1.4f : 0.9f, Value = s.Kind == ShotKind.Boulder ? 3 : 0 });
                    return;
                case ShotKind.Hammer:
                {
                    var slot = s.TargetId >= 0 && s.TargetId < Slots.Count ? Slots[s.TargetId] : null;
                    if (slot?.Unit != null)
                    {
                        slot.Unit.Stun = Math.Max(slot.Unit.Stun, s.Stun);
                        Events.Add(new BattleEvent { Type = Ev.UnitStun, Pos = slot.Pos, Slot = slot.Index, Radius = s.Stun });
                    }
                    Events.Add(new BattleEvent { Type = Ev.Hit, Pos = s.To, Shot = s.Kind, Radius = 0.8f });
                    return;
                }
                case ShotKind.Arrow:
                {
                    var t = Find(s.TargetId);
                    var seek = s.Aim.X != 0f || s.Aim.Y != 0f ? s.Aim : s.To;
                    if (!s.FirstHitDone && t == null) t = Nearest(seek, 0.6f);
                    var aim = t?.Pos ?? seek;
                    var dir = (s.Pierce > 0 ? s.To : aim) - s.From;
                    float dist = (float)Math.Sqrt(dir.Len2);
                    dir = dist > 0.01f ? dir * (1f / dist) : new V2(0, 1f);

                    if (!s.FirstHitDone)
                    {
                        s.FirstHitDone = true;
                        if (t != null)
                        {
                            if (s.Hit == null) s.Hit = new List<int>(s.Pierce + 2);
                            s.Hit.Add(t.Id);
                            Damage(t, s.Damage, s.Hero, s.Crit);
                            if (s.Pierce > 0)
                            {
                                Events.Add(new BattleEvent
                                {
                                    Type = Ev.Hit, From = s.From, Pos = t.Pos, Hero = s.Hero,
                                    Shot = ShotKind.Arrow, Radius = s.Radius, Crit = s.Crit, Value = 1, EnemyId = t.Id
                                });
                            }
                        }
                        float blast = Stat(s.Hero, Eff.Blast);
                        if (blast > 0)
                        {
                            var at = t?.Pos ?? seek;
                            float br = BlastR * (blast > 1f ? 1.35f : 1f);
                            Splash(s, at, br, s.Damage * blast, 0f);
                            Events.Add(new BattleEvent { Type = Ev.Explode, Pos = at, Radius = br, Value = 1, Hero = s.Hero });
                        }
                    }

                    // 兜底结算落点帧内尚未触发的剩余穿透目标（如瞬发超短帧 Dur 极小时）
                    var endPos = s.Pierce > 0 ? s.To : aim + dir * 0.35f;
                    if (s.Pierce > s.PiercedCount)
                    {
                        float firstAlong = (aim.X - s.From.X) * dir.X + (aim.Y - s.From.Y) * dir.Y;
                        var lineAnchor = s.Pierce > 0 ? s.From + dir * Math.Max(0.2f, firstAlong) : aim;
                        var hit = LineBehind(s.From, lineAnchor, s.TargetId, s.Pierce + (s.Hit != null ? s.Hit.Count : 0));
                        var hd = Defs.Hero(s.Hero);
                        for (int i = 0; i < hit.Count && s.PiercedCount < s.Pierce; i++)
                        {
                            var pe = hit[i];
                            if (s.Hit != null && s.Hit.Contains(pe.Id)) continue;
                            if (s.Hit == null) s.Hit = new List<int>(s.Pierce + 2);
                            s.Hit.Add(pe.Id);
                            int k = s.PiercedCount;
                            s.PiercedCount++;
                            float mul = hd.PierceGrow > 0 ? 1f + hd.PierceGrow * (k + 1) : 0.85f;
                            Damage(pe, s.Damage * mul, s.Hero, false);
                            Events.Add(new BattleEvent
                            {
                                Type = Ev.Hit, From = s.From, Pos = pe.Pos, Hero = s.Hero,
                                Shot = ShotKind.Arrow, Radius = 0.35f, Crit = s.Crit, Value = k + 2, EnemyId = pe.Id
                            });
                            endPos = pe.Pos;
                        }
                    }

                    int pierced = s.PiercedCount;
                    Events.Add(new BattleEvent
                    {
                        Type = Ev.Hit, From = s.From, Pos = endPos, Hero = s.Hero,
                        Shot = ShotKind.Arrow, Radius = s.Radius, Crit = s.Crit || s.Ult,
                        Value = pierced > 0 ? -pierced : 0, EnemyId = s.Pierce > 0 ? -1 : (t?.Id ?? -1)
                    });
                    return;
                }
                case ShotKind.Beam:
                {
                    var a = s.From;
                    var ab = s.To - a;
                    float len2 = Math.Max(0.01f, ab.Len2);
                    bool addIceVuln = s.Hero == HeroId.ShanTinggui && Stat(s.Hero, Eff.Refract) >= 1.8f;
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.Pos.Y > Layout.EngageY) continue;
                        var ap = e.Pos - a;
                        float k = Math.Max(0f, Math.Min(1f, (ap.X * ab.X + ap.Y * ab.Y) / len2));
                        float rr = s.Radius + e.Def.Size * 0.2f;
                        if ((e.Pos - (a + ab * k)).Len2 > rr * rr) continue;
                        bool main = e.Id == s.TargetId;
                        Damage(e, main ? s.Damage : s.Damage * 0.8f, s.Hero, s.Crit && main);
                        ApplySlow(e, s);
                        TryStun(e, s);
                        if (addIceVuln)
                        {
                            e.Vuln = e.VulnT > 0 ? Math.Max(e.Vuln, 0.30f) : 0.30f;
                            e.VulnT = Math.Max(e.VulnT, Defs.VulnDur);
                        }
                    }
                    Events.Add(new BattleEvent { Type = Ev.Hit, Pos = s.To, Hero = s.Hero, Shot = s.Kind, Radius = 0.35f, Value = s.PiercedCount, Crit = s.Crit });
                    return;
                }
                case ShotKind.Bomb:
                case ShotKind.MiniBomb:
                case ShotKind.Fireball:
                    Splash(s, s.To, s.Radius, s.Damage, s.Knock);
                    EmitHit(s, s.Radius);
                    if (s.Split)
                    {
                        float subDur = 0.35f * Math.Max(0.25f, Balance.Current.Combat.ProjPace);
                        for (int k = 0; k < 3; k++)
                        {
                            float ang = (float)(k * Math.PI * 2 / 3 + _rng.F());
                            var to = s.To + new V2((float)Math.Cos(ang), (float)Math.Sin(ang)) * _rng.Range(0.9f, 1.5f);
                            Shots.Add(new Shot { Id = _nextId++, Kind = ShotKind.MiniBomb, Hero = s.Hero, From = s.To, To = to, Dur = subDur, Damage = s.Damage * 0.4f, Radius = 0.6f });
                        }
                    }
                    return;
                case ShotKind.Lightning:
                {
                    if (s.Hit == null) s.Hit = new List<int>(4);
                    if (s.TargetId >= 0 && !s.Hit.Contains(s.TargetId)) s.Hit.Add(s.TargetId);
                    for (int i = 0; i < Enemies.Count; i++)
                    {
                        var e = Enemies[i];
                        if (e.Dead) continue;
                        if (s.PiercedCount > 0 && e.Id != s.TargetId && s.Hit.Contains(e.Id)) continue;
                        float rr = s.Radius + e.Def.Size * 0.25f;
                        if ((e.Pos - s.To).Len2 > rr * rr) continue;
                        Damage(e, s.Damage, s.Hero, s.Crit);
                        TryStun(e, s, s.Ult ? 0.4f : 0f);
                        ApplySlow(e, s);
                    }
                    float cond = Stat(s.Hero, Eff.Conduct);
                    Enemy next = null;
                    if (s.Pierce > 1)
                    {
                        float bd = 2.65f * 2.65f;
                        foreach (var e in Enemies)
                        {
                            if (e.Dead || e.Diving || s.Hit.Contains(e.Id) || e.Pos.Y > Layout.EngageY) continue;
                            float d2 = (e.Pos - s.To).Len2;
                            if (d2 < bd) { bd = d2; next = e; }
                        }
                    }
                    if (next != null)
                    {
                        EmitHit(s, s.Radius, s.PiercedCount);
                        float hopGap = Math.Max(0.05f, Balance.Current.Combat.LightningChainGap * Math.Max(0.25f, Balance.Current.Combat.ProjPace));
                        float keep = cond >= 1.8f ? 1.0f : cond >= 0.8f ? 0.92f : 0.82f;
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Lightning, Hero = s.Hero, From = s.To, To = next.Pos, TargetId = next.Id,
                            T = -hopGap * 0.32f, Dur = hopGap * 0.72f, Damage = s.Damage * keep, Radius = Math.Min(0.68f, s.Radius * 0.8f),
                            Pierce = s.Pierce - 1, PiercedCount = s.PiercedCount + 1,
                            Stun = s.Stun, StunChance = s.StunChance, Slow = s.Slow, Hit = s.Hit,
                        });
                    }
                    else if (cond >= 1.8f && s.PiercedCount >= 1)
                    {
                        // 「紫电雷池」终点激起紫电雷池范围麻痹与轰击
                        foreach (var e in Enemies)
                        {
                            if (e.Dead || (e.Pos - s.To).Len2 > 1.25f * 1.25f) continue;
                            Damage(e, s.Damage * 0.65f, s.Hero, false);
                            if (!e.Def.IsBoss) e.Stun = Math.Max(e.Stun, 0.65f);
                        }
                        EmitHit(s, 1.25f, 100 + s.PiercedCount);
                    }
                    else
                    {
                        EmitHit(s, s.Radius, s.PiercedCount);
                    }
                    return;
                }
                case ShotKind.Punch:
                case ShotKind.Slam:
                    Splash(s, s.To, s.Radius, s.Damage, s.Knock, true);
                    EmitHit(s, s.Radius);
                    if (s.SpawnQiDmg > 0f)
                    {
                        var hd = Defs.Hero(s.Hero);
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Qi, Hero = s.Hero,
                            From = s.To, To = new V2(s.To.X, Math.Min(Layout.SpawnY - 0.5f, s.To.Y + QiReach)),
                            Dur = ShotDur(ShotKind.Qi, QiReach), Damage = s.SpawnQiDmg, Radius = 0.55f + hd.Radius * 0.3f,
                        });
                    }
                    return;
                case ShotKind.Spear:
                {
                    // 一枪贯穿目标和它身后同一列的敌人；「枪裂重甲」后身后的也吃全额。
                    float rear = s.Ult || Stat(s.Hero, Eff.Reach) > 3f ? 1f : 0.7f;
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.Def.Flying) continue;
                        float half = s.Radius + e.Def.Size * 0.2f;
                        if (Math.Abs(e.Pos.X - s.To.X) > half || e.Pos.Y < s.To.Y - 0.5f || e.Pos.Y > s.To.Y + 2.2f + s.Reach) continue;
                        Damage(e, e.Id == s.TargetId ? s.Damage : s.Damage * rear, s.Hero, s.Crit && e.Id == s.TargetId);
                        ApplySlow(e, s);
                        TryStun(e, s, s.Ult ? 0.4f : 0f);
                        ApplyKnock(e, s.Knock);
                    }
                    EmitHit(s, s.Radius);
                    return;
                }
                case ShotKind.Stone:
                {
                    if (s.Hit == null) s.Hit = new List<int>(4);
                    var t = Find(s.TargetId) ?? Nearest(s.To, 0.7f);
                    var center = t != null ? t.Pos : s.To;
                    float cond = Stat(s.Hero, Eff.Conduct);
                    bool mageSeal = Defs.Hero(s.Hero).Kind == Role.Mage;
                    if (t != null)
                    {
                        Damage(t, s.Damage, s.Hero, s.Crit);
                        TryStun(t, s, s.Ult ? 0.5f : 0f);
                        if (cond >= 1.8f && !t.Dead)
                        {
                            t.Vuln = t.VulnT > 0 ? Math.Max(t.Vuln, 0.35f) : 0.35f;
                            t.VulnT = Math.Max(t.VulnT, Defs.VulnDur);
                        }
                        if (!s.Hit.Contains(t.Id)) s.Hit.Add(t.Id);
                    }
                    if (mageSeal)
                    {
                        // 马灵「金砖镇魔」：1星起天生带道门金光震波范围法伤（随范围词条/升星/乾坤重印扩张），绝不沦为纯单体飞石！
                        float sr = Math.Max(0.75f, s.Radius) * (cond >= 1.8f ? 1.30f : cond >= 0.8f ? 1.15f : 1.0f);
                        float splashMul = cond >= 1.8f ? 1.0f : cond >= 0.8f ? 0.88f : 0.75f;
                        var splashStun = new Shot { Hero = s.Hero, Stun = s.Stun * 0.75f, StunChance = s.StunChance * 0.5f };
                        for (int i = 0; i < Enemies.Count; i++)
                        {
                            var e = Enemies[i];
                            if (e.Dead || (t != null && e.Id == t.Id)) continue;
                            float rr = sr + e.Def.Size * 0.25f;
                            if ((e.Pos - center).Len2 > rr * rr) continue;
                            Damage(e, s.Damage * splashMul, s.Hero, s.Crit);
                            TryStun(e, splashStun);
                            if (cond >= 1.8f && !e.Dead)
                            {
                                e.Vuln = e.VulnT > 0 ? Math.Max(e.Vuln, 0.35f) : 0.35f;
                                e.VulnT = Math.Max(e.VulnT, Defs.VulnDur);
                            }
                        }
                        EmitHit(s, sr, cond >= 1.8f ? 2 : cond >= 0.8f ? 1 : 0);
                    }
                    else if (cond >= 0.8f)
                    {
                        float sr = cond >= 1.8f ? 1.25f : 0.90f;
                        foreach (var e in Enemies)
                        {
                            if (e.Dead || (t != null && e.Id == t.Id) || (e.Pos - center).Len2 > sr * sr) continue;
                            Damage(e, s.Damage * 0.45f, s.Hero, false);
                            if (cond >= 1.8f && !e.Dead)
                            {
                                e.Vuln = e.VulnT > 0 ? Math.Max(e.Vuln, 0.35f) : 0.35f;
                                e.VulnT = Math.Max(e.VulnT, Defs.VulnDur);
                            }
                        }
                        EmitHit(s, sr, cond >= 1.8f ? 2 : 1);
                    }
                    else
                    {
                        EmitHit(s, s.Radius, 0);
                    }
                    if (s.Pierce > 0)
                    {
                        Enemy next = null;
                        float maxHop = mageSeal ? 3.1f : 2.8f;
                        float bd = maxHop * maxHop;
                        foreach (var e in Enemies)
                        {
                            if (e.Dead || s.Hit.Contains(e.Id) || e.Pos.Y > Layout.EngageY) continue;
                            float d = (e.Pos - center).Len2;
                            if (d < bd) { bd = d; next = e; }
                        }
                        if (next != null)
                        {
                            float keep = cond >= 0.8f ? 1.0f : (mageSeal ? 0.85f : 0.80f);
                            float nextRad = mageSeal ? s.Radius * (cond >= 0.8f ? 1.0f : 0.90f) : s.Radius;
                            Shots.Add(new Shot
                            {
                                Id = _nextId++, Kind = ShotKind.Stone, Hero = s.Hero, From = center, To = next.Pos, TargetId = next.Id,
                                Dur = ShotDur(ShotKind.Stone, V2.Dist(center, next.Pos), mageSeal) * 0.85f, Damage = s.Damage * keep, Radius = nextRad,
                                Pierce = s.Pierce - 1, PiercedCount = s.PiercedCount + 1, Stun = s.Stun, StunChance = s.StunChance,
                                Hit = s.Hit, Ult = s.Ult,
                            });
                        }
                    }
                    return;
                }
                case ShotKind.Wind:
                {
                    Enemy center = null;
                    float bestD = float.MaxValue;
                    bool pullEye = s.Hero == HeroId.FanRui && s.PiercedCount >= 1;
                    float windSub = Defs.Hero(s.Hero).Kind == Role.Mage ? 0.80f : 0.55f;
                    foreach (var e in Enemies)
                    {
                        if (e.Dead) continue;
                        float rr = s.Radius + e.Def.Size * 0.25f;
                        float d2 = (e.Pos - s.To).Len2;
                        if (d2 > rr * rr) continue;
                        if (d2 < bestD) { bestD = d2; center = e; }
                        Damage(e, e.Id == s.TargetId || s.Ult ? s.Damage : s.Damage * windSub, s.Hero, s.Crit && e.Id == s.TargetId);
                        ApplySlow(e, s);
                        TryStun(e, s);
                        if (pullEye && !e.Def.IsBoss && d2 > 0.04f)
                        {
                            var dir = s.To - e.Pos;
                            float len = (float)Math.Sqrt(d2);
                            float pull = Math.Min(len * 0.45f, s.PiercedCount >= 2 ? 0.28f : 0.18f);
                            e.Pos = new V2(M.Clamp(e.Pos.X + dir.X / len * pull, -Layout.HalfW + 0.3f, Layout.HalfW - 0.3f), Math.Max(Layout.StopY, e.Pos.Y + dir.Y / len * pull));
                        }
                    }
                    // 朱武 10 级绝技「八门金锁」：八阵图阵心锁敌定身并追加阵法伤害
                    if (s.Hero == HeroId.ZhuWu && HasSig(s.Hero) && center != null && !center.Dead)
                    {
                        var kit = HeroKits.Of(s.Hero);
                        if (!center.Def.IsBoss) center.Stun = Math.Max(center.Stun, kit.SigV2);
                        Deal(center, HeroAtk(s.Hero, 1) * kit.SigV, s.Hero, false, false);
                        Emit(Ev.Sig, center.Pos, -1, center.Id, s.Hero);
                    }
                    EmitHit(s, s.Radius, s.PiercedCount);
                    return;
                }
                case ShotKind.Lasso:
                {
                    var t = Find(s.TargetId) ?? Nearest(s.To, 0.8f);
                    if (t != null)
                    {
                        Damage(t, s.Damage, s.Hero, s.Crit);
                        TryStun(t, s, 0.4f);
                        ApplyKnock(t, s.Knock);
                        if (s.Radius > 0.6f)
                        {
                            foreach (var e in Enemies)
                            {
                                if (e.Dead || e == t) continue;
                                float rr = s.Radius + e.Def.Size * 0.2f;
                                if ((e.Pos - t.Pos).Len2 > rr * rr) continue;
                                Damage(e, s.Damage * 0.65f, s.Hero, false);
                                if (s.PiercedCount > 0 && !e.Big) e.Stun = Math.Max(e.Stun, 0.6f);
                            }
                        }
                    }
                    EmitHit(s, s.Radius);
                    return;
                }
                case ShotKind.Qi:
                    // 兜底扫过终点前尚未结算的同列敌人；不再往空白终点发悬空受击事件。
                    StepQi(s);
                    return;
                case ShotKind.Frost:
                    foreach (var e in Enemies)
                    {
                        if (e.Dead) continue;
                        float rr = s.Radius + e.Def.Size * 0.25f;
                        if ((e.Pos - s.To).Len2 > rr * rr) continue;
                        Damage(e, s.Damage, s.Hero, false);
                        if (!e.Big) e.Stun = Math.Max(e.Stun, s.Stun);
                        e.SlowT = Math.Max(e.SlowT, 3f);
                    }
                    EmitHit(s, s.Radius);
                    return;
            }
        }

        void EmitHit(Shot s, float r, int val = 0) => Events.Add(new BattleEvent { Type = Ev.Hit, Pos = s.To, Hero = s.Hero, Shot = s.Kind, Radius = r, Value = val, Crit = s.Crit || s.Ult });

        Enemy Nearest(V2 p, float r)
        {
            Enemy best = null;
            float bd = r * r;
            foreach (var e in Enemies)
            {
                if (e.Dead) continue;
                float d = (e.Pos - p).Len2;
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        /// <summary>箭射出时把落点延伸到直线上最后一个会被贯穿的人（身后无人时也向前穿出一小截破风距离），飞行时间按这段路算。</summary>
        void AimPierce(Shot shot, V2 from, Enemy first, int pierce)
        {
            if (pierce <= 0 || first == null) return;
            var dir = first.Pos - from;
            float dist = (float)Math.Sqrt(dir.Len2);
            if (dist < 0.01f) return;
            dir *= 1f / dist;
            var line = LineBehind(from, first.Pos, first.Id, pierce);
            if (line.Count == 0)
            {
                // 身后暂时无怪时向前轻穿 0.85 格破风收束，且不冲出石板路两侧河道，杜绝斜射箭飞进河里或远处空地乱爆特效
                float probe = dist + 0.85f;
                var end = from + dir * probe;
                if (Math.Abs(end.X) > Layout.RoadHalfW + 0.15f && Math.Abs(dir.X) > 1e-4f)
                {
                    float boundX = end.X > 0 ? Layout.RoadHalfW + 0.15f : -(Layout.RoadHalfW + 0.15f);
                    float maxReach = (boundX - from.X) / dir.X;
                    if (maxReach > dist + 0.15f) probe = Math.Min(probe, maxReach);
                    else probe = dist + 0.15f;
                }
                shot.To = from + dir * probe;
                shot.Dur = ShotDur(ShotKind.Arrow, probe);
                return;
            }
            var last = line[line.Count - 1];
            float reach = (last.Pos.X - from.X) * dir.X + (last.Pos.Y - from.Y) * dir.Y + 0.35f;
            if (reach <= dist + 0.2f) return;
            shot.To = from + dir * reach;
            shot.Dur = ShotDur(ShotKind.Arrow, reach + 0.25f);
        }

        /// <summary>落点已经设在第一个人后面，飞行中不要再改回他身上。</summary>
        bool ArrowAlreadyPastFirst(Shot s, Enemy first)
        {
            if (s.Kind != ShotKind.Arrow || s.Pierce <= 0) return false;
            var dir = first.Pos - s.From;
            float dist = (float)Math.Sqrt(dir.Len2);
            if (dist < 0.01f) return false;
            dir *= 1f / dist;
            float along = (s.To.X - s.From.X) * dir.X + (s.To.Y - s.From.Y) * dir.Y;
            return along > dist + 0.3f;
        }

        /// <summary>
        /// 沿 from→aim 的直线，排在落点身位之后的敌人，由近到远，最多 max 个。
        /// 同一排（沿射线没有拉开半个身位）不算；射线宽度按真实战场外星军体积放宽，杜绝身后怪擦肩漏穿！
        /// </summary>
        List<Enemy> LineBehind(V2 from, V2 aim, int skipId, int max)
        {
            var list = new List<Enemy>();
            if (max <= 0) return list;
            var dir = aim - from;
            float dist = (float)Math.Sqrt(dir.Len2);
            if (dist < 0.01f) dir = new V2(0f, 1f);
            else dir *= 1f / dist;
            const float minAhead = 0.42f;
            const float lane = 0.72f;
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Diving || e.Id == skipId || e.Pos.Y > Layout.EngageY) continue;
                var relX = e.Pos.X - from.X;
                var relY = e.Pos.Y - from.Y;
                float along = relX * dir.X + relY * dir.Y;
                float side = relX * -dir.Y + relY * dir.X;
                if (along < dist + minAhead) continue;
                if (Math.Abs(side) > lane + e.Def.Size * 0.24f) continue;
                list.Add(e);
            }
            list.Sort((a, b) =>
            {
                float aa = (a.Pos.X - from.X) * dir.X + (a.Pos.Y - from.Y) * dir.Y;
                float bb = (b.Pos.X - from.X) * dir.X + (b.Pos.Y - from.Y) * dir.Y;
                return aa.CompareTo(bb);
            });
            if (list.Count > max) list.RemoveRange(max, list.Count - max);
            return list;
        }

        List<Enemy> Around(V2 p, float r, int skip, int max)
        {
            var list = new List<Enemy>();
            foreach (var e in Enemies)
                if (!e.Dead && e.Id != skip && (e.Pos - p).Len2 < r * r) list.Add(e);
            list.Sort((a, b) => (a.Pos - p).Len2.CompareTo((b.Pos - p).Len2));
            if (list.Count > max) list.RemoveRange(max, list.Count - max);
            return list;
        }

        void Splash(Shot s, V2 p, float r, float dmg, float knock, bool ground = false)
        {
            if (ground && !s.Ult)
            {
                // 近战顺劈与重砸：前 3 名贴脸敌军受 100% 全额重创，第 4 名起受 55% 顺劈余威（把密集海量清潮生态位留给法师与炮手！）
                var hits = new List<Enemy>();
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e.Dead || e.Def.Flying) continue;
                    float rr = r + e.Def.Size * 0.25f;
                    if ((e.Pos - p).Len2 <= rr * rr) hits.Add(e);
                }
                hits.Sort((a, b) => (a.Pos - p).Len2.CompareTo((b.Pos - p).Len2));
                for (int i = 0; i < hits.Count; i++)
                {
                    var e = hits[i];
                    if (e.Dead) continue;
                    Damage(e, i < 3 ? dmg : dmg * 0.55f, s.Hero, s.Crit);
                    TryStun(e, s, 0f);
                    ApplySlow(e, s);
                    ApplyKnock(e, knock);
                }
                return;
            }
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e.Dead || (ground && e.Def.Flying)) continue;
                float rr = r + e.Def.Size * 0.25f;
                if ((e.Pos - p).Len2 > rr * rr) continue;
                Damage(e, dmg, s.Hero, s.Crit);
                TryStun(e, s, s.Ult ? 0.4f : 0f);
                ApplySlow(e, s);
                ApplyKnock(e, knock);
            }
        }

        /// <summary>克制关系：重甲减物理（吃披风无视物抗）、怕法术；飞行被射手克制。</summary>
        public static float Affinity(EnemyDef e, HeroDef h, float armorPen = 0f)
        {
            float m = 1f;
            if (h.Physical) m *= 1f - e.PhysResist * (1f - Math.Max(0f, Math.Min(0.85f, armorPen)));
            else m *= 1f + e.MagicWeak;
            if (h.Kind == Role.Archer) m *= 1f + e.ArcherWeak;
            return m;
        }

        void Damage(Enemy e, float dmg, HeroId h, bool crit)
        {
            if (e.Dead) return;
            var hd = Defs.Hero(h);
            var kit = HeroKits.Of(h);
            dmg *= Affinity(e.Def, hd, Lo.ArmorPen);
            if (hd.Physical && Stage.Affix != null && Stage.Affix.EnemyPhysResistAdd > 0f)
                dmg *= 1f - Stage.Affix.EnemyPhysResistAdd * (1f - Math.Max(0f, Math.Min(0.85f, Lo.ArmorPen)));
            if (crit)
            {
                float extraCrit = HeroCritMul(h) - Lo.CritDmg;
                if (extraCrit > 0.001f && Lo.CritDmg > 0.01f) dmg *= (Lo.CritDmg + extraCrit) / Lo.CritDmg;
            }
            // 1 级个人特性增伤（斩杀 / 猎禽 / 破马 / 精英虎威 / 控将）
            if (kit.Trait == TraitKind.LowHpDmg && e.Hp < e.MaxHp * 0.4f) dmg *= 1f + kit.TraitV;
            else if (kit.Trait == TraitKind.EliteBonus && e.Big) dmg *= 1f + kit.TraitV;
            else if (kit.Trait == TraitKind.FlyBonus && e.Def.Flying) dmg *= 1f + kit.TraitV;
            else if (kit.Trait == TraitKind.CavBonus && e.Mounted) dmg *= 1f + kit.TraitV;
            else if (kit.Trait == TraitKind.PriorityElite && (e.Big || e.Def.Flying)) dmg *= 1f + kit.TraitV;
            // 10 级本命绝技条件增伤（破势 / 状态追魂 / 关胜首领威压）
            if (HasSig(h))
            {
                if (kit.Sig == SigKind.HighHpBreak && e.Hp > e.MaxHp * 0.5f && e.Hp < e.MaxHp * 0.999f) dmg *= 1f + kit.SigV;
                else if (kit.Sig == SigKind.OnDebuff && (e.BurnT > 0 || e.SlowT > 0 || e.Stun > 0)) dmg *= 1f + kit.SigV;
                if (h == HeroId.GuanSheng && e.Def.IsBoss && SlotOf(h) != null) dmg *= 1f + kit.SigV2;
            }
            if (h == HeroId.ShiXiu && HasLv20(h) && Wall < WallMax * 0.5f) dmg *= 1.30f;
            if (e.Big) dmg *= 1f + Stat(h, Eff.Elite) + _bondElite;
            if (e.Def.Flying) dmg *= 1f + Stat(h, Eff.Fly) + _bondFlyCav + Lo.FlyDmg;
            if (e.Def.PhysResist > 0.05f && Lo.ArmorDmg > 0f) dmg *= 1f + Lo.ArmorDmg;
            if (e.Mounted) dmg *= 1f + Stat(h, Eff.Cav) + _bondFlyCav;
            if (e.SlowT > 0 || e.Stun > 0)
            {
                float sh = Stat(h, Eff.Shatter);
                dmg *= 1f + sh + Lo.ControlDmg;
                if (!crit && sh > 0 && _rng.Chance(0.20f)) { dmg *= Lo.CritDmg; crit = true; }
            }
            float exec = Stat(h, Eff.Exec);
            if (exec > 0 && e.Hp < e.MaxHp * 0.5f) dmg *= 1f + exec;
            if (Wave <= 3 && Lo.EarlyWaveDmg > 0) dmg *= 1f + Lo.EarlyWaveDmg;
            dmg *= MetaMul(e);
            // 汤隆在场特性「百炼锋芒」：暴击时全村暴击伤害小幅提升（纯白板 100% 暴击断言局无汤隆在场时不干扰）
            if (crit && SlotOf(HeroId.TangLong) != null && Lo.Crit < 0.99f)
            {
                var forge = HeroKits.Of(HeroId.TangLong);
                if (forge.Trait == TraitKind.CritDmgAura) dmg *= 1f + forge.TraitV;
            }
            Deal(e, dmg, h, crit, false);
            if (e.Dead) return;
            float burn = hd.Dot + Stat(h, Eff.Burn);
            if (kit.Trait == TraitKind.DotBonus) burn = burn > 0 ? burn * (1f + kit.TraitV) : kit.TraitV;
            if (burn > 0)
            {
                float dps = dmg * burn / Defs.BurnDur;
                if (e.BurnT <= 0) { e.BurnDps = dps; e.BurnTick = Defs.BurnEvery; }
                else e.BurnDps = Math.Max(e.BurnDps, dps);
                e.BurnT = Defs.BurnDur;
                e.BurnBy = h;
                if (hd.AntiHeal) e.AntiHeal = true;
            }
            float vuln = Stat(h, Eff.Vuln);
            if (kit.Trait == TraitKind.ZoneVuln)
            {
                float zv = h == HeroId.ZhuWu && HasLv20(h) ? 0.22f : kit.TraitV;
                vuln = Math.Max(vuln, zv);
            }
            if (vuln > 0)
            {
                e.Vuln = e.VulnT > 0 ? Math.Max(e.Vuln, vuln) : vuln;
                e.VulnT = Math.Max(e.VulnT, kit.Trait == TraitKind.ZoneVuln && Stat(h, Eff.Vuln) <= 0 ? (h == HeroId.ZhuWu && HasLv20(h) ? 4f : 2.5f) : Defs.VulnDur);
            }
            if (!e.Dead && !_inReaction)
                TryElementReaction(e, dmg, h);
        }

        /// <summary>
        /// v1.4.0 Sprint D2：村口三系元素反应联招（单目标 5.2s/6.0s 内置冷却防刷屏防膨胀、_inReaction 严禁递归）：
        /// 1) 雷火轰鸣（火+电）：+27% 范围爆裂并震晕小怪 0.2s（首领免晕）；
        /// 2) 火借风势（火+风，双向对称）：+22% 烈焰旋风范围伤并扩散灼烧至周边外星军；
        /// 3) 水雷感电（水寒+电）：2 链跃动电弧 +20% 雷伤 + 3s 10% 易伤。
        /// </summary>
        void TryElementReaction(Enemy e, float dmg, HeroId h)
        {
            bool isFire = Defs.HeroHasFire(h);
            bool isWind = Defs.HeroHasWind(h);
            bool isThunder = Defs.HeroHasThunder(h);
            bool isWater = Defs.HeroHasWaterFrost(h);
            if (!isFire && !isWind && !isThunder && !isWater) return;

            bool hasFire = e.BurnT > 0f || e.FireT > 0f;
            bool hasWind = e.WindT > 0f;
            bool hasShock = e.ShockT > 0f;
            bool hasWet = e.WetT > 0f || e.SlowT > 0f;
            bool triggered = false;

            if (e.ReactCd <= 0f)
            {
                float reactMul = Math.Max(1f, Lo.ReactionDmgMul)
                    * (Lo.HeroBreak35 != null && Lo.HeroBreak35[(int)h] ? 1.25f : 1f)
                    * (Stage.Affix != null && Stage.Affix.AllReactMul > 0f ? Stage.Affix.AllReactMul : 1f);
                float cdMul = Stage.Affix != null && Stage.Affix.ReactCdMul > 0f ? Stage.Affix.ReactCdMul : 1f;
                _inReaction = true;
                try
                {
                    if ((hasFire && isThunder) || (hasShock && isFire))
                    {
                        triggered = true;
                        e.ReactCd = 5.2f * cdMul;
                        e.ShockT = 0f;
                        e.FireT = 0f;
                        float afMul = Stage.Affix != null && Stage.Affix.FireThunderMul > 0f ? Stage.Affix.FireThunderMul : 1f;
                        float rd = Math.Max(6f, dmg * 0.27f * reactMul * afMul);
                        int hit = 0;
                        for (int i = 0; i < Enemies.Count && hit < 3; i++)
                        {
                            var t = Enemies[i];
                            if (t.Dead || t.Diving || t.Escaped) continue;
                            if (V2.Dist(t.Pos, e.Pos) > 1.45f) continue;
                            Deal(t, rd, h, false, false, false);
                            if (!t.Dead && !t.Def.IsBoss)
                            {
                                t.Stun = Math.Max(t.Stun, 0.20f);
                            }
                            hit++;
                        }
                        ReactionCount++;
                        ReactionHits[(int)Defs.ElementReactKind.FireThunder]++;
                        Events.Add(new BattleEvent
                        {
                            Type = Ev.ElementReact, Slot = (int)Defs.ElementReactKind.FireThunder,
                            Value = (int)Math.Round(rd), Pos = e.Pos, From = e.Pos, Radius = 1.45f, Hero = h, EnemyId = e.Id,
                        });
                    }
                    else if ((hasFire && isWind) || (hasWind && isFire))
                    {
                        triggered = true;
                        e.ReactCd = 6.0f * cdMul;
                        e.WindT = 0f;
                        e.FireT = 0f;
                        float afMul = Stage.Affix != null && Stage.Affix.FireWindMul > 0f ? Stage.Affix.FireWindMul : 1f;
                        float rd = Math.Max(5f, dmg * 0.22f * reactMul * afMul);
                        float spreadDps = Math.Max(e.BurnDps * 0.65f, rd * 0.10f);
                        HeroId burnSrc = e.BurnT > 0f ? e.BurnBy : h;
                        int hit = 0;
                        for (int i = 0; i < Enemies.Count && hit < 3; i++)
                        {
                            var t = Enemies[i];
                            if (t.Dead || t.Diving || t.Escaped) continue;
                            if (V2.Dist(t.Pos, e.Pos) > 1.65f) continue;
                            Deal(t, rd, h, false, false, false);
                            if (!t.Dead)
                            {
                                t.BurnT = Math.Max(t.BurnT, 2.5f);
                                t.BurnDps = Math.Max(t.BurnDps, spreadDps);
                                if (t.BurnTick <= 0f) t.BurnTick = Defs.BurnEvery;
                                t.BurnBy = burnSrc;
                            }
                            hit++;
                        }
                        ReactionCount++;
                        ReactionHits[(int)Defs.ElementReactKind.FireWind]++;
                        Events.Add(new BattleEvent
                        {
                            Type = Ev.ElementReact, Slot = (int)Defs.ElementReactKind.FireWind,
                            Value = (int)Math.Round(rd), Pos = e.Pos, From = e.Pos, Radius = 1.65f, Hero = h, EnemyId = e.Id,
                        });
                    }
                    else if ((hasWet && isThunder) || (hasShock && isWater))
                    {
                        triggered = true;
                        e.ReactCd = 6.0f * cdMul;
                        e.WetT = 0f;
                        e.ShockT = 0f;
                        float afMul = Stage.Affix != null && Stage.Affix.WaterThunderMul > 0f ? Stage.Affix.WaterThunderMul : 1f;
                        float rd = Math.Max(5f, dmg * 0.20f * reactMul * afMul);
                        Deal(e, rd, h, false, false, false);
                        if (!e.Dead)
                        {
                            e.Vuln = e.VulnT > 0f ? Math.Max(e.Vuln, 0.10f) : 0.10f;
                            e.VulnT = Math.Max(e.VulnT, 3.0f);
                        }
                        V2 chainEnd = e.Pos;
                        int chained = 0;
                        for (int i = 0; i < Enemies.Count && chained < 2; i++)
                        {
                            var t = Enemies[i];
                            if (t == e || t.Dead || t.Diving || t.Escaped) continue;
                            if (V2.Dist(t.Pos, e.Pos) > 2.30f) continue;
                            Deal(t, rd, h, false, false, false);
                            if (!t.Dead)
                            {
                                t.Vuln = t.VulnT > 0f ? Math.Max(t.Vuln, 0.10f) : 0.10f;
                                t.VulnT = Math.Max(t.VulnT, 3.0f);
                            }
                            chainEnd = t.Pos;
                            chained++;
                        }
                        ReactionCount++;
                        ReactionHits[(int)Defs.ElementReactKind.WaterThunder]++;
                        Events.Add(new BattleEvent
                        {
                            Type = Ev.ElementReact, Slot = (int)Defs.ElementReactKind.WaterThunder,
                            Value = (int)Math.Round(rd), Pos = e.Pos, From = chainEnd, Radius = chained + 1, Hero = h, EnemyId = e.Id,
                        });
                    }
                }
                finally
                {
                    _inReaction = false;
                }
            }

            if (e.Dead || triggered) return;
            if (isFire) e.FireT = Math.Max(e.FireT, 4.0f);
            if (isWind) e.WindT = Math.Max(e.WindT, 4.0f);
            if (isThunder) e.ShockT = Math.Max(e.ShockT, 4.0f);
            if (isWater) e.WetT = Math.Max(e.WetT, 4.5f);
        }

        /// <summary>灼烧/中毒每半秒跳一次；破绽与元素附着/反应冷却倒计时。</summary>
        void UpdateDots(float dt)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e.Dead) continue;
                if (e.VulnT > 0) e.VulnT -= dt;
                if (e.FireT > 0) e.FireT -= dt;
                if (e.WindT > 0) e.WindT -= dt;
                if (e.WetT > 0) e.WetT -= dt;
                if (e.ShockT > 0) e.ShockT -= dt;
                if (e.ReactCd > 0) e.ReactCd -= dt;
                if (e.BurnT <= 0) continue;
                e.BurnT -= dt;
                e.BurnTick -= dt;
                if (e.BurnTick > 0) continue;
                e.BurnTick += Defs.BurnEvery;
                Deal(e, e.BurnDps * Defs.BurnEvery, e.BurnBy, false, false, true);
            }
        }

        /// <summary>局外对精英/首领专属加成（全村增伤 Lo.DmgMul 已统一计入面板攻击 HeroDmgMul 与 LordPower）。</summary>
        float MetaMul(Enemy e) => e.Def.IsBoss ? Lo.BossDmg : e.Def.Rank == EnemyRank.Elite ? Lo.EliteDmg : 1f;

        /// <summary>村长剑气：物理伤害，不吃乡亲强化。</summary>
        void DamageLord(Enemy e, float dmg, bool crit)
        {
            if (e.Dead) return;
            if (e.Big) dmg *= Lo.LordBig;
            Deal(e, dmg * (1f - e.Def.PhysResist) * MetaMul(e), Lineup[0], crit, true);
        }

        void Deal(Enemy e, float dmg, HeroId h, bool crit, bool lord, bool dot = false)
        {
            if (e.Diving) return;
            if (e.RageT > 0) dmg *= 0.5f;
            if (e.VulnT > 0) dmg *= 1f + e.Vuln;
            if (e.Guard > 0 && !dot)
            {
                e.Guard--;
                e.HitT = 0.12f;
                Events.Add(new BattleEvent { Type = Ev.Guard, Pos = e.Pos, EnemyId = e.Id, Value = e.Guard });
                return;
            }
            if (!dot && e.Def.Kind == EnemyKind.Scout && e.AbilT <= 0 && !e.Attacking && _rng.Chance(0.25f))
            {
                e.AbilT = 1.5f;
                e.Pos.Y = Math.Max(e.Def.StopY, e.Pos.Y - 1.2f);
                float sm = Layout.RoadMaxX(e.Pos.Y, e.Def.Size);
                e.Pos.X = M.Clamp(e.Pos.X + _rng.Range(-0.75f, 0.75f), -sm, sm);
                Events.Add(new BattleEvent { Type = Ev.Blink, Pos = e.Pos, EnemyId = e.Id });
                return;
            }
            if (e.Def.Kind == EnemyKind.Berserker && !e.Raged && e.Hp - dmg < e.MaxHp * 0.3f)
            {
                e.Raged = true;
                e.RageT = 2f;
                dmg = Math.Min(dmg, e.Hp - 1f);
                Events.Add(new BattleEvent { Type = Ev.Berserk, Pos = e.Pos, EnemyId = e.Id });
            }
            if (e.Shield > 0)
            {
                float a = Math.Min(e.Shield, dmg);
                e.Shield -= a;
                dmg -= a;
                if (dmg <= 0) { e.HitT = 0.12f; return; }
            }
            float dealt = Math.Min(dmg, e.Hp);
            e.Hp -= dmg;
            if (!dot) e.HitT = 0.12f;
            if (lord) LordDamage += dealt;
            else DamageBy[(int)h] += dealt;
            Events.Add(new BattleEvent { Type = Ev.Damage, Pos = e.Pos, Value = (int)Math.Ceiling(dmg), Hero = h, Crit = crit, EnemyId = e.Id, Shot = lord ? ShotKind.Slash : default });
            if (BoonCritBurn && crit && !dot && !lord && !_inBoonSplash && dmg > 1f)
            {
                _inBoonSplash = true;
                float splash = dmg * 0.24f;
                int hitCount = 0;
                for (int si = 0; si < Enemies.Count && hitCount < 3; si++)
                {
                    var o = Enemies[si];
                    if (o == e || o.Dead || o.Escaped) continue;
                    if ((o.Pos - e.Pos).Len <= 1.55f)
                    {
                        Deal(o, splash, h, false, false, true);
                        hitCount++;
                    }
                }
                _inBoonSplash = false;
            }
            if (e.Hp > 0)
            {
                if ((e.Def.IsBoss || e.IsStageLeader) && Stage.Mode != StageMode.Escort)
                {
                    var eco = Balance.Current.Economy;
                    while ((e.BossDrops == 0 && eco.BossDropHp1 > 0f && e.Hp <= e.MaxHp * eco.BossDropHp1)
                        || (e.BossDrops == 1 && eco.BossDropHp2 > 0f && e.Hp <= e.MaxHp * eco.BossDropHp2))
                    {
                        e.BossDrops++;
                        int pCoin = Defs.BossPhaseDropCoin(Wave);
                        if (pCoin > 0)
                        {
                            Coins += pCoin;
                            CoinsFromBossPhase += pCoin;
                            Emit(Ev.Coin, e.Pos, -1, pCoin);
                        }
                    }
                }
                return;
            }
            e.Dead = true;
            Kills++;
            Combo++;
            if (Combo > MaxCombo) MaxCombo = Combo;
            ComboT = ComboWindowSec;
            for (int ti = ComboMilestones.Length - 1; ti >= 0; ti--)
            {
                if (Combo >= ComboMilestones[ti] && ComboTier < ti + 1)
                {
                    ComboTier = ti + 1;
                    if (ComboTier >= 2) ComboFrenzyT = ComboTier >= 4 ? 6.0f : ComboTier == 3 ? 5.0f : 4.0f;
                    Emit(Ev.ComboMilestone, e.Pos, ComboTier, Combo, h);
                    break;
                }
            }
            int coin = Defs.KillCoin(e.Def, Wave, CoinAura);
            // 普通关第4波守关主精英对齐原第4波统领基础赏银，保证玩家单局经济曲线一分不少
            if (e.IsStageLeader && !e.Def.IsBoss)
            {
                var eco = Balance.Current.Economy;
                int leadBase = (int)Math.Round(340f * eco.BigKillCoinMul * (1f + CoinAura));
                if (leadBase > coin) coin = leadBase;
            }
            if (e.Def.Rank == EnemyRank.Elite && Lo.EliteCoinBonus > 0f)
                coin = (int)Math.Round(coin * (1f + Lo.EliteCoinBonus));
            Coins += coin;
            CoinsFromKills += coin;
            Events.Add(new BattleEvent { Type = Ev.Kill, Pos = e.Pos, Value = coin, EnemyId = e.Id, Hero = h });
            if (e.BurnT > 0 && (Stat(e.BurnBy, Eff.Burn) > 1.0f || (_awakened[(int)e.BurnBy] && Defs.Hero(e.BurnBy).Element == "火系")))
            {
                Events.Add(new BattleEvent { Type = Ev.Explode, Pos = e.Pos, EnemyId = e.Id, Radius = 1.35f, Value = 2, Hero = e.BurnBy });
                Splash(new Shot { Hero = e.BurnBy }, e.Pos, 1.35f, Math.Max(e.BurnDps * 1.65f, HeroAtk(e.BurnBy, 1) * 1.15f), 0.16f);
            }
            switch (e.Def.Kind)
            {
                case EnemyKind.Porter:
                    PortersKilled++;
                    Events.Add(new BattleEvent { Type = Ev.PorterKilled, Pos = e.Pos, EnemyId = e.Id });
                    break;
                case EnemyKind.FireBomb:
                    Events.Add(new BattleEvent { Type = Ev.Explode, Pos = e.Pos, EnemyId = e.Id, Radius = 1.3f });
                    Splash(new Shot { Hero = h }, e.Pos, 1.3f, e.MaxHp * 3f, 0.3f);
                    break;
                case EnemyKind.Brute:
                    _bruteDrops.Add(e.Pos);
                    break;
                case EnemyKind.GiantBrute:
                    _giantBruteDrops.Add(e.Pos);
                    break;
            }
            if (e.Def.Rank == EnemyRank.Elite) ElitesKilled++;
            if (e.Def.IsBoss) BossesKilled++;
            // 生辰纲：单局仅第4波守关首领或普通关第4波守关主精英倒下掉唯一一次（真实随机摇奖，不再写死必中全同色），第9波压轴精英只掉赏银。
            if ((e.Def.IsBoss || e.IsStageLeader) && Stage.Mode != StageMode.Escort && _treasureDropped == 0)
            {
                _treasureDropped++;
                PendingReels++;
                Events.Add(new BattleEvent { Type = Ev.Treasure, Pos = e.Pos, EnemyId = e.Id, Value = 0 });
            }
        }

        // ---------------- 村长技能 ----------------

        public float LordPower => Lo.Atk * Lo.LordPct * Lo.LordMul * (Lo.DmgMul + Math.Min(5, LordCastStacks) * Lo.LordCastDmgStack) * (Lo.ModeDmgMul + _mainStageDmg);
        /// <summary>天书连斩时每道剑气间隔秒数。</summary>
        public const float LordHitGap = 0.45f;

        void UpdateLord(float dt)
        {
            LordT -= dt;
            if (LordT > 0) return;
            float wide = Math.Max(1f, Lo.LordWideMul);
            float maxR = Layout.HalfW * wide;
            var pool = new List<Enemy>();
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Escaped) continue;
                bool inRange = wide > 1.01f
                    ? (e.Pos.Y >= Layout.WallRowY - 0.1f && (e.Pos - Layout.LordOrigin).Len <= maxR)
                    : Layout.InLordRange(e.Pos);
                if (inRange) pool.Add(e);
            }
            // 一直等的话，冷却圈会停在满圈上，看起来像卡住。过了宽限就空过这一轮，圈按下一轮冷却重新转。
            if (pool.Count == 0 && LordT > -Defs.LordHold) return;
            LordDur = Math.Max(0.5f, Lo.LordCd);
            LordT = LordDur;
            if (pool.Count == 0) return;
            var origin = Layout.LordOrigin;
            var aim = LordCrowdAim(pool);
            LordCasts++;
            if (Lo.LordCastDmgStack > 0f && LordCastStacks < 5) LordCastStacks++;
            int hits = Math.Max(1, Lo.LordHits);
            for (int k = 0; k < hits; k++)
                Shots.Add(new Shot
                {
                    Id = _nextId++, Kind = ShotKind.Slash, From = origin, To = aim, TargetId = -1,
                    T = -k * LordHitGap,
                    Dur = Layout.LordFlightTime * wide + 0.04f,
                    Damage = LordPower, Ult = true,
                    Scale = wide,
                    Split = k == 2 && Lo.LordThirdCrit, // 第 3 道剑气必暴标记
                    Stun = Lo.LordStun, StunChance = Lo.LordStun > 0 ? 1f : 0f,
                });
            Events.Add(new BattleEvent { Type = Ev.LordSkill, Pos = origin, From = aim, Slot = hits, Value = LordCasts, EnemyId = Lo.WeaponSkin });
            // 阶段三 · 村长法相大招：每 2 次挥剑自动降临专属法相威能
            if (Lo.LordSkin > 0 && LordCasts % 2 == 0)
                TriggerLordAvatar(aim);
        }

        void TriggerLordAvatar(V2 aim)
        {
            if (AvatarStacks < 5) AvatarStacks++;
            var center = new V2(0f, Layout.StopY + 3.2f);
            if (Lo.LordSkin == 1)
            {
                // 雪乡棉袄 · 冷库寒流：冻结前排 + 全村终伤叠层；配液氮冰筒冻时 1.2s -> 1.8s
                float freezeDur = Lo.WeaponSkin == 1 ? 1.8f : 1.2f;
                float dmg = Lo.Atk * 1.4f * Lo.DmgMul;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e.Dead || e.Escaped || e.Pos.Y > Layout.StopY + 7.5f) continue;
                    DamageLord(e, dmg, false);
                    if (!e.Dead)
                    {
                        e.SlowT = Math.Max(e.SlowT, 3.0f);
                        if (!e.Def.IsBoss) e.Stun = Math.Max(e.Stun, freezeDur);
                    }
                }
            }
            else if (Lo.LordSkin == 2)
            {
                // 红火村长 · 辣椒火箭：全屏 220% 爆燃 + 5s 灼烧 + 全村攻速叠层；配烈焰喇叭对灼烧怪 +35%
                float baseDmg = Lo.Atk * 2.2f * Lo.DmgMul;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e.Dead || e.Escaped) continue;
                    float d = baseDmg * (Lo.WeaponSkin == 2 && e.BurnT > 0f ? 1.35f : 1f);
                    DamageLord(e, d, false);
                    if (!e.Dead)
                    {
                        e.BurnT = Math.Max(e.BurnT, 5f);
                        e.BurnDps = Math.Max(e.BurnDps, baseDmg * 0.16f);
                        if (e.BurnTick <= 0f) e.BurnTick = Defs.BurnEvery;
                        e.BurnBy = Lineup[0];
                    }
                }
            }
            else if (Lo.LordSkin == 3)
            {
                // 星际村长 · 拖拉机冲锋：全屏击退 + 18% 易伤 6s + 全村终伤叠层；配高压电喇叭追加 2 道锁首领天雷
                float baseDmg = Lo.Atk * 1.8f * Lo.DmgMul;
                Enemy topTarget = null;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e.Dead || e.Escaped) continue;
                    e.Pos = new V2(e.Pos.X, Math.Min(Layout.SpawnY - 0.5f, e.Pos.Y + (e.Def.IsBoss ? 0.45f : 1.35f)));
                    e.Vuln = Math.Max(e.Vuln, 0.18f);
                    e.VulnT = Math.Max(e.VulnT, 6f);
                    DamageLord(e, baseDmg, false);
                    if (!e.Dead && (topTarget == null || (e.Def.IsBoss && !topTarget.Def.IsBoss) || e.Hp > topTarget.Hp))
                        topTarget = e;
                }
                if (Lo.WeaponSkin == 3 && topTarget != null && !topTarget.Dead)
                {
                    float bolt = Lo.Atk * 2.4f * Lo.DmgMul;
                    for (int k = 0; k < 2 && !topTarget.Dead; k++)
                    {
                        DamageLord(topTarget, bolt, true);
                        Events.Add(new BattleEvent { Type = Ev.Hit, Shot = ShotKind.Lightning, From = new V2(topTarget.Pos.X, topTarget.Pos.Y + 3.2f), Pos = topTarget.Pos, Hero = Lineup[0] });
                    }
                }
            }
            else if (Lo.LordSkin == 4)
            {
                // 星际大村长 · 星际村帅印：全屏 240% 震场 + 24% 破甲 6s + 终伤/攻速双叠层；配星核太阿杖引爆元素印记并回墙 3%
                float baseDmg = Lo.Atk * 2.4f * Lo.DmgMul;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e.Dead || e.Escaped) continue;
                    e.Pos = new V2(e.Pos.X, Math.Min(Layout.SpawnY - 0.5f, e.Pos.Y + (e.Def.IsBoss ? 0.55f : 1.50f)));
                    e.Vuln = Math.Max(e.Vuln, 0.24f);
                    e.VulnT = Math.Max(e.VulnT, 6f);
                    bool hasMark = e.FireT > 0f || e.WindT > 0f || e.WetT > 0f || e.ShockT > 0f || e.BurnT > 0f;
                    float d = baseDmg * (Lo.WeaponSkin == 4 && hasMark ? 1.65f : 1f);
                    DamageLord(e, d, Lo.WeaponSkin == 4 && hasMark);
                }
                if (Lo.WeaponSkin == 4 && Wall > 0f && Wall < WallMax)
                    HealWall(WallMax * 0.03f, new V2(0, Layout.WallRowY), Lineup[0]);
            }
            Events.Add(new BattleEvent { Type = Ev.LordAvatar, Slot = Lo.LordSkin, Value = AvatarStacks, Pos = center });
        }

        // ---------------- 村口防线机关（6 大水浒机关：自动触发 + 主动释放） ----------------

        public bool CanCastMech(int slotIdx)
        {
            if (Phase != Phase.Running || Lo.MechIds == null || slotIdx < 0 || slotIdx >= Lo.MechIds.Length) return false;
            int mid = Lo.MechIds[slotIdx];
            if (mid < 0 || mid >= Meta.MechCount || !Meta.CastleMechs[mid].Active) return false;
            return MechCd[slotIdx] <= 0.01f;
        }

        public bool CastMech(int slotIdx)
        {
            if (!CanCastMech(slotIdx)) return false;
            int mid = Lo.MechIds[slotIdx];
            int lv = slotIdx < Lo.MechLvs.Length ? Lo.MechLvs[slotIdx] : 1;
            var def = Meta.CastleMechs[mid];
            MechDur[slotIdx] = def.Cooldown;
            MechCd[slotIdx] = def.Cooldown;

            if (mid == Meta.MechFlag)
            {
                _mechFlagLv = lv;
                _mechFlagT = 8f;
                _mechFlagSpd = 0.23f + 0.02f * lv;
                _mechFlagCrit = 0.09f + 0.01f * lv;
                if (lv >= 5)
                {
                    foreach (var h in Lineup)
                        UltTimer[(int)h] = Math.Max(0.05f, UltTimer[(int)h] - 3f);
                }
                Events.Add(new BattleEvent { Type = Ev.CastleMech, Slot = mid, Value = lv, Pos = new V2(0, Layout.WallRowY + 0.6f), Radius = 8f });
                return true;
            }
            if (mid == Meta.MechCannon)
            {
                _cannonLv = lv;
                _cannonLeft = 6 + lv / 2;
                _cannonTick = 0.05f;
                Events.Add(new BattleEvent { Type = Ev.CastleMech, Slot = mid, Value = lv, Pos = new V2(0, Layout.WallRowY + 1.2f), Radius = 2.2f });
                return true;
            }
            if (mid == Meta.MechHook)
            {
                var center = new V2(0f, Layout.StopY + 2.2f);
                float dmg = Lo.Atk * (1.3f + 0.18f * lv) * Lo.DmgMul;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e.Dead || e.Escaped || e.Pos.Y > Layout.StopY + 6.8f) continue;
                    if (!e.Def.IsBoss)
                        e.Pos = new V2(center.X + _rng.Range(-0.45f, 0.45f), center.Y + _rng.Range(-0.35f, 0.35f));
                    e.Shield = 0f;
                    e.Guard = 0;
                    if (lv >= 5) { e.Vuln = Math.Max(e.Vuln, 0.20f); e.VulnT = Math.Max(e.VulnT, 6f); }
                    if (lv >= 10) e.Stun = Math.Max(e.Stun, e.Def.IsBoss ? 0.5f : 1.5f);
                    DamageLord(e, dmg, false);
                }
                Events.Add(new BattleEvent { Type = Ev.CastleMech, Slot = mid, Value = lv, Pos = center, Radius = 3.2f });
                return true;
            }
            return false;
        }

        void UpdateMechs(float dt)
        {
            if (_mechFlagT > 0f) _mechFlagT = Math.Max(0f, _mechFlagT - dt);
            if (_drumMergeT > 0f) _drumMergeT = Math.Max(0f, _drumMergeT - dt);
            if (_mechShieldInvT > 0f)
            {
                _mechShieldInvT -= dt;
                if (_mechShieldInvT <= 0f)
                {
                    _mechShieldInvT = 0f;
                    if (_mechShieldLv >= 10 && WallMax > 0f)
                    {
                        float add = WallMax * 0.18f;
                        WallShield += add;
                        WallShieldMax = Math.Max(WallShieldMax, WallShield);
                    }
                }
            }
            if (MechCd != null)
            {
                for (int i = 0; i < MechCd.Length; i++)
                    if (MechCd[i] > 0f) MechCd[i] = Math.Max(0f, MechCd[i] - dt);
            }
            // 村口礼花炮多轮轰炸
            if (_cannonLeft > 0)
            {
                _cannonTick -= dt;
                if (_cannonTick <= 0f)
                {
                    _cannonTick = 0.45f;
                    _cannonLeft--;
                    var target = Densest(99f, false);
                    if (target != null)
                    {
                        var pos = target.Pos;
                        float rad = 1.85f;
                        float baseDmg = Lo.Atk * (1.8f + 0.22f * _cannonLv) * Lo.DmgMul;
                        bool lastShot = _cannonLeft == 0 && _cannonLv >= 10;
                        for (int i = 0; i < Enemies.Count; i++)
                        {
                            var e = Enemies[i];
                            if (e.Dead || e.Escaped || (e.Pos - pos).Len > rad) continue;
                            float d = baseDmg * (_cannonLv >= 5 && e.Big ? 1.5f : 1f);
                            DamageLord(e, d, lastShot);
                            if (!e.Dead)
                            {
                                e.BurnT = Math.Max(e.BurnT, 5f);
                                e.BurnDps = Math.Max(e.BurnDps, baseDmg * 0.16f);
                                if (e.BurnTick <= 0f) e.BurnTick = Defs.BurnEvery;
                                e.BurnBy = Lineup[0];
                                if (lastShot) e.Stun = Math.Max(e.Stun, e.Def.IsBoss ? 0.5f : 1.5f);
                            }
                        }
                        Events.Add(new BattleEvent { Type = Ev.Explode, Pos = pos, Radius = lastShot ? 2.4f : rad, Value = 0 });
                    }
                }
            }
            // 地刺减速带每 14 秒自动震荡
            if (_mechTrapLv > 0)
            {
                _mechTrapT -= dt;
                if (_mechTrapT <= 0f)
                {
                    _mechTrapT = Meta.CastleMechs[Meta.MechTrap].Cooldown;
                    float maxY = Layout.StopY + (_mechTrapLv >= 5 ? 4.5f : 3.2f);
                    float dmg = Lo.Atk * (1.1f + 0.15f * _mechTrapLv) * Lo.DmgMul;
                    float stun = 1.4f + (_mechTrapLv >= 5 ? 0.6f : 0f);
                    bool any = false;
                    for (int i = 0; i < Enemies.Count; i++)
                    {
                        var e = Enemies[i];
                        if (e.Dead || e.Escaped || e.Def.Flying || e.Pos.Y > maxY) continue;
                        any = true;
                        DamageLord(e, dmg, false);
                        if (!e.Dead)
                        {
                            e.Stun = Math.Max(e.Stun, e.Def.IsBoss ? stun * 0.35f : stun);
                            e.SlowT = Math.Max(e.SlowT, 5f);
                            if (_mechTrapLv >= 10) { e.Vuln = Math.Max(e.Vuln, 0.15f); e.VulnT = Math.Max(e.VulnT, 60f); }
                        }
                    }
                    if (any)
                        Events.Add(new BattleEvent { Type = Ev.CastleMech, Slot = Meta.MechTrap, Value = _mechTrapLv, Pos = new V2(0, Layout.StopY + 1.4f), Radius = maxY - Layout.StopY });
                }
            }
        }

        /// <summary>半圆里最密的一团人的中心。人少的那一侧即使更近也不抢剑气。</summary>
        static V2 LordCrowdAim(List<Enemy> pool)
        {
            var origin = Layout.LordOrigin;
            Enemy best = pool[0];
            int bestN = -1;
            float bestD = float.MaxValue;
            foreach (var a in pool)
            {
                int n = 0;
                foreach (var b in pool)
                    if ((a.Pos - b.Pos).Len2 <= 2.25f) n++;
                float d = (a.Pos - origin).Len2;
                if (n > bestN || (n == bestN && d < bestD)) { bestN = n; bestD = d; best = a; }
            }
            float sx = 0f, sy = 0f;
            int c = 0;
            foreach (var b in pool)
                if ((b.Pos - best.Pos).Len2 <= 2.25f) { sx += b.Pos.X; sy += b.Pos.Y; c++; }
            return new V2(sx / c, sy / c);
        }

        // ---------------- 大招 ----------------

        void UpdateUlts(float dt)
        {
            foreach (var hero in Lineup)
            {
                int h = (int)hero;
                if (!HasUlt(hero)) continue;
                var best = SlotOf(hero);
                if (best == null || best.Unit.Stun > 0) continue;
                UltTimer[h] -= dt * HeroSpeedMul(hero) * (1f + ChargeAura);
                if (UltTimer[h] > 0 || Enemies.Count == 0) continue;
                var def = Defs.Hero(hero);
                if (def.Ult == UltKind.Heal && Wall > WallMax * 0.85f && !AnyStunned()) { UltTimer[h] = 0.5f; continue; }
                var c = Densest(def.Melee ? Layout.StopY + HeroRange(hero) : 99f, def.Melee);
                if (c == null) { UltTimer[h] = 0.5f; continue; }
                UltTimer[h] = UltCd(hero);
                CastUlt(hero, best, c);
            }
        }

        bool AnyStunned()
        {
            foreach (var s in Slots) if (s.Unit != null && s.Unit.Stun > 0) return true;
            return false;
        }

        Enemy Densest(float maxY, bool ground)
        {
            Enemy best = null;
            int bestN = -1;
            foreach (var a in Enemies)
            {
                if (a.Dead || a.Pos.Y > maxY || a.Pos.Y > Layout.EngageY - 0.3f || (ground && a.Def.Flying)) continue;
                int n = 0;
                foreach (var b in Enemies)
                    if (!b.Dead && (a.Pos - b.Pos).Len2 < 2.25f) n++;
                if (a.Big) n += 4;
                if (n > bestN) { bestN = n; best = a; }
            }
            return best;
        }

        List<Enemy> FrontTargets()
        {
            var targets = new List<Enemy>(Enemies);
            targets.RemoveAll(e => e.Dead || e.Pos.Y > Layout.EngageY - 0.3f);
            targets.Sort((a, b) => a.Pos.Y.CompareTo(b.Pos.Y));
            return targets;
        }

        /// <summary>首领 &gt; 精英 &gt; 血最多（分级比较，彻底避免后期亿级血量淹没常量偏移）。</summary>
        Enemy Strongest()
        {
            Enemy best = null;
            int bestTier = -1;
            float bestHp = -1f;
            foreach (var e in Enemies)
            {
                if (e.Dead || e.Pos.Y > Layout.EngageY - 0.3f) continue;
                int tier = e.Def.IsBoss ? 2 : e.Big ? 1 : 0;
                if (tier > bestTier || (tier == bestTier && e.Hp > bestHp))
                {
                    bestTier = tier;
                    bestHp = e.Hp;
                    best = e;
                }
            }
            return best;
        }

        void CastUlt(HeroId hero, Slot from, Enemy focus)
        {
            var u = from.Unit;
            var def = u.Def;
            float power = UltPower(hero, u.Star) * def.UltCoef;
            float boost = 1f + Stat(hero, Eff.UltPow);
            var at = focus.Pos;
            Events.Add(new BattleEvent { Type = Ev.Ult, Slot = from.Index, Hero = hero, Pos = at, Value = u.Star });
            switch (def.Ult)
            {
                case UltKind.Thunder:
                {
                    if (HasLv20(hero)) _ultHaste[(int)hero] = 6f;
                    var targets = FrontTargets();
                    float tDur = ShotDur(ShotKind.Lightning, 0f) * 0.85f;
                    for (int i = 0; i < def.UltN; i++)
                    {
                        V2 p = i == 0 ? at : targets.Count > 0 ? targets[_rng.Int(Math.Min(targets.Count, 14))].Pos : at;
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Lightning, Hero = hero, From = p + new V2(0, 6), To = p, T = -i * 0.20f,
                            Dur = tDur, Damage = power, Radius = def.UltRadius, Stun = def.UltStun, StunChance = 1f, Ult = true,
                        });
                    }
                    break;
                }
                case UltKind.Frost:
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Frost, Hero = hero, From = from.Pos, To = at,
                        Dur = ShotDur(ShotKind.Wind, V2.Dist(from.Pos, at)) * 0.80f,
                        Damage = power, Radius = def.UltRadius, Stun = def.UltStun, Ult = true,
                    });
                    break;
                case UltKind.Sweep:
                    for (int i = 0; i < def.UltN; i++)
                    {
                        var p = new V2(-3.6f + i * 7.2f / Math.Max(1, def.UltN - 1), Layout.StopY + 1.1f);
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Slam, Hero = hero, From = from.Pos, To = p, T = -i * 0.12f,
                            Dur = ShotDur(ShotKind.Slam, V2.Dist(from.Pos, p)) * 0.65f,
                            Damage = power, Radius = 1.5f, Knock = 1.2f, Ult = true,
                        });
                    }
                    if (hero == HeroId.LuJunyi && HasLv20(hero))
                    {
                        for (int k = -1; k <= 1; k += 2)
                            Shots.Add(new Shot
                            {
                                Id = _nextId++, Kind = ShotKind.Qi, Hero = hero,
                                From = new V2(k * 1.1f, Layout.StopY + 0.6f), To = new V2(k * 1.1f, Layout.EngageY),
                                T = -0.25f, Dur = ShotDur(ShotKind.Qi, 0f), Damage = power * 0.7f, Radius = 0.9f, Ult = true,
                            });
                    }
                    if (hero == HeroId.GuanSheng && HasLv20(hero))
                    {
                        foreach (var e in Enemies)
                            if (!e.Dead && !e.Big && e.Pos.Y <= Layout.StopY + 2.8f && e.Hp <= e.MaxHp * 0.12f)
                                Deal(e, e.Hp + 1f, hero, true, false);
                    }
                    break;
                case UltKind.Haste:
                    HasteT = Math.Max(HasteT, 8f * boost);
                    HasteMul = Math.Max(HasteMul, 1.6f);
                    if (HasLv20(hero))
                        foreach (var s in Slots) if (s.Unit != null) s.Unit.Cd *= 0.80f;
                    break;
                case UltKind.Heal:
                    HealWall(WallMax * def.UltCoef * boost * (0.9f + 0.1f * u.Star), from.Pos, hero);
                    foreach (var s in Slots) if (s.Unit != null) s.Unit.Stun = 0;
                    break;
                case UltKind.Bind:
                {
                    var targets = new List<Enemy>(Enemies);
                    targets.RemoveAll(e => e.Dead || e.Pos.Y > Layout.EngageY - 0.3f);
                    targets.Sort((a, b) => (b.Big ? 1 : 0).CompareTo(a.Big ? 1 : 0) != 0 ? (b.Big ? 1 : 0).CompareTo(a.Big ? 1 : 0) : a.Pos.Y.CompareTo(b.Pos.Y));
                    int n = def.UltN + (int)Stat(hero, Eff.Count);
                    float extraStun = HasLv20(hero) ? 0.5f : 0f;
                    for (int i = 0; i < n && i < targets.Count; i++)
                    {
                        var t = targets[i];
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Lasso, Hero = hero, From = from.Pos, To = t.Pos, TargetId = t.Id, T = -i * 0.08f,
                            Dur = ShotDur(ShotKind.Lasso, V2.Dist(from.Pos, t.Pos)) * 0.85f,
                            Damage = power, Radius = 0.5f, Stun = def.UltStun + extraStun + Stat(hero, Eff.Stun), StunChance = 1f, Ult = true,
                        });
                    }
                    break;
                }
                case UltKind.Snipe:
                {
                    if (HasLv20(hero)) _ultHaste[(int)hero] = 5f;
                    var t = Strongest() ?? focus;
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Arrow, Hero = hero, From = from.Pos, To = t.Pos, TargetId = t.Id,
                        Dur = ShotDur(ShotKind.Arrow, V2.Dist(from.Pos, t.Pos)) * 0.85f,
                        Damage = power, Radius = 0.5f, Crit = true, Ult = true,
                    });
                    break;
                }
                case UltKind.Tornado:
                {
                    float tr = def.UltRadius * (1f + Stat(hero, Eff.Area) * 0.5f) * (HasLv20(hero) ? 1.25f : 1f);
                    if (HasLv20(hero))
                    {
                        foreach (var e in Enemies)
                        {
                            if (e.Dead || e.Big || (e.Pos - at).Len2 > (tr + 1.2f) * (tr + 1.2f)) continue;
                            e.Pos = new V2(e.Pos.X + (at.X - e.Pos.X) * 0.45f, e.Pos.Y + (at.Y - e.Pos.Y) * 0.35f);
                        }
                    }
                    Shots.Add(new Shot
                    {
                        Id = _nextId++, Kind = ShotKind.Wind, Hero = hero, From = from.Pos, To = at,
                        Dur = ShotDur(ShotKind.Wind, V2.Dist(from.Pos, at)) * 0.85f,
                        Damage = power, Radius = tr, Slow = 3f,
                        Stun = def.UltStun, StunChance = 1f, Ult = true,
                    });
                    break;
                }
                case UltKind.Meteor:
                {
                    var targets = FrontTargets();
                    int cnt = def.UltN + (HasLv20(hero) ? 2 : 0);
                    float mDur = ShotDur(ShotKind.Fireball, 3.8f);
                    for (int i = 0; i < cnt; i++)
                    {
                        V2 p = i == 0 ? at : targets.Count > 0 ? targets[_rng.Int(Math.Min(targets.Count, 12))].Pos : at;
                        Shots.Add(new Shot
                        {
                            Id = _nextId++, Kind = ShotKind.Fireball, Hero = hero, From = p + new V2(-1.2f, 6f), To = p, T = -i * 0.20f,
                            Dur = mDur, Damage = power, Radius = def.UltRadius, Knock = 0.4f, Ult = true,
                        });
                    }
                    break;
                }
            }
            // v1.5.0 Lv.45「星穹终焉」：4★ 满星觉醒施放大招时额外追击 1 道星穹余震
            if (u.Star >= 4 && Lo.HeroBreak45 != null && Lo.HeroBreak45[(int)hero] && focus != null && !focus.Dead)
            {
                float echo = power * 0.35f;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e.Dead || e.Escaped || V2.Dist(e.Pos, at) > 2.2f) continue;
                    Damage(e, echo, hero, true);
                }
                Events.Add(new BattleEvent { Type = Ev.Hit, Shot = ShotKind.Lightning, From = at + new V2(0, 2.8f), Pos = at, Hero = hero, Radius = 2.2f, Crit = true });
            }
        }
    }
}
