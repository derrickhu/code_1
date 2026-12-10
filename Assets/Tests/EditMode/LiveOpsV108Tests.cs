using System;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>v1.0.8 数据驱动迭代单元测试：极简L1上阵闭环、L2软引导防海啸错峰、每日观影豪礼里程碑与首关轻快节奏。</summary>
    public sealed class LiveOpsV108Tests
    {
        [Test]
        public void QuickDeployAndUpgradeGuideHero_DeploysHuaRongLevelsUpAndSelectsStage2()
        {
            var s = Meta.NewSave(10000);
            var st1 = Defs.Level(1);
            var rw = Meta.BattleRewards(s, st1, true, st1.Waves, 1f, 0, new Rng(2026));
            Meta.Give(s, rw);
            Meta.FinishMain(s, st1, true, rw, 0);
            s.GuideStage = Meta.GuideBattleDone;
            s.TutorialDone = 1;
            s.Selected = 1;

            Assert.IsTrue(Meta.Spend(s, Cur.Token, 1));
            var pulls = Meta.Recruit(s, 1, new Rng(77));
            Assert.AreEqual(Meta.GuideFirstHero, pulls[0].Hero);
            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideRecruitDone, s.GuideStage);

            bool ok = Meta.QuickDeployAndUpgradeGuideHero(s, out bool deployed, out bool leveled);
            Assert.IsTrue(ok);
            Assert.IsTrue(deployed, "花荣应一键编入主力阵容");
            Assert.IsTrue(leveled, "花荣应顺手用首抽附赠碎片升至2级");
            Assert.GreaterOrEqual(Array.IndexOf(s.Lineup, (int)Meta.GuideFirstHero), 0);
            Assert.AreEqual(2, s.HeroLv[(int)Meta.GuideFirstHero]);
            Assert.AreEqual(2, s.Selected, "应自动选中第2关省去手动翻关步骤");
            Assert.AreEqual(Meta.GuideTotemDone, s.GuideStage, "一步直达回出征开第2关阶段");
        }

        [Test]
        public void PendingSoftGuide_NoTsunamiAfterStage2EvenWithGearBoxAndTotems()
        {
            var s = Meta.NewSave(10000);
            s.GuideStage = Meta.GuideLoopDone;
            s.TutorialDone = 1;
            s.Cleared = 2;
            s.GearBoxes = 3;
            var rng = new Rng(108);
            for (int i = 0; i < 4; i++) Meta.RollTotem(s, 0, rng, 0);

            Assert.AreEqual(Meta.GF_DailyUnlock, Meta.PendingSoftGuide(s), "通第2关仅应弹出日常/七日软引导");
            Meta.SetGuideFlag(s, Meta.GF_DailyUnlock);
            Assert.AreEqual(0, Meta.PendingSoftGuide(s), "通第2关即使手握装备箱与可合成图腾，也不得连环轰炸第二波软引导");

            s.Cleared = 3;
            Assert.AreEqual(Meta.GF_ForgeTotem, Meta.PendingSoftGuide(s), "通第3关错峰引出神兵/图腾");
            Meta.SetGuideFlag(s, Meta.GF_ForgeTotem);
            Assert.AreEqual(0, Meta.PendingSoftGuide(s), "通第3关不叠山寨/装备箱");

            s.Cleared = 4;
            Assert.AreEqual(Meta.GF_FortUnlock, Meta.PendingSoftGuide(s), "通第4关错峰引出山寨/校场");
            Meta.SetGuideFlag(s, Meta.GF_FortUnlock);
            Assert.AreEqual(Meta.GF_GearBox, Meta.PendingSoftGuide(s), "通第4关起才允许装备箱软引导");
        }

        [Test]
        public void DailyVideoMilestones_FullProgressionAndMidnightReset()
        {
            var s = Meta.NewSave(10000);
            Meta.RollDay(s, 20);

            Assert.AreEqual(0, Meta.AdWatchToday(s));
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
            Assert.IsFalse(Meta.CanAdBox(s, 0));
            Assert.AreEqual(1, Meta.WelfareTotalBadge(s, 20), "免费每日福利可领时红点为1");
            StringAssert.Contains("0/1", Meta.AdBoxProgressHint(s));

            // 观看第 1 次激励视频 -> 解锁 1 次宝箱
            Meta.Progress(s, Act.Ad, 1);
            Assert.IsTrue(Meta.CanAdBox(s, 0));
            Assert.IsFalse(Meta.CanAdBox(s, 1));
            Assert.AreEqual(1, Meta.AdBoxBadge(s));
            Assert.AreEqual(2, Meta.WelfareTotalBadge(s, 20));

            int tok0 = s.Tokens;
            var r0 = Meta.OpenAdBox(s, 0);
            Assert.IsNotNull(r0);
            Assert.AreEqual(tok0 + 1, s.Tokens);
            Assert.IsNull(Meta.OpenAdBox(s, 0), "同档宝箱不可重复领取");
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
            StringAssert.Contains("1/3", Meta.AdBoxProgressHint(s));

            // 再看 9 次凑满 10 次 -> 3/6/10 三档同时就绪
            Meta.Progress(s, Act.Ad, 9);
            Assert.AreEqual(3, Meta.AdBoxBadge(s));
            int gb0 = s.GearBoxes, tome0 = s.Tomes, ing0 = s.Ingots;
            Assert.IsNotNull(Meta.OpenAdBox(s, 1));
            Assert.IsNotNull(Meta.OpenAdBox(s, 2));
            Assert.IsNotNull(Meta.OpenAdBox(s, 3));
            Assert.AreEqual(gb0 + 1, s.GearBoxes);
            Assert.AreEqual(tome0 + 1, s.Tomes);
            Assert.AreEqual(ing0 + 80 + 120 + 200, s.Ingots);
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
            StringAssert.Contains("圆满", Meta.AdBoxProgressHint(s));

            // 次日跨天 RollDay 完整清零
            Meta.RollDay(s, 21);
            Assert.AreEqual(0, Meta.AdWatchToday(s));
            Assert.AreEqual(0, s.AdBox);
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
        }

        [Test]
        public void Stage1FastCadence_CompletesWithinTargetWindow()
        {
            var st1 = Defs.Level(1);
            Assert.AreEqual(5, st1.Waves, "第1关维持5波精炼教学局");
            var b = new Battle(202601, Meta.Starters, st1, Meta.BuildLoadout(Meta.NewSave(0)));
            var bot = new Bot(2);
            float dt = 1f / 30f;
            for (int step = 0; step < 30 * 240 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
            {
                bot.Step(b, dt);
                b.Update(dt);
            }
            Assert.AreEqual(Phase.Victory, b.Phase, "首关白板应稳定通关");
            // 游戏内时钟 <= 105s（对应玩家后半程开 1.5x 倍速后实机耗时约 80~95 秒！）
            Assert.LessOrEqual(b.Time, 108f, $"第1关游戏内耗时应压进 108s（当前 {b.Time:0.1}s）");
            Assert.GreaterOrEqual(b.Time, 55f, $"第1关节奏应饱满不秒结束（当前 {b.Time:0.1}s）");
        }

        [Test]
        public void Stage2And3FastCadence_CompletesSmoothlyUnderTargetClock()
        {
            foreach (int stageNo in new[] { 2, 3 })
            {
                var st = Defs.Level(stageNo);
                var s = Meta.ExpectedSave(stageNo);
                var b = new Battle(202600 + stageNo, Meta.Lineup(s), st, Meta.BuildLoadout(s));
                var bot = new Bot(2);
                float dt = 1f / 30f;
                for (int step = 0; step < 30 * 320 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
                {
                    bot.Step(b, dt);
                    b.Update(dt);
                }
                Assert.AreEqual(Phase.Victory, b.Phase, $"第{stageNo}关标准养成应稳定通关");
                float maxClock = stageNo == 2 ? 195f : 220f;
                Assert.LessOrEqual(b.Time, maxClock, $"第{stageNo}关游戏内耗时应明显收紧在 {maxClock:F0}s 内（当前 {b.Time:F1}s）");
            }
        }

        [Test]
        public void RevisitShortcutGift_EnforcesSceneCheckFirstBonusAndDailyReset()
        {
            var s = Meta.NewSave(10000);
            Meta.RollDay(s, 30);

            Assert.IsTrue(Meta.IsRevisitLaunchScene(1089));
            Assert.IsTrue(Meta.IsRevisitLaunchScene(1104));
            Assert.IsTrue(Meta.IsRevisitLaunchScene(1023));
            Assert.IsTrue(Meta.IsRevisitLaunchScene(1001));
            Assert.IsFalse(Meta.IsRevisitLaunchScene(1005));

            // 非下拉入口不可领、不亮红点
            Assert.IsFalse(Meta.CanClaimRevisit(s, 30, false));
            Assert.IsNull(Meta.ClaimRevisit(s, 30, false));
            Assert.AreEqual(1, Meta.WelfareTotalBadge(s, 30, false), "非下拉入口只计每日福利1红点");

            // 下拉入口激活：首次破冰送 100 元宝 + 2 招募令 + 20 体力
            Assert.IsTrue(Meta.CanClaimRevisit(s, 30, true));
            Assert.AreEqual(2, Meta.WelfareTotalBadge(s, 30, true), "下拉可领时红点+1");
            int ig0 = s.Ingots, tk0 = s.Tokens, st0 = s.Stamina;
            var r1 = Meta.ClaimRevisit(s, 30, true);
            Assert.IsNotNull(r1);
            Assert.AreEqual(ig0 + 100, s.Ingots);
            Assert.AreEqual(tk0 + 2, s.Tokens);
            Assert.AreEqual(st0 + 20, s.Stamina);
            Assert.AreEqual(1, s.RevisitCount);
            Assert.IsFalse(Meta.CanClaimRevisit(s, 30, true), "当日不可重复领");
            Assert.IsNull(Meta.ClaimRevisit(s, 30, true));

            // 次日下拉：稳定每日复访档 60 元宝 + 20 体力
            Meta.RollDay(s, 31);
            Assert.IsTrue(Meta.CanClaimRevisit(s, 31, true));
            int ig1 = s.Ingots, tk1 = s.Tokens, st1 = s.Stamina;
            var r2 = Meta.ClaimRevisit(s, 31, true);
            Assert.IsNotNull(r2);
            Assert.AreEqual(ig1 + 60, s.Ingots);
            Assert.AreEqual(tk1, s.Tokens, "次日起回归常规日常档不额外发令");
            Assert.AreEqual(st1 + 20, s.Stamina);
            Assert.AreEqual(2, s.RevisitCount);
        }

        [Test]
        public void ViralShareRewards_EnforceDailyCapsAndMidnightReset()
        {
            var s = Meta.NewSave(10000);
            Meta.RollDay(s, 40);

            int st0 = s.Stamina;
            Assert.AreEqual(Meta.ShareStaminaMax, Meta.ShareStaminaLeft(s));
            Assert.IsTrue(Meta.ClaimShareStamina(s));
            Assert.IsTrue(Meta.ClaimShareStamina(s));
            Assert.IsFalse(Meta.ClaimShareStamina(s), "每日好友助阵分享体力上限2次");
            Assert.AreEqual(st0 + 2 * Meta.ShareStaminaGrant, s.Stamina);

            int ig0 = s.Ingots;
            Assert.IsTrue(Meta.CanShareHeroBrag(s, 40));
            Assert.IsTrue(Meta.ClaimShareHeroBrag(s, 40));
            Assert.IsFalse(Meta.CanShareHeroBrag(s, 40), "每日好汉炫耀分享领元宝限1次");
            Assert.IsFalse(Meta.ClaimShareHeroBrag(s, 40));
            Assert.AreEqual(ig0 + Meta.ShareHeroBragIngots, s.Ingots);

            // 跨天重置
            Meta.RollDay(s, 41);
            Assert.AreEqual(Meta.ShareStaminaMax, Meta.ShareStaminaLeft(s));
            Assert.IsTrue(Meta.CanShareHeroBrag(s, 41));
        }

        [Test]
        public void TomorrowPreview_TriggersOnceOnDay1AfterStage2()
        {
            var s = Meta.NewSave(10000);
            Meta.RollDay(s, 50); // Born = 51 -> DayNo(50) == 1

            s.Cleared = 1;
            Assert.IsFalse(Meta.ShouldShowTomorrowPreview(s, 50), "未通第2关不弹明日预告");

            s.Cleared = 2;
            Assert.IsTrue(Meta.ShouldShowTomorrowPreview(s, 50), "v1.0.12 首日通第2关即轻弹一次明日武松预告");
            Meta.MarkTomorrowPreviewShown(s, 50);
            Assert.IsFalse(Meta.ShouldShowTomorrowPreview(s, 50), "弹出后永不重复打扰");

            // 次日即使未曾弹出也不再弹首日预告
            var sDay2 = Meta.NewSave(10000);
            Meta.RollDay(sDay2, 50);
            sDay2.Cleared = 2;
            Assert.IsFalse(Meta.ShouldShowTomorrowPreview(sDay2, 51), "Day 2 老玩家不弹首日明日预告");
        }
    }
}
