using System;

namespace Liangshan.Sim
{
    /// <summary>关卡三宝箱、天书、杏黄旗、装备品质、聚义宴、扫荡、村长等级。</summary>
    public static partial class Meta
    {
        // ---------------- 关卡三宝箱 ----------------

        public static readonly string[] LevelChestCond = { "通关", "50%血量通关", "满血通关" };
        public static readonly float[] LevelChestWall = { 0f, 0.5f, 0.999f };

        public static bool LevelChestGot(SaveData s, int level, int k) => (s.LevelChest[level - 1] & (1 << k)) != 0;

        /// <summary>星级已经够、还没打开。通关 1 星开木箱，半血 2 星开银箱，满血 3 星开金箱。</summary>
        public static bool CanOpenLevelChest(SaveData s, int level, int k)
        {
            if (k < 0 || k > 2 || level < 1 || level > s.Stars.Length) return false;
            if (LevelChestGot(s, level, k)) return false;
            return s.Stars[level - 1] >= k + 1;
        }

        /// <summary>玩家在主界面自己开。随机碎片落到当前阵容里的一位乡亲。</summary>
        public static Rewards OpenLevelChest(SaveData s, int level, int k, Rng rng)
        {
            if (!CanOpenLevelChest(s, level, k)) return null;
            s.LevelChest[level - 1] |= 1 << k;
            var lineup = Lineup(s);
            var got = new Rewards();
            foreach (var it in LevelChestReward(level, k).Items)
            {
                var give = it.Cur == Cur.AnyShard ? new Item(Cur.Shard, it.N, lineup[rng.Int(lineup.Length)]) : it;
                got.Add(give.Cur, give.N, give.Hero);
                Give(s, give);
            }
            return got;
        }

        public static int LevelChestLeft(SaveData s, int level)
        {
            int n = 0;
            for (int k = 0; k < 3; k++) if (!LevelChestGot(s, level, k)) n++;
            return n;
        }

        /// <summary>第 n 关第 k 个宝箱。前期（前两章）开箱大方投放大喇叭券助推爽抽成型，全关满血金箱必掉大喇叭券与高阶材料。</summary>
        public static Rewards LevelChestReward(int n, int k)
        {
            var r = new Rewards();
            int ch = (n - 1) / Defs.LevelsPerChapter + 1;
            bool big = n % 5 == 0;
            switch (k)
            {
                case 0:
                    r.Add(Cur.Copper, 950 + 100 * n);
                    r.Add(Cur.Iron, 11 + n * 6 / 5);
                    r.Add(Cur.AnyShard, 2 + (ch + 1) / 2);
                    if (n <= 20 || n % 3 == 0) r.Add(Cur.Token, 1);
                    break;
                case 1:
                    r.Add(Cur.Page, 8 + n / 3);
                    r.Add(Cur.Silk, 80 + 8 * n);
                    r.Add(Cur.Copper, 1200 + 95 * n);
                    r.Add(Cur.AnyShard, 3 + ch / 2);
                    r.Add(n % 2 == 0 ? Cur.GearBox : Cur.Hammer, 1);
                    if (n <= 10 && (n % 2 == 0 || big)) r.Add(Cur.Token, 1);
                    break;
                default:
                    if (big)
                    {
                        r.Add(Cur.Meteor, 2 + (ch + 1) / 2);
                        r.Add(Cur.Tome, n % 10 == 0 ? 2 : 1);
                    }
                    else
                    {
                        r.Add(Cur.Page, 14 + n / 2);
                        r.Add(Cur.Refine, 2);
                    }
                    r.Add(Cur.Ingot, big ? 150 : 90);
                    r.Add(Cur.Token, big && (n <= 20 || n % 10 == 0) ? 2 : 1);
                    r.Add(Cur.Silk, 120 + 10 * n);
                    r.Add(Cur.GearBox, 1);
                    break;
            }
            return r;
        }

        // ---------------- 扫荡（1星通关即解锁，每日免费 3 次，每次点一下只扫 1 次；用完再看广告，每次 +1，最多 7 次） ----------------

