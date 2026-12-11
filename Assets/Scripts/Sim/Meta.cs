using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>局外养成折算成一局战斗里的加成。</summary>
    public sealed class Loadout
    {
        public HeroId[] Lineup;
        /// <summary>村长攻击力：所有乡亲伤害 = 攻击力 × 乡亲系数。</summary>
        public float Atk = Meta.BaseAtk, Crit = Meta.BaseCrit, CritDmg = Meta.BaseCritDmg;
        /// <summary>乡亲等级带来的：伤害、攻速、技能冷却倍率、技能伤害倍率。</summary>
        public float[] HeroDmg, HeroSpeed, SkillCd, SkillPow;
        public bool[] Passive;
        /// <summary>v1.5.0 终局突破：Lv.35「星核破境」(元素反应与暴伤+25%) 与 Lv.45「星穹终焉」(3★/4★大招冷却-15%与终伤+22%且4★大招余震)。</summary>
        public bool[] HeroBreak35, HeroBreak45;
        /// <summary>v1.5.0 星核神铸(T11+ 2/4/6件)共鸣：已穿神铸件数、元素反应增伤、4★满星合体回墙比例。</summary>
        public int GodForgeCount;
        public float ReactionDmgMul = 1f, Star4WallHealPct;
        /// <summary>乡亲等级：决定局内卡池里有没有这位乡亲的「爆发」「最强」选项。</summary>
        public int[] Lv;
        /// <summary>按职业的伤害加成（装备突破）。</summary>
        public float[] RoleDmg;
        public float AllSpeed = 1, WallMul = 1, WallResist, UltCd = 1;
        /// <summary>村长技能：伤害倍率（× 攻击力）、冷却秒数、冷却倍率、上阵乡亲平均等级带来的威力倍率。</summary>
        public float LordPct = Defs.LordPctBase, LordCd = Defs.LordCdBase, LordCdMul = 1f, LordMul = 1;
        /// <summary>天书绝学下卷：剑气连斩次数、命中眩晕秒数、对精英首领倍率、范围倍率、破甲易伤、第3道必暴。</summary>
        public int LordHits = 1;
        public float LordStun, LordBig = 1, LordWideMul = 1f, LordArmorBreak;
        public bool LordThirdCrit;
        /// <summary>武器幻化 ID（0青锋 1玄冰 2赤焰 3紫电）与村长法相华服 ID（0经典村长 1雪乡棉袄 2红火村长 3星际村长）。</summary>
        public int WeaponSkin, LordSkin;
        /// <summary>独立乘区：全局底座终伤、玩法特效乘区（主线/全村齐心）、精英、首领、前3波、受控、飞行/重甲克制。</summary>
        public float DmgMul = 1, ModeDmgMul = 1, EliteDmg = 1, BossDmg = 1, EarlyWaveDmg, ControlDmg, FlyDmg, ArmorDmg;
        /// <summary>披风特技与防御词条：半血震慑秒数、半血护盾占比、无视物抗、防线反伤%、每波回血%。</summary>
        public float FlagStun, CloakShieldPct, ArmorPen, WallReflectPct, WallWaveHealPct;
        /// <summary>高追逐机制图腾与天书叠加：每次挥剑叠全村伤、局内选卡叠全村伤、召唤直接出2星概率。</summary>
        public float LordCastDmgStack, PerkDmgStack, Summon2StarChance;
        /// <summary>装备神兵特效：主线增伤、开局寨墙护盾占比、击杀精英加币加成。</summary>
        public float MainStageDmg, WallShieldPct, EliteCoinBonus;
        /// <summary>本局装配的村口防线机关 ID 与对应等级。</summary>
        public int[] MechIds = new int[0];
        public int[] MechLvs = new int[0];
        public int StartCoins;
        /// <summary>v1.2.0 邻村驰援：借调兄台的 2 位 2★ 王牌乡亲及兄台名号（常规模式为 null）。</summary>
        public HeroId[] CoopAllyHeroes;
        public string CoopAllyName;
        public readonly List<string> StartPerks = new List<string>();

        public static Loadout Plain(HeroId[] lineup)
        {
            var lo = new Loadout { Lineup = lineup };
            int n = Defs.HeroCount;
            lo.HeroDmg = new float[n];
            lo.HeroSpeed = new float[n];
            lo.SkillCd = new float[n];
            lo.SkillPow = new float[n];
            lo.Passive = new bool[n];
            lo.HeroBreak35 = new bool[n];
            lo.HeroBreak45 = new bool[n];
            lo.Lv = new int[n];
            for (int i = 0; i < n; i++)
                lo.HeroDmg[i] = lo.HeroSpeed[i] = lo.SkillCd[i] = lo.SkillPow[i] = 1f;
            lo.RoleDmg = new float[Defs.RoleCount];
            for (int i = 0; i < lo.RoleDmg.Length; i++) lo.RoleDmg[i] = 1f;
            return lo;
        }
    }

    /// <summary>存档。字段全公开，方便 JsonUtility 读写。</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int Version = 1;
        public int Ingots, Copper, Iron, Tokens;
        public int Stamina = Meta.StaminaMax;
        public long StaminaAt;
        public int[] HeroLv = new int[0], Shards = new int[0];
        public int[] Lineup;
        /// <summary>三套阵容方案，每套 4 位；Preset 为当前方案。</summary>
        public int[] Presets;
        public int Preset;
        /// <summary>三套方案的自定义名字。空着就显示「方案1」这样的默认名。</summary>
        public string[] PresetNames;
        public int Cleared, Selected = 1;
        /// <summary>村长天赋已点亮的节点数。</summary>
        public int Talent;
        public int[] Stars = new int[0];
        public int[] EquipLv = new int[0];
        public int RecruitLv = 1, RecruitExp, Pity, Pulls;
        /// <summary>图鉴：0 未遇到 1 已遇到 2 已领奖。</summary>
        public int[] Seen = new int[0];
        public int[] ChestClaimed = new int[0];
        public int Day;
        public int[] Task = new int[0];
        public int TaskClaimed, AdIngots, AdStamina, AdRecruit, AdIdle, DailyTries, EscortTries, CoopTries, ShopStamina;
        public int SignDays, SignDay;
        public long IdleAt;
        public int Speed15, TutorialDone, Wins, Battles;
        public int Sound = 1, Music = 1;
        /// <summary>每关三个宝箱（通关 / 半血通关 / 满血通关）的领取位。</summary>
        public int[] LevelChest = new int[0];
        public int Pages, Tomes, Silk, Meteor, GearBoxes;
        /// <summary>天书上卷等级、下卷已参悟的节点数。</summary>
        public int PageLv, TomeNodes;
        /// <summary>杏黄旗：等级、五条词条（kind*4+品质+1，0 为未开）、锁定位。</summary>
        public int FlagLv, FlagLock;
        public int[] FlagAffix = new int[0];
        /// <summary>六件装备的品质 0 普通 … 3 传说。</summary>
        public int[] EquipQ = new int[0];
        /// <summary>今日已领的聚义宴（按时段的位）。</summary>
        public int Meals;
        /// <summary>开档那天的日期序号 + 1（0 为老存档还没记）。七日目标、招募冲刺都从这天算。</summary>
        public int Born;
        /// <summary>各项行为的累计次数（按 Act），七日目标用。</summary>
        public int[] Life = new int[0];
        /// <summary>今日已开的活跃宝箱位。</summary>
        public int ActBox;
        /// <summary>今日已开的每日观影豪礼里程碑宝箱位（1/3/6/10次）。</summary>
        public int AdBox;
        /// <summary>七日目标：已领的目标位、已开的积分宝箱位。</summary>
        public long SevenGot;
        public int SevenBox;
        /// <summary>招募冲刺：当前轮次 + 1、本轮各项行为次数、已领的档位和任务位。</summary>
        public int SprintRound, SprintTier, SprintTask;
        public int[] SprintAct = new int[0];
        /// <summary>上次领每日福利的日期序号 + 1。</summary>
        public int WelfareDay;
        /// <summary>改装芯片、破译扳手、天罡战氅等级、心愿乡亲（0 未选，>0 为 HeroId+1）。</summary>
        public int RefineStones, Hammers, CloakLv, WishHero;
        /// <summary>神宠徽章背包与六部位镶嵌槽（6×4=24）。</summary>
        public List<TotemData> Totems = new List<TotemData>();
        public int[] TotemEquipped = new int[0];
        public int NextTotemId = 1, TotemPity;
        /// <summary>聚义信物已消耗点数、每周半价碎片计数、跳过招募动画、整日2倍速日期、今日无损撤退与广告计数、首次出橙标记。</summary>
        public int CreditSpent, ShardWeek, SkipRecruitAnim, Speed2Day, FreeRetreats, AdStart2Star, AdTakeAll, LegendPulled;
        /// <summary>纯 IAA 战斗倍速限时+封顶：今日倍速广告已看次数（第 1 次给 15 分钟 2.0x，满 2 次升今日全天）与限时到期 Unix 秒。</summary>
        public int AdSpeedDayCount;
        public long SpeedBoostUntil;
        /// <summary>v1.3.0 吴校长托管：首次 10 分钟免费试用标记、今日托管观影次数、今日全天托管日期、限时托管到期 Unix 秒、微信畅玩卡免广直领次数。</summary>
        public int HostTrialUsed, AdHostDayCount, HostFullDay, PlayPassSkipCount;
        public long HostBoostUntil;
        /// <summary>每日广告扩展计数：兽魂免费寻宝、神兵装备箱免费开启、日常挑战加次、生辰纲加次、每日福利加赠日期、插屏展示次数。</summary>
        public int AdTotem, AdGearBox, AdDailyTries, AdEscortTries, AdCoopTries, AdWelfareDay, AdInterstitial;
        /// <summary>v1.2.0 邻村驰援：上次领取侠义分红日期、累计领取次数、联防通关次数。</summary>
        public int ChivalryRentDay, ChivalryRentClaimed, CoopClears;
        /// <summary>最近一次主线战败的关卡号。援军开局只在这一关还没打过时出现。</summary>
        public int LostStage;
        public int[] WeeklyShardBought = new int[0];
        /// <summary>排行榜主线/战力进度奖励领取位（低30位 + 扩展高30位兼容至60档）、今日已点赞次数、微信授权昵称和头像地址。</summary>
        public int RankClaimed, RankPowerClaimed, RankLikes;
        public int RankClaimedEx, RankPowerClaimedEx;
        public string Nick = "";
        public string Avatar = "";
        /// <summary>敌军图鉴三大分类（小怪/精英/首领）收集宝箱已领取位。</summary>
        public int CodexBox;
        /// <summary>微信游戏圈：是否已入圈、跨天同步日期+1、是否已浏览面板、当日与累计互动计数、一次性与日常任务领取位。</summary>
        public int ClubJoined, ClubSyncDay, ClubSeen;
        public int ClubDayLikes, ClubDayComments, ClubDayPosts;
        public int ClubTotalLikes, ClubTotalComments, ClubTotalPosts;
        public int ClubOnceGot, ClubDailyGot;
        /// <summary>抖音侧边栏复访每日领奖日（0=未领，值=today+1）与添加桌面一次性领奖标记（0=未领 1=已领）。</summary>
        public int DySidebarDay, DyShortcutGot;
        /// <summary>抖音订阅消息记录：巡村满仓提醒订阅日 + 1、签到提醒订阅日 + 1、累计授权次数（仅服务状态标记，无物质奖励诱导）。</summary>
        public int DySubPatrolDay, DySubSignDay, DySubTotal;

        /// <summary>中轻度减负与扫荡配额：今日已扫荡次数、已看广告补充扫荡次数、扫荡大喇叭券保底计数、扫荡箱锤轮换位、生辰纲最高关与挑担纪录、校场今日首胜日+1。</summary>
        public int MainDoubleUsed, SweepUsed, AdSweep, SweepTokenPity, SweepBoxTurn;
        public int BestEscortStage, BestEscortPorters, DailyWonDay;
        /// <summary>实体装备系统：独立炼器石、实体装备背包、六部位穿戴ID、保底计数、三套配装预设（装备+图腾）。</summary>
        public int ForgeStones;
        public List<EquipData> EquipBag = new List<EquipData>();
        public int[] EquipEquipped = new int[0];
        public int NextEquipId = 1, EquipPityPurple, EquipPityGold;
        public int EquipPreset;
        public int[] EquipPresetGear = new int[0];
        public int[] EquipPresetTotem = new int[0];
        /// <summary>装备 IAA 创新每日计数：天火淬炼、烈火双倍熔炼、神匠三选一洗炼、汤隆定向打铁、卡关神兵试穿。</summary>
        public int AdTemper, AdMeltDouble, AdSmithWash, AdSmithCraft, AdGearTrial;
        /// <summary>村长 2.0：武器幻化、华服法相（当前ID与拥有掩码）、披风洗炼经验与特技等级、3套披风词条与锁定、村口防线机关等级与装配槽、无损迁移标记。</summary>
        public int WeaponSkin, WeaponSkinMask = 1;
        public int LordSkin, LordSkinMask = 1;
        public int CloakExp, CloakSkillLv;
        public int[] CloakAffix = new int[0];
        public int[] CloakLock = new int[0];
        public int[] MechLv = new int[0];
        public int[] MechSlot = new int[0];
        public int LordV2Migrated;
        /// <summary>新手指引状态机（0=未开始, 10=首战完, 20=首抽完, 30=上阵完, 40=升级完, 50=强化完, 60=图腾完, 100=闭环完）与中后期软引导位掩码。</summary>
        public int GuideStage;
        public int GuideFlags;
        /// <summary>v1.0.9 用户增长与留存：微信下拉复访礼（最近领奖日+1、累计领奖次数）、今日好友助阵分享领体力次数、乡亲炫耀分享日+1、明日登录预告日+1。</summary>
        public int RevisitDay, RevisitCount, ShareStamina, ShareHeroDay, TomorrowPreviewDay;
        /// <summary>v1.0.12：七日迎新无条件登录直领位掩码（bit 0..6 对应第 1..7 天，兼容旧档默认 0）。</summary>
        public int LoginGiftBits;
        /// <summary>v1.1.0 Sprint A：图腾洗炼吉运保底计数（满 15 次可自选词条）、语音静音标记（0=开/1=关，兼容旧档默认开）、流畅省电模式（0=标准/1=流畅省电）。</summary>
        public int TotemRefineLuck, VoiceMuted, LowPerf;
        /// <summary>Phase-1 发行口令码已兑换记录与每日社交分享奖励状态（跨天清零）。</summary>
        public List<string> RedeemedCodes = new List<string>();
        public int ShareRewardDay, ShareBragRewarded, ShareReviveRewarded;
        /// <summary>v1.5.0 村口无尽守卫周榜状态（每周一 00:00 CST 重置本周最佳波次/击杀与领奖位，历史最高保留，每日 2 免费 + 2 广告次）。</summary>
        public int EndlessWeek, EndlessBestWave, EndlessBestKills, EndlessAllTimeWave, EndlessClaimed, EndlessTries, AdEndlessTries;
    }

    public enum Cur { Ingot, Copper, Iron, Token, Stamina, Shard, Page, Tome, Silk, Meteor, GearBox, AnyShard, Refine, Hammer, ForgeStone }

    public struct Item
    {
        public Cur Cur;
        public int N;
        public HeroId Hero;
        public Item(Cur c, int n, HeroId h = HeroId.HuaRong) { Cur = c; N = n; Hero = h; }
    }

    public sealed class Rewards
    {
        public readonly List<Item> Items = new List<Item>();
        /// <summary>本轮同步掉落进背包的实体神兵装备（用于结算/巡村/扫荡面板直接展示与点击穿戴）。</summary>
        public readonly List<EquipData> Drops = new List<EquipData>();
        public HeroId? Unlock;
        public int Stars;
        public bool First;
        /// <summary>关卡宝箱改在主界面另开，结算不再往这里塞东西。</summary>
        public int ChestBits;
        public readonly List<Item> ChestItems = new List<Item>();

        public void Add(Cur c, int n, HeroId h = HeroId.HuaRong)
        {
            if (n <= 0) return;
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].Cur == c && (c != Cur.Shard || Items[i].Hero == h)) { Items[i] = new Item(c, Items[i].N + n, h); return; }
            Items.Add(new Item(c, n, h));
        }

        public int Get(Cur c)
        {
            int n = 0;
            foreach (var it in Items) if (it.Cur == c) n += it.N;
            return n;
        }
    }

    public struct Pull
    {
        public HeroId Hero;
        public int Shards;
        public bool New;
    }

    public sealed class EquipDef
    {
        public string Name, Icon, Stat;
        public float Per, Cap;
        public bool Pct = true;
        /// <summary>突破加成的职业。</summary>
        public Role Role;
    }

    /// <summary>任务计数的行为。前 6 个的顺序和老存档的每日任务进度一致，别插队。</summary>
    public enum Act { Battle, Win, HeroUp, Forge, Ad, Recruit, Stamina, Sweep, Login, Talent }

    public sealed class TaskDef
    {
        public string Name;
        public Act Kind;
        public int Need, Points;
        public Item Reward;
    }

    public static partial class Meta
    {
        public const int MaxHeroLv = 50;
        public const int StaminaMax = 60;
        public const int StaminaSec = 300;
        public const int BattleStamina = 5;
        public const int AdIngotsMax = 5, AdStaminaMax = 3, AdRecruitMax = 3, AdIdleMax = 3, DailyTriesMax = 2, EscortTriesMax = 2, ShopStaminaMax = 2;
        public const int AdTotemMax = 2, AdGearBoxMax = 2, AdDailyTriesMax = 2, AdEscortTriesMax = 2, InterstitialDailyMax = 6;
        public const int ShareStaminaMax = 2, ShareStaminaGrant = 15, ShareHeroBragIngots = 50;
        /// <summary>主线扫荡每日配额（对标《永远的蔚蓝星球》）：免费 3 次 + 看激励视频 7 次（每次 +1 次）= 全天最多 10 次，扫荡固定 1 倍常规军饷，双倍留给亲自手打结算。</summary>
        public const int SweepFreeMax = 3, AdSweepMax = 7, AdSweepGrant = 1;
        public const int TalentStep = 5;
        public const float BaseAtk = 50f, BaseCrit = 0.05f, BaseCritDmg = 1.5f;
        /// <summary>任意乡亲每升一级，全村暴击伤害 +1%。</summary>
        public const float CritDmgPerLv = 0.01f;
        public const int IdleCapHours = 8;

        // ---------------- 存档 ----------------

        /// <summary>开局四位稀有乡亲，战士、射手、法师、炮手各一；史诗、传说靠主线首通和招募逐步入伙。</summary>
        public static readonly HeroId[] Starters = { HeroId.XieZhen, HeroId.KongLiang, HeroId.MaLing, HeroId.ShiXiu };

        static int[] StarterLineup()
        {
            var r = new int[Starters.Length];
            for (int i = 0; i < r.Length; i++) r[i] = (int)Starters[i];
            return r;
        }

        public static SaveData NewSave(long now)
        {
            var s = new SaveData { Ingots = 300, Copper = 1500, Tokens = 5, RefineStones = 4, Hammers = 3, StaminaAt = now, IdleAt = now, Lineup = StarterLineup() };
            Normalize(s);
            foreach (var h in Starters) s.HeroLv[(int)h] = 1;
            var rng = new Rng(20261112);
            RollTotem(s, 2, rng, 0);
            RollTotem(s, 1, rng, 1);
            return s;
        }

        static int[] Fit(int[] a, int n)
        {
            if (a != null && a.Length == n) return a;
            var r = new int[n];
            if (a != null) Array.Copy(a, r, Math.Min(n, a.Length));
            return r;
        }

        /// <summary>老存档补齐数组长度，加了新乡亲、新关卡也能读。</summary>
        public static void Normalize(SaveData s)
        {
            s.HeroLv = Fit(s.HeroLv, Defs.HeroCount);
            s.Shards = Fit(s.Shards, Defs.HeroCount);
            s.Stars = Fit(s.Stars, Defs.LevelCount);
            s.EquipLv = Fit(s.EquipLv, Equips.Length);
            s.Seen = Fit(s.Seen, Defs.Enemies.Length);
            s.ChestClaimed = Fit(s.ChestClaimed, Defs.Chapters.Length);
            s.Task = Fit(s.Task, ActCount);
            s.Life = Fit(s.Life, ActCount);
            s.SprintAct = Fit(s.SprintAct, ActCount);
            s.LevelChest = Fit(s.LevelChest, Defs.LevelCount);
            s.FlagAffix = Fit(s.FlagAffix, FlagSlotsMax);
            s.EquipQ = Fit(s.EquipQ, Equips.Length);
            if (s.Totems == null) s.Totems = new List<TotemData>();
            if (s.RedeemedCodes == null) s.RedeemedCodes = new List<string>();
            // 老存档 6×4=24 格图腾槽无损迁移到 6×5=30 格（第 5 孔由「多宝孔」神兵开启）
            if (s.TotemEquipped != null && s.TotemEquipped.Length == Equips.Length * 4)
            {
                var migrated = new int[TotemTotalSockets];
                for (int sl = 0; sl < Equips.Length; sl++)
                    for (int k = 0; k < 4; k++)
                        migrated[sl * TotemSocketsPerSlot + k] = s.TotemEquipped[sl * 4 + k];
                s.TotemEquipped = migrated;
            }
            s.TotemEquipped = Fit(s.TotemEquipped, TotemTotalSockets);
            s.WeeklyShardBought = Fit(s.WeeklyShardBought, Defs.HeroCount);
            if (s.NextTotemId < 1)
            {
                int mx = 0;
                foreach (var t in s.Totems) if (t.Id > mx) mx = t.Id;
                s.NextTotemId = mx + 1;
            }
            NormalizeEquips(s);
            NormalizeLordV2(s);
            if (s.Lineup == null || s.Lineup.Length != 4) s.Lineup = StarterLineup();
            if (s.Presets == null || s.Presets.Length != PresetCount * 4)
            {
                var old = s.Presets;
                int oldSlots = old != null && old.Length % 4 == 0 ? old.Length / 4 : 0;
                s.Presets = new int[PresetCount * 4];
                for (int i = 0; i < PresetCount; i++)
                {
                    if (i < oldSlots) Array.Copy(old, i * 4, s.Presets, i * 4, 4);
                    else Array.Copy(s.Lineup, 0, s.Presets, i * 4, 4);
                }
            }
            s.Preset = Math.Max(0, Math.Min(PresetCount - 1, s.Preset));
            if (s.PresetNames == null || s.PresetNames.Length != PresetCount)
            {
                var oldNames = s.PresetNames;
                s.PresetNames = new string[PresetCount];
                if (oldNames != null)
                    for (int i = 0; i < Math.Min(oldNames.Length, PresetCount); i++) s.PresetNames[i] = oldNames[i] ?? "";
            }
            for (int i = 0; i < PresetCount; i++) if (s.PresetNames[i] == null) s.PresetNames[i] = "";
            s.Selected = Math.Max(1, Math.Min(s.Selected, Math.Min(Defs.LevelCount, s.Cleared + 1)));
            if (s.RecruitLv < 1) s.RecruitLv = 1;
            NormalizeGuide(s);
        }

        public static void RollDay(SaveData s, int day)
        {
            if (s.Born == 0) s.Born = day + 1;
            RollSprint(s, day);
            EnsureEndlessWeek(s, day);
            int week = Math.Max(0, DayNo(s, day) - 1) / 7 + 1;
            if (s.ShardWeek != week)
            {
                s.ShardWeek = week;
                if (s.WeeklyShardBought != null)
                    for (int i = 0; i < s.WeeklyShardBought.Length; i++) s.WeeklyShardBought[i] = 0;
            }
            if (s.Day == day) return;
            s.Day = day;
            for (int i = 0; i < s.Task.Length; i++) s.Task[i] = 0;
            s.TaskClaimed = 0;
            s.ActBox = 0;
            s.AdBox = 0;
            s.AdIngots = s.AdStamina = s.AdRecruit = s.AdIdle = s.DailyTries = s.EscortTries = s.CoopTries = s.ShopStamina = s.Meals = 0;
            s.FreeRetreats = s.AdStart2Star = s.AdTakeAll = s.RankLikes = 0;
            s.AdTotem = s.AdGearBox = s.AdDailyTries = s.AdEscortTries = s.AdCoopTries = s.AdInterstitial = 0;
            s.EndlessTries = s.AdEndlessTries = 0;
            s.MainDoubleUsed = s.SweepUsed = s.AdSweep = 0;
            s.AdTemper = s.AdMeltDouble = s.AdSmithWash = s.AdSmithCraft = s.AdGearTrial = 0;
            s.AdSpeedDayCount = 0;
            s.SpeedBoostUntil = 0;
            s.AdHostDayCount = 0;
            s.HostFullDay = 0;
            s.HostBoostUntil = 0;
            s.ShareStamina = 0;
            s.ShareRewardDay = day;
            s.ShareBragRewarded = 0;
            s.ShareReviveRewarded = 0;
            EnsureClubDay(s, day);
            Progress(s, Act.Login);
        }

        public static void RegenStamina(SaveData s, long now)
        {
            if (s.Stamina >= StaminaMax) { s.StaminaAt = now; return; }
            long ticks = (now - s.StaminaAt) / StaminaSec;
            if (ticks <= 0) return;
            s.Stamina = (int)Math.Min(StaminaMax, s.Stamina + ticks);
            s.StaminaAt = s.Stamina >= StaminaMax ? now : s.StaminaAt + ticks * StaminaSec;
        }

        public static int StaminaWait(SaveData s, long now) => s.Stamina >= StaminaMax ? 0 : (int)(StaminaSec - (now - s.StaminaAt) % StaminaSec);

        // ---------------- 战斗倍速（纯 IAA：首关免费试玩 1.5x → 第 2 关起回 1x，看 1 次给 15 分钟 2.0x，满 2 次升今日全天） ----------------

        /// <summary>单次观看倍速激励视频授予的极速时长（15 分钟 = 900 秒，期间可自由切换 1x/1.5x/2x）。</summary>
        public const int SpeedAdWindowSec = 15 * 60;
        /// <summary>当日观看满 2 次倍速广告即封顶升级「今日全天 2.0x 畅玩」，次日 0 点重置。</summary>
        public const int SpeedAdDailyCap = 2;

        /// <summary>判断某关卡是否处于第 1 关首局免费试玩 1.5x 阶段（保留兼容口径）。</summary>
        public static bool IsStage1FreeSpeedTrial(SaveData s, LevelDef stage)
            => s != null && stage != null && stage.Mode == StageMode.Main && stage.No == 1 && s.Cleared == 0;

        /// <summary>单次连续前台会话上限（1 小时），彻底消除微信切后台跨夜挂机造成的 39.5 小时异常会话时长污染。</summary>
        public const float MaxForegroundSessionSec = 3600f;

        /// <summary>计算单次前台活跃会话毫秒数并钳制在 [0, MaxForegroundSessionSec]。</summary>
        public static long ClampForegroundSessionMs(float elapsedSec)
        {
            if (float.IsNaN(elapsedSec) || float.IsInfinity(elapsedSec) || elapsedSec <= 0f) return 0L;
            float clamped = elapsedSec > MaxForegroundSessionSec ? MaxForegroundSessionSec : elapsedSec;
            return (long)Math.Round(clamped * 1000.0);
        }

        /// <summary>v1.0.12 P0-2：教学结束后全关卡永久免费开放 1.5× 畅玩（消除 L2 打回 1.0× 导致的次留暴跌）。</summary>
        public static bool HasFree15Speed(SaveData s) => s != null && (s.TutorialDone != 0 || s.Cleared >= 1);

        /// <summary>v1.0.12 P0-2：2.0× 极速广告特权从第 3 关（或日常/押镖）起温和开放，L1-L2 零广告阻力护航上头。</summary>
        public static bool IsSpeed2AdAvailable(LevelDef stage)
            => stage == null || stage.Mode != StageMode.Main || stage.No >= 3;

        /// <summary>当前是否已升级今日全天极速特权（含观影满 2 次倍速或达到 3 次青铜畅玩特权）。</summary>
        public static bool IsSpeedFullDay(SaveData s, int today)
            => s != null && ((today > 0 && s.Speed2Day == today) || s.AdSpeedDayCount >= SpeedAdDailyCap || PlayPassTier(s) >= 1);

        /// <summary>当前极速特权剩余秒数（今日全天返回 int.MaxValue，未激活返回 0）。</summary>
        public static int SpeedBoostRemainSec(SaveData s, int today, long nowSec)
        {
            if (s == null) return 0;
            if (IsSpeedFullDay(s, today)) return int.MaxValue;
            long rem = s.SpeedBoostUntil - nowSec;
            return rem > 0 ? (int)Math.Min(int.MaxValue - 1, rem) : 0;
        }

        /// <summary>当前是否已激活广告极速特权（15 分钟限时或今日全天）。</summary>
        public static bool HasSpeedBoost(SaveData s, int today, long nowSec)
            => SpeedBoostRemainSec(s, today, nowSec) > 0;

        /// <summary>
        /// 观看一次倍速激励视频后发奖：第 1 次给 15 分钟 2.0x（兼容自由切 1.5x/2.0x），满 2 次直接升级今日全天 2.0x。
        /// 返回 true 表示本次已升级为今日全天特权。
        /// </summary>
        public static bool GrantSpeedBoostAd(SaveData s, int today, long nowSec)
        {
            if (s == null) return false;
            RollDay(s, today);
            s.AdSpeedDayCount++;
            if (s.AdSpeedDayCount >= SpeedAdDailyCap)
            {
                s.Speed2Day = Math.Max(1, today);
                s.SpeedBoostUntil = 0;
                return true;
            }
            long baseAt = s.SpeedBoostUntil > nowSec ? s.SpeedBoostUntil : nowSec;
            s.SpeedBoostUntil = baseAt + SpeedAdWindowSec;
            return false;
        }

        public static int Have(SaveData s, Cur c)
        {
            switch (c)
            {
                case Cur.Ingot: return s.Ingots;
                case Cur.Copper: return s.Copper;
                case Cur.Iron: return s.Iron;
                case Cur.Token: return s.Tokens;
                case Cur.Stamina: return s.Stamina;
                case Cur.Page: return s.Pages;
                case Cur.Tome: return s.Tomes;
                case Cur.Silk: return s.Silk;
                case Cur.Meteor: return s.Meteor;
                case Cur.GearBox: return s.GearBoxes;
                case Cur.Refine: return s.RefineStones;
                case Cur.Hammer: return s.Hammers;
                case Cur.ForgeStone: return s.ForgeStones;
                default: return 0;
            }
        }

        public static void Give(SaveData s, Item it)
        {
            switch (it.Cur)
            {
                case Cur.Ingot: s.Ingots += it.N; break;
                case Cur.Copper: s.Copper += it.N; break;
                case Cur.Iron: s.Iron += it.N; break;
                case Cur.Token: s.Tokens += it.N; break;
                case Cur.Stamina: s.Stamina += it.N; break;
                case Cur.Shard: s.Shards[(int)it.Hero] += it.N; break;
                case Cur.Page: s.Pages += it.N; break;
                case Cur.Tome: s.Tomes += it.N; break;
                case Cur.Silk: s.Silk += it.N; break;
                case Cur.Meteor: s.Meteor += it.N; break;
                case Cur.GearBox: s.GearBoxes += it.N; break;
                case Cur.Refine: s.RefineStones += it.N; break;
                case Cur.Hammer: s.Hammers += it.N; break;
                case Cur.ForgeStone: s.ForgeStones += it.N; break;
                case Cur.AnyShard: s.Shards[s.Lineup[(s.Battles + s.Pulls + it.N) % s.Lineup.Length]] += it.N; break;
            }
        }

        public static void Give(SaveData s, Rewards r, int mul = 1)
        {
            foreach (var it in r.Items) Give(s, new Item(it.Cur, it.N * mul, it.Hero));
            if (r.Unlock.HasValue && s.HeroLv[(int)r.Unlock.Value] == 0) s.HeroLv[(int)r.Unlock.Value] = 1;
        }

        public static bool Spend(SaveData s, Cur c, int n)
        {
            if (Have(s, c) < n) return false;
            Give(s, new Item(c, -n));
            if (c == Cur.Stamina) Progress(s, Act.Stamina, n);
            return true;
        }

        public static HeroId[] Lineup(SaveData s)
        {
            var r = new HeroId[s.Lineup.Length];
            for (int i = 0; i < r.Length; i++) r[i] = (HeroId)s.Lineup[i];
            return r;
        }

        public const int PresetCount = 6;

        /// <summary>v1.4.0 Sprint D3：极速波次跃迁资格（已通主线第5关+可直跳第3波；邻村驰援通关1次后解锁直跳第3波）。</summary>
        public const int WaveLeapTarget = 3;
        public static bool CanWaveLeapMain(SaveData s, int stageNo) => s != null && stageNo >= 5 && s.Cleared >= stageNo;
        public static bool CanWaveLeapCoop(SaveData s) => s != null && s.CoopClears >= 1;

        /// <summary>把乡亲放到第 slot 位；他已在阵上就和原位互换。同步写回当前方案。</summary>
        public static void SetLineup(SaveData s, int slot, HeroId h)
        {
            if (!Owned(s, h) || slot < 0 || slot >= s.Lineup.Length) return;
            int at = Array.IndexOf(s.Lineup, (int)h);
            if (at >= 0) s.Lineup[at] = s.Lineup[slot];
            s.Lineup[slot] = (int)h;
            Array.Copy(s.Lineup, 0, s.Presets, s.Preset * 4, 4);
        }

        /// <summary>切换阵容方案：当前阵容存回原方案，读出新方案（没拥有或重复的位置用当前阵容补）。</summary>
        public static void UsePreset(SaveData s, int i)
        {
            if (i < 0 || i >= PresetCount || i == s.Preset) return;
            Array.Copy(s.Lineup, 0, s.Presets, s.Preset * 4, 4);
            s.Preset = i;
            var next = new int[4];
            Array.Copy(s.Presets, i * 4, next, 0, 4);
            for (int k = 0; k < 4; k++)
            {
                int h = next[k];
                bool bad = h < 0 || h >= Defs.HeroCount || s.HeroLv[h] == 0 || Array.IndexOf(next, h) < k;
                if (!bad) continue;
                foreach (var c in s.Lineup)
                    if (Array.IndexOf(next, c) < 0) { next[k] = c; break; }
            }
            s.Lineup = next;
            Array.Copy(s.Lineup, 0, s.Presets, i * 4, 4);
        }

        public static string PresetName(SaveData s, int i)
        {
            if (s.PresetNames != null && i >= 0 && i < s.PresetNames.Length)
            {
                string n = s.PresetNames[i];
                if (!string.IsNullOrWhiteSpace(n)) return n.Trim();
            }
            return "方案" + (i + 1);
        }

        /// <summary>写下方案名。留空或写回默认名，就还叫方案。</summary>
        public static void SetPresetName(SaveData s, int i, string name)
        {
            if (i < 0 || i >= PresetCount) return;
            if (s.PresetNames == null || s.PresetNames.Length != PresetCount) s.PresetNames = new string[PresetCount];
            name = (name ?? "").Trim().Replace("\n", "").Replace("\r", "");
            if (name.Length > 6) name = name.Substring(0, 6);
            if (name == "方案" + (i + 1)) name = "";
            s.PresetNames[i] = name;
        }

        // ---------------- 乡亲 ----------------

        public static bool Owned(SaveData s, HeroId h) => s.HeroLv[(int)h] > 0;
        public static int ShardCost(int lv) => lv < 10 ? 2 + lv : lv <= 30 ? 2 + lv + (lv - 9) * (lv - 8) / 2 : 263 + (lv - 30) * 14;
        public static int CopperCost(int lv) => lv <= 30 ? 100 + lv * 60 + lv * lv * 26 : 25300 + (lv - 30) * 1650;
        public static int DupShards(int rarity) => rarity >= 4 ? 10 : rarity == 3 ? 6 : 4;

        public static bool CanLevel(SaveData s, HeroId h)
        {
            int lv = s.HeroLv[(int)h];
            return lv > 0 && lv < MaxHeroLv && s.Shards[(int)h] >= ShardCost(lv) && s.Copper >= CopperCost(lv);
        }

        public static bool LevelUp(SaveData s, HeroId h)
        {
            if (!CanLevel(s, h)) return false;
            int lv = s.HeroLv[(int)h];
            s.Shards[(int)h] -= ShardCost(lv);
            s.Copper -= CopperCost(lv);
            s.HeroLv[(int)h] = lv + 1;
            Progress(s, Act.HeroUp);
            return true;
        }

        public static float LevelDmg(int lv) => 1f + 0.12f * (Math.Max(1, lv) - 1);

        /// <summary>乡亲普攻伤害倍率：等级成长，10 级 +20%，40/50 级百关巅峰再各破境 +15%。</summary>
        public static float HeroDmg(int lv) =>
            LevelDmg(lv) * (lv >= 10 ? 1.2f : 1f) * (lv >= 40 ? 1.15f : 1f) * (lv >= 50 ? 1.15f : 1f);

        /// <summary>所有乡亲等级之和带来的暴击伤害加成。</summary>
        public static float LevelCritDmg(SaveData s)
        {
            int sum = 0;
            foreach (var lv in s.HeroLv) if (lv > 1) sum += lv - 1;
            return sum * CritDmgPerLv;
        }

        public static string FirstPerk(HeroId h)
        {
            foreach (var p in Defs.Perks)
                if (p.Hero == h && !p.Star && !p.Ult) return p.Id;
            return null;
        }

        /// <summary>
        /// 乡亲四技能等级突破表（对标《永远的蔚蓝星球》）：
        /// 1 级普攻 + 个人特性，5 级解锁终结技（传说为大招、史诗/稀有为奥义）进强化池，
        /// 10 级自动获得本命绝技，15 级解锁独门强化选项且冷却 -10%，20 级专属机制质变且免除取舍卡负面代价，25、30 级突破。
        /// </summary>
        public static readonly int[] UnlockLv = { 1, 5, 10, 15, 20, 25, 30, 35, 45 };
        public const int UltLv = 5, SurgeLv = 5, PassiveLv = 10, SurgePlusLv = 15, Opt15Lv = 15, TopLv = 20, NoPenaltyLv = 20, Break35Lv = 35, Break45Lv = 45;

        /// <summary>10 级自动解锁本命绝技（四技能无重名，固定 10 级激活）。</summary>
        public static int PassiveUnlock(HeroId h) => PassiveLv;

        /// <summary>里程碑或技能徽章对应的技能槽类别。</summary>
        public enum TalentSkill { Attack, Trait, Ult, Finisher, Passive, Opt15, Surge, SurgePlus, Top, Rewrite, Other }

        /// <summary>按所在等级行与技能名精准识别技能类别。</summary>
        public static TalentSkill TalentSkillOf(HeroId h, int row, string name)
        {
            var d = Defs.Hero(h);
            var kit = HeroKits.Of(h);
            switch (row)
            {
                case 0: return name == kit.TraitName ? TalentSkill.Trait : TalentSkill.Attack;
                case 1:
                    if (d.HasUlt && name == d.UltName) return TalentSkill.Ult;
                    if (!d.HasUlt && name == kit.FinisherName) return TalentSkill.Finisher;
                    return TalentSkill.Surge;
                case 2: return TalentSkill.Passive;
                case 3: return name == kit.Opt15Name ? TalentSkill.Opt15 : TalentSkill.SurgePlus;
                case 4:
                    var top = OptPerk(h, 2);
                    if (top != null && name == top.Name) return TalentSkill.Top;
                    return TalentSkill.Rewrite;
                default:
                    if (name == d.AtkName) return TalentSkill.Attack;
                    if (name == kit.TraitName) return TalentSkill.Trait;
                    if (d.HasUlt && name == d.UltName) return TalentSkill.Ult;
                    if (!d.HasUlt && name == kit.FinisherName) return TalentSkill.Finisher;
                    if (name == kit.SigName || name == d.PassiveName) return TalentSkill.Passive;
                    if (name == kit.Opt15Name) return TalentSkill.Opt15;
                    var top2 = OptPerk(h, 2);
                    if (top2 != null && name == top2.Name) return TalentSkill.Top;
                    return TalentSkill.Other;
            }
        }

        public static PerkDef OptPerk(HeroId h, int opt)
        {
            foreach (var p in Defs.Perks) if (p.Hero == h && p.Opt == opt) return p;
            return null;
        }

        public static string Talent(HeroId h, int i)
        {
            var d = Defs.Hero(h);
            var kit = HeroKits.Of(h);
            switch (i)
            {
                case 0: return $"解锁「{d.AtkName}」与特性「{kit.TraitName}」";
                case 1: return d.HasUlt
                    ? $"解锁大招「{d.UltName}」与「{OptPerk(h, 1).Name}」选项"
                    : $"解锁奥义「{kit.FinisherName}」与「{OptPerk(h, 1).Name}」选项";
                case 2: return d.Kind == Role.Support
                    ? $"获得绝技「{kit.SigName}」，加持效力 +20%"
                    : $"获得绝技「{kit.SigName}」，伤害 +20%";
                case 3: return $"解锁「{kit.Opt15Name}」选项，技能冷却 -10%";
                case 4: return $"{kit.Lv20Desc}（解锁「{OptPerk(h, 2).Name}」且取舍卡无负面）";
                case 5: return kit.Lv25Desc;
                case 6: return kit.Lv30Desc;
                case 7: return "星核破境：本乡亲暴击伤害 +25%，触发元素反应伤害 +25%";
                default: return "星穹终焉：3★/4★ 终伤 +22% 且大招冷却 -15%，4★ 满星大招追击星穹余震";
            }
        }

        /// <summary>乡亲免费传功重置：退回 1 级，100% 全额返还已消耗的铜钱与该乡亲碎片，换新主 C 零损耗。</summary>
        public static bool CanResetHero(SaveData s, HeroId h) => s.HeroLv[(int)h] > 1;

        public static bool ResetHero(SaveData s, HeroId h, out int refundCopper, out int refundShards)
        {
            refundCopper = refundShards = 0;
            int lv = s.HeroLv[(int)h];
            if (lv <= 1) return false;
            for (int k = 1; k < lv; k++)
            {
                refundCopper += CopperCost(k);
                refundShards += ShardCost(k);
            }
            s.HeroLv[(int)h] = 1;
            s.Copper += refundCopper;
            s.Shards[(int)h] += refundShards;
            return true;
        }

        public static int HeroPower(SaveData s, HeroId h) => HeroPowerAt(h, s.HeroLv[(int)h]);

        /// <summary>战力里的单位输出：辅助按固定值折算，带光环的再加一点。</summary>
        static float PowerDps(HeroDef d) => (d.Buff.HasValue ? 0.6f : d.Dps) + (d.Aura == AuraKind.None ? 0 : 0.3f);

        public static int HeroPowerAt(HeroId h, int lv)
        {
            var d = Defs.Hero(h);
            lv = Math.Max(1, lv);
            return (int)(PowerDps(d) * BaseAtk * HeroDmg(lv) * (lv >= 30 ? 1.2f : 1f) * (lv >= PassiveUnlock(h) ? 1.08f : 1f) * (lv >= SurgeLv ? 1.06f : 1f) * (lv >= TopLv ? 1.06f : 1f) * 10);
        }

        /// <summary>乡亲 1 星真实基础攻击力（局外详情页与局内 1 星 0 词条面板完全同源一致）。</summary>
        public static float HeroBaseAtk(Loadout lo, HeroId h)
        {
            var d = Defs.Hero(h);
            float m = lo.Atk * lo.HeroDmg[(int)h] * lo.RoleDmg[(int)d.Kind] * lo.DmgMul * lo.ModeDmgMul;
            if (lo.Lineup != null && Array.IndexOf(lo.Lineup, h) >= 0)
            {
                float syn = Defs.RoleSynergyBonus(lo.Lineup);
                foreach (var bd in Defs.ActiveBonds(lo.Lineup))
                    if (!bd.RoleTarget.HasValue || bd.RoleTarget.Value == d.Kind) syn += bd.Dmg;
                m *= 1f + syn;
            }
            return m;
        }

        /// <summary>乡亲局外展示攻击力（与局内 1 星 0 词条无本关增益时的面板攻击严格一致）。</summary>
        public static int HeroDisplayAtk(SaveData s, HeroId h)
        {
            var lo = BuildLoadout(s);
            return (int)Math.Round(HeroBaseAtk(lo, h) * lo.SkillPow[(int)h]);
        }

        /// <summary>升 1 级后增加的真实面板攻击力。</summary>
        public static int HeroNextAtkDelta(SaveData s, HeroId h)
        {
            int lv = s.HeroLv[(int)h];
            if (lv <= 0 || lv >= MaxHeroLv) return 0;
            int cur = HeroDisplayAtk(s, h);
            s.HeroLv[(int)h] = lv + 1;
            int nxt = HeroDisplayAtk(s, h);
            s.HeroLv[(int)h] = lv;
            return Math.Max(1, nxt - cur);
        }

        public static int TeamPower(SaveData s)
        {
            var lo = BuildLoadout(s);
            float p = 0;
            foreach (var h in lo.Lineup)
            {
                var d = Defs.Hero(h);
                p += PowerDps(d) * HeroBaseAtk(lo, h) * lo.SkillPow[(int)h] * lo.HeroSpeed[(int)h];
            }
            float crit = 1f + Math.Min(0.85f, lo.Crit) * (lo.CritDmg - 1f);
            float extra = 1f
                + lo.MainStageDmg * 0.70f
                + (lo.EliteDmg - 1f) * 0.25f + (lo.BossDmg - 1f) * 0.25f
                + lo.ArmorPen * 0.30f + (lo.FlyDmg + lo.ArmorDmg) * 0.15f
                + lo.LordCastDmgStack * 2.2f + lo.PerkDmgStack * 5f + lo.Summon2StarChance * 0.65f;
            float lord = (lo.LordHits - 1) * 0.04f + (lo.LordStun > 0 ? 0.03f : 0)
                + (lo.LordBig - 1f) * 0.05f + (lo.LordWideMul > 1f ? 0.025f : 0)
                + (lo.LordArmorBreak > 0 ? 0.04f : 0) + (lo.LordThirdCrit ? 0.04f : 0)
                + (lo.FlagStun > 0 ? 0.03f : 0) + (lo.MechIds != null ? lo.MechIds.Length * 0.035f : 0);
            double val = (double)p * lo.AllSpeed * crit * 10.0 * extra * (1.0 + lord) + lo.WallMul * 300.0 / Math.Max(0.05, 1.0 - lo.WallResist);
            return (int)Math.Min(int.MaxValue - 1, Math.Max(0.0, val));
        }

        // ---------------- 村长天赋 ----------------

        public const int TalentMax = 250;
        public static int TalentCap(SaveData s) => Math.Min(TalentMax, 6 + s.Cleared * 5 / 2);
        public static int TalentCost(int i) => 60 + 14 * i;

        /// <summary>第 i 个节点（1 起）：每个 +1 攻击，逢 10 再 +5；另按 i%5 给一项副属性。</summary>
        public static int TalentAtk(int i) => 1 + (i % 10 == 0 ? 5 : 0);

        public enum TalentStat { CritDmg, Crit, Wall, Coins, Speed }

        public static TalentStat TalentKind(int i) => (TalentStat)(i % 5);

        public static float TalentValue(TalentStat k) =>
            k == TalentStat.Crit ? 0.004f : k == TalentStat.Wall ? 0.015f : k == TalentStat.Coins ? 4f : k == TalentStat.Speed ? 0.006f : 0.03f;

        public static string TalentStatName(TalentStat k) =>
            k == TalentStat.Crit ? "暴击率" : k == TalentStat.Wall ? "防线生命" : k == TalentStat.Coins ? "开局能量币" : k == TalentStat.Speed ? "攻击速度" : "暴击伤害";

        public static string TalentText(int i)
        {
            if (i % 10 == 0) return $"攻击力 +{TalentAtk(i)}，{Defs.LordSkillName}伤害 +{LordPctStep * 100:0}%";
            var k = TalentKind(i);
            float v = TalentValue(k);
            string sub = k == TalentStat.Coins ? $"{TalentStatName(k)} +{v:0}" : $"{TalentStatName(k)} +{v * 100:0.#}%";
            return $"攻击力 +{TalentAtk(i)}，{sub}";
        }

        /// <summary>前 n 个节点的总加成。逢 10 的节点副属性换成村长技能伤害。</summary>
        public static void TalentSum(int n, out float atk, out float crit, out float critDmg, out float wall, out float coins, out float speed)
        {
            atk = n + n / 10 * 5;
            int Count(int r) => n / 5 + (r != 0 && n % 5 >= r ? 1 : 0);
            critDmg = (Count(0) - n / 10) * TalentValue(TalentStat.CritDmg);
            crit = Count(1) * TalentValue(TalentStat.Crit);
            wall = Count(2) * TalentValue(TalentStat.Wall);
            coins = Count(3) * TalentValue(TalentStat.Coins);
            speed = Count(4) * TalentValue(TalentStat.Speed);
        }

        // ---------------- 村长技能 ----------------

        public const float LordPctStep = 0.5f;

        /// <summary>村长技能伤害倍率（× 攻击力）：基础 200%，天赋每 10 个节点 +50%。</summary>
        public static float LordPct(int talent) => Defs.LordPctBase + LordPctStep * (talent / 10);

        /// <summary>村长技能冷却：基础 40 秒，号角的大招冷却同样生效。</summary>
        public static float LordCd(float ultCdMul) => Defs.LordCdBase * ultCdMul;

        public static bool CanTalent(SaveData s) => s.Talent < TalentCap(s) && s.Copper >= TalentCost(s.Talent + 1);

        public static bool LearnTalent(SaveData s)
        {
            if (!CanTalent(s)) return false;
            s.Copper -= TalentCost(s.Talent + 1);
            s.Talent++;
            Progress(s, Act.Talent);
            return true;
        }

        // ---------------- 装备（村长） ----------------

        public static readonly EquipDef[] Equips =
        {
            new EquipDef { Name = "高音大喇叭", Icon = "eq_weapon", Stat = "攻击力", Per = 3.2f, Cap = 2500f, Pct = false, Role = Role.Fighter },
            new EquipDef { Name = "劳保安全帽", Icon = "eq_helmet", Stat = "防线生命", Per = 0.028f, Cap = 9.0f, Role = Role.Control },
            new EquipDef { Name = "防刺迷彩服", Icon = "eq_armor", Stat = "防线减伤", Per = 0.018f, Cap = 0.45f, Role = Role.Bomber },
            new EquipDef { Name = "防滑解放鞋", Icon = "eq_boots", Stat = "攻击速度", Per = 0.022f, Cap = 0.90f, Role = Role.Archer },
            new EquipDef { Name = "模范村长章", Icon = "eq_amulet", Stat = "暴击率", Per = 0.0022f, Cap = 0.30f, Role = Role.Mage },
            new EquipDef { Name = "手摇警报器", Icon = "eq_horn", Stat = "大招冷却", Per = 0.016f, Cap = 0.40f, Role = Role.Support },
        };

        /// <summary>渐进饱和曲线：明光铠(减伤)/踏云靴(攻速)/盘龙角(冷却) 1~60 级全程平滑有收益，永不早期撞死天花板或攻速鬼畜。</summary>
        public static float EquipCurve(int slot, float raw)
        {
            if (raw <= 0f) return 0f;
            if (slot == 2) return Math.Min(Equips[2].Cap, 0.48f * raw / (raw + 0.65f));
            if (slot == 3) return Math.Min(Equips[3].Cap, 0.95f * raw / (raw + 0.85f));
            if (slot == 5) return Math.Min(Equips[5].Cap, 0.42f * raw / (raw + 0.60f));
            return Math.Min(Equips[slot].Cap, raw);
        }

        /// <summary>装备每 10 级突破一次，给对应职业 +4% 伤害。</summary>
        public const float BreakDmg = 0.04f;
        public static int Breaks(int lv) => lv / 10;

        public static int EquipMax(SaveData s) => Math.Min(120, 5 + s.Cleared * 116 / 200);
        public static int IronCost(int lv) => lv < 12 ? 3 + lv * 2 : lv <= 60 ? 3 + lv * 2 + (lv - 11) * (lv - 10) / 2 : 1348 + (lv - 60) * 35;
        public static int EquipCopper(int lv) => lv < 12 ? 140 + lv * 70 + lv * lv * 7 : lv <= 60 ? 140 + lv * 80 + lv * lv * 18 : 69740 + (lv - 60) * 1850;

        /// <summary>每 10 级一次突破，突破后每级加成提高一成。</summary>
        public static float EquipValue(int slot, int lv, int quality = 0)
        {
            var d = Equips[slot];
            float v = 0;
            for (int i = 1; i <= lv; i++) v += d.Per * (1f + 0.1f * Math.Min(10, (i - 1) / 10));
            return EquipCurve(slot, v * (1f + QualityBonus[Math.Max(0, Math.Min(3, quality))]));
        }

        public static string EquipText(int slot, int lv, int quality = 0)
        {
            var d = Equips[slot];
            float v = EquipValue(slot, lv, quality);
            string sign = slot == 2 || slot == 5 ? "-" : "+";
            return d.Pct ? $"{d.Stat} {sign}{v * 100:0.#}%" : $"{d.Stat} +{v:0}";
        }

        public static string BreakText(int slot, int lv)
        {
            var r = Equips[slot].Role;
            return $"{Defs.RoleName(r)}伤害 +{Breaks(lv) * BreakDmg * 100:0}%";
        }

        public static bool CanForge(SaveData s, int slot)
        {
            int lv = s.EquipLv[slot];
            return lv < EquipMax(s) && s.Iron >= IronCost(lv) && s.Copper >= EquipCopper(lv);
        }

        public static bool Forge(SaveData s, int slot)
        {
            if (!CanForge(s, slot)) return false;
            int lv = s.EquipLv[slot];
            s.Iron -= IronCost(lv);
            s.Copper -= EquipCopper(lv);
            s.EquipLv[slot] = lv + 1;
            Progress(s, Act.Forge);
            return true;
        }

        public static Loadout BuildLoadout(SaveData s, HeroId[] lineup = null, bool gearTrial = false)
        {
            var lo = Loadout.Plain(lineup ?? Lineup(s));
            for (int h = 0; h < Defs.HeroCount; h++)
            {
                int lv = Math.Max(1, s.HeroLv[h]);
                lo.HeroDmg[h] = HeroDmg(lv);
                lo.HeroSpeed[h] = lv >= 30 ? 1.2f : 1f;
                lo.SkillCd[h] = lv >= 15 ? 0.9f : 1f;
                lo.SkillPow[h] = lv >= 25 ? 1.15f : 1f;
                lo.Passive[h] = lv >= PassiveUnlock((HeroId)h);
                lo.HeroBreak35[h] = lv >= Break35Lv;
                lo.HeroBreak45[h] = lv >= Break45Lv;
                lo.Lv[h] = lv;
            }
            int extraTier = gearTrial ? 1 : 0;
            float Eq(int i) => EquipValueFor(s, i, extraTier);
            lo.Atk = BaseAtk + Eq(0);
            lo.Crit = BaseCrit + Eq(4);
            lo.CritDmg = BaseCritDmg + LevelCritDmg(s);
            lo.WallMul = 1f + Eq(1);
            lo.WallResist = Eq(2);
            lo.AllSpeed = 1f + Eq(3);
            lo.StartCoins = 0;
            lo.UltCd = 1f - Eq(5);
            lo.LordPct = Defs.LordPctBase;
            lo.LordCdMul = lo.UltCd;
            for (int i = 0; i < Equips.Length; i++)
                lo.RoleDmg[(int)Equips[i].Role] += Breaks(s.EquipLv[i]) * BreakDmg;
            ApplyExtras(s, lo);
            ApplyLordV2(s, lo);
            ApplyEquipAffixes(s, lo, gearTrial);
            // 修复原顺序 Bug：LordCd 与 LordMul 在所有装备突破/天书/披风/图腾/神兵词条汇总完成后统一结算！
            lo.LordCd = Math.Max(Defs.LordCdBase * 0.45f, Defs.LordCdBase * lo.LordCdMul);
            float sumLv = 0;
            foreach (var h in lo.Lineup) sumLv += lo.HeroDmg[(int)h] * lo.HeroSpeed[(int)h] * lo.RoleDmg[(int)Defs.Hero(h).Kind];
            lo.LordMul = sumLv / lo.Lineup.Length * lo.AllSpeed;
            return lo;
        }

        // ---------------- 关卡 ----------------

        /// <summary>星级和关卡三宝箱同一套条件：通关 1 星，半血 2 星，满血 3 星。</summary>
        public static int StarsFor(float wallPct)
        {
            int n = 0;
            for (int k = 0; k < LevelChestWall.Length; k++) if (wallPct >= LevelChestWall[k]) n++;
            return Math.Max(1, n);
        }

        /// <summary>推演用的入伙节奏：稀有→史诗→传说。结算不再直接送人，玩家拿首通大喇叭券自己去擂鼓。</summary>
        static readonly (int lv, HeroId h)[] Unlocks =
        {
            (3, HeroId.RuanXiaoqi), (5, HeroId.TangLong), (7, HeroId.HuaRong), (9, HeroId.WuSong), (12, HeroId.LingZhen),
            (14, HeroId.WuYong), (16, HeroId.ZhuWu), (18, HeroId.LinChong), (25, HeroId.GongSun), (35, HeroId.HuSanniang),
            (45, HeroId.LuJunyi), (60, HeroId.QinMing), (75, HeroId.GuanSheng), (90, HeroId.DaiZong),
        };

        public static int UnlockLevelOf(HeroId h)
        {
            foreach (var u in Unlocks) if (u.h == h) return u.lv;
            return 0;
        }

        public static HeroId? UnlockAt(int level)
        {
            foreach (var u in Unlocks) if (u.lv == level) return u.h;
            return null;
        }

        public static int SweepFreeCap(SaveData s) => SweepFreeMax + PlayPassBonusSweeps(s);
        public static int SweepQuota(SaveData s) => SweepFreeCap(s) + s.AdSweep * AdSweepGrant;
        public static int SweepLeft(SaveData s) => Math.Max(0, SweepQuota(s) - s.SweepUsed);
        public static int FreeSweepLeft(SaveData s) => SweepLeft(s);
        public static int AdSweepLeft(SaveData s) => Math.Max(0, AdSweepMax - s.AdSweep);
        public static int TotalSweepLeft(SaveData s) => SweepLeft(s) + AdSweepLeft(s) * AdSweepGrant;
        public static bool CanAdSweep(SaveData s) => s.AdSweep < AdSweepMax;

        public static bool GrantAdSweep(SaveData s)
        {
            if (s.AdSweep >= AdSweepMax) return false;
            s.AdSweep++;
            return true;
        }

        /// <summary>单次扫荡常规产出预览（用于广告加次弹窗展示，不消耗体力、不改存档）。</summary>
        public static List<Item> SweepPreview(SaveData s, LevelDef st)
        {
            int n = st.No;
            var list = new List<Item>
            {
                new Item(Cur.Copper, 540 + 115 * n),
                new Item(Cur.Iron, 5 + n / 2),
                new Item(Cur.Page, 3 + (st.Chapter + 1) / 2),
                new Item(Cur.Silk, 32 + 4 * n),
                new Item(Cur.AnyShard, 2 + (st.Chapter + 1) / 2),
            };
            return list;
        }

        public static Rewards BattleRewards(SaveData s, LevelDef st, bool win, int wave, float wallPct, int porters, Rng rng)
        {
            var r = new Rewards();
            int n = st.No;
            if (st.Mode == StageMode.Escort)
            {
                if (porters > 0)
                {
                    r.Add(Cur.Copper, porters * (90 + 22 * n));
                    r.Add(Cur.Iron, Math.Max(1, porters * (2 + n / 8) / 3));
                    r.Add(Cur.Silk, porters * (12 + 2 * n));
                    r.Add(Cur.ForgeStone, Math.Max(8, porters * 3));
                }
                return r;
            }
            if (st.Mode == StageMode.Coop)
            {
                float k = win ? 1f : Math.Max(0.30f, (wave - 1) / (float)Math.Max(1, st.Waves));
                r.Add(Cur.Copper, Math.Max(320, (int)((680 + 110 * n) * k)));
                r.Add(Cur.ForgeStone, Math.Max(12, (int)((24 + n / 2) * k)));
                if (win)
                {
                    r.Add(Cur.GearBox, 1);
                    r.Add(Cur.Refine, n >= 15 ? 3 : 2);
                    r.Add(Cur.Hammer, 1);
                }
                else if (wave >= 4)
                {
                    r.Add(Cur.Refine, 1);
                }
                return r;
            }
            if (st.Mode == StageMode.Daily)
            {
                float k = win ? 1f : Math.Max(0.35f, (wave - 1) / (float)st.Waves);
                r.Add(Cur.Token, win ? 3 : Math.Max(1, (int)Math.Round(2f * k)));
                r.Add(Cur.Iron, Math.Max(4, (int)((16 + n) * k)));
                r.Add(Cur.ForgeStone, Math.Max(10, (int)((26 + n / 2) * k)));
                if (win)
                {
                    r.Add(Cur.Hammer, 1);
                    r.Add(Cur.Ingot, 60);
                }
                return r;
            }
            if (!win)
            {
                float k = Math.Max(0, wave - 1) / (float)st.Waves * 0.55f;
                r.Add(Cur.Copper, (int)((450 + 95 * n) * k));
                return r;
            }
            r.Stars = StarsFor(wallPct);
            r.First = n > s.Cleared;
            var lineup = Lineup(s);
            var h = lineup[rng.Int(lineup.Length)];
            if (r.First)
            {
                // 首通精炼高价值奖励：常规关单关 1 张大喇叭券（小首领 2 张、章末首领 4 张），天书残页与锦缎归拢至星级宝箱及扫荡产出，版面清爽且防通货膨胀
                r.Add(Cur.Copper, 720 + 150 * n);
                r.Add(Cur.Iron, 10 + n * 6 / 5);
                r.Add(Cur.Shard, 3 + (st.Chapter + 1) / 2, h);
                bool bigBoss = n % Defs.LevelsPerChapter == 0;
                bool midBoss = !bigBoss && n % 5 == 0;
                r.Add(Cur.Ingot, bigBoss ? 200 : midBoss ? 120 : 60);
                r.Add(Cur.Token, bigBoss ? 4 : midBoss ? 2 : 1);
                if (bigBoss)
                {
                    r.Add(Cur.Hammer, 2);
                    r.Add(Cur.GearBox, 1);
                    r.Add(Cur.Tome, 1);
                    r.Add(Cur.Meteor, 2);
                }
                else if (midBoss)
                {
                    r.Add(Cur.Hammer, 1);
                    r.Add(Cur.GearBox, 1);
                }
                else if (n <= 9 && n % 2 == 1)
                {
                    r.Add(Cur.Hammer, 1);
                }
            }
            else
            {
                // 复刷/扫荡固定 1 倍常规全维军饷：手打结算可看视频双倍领取，保持「亲自守村 > 快速扫荡」的价值梯队
                r.Add(Cur.Copper, 540 + 115 * n);
                r.Add(Cur.Iron, 5 + n / 2);
                r.Add(Cur.Page, 3 + (st.Chapter + 1) / 2);
                r.Add(Cur.Silk, 32 + 4 * n);
                r.Add(Cur.Shard, 2 + (st.Chapter + 1) / 2, h);
            }
            return r;
        }

        /// <summary>结算面板「双倍领取」加赠：首通关仅对铜钱/精铁/碎片等常规材料翻倍，不翻倍一次性首通大喇叭券/星钻/宝箱，彻底杜绝首日滚雪球崩盘。</summary>
        public static void GiveDoubleBonus(SaveData s, Rewards r)
        {
            if (r == null) return;
            foreach (var it in r.Items)
            {
                if (r.First && (it.Cur == Cur.Token || it.Cur == Cur.Ingot || it.Cur == Cur.Tome || it.Cur == Cur.GearBox || it.Cur == Cur.Hammer || it.Cur == Cur.Meteor))
                    continue;
                Give(s, it);
            }
        }

        /// <summary>结算一局主线或日常/生辰纲：记星、推进度、更新速刷纪录，并发放真实实体神兵掉落。</summary>
        public static void FinishMain(SaveData s, LevelDef st, bool win, Rewards r, int porters = 0, Rng rng = null)
        {
            s.Battles++;
            Progress(s, Act.Battle);
            var rr = rng ?? new Rng(s.Battles * 131 + st.No * 37 + 17);
            if (st.Mode == StageMode.Escort)
            {
                if (porters > 0)
                {
                    s.Wins++;
                    Progress(s, Act.Win);
                    if (r != null)
                    {
                        if (porters >= 4) r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 1, rr));
                        if (porters >= 10) r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 1, rr));
                    }
                    if (st.No > s.BestEscortStage || (st.No == s.BestEscortStage && porters > s.BestEscortPorters))
                    {
                        s.BestEscortStage = st.No;
                        s.BestEscortPorters = porters;
                    }
                    else if (porters > s.BestEscortPorters)
                    {
                        s.BestEscortPorters = porters;
                    }
                }
                return;
            }
            if (!win)
            {
                if (st.Mode == StageMode.Main) s.LostStage = st.No;
                return;
            }
            s.Wins++;
            Progress(s, Act.Win);
            if (st.Mode == StageMode.Coop)
            {
                if (r != null) r.Drops.Add(DropEquip(s, Math.Max(5, s.Cleared), 1, rr));
                return;
            }
            if (st.Mode == StageMode.Daily)
            {
                s.DailyWonDay = s.Day + 1;
                if (r != null) r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 1, rr));
                return;
            }
            if (st.Mode != StageMode.Main) return;
            if (r != null)
            {
                r.Drops.Add(DropEquip(s, st.No, 0, rr));
                if (r.First && st.No % 5 == 0) r.Drops.Add(DropEquip(s, st.No, 1, rr));
            }
            int i = st.No - 1;
            s.Stars[i] = Math.Max(s.Stars[i], r.Stars);
            if (st.No > s.Cleared)
            {
                s.Cleared = st.No;
                s.Selected = Math.Min(Defs.LevelCount, st.No + 1);
            }
            s.Speed15 = 1;
        }

        public static int ChapterStars(SaveData s, int chapter)
        {
            int sum = 0;
            for (int i = 0; i < Defs.LevelsPerChapter; i++) sum += s.Stars[(chapter - 1) * Defs.LevelsPerChapter + i];
            return sum;
        }

        public static readonly int[] ChestStars = { 10, 20, 30 };

        public static Rewards ChestReward(int chapter, int k)
        {
            var r = new Rewards();
            r.Add(Cur.Ingot, 80 + 60 * k + 20 * chapter);
            r.Add(Cur.Token, 2 + 2 * k + (chapter <= 2 ? 1 : 0));
            r.Add(Cur.Iron, 10 * (k + 1) + 5 * chapter);
            r.Add(Cur.Hammer, 1 + k);
            if (k >= 1) r.Add(Cur.Refine, 2 * k);
            return r;
        }

        public static bool CanOpenChest(SaveData s, int chapter, int k) =>
            (s.ChestClaimed[chapter - 1] & (1 << k)) == 0 && ChapterStars(s, chapter) >= ChestStars[k];

        public static Rewards OpenChest(SaveData s, int chapter, int k)
        {
            if (!CanOpenChest(s, chapter, k)) return null;
            s.ChestClaimed[chapter - 1] |= 1 << k;
            var r = ChestReward(chapter, k);
            Give(s, r);
            return r;
        }

        // ---------------- 敲锣摇人 ----------------

        public static int RecruitNeed(int lv) => 10 + lv * 10;
        public const int RecruitMaxLv = 10;

        /// <summary>传说乡亲通关第 6 关即进入招募池（首张传说享受 15 抽新手破冰小保底），首日即可招募并升至 5 级解锁大招。</summary>
        public const int OrangeOpen = 6;
        public static bool OrangeOpened(SaveData s) => s.Cleared >= OrangeOpen;
        public static float OrangeRate(SaveData s) => OrangeOpened(s) ? 0.05f + 0.01f * (s.RecruitLv - 1) : 0f;
        public static float PurpleRate(SaveData s) => 0.30f + 0.01f * (s.RecruitLv - 1);
        public const int OrangePity = 40, FirstOrangePity = 15;

        public static HeroId? GetWish(SaveData s) =>
            s.WishHero > 0 && s.WishHero <= Defs.HeroCount ? (HeroId)(s.WishHero - 1) : (HeroId?)null;

        public static void SetWish(SaveData s, HeroId? h) =>
            s.WishHero = h.HasValue ? (int)h.Value + 1 : 0;

        /// <summary>分章节渐进扩充招募池，防止前期 32 位乡亲一齐稀释碎片导致主力升不动。</summary>
        static bool InRecruitPool(SaveData s, HeroDef d)
        {
            if (s.Cleared >= 20) return true;
            if (s.Cleared >= 10)
                return d.Id <= HeroId.DaiZong || d.Id == HeroId.LiKui || d.Id == HeroId.ZhuWu || d.Id == HeroId.ShiXiu
                    || d.Id == HeroId.XieZhen || d.Id == HeroId.MaLing || d.Id == HeroId.KongLiang || d.Id == HeroId.TangLong
                    || d.Id == HeroId.RuanXiaoqi || d.Id == HeroId.ShiQian;
            // 第 1 章聚焦 14 位核心代表乡亲（含百搭时迁与四大主力传说）
            switch (d.Id)
            {
                case HeroId.HuaRong:
                case HeroId.LingZhen:
                case HeroId.WuSong:
                case HeroId.LuZhiShen:
                case HeroId.WuYong:
                case HeroId.GongSun:
                case HeroId.LinChong:
                case HeroId.LuJunyi:
                case HeroId.QinMing:
                case HeroId.ShiXiu:
                case HeroId.XieZhen:
                case HeroId.MaLing:
                case HeroId.KongLiang:
                case HeroId.RuanXiaoqi:
                case HeroId.ShiQian:
                    return true;
                default:
                    return false;
            }
        }

        static HeroId PickOf(SaveData s, int rarity, Rng rng, HeroId? avoidPrev = null, int[] roundCounts = null)
        {
            var wish = GetWish(s);
            bool wishMatch = wish.HasValue && Defs.Hero(wish.Value).Rarity == rarity && (rarity < 4 || OrangeOpened(s));
            if (wishMatch)
            {
                int wc = roundCounts != null ? roundCounts[(int)wish.Value] : 0;
                if (rng.Chance(0.5f) && wc < 3 && (!avoidPrev.HasValue || avoidPrev.Value != wish.Value || wc == 0))
                    return wish.Value;
            }

            var pool = new List<HeroId>();
            foreach (var d in Defs.Heroes) if (d.Rarity == rarity && InRecruitPool(s, d)) pool.Add(d.Id);
            if (pool.Count == 0)
                foreach (var d in Defs.Heroes) if (d.Rarity == rarity) pool.Add(d.Id);

            // 心愿 50% 判定未中时从候选池剔除心愿乡亲，修复「50% + 池内二次抽中 = 60%+」的叠加偏差
            if (wishMatch && pool.Count > 1)
            {
                var noWish = new List<HeroId>();
                foreach (var h in pool) if (h != wish.Value) noWish.Add(h);
                if (noWish.Count > 0) pool = noWish;
            }

            // 单轮十连防扎堆：非心愿同一乡亲单轮最多出 2 次
            if (roundCounts != null && pool.Count > 1)
            {
                var underCap = new List<HeroId>();
                foreach (var h in pool) if (roundCounts[(int)h] < 2) underCap.Add(h);
                if (underCap.Count > 0) pool = underCap;
            }

            // 防相邻连号：避免连续两抽蹦出同一个乡亲
            if (avoidPrev.HasValue && pool.Count > 1)
            {
                var noAdj = new List<HeroId>();
                foreach (var h in pool) if (h != avoidPrev.Value) noAdj.Add(h);
                if (noAdj.Count > 0) pool = noAdj;
            }

            return pool[rng.Int(pool.Count)];
        }

        /// <summary>在不改变抽出英雄集合的前提下，打散同名相邻并把本轮头号亮点留到第 10 席压轴。</summary>
        static void ArrangePullDrama(SaveData s, List<HeroId> picks)
        {
            int n = picks.Count;
            if (n < 4) return;

            int Score(HeroId h) => Defs.Hero(h).Rarity * 100 + (s.HeroLv[(int)h] == 0 ? 40 : 0);

            int bestIdx = 0, bestScore = -1;
            for (int i = 0; i < n; i++)
            {
                int sc = Score(picks[i]);
                if (sc >= bestScore) { bestScore = sc; bestIdx = i; }
            }
            HeroId finale = picks[bestIdx];
            var rest = new List<HeroId>(n - 1);
            for (int i = 0; i < n; i++) if (i != bestIdx) rest.Add(picks[i]);

            var ordered = new List<HeroId>(n);
            for (int slot = 0; slot < n - 1; slot++)
            {
                HeroId? prev = ordered.Count > 0 ? ordered[ordered.Count - 1] : (HeroId?)null;
                bool prevHigh = prev.HasValue && Defs.Hero(prev.Value).Rarity >= 3;
                int chosen = -1, bestCandScore = -9999;
                for (int j = 0; j < rest.Count; j++)
                {
                    var cand = rest[j];
                    int cs = 0;
                    if (prev.HasValue && cand == prev.Value) cs -= 1000;
                    if (slot == n - 2 && cand == finale) cs -= 800;
                    // 高品质与普通品质自然穿插，避免前 5 张挤成一排紫卡后半程全蓝泄气
                    bool candHigh = Defs.Hero(cand).Rarity >= 3;
                    if (prevHigh && !candHigh) cs += 30;
                    if (!prevHigh && candHigh && slot >= 2) cs += 25;
                    if (cs > bestCandScore) { bestCandScore = cs; chosen = j; }
                }
                ordered.Add(rest[chosen]);
                rest.RemoveAt(chosen);
            }
            ordered.Add(finale);

            for (int i = 0; i < n; i++) picks[i] = ordered[i];
        }

        /// <summary>抽 n 次：十连保底一个紫，首橙 15 抽破冰保底、常规四十抽保底橙；设了心愿单时同品质 50% 必中心愿乡亲。</summary>
        public static List<Pull> Recruit(SaveData s, int n, Rng rng)
        {
            var picks = new List<HeroId>(n);
            var roundCounts = n > 1 ? new int[Defs.HeroCount] : null;
            HeroId? prevHero = null;
            bool purple = false;
            bool firstPullScripted = false;
            for (int i = 0; i < n; i++)
            {
                if (OrangeOpened(s)) s.Pity++;
                s.Pulls++;
                HeroId h;
                if (s.Pulls == 1 && s.HeroLv[(int)GuideFirstHero] == 0)
                {
                    // 新手首抽 100% 保底史诗主力「花荣」，让玩家立刻体验品质跃升与换阵升级闭环
                    h = GuideFirstHero;
                    purple = true;
                    firstPullScripted = true;
                }
                else
                {
                    float r = rng.F();
                    int rar = r < OrangeRate(s) ? 4 : r < OrangeRate(s) + PurpleRate(s) ? 3 : 2;
                    int pityNeed = s.LegendPulled == 0 ? FirstOrangePity : OrangePity;
                    if (OrangeOpened(s) && s.Pity >= pityNeed) rar = 4;
                    if (n >= 10 && i == n - 1 && !purple && rar < 3) rar = 3;
                    if (rar >= 3) purple = true;
                    if (rar == 4) { s.Pity = 0; s.LegendPulled = 1; }
                    h = PickOf(s, rar, rng, prevHero, roundCounts);
                }
                picks.Add(h);
                prevHero = h;
                if (roundCounts != null) roundCounts[(int)h]++;

                s.RecruitExp++;
                while (s.RecruitLv < RecruitMaxLv && s.RecruitExp >= RecruitNeed(s.RecruitLv))
                {
                    s.RecruitExp -= RecruitNeed(s.RecruitLv);
                    s.RecruitLv++;
                }
            }

            if (n >= 5) ArrangePullDrama(s, picks);

            var res = new List<Pull>(n);
            foreach (var h in picks)
            {
                int rar = Defs.Hero(h).Rarity;
                var p = new Pull { Hero = h };
                if (s.HeroLv[(int)h] == 0)
                {
                    s.HeroLv[(int)h] = 1;
                    p.New = true;
                    if (firstPullScripted && h == GuideFirstHero)
                    {
                        // 首抽入伙附赠 4 枚同将碎片，确保下一步乡亲升级（1→2级需3碎片）100%流畅不卡壳
                        s.Shards[(int)h] += 4;
                        p.Shards = 4;
                    }
                }
                else
                {
                    p.Shards = DupShards(rar);
                    s.Shards[(int)h] += p.Shards;
                }
                res.Add(p);
            }
            Progress(s, Act.Recruit, n);
            return res;
        }

        // ---------------- 酒馆聚义信物（招募积分每周半价定向换碎片） ----------------

        public const int CreditsPerPull = 10, WeeklyHalfLimit = 10;

        public static int RecruitCredits(SaveData s) => Math.Max(0, s.Pulls * CreditsPerPull - s.CreditSpent);

        public static int BaseShardCreditPrice(int rarity) => rarity >= 4 ? 20 : rarity == 3 ? 12 : 8;

        public static int NextShardCreditPrice(SaveData s, HeroId h)
        {
            int baseP = BaseShardCreditPrice(Defs.Hero(h).Rarity);
            int bought = s.WeeklyShardBought != null && (int)h < s.WeeklyShardBought.Length ? s.WeeklyShardBought[(int)h] : 0;
            return bought < WeeklyHalfLimit ? baseP / 2 : baseP;
        }

        public static int HalfLeft(SaveData s, HeroId h)
        {
            int bought = s.WeeklyShardBought != null && (int)h < s.WeeklyShardBought.Length ? s.WeeklyShardBought[(int)h] : 0;
            return Math.Max(0, WeeklyHalfLimit - bought);
        }

        public static bool BuyHeroShardWithCredits(SaveData s, HeroId h, int count = 1)
        {
            if (!Owned(s, h) || count <= 0) return false;
            int total = 0;
            int bought = s.WeeklyShardBought[(int)h];
            int baseP = BaseShardCreditPrice(Defs.Hero(h).Rarity);
            for (int i = 0; i < count; i++)
                total += (bought + i) < WeeklyHalfLimit ? baseP / 2 : baseP;
            if (RecruitCredits(s) < total) return false;
            s.CreditSpent += total;
            s.WeeklyShardBought[(int)h] += count;
            s.Shards[(int)h] += count;
            return true;
        }

        // ---------------- 每日任务、签到、巡村 ----------------

        /// <summary>
        /// 出征、体力分好几档：玩得越多领得越多。每条另给活跃度，攒够开活跃宝箱。
        /// </summary>
        public static readonly TaskDef[] Tasks =
        {
            new TaskDef { Name = "登录游戏", Kind = Act.Login, Need = 1, Points = 10, Reward = new Item(Cur.Copper, 1000) },
            new TaskDef { Name = "守村 3 次", Kind = Act.Battle, Need = 3, Points = 10, Reward = new Item(Cur.Ingot, 30) },
            new TaskDef { Name = "守村 6 次", Kind = Act.Battle, Need = 6, Points = 10, Reward = new Item(Cur.Token, 1) },
            new TaskDef { Name = "守村 10 次", Kind = Act.Battle, Need = 10, Points = 15, Reward = new Item(Cur.Token, 1) },
            new TaskDef { Name = "获胜 3 次", Kind = Act.Win, Need = 3, Points = 10, Reward = new Item(Cur.Iron, 15) },
            new TaskDef { Name = "消耗体力 30 点", Kind = Act.Stamina, Need = 30, Points = 10, Reward = new Item(Cur.Stamina, 15) },
            new TaskDef { Name = "消耗体力 60 点", Kind = Act.Stamina, Need = 60, Points = 15, Reward = new Item(Cur.Token, 1) },
            new TaskDef { Name = "升级乡亲 1 次", Kind = Act.HeroUp, Need = 1, Points = 5, Reward = new Item(Cur.Copper, 1500) },
            new TaskDef { Name = "强化装备 2 次", Kind = Act.Forge, Need = 2, Points = 5, Reward = new Item(Cur.Iron, 15) },
            new TaskDef { Name = "敲锣摇人 3 次", Kind = Act.Recruit, Need = 3, Points = 10, Reward = new Item(Cur.Ingot, 50) },
            new TaskDef { Name = "观看广告 2 次", Kind = Act.Ad, Need = 2, Points = 10, Reward = new Item(Cur.Ingot, 60) },
        };

        public static readonly int[] ActBoxNeed = { 20, 40, 60, 80, 100 };

        public static Item[] ActBoxReward(int k)
        {
            switch (k)
            {
                case 0: return new[] { new Item(Cur.Copper, 2000), new Item(Cur.Iron, 10) };
                case 1: return new[] { new Item(Cur.Token, 1), new Item(Cur.Ingot, 30) };
                case 2: return new[] { new Item(Cur.Token, 2), new Item(Cur.Hammer, 1) };
                case 3: return new[] { new Item(Cur.AnyShard, 10), new Item(Cur.Refine, 2) };
                default: return new[] { new Item(Cur.Token, 2), new Item(Cur.Stamina, 30), new Item(Cur.GearBox, 1) };
            }
        }

        public static readonly int ActCount = Enum.GetValues(typeof(Act)).Length;

        public static void Progress(SaveData s, Act a, int n = 1)
        {
            int i = (int)a;
            if (s.Task == null || i >= s.Task.Length) return;
            s.Task[i] += n;
            if (i < s.Life.Length) s.Life[i] += n;
            if (i < s.SprintAct.Length) s.SprintAct[i] += n;
        }

        public static int TaskCount(SaveData s, int i) => Math.Min(Tasks[i].Need, s.Task[(int)Tasks[i].Kind]);
        public static bool TaskDone(SaveData s, int i) => s.Task[(int)Tasks[i].Kind] >= Tasks[i].Need;
        public static bool TaskTaken(SaveData s, int i) => (s.TaskClaimed & (1 << i)) != 0;

        public static bool ClaimTask(SaveData s, int i)
        {
            if (!TaskDone(s, i) || TaskTaken(s, i)) return false;
            s.TaskClaimed |= 1 << i;
            Give(s, Tasks[i].Reward);
            return true;
        }

        /// <summary>今日活跃度：已领任务的积分之和。</summary>
        public static int ActPoints(SaveData s)
        {
            int n = 0;
            for (int i = 0; i < Tasks.Length; i++) if (TaskTaken(s, i)) n += Tasks[i].Points;
            return n;
        }

        public static bool CanActBox(SaveData s, int k) => (s.ActBox & (1 << k)) == 0 && ActPoints(s) >= ActBoxNeed[k];

        public static Item[] OpenActBox(SaveData s, int k)
        {
            if (!CanActBox(s, k)) return null;
            s.ActBox |= 1 << k;
            var r = ActBoxReward(k);
            foreach (var it in r) Give(s, it);
            return r;
        }

        public static int TaskBadge(SaveData s)
        {
            int n = 0;
            for (int i = 0; i < Tasks.Length; i++) if (TaskDone(s, i) && !TaskTaken(s, i)) n++;
            for (int k = 0; k < ActBoxNeed.Length; k++) if (CanActBox(s, k)) n++;
            return n;
        }

        public static readonly Item[] SignRewards =
        {
            new Item(Cur.Ingot, 100), new Item(Cur.Token, 2), new Item(Cur.Copper, 3000), new Item(Cur.Iron, 30),
            new Item(Cur.Token, 3), new Item(Cur.Ingot, 300), new Item(Cur.Shard, 20, HeroId.ZhangQing),
        };

        public static bool CanSign(SaveData s, int day) => s.SignDay != day && s.SignDays < SignRewards.Length;

        public static Item? Sign(SaveData s, int day)
        {
            if (!CanSign(s, day)) return null;
            var it = SignRewards[s.SignDays];
            s.SignDays++;
            s.SignDay = day;
            if (it.Cur == Cur.Shard && s.HeroLv[(int)it.Hero] == 0)
            {
                s.HeroLv[(int)it.Hero] = 1;
                return it;
            }
            Give(s, it);
            return it;
        }

        public static int IdleCopperPerHour(SaveData s) => 400 + 90 * s.Cleared;
        public static float IdleIronPerHour(SaveData s) => 3 + s.Cleared / 4f;
        public static float IdlePagePerHour(SaveData s) => 0.8f + s.Cleared / 40f;
        public static float IdleShardPerHour(SaveData s) => 1.2f + s.Cleared / 20f;

        public static Rewards IdleRewards(SaveData s, double hours)
        {
            hours = Math.Max(0, Math.Min(IdleCapHours, hours));
            var r = new Rewards();
            r.Add(Cur.Copper, (int)(IdleCopperPerHour(s) * hours));
            r.Add(Cur.Iron, (int)(IdleIronPerHour(s) * hours));
            r.Add(Cur.Silk, (int)(IdleSilkPerHour(s) * hours));
            r.Add(Cur.Page, (int)(IdlePagePerHour(s) * hours));
            int totalShards = (int)(IdleShardPerHour(s) * hours);
            var lineup = Lineup(s);
            if (totalShards > 0 && lineup.Length > 0)
            {
                int baseEach = totalShards / lineup.Length;
                int extra = totalShards % lineup.Length;
                for (int i = 0; i < lineup.Length; i++)
                {
                    int cnt = baseEach + (i < extra ? 1 : 0);
                    if (cnt > 0) r.Add(Cur.Shard, cnt, lineup[i]);
                }
            }
            r.Add(Cur.Token, (int)(hours / 4));
            if (hours >= 6.0) r.Add(Cur.GearBox, 1);
            return r;
        }

        /// <summary>刚领完挂机收益时展示的满仓产出预览（让 2×5 奖励盘永不空洞）。</summary>
        public static List<Item> IdlePreview(SaveData s)
        {
            var r = IdleRewards(s, IdleCapHours);
            r.Items.RemoveAll(x => x.N <= 0);
            return r.Items;
        }

        /// <summary>登录进入主页时是否集中展示「巡村奖励（挂机 + 扫荡）」：
        /// 离线满 10 分钟或已通关第 1 关且还有免费扫荡即展示；0 关新手刚开局不打断首战。</summary>
        public static bool ShouldShowLoginPatrol(SaveData s, long now)
        {
            if (IdleHours(s, now) >= 10.0 / 60.0) return true;
            return s.Cleared >= 1 && SweepLeft(s) > 0;
        }

        public static double IdleHours(SaveData s, long now) => Math.Min(IdleCapHours, Math.Max(0, now - s.IdleAt) / 3600.0);

        /// <summary>离线巡村看视频暴击倍率。</summary>
        public const float IdleAdMultiplier = 2.5f;

        public static Rewards CollectIdle(SaveData s, long now) => CollectIdle(s, now, 1f);

        /// <summary>
        /// 领取离线巡村收益（支持普通 1× 免费领取，或观影 2.5× 暴击领取）：
        /// - mult > 1 时所有道具按向上取整放大（原值 > 0 必放大），离线 ≥ 4 小时且倍率 ≥ 2 时额外加赠 1 件神兵；
        /// - 领取后重置 IdleAt = now，防重领。
        /// </summary>
        public static Rewards CollectIdle(SaveData s, long now, float mult)
        {
            double h = IdleHours(s, now);
            var r = IdleRewards(s, h);
            float m = mult > 1f ? mult : 1f;
            if (m > 1.001f)
            {
                for (int i = 0; i < r.Items.Count; i++)
                {
                    var it = r.Items[i];
                    if (it.N > 0)
                        r.Items[i] = new Item(it.Cur, (int)Math.Ceiling(it.N * m));
                }
            }
            Give(s, r);
            if (h >= 4.0)
            {
                var rng = new Rng((int)(now & 0x7FFFFFFF) ^ (s.Cleared * 131 + 19));
                r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 0, rng));
                if (h >= 8.0 - 1e-4) r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 0, rng));
                if (m >= 2.0f) r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 0, rng));
            }
            s.IdleAt = now;
            return r;
        }

        // ---------------- 图鉴 ----------------

        public static int CodexGroupOf(EnemyDef d) => d.IsBoss ? 2 : d.Big ? 1 : 0;

        public static int CodexReward(EnemyDef d) => d.IsBoss ? 100 : d.Big ? 50 : 20;

        public static (int seen, int total) CodexProgress(SaveData s, int group)
        {
            int seen = 0, total = 0;
            foreach (var d in Defs.Enemies)
            {
                if (CodexGroupOf(d) != group) continue;
                total++;
                if (s.Seen[(int)d.Kind] > 0) seen++;
            }
            return (seen, total);
        }

        /// <summary>各分类集齐一定数量后的里程碑宝箱门槛（约过半即可开，不必苦等最后一章）。</summary>
        public static int CodexBoxNeed(int group)
        {
            int total = 0;
            foreach (var d in Defs.Enemies) if (CodexGroupOf(d) == group) total++;
            return group == 0 ? Math.Min(total, 10) : Math.Min(total, 5);
        }

        public static Item[] CodexBoxRewards(int group) => group == 2
            ? new[] { new Item(Cur.Ingot, 300), new Item(Cur.Token, 2), new Item(Cur.Hammer, 2) }
            : group == 1
                ? new[] { new Item(Cur.Ingot, 160), new Item(Cur.Token, 1), new Item(Cur.Refine, 2) }
                : new[] { new Item(Cur.Ingot, 180), new Item(Cur.Token, 1) };

        public static bool CodexBoxTaken(SaveData s, int group) => (s.CodexBox & (1 << group)) != 0;

        public static bool CanClaimCodexBox(SaveData s, int group)
        {
            if (group < 0 || group >= 3 || CodexBoxTaken(s, group)) return false;
            return CodexProgress(s, group).seen >= CodexBoxNeed(group);
        }

        public static Item[] ClaimCodexBox(SaveData s, int group)
        {
            if (!CanClaimCodexBox(s, group)) return null;
            s.CodexBox |= 1 << group;
            var got = CodexBoxRewards(group);
            foreach (var it in got) Give(s, it);
            return got;
        }

        public static bool ClaimCodex(SaveData s, EnemyKind k)
        {
            if (s.Seen[(int)k] != 1) return false;
            s.Seen[(int)k] = 2;
            s.Ingots += CodexReward(Defs.Enemy(k));
            return true;
        }

        public static int CodexGroupBadge(SaveData s, int group)
        {
            int n = CanClaimCodexBox(s, group) ? 1 : 0;
            foreach (var d in Defs.Enemies)
                if (CodexGroupOf(d) == group && s.Seen[(int)d.Kind] == 1) n++;
            return n;
        }

        public static int CodexBadge(SaveData s) =>
            CodexGroupBadge(s, 0) + CodexGroupBadge(s, 1) + CodexGroupBadge(s, 2);

        public static void MarkSeen(SaveData s, IEnumerable<EnemyKind> kinds)
        {
            foreach (var k in kinds)
                if (s.Seen[(int)k] == 0) s.Seen[(int)k] = 1;
        }

        // ---------------- 商城 ----------------

        public sealed class ShopDef
        {
            public string Name, Icon;
            public Item Get;
            public int Price;
            /// <summary>0 星钻购买，1 看广告。</summary>
            public bool Ad;
        }

        public static ShopDef[] Shop(SaveData s) => new[]
        {
            new ShopDef { Name = "免费星钻", Icon = "ic_ingot", Get = new Item(Cur.Ingot, 60), Ad = true },
            new ShopDef { Name = "免费体力", Icon = "ic_wine", Get = new Item(Cur.Stamina, 30), Ad = true },
            new ShopDef { Name = "大喇叭券", Icon = "ic_token", Get = new Item(Cur.Token, 1), Price = 150 },
            new ShopDef { Name = "大喇叭券×10", Icon = "ic_token", Get = new Item(Cur.Token, 10), Price = 1350 },
            new ShopDef { Name = "破译扳手×2", Icon = "ic_hammer", Get = new Item(Cur.Hammer, 2), Price = 200 },
            new ShopDef { Name = "改装芯片×4", Icon = "ic_refine", Get = new Item(Cur.Refine, 4), Price = 120 },
            new ShopDef { Name = "一箱合金钢", Icon = "ic_iron", Get = new Item(Cur.Iron, 30 + s.Cleared), Price = 120 },
            new ShopDef { Name = "一卷防弹布", Icon = "ic_silk", Get = new Item(Cur.Silk, 400 + 20 * s.Cleared), Price = 100 },
        };

        // ---------------- 数值参考（适配 20 章 200 关长线生命周期） ----------------

        static int ExpectedLv(int n)
        {
            if (n <= 10) return 1 + (int)((n - 1) * 0.72f);
            if (n <= 15) return 7 + (int)((n - 10) * 0.60f);
            if (n <= 45) return 10 + (int)((n - 15) * 0.34f);
            if (n <= 100) return Math.Min(MaxHeroLv, 20 + (int)((n - 45) * 0.19f));
            return Math.Min(MaxHeroLv, 30 + (int)((n - 100) * 0.21f));
        }
        static int ExpectedEquip(int n)
        {
            int cap = Math.Min(120, 5 + (n - 1) * 116 / 200);
            int raw = n <= 15 ? (int)((n - 1) * 0.85f) : 11 + (int)((n - 15) * 0.59f);
            return Math.Min(cap, raw);
        }
        static int ExpectedEquipQ(int n) => n >= 55 ? 3 : n >= 22 ? 2 : n >= 6 ? 1 : 0;
        static int ExpectedEquipNewQ(int n) => n >= 115 ? 5 : MigrateOldEquipQ(ExpectedEquipQ(n));
        static int ExpectedCloakTier(int n) => n <= 3 ? 1 : n <= 100 ? Math.Min(10, 1 + (n - 2) * 9 / 96) : Math.Min(CloakTierMax, 10 + (n - 100) * (CloakTierMax - 10) / 95);
        static int ExpectedPage(int n) => n <= 3 ? 0 : n <= 100 ? Math.Min(100, (n - 2) * 100 / 96) : Math.Min(PageMax, 100 + (n - 100) * (PageMax - 100) / 96);
        static int ExpectedTotemRarityAt(int n, int k)
        {
            if (k == 0 && n >= 3) return n >= 55 ? 4 : n >= 24 ? 3 : 2; // 开档即赠 1 枚史诗兽魂
            int age = n - 3 - k * 3;
            return age >= 58 ? 4 : age >= 30 ? 3 : age >= 9 ? 2 : 1;
        }
        static int ExpectedTotemCount(int n)
        {
            if (n <= 2) return 0;
            int openPerSlot = 0;
            for (int k = 0; k < TotemSocketUnlockCleared.Length; k++)
                if (n - 1 >= TotemSocketUnlockCleared[k]) openPerSlot++;
            int want = 2 + (n - 2) * 22 / 86;
            return Math.Min(6 * openPerSlot, want);
        }

        /// <summary>打到第 n 关前首通解锁的乡亲数。</summary>
        static int ExpectedUnlocked(int n)
        {
            int k = 0;
            foreach (var u in Unlocks) if (u.lv <= n - 1) k++;
            return k;
        }

        /// <summary>正常推进到第 n 关时的真实局外养成基准（含乡亲等级、装备强化与品质、剑诀、天罡战氅品阶、神宠徽章）：调难度曲线、写单测共用。</summary>
        public static SaveData ExpectedSave(int n)
        {
            var s = NewSave(0);
            int lv = ExpectedLv(n);
            foreach (var h in Starters) s.HeroLv[(int)h] = lv;
            foreach (var u in Unlocks)
                if (u.lv <= n - 1) s.HeroLv[(int)u.h] = Math.Max(1, lv - 4);
            for (int i = 0; i < Starters.Length; i++)
            {
                var role = Defs.Hero(Starters[i]).Kind;
                foreach (var u in Unlocks)
                    if (u.lv <= n - 1 && Defs.Hero(u.h).Kind == role && Defs.Hero(u.h).Rarity > Defs.Hero((HeroId)s.Lineup[i]).Rarity)
                        s.Lineup[i] = (int)u.h;
                s.HeroLv[s.Lineup[i]] = lv;
            }
            if (s.Presets != null) Array.Copy(s.Lineup, 0, s.Presets, s.Preset * 4, 4);
            s.Cleared = Math.Max(0, n - 1);
            int eq = ExpectedEquip(n), eqQ = ExpectedEquipQ(n);
            int eqTier = EquipTierOfStage(n), eqNewQ = ExpectedEquipNewQ(n);
            s.EquipBag.Clear();
            s.NextEquipId = 1;
            for (int i = 0; i < s.EquipLv.Length; i++)
            {
                s.EquipLv[i] = eq;
                s.EquipQ[i] = eqQ;
                var item = new EquipData { Id = s.NextEquipId++, Slot = i, Tier = eqTier, Quality = eqNewQ, AffixKind = new int[0], AffixRank = new int[0] };
                s.EquipBag.Add(item);
                s.EquipEquipped[i] = item.Id;
            }
            s.LordV2Migrated = 1;
            s.Talent = 0;
            s.PageLv = ExpectedPage(n);
            int cTier = ExpectedCloakTier(n);
            s.CloakExp = CloakTierExp[cTier - 1];
            s.CloakLv = cTier;
            // 基准档不算随机洗炼词条与村口机关，保留洗炼/机关/幻化作为真实正收益突破口
            if (s.CloakAffix != null) Array.Clear(s.CloakAffix, 0, s.CloakAffix.Length);
            if (s.MechLv != null) Array.Clear(s.MechLv, 0, s.MechLv.Length);
            if (s.MechSlot != null) Array.Clear(s.MechSlot, 0, s.MechSlot.Length);

            s.Totems.Clear();
            Array.Clear(s.TotemEquipped, 0, s.TotemEquipped.Length);
            int tCnt = ExpectedTotemCount(n);
            for (int k = 0; k < tCnt; k++)
            {
                int slot = k % 6, sock = k / 6;
                int tRar = ExpectedTotemRarityAt(n, k);
                var td = new TotemData { Id = k + 1, Beast = slot, Slot = slot, Rarity = tRar, Kind = 0 };
                s.Totems.Add(td);
                s.TotemEquipped[slot * TotemSocketsPerSlot + sock] = td.Id;
            }
            s.NextTotemId = tCnt + 1;
            SaveCurrentEquipPreset(s);
            return s;
        }

        static readonly float PlainCrit = 1f + BaseCrit * (BaseCritDmg - 1f);

        /// <summary>一位乡亲的局外综合输出倍率（相对 1 级白板）：含装备、剑诀、村长等级、乡亲等级、职业突破、天罡战氅、神宠徽章、攻速与暴击期望。</summary>
        public static float PowerOf(Loadout lo, HeroId h)
        {
            var d = Defs.Hero(h);
            float crit = 1f + Math.Min(0.8f, lo.Crit) * (lo.CritDmg - 1f);
            return lo.Atk / BaseAtk * lo.DmgMul * lo.ModeDmgMul * lo.HeroDmg[(int)h] * lo.HeroSpeed[(int)h] * lo.AllSpeed * lo.RoleDmg[(int)d.Kind] * crit / PlainCrit;
        }

        /// <summary>被动、技能冷却、开局强化、技能伤害及 35/45 级终局突破这几档解锁的大致收益。</summary>
        public static float UnlockFactor(int lv) =>
            (lv >= 5 ? 1.08f : 1f) * (lv >= 15 ? 1.11f : 1f) * (lv >= 20 ? 1.06f : 1f) * (lv >= 25 ? 1.15f : 1f)
            * (lv >= 35 ? 1.05f : 1f) * (lv >= 45 ? 1.08f : 1f);

        /// <summary>ExpectedSave(n) 的单个乡亲输出倍率，不依赖关卡表，关卡表初始化时可以调。和 PowerOf(BuildLoadout(ExpectedSave(n))) 严格一致。</summary>
        public static float ExpectedPower(int n)
        {
            int lv = ExpectedLv(n);
            int lv2 = Math.Max(1, lv - 4);
            int eq = ExpectedEquip(n), eqTier = EquipTierOfStage(n), eqQ = ExpectedEquipNewQ(n);
            int cTier = ExpectedCloakTier(n), page = ExpectedPage(n);
            int cleared = Math.Max(0, n - 1);
            int lordBonus = Math.Max(0, LordLevelFromExp(cleared * 60, out _) - 1);
            int tCnt = ExpectedTotemCount(n);
            int tAtkSum = 0;
            float tDmgSum = 0f;
            for (int k = 0; k < tCnt; k++)
            {
                int r = ExpectedTotemRarityAt(n, k);
                tAtkSum += TotemBaseAtk[r];
                tDmgSum += TotemVal(0, r);
            }
            PageMilestoneSum(page, out _, out _, out var pDmg);
            float atk = BaseAtk + 2f * lordBonus + PageAtk(page) + EquipValueByTier(0, eq, eqTier, eqQ) + tAtkSum;
            float dmgMul = 1f + pDmg + CloakTierDmg(cTier) + tDmgSum;
            if (eqTier >= GodForgeMinTier) { atk *= 1.12f; dmgMul += 0.18f; }
            float critRate = Math.Min(0.8f, BaseCrit + EquipValueByTier(4, eq, eqTier, eqQ));
            float critDmg = BaseCritDmg + (4 * (lv - 1) + ExpectedUnlocked(n) * (lv2 - 1)) * CritDmgPerLv;
            float crit = 1f + critRate * (critDmg - 1f);
            float speed = (lv >= 30 ? 1.2f : 1f) * (1f + EquipValueByTier(3, eq, eqTier, eqQ));
            float role = 1f + Breaks(eq) * BreakDmg;
            return atk / BaseAtk * dmgMul * HeroDmg(lv) * speed * role * crit / PlainCrit * UnlockFactor(lv);
        }

        static float RarityWeight(int r) => r >= 4 ? 1.15f : r == 3 ? 1f : 0.76f;

        /// <summary>ExpectedSave(n) 出战阵容的品质系数：开局四个稀有偏弱，随史诗/传说入伙回到 1（以史诗为主的阵容为基准，封顶 0.96）。</summary>
        public static float ExpectedRoster(int n)
        {
            float sum = 0;
            foreach (var st in Starters)
            {
                var role = Defs.Hero(st).Kind;
                int best = Defs.Hero(st).Rarity;
                foreach (var u in Unlocks)
                    if (u.lv <= n - 1 && Defs.Hero(u.h).Kind == role) best = Math.Max(best, Defs.Hero(u.h).Rarity);
                sum += RarityWeight(best);
            }
            return Math.Min(0.96f, sum / 4f / ((3 * RarityWeight(3) + RarityWeight(4)) / 4f));
        }

        /// <summary>ExpectedSave(n) 的寨墙等效血量倍率（头盔、村长等级、剑诀、天罡战氅加血，铠甲减伤）。</summary>
        public static float ExpectedWall(int n)
        {
            int eq = ExpectedEquip(n), eqTier = EquipTierOfStage(n), eqQ = ExpectedEquipNewQ(n);
            int cTier = ExpectedCloakTier(n), page = ExpectedPage(n);
            int lordBonus = Math.Max(0, LordLevelFromExp(Math.Max(0, n - 1) * 60, out _) - 1);
            PageMilestoneSum(page, out var pWall, out _, out _);
            return (1f + EquipValueByTier(1, eq, eqTier, eqQ) + 0.015f * lordBonus + pWall + CloakTierWall(cTier)) / (1f - EquipValueByTier(2, eq, eqTier, eqQ));
        }

        // ---------------- 排行榜进度里程碑 & 荣耀称号 ----------------

        public const int RankLikesMax = 3;

        public sealed class RankMilestoneDef
        {
            public int Stage;
            public string Name;
            public Item[] Items;
        }

        public static readonly RankMilestoneDef[] RankMilestones =
        {
            new RankMilestoneDef { Stage = 2,   Name = "初露锋芒", Items = new[] { new Item(Cur.Ingot, 60),  new Item(Cur.Copper, 1200) } },
            new RankMilestoneDef { Stage = 5,   Name = "智退潜舰", Items = new[] { new Item(Cur.Ingot, 100), new Item(Cur.Token, 2) } },
            new RankMilestoneDef { Stage = 10,  Name = "守住村口", Items = new[] { new Item(Cur.Ingot, 150), new Item(Cur.Hammer, 2), new Item(Cur.Meteor, 2) } },
            new RankMilestoneDef { Stage = 15,  Name = "名震全乡", Items = new[] { new Item(Cur.Ingot, 180), new Item(Cur.Token, 3) } },
            new RankMilestoneDef { Stage = 20,  Name = "守卫麦田", Items = new[] { new Item(Cur.Ingot, 220), new Item(Cur.Refine, 4), new Item(Cur.Tome, 1) } },
            new RankMilestoneDef { Stage = 25,  Name = "威震全县", Items = new[] { new Item(Cur.Ingot, 260), new Item(Cur.Hammer, 3), new Item(Cur.Meteor, 3) } },
            new RankMilestoneDef { Stage = 30,  Name = "大集立功", Items = new[] { new Item(Cur.Ingot, 300), new Item(Cur.Token, 4),  new Item(Cur.Tome, 2) } },
            new RankMilestoneDef { Stage = 35,  Name = "铁甲克星", Items = new[] { new Item(Cur.Ingot, 340), new Item(Cur.Refine, 6), new Item(Cur.Meteor, 4) } },
            new RankMilestoneDef { Stage = 40,  Name = "雪夜退敌", Items = new[] { new Item(Cur.Ingot, 380), new Item(Cur.Hammer, 4), new Item(Cur.Tome, 2) } },
            new RankMilestoneDef { Stage = 50,  Name = "击退母舰", Items = new[] { new Item(Cur.Ingot, 500), new Item(Cur.Token, 6),  new Item(Cur.Meteor, 6) } },
            new RankMilestoneDef { Stage = 55,  Name = "云海立功", Items = new[] { new Item(Cur.Ingot, 420), new Item(Cur.Hammer, 4), new Item(Cur.Meteor, 5) } },
            new RankMilestoneDef { Stage = 60,  Name = "固守水库", Items = new[] { new Item(Cur.Ingot, 520), new Item(Cur.Token, 6),  new Item(Cur.Tome, 2) } },
            new RankMilestoneDef { Stage = 65,  Name = "草原护牧", Items = new[] { new Item(Cur.Ingot, 460), new Item(Cur.Refine, 8), new Item(Cur.Meteor, 6) } },
            new RankMilestoneDef { Stage = 70,  Name = "县道破阵", Items = new[] { new Item(Cur.Ingot, 560), new Item(Cur.Token, 6),  new Item(Cur.Tome, 3) } },
            new RankMilestoneDef { Stage = 75,  Name = "灯会退敌", Items = new[] { new Item(Cur.Ingot, 500), new Item(Cur.Hammer, 5), new Item(Cur.Meteor, 6) } },
            new RankMilestoneDef { Stage = 80,  Name = "果园防空", Items = new[] { new Item(Cur.Ingot, 600), new Item(Cur.Token, 8),  new Item(Cur.Tome, 3) } },
            new RankMilestoneDef { Stage = 85,  Name = "稻田奇功", Items = new[] { new Item(Cur.Ingot, 550), new Item(Cur.Refine, 10), new Item(Cur.Meteor, 8) } },
            new RankMilestoneDef { Stage = 90,  Name = "温泉破冰", Items = new[] { new Item(Cur.Ingot, 650), new Item(Cur.Token, 8),  new Item(Cur.Tome, 4) } },
            new RankMilestoneDef { Stage = 95,  Name = "农机总攻", Items = new[] { new Item(Cur.Ingot, 650), new Item(Cur.Hammer, 6), new Item(Cur.Meteor, 10) } },
            new RankMilestoneDef { Stage = 100, Name = "全村集合", Items = new[] { new Item(Cur.Ingot, 1000), new Item(Cur.Token, 10), new Item(Cur.Tome, 5) } },
            new RankMilestoneDef { Stage = 110, Name = "镇守渔港", Items = new[] { new Item(Cur.Ingot, 750),  new Item(Cur.Token, 8),  new Item(Cur.Meteor, 10) } },
            new RankMilestoneDef { Stage = 120, Name = "打通盘山", Items = new[] { new Item(Cur.Ingot, 800),  new Item(Cur.Hammer, 6), new Item(Cur.Tome, 4) } },
            new RankMilestoneDef { Stage = 130, Name = "水乡凯歌", Items = new[] { new Item(Cur.Ingot, 850),  new Item(Cur.Token, 10), new Item(Cur.Meteor, 12) } },
            new RankMilestoneDef { Stage = 140, Name = "银河凯旋", Items = new[] { new Item(Cur.Ingot, 900),  new Item(Cur.Refine, 12), new Item(Cur.Tome, 5) } },
            new RankMilestoneDef { Stage = 150, Name = "破阵先锋", Items = new[] { new Item(Cur.Ingot, 1200), new Item(Cur.Token, 12), new Item(Cur.Tome, 6) } },
            new RankMilestoneDef { Stage = 160, Name = "光伏防线", Items = new[] { new Item(Cur.Ingot, 950),  new Item(Cur.Hammer, 8), new Item(Cur.Meteor, 12) } },
            new RankMilestoneDef { Stage = 170, Name = "轨道先锋", Items = new[] { new Item(Cur.Ingot, 1000), new Item(Cur.Token, 12), new Item(Cur.Tome, 6) } },
            new RankMilestoneDef { Stage = 180, Name = "靖海平波", Items = new[] { new Item(Cur.Ingot, 1100), new Item(Cur.Refine, 14), new Item(Cur.Meteor, 14) } },
            new RankMilestoneDef { Stage = 190, Name = "村委标兵", Items = new[] { new Item(Cur.Ingot, 1200), new Item(Cur.Token, 14), new Item(Cur.Tome, 7) } },
            new RankMilestoneDef { Stage = 200, Name = "星际劝退尊", Items = new[] { new Item(Cur.Ingot, 1800), new Item(Cur.Token, 20), new Item(Cur.Tome, 8) } },
        };

        static bool HasBit(int lo, int hi, int i) => i < 0 || i >= 60 ? false : i < 30 ? (lo & (1 << i)) != 0 : (hi & (1 << (i - 30))) != 0;
        static void MarkBit(ref int lo, ref int hi, int i)
        {
            if (i < 0 || i >= 60) return;
            if (i < 30) lo |= 1 << i;
            else hi |= 1 << (i - 30);
        }

        public static bool RankMilestoneGot(SaveData s, int i) => HasBit(s.RankClaimed, s.RankClaimedEx, i);

        public static bool CanClaimRankMilestone(SaveData s, int i) =>
            i >= 0 && i < RankMilestones.Length && s.Cleared >= RankMilestones[i].Stage && !RankMilestoneGot(s, i);

        public static int RankRewardBadge(SaveData s)
        {
            int n = 0;
            for (int i = 0; i < RankMilestones.Length; i++)
                if (CanClaimRankMilestone(s, i)) n++;
            return n;
        }

        public static List<Item> ClaimRankMilestone(SaveData s, int i)
        {
            var got = new List<Item>();
            if (!CanClaimRankMilestone(s, i)) return got;
            MarkBit(ref s.RankClaimed, ref s.RankClaimedEx, i);
            foreach (var it in RankMilestones[i].Items)
            {
                Give(s, it);
                got.Add(it);
            }
            return got;
        }

        public static List<Item> ClaimAllRankMilestones(SaveData s)
        {
            var merged = new List<Item>();
            for (int i = 0; i < RankMilestones.Length; i++)
            {
                if (!CanClaimRankMilestone(s, i)) continue;
                MarkBit(ref s.RankClaimed, ref s.RankClaimedEx, i);
                foreach (var it in RankMilestones[i].Items)
                {
                    Give(s, it);
                    int k = merged.FindIndex(x => x.Cur == it.Cur && x.Hero == it.Hero);
                    if (k >= 0) merged[k] = new Item(it.Cur, merged[k].N + it.N, it.Hero);
                    else merged.Add(it);
                }
            }
            return merged;
        }

        // ---------------- 排行榜战力冲榜里程碑 & 劫纲积分 ----------------

        public sealed class PowerMilestoneDef
        {
            public int Power;
            public string Name;
            public Item[] Items;
        }

        public static readonly PowerMilestoneDef[] PowerMilestones =
        {
            new PowerMilestoneDef { Power = 2500,     Name = "初露锋芒", Items = new[] { new Item(Cur.Ingot, 60),  new Item(Cur.Copper, 1500) } },
            new PowerMilestoneDef { Power = 4000,     Name = "村口能手", Items = new[] { new Item(Cur.Ingot, 90),  new Item(Cur.Token, 2) } },
            new PowerMilestoneDef { Power = 6000,     Name = "气贯长虹", Items = new[] { new Item(Cur.Ingot, 120), new Item(Cur.Hammer, 2), new Item(Cur.Meteor, 2) } },
            new PowerMilestoneDef { Power = 8500,     Name = "兵强马壮", Items = new[] { new Item(Cur.Ingot, 150), new Item(Cur.Token, 3) } },
            new PowerMilestoneDef { Power = 12000,    Name = "威名远扬", Items = new[] { new Item(Cur.Ingot, 180), new Item(Cur.Refine, 4), new Item(Cur.Tome, 1) } },
            new PowerMilestoneDef { Power = 16000,    Name = "百战精锐", Items = new[] { new Item(Cur.Ingot, 220), new Item(Cur.Hammer, 3), new Item(Cur.Meteor, 3) } },
            new PowerMilestoneDef { Power = 22000,    Name = "所向披靡", Items = new[] { new Item(Cur.Ingot, 260), new Item(Cur.Token, 4),  new Item(Cur.Tome, 2) } },
            new PowerMilestoneDef { Power = 30000,    Name = "横扫千军", Items = new[] { new Item(Cur.Ingot, 320), new Item(Cur.Refine, 6), new Item(Cur.Meteor, 4) } },
            new PowerMilestoneDef { Power = 42000,    Name = "十里战神", Items = new[] { new Item(Cur.Ingot, 380), new Item(Cur.Hammer, 4), new Item(Cur.Tome, 2) } },
            new PowerMilestoneDef { Power = 58000,    Name = "全村总攻", Items = new[] { new Item(Cur.Ingot, 450), new Item(Cur.Token, 6),  new Item(Cur.Meteor, 5) } },
            new PowerMilestoneDef { Power = 80000,    Name = "举世无双", Items = new[] { new Item(Cur.Ingot, 520), new Item(Cur.Refine, 8), new Item(Cur.Tome, 3) } },
            new PowerMilestoneDef { Power = 110000,   Name = "盖世英豪", Items = new[] { new Item(Cur.Ingot, 600), new Item(Cur.Token, 8),  new Item(Cur.Meteor, 6) } },
            new PowerMilestoneDef { Power = 150000,   Name = "震古烁今", Items = new[] { new Item(Cur.Ingot, 700), new Item(Cur.Hammer, 6), new Item(Cur.Tome, 4) } },
            new PowerMilestoneDef { Power = 210000,   Name = "村口猛将", Items = new[] { new Item(Cur.Ingot, 850), new Item(Cur.Token, 10), new Item(Cur.Meteor, 8) } },
            new PowerMilestoneDef { Power = 300000,   Name = "村口定海神", Items = new[] { new Item(Cur.Ingot, 1000), new Item(Cur.Token, 12), new Item(Cur.Tome, 5) } },
            new PowerMilestoneDef { Power = 450000,   Name = "叱咤风云", Items = new[] { new Item(Cur.Ingot, 1050), new Item(Cur.Hammer, 8), new Item(Cur.Meteor, 10) } },
            new PowerMilestoneDef { Power = 700000,   Name = "威震四海", Items = new[] { new Item(Cur.Ingot, 1100), new Item(Cur.Token, 12), new Item(Cur.Tome, 5) } },
            new PowerMilestoneDef { Power = 1100000,  Name = "乡亲齐心", Items = new[] { new Item(Cur.Ingot, 1200), new Item(Cur.Refine, 12), new Item(Cur.Meteor, 12) } },
            new PowerMilestoneDef { Power = 1800000,  Name = "硬核神威", Items = new[] { new Item(Cur.Ingot, 1300), new Item(Cur.Token, 14), new Item(Cur.Tome, 6) } },
            new PowerMilestoneDef { Power = 3000000,  Name = "大爷威武", Items = new[] { new Item(Cur.Ingot, 1400), new Item(Cur.Hammer, 10), new Item(Cur.Meteor, 14) } },
            new PowerMilestoneDef { Power = 5000000,   Name = "破阵至尊", Items = new[] { new Item(Cur.Ingot, 1500), new Item(Cur.Token, 16), new Item(Cur.Tome, 7) } },
            new PowerMilestoneDef { Power = 15000000,  Name = "寰宇无双", Items = new[] { new Item(Cur.Ingot, 1650), new Item(Cur.Refine, 16), new Item(Cur.Meteor, 16) } },
            new PowerMilestoneDef { Power = 50000000,  Name = "银河村长", Items = new[] { new Item(Cur.Ingot, 1800), new Item(Cur.Token, 18), new Item(Cur.Tome, 8) } },
            new PowerMilestoneDef { Power = 150000000, Name = "银河守村王", Items = new[] { new Item(Cur.Ingot, 2200), new Item(Cur.Token, 24), new Item(Cur.Tome, 10) } },
        };

        public static bool PowerMilestoneGot(SaveData s, int i) => HasBit(s.RankPowerClaimed, s.RankPowerClaimedEx, i);

        public static bool CanClaimPowerMilestone(SaveData s, int i) =>
            i >= 0 && i < PowerMilestones.Length && TeamPower(s) >= PowerMilestones[i].Power && !PowerMilestoneGot(s, i);

        public static int PowerRewardBadge(SaveData s)
        {
            int p = TeamPower(s);
            int n = 0;
            for (int i = 0; i < PowerMilestones.Length; i++)
                if (p >= PowerMilestones[i].Power && !PowerMilestoneGot(s, i)) n++;
            return n;
        }

        public static int RankAllRewardBadge(SaveData s) => RankRewardBadge(s) + PowerRewardBadge(s);

        public static List<Item> ClaimPowerMilestone(SaveData s, int i)
        {
            var got = new List<Item>();
            if (!CanClaimPowerMilestone(s, i)) return got;
            MarkBit(ref s.RankPowerClaimed, ref s.RankPowerClaimedEx, i);
            foreach (var it in PowerMilestones[i].Items)
            {
                Give(s, it);
                got.Add(it);
            }
            return got;
        }

        public static List<Item> ClaimAllPowerMilestones(SaveData s)
        {
            var merged = new List<Item>();
            int p = TeamPower(s);
            for (int i = 0; i < PowerMilestones.Length; i++)
            {
                if (p < PowerMilestones[i].Power || PowerMilestoneGot(s, i)) continue;
                MarkBit(ref s.RankPowerClaimed, ref s.RankPowerClaimedEx, i);
                foreach (var it in PowerMilestones[i].Items)
                {
                    Give(s, it);
                    int k = merged.FindIndex(x => x.Cur == it.Cur && x.Hero == it.Hero);
                    if (k >= 0) merged[k] = new Item(it.Cur, merged[k].N + it.N, it.Hero);
                    else merged.Add(it);
                }
            }
            return merged;
        }

        public static int EscortScore(SaveData s) =>
            s != null && s.BestEscortPorters > 0 ? Math.Max(1, s.BestEscortStage) * 1000 + s.BestEscortPorters : 0;

        public static int TotalStars(SaveData s)
        {
            if (s.Stars == null) return 0;
            int sum = 0, n = Math.Min(s.Cleared, s.Stars.Length);
            for (int i = 0; i < n; i++) sum += s.Stars[i];
            return sum;
        }

        public static HeroId StrongestHero(SaveData s)
        {
            var lu = Lineup(s);
            HeroId best = lu[0];
            int bestP = -1;
            foreach (var h in lu)
            {
                int p = HeroPower(s, h);
                if (p > bestP) { bestP = p; best = h; }
            }
            for (int i = 0; i < Defs.HeroCount; i++)
            {
                if (!Owned(s, (HeroId)i)) continue;
                int p = HeroPower(s, (HeroId)i);
                if (p > bestP) { bestP = p; best = (HeroId)i; }
            }
            return best;
        }

        /// <summary>按榜单名次与 200 关进度授予荣耀称号与牌匾品阶（1 赤金 / 2 紫电 / 3 天青 / 4 翠玉）。</summary>
        public static (string Title, int Tier) HonorTitle(int rank, int cleared, int power)
        {
            if (rank == 1) return ("护村总英雄", 1);
            if (rank == 2) return ("十里八乡战神", 2);
            if (rank == 3) return ("守村急先锋", 3);
            if (cleared >= 180 || power >= 2500000) return ("银河村委统帅", 1);
            if (cleared >= 140 || power >= 1200000) return ("星际劝退大师", 1);
            if (cleared >= 110 || power >= 500000) return ("威震银河村口", 1);
            if (cleared >= 80 || power >= 32000) return ("地球硬核狠人", 1);
            if (cleared >= 55 || power >= 20000) return ("全乡传奇英雄", 1);
            if (cleared >= 32 || power >= 11000) return ("银河劝退能手", 2);
            if (cleared >= 15 || power >= 4800) return ("民兵模范标兵", 3);
            if (cleared >= 5 || power >= 2000) return ("幸福村高手", 4);
            return ("护村新秀", 4);
        }
    }
}
