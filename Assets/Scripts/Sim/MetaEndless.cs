using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>
    /// v1.5.0「星际反攻篇 · 百关破界」长线终局元系统：
    /// 1) 101~200 关「破百飞升」跨卷仪式状态与 GuideFlags 位；
    /// 2) T11+ 神兵「星核神铸」2/4/6 件共鸣光环（101 关后掉落高阶神兵即自动点亮，零额外养成负担）；
    /// 3) 每周重置「村口无尽守卫周榜」（30 关开放，全球统一波次曲线 + 每周 6 主题词条轮换 + 5/10/15/20/30 波周奖励 + 每日 2 免费 + 2 广告次）。
    /// </summary>
    public static partial class Meta
    {
        // ============================================================
        // 1. 破百飞升仪式（通关 100 关后首次回主城弹大捷卷轴，老玩家回访也能触发 1 次）
        // ============================================================

        /// <summary>GuideFlags bit 16：已展示过「破百飞升 · 星际反攻篇（101~200关）开启」专属大捷卷轴。</summary>
        public const int GF_CenturionBanner = 1 << 16;

        public static bool ShouldShowCenturionBanner(SaveData s) =>
            s != null && s.Cleared >= 100 && (s.GuideFlags & GF_CenturionBanner) == 0;

        public static void MarkCenturionBannerShown(SaveData s)
        {
            if (s != null) s.GuideFlags |= GF_CenturionBanner;
        }

        // ============================================================
        // 2. T11+ 神兵「星核神铸」2 / 4 / 6 件共鸣光环（101 关起自然掉落 T11~T20）
        // ============================================================

        public const int GodForgeMinTier = 11;

        /// <summary>统计当前穿戴的 6 件装备中达到 T11+（110 级及以上）的「星核神铸」件数。</summary>
        public static int GodForgeEquippedCount(SaveData s, int extraTier = 0)
        {
            if (s == null) return 0;
            int cnt = 0;
            for (int slot = 0; slot < Equips.Length; slot++)
            {
                var eq = GetEquipped(s, slot);
                if (eq != null && eq.Tier + extraTier >= GodForgeMinTier) cnt++;
            }
            return cnt;
        }

        /// <summary>神铸共鸣阶数：0=未激活，1=2件，2=4件，3=6件圆满。</summary>
        public static int GodForgeResonanceTier(SaveData s, int extraTier = 0)
        {
            int c = GodForgeEquippedCount(s, extraTier);
            return c >= 6 ? 3 : c >= 4 ? 2 : c >= 2 ? 1 : 0;
        }

        public static string GodForgeResonanceSummary(int count)
        {
            if (count >= 6) return "星核神铸 6/6 圆满：元素反应+20% · 全攻+12% · 能量币+40 · 终伤+18% · 4★合体回墙5%";
            if (count >= 4) return $"星核神铸 {count}/6（4件生效）：元素反应+20% · 全攻+12% · 能量币+40（6件再+18%终伤）";
            if (count >= 2) return $"星核神铸 {count}/6（2件生效）：元素反应+20%（4件再+12%全攻与40能量币）";
            return $"星核神铸 {count}/6：通关 101 关起掉落 T11+ 神兵，穿齐 2/4/6 件激活终局共鸣";
        }

        // ============================================================
        // 3. 村口无尽守卫 · 每周重置周榜（30 关开放，全球统一难度曲线）
        // ============================================================

        public const int EndlessUnlock = 30;
        public const int EndlessFreeTriesMax = 2;
        public const int EndlessAdTriesMax = 2;

        public static readonly int[] EndlessMilestoneWaves = { 5, 10, 15, 20, 30 };

        /// <summary>1970-01-01 至 2026-01-01 的准确天数（56 年含 14 闰年 = 20454 天 = 2922 个完整自然周，两日均为周四）。</summary>
        public const int Epoch1970To2026Days = 20454;

        /// <summary>基于 2026-01-01 东八区日序号（Profile.TodayCst）计算与云函数 cunkou-api/lib/rank.js 同源的单调周序号（每周一 00:00 CST 自动翻周）。</summary>
        public static int EndlessWeekOf(int day)
        {
            // 与 JS rank.js currentWeekKey: Math.floor((unixDayCst + 3) / 7) 保持 100% 同源一致
            return (day + Epoch1970To2026Days + 3) / 7;
        }

        /// <summary>距离下周一 00:00 CST 重置还剩几天（1..7）。</summary>
        public static int EndlessDaysLeftInWeek(int day)
        {
            int dow = ((day + Epoch1970To2026Days + 3) % 7 + 7) % 7; // 0=周一 .. 6=周日
            return 7 - dow;
        }

        /// <summary>标准 ISO-like 周标识字符串（与云函数 cunkou-api/lib/rank.js 保持完全同源算法：W{weekNo}）。</summary>
        public static string EndlessWeekKey(int day) => "W" + EndlessWeekOf(day);

        public static bool EndlessUnlocked(SaveData s) => s != null && s.Cleared >= EndlessUnlock;

        public static void EnsureEndlessWeek(SaveData s, int today)
        {
            if (s == null) return;
            int wk = EndlessWeekOf(today);
            if (wk <= s.EndlessWeek) return;
            s.EndlessWeek = wk;
            s.EndlessBestWave = 0;
            s.EndlessBestKills = 0;
            s.EndlessClaimed = 0;
        }

        public static int EndlessTriesLeft(SaveData s)
        {
            if (s == null) return 0;
            return Math.Max(0, EndlessFreeTriesMax + s.AdEndlessTries - s.EndlessTries);
        }

        public static bool CanAdEndlessTry(SaveData s) =>
            s != null && EndlessUnlocked(s) && s.AdEndlessTries < EndlessAdTriesMax && EndlessTriesLeft(s) <= 0;

        public static bool AddAdEndlessTry(SaveData s)
        {
            if (!CanAdEndlessTry(s)) return false;
            s.AdEndlessTries++;
            return true;
        }

        public static Item[] EndlessMilestoneReward(int idx)
        {
            switch (idx)
            {
                case 0: return new[] { new Item(Cur.Ingot, 120), new Item(Cur.Copper, 4000), new Item(Cur.Token, 1) };
                case 1: return new[] { new Item(Cur.Ingot, 180), new Item(Cur.ForgeStone, 30), new Item(Cur.Token, 2) };
                case 2: return new[] { new Item(Cur.Ingot, 260), new Item(Cur.Refine, 6), new Item(Cur.Token, 3) };
                case 3: return new[] { new Item(Cur.Ingot, 360), new Item(Cur.Tome, 2), new Item(Cur.Token, 4) };
                default: return new[] { new Item(Cur.Ingot, 520), new Item(Cur.Tome, 3), new Item(Cur.Token, 6), new Item(Cur.Hammer, 4) };
            }
        }

        public static bool EndlessMilestoneGot(SaveData s, int idx) =>
            s != null && idx >= 0 && idx < EndlessMilestoneWaves.Length && (s.EndlessClaimed & (1 << idx)) != 0;

        public static bool CanClaimEndlessMilestone(SaveData s, int idx) =>
            s != null && EndlessUnlocked(s) && idx >= 0 && idx < EndlessMilestoneWaves.Length
            && !EndlessMilestoneGot(s, idx) && s.EndlessBestWave >= EndlessMilestoneWaves[idx];

        public static List<Item> ClaimEndlessMilestone(SaveData s, int idx)
        {
            var got = new List<Item>();
            if (!CanClaimEndlessMilestone(s, idx)) return got;
            s.EndlessClaimed |= 1 << idx;
            foreach (var it in EndlessMilestoneReward(idx))
            {
                Give(s, it);
                got.Add(it);
            }
            return got;
        }

        public static int EndlessBadge(SaveData s, int today)
        {
            if (!EndlessUnlocked(s)) return 0;
            EnsureEndlessWeek(s, today);
            int n = 0;
            for (int i = 0; i < EndlessMilestoneWaves.Length; i++)
                if (CanClaimEndlessMilestone(s, i)) n++;
            return n;
        }

        /// <summary>结算一场无尽守卫：刷新本周最佳波次与击杀，并发放按波次折算的村币/合金钢/炼器石与装备掉落。</summary>
        public static Rewards FinishEndless(SaveData s, int today, int survivedWaves, int kills, Rng rng, out bool newRecord)
        {
            EnsureEndlessWeek(s, today);
            int w = Math.Max(0, survivedWaves);
            int k = Math.Max(0, kills);
            long newScore = (long)w * 10000L + Math.Min(9999, k);
            long oldScore = (long)s.EndlessBestWave * 10000L + Math.Min(9999, s.EndlessBestKills);
            newRecord = newScore > oldScore && w > 0;
            if (newRecord)
            {
                s.EndlessBestWave = w;
                s.EndlessBestKills = k;
            }
            if (w > s.EndlessAllTimeWave) s.EndlessAllTimeWave = w;

            var r = new Rewards();
            if (w > 0)
            {
                s.Battles++;
                Progress(s, Act.Battle, 1);
                int copper = 800 + w * 260 + Math.Min(4000, k * 2);
                int iron = 6 + w * 2;
                int forge = Math.Max(4, w * 2);
                int silk = 80 + w * 28;
                r.Add(Cur.Copper, copper);
                r.Add(Cur.Iron, iron);
                r.Add(Cur.ForgeStone, forge);
                r.Add(Cur.Silk, silk);
                if (w >= 10) r.Add(Cur.Meteor, Math.Min(8, w / 5));
                if (w >= 15) r.Add(Cur.Refine, Math.Min(6, w / 5));
                foreach (var it in r.Items) Give(s, it);

                // 守住 5 波以上额外掉 1 件高阶神兵（15 波以上掉 2 件，品阶按玩家主线当前阶或保底随波次走高）
                if (w >= 5 && rng != null)
                {
                    int dropStage = Math.Max(Math.Max(1, s.Cleared + 1), w * 4);
                    r.Drops.Add(DropEquip(s, dropStage, w >= 20 ? 1 : 0, rng));
                    if (w >= 15) r.Drops.Add(DropEquip(s, dropStage, 1, rng));
                }
            }
            return r;
        }
    }
}