        /// <summary>任意已通关主线关卡（1星起）即可扫荡，卡关时无需满血三星也能把体力转化为全维战力。</summary>
        public static bool CanSweep(SaveData s, int level) => level >= 1 && level <= s.Cleared;

        public static Rewards Sweep(SaveData s, LevelDef st, Rng rng)
        {
            if (!CanSweep(s, st.No) || SweepLeft(s) <= 0 || !Spend(s, Cur.Stamina, BattleStamina)) return null;
            s.SweepUsed++;
            var r = BattleRewards(s, st, true, st.Waves, 1f, 0, rng);

            // 扫荡惊喜掉落：18% 掉大喇叭券（6次必出保底），18% 轮换掉装备箱或破译扳手
            s.SweepTokenPity++;
            if (s.SweepTokenPity >= 6 || rng.Chance(0.18f))
            {
                s.SweepTokenPity = 0;
                r.Add(Cur.Token, 1);
            }
            if (rng.Chance(0.18f))
            {
                var extra = (s.SweepBoxTurn++ & 1) == 0 ? Cur.GearBox : Cur.Hammer;
                r.Add(extra, 1);
            }

            Give(s, r);
            r.Drops.Add(DropEquip(s, st.No, 0, rng));
            s.Battles++;
            s.Wins++;
            Progress(s, Act.Battle);
            Progress(s, Act.Win);
            Progress(s, Act.Sweep);
            return r;
        }

        /// <summary>一次领完多场扫荡。次数按剩余额度和调用方给定的体力上限裁剪，奖励合并成一份。</summary>
        public static Rewards SweepBatch(SaveData s, LevelDef st, int times, Rng rng)
        {
            if (times <= 0) return null;
            Rewards total = null;
            for (int i = 0; i < times; i++)
            {
                var one = Sweep(s, st, rng);
                if (one == null) break;
                if (total == null) total = one;
                else
                {
                    foreach (var it in one.Items) total.Add(it.Cur, it.N, it.Hero);
                    foreach (var eq in one.Drops) total.Drops.Add(eq);
                }
            }
            return total;
        }

        /// <summary>校场演武免体力速战：今日首胜（或通关第8关后）可直接消耗次数秒领满额胜利奖励。</summary>
        public static bool CanQuickDaily(SaveData s) => s.DailyWonDay == s.Day + 1 || s.Cleared >= 8;

