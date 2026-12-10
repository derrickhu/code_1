using System;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.0.12 线上留存攻坚版本全套回归门禁：
    /// - P0-1：黄金 30 秒去干等（L1 初始银两 >= 165 覆盖 3 召 + 首强零等待，L1 节拍紧凑）
    /// - P0-2：永久免费 1.5× 畅玩 + L1–L4 压缩波次（5/5/6/7/10）+ 2.0× 广告后置至第 3 关起
    /// - P0-3：梁山七日迎新签到（首日 10 聚义令十连、次日直领史诗武松、第 7 日直领传说关胜）+ L1 巡山前置
    /// - P0-4：会话前台时长上限钳制，消除 39.5 小时后台挂机污染
    /// </summary>
    public sealed class RetentionV1012Tests
    {
        [Test]
        public void P01_Stage1StartCoins_CoverThreeSummonsAndFirstEnhanceWithZeroDeadWait()
        {
            var st1 = Defs.Level(1);
            Assert.GreaterOrEqual(st1.StartCoins, 165, "第1关初始银两必须 >= 165，确保 3 次召唤(10+20+30=60) + 首次书案强化(100)零20秒干等");
            Assert.AreEqual(5, st1.Waves, "第1关保持 5 波紧凑爽局");

            var b = new Battle(1012, new[] { HeroId.XieZhen, HeroId.ShiXiu, HeroId.LinChong, HeroId.LingZhen }, st1);
            Assert.GreaterOrEqual(b.Coins, 165);
            for (int i = 0; i < 3; i++)
                Assert.IsNotNull(b.Summon(), $"开局第 {i + 1} 次召唤不应被银两卡住");
            Assert.GreaterOrEqual(b.Coins, b.EnhanceCost, "3 次召唤后剩余银两应足够立刻开启第 1 次书案强化");
        }

        [Test]
        public void P02_EarlyStagesCompressedWaves_AndSpeed2AdDeferredToStage3()
        {
            Assert.AreEqual(5, Defs.Level(1).Waves, "L1 5 波");
            Assert.AreEqual(5, Defs.Level(2).Waves, "L2 压缩至 5 波");
            Assert.AreEqual(6, Defs.Level(3).Waves, "L3 压缩至 6 波");
            Assert.AreEqual(7, Defs.Level(4).Waves, "L4 压缩至 7 波");
            Assert.AreEqual(10, Defs.Level(5).Waves, "L5+ 恢复标准 10 波");

            var s = Meta.NewSave(10000);
            Assert.IsFalse(Meta.HasFree15Speed(s), "首关教学未完成前暂锁 1.0×");
            s.TutorialDone = 1;
            Assert.IsTrue(Meta.HasFree15Speed(s), "完成首关教学后永久免费享 1.5× 畅玩");

            Assert.IsFalse(Meta.IsSpeed2AdAvailable(Defs.Level(1)), "L1 不出现 2.0× 看广告推销");
            Assert.IsFalse(Meta.IsSpeed2AdAvailable(Defs.Level(2)), "L2 永久免费 1.5×，不出现 2.0× 看广告推销");
            Assert.IsTrue(Meta.IsSpeed2AdAvailable(Defs.Level(3)), "L3 起提供看广告升 2.0× 极速");
            Assert.IsTrue(Meta.IsSpeed2AdAvailable(Defs.Level(4)), "L4 提供看广告升 2.0× 极速");
            Assert.IsTrue(Meta.IsSpeed2AdAvailable(new LevelDef { Mode = StageMode.Daily, No = 1 }), "校场副本提供看广告升 2.0× 极速");
        }

        [Test]
        public void P02_EarlyStages1To4_BotClearsCrisplyWithinTargetWindows()
        {
            float[] maxSeconds = { 0f, 105f, 145f, 185f, 225f };
            for (int lv = 1; lv <= 4; lv++)
            {
                var st = Defs.Level(lv);
                var s = Meta.ExpectedSave(lv);
                s.TutorialDone = 1;
                var b = new Battle(202612 + lv, Meta.Lineup(s), st, Meta.BuildLoadout(s));
                var bot = new Bot(2);
                float dt = 1f / 30f;
                for (int step = 0; step < 30 * 320 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
                {
                    bot.Step(b, dt);
                    b.Update(dt);
                }
                Assert.AreEqual(Phase.Victory, b.Phase, $"第 {lv} 关标准战力应能稳定通关");
                Assert.LessOrEqual(b.Time, maxSeconds[lv], $"第 {lv} 关局内时长 {b.Time:0.0}s 应 <= {maxSeconds[lv]:0}s");
            }
        }

        [Test]
        public void P03_SevenDayLoginGift_Day1TenPull_Day2WuSong_Day7GuanSheng_AndIdempotent()
        {
            var s = Meta.NewSave(10000);
            int d1 = 100;
            Meta.RollDay(s, d1); // Born = 101 -> DayNo(100) == 1

            // 未通第 1 关前先打第 1 关，不抢先弹签到
            Assert.IsFalse(Meta.CanClaimLoginGift(s, 1, d1), "首日需先通第 1 关才领迎新十连");
            Assert.IsFalse(Meta.ShouldShowLoginGiftPopup(s, d1));

            // 通第 1 关后可领首日 10 聚义令；通第 2 关后回城自动触发迎新弹窗
            s.Cleared = 1;
            Assert.IsTrue(Meta.CanClaimLoginGift(s, 1, d1));
            Assert.IsFalse(Meta.ShouldShowLoginGiftPopup(s, d1), "首日通第1关正在首抽花荣，不叠窗");
            s.Cleared = 2;
            Assert.IsTrue(Meta.ShouldShowLoginGiftPopup(s, d1), "首日通第2关回城弹出迎新 10 连礼");

            int tok0 = s.Tokens;
            var got1 = Meta.ClaimLoginGift(s, 1, d1, out var unlock1);
            Assert.IsNotNull(got1);
            Assert.IsNull(unlock1);
            Assert.AreEqual(tok0 + 10, s.Tokens, "首日迎新礼必须直给 10 聚义令实现首日免费十连");
            Assert.IsNull(Meta.ClaimLoginGift(s, 1, d1, out _), "重复领取第 1 天必须被幂等拦截");
            Assert.IsFalse(Meta.CanClaimLoginGift(s, 2, d1), "第 1 天不能提前领第 2 天武松");

            // 次日登录（Day 2）：无需前置任务，登录即直领史诗武松 + 5 聚义令
            int d2 = d1 + 1;
            Meta.RollDay(s, d2);
            Assert.AreEqual(2, Meta.DayNo(s, d2));
            Assert.IsTrue(Meta.CanClaimLoginGift(s, 2, d2));
            Assert.IsTrue(Meta.ShouldShowLoginGiftPopup(s, d2), "Day 2 回城直接弹武松直领弹窗");
            Assert.AreEqual(0, s.HeroLv[(int)HeroId.WuSong], "领奖前未拥有武松");

            int tokBeforeD2 = s.Tokens;
            var got2 = Meta.ClaimLoginGift(s, 2, d2, out var unlock2);
            Assert.IsNotNull(got2);
            Assert.AreEqual(HeroId.WuSong, unlock2, "第 2 天登录必须直接解锁完整史诗武松");
            Assert.GreaterOrEqual(s.HeroLv[(int)HeroId.WuSong], 1);
            Assert.AreEqual(tokBeforeD2 + 5, s.Tokens, "第 2 天登录同时赠送 5 聚义令");

            // 第 7 天登录（Day 7）：直领传说关胜 + 10 聚义令
            int d7 = d1 + 6;
            Meta.RollDay(s, d7);
            Assert.AreEqual(7, Meta.DayNo(s, d7));
            Assert.IsTrue(Meta.CanClaimLoginGift(s, 7, d7));
            var got7 = Meta.ClaimLoginGift(s, 7, d7, out var unlock7);
            Assert.IsNotNull(got7);
            Assert.AreEqual(HeroId.GuanSheng, unlock7, "第 7 天登录必须直接解锁传说关胜");
            Assert.GreaterOrEqual(s.HeroLv[(int)HeroId.GuanSheng], 1);
        }

        [Test]
        public void P03_PatrolUnlocksAtStage1_AndTomorrowPreviewHighlightsWuSong()
        {
            var s = Meta.NewSave(10000);
            Assert.IsFalse(Meta.GuideShowPatrol(s), "未通第 1 关暂不展示巡山");
            s.Cleared = 1;
            Assert.IsTrue(Meta.GuideShowPatrol(s), "v1.0.12 通第 1 关即展示巡山离线收益挂钩次留");

            var rewards = Meta.TomorrowPreviewRewards();
            Assert.IsTrue(Array.Exists(rewards, r => r.Cur == Cur.Shard && r.Hero == HeroId.WuSong && r.N >= 30),
                "明日登录大奖预告必须突出次日直领完整史诗武松(30片)");
        }

        [Test]
        public void P04_SessionDurationClampsOvernightSleep()
        {
            Assert.AreEqual(0L, Meta.ClampForegroundSessionMs(-5f));
            Assert.AreEqual(0L, Meta.ClampForegroundSessionMs(float.NaN));
            Assert.AreEqual(125000L, Meta.ClampForegroundSessionMs(125f));
            // 模拟微信切后台挂机 39.5 小时（142161s）——必须安全钳制在 3600s (3,600,000ms) 以内
            Assert.AreEqual(3600000L, Meta.ClampForegroundSessionMs(142161f));
        }

        [Test]
        public void P03_Day2ReturningPlayerAfterStage1_SeesSideDocksAndGetsWuSongPopup()
        {
            // 复现首日仅通第 1 关、次日回流的真实流失风险人群（Cleared=1, GuideStage=60 < 100）
            var s = Meta.NewSave(10000);
            int d1 = 200;
            Meta.RollDay(s, d1);
            s.Cleared = 1;
            s.GuideStage = Meta.GuideTotemDone;
            Assert.IsFalse(Meta.GuideShowSideDocks(s), "首日通第1关尚在首抽/出征闭环，侧栏先隐藏防干扰");

            int d2 = d1 + 1;
            Meta.RollDay(s, d2);
            Assert.AreEqual(2, Meta.DayNo(s, d2));
            Assert.IsTrue(Meta.GuideShowSideDocks(s), "次日回流即使只通第1关，也必须亮出七日/签到侧栏");
            Assert.IsTrue(Meta.ShouldShowLoginGiftPopup(s, d2), "次日回流必须直接弹出第2天武松直领弹窗");
            Assert.IsTrue(Meta.CanClaimLoginGift(s, 2, d2));
        }

        [Test]
        public void P01_CasualNewbieBot_ClearsStage1AndStage2With100PctWinRate()
        {
            for (int lv = 1; lv <= 2; lv++)
            {
                var st = Defs.Level(lv);
                for (int seed = 1; seed <= 5; seed++)
                {
                    var s = lv == 1 ? Meta.NewSave(10000) : Meta.ExpectedSave(2);
                    var b = new Battle(5000 + lv * 10 + seed, Meta.Lineup(s), st, Meta.BuildLoadout(s))
                    {
                        ScriptedTutorial = lv == 1,
                    };
                    var casualBot = new Bot(1);
                    const float dt = 1f / 30f;
                    for (int step = 0; step < 30 * 240 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
                    {
                        casualBot.Step(b, dt);
                        b.Update(dt);
                    }
                    Assert.AreEqual(Phase.Victory, b.Phase, $"休闲新手 Bot(1) 在第 {lv} 关 seed={seed} 必须 100% 稳过");
                    Assert.Greater(b.Wall / b.WallMax, 0.35f, $"休闲新手第 {lv} 关通关血量应健康无窒息感");
                }
            }
        }
    }
}
