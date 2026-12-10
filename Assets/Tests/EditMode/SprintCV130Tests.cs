using System;
using System.Collections.Generic;
using System.Text;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.3.0 Sprint C 全套确定性单测与 genre-benchmark-pipeline Stage 4 仿真门禁：
    /// - C1：吴用智囊自动合成托管（自动召唤/合星 + 严禁代选三选一/锦囊/老虎机 + 10m首试/15m/2次全天与跨天重置）
    /// - C2：梁山畅玩特权 3/6/10 档（全天2×、全天托管、免插屏+2扫荡、微信畅玩卡免广告统计、旧存档兼容）
    /// - C3：15分钟 FTUE L1→L5 零卡死仿真 + 14天三画像（0广告/6广告白银/12广告畅玩卡黄金）确定性经济审计
    /// </summary>
    public sealed class SprintCV130Tests
    {
        static SaveData Fresh(int cleared = 8, int day = 20261210, long nowSec = 1_765_300_000L)
        {
            var s = Meta.NewSave(nowSec);
            s.Day = day;
            s.Born = day;
            s.Cleared = cleared;
            s.Selected = cleared + 1;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            return s;
        }

        // ---------------- C1：吴用智囊自动合成托管 ----------------

        [Test]
        public void C1_AutoHost_SummonsAndMerges_NeverAutoPicksCardsReelsOrBoons()
        {
            var s = Fresh(6);
            var lo = Meta.BuildLoadout(s);
            var b = new Battle(13001, lo.Lineup, Defs.Level(6), lo);
            b.BoonOffered = true;
            b.BoonPending = false;
            var host = new AutoHost();

            // 1. 有银两和空位时自动召唤
            b.Coins = 600;
            bool acted = false;
            for (int i = 0; i < 20; i++)
                if (host.Step(b, 0.2f, out _, out _, out _)) acted = true;
            Assert.IsTrue(acted, "AutoHost should summon when coins and empty slots are available");
            Assert.GreaterOrEqual(host.AutoSummons, 1);

            // 2. 场上出现两个 3★ 同名好汉时，立刻二合冲 4★ 满星觉醒！
            b.Slots[0].Unit = new Unit { Id = 801, Hero = HeroId.XieZhen, Star = 3 };
            b.Slots[1].Unit = new Unit { Id = 802, Hero = HeroId.XieZhen, Star = 3 };
            for (int k = 2; k < b.Slots.Count; k++) b.Slots[k].Unit = null;
            host.Reset();
            bool merged = false;
            for (int i = 0; i < 6 && !merged; i++)
                host.Step(b, 0.25f, out merged, out _, out _);
            Assert.IsTrue(merged, "AutoHost must immediately merge two 3-star heroes into 4-star awakened form");
            Assert.GreaterOrEqual(host.AutoMerges, 1);
            bool foundStar4 = false;
            foreach (var sl in b.Slots)
                if (sl.Unit != null && sl.Unit.Star == 4) foundStar4 = true;
            Assert.IsTrue(foundStar4, "Expected a 4-star awakened unit after AutoHost merge");

            // 3. 严禁代点智多星锦囊（BoonPending）
            b.BoonPending = true;
            b.Coins = 999;
            host.Reset();
            for (int i = 0; i < 10; i++)
                Assert.IsFalse(host.Step(b, 0.5f, out _, out _, out _), "AutoHost must NEVER act while BoonPending");
            Assert.IsTrue(b.BoonPending, "AutoHost must keep BoonPending intact for human decision");
            b.BoonPending = false;

            // 4. 严禁代选三选一词条（Phase.Choosing）
            for (int g = 0; g < 10 && b.Recruited < Defs.EnhanceUnlockSummons && b.HasEmptySlot(); g++)
            {
                b.Coins = 99999;
                if (b.Summon() == null) break;
            }
            b.Coins = 99999;
            if (b.Enhance())
            {
                Assert.AreEqual(Phase.Choosing, b.Phase);
                host.Reset();
                for (int i = 0; i < 10; i++)
                    Assert.IsFalse(host.Step(b, 0.5f, out _, out _, out _), "AutoHost must NEVER auto-pick upgrade cards");
                Assert.AreEqual(Phase.Choosing, b.Phase, "Phase.Choosing must remain paused awaiting player pick");
                b.Pick(0);
            }

            // 5. 严禁代摇生辰纲老虎机（Phase.Reels）
            b.Phase = Phase.Reels;
            host.Reset();
            for (int i = 0; i < 6; i++)
                Assert.IsFalse(host.Step(b, 0.5f, out _, out _, out _), "AutoHost must NEVER spin reels");
            Assert.AreEqual(Phase.Reels, b.Phase);
            b.Phase = Phase.Running;

            // 6. 严禁自动合掉双寨联防借来的兄台助阵王牌（IsAlly）
            b.Slots[0].Unit = new Unit { Id = 811, Hero = HeroId.HuaRong, Star = 2, IsAlly = true };
            b.Slots[1].Unit = new Unit { Id = 812, Hero = HeroId.HuaRong, Star = 2, IsAlly = false };
            for (int k = 2; k < b.Slots.Count; k++) b.Slots[k].Unit = null;
            host.Reset();
            bool mergedAlly = false;
            for (int i = 0; i < 6; i++)
                if (host.Step(b, 0.25f, out bool m, out _, out _) && m) mergedAlly = true;
            Assert.IsFalse(mergedAlly, "AutoHost must never merge borrowed Co-op IsAlly heroes without player intent");
            Assert.IsTrue(b.Slots[0].Unit != null && b.Slots[0].Unit.IsAlly);
        }

        [Test]
        public void C1_AutoHost_FreeTrial10Min_Then15Min_ThenFullDayCap_AndDailyReset()
        {
            const int day = 20261210;
            const long t0 = 1_765_300_000L;

            // L4 尚未解锁，L5 解锁；副本模式不受主线 L5 限制
            var s = Fresh(4, day, t0);
            Assert.IsFalse(Meta.IsAutoHostUnlocked(s, Defs.Level(5)));
            Assert.IsTrue(Meta.IsAutoHostUnlocked(s, Defs.CoopStage(4, "林冲")));
            Assert.IsFalse(Meta.CanClaimFreeHostTrial(s));

            s.Cleared = 5;
            Assert.IsTrue(Meta.IsAutoHostUnlocked(s, Defs.Level(6)));
            Assert.IsTrue(Meta.CanClaimFreeHostTrial(s));
            Assert.IsFalse(Meta.HasAutoHost(s, day, t0));

            // 1. 首次免费试用 10 分钟
            Assert.IsTrue(Meta.ClaimFreeHostTrial(s, t0));
            Assert.IsFalse(Meta.CanClaimFreeHostTrial(s), "Free trial must be once per account");
            Assert.IsFalse(Meta.ClaimFreeHostTrial(s, t0));
            Assert.IsTrue(Meta.HasAutoHost(s, day, t0 + 599));
            Assert.AreEqual(1, Meta.AutoHostRemainSec(s, day, t0 + 599));
            Assert.IsFalse(Meta.HasAutoHost(s, day, t0 + 601));

            // 2. 第 1 次观影：15 分钟窗口
            Assert.IsFalse(Meta.GrantAutoHostAd(s, day, t0 + 1000));
            Assert.IsFalse(Meta.IsAutoHostFullDay(s, day));
            Assert.AreEqual(Meta.HostAdWindowSec, Meta.AutoHostRemainSec(s, day, t0 + 1000));
            Assert.IsFalse(Meta.HasAutoHost(s, day, t0 + 1000 + Meta.HostAdWindowSec + 1));

            // 3. 第 2 次观影：当日封顶升级全天免费
            Assert.IsTrue(Meta.GrantAutoHostAd(s, day, t0 + 3000));
            Assert.IsTrue(Meta.IsAutoHostFullDay(s, day));
            Assert.AreEqual(int.MaxValue, Meta.AutoHostRemainSec(s, day, t0 + 80000));

            // 4. 跨天重置：清零当日观影与全天态，保留账号首试标记
            Meta.RollDay(s, day + 1);
            Assert.AreEqual(0, s.AdHostDayCount);
            Assert.AreEqual(0, s.HostFullDay);
            Assert.AreEqual(0, s.HostBoostUntil);
            Assert.AreEqual(1, s.HostTrialUsed, "Account-level HostTrialUsed must persist across day rollover");
            Assert.IsFalse(Meta.HasAutoHost(s, day + 1, t0 + 90000));
            Assert.IsFalse(Meta.CanClaimFreeHostTrial(s));
        }

        // ---------------- C2：梁山畅玩特权（微信畅玩卡适配） ----------------

        [Test]
        public void C2_PlayPassPrivileges_3_6_10_AutoUnlockSpeedHostAndSweeps_AndNoInterstitial()
        {
            const int day = 20261210;
            const long t0 = 1_765_300_000L;
            var s = Fresh(10, day, t0);

            Assert.AreEqual(0, Meta.PlayPassTier(s));
            Assert.IsFalse(Meta.IsSpeedFullDay(s, day));
            Assert.IsFalse(Meta.IsAutoHostFullDay(s, day));
            Assert.IsFalse(Meta.HasNoInterstitialPrivilege(s));
            Assert.AreEqual(0, Meta.PlayPassBonusSweeps(s));
            Assert.AreEqual(Meta.SweepFreeMax, Meta.SweepQuota(s));

            // 观影 2 次：仍为 Tier 0
            Meta.Progress(s, Act.Ad, 2);
            Assert.AreEqual(0, Meta.PlayPassTier(s));
            Assert.IsFalse(Meta.IsSpeedFullDay(s, day));

            // 观影第 3 次：自动激活青铜畅玩（全天 2× 极速）
            Meta.Progress(s, Act.Ad, 1);
            Assert.AreEqual(1, Meta.PlayPassTier(s));
            Assert.IsTrue(Meta.IsSpeedFullDay(s, day));
            Assert.AreEqual(int.MaxValue, Meta.SpeedBoostRemainSec(s, day, t0));
            Assert.IsFalse(Meta.IsAutoHostFullDay(s, day));

            // 观影满 6 次：自动激活白银畅玩（全天吴用智囊托管）
            Meta.Progress(s, Act.Ad, 3);
            Assert.AreEqual(2, Meta.PlayPassTier(s));
            Assert.IsTrue(Meta.IsSpeedFullDay(s, day));
            Assert.IsTrue(Meta.IsAutoHostFullDay(s, day));
            Assert.AreEqual(int.MaxValue, Meta.AutoHostRemainSec(s, day, t0));
            Assert.IsFalse(Meta.HasNoInterstitialPrivilege(s));
            Assert.AreEqual(0, Meta.PlayPassBonusSweeps(s));

            // 观影满 10 次：自动激活黄金畅玩（今日免插屏 + 巡山扫荡+2次）
            Meta.Progress(s, Act.Ad, 4);
            Assert.AreEqual(3, Meta.PlayPassTier(s));
            Assert.IsTrue(Meta.HasNoInterstitialPrivilege(s));
            Assert.AreEqual(2, Meta.PlayPassBonusSweeps(s));
            Assert.AreEqual(Meta.SweepFreeMax + 2, Meta.SweepQuota(s));

            // 微信畅玩卡免广告直领统计跨天保留，但每日特权在次日零点清爽重置
            Meta.RecordPlayPassSkip(s);
            Meta.RecordPlayPassSkip(s);
            Assert.AreEqual(2, s.PlayPassSkipCount);

            Meta.RollDay(s, day + 1);
            Assert.AreEqual(0, Meta.PlayPassTier(s));
            Assert.IsFalse(Meta.IsSpeedFullDay(s, day + 1));
            Assert.IsFalse(Meta.IsAutoHostFullDay(s, day + 1));
            Assert.IsFalse(Meta.HasNoInterstitialPrivilege(s));
            Assert.AreEqual(Meta.SweepFreeMax, Meta.SweepQuota(s));
            Assert.AreEqual(2, s.PlayPassSkipCount, "PlayPassSkipCount lifetime counter must survive RollDay");
        }

        [Test]
        public void C2_SaveDataBackwardCompatibility_OldJsonDeserializesCleanly()
        {
            const string legacyJson = "{\"Cleared\":12,\"Selected\":13,\"Copper\":4500,\"Ingots\":220,\"Day\":20261209}";
            var s = JsonUtility.FromJson<SaveData>(legacyJson);
            Assert.IsNotNull(s);
            Meta.Normalize(s);
            Assert.AreEqual(12, s.Cleared);
            Assert.AreEqual(0, s.HostTrialUsed);
            Assert.AreEqual(0, s.AdHostDayCount);
            Assert.AreEqual(0, s.HostFullDay);
            Assert.AreEqual(0, s.HostBoostUntil);
            Assert.AreEqual(0, s.PlayPassSkipCount);
            Assert.IsTrue(Meta.CanClaimFreeHostTrial(s));
            Assert.AreEqual(0, Meta.PlayPassTier(s));
        }

        [Test]
        public void C2_PlayPassSkipWindow_DetectsFastWeChatSkipAndRejectsNormalOrFallback()
        {
            Assert.IsTrue(Meta.IsPlayPassSkipWindow(0.05f));
            Assert.IsTrue(Meta.IsPlayPassSkipWindow(0.45f));
            Assert.IsTrue(Meta.IsPlayPassSkipWindow(1.49f));
            Assert.IsFalse(Meta.IsPlayPassSkipWindow(-0.1f));
            Assert.IsFalse(Meta.IsPlayPassSkipWindow(1.5f));
            Assert.IsFalse(Meta.IsPlayPassSkipWindow(15.0f));
            Assert.IsFalse(Meta.IsPlayPassSkipWindow(99.0f));
        }

        [Test]
        public void C2_GoldPlayPassBonusSweeps_ClaimableAfterFreeAndAfterAdSweeps()
        {
            const int day = 20261210;
            const long t0 = 1_765_300_000L;
            var s = Fresh(12, day, t0);
            s.Stamina = 100;
            var rng = new Rng(20261210);
            var st = Defs.Level(12);

            // 场景 A：先扫完基础 3 次免费，再达黄金畅玩（10 次观影）-> FreeSweepLeft & SweepLeft 必须均为 2 且真实可领
            for (int i = 0; i < Meta.SweepFreeMax; i++)
                Assert.IsNotNull(Meta.Sweep(s, st, rng));
            Assert.AreEqual(0, Meta.FreeSweepLeft(s));
            Assert.AreEqual(0, Meta.SweepLeft(s));

            Meta.Progress(s, Act.Ad, 10);
            Assert.AreEqual(3, Meta.PlayPassTier(s));
            Assert.AreEqual(5, Meta.SweepFreeCap(s));
            Assert.AreEqual(2, Meta.FreeSweepLeft(s), "Gold PlayPass +2 sweeps must be visible to UI FreeSweepLeft");
            Assert.AreEqual(2, Meta.SweepLeft(s));

            // 场景 B：再把 7 次广告扫荡全用完（共消耗 10 次后），黄金畅玩赠送的 +2 次仍 100% 可通过免费扫荡领完，领完后红点归零！
            for (int k = 0; k < Meta.AdSweepMax; k++)
            {
                Assert.IsTrue(Meta.GrantAdSweep(s));
                Assert.IsNotNull(Meta.Sweep(s, st, rng));
            }
            Assert.AreEqual(2, Meta.FreeSweepLeft(s), "After 3 free + 7 ad sweeps, Gold PlayPass +2 bonus sweeps remain claimable");
            Assert.AreEqual(2, Meta.SweepLeft(s));
            Assert.IsNotNull(Meta.Sweep(s, st, rng));
            Assert.IsNotNull(Meta.Sweep(s, st, rng));
            Assert.AreEqual(0, Meta.FreeSweepLeft(s), "After claiming both Gold bonus sweeps, FreeSweepLeft must return to 0 (no ghost red dot)");
            Assert.AreEqual(0, Meta.SweepLeft(s));
            Assert.IsNull(Meta.Sweep(s, st, rng));
        }

        // ---------------- C3：genre-benchmark-pipeline Stage 4 确定性仿真门禁 ----------------

        static Battle RunRealBattle(SaveData s, LevelDef stage, int seed, int botSkill = 2, float maxSimSec = 600f)
        {
            var lo = Meta.BuildLoadout(s);
            var b = new Battle(seed, lo.Lineup, stage, lo);
            var bot = new Bot(botSkill);
            const float dt = 0.08f;
            int guard = (int)(maxSimSec / dt);
            for (int step = 0; step < guard && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
            {
                if (b.BoonPending) b.PickBoon(BoonKind.FreeStarUp);
                bot.Step(b, dt);
                b.Update(dt);
            }
            return b;
        }

        static void AutoUpgradeAccount(SaveData s, Rng rng)
        {
            // 1. 按集市真实汇率（1350 元宝 = 10 招募令）消耗多余元宝换券 + 自动招募 + 装备箱
            for (int g = 0; g < 10 && s.Ingots >= 1350; g++)
            {
                if (!Meta.Spend(s, Cur.Ingot, 1350)) break;
                Meta.Give(s, new Item(Cur.Token, 10));
            }
            for (int g = 0; g < 20 && s.Tokens >= 10; g++)
            {
                if (!Meta.Spend(s, Cur.Token, 10)) break;
                Meta.Recruit(s, 10, rng);
            }
            for (int g = 0; g < 10 && s.Tokens >= 1 && s.Cleared <= 5; g++)
            {
                if (!Meta.Spend(s, Cur.Token, 1)) break;
                Meta.Recruit(s, 1, rng);
            }
            for (int g = 0; g < 20 && s.GearBoxes > 0; g++)
                if (!Meta.OpenGearBox(s, rng).HasValue) break;

            // 2. 先挑选当前最强 4 人主力阵容，优先把铜钱集中投入主力4将 + 6件神兵强化 + 杏黄旗 + 披风（贴合真实玩家集中养主C习惯，绝不把铜钱全撒给板凳冷门将！）
            void PickBestLineup()
            {
                var lo = Meta.BuildLoadout(s);
                var owned = new List<HeroId>();
                for (int i = 0; i < Defs.HeroCount; i++)
                    if (s.HeroLv[i] > 0) owned.Add((HeroId)i);
                owned.Sort((a, b) =>
                {
                    int cmp = Meta.PowerOf(lo, b).CompareTo(Meta.PowerOf(lo, a));
                    return cmp != 0 ? cmp : Defs.Hero(b).Rarity.CompareTo(Defs.Hero(a).Rarity);
                });
                for (int slot = 0; slot < 4 && slot < owned.Count; slot++)
                    Meta.SetLineup(s, slot, owned[slot]);
            }

            PickBestLineup();
            // 用聚义信物给主力第1核换碎片（真实聚义厅信物兑换闭环）
            var mainCarry = Meta.Lineup(s)[0];
            for (int g = 0; g < 10 && Meta.BuyHeroShardWithCredits(s, mainCarry, 1); g++) { }

            bool upgraded = true;
            for (int round = 0; round < 40 && upgraded; round++)
            {
                upgraded = false;
                foreach (var h in Meta.Lineup(s))
                    if (Meta.CanLevel(s, h) && Meta.LevelUp(s, h)) upgraded = true;
                for (int sl = 0; sl < 6; sl++)
                    if (Meta.CanForge(s, sl) && Meta.Forge(s, sl)) upgraded = true;
                if (Meta.CanPage(s) && Meta.LearnPage(s)) upgraded = true;
                if (Meta.CanTome(s) && Meta.LearnTome(s)) upgraded = true;
                if (Meta.CanFlagUp(s) && Meta.FlagUp(s, rng)) upgraded = true;
                if (Meta.UpgradeCloak(s)) upgraded = true;
            }
            // 一键最优穿戴神兵与图腾，并按最终战力锁最优 4 人阵
            Meta.AutoEquipOptimal(s);
            PickBestLineup();
        }

        static void ClaimFreeDailyLoop(SaveData s, int day, long now, Rng rng)
        {
            Meta.RollDay(s, day);
            if (Meta.CanSign(s, day)) Meta.Sign(s, day);
            if (Meta.CanWelfare(s, day)) Meta.ClaimWelfare(s, day);
            for (int d = 1; d <= 7; d++)
                if (Meta.CanClaimLoginGift(s, d, day)) Meta.ClaimLoginGift(s, d, day, out _);
            if (Meta.CanClaimChivalryDividend(s, day)) Meta.ClaimChivalryDividend(s, day);
            for (int ch = 1; ch <= 20; ch++)
                for (int k = 0; k < 3; k++)
                    if (Meta.CanOpenChest(s, ch, k)) Meta.OpenChest(s, ch, k);
            for (int t = 0; t < Meta.Tasks.Length; t++)
                Meta.ClaimTask(s, t);
        }

        [Test]
        public void C3_Ftue15Min_ZeroSoftlockAndHealthyBossTtk()
        {
            const int day = 20261210;
            const long t0 = 1_765_300_000L;
            var s = Meta.NewSave(t0);
            s.Day = day;
            s.Born = day;
            var rng = new Rng(20261210);
            var sb = new StringBuilder();
            sb.AppendLine("[确定性仿真 · 15分钟 FTUE L1→L5 零卡死审计]");

            float totalSimSec = 0f;
            for (int lv = 1; lv <= 5; lv++)
            {
                ClaimFreeDailyLoop(s, day, t0 + lv * 120, rng);
                AutoUpgradeAccount(s, rng);
                var st = Defs.Level(lv);
                Battle winB = null;
                int tries = 0;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    tries = attempt;
                    var b = RunRealBattle(s, st, 13100 + lv * 17 + attempt, botSkill: 2);
                    totalSimSec += b.Time;
                    if (b.Phase == Phase.Victory)
                    {
                        var rw = Meta.BattleRewards(s, st, true, b.Wave, b.Wall / Math.Max(1f, b.WallMax), 0, rng);
                        Meta.FinishMain(s, st, true, rw, 0, rng);
                        if (lv == 1) s.TutorialDone = 1;
                        winB = b;
                        break;
                    }
                    // 模拟真实玩家失败后领抚恤奖励并去山寨强化一次再战
                    var loseRw = Meta.BattleRewards(s, st, false, b.Wave, 0f, 0, rng);
                    Meta.FinishMain(s, st, false, loseRw, 0, rng);
                    AutoUpgradeAccount(s, rng);
                }

                Assert.IsNotNull(winB, $"FTUE Stage L{lv} softlocked after 3 attempts (Power={Meta.TeamPower(s)})!");
                if (lv == 1)
                {
                    Assert.AreEqual(1, tries, "Stage L1 must clear on very first attempt (100% FTUE survival)");
                    Assert.Less(winB.Time, 240f, "Stage L1 combat pacing should complete briskly under 240s");
                }
                sb.AppendLine($"  L{lv}: PASS (尝试={tries}, 耗时={winB.Time:0.0}s, 剩余城墙={winB.Wall / Math.Max(1f, winB.WallMax) * 100f:0}%, 战力={Meta.TeamPower(s)})");
            }

            Assert.AreEqual(5, s.Cleared);
            Assert.IsTrue(Meta.CoopUnlocked(s), "L5 clear must unlock Coop「双寨联防」");
            Assert.IsTrue(Meta.IsAutoHostUnlocked(s, Defs.Level(6)), "L5 clear must unlock Wu Yong Auto-Host");
            sb.AppendLine($"  FTUE L1→L5 累计实机局内耗时: {totalSimSec:0.0}s (按1.5×倍速约 {totalSimSec / 1.5f / 60f:F1} 分钟) | 解锁双寨联防={Meta.CoopUnlocked(s)} | 解锁吴用托管={Meta.IsAutoHostUnlocked(s, Defs.Level(6))}");
            Debug.Log(sb.ToString());
        }

        struct ArchetypeSnapshot
        {
            public int Day, Cleared, Power, Copper, Ingots, Pulls, PlayPassTier, SweepQuota;
        }

        static List<ArchetypeSnapshot> Simulate14Days(string label, int dailyAds, int seedOffset)
        {
            const int startDay = 20261210;
            const long startSec = 1_765_300_000L;
            var s = Meta.NewSave(startSec);
            s.Day = startDay;
            s.Born = startDay;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            // 独立确定性随机流：防止额外扫荡/开箱偏移抽卡或装备掉落序列，保证三画像横向对比完全公平
            var rngGacha = new Rng(20261301 + seedOffset);
            var rngDrop = new Rng(20261302 + seedOffset);
            var rngMeta = new Rng(20261303 + seedOffset);
            var snaps = new List<ArchetypeSnapshot>();

            for (int d = 0; d < 14; d++)
            {
                int today = startDay + d;
                long now = startSec + (long)d * 86400L + 12 * 3600L;
                Meta.RollDay(s, today);
                s.Stamina = Meta.StaminaMax; // 每日自然恢复 + 午晚聚义宴体力

                // 1. 离线巡山收益（0广告=1×，IAA/畅玩卡=2.5×暴击，占 1 次观影）
                int adsLeft = dailyAds;
                if (d > 0)
                {
                    bool useAdIdle = adsLeft > 0;
                    if (useAdIdle) { adsLeft--; Meta.Progress(s, Act.Ad); }
                    Meta.CollectIdle(s, now, useAdIdle ? Meta.IdleAdMultiplier : 1f);
                }
                else s.IdleAt = now;

                // 2. 每日福利 + 签到 + 七日礼 + 侠义分红 + 观影加赠福利
                ClaimFreeDailyLoop(s, today, now, rngMeta);
                if (adsLeft > 0 && Meta.CanAdWelfare(s, today))
                {
                    adsLeft--;
                    Meta.Progress(s, Act.Ad);
                    Meta.ClaimAdWelfare(s, today);
                }

                // 3. 按真实线上激励广告点分配当日观影次数（所有广告点均 100% 对应线上既有 IAA 入口）：
                //    - 6Ad 标准白银：巡山2.5×(1) + 福利加赠(1) + 胜利双倍(1) + 广告扫荡(1) + 聚义厅免广单抽(1) + 局内极速/托管(1)
                //    - 12Ad 畅玩卡黄金：在白银基础上再领满 3次免广单抽(+2) + 免费神兵箱(1) + 第2次广告扫荡(1) + 集市免费元宝(1) + 局内畅玩(1)
                int adSweepsToGrant = Math.Min(Meta.AdSweepLeft(s), dailyAds >= 10 ? 2 : dailyAds >= 6 ? 1 : 0);
                for (int k = 0; k < adSweepsToGrant && adsLeft > 0; k++)
                {
                    adsLeft--;
                    Meta.Progress(s, Act.Ad);
                    Meta.GrantAdSweep(s);
                }
                int adRecruits = dailyAds >= 10 ? 3 : dailyAds >= 6 ? 1 : 0;
                for (int k = 0; k < adRecruits && adsLeft > 0; k++)
                {
                    adsLeft--;
                    Meta.Progress(s, Act.Ad);
                    Meta.Give(s, new Item(Cur.Token, 1));
                }
                if (dailyAds >= 10 && adsLeft > 0)
                {
                    adsLeft--;
                    Meta.Progress(s, Act.Ad);
                    Meta.Give(s, new Item(Cur.GearBox, 1)); // 锻造屋每日免费神兵装备箱
                }
                if (dailyAds >= 10 && adsLeft > 0)
                {
                    adsLeft--;
                    Meta.Progress(s, Act.Ad);
                    Meta.Give(s, new Item(Cur.Ingot, 60)); // 集市每日免费元宝
                }
                while (adsLeft > 0)
                {
                    adsLeft--;
                    Meta.Progress(s, Act.Ad); // 局内2×极速 / 吴用托管 / 首胜双倍结算
                }
                // 开启已达档的 1/3/6/10 观影豪礼宝箱
                for (int k = 0; k < Meta.AdBoxNeed.Length; k++)
                    if (Meta.CanAdBox(s, k)) Meta.OpenAdBox(s, k);

                // 4. 巡山扫荡（黄金畅玩自动享 +2 次额外免费扫荡！）
                if (s.Cleared >= 1)
                {
                    var sweepStage = Defs.Level(s.Cleared);
                    int swLeft = Meta.SweepLeft(s);
                    for (int sw = 0; sw < swLeft && s.Stamina >= Meta.BattleStamina; sw++)
                        Meta.Sweep(s, sweepStage, rngDrop);
                }

                // 5. 养成强化 + 推进主线（每天最多尝试推 4 关，连续 2 败则当日停推）
                AutoUpgradeAccount(s, rngGacha);
                int failsToday = 0;
                for (int push = 0; push < 4 && s.Cleared < Defs.LevelCount && failsToday < 2; push++)
                {
                    int nextLv = s.Cleared + 1;
                    var st = Defs.Level(nextLv);
                    var b = RunRealBattle(s, st, 20000 + seedOffset * 1000 + d * 31 + push, botSkill: 2);
                    bool win = b.Phase == Phase.Victory;
                    var rw = Meta.BattleRewards(s, st, win, b.Wave, win ? b.Wall / Math.Max(1f, b.WallMax) : 0f, 0, rngDrop);
                    Meta.FinishMain(s, st, win, rw, 0, rngDrop);
                    if (win && push == 0 && dailyAds >= 6) Meta.GiveDoubleBonus(s, rw);
                    if (win) AutoUpgradeAccount(s, rngGacha);
                    else failsToday++;
                }

                // 领取通关后的章节宝箱与日常任务
                ClaimFreeDailyLoop(s, today, now, rngMeta);
                AutoUpgradeAccount(s, rngGacha);

                int dayNum = d + 1;
                if (dayNum == 1 || dayNum == 3 || dayNum == 7 || dayNum == 14)
                {
                    snaps.Add(new ArchetypeSnapshot
                    {
                        Day = dayNum,
                        Cleared = s.Cleared,
                        Power = Meta.TeamPower(s),
                        Copper = s.Copper,
                        Ingots = s.Ingots,
                        Pulls = s.Pulls,
                        PlayPassTier = Meta.PlayPassTier(s),
                        SweepQuota = Meta.SweepQuota(s),
                    });
                }
            }
            return snaps;
        }

        [Test]
        public void C3_FourteenDay_ThreeArchetypeEconomyAudit()
        {
            var archA = Simulate14Days("A_零广告纯休闲(0Ad)", dailyAds: 0, seedOffset: 0);
            var archB = Simulate14Days("B_标准IAA白银(6Ad)", dailyAds: 6, seedOffset: 0);
            var archC = Simulate14Days("C_重度IAA畅玩卡黄金(12Ad)", dailyAds: 12, seedOffset: 0);

            var sb = new StringBuilder();
            sb.AppendLine("[确定性仿真 · 14天三画像经济与畅玩特权审计]");
            sb.AppendLine("| 画像 | Day | 通关关数 | 战力 | 铜钱 | 元宝 | 累计招募 | 畅玩档位 | 扫荡配额 |");
            void Dump(string name, List<ArchetypeSnapshot> list)
            {
                foreach (var x in list)
                    sb.AppendLine($"| {name} | D{x.Day} | L{x.Cleared} | {x.Power} | {x.Copper} | {x.Ingots} | {x.Pulls} | T{x.PlayPassTier} | {x.SweepQuota} |");
            }
            Dump("A·0广告纯休闲", archA);
            Dump("B·6广告白银畅玩", archB);
            Dump("C·12广告黄金畅玩卡", archC);
            Debug.Log(sb.ToString());

            var a14 = archA[archA.Count - 1];
            var b14 = archB[archB.Count - 1];
            var c14 = archC[archC.Count - 1];

            // 1. 0 广告纯休闲绝不卡死（14 天内零逼氪也能流畅推到 L6+）
            Assert.GreaterOrEqual(a14.Cleared, 6, $"0-Ad casual should progress smoothly without paywall, got L{a14.Cleared}");
            // 2. 单调性校验：重度/畅玩卡 >= 标准IAA >= 0广告（战力严格递增，通关数单调不降）
            Assert.GreaterOrEqual(b14.Cleared, a14.Cleared, "6-Ad standard must progress >= 0-Ad casual");
            Assert.GreaterOrEqual(c14.Cleared, b14.Cleared, "12-Ad PlayPass must progress >= 6-Ad standard");
            Assert.Greater(b14.Power, a14.Power, "6-Ad standard TeamPower must strictly exceed 0-Ad casual");
            Assert.GreaterOrEqual(c14.Power, b14.Power, "12-Ad PlayPass TeamPower must be >= 6-Ad standard");
            // 3. 畅玩特权档位与扫荡配额精准达标
            Assert.AreEqual(0, a14.PlayPassTier);
            Assert.AreEqual(2, b14.PlayPassTier);
            Assert.AreEqual(3, c14.PlayPassTier);
            Assert.Greater(c14.SweepQuota, b14.SweepQuota, "Gold PlayPass (12Ad) must get +2 bonus sweep quota");
            // 4. 内容纵深校验：14 天重度玩家远未打穿 200 关上限，保障 30~60 天长线内容跑道
            Assert.Less(c14.Cleared, Defs.LevelCount, "14-day heavy player must not exhaust 200-stage content runway");
        }
    }
}