        public static Rewards SweepDaily(SaveData s, int today, Rng rng)
        {
            int maxDaily = DailyTriesMax + s.AdDailyTries;
            if (!CanQuickDaily(s) || s.DailyTries >= maxDaily) return null;
            s.DailyTries++;
            var st = Defs.DailyStage(s.Cleared, today);
            var r = BattleRewards(s, st, true, st.Waves, 1f, 0, rng);
            Give(s, r);
            r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 1, rng));
            s.Battles++;
            s.Wins++;
            s.DailyWonDay = s.Day + 1;
            Progress(s, Act.Battle);
            Progress(s, Act.Win);
            return r;
        }

        /// <summary>智取生辰纲免体力一键扫荡（对标星球矿场）：首次手打定标后，每日免费/广告次数直接按最高纪录与当前主线进度秒领。</summary>
        public static int EscortSweepPorters(SaveData s) => Math.Max(12, s.BestEscortPorters);

        public static bool CanSweepEscort(SaveData s) => s.BestEscortPorters > 0 || s.Cleared >= 10;

        public static Rewards SweepEscort(SaveData s, Rng rng)
        {
            int maxEscort = EscortTriesMax + s.AdEscortTries;
            if (!CanSweepEscort(s) || s.EscortTries >= maxEscort) return null;
            s.EscortTries++;
            int refCleared = Math.Max(s.Cleared, s.BestEscortStage);
            var st = Defs.EscortStage(refCleared);
            int porters = Math.Min(st.Waves * st.PorterCount, EscortSweepPorters(s));
            var r = BattleRewards(s, st, true, st.Waves, 1f, porters, rng);
            Give(s, r);
            if (porters >= 4) r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 1, rng));
            if (porters >= 10) r.Drops.Add(DropEquip(s, Math.Max(1, s.Cleared), 1, rng));
            s.Battles++;
            s.Wins++;
            Progress(s, Act.Battle);
            Progress(s, Act.Win);
            return r;
        }

        // ---------------- 武器 · 神兵剑诀（左轨残页修为 + 右轨 8 阶天书绝学） ----------------

        public const int PageMax = 200;
        public static int PageCost(int lv) => lv < 15 ? 8 + 3 * lv : lv < 100 ? 53 + (lv - 15) * 4 : 393 + (lv - 100) * 3;
        public static int PageCopper(int lv) => lv < 20 ? 300 + 140 * lv : lv < 100 ? 300 + 140 * lv + (lv - 19) * 140 : 25640 + (lv - 100) * 320;
        public const float PageLord = 0.05f, PageAtkPerLv = 2f;
        public static float PageAtk(int lv) => PageAtkPerLv * Math.Max(0, lv);

        /// <summary>左轨剑诀每 5 级里程碑轮换（防线生命 +2% / 开局能量币 +6 / 全局终伤 +1%）。</summary>
        public static void PageMilestoneSum(int lv, out float wall, out int coins, out float dmg)
        {
            wall = 0f; coins = 0; dmg = 0f;
            int m = Math.Max(0, lv) / 5;
            for (int k = 1; k <= m; k++)
            {
                int r = (k - 1) % 3;
                if (r == 0) wall += 0.02f;
                else if (r == 1) coins += 6;
                else dmg += 0.01f;
            }
        }

        public static string PageNextMilestoneText(int lv)
        {
            int nextStep = (lv / 5 + 1) * 5;
            if (nextStep > PageMax) return "喊话秘笈已满级";
            int r = (nextStep / 5 - 1) % 3;
            string bonus = r == 0 ? "防线生命 +2%" : r == 1 ? "开局能量币 +6" : "全局最终伤害 +1%";
            return $"Lv.{nextStep} 里程碑：{bonus}";
        }

        public static bool CanPage(SaveData s) => s.PageLv < PageMax && s.Pages >= PageCost(s.PageLv) && s.Copper >= PageCopper(s.PageLv);

        public static bool LearnPage(SaveData s)
        {
            if (!CanPage(s)) return false;
            s.Pages -= PageCost(s.PageLv);
            s.Copper -= PageCopper(s.PageLv);
            s.PageLv++;
            Progress(s, Act.Talent);
            return true;
        }

        public static readonly (string Name, string Desc, int Cost)[] TomeNodes =
        {
            ("声波·二连", "全村集合连轰两道扩音声波", 2),
            ("声波·震慑", "扩音声波命中的外星人眩晕 0.8 秒（首领 0.3 秒）", 2),
            ("声波·广域", "扩音声波宽度与覆盖范围 +35%", 3),
            ("声波·破甲", "扩音声波对精英、首领外星人伤害 +60%", 3),
            ("声波·疾", "全村集合冷却 -20%", 4),
            ("声波·震裂", "扩音声波命中附加破甲 4 秒，外星人受乡亲伤害 +15%", 4),
            ("声波·三连", "全村集合连轰三道扩音声波", 5),
            ("声波·超载", "第 3 道声波必暴击，每次喊话本局全村终伤 +3%（上限 5 层）", 6),
        };

        public static bool CanTome(SaveData s) => s.TomeNodes < TomeNodes.Length && s.Tomes >= TomeNodes[s.TomeNodes].Cost;

        public static bool LearnTome(SaveData s)
        {
            if (!CanTome(s)) return false;
            s.Tomes -= TomeNodes[s.TomeNodes].Cost;
            s.TomeNodes++;
            return true;
        }

        // ---------------- 杏黄旗 ----------------

        public const int FlagSlotsMax = 5, FlagMax = 10;
        public static int FlagSlots(int lv) => lv <= 0 ? 0 : Math.Min(FlagSlotsMax, 1 + lv / 2);
        public static int FlagMeteor(int lv) => lv + 1;
        public static int FlagCopper(int lv) => 2000 * (lv + 1);
        public static float FlagWall(int lv) => 0.02f * lv;
        public static float FlagStunSec(int lv) => lv <= 0 ? 0 : 2f + 0.2f * lv;
        public static int RerollCost(SaveData s)
        {
            int locked = 0;
            for (int i = 0; i < FlagSlotsMax; i++) if ((s.FlagLock & (1 << i)) != 0) locked++;
            return 200 + 200 * locked;
        }

        public const int FlagKinds = 6 + Defs.RoleCount;
        public static readonly string[] QualityName = { "普通", "精良", "史诗", "传说" };
        public static readonly float[] QualityBonus = { 0f, 0.15f, 0.3f, 0.5f };

        static readonly float[][] FlagVals =
        {
            new[] { 0.02f, 0.04f, 0.06f, 0.09f },
            new[] { 0.05f, 0.10f, 0.15f, 0.22f },
            new[] { 0.05f, 0.10f, 0.15f, 0.22f },
            new[] { 0.03f, 0.06f, 0.09f, 0.13f },
            new[] { 0.02f, 0.03f, 0.05f, 0.07f },
            new[] { 0.01f, 0.02f, 0.03f, 0.04f },
            new[] { 0.04f, 0.08f, 0.12f, 0.18f },
        };

        public static float FlagValue(int kind, int q) => FlagVals[Math.Min(kind, 6)][q];

        public static string FlagStatName(int kind) =>
            kind == 0 ? "全村伤害" : kind == 1 ? "对精英伤害" : kind == 2 ? "对首领伤害" : kind == 3 ? "防线生命" : kind == 4 ? "攻击速度" : kind == 5 ? "暴击率"
            : Defs.RoleName((Role)(kind - 6)) + "伤害";

        public static bool AffixOf(SaveData s, int slot, out int kind, out int q)
        {
            int v = s.FlagAffix[slot] - 1;
            kind = v / 4;
            q = v % 4;
            return v >= 0;
        }

        public static string AffixText(int kind, int q) => $"{FlagStatName(kind)} +{FlagValue(kind, q) * 100:0.#}%";

        static int RollAffix(int lv, Rng rng)
        {
            int kind = rng.Int(FlagKinds);
            float w0 = 55 - 2 * lv, w1 = 30, w2 = 12 + lv, w3 = 3 + lv;
            float r = rng.F() * (w0 + w1 + w2 + w3);
            int q = r < w0 ? 0 : r < w0 + w1 ? 1 : r < w0 + w1 + w2 ? 2 : 3;
            return kind * 4 + q + 1;
        }

        public static bool CanFlagUp(SaveData s) => s.FlagLv < FlagMax && s.Meteor >= FlagMeteor(s.FlagLv) && s.Copper >= FlagCopper(s.FlagLv);

        /// <summary>打造 / 升阶：新开的词条位随机一条。</summary>
        public static bool FlagUp(SaveData s, Rng rng)
        {
            if (!CanFlagUp(s)) return false;
            s.Meteor -= FlagMeteor(s.FlagLv);
            s.Copper -= FlagCopper(s.FlagLv);
            s.FlagLv++;
            for (int i = 0; i < FlagSlots(s.FlagLv); i++)
                if (s.FlagAffix[i] == 0) s.FlagAffix[i] = RollAffix(s.FlagLv, rng);
            return true;
        }

        public static bool CanReroll(SaveData s)
        {
            if (s.FlagLv <= 0 || s.Silk < RerollCost(s)) return false;
            for (int i = 0; i < FlagSlots(s.FlagLv); i++) if ((s.FlagLock & (1 << i)) == 0) return true;
            return false;
        }

        /// <summary>洗练：没锁的词条全部重随。</summary>
        public static bool Reroll(SaveData s, Rng rng)
        {
            if (!CanReroll(s)) return false;
            s.Silk -= RerollCost(s);
            for (int i = 0; i < FlagSlots(s.FlagLv); i++)
                if ((s.FlagLock & (1 << i)) == 0) s.FlagAffix[i] = RollAffix(s.FlagLv, rng);
            return true;
        }

        public static void ToggleLock(SaveData s, int slot) => s.FlagLock ^= 1 << slot;

        // ---------------- 装备箱 ----------------

        public struct GearDrop
        {
            public int Slot, Quality, Tier, Iron;
            public bool Upgraded;
            public EquipData Item;
        }

        /// <summary>开一个神兵装备箱：直接掉落 1 件当阶高品实体装备（保底蓝起、高概率紫/金/红）进背包，若比身上强则自动标记推荐换装。</summary>
        public static GearDrop? OpenGearBox(SaveData s, Rng rng)
        {
            if (s.GearBoxes <= 0) return null;
            s.GearBoxes--;
            var eq = DropEquip(s, Math.Max(1, s.Cleared + 1), 2, rng);
            var cur = GetEquipped(s, eq.Slot);
            bool better = cur == null || EquipItemScore(eq) > EquipItemScore(cur);
            return new GearDrop
            {
                Slot = eq.Slot,
                Quality = eq.Quality,
                Tier = eq.Tier,
                Upgraded = better,
                Item = eq,
            };
        }

        // ---------------- 聚义宴（定时体力） ----------------

        public static readonly int[] MealHours = { 6, 12, 18, 21 };
        public const int MealStamina = 15;

        public static int MealsReady(SaveData s, int hour)
        {
            int n = 0;
            for (int i = 0; i < MealHours.Length; i++) if (hour >= MealHours[i] && (s.Meals & (1 << i)) == 0) n++;
            return n;
        }

        public static int EatMeals(SaveData s, int hour)
        {
            int n = 0;
            for (int i = 0; i < MealHours.Length; i++)
                if (hour >= MealHours[i] && (s.Meals & (1 << i)) == 0) { s.Meals |= 1 << i; n++; }
            s.Stamina += n * MealStamina;
            return n * MealStamina;
        }

        // ---------------- 巡村锦缎 ----------------

        public static float IdleSilkPerHour(SaveData s) => 20 + 2 * s.Cleared;

        // ---------------- 村长等级（每级提供真实轻属性：攻击 +2、防线生命 +1.5%） ----------------

        public static int LordLevelFromExp(int exp, out float progress)
        {
            int lv = 1;
            while (exp >= 100 + 60 * (lv - 1)) { exp -= 100 + 60 * (lv - 1); lv++; }
            progress = exp / (float)(100 + 60 * (lv - 1));
            return lv;
        }

        public static int LordLevel(SaveData s, out float progress) =>
            LordLevelFromExp(s.Wins * 20 + s.Cleared * 60 + s.Battles * 5, out progress);

        // ---------------- 汇总到战斗 ----------------

        static void ApplyExtras(SaveData s, Loadout lo)
        {
            // 左轨剑诀修为：基础攻 + 剑气倍率 + 每 5 级里程碑（墙血/金币/独立全局终伤）
            lo.Atk += PageAtk(s.PageLv);
            lo.LordPct *= 1f + PageLord * s.PageLv;
            PageMilestoneSum(s.PageLv, out var pWall, out var pCoins, out var pDmg);
            lo.WallMul += pWall;
            lo.StartCoins += pCoins;
            lo.DmgMul = 1f + pDmg;

            // 右轨 8 阶天书绝学
            if (s.TomeNodes >= 1) lo.LordHits = 2;
            if (s.TomeNodes >= 2) lo.LordStun = 0.8f;
            if (s.TomeNodes >= 3) lo.LordWideMul = 1.35f;
            if (s.TomeNodes >= 4) lo.LordBig = 1.6f;
            if (s.TomeNodes >= 5) lo.LordCdMul *= 0.8f;
            if (s.TomeNodes >= 6) lo.LordArmorBreak = 0.15f;
            if (s.TomeNodes >= 7) lo.LordHits = 3;
            if (s.TomeNodes >= 8) { lo.LordThirdCrit = true; lo.LordCastDmgStack += 0.03f; }

            ApplyTotemsAndCloak(s, lo);
        }
    }
}
