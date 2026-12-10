using System;
using System.Linq;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    public class MetaTests
    {
        [Test]
        public void NewSaveOwnsFourCommonStartersAndAllArraysSized()
        {
            var s = Meta.NewSave(1000);
            Assert.AreEqual(Defs.HeroCount, s.HeroLv.Length);
            Assert.AreEqual(Defs.LevelCount, s.Stars.Length);
            Assert.AreEqual(Defs.Enemies.Length, s.Seen.Length);
            for (int h = 0; h < Defs.HeroCount; h++)
                Assert.AreEqual(Meta.Starters.Contains((HeroId)h) ? 1 : 0, s.HeroLv[h]);
            CollectionAssert.AreEqual(Meta.Starters, Meta.Lineup(s));
            foreach (var h in Meta.Starters) Assert.AreEqual(2, Defs.Hero(h).Rarity, Defs.Hero(h).Name);
            Assert.AreEqual(4, Meta.Starters.Select(h => Defs.Hero(h).Kind).Distinct().Count());
            Assert.AreEqual(200, Defs.LevelCount);
            Assert.AreEqual(20, Defs.Chapters.Length);
            Assert.AreEqual(Meta.StaminaMax, s.Stamina);
        }

        [Test]
        public void FirstClearUnlocksRampFromCommonToLegendary()
        {
            int last = 2, firstLegend = 0;
            for (int n = 1; n <= Defs.LevelCount; n++)
            {
                var h = Meta.UnlockAt(n);
                if (!h.HasValue) continue;
                int r = Defs.Hero(h.Value).Rarity;
                Assert.GreaterOrEqual(r, last, "第" + n + "关");
                last = r;
                if (r == 4 && firstLegend == 0) firstLegend = n;
            }
            Assert.That(firstLegend, Is.InRange(12, 20), "传说首通保送提前，配合第6关招募池首日即可体验大招");

            var s = Meta.NewSave(0);
            for (int seed = 1; seed <= 20; seed++)
                Assert.IsFalse(Meta.Recruit(s, 10, new Rng(seed)).Any(p => Defs.Hero(p.Hero).Rarity == 4));
            Assert.AreEqual(0, s.Pity);
        }

        [Test]
        public void LevelUpSpendsShardsAndCopperAndUnlocksTalent()
        {
            var s = Meta.NewSave(0);
            var a = Meta.Starters[0];
            int ai = (int)a, bi = (int)Meta.Starters[1];
            Assert.IsFalse(Meta.LevelUp(s, a));
            Assert.IsFalse(Meta.LevelUp(s, HeroId.HuaRong));
            s.Shards[ai] = 100;
            s.Copper = 100000;
            float before = Meta.BuildLoadout(s).HeroDmg[ai];
            for (int i = 0; i < 4; i++) Assert.IsTrue(Meta.LevelUp(s, a));
            Assert.AreEqual(5, s.HeroLv[ai]);
            Assert.AreEqual(100 - (3 + 4 + 5 + 6), s.Shards[ai]);
            var lo = Meta.BuildLoadout(s);
            Assert.Greater(lo.HeroDmg[ai], before);
            Assert.AreEqual(5, lo.Lv[ai]);
            Assert.IsFalse(lo.Passive[ai]);
            Assert.IsFalse(lo.Passive[bi]);
            s.HeroLv[(int)HeroId.WuYong] = 9;
            Assert.IsFalse(Meta.BuildLoadout(s).Passive[(int)HeroId.WuYong], "吴用 9 级绝技还没开");
            s.HeroLv[(int)HeroId.WuYong] = 10;
            Assert.IsTrue(Meta.BuildLoadout(s).Passive[(int)HeroId.WuYong], "全员统一 10 级自动获得本命绝技");
            Assert.AreEqual(Meta.PassiveLv, Meta.PassiveUnlock(HeroId.HuaRong));
            Assert.Greater(lo.CritDmg, Meta.BaseCritDmg);
            Assert.AreEqual(4, s.Task[(int)Act.HeroUp]);
            Assert.AreEqual(4, s.Life[(int)Act.HeroUp]);
        }

        [Test]
        public void ForgeCappedByProgress()
        {
            var s = Meta.NewSave(0);
            s.Iron = 10000;
            s.Copper = 10000000;
            while (Meta.Forge(s, 0)) { }
            Assert.AreEqual(Meta.EquipMax(s), s.EquipLv[0]);
            s.Cleared = 20;
            Assert.IsTrue(Meta.Forge(s, 0));
            var lo = Meta.BuildLoadout(s);
            Assert.Greater(lo.Atk, Meta.BaseAtk + 10);
            Assert.AreEqual(1f, lo.RoleDmg[(int)Role.Fighter], 1e-4f);
            s.EquipLv[0] = 10;
            Assert.AreEqual(1f + Meta.BreakDmg, Meta.BuildLoadout(s).RoleDmg[(int)Role.Fighter], 1e-4f);
        }

        [Test]
        public void FirstClearRewardsAndUnlockOnce()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 2;
            var st = Defs.Level(3);
            var r = Meta.BattleRewards(s, st, true, 10, 1f, 0, new Rng(1));
            Assert.IsTrue(r.First);
            Assert.AreEqual(3, r.Stars);
            Assert.AreEqual(2, Meta.StarsFor(0.8f));
            Assert.AreEqual(1, Meta.StarsFor(0.3f));
            Assert.IsNull(r.Unlock);
            Assert.Greater(r.Get(Cur.Ingot), 0);
            Assert.Greater(r.Get(Cur.Token), 0);
            Meta.Give(s, r);
            Meta.FinishMain(s, st, true, r);
            Assert.IsFalse(Meta.Owned(s, HeroId.RuanXiaoqi));
            Assert.AreEqual(3, s.Cleared);
            Assert.AreEqual(4, s.Selected);
            Assert.AreEqual(1, s.Speed15);

            var again = Meta.BattleRewards(s, st, true, 10, 0.2f, 0, new Rng(2));
            Assert.IsFalse(again.First);
            Assert.IsNull(again.Unlock);
            Assert.AreEqual(0, again.Get(Cur.Ingot));
            Meta.FinishMain(s, st, true, again);
            Assert.AreEqual(3, s.Stars[2]);
        }

        [Test]
        public void LossGivesPartialCopperOnly()
        {
            var s = Meta.NewSave(0);
            var r = Meta.BattleRewards(s, Defs.Level(1), false, 6, 0, 0, new Rng(1));
            Assert.Greater(r.Get(Cur.Copper), 0);
            Assert.AreEqual(1, r.Items.Count);
            Assert.IsFalse(r.First);
        }

        [Test]
        public void RecruitPityAndTenPullGuarantee()
        {
            var s = Meta.NewSave(0);
            s.Cleared = Meta.OrangeOpen;
            bool orange = false;
            for (int i = 0; i < Meta.OrangePity && !orange; i++)
                orange = Meta.Recruit(s, 1, new Rng(1000 + i)).Any(p => Defs.Hero(p.Hero).Rarity == 4);
            Assert.IsTrue(orange);

            for (int seed = 1; seed <= 60; seed++)
            {
                var t = Meta.NewSave(0);
                if (seed > 30) Meta.SetWish(t, HeroId.WuSong);
                var res = Meta.Recruit(t, 10, new Rng(seed));
                Assert.AreEqual(10, res.Count);
                Assert.IsTrue(res.Any(p => Defs.Hero(p.Hero).Rarity >= 3));
                foreach (var p in res) Assert.IsTrue(p.New || p.Shards > 0);
                int maxCount = res.GroupBy(p => p.Hero).Max(g => g.Count());
                Assert.LessOrEqual(maxCount, seed > 30 ? 3 : 2, "十连防同人扎堆连刷");
                int maxRar = res.Max(p => Defs.Hero(p.Hero).Rarity);
                Assert.AreEqual(maxRar, Defs.Hero(res[9].Hero).Rarity, "十连最高稀有度压轴收官");
            }
        }

        [Test]
        public void StaminaRegensAndDayRollResetsDailies()
        {
            var s = Meta.NewSave(0);
            Assert.IsTrue(Meta.Spend(s, Cur.Stamina, 20));
            s.StaminaAt = 0;
            Meta.RegenStamina(s, Meta.StaminaSec * 7 + 10);
            Assert.AreEqual(Meta.StaminaMax - 13, s.Stamina);
            Meta.RegenStamina(s, Meta.StaminaSec * 1000);
            Assert.AreEqual(Meta.StaminaMax, s.Stamina);

            s.Day = 5;
            Meta.Progress(s, Act.Battle, 3);
            Assert.IsTrue(Meta.ClaimTask(s, 1));
            Assert.IsFalse(Meta.ClaimTask(s, 2), "出征 6 次还没到");
            s.DailyTries = 2;
            Meta.RollDay(s, 6);
            Assert.AreEqual(0, s.Task[(int)Act.Battle]);
            Assert.AreEqual(0, s.TaskClaimed);
            Assert.AreEqual(0, s.DailyTries);
            Assert.IsTrue(Meta.TaskDone(s, 0), "跨天自动算登录");
        }

        [Test]
        public void DailyTasksFillActiveBoxesAndPlayingMorePaysMore()
        {
            var s = Meta.NewSave(0);
            Meta.RollDay(s, 3);
            Assert.IsFalse(Meta.CanActBox(s, 0));
            int tokens0 = s.Tokens;
            foreach (var t in Meta.Tasks) Meta.Progress(s, t.Kind, t.Need);
            for (int i = 0; i < Meta.Tasks.Length; i++) Assert.IsTrue(Meta.ClaimTask(s, i));
            Assert.GreaterOrEqual(Meta.ActPoints(s), Meta.ActBoxNeed[Meta.ActBoxNeed.Length - 1], "全做完要能开满活跃宝箱");
            for (int k = 0; k < Meta.ActBoxNeed.Length; k++) Assert.IsNotNull(Meta.OpenActBox(s, k));
            Assert.IsNull(Meta.OpenActBox(s, 0), "同一天只开一次");
            Assert.GreaterOrEqual(s.Tokens - tokens0, 8, "肝满一天至少 8 张招募令");
        }

        [Test]
        public void SevenDayGoalsUnlockByDayAndLastBoxGivesHero()
        {
            var s = Meta.NewSave(0);
            Meta.RollDay(s, 100);
            Assert.AreEqual(1, Meta.DayNo(s, 100));
            s.Cleared = 30;
            int day2 = Array.FindIndex(Meta.Goals, g => g.Day == 2 && g.Kind == Meta.Goal.Cleared);
            Assert.IsTrue(Meta.GoalDone(s, day2));
            Assert.IsNull(Meta.ClaimGoal(s, day2, 100), "第二天的目标第一天不能领");
            Assert.IsNotNull(Meta.ClaimGoal(s, day2, 101));
            Assert.IsNull(Meta.ClaimGoal(s, day2, 101), "只能领一次");

            Assert.GreaterOrEqual(Meta.Goals.Length * Meta.SevenPoints, Meta.SevenBoxNeed[Meta.SevenBoxNeed.Length - 1], "全部目标的积分要够开最后一箱");
            for (int d = 1; d <= Meta.SevenDays; d++) Assert.AreEqual(5, Array.FindAll(Meta.Goals, g => g.Day == d).Length);
            s.SevenGot = (1L << Meta.Goals.Length) - 1;
            Assert.IsFalse(Meta.Owned(s, Meta.SevenHero));
            for (int k = 0; k < Meta.SevenBoxNeed.Length - 1; k++) Assert.IsNotNull(Meta.OpenSevenBox(s, k, out _));
            Assert.IsNotNull(Meta.OpenSevenBox(s, Meta.SevenBoxNeed.Length - 1, out var hero));
            Assert.AreEqual(Meta.SevenHero, hero);
            Assert.IsTrue(Meta.Owned(s, Meta.SevenHero));
            Assert.IsFalse(Meta.SevenFinished(s), "7日迎新登录礼尚未领完前不能提前收起入口");
            s.LoginGiftBits = (1 << Meta.LoginGiftDays) - 1;
            Assert.IsTrue(Meta.SevenFinished(s));
        }

        [Test]
        public void RecruitSprintCountsThisRoundAndResetsWeekly()
        {
            var s = Meta.NewSave(0);
            Meta.RollDay(s, 50);
            s.Tokens = 200;
            Meta.Recruit(s, 10, new Rng(3));
            Meta.Recruit(s, 10, new Rng(4));
            Assert.AreEqual(20, Meta.SprintPulls(s));
            Assert.IsNotNull(Meta.ClaimSprintTier(s, 0));
            Assert.IsNotNull(Meta.ClaimSprintTier(s, 1));
            Assert.IsFalse(Meta.CanSprintTier(s, 2));

            for (int i = 0; i < 5; i++) Meta.FinishMain(s, Defs.Level(1), false, new Rewards());
            Assert.AreEqual(1, s.LostStage);
            Assert.IsTrue(Meta.CanSprintTask(s, 0), "输了也算出征");
            Assert.IsTrue(Meta.ClaimSprintTask(s, 0).HasValue);

            Meta.RollDay(s, 50 + Meta.SprintDays - 1);
            Assert.AreEqual(20, Meta.SprintPulls(s), "同一轮里不清零");
            Meta.RollDay(s, 50 + Meta.SprintDays);
            Assert.AreEqual(0, Meta.SprintPulls(s));
            Assert.AreEqual(0, s.SprintTier);
            Assert.AreEqual(0, s.SprintTask);
        }

        [Test]
        public void WelfareOncePerDay()
        {
            var s = Meta.NewSave(0);
            Assert.IsNotNull(Meta.ClaimWelfare(s, 9));
            Assert.IsNull(Meta.ClaimWelfare(s, 9));
            Assert.IsTrue(Meta.CanWelfare(s, 10));
        }

        [Test]
        public void IdleCapsAtEightHours()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 5;
            s.IdleAt = 0;
            var r = Meta.CollectIdle(s, 3600 * 30);
            Assert.AreEqual((int)(Meta.IdleCopperPerHour(s) * Meta.IdleCapHours), r.Get(Cur.Copper));
            Assert.Greater(r.Get(Cur.Page), 0, "巡山挂机同步产出天书残页");
            Assert.AreEqual(1, r.Get(Cur.GearBox), "巡山满 6 小时额外产神兵装备箱");
            Assert.Greater(r.Items.Count, 6, "满仓巡山产出覆盖多维养成与上阵好汉碎片");
            Assert.AreEqual(3600 * 30, s.IdleAt);

            // 登录集中展示判定：0关刚开局不拦截，离线满10分钟或已过第1关且有免费扫荡则展示
            var fresh = Meta.NewSave(1000);
            Assert.IsFalse(Meta.ShouldShowLoginPatrol(fresh, 1000));
            Assert.IsTrue(Meta.ShouldShowLoginPatrol(fresh, 1000 + 600));
            fresh.Cleared = 1;
            Assert.IsTrue(Meta.ShouldShowLoginPatrol(fresh, 1000));
        }

        [Test]
        public void ChapterChestNeedsStarsAndOpensOnce()
        {
            var s = Meta.NewSave(0);
            Assert.IsFalse(Meta.CanOpenChest(s, 1, 0));
            for (int i = 0; i < 4; i++) s.Stars[i] = 3;
            Assert.IsTrue(Meta.CanOpenChest(s, 1, 0));
            Assert.IsFalse(Meta.CanOpenChest(s, 1, 1));
            int ingots = s.Ingots;
            Assert.IsNotNull(Meta.OpenChest(s, 1, 0));
            Assert.Greater(s.Ingots, ingots);
            Assert.IsNull(Meta.OpenChest(s, 1, 0));
        }

        [Test]
        public void LevelsHaveChapterBossesAndRisingDifficulty()
        {
            for (int c = 0; c < Defs.Chapters.Length; c++)
            {
                var boss = Defs.Level(c * 10 + 10);
                Assert.IsTrue(boss.IsChapterBoss);
                Assert.AreEqual(Defs.Chapters[c].Boss, boss.BossKind);
                Assert.IsTrue(Defs.Enemy(boss.BossKind).IsBoss);
                var mid = Defs.Level(c * 10 + 5);
                Assert.AreEqual(Defs.Chapters[c].MidBoss, mid.BossKind);
                Assert.AreNotEqual(Defs.Chapters[c].Boss, Defs.Chapters[c].MidBoss);
                Assert.IsTrue(Defs.Enemy(mid.BossKind).IsBoss);
            }
            for (int n = 2; n <= Defs.LevelCount; n++)
                Assert.AreNotEqual(Defs.Level(n - 1).LeaderKind, Defs.Level(n).LeaderKind, "第" + n + "关主统领不该跟上关一样");
            Assert.AreEqual(10, Defs.Enemies.Count(e => e.IsBoss));
            Assert.AreEqual(9, Defs.Enemies.Count(e => e.Rank == EnemyRank.Elite), "9种特色精英恰好铺满3×3图鉴");
            Assert.GreaterOrEqual(Defs.Enemies.Count(e => e.Rank == EnemyRank.Minion && e.Kind != EnemyKind.Porter), 17);
            for (int k = 0; k < Defs.Enemies.Length; k++) Assert.AreEqual(k, (int)Defs.Enemies[k].Kind);
            for (int n = 2; n <= Defs.LevelCount; n++)
                Assert.GreaterOrEqual(Defs.Level(n).HpMul, Defs.Level(n - 1).HpMul * 0.98f, "第" + n + "关");
        }

        [Test]
        public void HeroRosterHasRaritiesRolesAndPerks()
        {
            Assert.AreEqual(32, Defs.HeroCount);
            for (int r = 2; r <= 4; r++) Assert.Greater(Defs.Heroes.Count(d => d.Rarity == r), 5);
            for (int r = 0; r < Defs.RoleCount; r++) Assert.GreaterOrEqual(Defs.Heroes.Count(d => (int)d.Kind == r), 4);
            foreach (var d in Defs.Heroes)
            {
                var regular = Defs.PerksOf(d.Id, false);
                Assert.AreEqual(2, regular.Count(p => p.Kind == PerkKind.Trade && p.Group == "pace"), d.Name + " 重手/快手");
                var morph = regular.Single(p => p.Kind == PerkKind.Morph);
                Assert.AreEqual(morph.Id, regular.Single(p => p.Kind == PerkKind.Adv).Req, d.Name + " 全职业皆具备质变→进阶进化链");
                Assert.AreEqual(14, regular.Count, d.Name);
                foreach (var p in regular.Where(p => p.Kind == PerkKind.Trade && p.Has2)) Assert.Less(p.V2, 0f, p.Name + " 取舍的代价是负的");
                if (d.Kind == Role.Mage || d.Kind == Role.Support || d.Kind == Role.Bomber || d.Kind == Role.Control)
                {
                    foreach (var p in Defs.Perks.Where(p => p.Hero == d.Id))
                        Assert.IsFalse(p.Desc != null && p.Desc.Contains("攻速 +") || (p.Desc != null && p.Desc.Contains("攻速 -")),
                            $"{d.Name}({d.Role}) 强化卡「{p.Name}」出现了违和的物理攻速词条：{p.Desc}");
                }
                Assert.IsNotNull(Meta.OptPerk(d.Id, 1), d.Name);
                Assert.IsNotNull(Meta.OptPerk(d.Id, 3), d.Name);
                Assert.IsNotNull(Defs.FinisherPerk(d.Id), d.Name + " 全员皆有第4终结技卡（大招或奥义）");
                foreach (System.Text.RegularExpressions.Match m in new System.Text.RegularExpressions.Regex("「(.*?)」").Matches(Meta.Talent(d.Id, 1)))
                    Assert.AreNotEqual(Meta.TalentSkill.Passive, Meta.TalentSkillOf(d.Id, 1, m.Groups[1].Value), d.Name + " 的 5 级技能被认成了 10 级绝技");
                for (int row = 0; row <= 4; row++)
                    foreach (System.Text.RegularExpressions.Match m in new System.Text.RegularExpressions.Regex("「(.*?)」").Matches(Meta.Talent(d.Id, row)))
                        if (m.Groups[1].Value != d.AtkName)
                            Assert.AreEqual(Meta.UnlockLv[row], SkillRowLevel(Meta.TalentSkillOf(d.Id, row, m.Groups[1].Value)),
                                d.Name + " Lv." + Meta.UnlockLv[row] + "「" + m.Groups[1].Value + "」");
                Assert.IsNotNull(Meta.OptPerk(d.Id, 2), d.Name);
                Assert.AreEqual(3, Defs.PerksOf(d.Id, true).Count, d.Name);
                Assert.IsNotNull(Meta.FirstPerk(d.Id));
            }
            Assert.AreEqual(Defs.Perks.Length, Defs.Perks.Select(p => p.Id).Distinct().Count());
            foreach (var d in Defs.Heroes)
            {
                var kit = HeroKits.Of(d.Id);
                var fourSkills = new[] { d.AtkName, kit.TraitName, kit.SigName, kit.FinisherName };
                Assert.AreEqual(4, fourSkills.Where(x => !string.IsNullOrEmpty(x)).Distinct().Count(), d.Name + " 四技能名字必须齐全且互不重复");
                var surge = Meta.OptPerk(d.Id, 1);
                var opt15 = Meta.OptPerk(d.Id, 3);
                Assert.IsFalse(LooksLikeSameSkill(surge.Name, d.AtkName), d.Name + " 5级选项「" + surge.Name + "」和开局技能「" + d.AtkName + "」是同一个");
                Assert.IsFalse(LooksLikeSameSkill(surge.Name, kit.SigName), d.Name + " 5级选项「" + surge.Name + "」和10级绝技「" + kit.SigName + "」撞名");
                Assert.IsFalse(LooksLikeSameSkill(opt15.Name, kit.SigName), d.Name + " 15级选项「" + opt15.Name + "」和10级绝技「" + kit.SigName + "」撞名");
                for (int row = 1; row <= 4; row++)
                    foreach (System.Text.RegularExpressions.Match m in new System.Text.RegularExpressions.Regex("「(.*?)」").Matches(Meta.Talent(d.Id, row)))
                        if (row < 4 || m.Groups[1].Value != d.AtkName)
                            Assert.IsFalse(LooksLikeSameSkill(m.Groups[1].Value, d.AtkName),
                                d.Name + " Lv." + Meta.UnlockLv[row] + " 又解锁了开局技能「" + d.AtkName + "」");
                foreach (var p in Defs.Perks.Where(p => p.Hero == d.Id && !p.Ult && !p.Finisher && p.Opt == 0))
                {
                    Assert.AreNotEqual(d.AtkName, p.Name, d.Name + " 强化「" + p.Name + "」和普攻同名");
                    Assert.AreNotEqual(kit.TraitName, p.Name, d.Name + " 强化「" + p.Name + "」和特性同名");
                    Assert.AreNotEqual(kit.SigName, p.Name, d.Name + " 强化「" + p.Name + "」和绝技同名");
                    Assert.AreNotEqual(kit.FinisherName, p.Name, d.Name + " 强化「" + p.Name + "」和终结技同名");
                }
            }
            Assert.IsTrue(Meta.Talent(HeroId.WuYong, 2).Contains("锦囊"), "吴用 10 级获得绝技锦囊妙计");
            Assert.IsFalse(Meta.Talent(HeroId.WuYong, 1).Contains("锦囊"), "吴用 5 级绝不再重复出现锦囊妙计");
            Assert.IsFalse(Meta.Talent(HeroId.WuYong, 3).Contains("锦囊"), "吴用 15 级绝不再重复出现锦囊妙计");
            Assert.IsFalse(Meta.Talent(HeroId.GuanSheng, 1).Contains("青龙偃月"), "青龙偃月刀开局就会，5 级不该再解锁");
        }

        /// <summary>同一卡池里（含普通 Value 与重装取舍 Trade 跨类对比），任何词条绝不能在同属性维度上完全完爆另一条；且单发职业数量卡严格拉平。</summary>
        [Test]
        public void EnhancementCardsAreNotStrictlyDominated()
        {
            foreach (var d in Defs.Heroes)
            {
                foreach (bool star in new[] { false, true })
                {
                    var pool = Defs.PerksOf(d.Id, star)
                        .Where(p => (p.Kind == PerkKind.Value || p.Kind == PerkKind.Trade) && string.IsNullOrEmpty(p.Req))
                        .ToList();
                    for (int i = 0; i < pool.Count; i++)
                        for (int j = i + 1; j < pool.Count; j++)
                        {
                            var a = pool[i];
                            var b = pool[j];
                            if (!SameOffer(a, b)) continue;
                            if (Dominates(a, b))
                                Assert.Fail(d.Name + "「" + a.Name + "」完全压过「" + b.Name + "」（" + a.Eff + " " + a.V + " / " + b.Eff + " " + b.V + "）");
                            if (Dominates(b, a))
                                Assert.Fail(d.Name + "「" + b.Name + "」完全压过「" + a.Name + "」（" + b.Eff + " " + b.V + " / " + a.Eff + " " + a.V + "）");
                        }
                }
            }
            // 跨职业单发数量强化严格对标：解珍（射手）与石秀（战士）、公孙胜（法师）、凌振（炮手）全部对称
            foreach (var h in new[] { HeroId.XieZhen, HeroId.ShiXiu, HeroId.GongSun, HeroId.LingZhen, HeroId.HuSanniang })
            {
                var reg = Defs.PerksOf(h, false);
                var purePlus1 = reg.Single(p => p.Kind == PerkKind.Value && p.Opt == 0 && p.Eff == Eff.Count && !p.Has2);
                var widePlus2 = reg.Single(p => p.Kind == PerkKind.Trade && p.Id.EndsWith("_wide"));
                Assert.AreEqual(1f, purePlus1.V, 0.001f, Defs.Hero(h).Name + " 普通珍稀数量卡统一 +1 无惩罚");
                Assert.AreEqual(1, purePlus1.Max);
                Assert.AreEqual(2f, widePlus2.V, 0.001f, Defs.Hero(h).Name + " 重装齐发卡统一 +2");
                Assert.AreEqual(-0.28f, widePlus2.V2, 0.001f, Defs.Hero(h).Name + " 重装齐发卡统一 -28% 单发修正");
                Assert.AreEqual("volley", purePlus1.Group);
                Assert.AreEqual("volley", widePlus2.Group);
            }
            var rain = Defs.PerksOf(HeroId.XieZhen, true).Single(p => p.Name == "箭雨");
            var god = Defs.PerksOf(HeroId.XieZhen, true).Single(p => p.Name == "猎神");
            Assert.AreEqual(Eff.Count, rain.Eff, "解珍满星「箭雨」应改成多射箭，不再和「猎神」抢同一条箭伤害");
            Assert.AreNotEqual(god.Eff, rain.Eff);
        }

        static bool SameOffer(PerkDef a, PerkDef b)
        {
            var setA = a.Has2 ? new[] { a.Eff, a.Eff2 } : new[] { a.Eff };
            var setB = b.Has2 ? new[] { b.Eff, b.Eff2 } : new[] { b.Eff };
            if (a.Eff == b.Eff && !a.Has2 && !b.Has2) return true;
            if (a.Has2 && b.Has2) return (a.Eff == b.Eff && a.Eff2 == b.Eff2) || (a.Eff == b.Eff2 && a.Eff2 == b.Eff);
            // 跨单双词条检查：若单属性卡与带负面双属性卡共享同一主属性（如 +2 无惩罚 vs +1/-15%），也必须比对！
            var negCard = a.Has2 && a.V2 < 0 ? a : (b.Has2 && b.V2 < 0 ? b : null);
            var posCard = negCard == a ? b : (negCard == b ? a : null);
            return negCard != null && !posCard.Has2 && posCard.Eff == negCard.Eff;
        }

        static bool Dominates(PerkDef better, PerkDef worse)
        {
            if (better.Max < worse.Max) return false;
            var allEffs = new System.Collections.Generic.HashSet<Eff> { better.Eff, worse.Eff };
            if (better.Has2) allEffs.Add(better.Eff2);
            if (worse.Has2) allEffs.Add(worse.Eff2);
            bool anyStrict = better.Max > worse.Max;
            foreach (var e in allEffs)
            {
                float bv = StatOf(better, e);
                float wv = StatOf(worse, e);
                if (bv < wv - 1e-5f) return false;
                if (bv > wv + 1e-5f) anyStrict = true;
            }
            return anyStrict || (better.Has2 == worse.Has2 && Math.Abs(StatOf(better, worse.Eff) - worse.V) < 1e-5f);
        }

        static float StatOf(PerkDef p, Eff e)
        {
            if (p.Eff == e) return p.V;
            if (p.Has2 && p.Eff2 == e) return p.V2;
            return 0f;
        }

        /// <summary>完全同名、只差一个字，或只少一个字的简称，都会被读成同一招。</summary>
        static bool LooksLikeSameSkill(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            if (a == b) return true;
            if (a.Length == b.Length)
            {
                int diff = 0;
                for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) diff++;
                if (diff <= 1) return true;
            }
            string shortN = a.Length < b.Length ? a : b;
            string longN = a.Length < b.Length ? b : a;
            return shortN.Length >= 2 && longN.Length == shortN.Length + 1 && longN.Contains(shortN);
        }

        [Test]
        public void TalentsCostCopperAndAddKingStats()
        {
            // 2.0 剑诀左轨 + 寨主等级真实成长验证
            var s = Meta.NewSave(0);
            s.Copper = 1000000;
            s.Pages = 2000;
            var before = Meta.BuildLoadout(s);
            for (int i = 0; i < 15; i++) Assert.IsTrue(Meta.LearnPage(s));
            var lo = Meta.BuildLoadout(s);
            Assert.AreEqual(before.Atk + 15 * Meta.PageAtkPerLv, lo.Atk, 0.01f);
            Assert.Greater(lo.WallMul, before.WallMul);
            Assert.Greater(lo.StartCoins, before.StartCoins);
            Assert.Greater(lo.DmgMul, before.DmgMul);
            Assert.Greater(lo.LordPct, before.LordPct);
            Assert.AreEqual(15, s.Task[(int)Act.Talent]);
        }

        [Test]
        public void ExpectedPowerMatchesExpectedSaveLoadout()
        {
            foreach (var n in new[] { 1, 5, 10, 20, 30, 40, 60, 80, 100 })
            {
                var s = Meta.ExpectedSave(n);
                var lo = Meta.BuildLoadout(s);
                var h = Meta.Starters[0];
                int lv = s.HeroLv[(int)h];
                float actual = Meta.PowerOf(lo, h) * Meta.UnlockFactor(lv);
                Assert.AreEqual(Meta.ExpectedPower(n), actual, Meta.ExpectedPower(n) * 0.05f, "第" + n + "关");
                float wall = lo.WallMul / (1f - lo.WallResist);
                Assert.AreEqual(Meta.ExpectedWall(n), wall, wall * 0.02f, "第" + n + "关寨墙");
            }
        }

        static int Wins(int level, SaveData s, int botSkill = 2, int trials = 8)
        {
            int w = 0;
            for (int seed = 1; seed <= trials; seed++)
            {
                var lo = Meta.BuildLoadout(s);
                var b = new Battle(seed, lo.Lineup, Defs.Level(level), lo);
                var bot = new Bot(botSkill);
                while (b.Phase != Phase.Victory && b.Phase != Phase.Defeat && b.Time < 600)
                {
                    bot.Step(b, 1f / 30f);
                    b.Update(1f / 30f);
                    b.Events.Clear();
                }
                if (b.Phase == Phase.Victory) w++;
            }
            return w;
        }

        [Test]
        public void ExpectedGrowthClearsKeyLevelsButSkippingGrowthFails()
        {
            // 打印全段关卡梯度与胜率遥测，核验对标《永远的蔚蓝星球》的节奏闭环
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== BALANCE TELEMETRY ===");
            for (int lv = 1; lv <= 6; lv++)
                sb.AppendLine($"NewSave Stage {lv}: wins={Wins(lv, Meta.NewSave(0), 2, 10)}/10, StageHp={Defs.Level(lv).HpMul:F2}");
            foreach (var n in new[] { 1, 3, 5, 10, 15, 25, 40, 60, 80, 100 })
            {
                int wExp = Wins(n, Meta.ExpectedSave(n), 2, 8);
                int wLag = n >= 15 ? Wins(n, Meta.ExpectedSave(Math.Max(1, n - 8)), 2, 8) : -1;
                int wNoPerk = Wins(n, Meta.ExpectedSave(n), 1, 8);
                sb.AppendLine($"Stage {n,3}: HpMul={Defs.Level(n).HpMul,8:F2} | ExpWins={wExp}/8 | Lag8Wins={wLag}/8 | MergeOnlyNoPerk={wNoPerk}/8");
            }
            UnityEngine.Debug.Log(sb.ToString());

            foreach (var n in new[] { 5, 10, 15, 25, 40, 60, 80, 100 })
            {
                Assert.GreaterOrEqual(Wins(n, Meta.ExpectedSave(n)), 6, $"第{n}关按标准养成应稳过");
                if (n >= 15 && n <= 50)
                    Assert.LessOrEqual(Wins(n, Meta.ExpectedSave(n - 6)), 3, $"第{n}关中后期落后养成应受阻并引导换阵与扫荡提升");
                else if (n > 50)
                    Assert.LessOrEqual(Wins(n, Meta.ExpectedSave(n - 12)), 3, $"第{n}关后期落后一章养成应受阻并引导冲榜养成");
            }
        }

        [Test]
        public void NewSaveHitsEarlyMetaGateAndInterStageSlopeNeverPlateaus()
        {
            // 1. 关间难度斜率铁律：第1~5关每关至少涨13%，第6~15关至少涨9.5%，16~100关至少涨3.6%，101~200关至少涨1.8%，全200关严格单调递增绝无水关
            for (int n = 2; n <= Defs.LevelCount; n++)
            {
                float ratio = Defs.Level(n).HpMul / Defs.Level(n - 1).HpMul;
                float minRatio = n <= 5 ? 1.129f : n <= 15 ? 1.094f : n <= 100 ? 1.035f : 1.017f;
                Assert.GreaterOrEqual(ratio, minRatio, $"第{n}关相比第{n - 1}关难度涨幅不足 ({ratio:F3})");
            }

            // 2. 中轻度节奏铁律：纯1级白板前3关爽推建立正反馈，到第5关小首领才受阻（此时首轮十连与铜铁已备齐）
            var fresh = Meta.NewSave(0);
            Assert.GreaterOrEqual(Wins(1, fresh, 2, 10), 8, "新手第1关应丝滑稳过");
            Assert.GreaterOrEqual(Wins(2, fresh, 2, 10), 6, "前期中轻度爽推第2关不卡手");
            Assert.LessOrEqual(Wins(5, fresh, 2, 10), 2, "完全不搞局外养成的1级白板在第5关首领受阻，触发首次养成转化");
            Assert.GreaterOrEqual(Wins(5, Meta.ExpectedSave(5), 2, 10), 6, "完成前4关正常局外养成后可稳克第5关首领");
        }

        [Test]
        public void MonsterResistanceRedlinesAndCounterplayHold()
        {
            // P-8 数值红线：抗性封顶50%，严禁恶心锁流派，同时保留鲜明克制策略
            foreach (var e in Defs.Enemies)
            {
                Assert.LessOrEqual(e.PhysResist, 0.50f, $"{e.Name} 物理抗性不得超过50%红线");
                Assert.GreaterOrEqual(e.MagicWeak, 0f, e.Name);
                Assert.GreaterOrEqual(e.ArcherWeak, 0f, e.Name);
            }
            Assert.Greater(Defs.Enemy(EnemyKind.Shield).PhysResist, 0.15f, "盾兵具备物理减伤，体现法师/火药破盾策略");
            Assert.Greater(Defs.Enemy(EnemyKind.Armored).MagicWeak, 0.30f, "铁甲兵怕法术，体现元素克制");
            Assert.Greater(Defs.Enemy(EnemyKind.Hawk).ArcherWeak, 0.35f, "飞行怪被射手显著克制");
        }

        [Test]
        public void LevelChestsFollowWallAndOpenOnce()
        {
            var s = Meta.NewSave(0);
            var st = Defs.Level(5);
            s.Cleared = 4;
            var r = Meta.BattleRewards(s, st, true, 10, 0.6f, 0, new Rng(1));
            Assert.AreEqual(0, r.ChestBits, "宝箱不进结算");
            Assert.AreEqual(0, r.ChestItems.Count);
            int copper = s.Copper;
            Meta.Give(s, r);
            Meta.FinishMain(s, st, true, r);
            Assert.AreEqual(copper + r.Get(Cur.Copper), s.Copper);
            Assert.AreEqual(2, r.Get(Cur.Token), "第5关小首领首通奖励2张招募令");
            int tokBeforeDouble = s.Tokens, cuBeforeDouble = s.Copper;
            Meta.GiveDoubleBonus(s, r);
            Assert.AreEqual(tokBeforeDouble, s.Tokens, "首通双倍军饷不翻倍一次性招募令，杜绝滚雪球崩盘");
            Assert.AreEqual(cuBeforeDouble + r.Get(Cur.Copper), s.Copper, "首通双倍军饷正常翻倍铜钱");
            int pagesAfterFirst = s.Pages;
            Assert.AreEqual(0, pagesAfterFirst, "首通版面精简，天书残页归拢至银/金宝箱及扫荡产出");
            Assert.AreEqual(2, s.Stars[4]);
            Assert.IsTrue(Meta.CanOpenLevelChest(s, 5, 0));
            Assert.IsTrue(Meta.CanOpenLevelChest(s, 5, 1));
            Assert.IsFalse(Meta.CanOpenLevelChest(s, 5, 2));
            var opened = Meta.OpenLevelChest(s, 5, 1, new Rng(1));
            Assert.IsNotNull(opened);
            Assert.IsFalse(opened.Items.Any(i => i.Cur == Cur.AnyShard), "随机碎片打开时落到具体好汉");
            Assert.Greater(s.Pages, pagesAfterFirst);
            Assert.IsNull(Meta.OpenLevelChest(s, 5, 1, new Rng(2)));

            var full = Meta.BattleRewards(s, st, true, 10, 1f, 0, new Rng(2));
            Assert.AreEqual(0, full.ChestBits);
            Meta.Give(s, full);
            Meta.FinishMain(s, st, true, full);
            Assert.IsTrue(Meta.CanOpenLevelChest(s, 5, 2));
            Assert.IsNotNull(Meta.OpenLevelChest(s, 5, 0, new Rng(3)));
            Assert.IsNotNull(Meta.OpenLevelChest(s, 5, 2, new Rng(4)));
            Assert.AreEqual(0, Meta.LevelChestLeft(s, 5));
            Assert.Greater(s.Tomes, 0, "逢 5 的关满血箱给玄女天书");
            Assert.Greater(s.Meteor, 0);
            Assert.AreEqual(2, s.GearBoxes, "第5关小首领首通1箱 + 满血金箱1箱 = 2箱");
            Assert.IsTrue(Meta.CanSweep(s, 5));
            Assert.IsTrue(Meta.CanSweep(s, 4), "1星通关即解锁扫荡，不再强制绑死满血3箱");
            Assert.IsFalse(Meta.CanSweep(s, 6), "未通关关卡不可扫荡");
        }

        [Test]
        public void SweepSpendsStaminaAndGivesNoChests()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 3;
            s.Stamina = 80;
            int st0 = s.Stamina, cu = s.Copper;
            // 1星通关即可扫荡；对标《永远的蔚蓝星球》每日免费 3 次 + 看激励视频 7 次（每次+1）= 全天最多 10 次
            Assert.AreEqual(3, Meta.SweepFreeMax);
            Assert.AreEqual(7, Meta.AdSweepMax);
            Assert.AreEqual(Meta.SweepFreeMax, Meta.SweepLeft(s));
            Assert.AreEqual(Meta.AdSweepMax, Meta.AdSweepLeft(s));
            var r1 = Meta.Sweep(s, Defs.Level(3), new Rng(1));
            Assert.IsNotNull(r1);
            Assert.AreEqual(st0 - Meta.BattleStamina, s.Stamina);
            Assert.Greater(s.Copper, cu);
            Assert.Greater(r1.Get(Cur.Page), 0, "扫荡同步产出天书残页");
            Assert.Greater(r1.Get(Cur.Silk), 0, "扫荡同步产出锦缎");
            Assert.AreEqual(0, r1.ChestBits);
            Assert.IsNull(Meta.Sweep(s, Defs.Level(4), new Rng(1)));

            int c1 = r1.Get(Cur.Copper);
            int tokBefore = s.Tokens - r1.Get(Cur.Token);
            var r2 = Meta.Sweep(s, Defs.Level(3), new Rng(2));
            Assert.IsNotNull(r2);
            Assert.AreEqual(c1, r2.Get(Cur.Copper), "扫荡固定 1 倍常规军饷，双倍留给亲自手打结算");
            var r3 = Meta.Sweep(s, Defs.Level(3), new Rng(3));
            Assert.IsNotNull(r3);
            Assert.AreEqual(0, Meta.SweepLeft(s));
            Assert.IsNull(Meta.Sweep(s, Defs.Level(3), new Rng(4)), "免费 3 次用完后未看视频不可继续扫荡");

            Meta.RollDay(s, s.Day + 1);
            s.Stamina = 40;
            int beforeBatch = s.Copper;
            var batch = Meta.SweepBatch(s, Defs.Level(3), 3, new Rng(20));
            Assert.IsNotNull(batch);
            Assert.AreEqual(0, Meta.FreeSweepLeft(s), "进游戏一次领完当天 3 次免费扫荡");
            Assert.AreEqual(25, s.Stamina, "3 次免费扫荡共扣 15 体力");
            Assert.Greater(s.Copper, beforeBatch);
            Assert.IsNull(Meta.Sweep(s, Defs.Level(3), new Rng(21)));
            s.Stamina = 80;

            // 看 7 次视频每次 +1 次扫荡，全天合计最多 10 次；6连扫必触发至少 1 张招募令保底
            for (int k = 1; k <= Meta.AdSweepMax; k++)
            {
                Assert.IsTrue(Meta.GrantAdSweep(s), $"第 {k} 次看视频应成功加 1 次扫荡");
                Assert.AreEqual(1, Meta.SweepLeft(s));
                Assert.IsNotNull(Meta.Sweep(s, Defs.Level(3), new Rng(3 + k)));
                if (k == 3) Assert.GreaterOrEqual(s.Tokens - tokBefore, 1, "6连扫必出至少 1 张招募令保底");
            }
            Assert.IsFalse(Meta.GrantAdSweep(s), "每日看视频扫荡上限 7 次");
            Assert.IsNull(Meta.Sweep(s, Defs.Level(3), new Rng(11)), "全天 10 次扫荡上限用完后不可继续扫荡");

            Meta.RollDay(s, s.Day + 1);
            Assert.AreEqual(Meta.SweepFreeMax, Meta.SweepLeft(s), "跨天自动重置免费 3 次扫荡");
            Assert.AreEqual(Meta.AdSweepMax, Meta.AdSweepLeft(s), "跨天自动重置 7 次广告扫荡");
        }

        [Test]
        public void EarlyFullDimensionSupplyAndStaminaFreeSubmodesHold()
        {
            var s = Meta.NewSave(0);
            var rng = new Rng(20261130);
            // 模拟新玩家正常通关前 4 关并开启前两档宝箱（无需苛求全满血三星）
            for (int lv = 1; lv <= 4; lv++)
            {
                var st = Defs.Level(lv);
                var r = Meta.BattleRewards(s, st, true, st.Waves, 0.75f, 0, rng);
                Meta.Give(s, r);
                Meta.FinishMain(s, st, true, r);
                Meta.OpenLevelChest(s, lv, 0, rng);
                Meta.OpenLevelChest(s, lv, 1, rng);
            }
            Assert.AreEqual(1, Defs.Level(2).No > 0 ? Meta.BattleRewards(Meta.NewSave(0), Defs.Level(2), true, 10, 1f, 0, new Rng(7)).Get(Cur.Token) : 0, "普通关首通标准1张招募令");
            Assert.GreaterOrEqual(s.Tokens, 15, "前期宝箱大方投放招募令：打第5关首领前已稳拿15张（开档5 + 前4关4 + 木箱4 + 银箱2）爽抽起飞");
            Assert.GreaterOrEqual(s.Iron, 100, "前4关精铁供给充足支撑全套强化");
            Assert.GreaterOrEqual(s.Hammers, 7, "前4关投放充足寻宝锤填满兽魂孔");
            Assert.GreaterOrEqual(s.GearBoxes, 2, "半血银箱已投放神兵装备箱，无需满血三星");

            // 校场演武与生辰纲一键速刷均不消耗体力
            s.Cleared = 10;
            int stam = s.Stamina;
            var dr = Meta.SweepDaily(s, 1, rng);
            Assert.IsNotNull(dr);
            Assert.AreEqual(stam, s.Stamina, "校场速战不消耗体力");
            Assert.AreEqual(3, dr.Get(Cur.Token));
            Assert.AreEqual(1, dr.Get(Cur.Hammer));

            var er = Meta.SweepEscort(s, rng);
            Assert.IsNotNull(er);
            Assert.AreEqual(stam, s.Stamina, "生辰纲一键扫荡不消耗体力");
            Assert.Greater(er.Get(Cur.Copper), 3000);
            Assert.Greater(er.Get(Cur.Iron), 5);
            Assert.Greater(er.Get(Cur.Silk), 200);
        }

        [Test]
        public void TomeAndPagesBoostLordSkill()
        {
            var s = Meta.ExpectedSave(10);
            var lo0 = Meta.BuildLoadout(s);
            s.Pages = 1000;
            s.Copper = 100000;
            s.Tomes = 100;
            Assert.IsTrue(Meta.LearnPage(s));
            for (int i = 0; i < Meta.TomeNodes.Length; i++) Assert.IsTrue(Meta.LearnTome(s));
            Assert.IsFalse(Meta.LearnTome(s));
            var lo = Meta.BuildLoadout(s);
            Assert.Greater(lo.LordPct, lo0.LordPct);
            Assert.Greater(lo.DmgMul, 1f);
            Assert.AreEqual(3, lo.LordHits);
            Assert.Greater(lo.LordStun, 0f);
            Assert.Less(lo.LordCd, lo0.LordCd);
            Assert.Greater(Meta.TeamPower(s), Meta.TeamPower(Meta.ExpectedSave(10)));

            var b = new Battle(5, lo.Lineup, Defs.Level(10), lo);
            var e = new Enemy { Id = 900, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e7f, MaxHp = 1e7f, Pos = new V2(0, Layout.StopY) };
            b.Enemies.Add(e);
            b.LordT = 0.01f;
            for (int i = 0; i < 90; i++) { b.Update(1f / 30f); b.Events.Clear(); }
            Assert.AreEqual(1, b.LordCasts);
            Assert.Greater(b.LordDamage, b.LordPower * 2.5f, "三连斩打三次");
        }

        [Test]
        public void FlagRerollKeepsLockedAffixAndAppliesStats()
        {
            // 2.0 披风（天罡战氅）洗炼即升阶 + 锁定词条 + 罡风护主技
            var s = Meta.NewSave(0);
            s.Copper = 1000000;
            s.Silk = 100000;
            int tier0 = Meta.CloakTier(s);
            for (int i = 0; i < 15; i++) Assert.IsTrue(Meta.WashCloak(s, new Rng(10 + i)));
            Assert.Greater(Meta.CloakTier(s), tier0, "洗炼消耗锦缎自动升阶披风");
            Assert.GreaterOrEqual(Meta.CloakSlots(Meta.CloakTier(s)), 3);
            int keep = s.CloakAffix[0];
            Meta.ToggleCloakLock(s, 0);
            int silk = s.Silk, cost = Meta.CloakWashCost(s);
            Assert.AreEqual(Meta.CloakWashCosts[1], cost);
            for (int i = 0; i < 10; i++) Assert.IsTrue(Meta.WashCloak(s, new Rng(100 + i)));
            Assert.AreEqual(keep, s.CloakAffix[0], "锁定词条洗炼后必须保留");
            Assert.AreEqual(silk - 10 * cost, s.Silk);
            int expBeforeSkill = s.CloakExp;
            Assert.IsTrue(Meta.UpgradeCloakSkill(s));
            Assert.AreEqual(expBeforeSkill, s.CloakExp, "升级披风特技不增加洗炼经验");
            var lo = Meta.BuildLoadout(s);
            Assert.Greater(lo.WallMul, 1f + Meta.CloakTierWall(Meta.CloakTier(s)) - 1e-4f);
            Assert.Greater(lo.FlagStun, 0f);
            Assert.Greater(lo.CloakShieldPct, 0f);
        }

        [Test]
        public void FlagRallyStunsFieldOnceWhenWallHalves()
        {
            var lo = Loadout.Plain(new[] { HeroId.HuaRong, HeroId.LingZhen, HeroId.GongSun, HeroId.WuSong });
            lo.FlagStun = 3f;
            var b = new Battle(7, lo.Lineup, Defs.Level(3), lo);
            var e = new Enemy { Id = 900, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e7f, MaxHp = 1e7f, Pos = new V2(0, 3f) };
            b.Enemies.Add(e);
            b.Wall = b.WallMax * 0.52f;
            var shot = new Shot { Id = 1, Kind = ShotKind.Bolt, From = new V2(0, 3), To = new V2(0, Layout.WallRowY), Dur = 0.01f, Damage = b.WallMax * 0.05f };
            b.Shots.Add(shot);
            for (int i = 0; i < 3; i++) b.Update(1f / 30f);
            Assert.IsTrue(b.Rallied);
            Assert.IsTrue(b.Events.Any(x => x.Type == Ev.Rally));
            Assert.Greater(e.Stun, 2f);
        }

        [Test]
        public void GearBoxUpgradesOrMeltsAndBoostsEquip()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 25;
            s.EquipLv[0] = 10;
            float atk0 = Meta.BuildLoadout(s).Atk;
            s.GearBoxes = 40;
            int got = 0;
            for (int i = 0; i < 40; i++)
            {
                var d = Meta.OpenGearBox(s, new Rng(i * 31 + 7)).Value;
                Assert.IsNotNull(d.Item);
                Assert.GreaterOrEqual(d.Quality, 2, "装备箱必出稀有及以上实体神兵");
                if (d.Upgraded && d.Slot == 0) Meta.EquipItem(s, d.Item.Id);
                got++;
            }
            Assert.AreEqual(40, got);
            Assert.IsNull(Meta.OpenGearBox(s, new Rng(1)));
            Assert.Greater(s.EquipBag.Count, 6);
            var w = Meta.GetEquipped(s, 0);
            Assert.IsNotNull(w);
            if (w.Quality > 0 || w.Tier > 1) Assert.Greater(Meta.BuildLoadout(s).Atk, atk0);
        }

        [Test]
        public void MealsClaimByHourOncePerDay()
        {
            var s = Meta.NewSave(0);
            s.Day = 5;
            Assert.AreEqual(0, Meta.MealsReady(s, 5));
            Assert.AreEqual(2, Meta.MealsReady(s, 13));
            int st = s.Stamina;
            Assert.AreEqual(2 * Meta.MealStamina, Meta.EatMeals(s, 13));
            Assert.AreEqual(st + 2 * Meta.MealStamina, s.Stamina);
            Assert.AreEqual(0, Meta.MealsReady(s, 13));
            Assert.AreEqual(2, Meta.MealsReady(s, 22));
            Meta.RollDay(s, 6);
            Assert.AreEqual(4, Meta.MealsReady(s, 23));
        }

        [Test]
        public void OldSaveGetsNewArrays()
        {
            // 兼容 24 槽旧存档 -> 30 槽（6x5 多宝孔），旧 EquipQ -> 6 件实体装备
            var oldTotemEq = new int[24];
            oldTotemEq[0] = 11;
            oldTotemEq[4] = 22;
            var s = new SaveData { LevelChest = null, FlagAffix = null, EquipQ = new[] { 2, 1, 0, 3, 0, 0 }, Totems = null, TotemEquipped = oldTotemEq };
            Meta.Normalize(s);
            Assert.AreEqual(Defs.LevelCount, s.LevelChest.Length);
            Assert.AreEqual(Meta.FlagSlotsMax, s.FlagAffix.Length);
            Assert.AreEqual(Meta.Equips.Length, s.EquipQ.Length);
            Assert.AreEqual(Meta.TotemTotalSockets, s.TotemEquipped.Length);
            Assert.AreEqual(11, s.TotemEquipped[0], "第 0 部位旧第 0 槽图腾应保留");
            Assert.AreEqual(22, s.TotemEquipped[Meta.TotemSocketsPerSlot], "第 1 部位旧第 0 槽图腾应迁移至 slot*5");
            Assert.IsNotNull(s.Totems);
            Assert.IsNotNull(s.EquipBag);
            Assert.AreEqual(6, s.EquipBag.Count);
            for (int slot = 0; slot < 6; slot++) Assert.IsNotNull(Meta.GetEquipped(s, slot));
            Assert.AreEqual(3, Meta.GetEquipped(s, 0).Quality, "旧史诗(2)迁移为新史诗(3)");
            Assert.AreEqual(4, Meta.GetEquipped(s, 3).Quality, "旧传说(3)迁移为新传说(4)");
        }

        [Test]
        public void TotemsInlayRefineMergeAndWishRecruitBoostPower()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 20;
            s.RefineStones = 10;
            s.Hammers = 12;
            s.Silk = 2000;
            s.Copper = 50000;
            int pw0 = Meta.TeamPower(s);

            var pulls = Meta.PullTotems(s, 10, new Rng(77));
            Assert.AreEqual(10, pulls.Count);
            Assert.IsTrue(pulls.Any(t => t.Rarity >= 2), "十连寻宝必出史诗及以上图腾");

            var epic = s.Totems.First(t => t.Rarity >= 2);
            int oldKind = epic.Kind;
            Assert.IsTrue(Meta.RefineTotem(s, epic.Id, new Rng(88)));
            Assert.AreNotEqual(oldKind, epic.Kind, "洗炼必换新词条");
            Assert.IsTrue(Meta.ToggleInlayTotem(s, epic.Id));
            Assert.IsTrue(Meta.IsTotemEquipped(s, epic.Id));
            Assert.IsTrue(Meta.WashCloak(s, new Rng(123)));
            Assert.IsTrue(Meta.UpgradeCloakSkill(s));
            Assert.Greater(Meta.TeamPower(s), pw0, "镶嵌图腾与洗炼升阶战氅提升全队战力");

            // 三合一合成
            var rng = new Rng(99);
            for (int i = 0; i < 3; i++) Meta.RollTotem(s, 1, rng, 0);
            var merged = Meta.MergeAllTotems(s, rng);
            Assert.GreaterOrEqual(merged.Count, 1);
            Assert.GreaterOrEqual(merged[0].Rarity, 2);

            // 心愿单 50% UP 验证
            Meta.SetWish(s, HeroId.HuaRong);
            int hits = 0, epics = 0;
            for (int i = 0; i < 40; i++)
                foreach (var p in Meta.Recruit(s, 10, new Rng(500 + i)))
                    if (Defs.Hero(p.Hero).Rarity == 3)
                    {
                        epics++;
                        if (p.Hero == HeroId.HuaRong) hits++;
                    }
            Assert.Greater(hits, epics * 0.35f, "心愿好汉显著提高同品质命中率");
        }

        [Test]
        public void SubsetFontsCoverAllCodeCharacters()
        {
            var heavy = UnityEngine.Resources.Load<UnityEngine.Font>("Fonts/Heavy");
            var bold = UnityEngine.Resources.Load<UnityEngine.Font>("Fonts/Bold");
            Assert.IsNotNull(heavy, "缺 Fonts/Heavy");
            Assert.IsNotNull(bold, "缺 Fonts/Bold");

            var missing = new System.Collections.Generic.HashSet<char>();
            string scriptsDir = System.IO.Path.Combine(UnityEngine.Application.dataPath, "Scripts");
            foreach (var file in System.IO.Directory.GetFiles(scriptsDir, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string txt = System.IO.File.ReadAllText(file);
                foreach (char c in txt)
                {
                    if (c <= 0x7E || char.IsWhiteSpace(c) || char.IsSurrogate(c)) continue;
                    if (!heavy.HasCharacter(c) || !bold.HasCharacter(c)) missing.Add(c);
                }
            }
            Assert.AreEqual(0, missing.Count, "子集字体缺字（需运行 python3 tools/build_font.py）：" + new string(missing.ToArray()));
        }

        [Test]
        public void TavernHalfPriceShardsFirstOrangePityAndFreeResetWork()
        {
            var s = Meta.NewSave(0);
            s.Cleared = Meta.OrangeOpen;
            // 首张传说享受 15 抽新手破冰保底
            bool gotOrange = false;
            for (int i = 0; i < Meta.FirstOrangePity; i++)
                if (Meta.Recruit(s, 1, new Rng(300 + i)).Any(p => Defs.Hero(p.Hero).Rarity == 4)) gotOrange = true;
            Assert.IsTrue(gotOrange, "第6关开放传说池后15抽内必破冰首张传说");
            Assert.AreEqual(Meta.FirstOrangePity * Meta.CreditsPerPull, Meta.RecruitCredits(s));

            // 酒馆半价兑换已拥有好汉碎片
            var starter = Meta.Starters[0];
            int sh0 = s.Shards[(int)starter];
            int halfPrice = Meta.BaseShardCreditPrice(Defs.Hero(starter).Rarity) / 2;
            Assert.AreEqual(halfPrice, Meta.NextShardCreditPrice(s, starter));
            Assert.IsTrue(Meta.BuyHeroShardWithCredits(s, starter, 5));
            Assert.AreEqual(sh0 + 5, s.Shards[(int)starter]);
            Assert.AreEqual(Meta.WeeklyHalfLimit - 5, Meta.HalfLeft(s, starter));

            // 免费无损传功重置：100% 退回铜钱与碎片
            s.Shards[(int)starter] += 30;
            s.Copper = 50000;
            int totalShards = s.Shards[(int)starter], totalCopper = s.Copper;
            Assert.IsTrue(Meta.LevelUp(s, starter));
            Assert.IsTrue(Meta.LevelUp(s, starter));
            Assert.AreEqual(3, s.HeroLv[(int)starter]);
            Assert.IsTrue(Meta.ResetHero(s, starter, out int rc, out int rs));
            Assert.AreEqual(1, s.HeroLv[(int)starter]);
            Assert.AreEqual(totalCopper, s.Copper, "铜钱 100% 全额退还");
            Assert.AreEqual(totalShards, s.Shards[(int)starter], "碎片 100% 全额退还");
            Assert.Greater(rc, 0);
            Assert.Greater(rs, 0);
        }

        [Test]
        public void PresetNameDefaultsToSchemeUntilRenamed()
        {
            var s = Meta.NewSave(0);
            Assert.AreEqual("方案1", Meta.PresetName(s, 0));
            Assert.AreEqual("方案2", Meta.PresetName(s, 1));
            Meta.SetPresetName(s, 1, "  夜战  ");
            Assert.AreEqual("夜战", Meta.PresetName(s, 1));
            Meta.SetPresetName(s, 1, "方案2");
            Assert.AreEqual("", s.PresetNames[1]);
            Assert.AreEqual("方案2", Meta.PresetName(s, 1));
            Meta.SetPresetName(s, 0, "一二三四五六七八");
            Assert.AreEqual("一二三四五六", Meta.PresetName(s, 0));
        }

        [Test]
        public void RankMilestonesHonorTitlesAndDailyResetWork()
        {
            var s = Meta.NewSave(0);
            Assert.AreEqual(0, Meta.RankRewardBadge(s));
            s.Cleared = 10;
            Assert.AreEqual(3, Meta.RankRewardBadge(s)); // 第 2、5、10 关三档可领
            int ingot0 = s.Ingots;
            var got1 = Meta.ClaimRankMilestone(s, 0);
            Assert.IsNotEmpty(got1);
            Assert.IsFalse(Meta.CanClaimRankMilestone(s, 0));
            Assert.AreEqual(2, Meta.RankRewardBadge(s));

            var gotRest = Meta.ClaimAllRankMilestones(s);
            Assert.IsNotEmpty(gotRest);
            Assert.AreEqual(0, Meta.RankRewardBadge(s));
            Assert.Greater(s.Ingots, ingot0 + 250);

            Assert.AreEqual(("护村总英雄", 1), Meta.HonorTitle(1, 95, 38000));
            Assert.AreEqual(("十里八乡战神", 2), Meta.HonorTitle(2, 85, 32000));
            Assert.AreEqual(("守村急先锋", 3), Meta.HonorTitle(3, 75, 26000));
            Assert.AreEqual(("地球硬核狠人", 1), Meta.HonorTitle(8, 82, 33000));
            Assert.AreEqual(200, Meta.RankMilestones[Meta.RankMilestones.Length - 1].Stage, "排行榜进度里程碑铺满200关");

            s.RankLikes = 3;
            Meta.RollDay(s, s.Day + 1);
            Assert.AreEqual(0, s.RankLikes, "跨天自动重置每日排行榜点赞奖励次数");
        }

        [Test]
        public void PowerMilestonesAndEscortScoreWork()
        {
            var s = Meta.NewSave(0);
            Assert.AreEqual(0, Meta.PowerRewardBadge(s), "新号初始战力不误触战力冲榜红点");
            Assert.AreEqual(0, Meta.EscortScore(s), "未打生辰纲时劫纲分为 0");

            // 升级开局好汉提升战力后可领战力里程碑，且独立于主线里程碑位掩码
            foreach (var h in Meta.Starters) s.HeroLv[(int)h] = 10;
            Assert.GreaterOrEqual(Meta.TeamPower(s), Meta.PowerMilestones[0].Power);
            int badge0 = Meta.PowerRewardBadge(s);
            Assert.GreaterOrEqual(badge0, 1);
            Assert.AreEqual(Meta.RankRewardBadge(s) + badge0, Meta.RankAllRewardBadge(s));

            int ingots0 = s.Ingots;
            var got = Meta.ClaimAllPowerMilestones(s);
            Assert.IsNotEmpty(got);
            Assert.AreEqual(0, Meta.PowerRewardBadge(s));
            Assert.Greater(s.Ingots, ingots0);
            Assert.AreEqual(0, s.RankClaimed, "战力冲榜位掩码不与主线冲榜冲突");

            s.BestEscortStage = 12;
            s.BestEscortPorters = 18;
            Assert.AreEqual(12018, Meta.EscortScore(s));
        }

        [Test]
        public void CodexGroupProgressAndMilestoneBoxRewardsWork()
        {
            var s = Meta.NewSave(0);
            Assert.AreEqual(0, Meta.CodexBadge(s));
            Assert.IsFalse(Meta.CanClaimCodexBox(s, 0));

            var minions = Defs.Enemies.Where(d => Meta.CodexGroupOf(d) == 0).Select(d => d.Kind).ToArray();
            int need = Meta.CodexBoxNeed(0);
            Meta.MarkSeen(s, minions.Take(need));
            Assert.AreEqual((need, minions.Length), Meta.CodexProgress(s, 0));
            Assert.IsTrue(Meta.CanClaimCodexBox(s, 0));
            Assert.AreEqual(need + 1, Meta.CodexGroupBadge(s, 0), "新解锁单卡红点 + 阶段宝箱红点");

            int ingots0 = s.Ingots, tokens0 = s.Tokens;
            var boxGot = Meta.ClaimCodexBox(s, 0);
            Assert.IsNotNull(boxGot);
            Assert.IsTrue(Meta.CodexBoxTaken(s, 0));
            Assert.IsFalse(Meta.CanClaimCodexBox(s, 0));
            Assert.Greater(s.Ingots, ingots0);
            Assert.Greater(s.Tokens, tokens0);
            Assert.AreEqual(need, Meta.CodexGroupBadge(s, 0));

            Assert.IsTrue(Meta.ClaimCodex(s, minions[0]));
            Assert.IsFalse(Meta.ClaimCodex(s, minions[0]));
            Assert.AreEqual(need - 1, Meta.CodexGroupBadge(s, 0));
        }

        [Test]
        public void AllSfxResourcesLoadCleanlyWithValidDuration()
        {
            string[] clips =
            {
                "array_seal", "arrow_blast", "arrow_hit", "arrow_pierce", "awaken", "axe", "axe_chop",
                "blade_hit", "blade_swing", "bow", "cannon_boom", "cannon_fire", "crit", "crossbow", "dart",
                "fire", "fire_beam", "fist", "fist_swing", "fuse_throw", "glaive_cleave", "gold_slam",
                "hammer", "horse", "ice_shatter", "jade_ping", "join", "kill_pop", "lasso", "lord_slash",
                "mace_cast", "magic_soft", "meteor_hit", "net_cast", "oil_jar", "poison_puff", "rank_up",
                "shield_block", "sig_trigger", "spear", "spear_thrust", "spell_cast", "spell_wind", "staff",
                "stone", "stun_bonk", "thunder_cast", "thunder_hit",
                "ui_card", "ui_close", "ui_coin", "ui_deny", "ui_drum", "ui_flip", "ui_forge", "ui_jackpot",
                "ui_levelup", "ui_open", "ui_reel", "ui_reel_stop", "ui_reveal", "ui_reward", "ui_slot_add",
                "ui_swap", "ui_tab", "ui_talent", "ui_tap", "ui_tick", "ui_unlock",
                "ult_arrow", "ult_cannon", "ult_drum", "ult_fire", "ult_heal", "ult_smash", "ult_thunder",
                "ult_water", "ult_whirl", "ult_wind", "warn_horn", "water", "whip",
            };
            foreach (var name in clips)
            {
                var clip = UnityEngine.Resources.Load<UnityEngine.AudioClip>("Sfx/" + name);
                Assert.IsNotNull(clip, $"缺失或导入失败音效: Resources/Sfx/{name}");
                Assert.Greater(clip.length, 0.03f, $"音效时长异常过短: {name} ({clip.length:F3}s)");
                Assert.LessOrEqual(clip.length, 1.50f, $"短音效时长超标: {name} ({clip.length:F3}s)");
            }
        }

        [Test]
        public void AllPerkCardDescriptionsAreConciseAndNeverWrapAwkwardly()
        {
            string[] banned = { "寨墙危急", "近墙再", "近墙触发", "且显化", "进化亮青" };
            var errors = new System.Collections.Generic.List<string>();
            foreach (var p in Defs.Perks)
            {
                var hd = Defs.Hero(p.Hero);
                foreach (int lv in new[] { 1, 20 })
                {
                    string desc = Defs.PerkDesc(p, lv);
                    if (string.IsNullOrWhiteSpace(desc)) { errors.Add($"{hd.Name}「{p.Name}」说明为空"); continue; }
                    foreach (var bad in banned)
                        if (desc.Contains(bad)) errors.Add($"{hd.Name}「{p.Name}」含晦涩/冗余词「{bad}」：{desc}");

                    string[] lines = desc.Split('\n');
                    int maxLines = (p.Ult || p.Finisher) ? 3 : 2;
                    if (lines.Length > maxLines)
                        errors.Add($"{hd.Name}「{p.Name}」行数超标({lines.Length}>{maxLines})：{desc}");

                    foreach (var line in lines)
                    {
                        float units = 0f;
                        foreach (char ch in line.Trim())
                        {
                            if (ch == ' ') units += 0.30f;
                            else if (ch < 128) units += 0.55f;
                            else units += 1.0f;
                        }
                        if (units > 9.8f)
                            errors.Add($"{hd.Name}「{p.Name}」(Lv.{lv}) 单行过长({units:F1}>9.8)：「{line}」");
                    }
                }
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void AdPlacementsDailyLimitsAndWelfareBonusResetCleanly()
        {
            var s = Meta.NewSave(0);
            Meta.RollDay(s, 10);

            // 每日福利：未领免费份时不可先领广告加赠；领完免费份后可领 1 次广告加赠，次日自动恢复
            Assert.IsTrue(Meta.CanWelfare(s, 10));
            Assert.IsFalse(Meta.CanAdWelfare(s, 10));
            Assert.IsNull(Meta.ClaimAdWelfare(s, 10));

            int tok0 = s.Tokens, sta0 = s.Stamina, cop0 = s.Copper;
            var w1 = Meta.ClaimWelfare(s, 10);
            Assert.IsNotNull(w1);
            Assert.IsFalse(Meta.CanWelfare(s, 10));
            Assert.IsTrue(Meta.CanAdWelfare(s, 10));

            var w2 = Meta.ClaimAdWelfare(s, 10);
            Assert.IsNotNull(w2);
            Assert.IsFalse(Meta.CanAdWelfare(s, 10));
            Assert.IsNull(Meta.ClaimAdWelfare(s, 10));
            Assert.AreEqual(tok0 + 2, s.Tokens);
            Assert.AreEqual(sta0 + 40, s.Stamina);
            Assert.Greater(s.Copper, cop0 + 1900);

            // 各项新增每日广告计数在跨天时完整清零
            s.AdTotem = Meta.AdTotemMax;
            s.AdGearBox = Meta.AdGearBoxMax;
            s.AdDailyTries = Meta.AdDailyTriesMax;
            s.AdEscortTries = Meta.AdEscortTriesMax;
            s.AdInterstitial = Meta.InterstitialDailyMax;

            Meta.RollDay(s, 11);
            Assert.AreEqual(0, s.AdTotem);
            Assert.AreEqual(0, s.AdGearBox);
            Assert.AreEqual(0, s.AdDailyTries);
            Assert.AreEqual(0, s.AdEscortTries);
            Assert.AreEqual(0, s.AdInterstitial);
            Assert.IsTrue(Meta.CanWelfare(s, 11));
            Assert.IsFalse(Meta.CanAdWelfare(s, 11));
        }

        [Test]
        public void GameClubCumulativeAndDailyOfficialTasksHold()
        {
            var s = Meta.NewSave(0);
            Meta.RollDay(s, 20);

            // 初始仅开放：加入游戏圈(0)、累计点赞1次(1)、累计评论1次(2)；后续档位与今日日常均需前置解锁
            Assert.IsTrue(Meta.ClubTaskUnlocked(s, 0));
            Assert.IsTrue(Meta.ClubTaskUnlocked(s, 1));
            Assert.IsTrue(Meta.ClubTaskUnlocked(s, 2));
            Assert.IsFalse(Meta.ClubTaskUnlocked(s, 3));
            Assert.IsFalse(Meta.ClubTaskUnlocked(s, 7));

            // 第 20 天：入圈 + 点赞 2 次 + 评论 3 次；重复同步相同今日计数绝不双倍累加
            Assert.IsTrue(Meta.SyncClubData(s, 20, true, 2, 3, 0));
            Assert.IsFalse(Meta.SyncClubData(s, 20, true, 2, 3, 0));
            Assert.AreEqual(2, s.ClubTotalLikes);
            Assert.AreEqual(3, s.ClubTotalComments);

            // 领取【加入游戏圈】发放 200 元宝 + 3 招募令 + 1 装备箱，并解锁每日日常任务
            int ing0 = s.Ingots, tok0 = s.Tokens, box0 = s.GearBoxes;
            Assert.IsFalse(Meta.CanClaimClubTask(s, 20, 7));
            Assert.IsNotNull(Meta.ClaimClubTask(s, 20, 0));
            Assert.AreEqual(ing0 + 200, s.Ingots);
            Assert.AreEqual(tok0 + 3, s.Tokens);
            Assert.AreEqual(box0 + 1, s.GearBoxes);

            Assert.IsTrue(Meta.ClubTaskUnlocked(s, 7));
            Assert.IsTrue(Meta.CanClaimClubTask(s, 20, 7));
            Assert.IsNotNull(Meta.ClaimClubTask(s, 20, 7));
            Assert.IsFalse(Meta.CanClaimClubTask(s, 20, 7));

            // 点赞链：未领 1 次前不能跳领 3 次；领完 1 次后解锁 3 次并保留 2/3 进度
            Assert.IsFalse(Meta.CanClaimClubTask(s, 20, 3));
            Assert.IsNotNull(Meta.ClaimClubTask(s, 20, 1));
            Assert.IsTrue(Meta.ClubTaskUnlocked(s, 3));
            Assert.AreEqual(2, Meta.ClubTaskValue(s, 20, 3));

            // 跨到第 21 天：今日计数与日常领取位重置，历史累计完整保留；再赞 3 次 + 评 2 次达成双 5 终极档
            Meta.RollDay(s, 21);
            Assert.AreEqual(0, s.ClubDayLikes);
            Assert.AreEqual(2, s.ClubTotalLikes);

            int tomes0 = s.Tomes, meteor0 = s.Meteor;
            Assert.IsTrue(Meta.SyncClubData(s, 21, true, 3, 2, 1));
            Assert.AreEqual(5, s.ClubTotalLikes);
            Assert.AreEqual(5, s.ClubTotalComments);
            Assert.IsTrue(Meta.CanClaimClubTask(s, 21, 7));
            Assert.IsTrue(Meta.CanClaimClubTask(s, 21, 9));

            Assert.IsNotNull(Meta.ClaimClubTask(s, 21, 3));
            Assert.IsNotNull(Meta.ClaimClubTask(s, 21, 4));
            Assert.IsNotNull(Meta.ClaimClubTask(s, 21, 2));
            Assert.IsNotNull(Meta.ClaimClubTask(s, 21, 5));
            Assert.IsNotNull(Meta.ClaimClubTask(s, 21, 6));

            Assert.AreEqual(meteor0 + 3, s.Meteor);
            Assert.AreEqual(tomes0 + 2, s.Tomes);
        }

        [Test]
        public void GameClubWxErrorClassificationSeparatesPrivacyAndScope()
        {
            // 1) MP 后台未声明游戏圈隐私指引（errno 112）绝不误判为 scope.gameClubData 拒权
            Assert.AreEqual(Meta.ClubWxErrKind.PrivacyNotDeclared,
                Meta.ClassifyClubWxError("getGameClubData:fail api scope is not declared in the privacy agreement (errno 112)"));
            Assert.AreEqual(Meta.ClubWxErrKind.PrivacyNotDeclared,
                Meta.ClassifyClubWxError("getGameClubData:fail no privacy api permission"));

            // 2) 用户未点同意隐私弹窗（含 "authorized" 字样）绝不误判为 ScopeDenied
            Assert.AreEqual(Meta.ClubWxErrKind.PrivacyNotAgreed,
                Meta.ClassifyClubWxError("getGameClubData:fail privacy permission is not authorized (errno 104)"));

            // 3) scope.gameClubData 拒权准确引导 OpenSetting
            Assert.AreEqual(Meta.ClubWxErrKind.ScopeDenied,
                Meta.ClassifyClubWxError("getGameClubData:fail auth deny"));
            Assert.AreEqual(Meta.ClubWxErrKind.ScopeDenied,
                Meta.ClassifyClubWxError("authorize:fail auth denied"));

            // 4) 其他错误保留简短诊断原文
            Assert.AreEqual(Meta.ClubWxErrKind.Other,
                Meta.ClassifyClubWxError("getGameClubData:fail network timeout"));
            StringAssert.Contains("network timeout",
                Meta.FormatClubWxUserError(Meta.ClubWxErrKind.Other, "getGameClubData:fail network timeout"));
        }

        [Test]
        public void EntityEquipDropPityMeltWashAndIaaAllHold()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 55; // 开启绝世红装与高阶
            var rng = new Rng(20261201);

            // 1. 保底机制：连续掉落 12 件必至少 1 件史诗+；45 件必至少 1 件传说+
            int purpleOrUp = 0, goldOrUp = 0;
            for (int i = 0; i < 45; i++)
            {
                var eq = Meta.DropEquip(s, 55, 0, rng);
                if (eq.Quality >= 3) purpleOrUp++;
                if (eq.Quality >= 4) goldOrUp++;
            }
            Assert.GreaterOrEqual(purpleOrUp, 3, "12 抽史诗保底生效");
            Assert.GreaterOrEqual(goldOrUp, 1, "45 抽传说保底生效");

            // 2. 熔炼与 IAA 烈火双倍熔炼
            var cand = Meta.RecommendMeltIds(s);
            Assert.GreaterOrEqual(cand.Count, 3);
            var take3 = cand.Take(3).ToList();
            int baseStones = 0, baseIron = 0;
            foreach (int id in take3)
            {
                Meta.MeltPreview(Meta.FindEquip(s, id), out int st, out int ir);
                baseStones += st;
                baseIron += ir;
            }
            Assert.IsTrue(Meta.CanAdMeltDouble(s, take3.Count));
            int fs0 = s.ForgeStones, ir0 = s.Iron;
            int meltedCnt = Meta.MeltEquips(s, take3, true, out int gotStones, out int gotIron);
            Assert.AreEqual(3, meltedCnt);
            Assert.AreEqual(baseStones * 2, gotStones);
            Assert.GreaterOrEqual(gotIron, baseIron);
            Assert.AreEqual(fs0 + gotStones, s.ForgeStones);
            Assert.AreEqual(ir0 + gotIron, s.Iron);
            Assert.AreEqual(1, s.AdMeltDouble);

            // 3. 实体装备洗炼 + 锁词条 + IAA 神匠三选一洗炼（免炼器石且传说+第一案保底特效）
            var goldEq = s.EquipBag.First(x => x.Quality >= 4);
            s.ForgeStones = 200;
            int cost0 = Meta.EquipWashCost(goldEq);
            Assert.Greater(cost0, 0);
            Assert.IsTrue(Meta.WashEquip(s, goldEq.Id, rng));
            Assert.AreEqual(200 - cost0, s.ForgeStones);

            Assert.IsTrue(Meta.ToggleAffixLock(s, goldEq.Id, 0));
            int lockedKind = goldEq.AffixKind[0];
            int lockedRank = goldEq.AffixRank[0];
            Assert.Greater(Meta.EquipWashCost(goldEq), cost0, "锁 1 条词条应增加炼器石消耗");
            int fsBeforeSmith = s.ForgeStones;
            var opts = Meta.RollSmithWashOptions(s, goldEq.Id, rng);
            Assert.AreEqual(3, opts.Count);
            Assert.AreEqual(fsBeforeSmith, s.ForgeStones, "神匠三选一洗炼不消耗炼器石");
            Assert.AreEqual(1, s.AdSmithWash);
            Assert.AreEqual(lockedKind, opts[0].Kinds[0], "锁定的词条保持不变");
            Assert.AreEqual(lockedRank, opts[0].Ranks[0]);
            Assert.IsTrue(opts[0].HasSpecial, "传说+第一方案必带特效词条");
            Assert.IsTrue(Meta.ApplySmithWashOption(s, goldEq.Id, opts[0]));
            Assert.AreEqual(opts[0].Kinds[0], goldEq.AffixKind[0]);

            // 4. IAA 天火淬炼（紫->金 / 金->红，每件限 1 次，每日限 2 次）
            var purpleEq = s.EquipBag.FirstOrDefault(x => x.Quality == 3 && !x.Tempered);
            if (purpleEq == null) { purpleEq = Meta.DropEquip(s, 55, 2, rng); purpleEq.Quality = 3; }
            Assert.IsTrue(Meta.CanAdTemper(s, purpleEq));
            Assert.IsTrue(Meta.TemperEquip(s, purpleEq.Id, rng));
            Assert.AreEqual(4, purpleEq.Quality, "天火淬炼将史诗紫升为传说金");
            Assert.IsTrue(purpleEq.Tempered);
            Assert.IsTrue(Meta.EquipHasSpecial(purpleEq), "淬炼至传说必带特效词条");
            Assert.IsFalse(Meta.CanAdTemper(s, purpleEq), "单件装备终身只能天火淬炼 1 次");

            // 5. IAA 汤隆定向打铁（自选部位必出紫+最高品阶）
            var crafted = Meta.SmithCraftEquip(s, 4, rng);
            Assert.IsNotNull(crafted);
            Assert.AreEqual(4, crafted.Slot);
            Assert.AreEqual(Meta.EquipTierOfStage(s.Cleared), crafted.Tier);
            Assert.GreaterOrEqual(crafted.Quality, 3);
            Assert.AreEqual(1, s.AdSmithCraft);
        }

        [Test]
        public void ExtraTotemSocketAndPresetsAndBattleAffixesWork()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 30;
            // 造一件带【多宝孔】的青玉佩（slot=4）
            var jade = new EquipData
            {
                Id = s.NextEquipId++,
                Slot = 4,
                Tier = 4,
                Quality = 4,
                AffixKind = new[] { Meta.AffixExtraTotem, Meta.AffixStartCoins },
                AffixRank = new[] { 3, 3 },
            };
            s.EquipBag.Add(jade);
            Assert.AreEqual(4, Meta.TotemSocketCountForSlot(s, 4));
            Assert.IsTrue(Meta.EquipItem(s, jade.Id));
            Assert.AreEqual(5, Meta.TotemSocketCountForSlot(s, 4), "穿戴多宝孔玉佩后解锁第 5 兽魂槽");
            Assert.IsTrue(Meta.TotemSocketOpen(s, 4, 4));

            // 往青玉佩 5 个槽全部镶嵌图腾
            var rng = new Rng(777);
            for (int k = 0; k < 5; k++)
            {
                var td = Meta.RollTotem(s, 2, rng, 4);
                Assert.IsTrue(Meta.ToggleInlayTotem(s, td.Id));
            }
            Assert.Greater(s.TotemEquipped[4 * Meta.TotemSocketsPerSlot + 4], 0, "第 5 槽已镶嵌图腾");

            // 切换到方案 2 再切回方案 1，验证 3 套装备+图腾方案独立保存
            Meta.SwitchEquipPreset(s, 1);
            Assert.AreEqual(1, s.EquipPreset);
            Meta.SwitchEquipPreset(s, 0);
            Assert.AreEqual(jade.Id, s.EquipEquipped[4]);
            Assert.Greater(s.TotemEquipped[4 * Meta.TotemSocketsPerSlot + 4], 0);

            // 换回普通无多宝孔玉佩时，第 5 槽图腾自动安全退回背包不丢失
            var normalJade = s.EquipBag.First(x => x.Slot == 4 && x.Id != jade.Id);
            Assert.IsTrue(Meta.EquipItem(s, normalJade.Id));
            Assert.AreEqual(4, Meta.TotemSocketCountForSlot(s, 4));
            Assert.AreEqual(0, s.TotemEquipped[4 * Meta.TotemSocketsPerSlot + 4]);

            // 战斗词条验证：寨墙护盾先吸收伤害 + 神兵试穿生效
            var shieldArmor = new EquipData
            {
                Id = s.NextEquipId++,
                Slot = 2,
                Tier = 4,
                Quality = 4,
                AffixKind = new[] { Meta.AffixWallShield, Meta.AffixMainDmg },
                AffixRank = new[] { 3, 3 },
            };
            s.EquipBag.Add(shieldArmor);
            Assert.IsTrue(Meta.EquipItem(s, shieldArmor.Id));
            var loNormal = Meta.BuildLoadout(s, null, false);
            var loTrial = Meta.BuildLoadout(s, null, true);
            Assert.Greater(loNormal.WallShieldPct, 0.1f);
            Assert.Greater(loNormal.MainStageDmg, 0.1f);
            Assert.Greater(loTrial.StartCoins, loNormal.StartCoins);
            Assert.Greater(loTrial.WallShieldPct, loNormal.WallShieldPct);
            Assert.Greater(loTrial.Atk, loNormal.Atk, "神兵试穿临时+1阶提升攻击力");

            var b = new Battle(12345, loNormal.Lineup, Defs.Level(5), loNormal);
            Assert.Greater(b.WallShield, 10f);
            float wallBefore = b.Wall;
            float shieldBefore = b.WallShield;
            // 不上阵任何好汉让首波官军撞寨墙，验证护盾优先吸收伤害
            for (int t = 0; t < 400 && b.WallShield == shieldBefore; t++) b.Update(0.1f);
            Assert.Less(b.WallShield, shieldBefore, "寨墙护盾应先吸收官军伤害");
            Assert.AreEqual(wallBefore, b.Wall, 0.01f, "护盾未破前寨墙本血不掉");
        }

        [Test]
        public void BetterTotemThanEquippedShowsAsUpgrade()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 20;
            var weak = Meta.RollTotem(s, 1, new Rng(1), 0);
            var strong = Meta.RollTotem(s, 3, new Rng(2), 0);
            Assert.IsTrue(Meta.TotemStrengthensEquip(s, weak), "空孔时任意未镶嵌图腾都能加攻");
            Assert.IsTrue(Meta.ToggleInlayTotem(s, weak.Id));
            Assert.IsFalse(Meta.TotemStrengthensEquip(s, weak), "已经镶上的不再标升级");
            Assert.IsTrue(Meta.TotemStrengthensEquip(s, strong), "孔未满时更强的图腾仍是升级");
            for (int k = 0; k < 4; k++)
            {
                var fill = Meta.RollTotem(s, 1, new Rng(10 + k), 0);
                Meta.ToggleInlayTotem(s, fill.Id);
            }
            Assert.IsTrue(Meta.TotemStrengthensEquip(s, strong), "孔满后高于最弱镶嵌的图腾算升级");
            var same = Meta.RollTotem(s, 1, new Rng(9), 0);
            Assert.IsFalse(Meta.TotemStrengthensEquip(s, same), "不高于当前最弱镶嵌时不标绿箭头");
            Assert.IsTrue(Meta.HasAnyBetterTotem(s));
        }

        [Test]
        public void LordV2_BuildLoadoutOrderBugsFixed()
        {
            var s = Meta.ExpectedSave(20);
            var lo0 = Meta.BuildLoadout(s);
            // 1) 给龙泉剑加「疾风号令（替天行道冷却 -9%）」与「连珠快手（全军攻速 +4.5%）」
            var sw = Meta.GetEquipped(s, 0);
            sw.AffixKind = new[] { Meta.AffixUltCd, Meta.AffixSpeed };
            sw.AffixRank = new[] { 3, 3 };
            var lo1 = Meta.BuildLoadout(s);
            Assert.Less(lo1.LordCd, lo0.LordCd * 0.92f, "疾风号令词条必须真正缩短替天行道冷却 LordCd");
            Assert.Greater(lo1.LordMul, lo0.LordMul * 1.02f, "LordMul 必须吃满装备攻速与职业突破加成");
        }

        [Test]
        public void LordV2_EquipSixSlotsCurveBalancedAndNoEarlyCap()
        {
            // 明光铠(2) & 盘龙角(5) 在 20→60 级仍有显著递增，不再早期撞天花板
            float arm20 = Meta.EquipValueByTier(2, 20, 4, 4);
            float arm60 = Meta.EquipValueByTier(2, 60, 10, 5);
            Assert.Greater(arm60, arm20 + 0.08f, "明光铠 20→60 级仍应保持稳定收益");
            Assert.LessOrEqual(arm60, 0.45f);

            float horn20 = Meta.EquipValueByTier(5, 20, 4, 4);
            float horn60 = Meta.EquipValueByTier(5, 60, 10, 5);
            Assert.Greater(horn60, horn20 + 0.07f, "盘龙角 20→60 级仍应保持稳定收益");
            Assert.LessOrEqual(horn60, 0.40f);

            // 踏云靴(3) 60 级绝世红装控制在合理区间（60%~85%），绝不再出现 +322% 鬼畜攻速
            float boots60 = Meta.EquipValueByTier(3, 60, 10, 5);
            Assert.That(boots60, Is.InRange(0.55f, 0.85f), "踏云靴满级攻速应在 55%~85% 之间");

            // 龙泉剑(0) 60/120 级红装攻击力分别高于对应阶段满级剑诀，稳坐第一核心
            float sword60 = Meta.EquipValueByTier(0, 60, 10, 5);
            Assert.Greater(sword60, Meta.PageAtk(100), "百关满级红龙泉剑攻击应高于百级剑诀修为");
            float sword120 = Meta.EquipValueByTier(0, 120, 20, 5);
            Assert.Greater(sword120, Meta.PageAtk(Meta.PageMax), "二百关满级红龙泉剑攻击应高于满级剑诀修为");
        }

        [Test]
        public void LordV2_WeaponSkinsAndEightTomeNodesWorkInBattle()
        {
            var s = Meta.ExpectedSave(61);
            s.Tomes = 100;
            while (s.TomeNodes < Meta.TomeNodes.Length) Assert.IsTrue(Meta.LearnTome(s));
            Assert.AreEqual(8, s.TomeNodes);
            float atkBefore = Meta.BuildLoadout(s).Atk;
            Assert.IsTrue(Meta.UnlockWeaponSkin(s, 1)); // 玄冰寒霜（通关60免费）
            Assert.IsTrue(Meta.UnlockWeaponSkin(s, 2)); // 赤焰龙渊
            Assert.IsTrue(Meta.UnlockWeaponSkin(s, 3)); // 紫电惊雷
            Assert.AreEqual(atkBefore + 20 + 35 + 50, Meta.BuildLoadout(s).Atk, 0.01f, "所有武器幻化收集攻击应永久累加");

            // 验证玄冰寒霜 + 天书破军/天罡在战斗中真实生效
            Assert.IsTrue(Meta.EquipWeaponSkin(s, 1));
            var lo = Meta.BuildLoadout(s);
            Assert.AreEqual(1, lo.WeaponSkin);
            Assert.Greater(lo.LordWideMul, 1.3f);
            Assert.Greater(lo.LordArmorBreak, 0.1f);
            Assert.IsTrue(lo.LordThirdCrit);

            var b = new Battle(11, lo.Lineup, Defs.Level(20), lo);
            var e = new Enemy { Id = 910, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e8f, MaxHp = 1e8f, Pos = new V2(0, Layout.StopY + 1f) };
            b.Enemies.Add(e);
            b.LordT = 0.01f;
            for (int i = 0; i < 60; i++) { b.Update(1f / 30f); b.Events.Clear(); }
            Assert.AreEqual(1, b.LordCasts);
            Assert.AreEqual(1, b.LordCastStacks, "天书8阶天罡每次挥剑叠加全军终伤层数");
            Assert.Greater(e.SlowT, 0f, "玄冰寒霜命中应附加减速");
            Assert.Greater(e.VulnT, 0f, "天书6阶破军命中应附加破甲易伤");

            // 验证赤焰龙渊灼烧
            Assert.IsTrue(Meta.EquipWeaponSkin(s, 2));
            var b2 = new Battle(12, lo.Lineup, Defs.Level(20), Meta.BuildLoadout(s));
            var e2 = new Enemy { Id = 911, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e8f, MaxHp = 1e8f, Pos = new V2(0, Layout.StopY + 1f) };
            b2.Enemies.Add(e2);
            b2.LordT = 0.01f;
            for (int i = 0; i < 60; i++) { b2.Update(1f / 30f); b2.Events.Clear(); }
            Assert.Greater(e2.BurnT, 0f, "赤焰龙渊命中应附加灼烧");
        }

        [Test]
        public void LordV2_CloakPresetSyncsWithEquipPreset()
        {
            var s = Meta.NewSave(0);
            s.Silk = 50000;
            for (int i = 0; i < 10; i++) Meta.WashCloak(s, new Rng(200 + i));
            // 方案 0 设为全主线增伤，方案 1 设为全暴伤
            s.CloakAffix[0] = 0 * Meta.CloakRarityCount + 4 + 1;
            s.CloakAffix[Meta.CloakSlotsMax + 0] = 1 * Meta.CloakRarityCount + 4 + 1;
            var lo0 = Meta.BuildLoadout(s);
            Assert.IsTrue(Meta.SwitchEquipPreset(s, 1));
            var lo1 = Meta.BuildLoadout(s);
            Assert.Greater(lo0.MainStageDmg, lo1.MainStageDmg, "方案 0 应有更高主线增伤");
            Assert.Greater(lo1.CritDmg, lo0.CritDmg, "切换至方案 1 后披风暴伤词条应同步生效");
        }

        [Test]
        public void LordV2_CastleDefenseSixMechsWorkInBattle()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 50;
            s.Meteor = 500;
            s.Copper = 5000000;
            Assert.AreEqual(3, Meta.OpenMechSlots(s));
            for (int m = 0; m < Meta.MechCount; m++)
                for (int k = 0; k < 5; k++) Assert.IsTrue(Meta.UpgradeMech(s, m));

            // 装配：杏黄大旗(0) + 轰天雷炮(1) + 吸星钩锁阵(5)
            s.MechSlot[0] = Meta.MechFlag + 1;
            s.MechSlot[1] = Meta.MechCannon + 1;
            s.MechSlot[2] = Meta.MechHook + 1;
            var lo = Meta.BuildLoadout(s);
            Assert.AreEqual(3, lo.MechIds.Length);

            var b = new Battle(33, lo.Lineup, Defs.Level(20), lo);
            var e = new Enemy { Id = 920, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e7f, MaxHp = 1e7f, Shield = 500f, Pos = new V2(2f, Layout.StopY + 5f) };
            b.Enemies.Add(e);
            b.MechCd[0] = b.MechCd[1] = b.MechCd[2] = 0f;
            float spdBefore = b.HeroSpeedMul(lo.Lineup[0]);
            Assert.IsTrue(b.CastMech(0), "杏黄大旗主动释放");
            Assert.Greater(b.HeroSpeedMul(lo.Lineup[0]), spdBefore * 1.25f, "杏黄大旗应显著提升全军攻速");
            Assert.IsTrue(b.CastMech(2), "吸星钩锁阵主动释放");
            Assert.AreEqual(0f, e.Shield, "吸星钩锁阵应清除敌军护盾");
            Assert.Greater(e.VulnT, 0f, "Lv.5 吸星钩锁阵应附加易伤");
            Assert.IsTrue(b.CastMech(1), "轰天雷炮主动释放");
            for (int i = 0; i < 60; i++) { b.Update(1f / 30f); b.Events.Clear(); }
            Assert.Greater(e.BurnT, 0f, "轰天雷炮应附带灼烧");

            // 装配自动机关：陷马拒马阵(2) + 连环铁壁盾(3) + 聚义战鼓(4)
            s.MechSlot[0] = Meta.MechTrap + 1;
            s.MechSlot[1] = Meta.MechShield + 1;
            s.MechSlot[2] = Meta.MechDrum + 1;
            var loAuto = Meta.BuildLoadout(s);
            Assert.Greater(loAuto.DmgMul, lo.DmgMul + 0.10f, "聚义战鼓应提供独立全局终伤光环");
            var bAuto = new Battle(34, loAuto.Lineup, Defs.Level(20), loAuto);
            bAuto.Wall = bAuto.WallMax * 0.32f;
            var shot = new Shot { Id = 1, Kind = ShotKind.Bolt, From = new V2(0, 3), To = new V2(0, Layout.WallRowY), Dur = 0.01f, Damage = bAuto.WallMax * 0.05f };
            bAuto.Shots.Add(shot);
            for (int i = 0; i < 5; i++) bAuto.Update(1f / 30f);
            Assert.Greater(bAuto.MechShieldInvRemain, 0f, "连环铁壁盾跌破 30% 血应触发无敌回血");
        }

        [Test]
        public void LordV2_RareMechTotemsAndCoinCapWork()
        {
            var s = Meta.NewSave(0);
            s.Cleared = 30;
            // 镶嵌 10 颗绝世开局银两图腾（每颗 60 = 600），验证软上限 240
            for (int i = 0; i < 10; i++)
            {
                var td = Meta.RollTotem(s, 4, new Rng(1 + i), i % 6);
                td.Kind = 5;
                Meta.ToggleInlayTotem(s, td.Id);
            }
            var loCap = Meta.BuildLoadout(s);
            Assert.LessOrEqual(loCap.StartCoins, Meta.TotemStartCoinsCap, "图腾开局银两应受 240 上限约束");

            // 镶嵌 4 类新机制图腾验证
            Array.Clear(s.TotemEquipped, 0, s.TotemEquipped.Length);
            int[] kinds = { Meta.TotemKindLordCast, Meta.TotemKindPerkStack, Meta.TotemKindSummon2Star, Meta.TotemKindFlyArmor };
            for (int i = 0; i < kinds.Length; i++)
            {
                var td = Meta.RollTotem(s, 4, new Rng(50 + i), i);
                td.Kind = kinds[i];
                Meta.ToggleInlayTotem(s, td.Id);
            }
            var lo = Meta.BuildLoadout(s);
            Assert.Greater(lo.LordCastDmgStack, 0.08f);
            Assert.Greater(lo.PerkDmgStack, 0.025f);
            Assert.Greater(lo.Summon2StarChance, 0.10f);
            Assert.Greater(lo.FlyDmg, 0.30f);

            // 验证兵法积势图腾在选卡后实时提升好汉伤害
            var b = new Battle(41, lo.Lineup, Defs.Level(10), lo);
            float dmg0 = b.HeroDmgMul(lo.Lineup[0]);
            b.Coins = 10000;
            b.Summon();
            Assert.IsTrue(b.Enhance());
            b.Pick(0);
            Assert.AreEqual(1, b.PickedPerks);
            Assert.Greater(b.HeroDmgMul(lo.Lineup[0]), dmg0);
        }

        [Test]
        public void LordV2_OldSaveMigrationPreservesValueAndIsIdempotent()
        {
            var s = new SaveData
            {
                Cleared = 25,
                Talent = 60,
                PageLv = 5,
                CloakLv = 10,
                FlagLv = 5,
                FlagLock = 1,
                FlagAffix = new[] { 0 * 4 + 3 + 1, 2 * 4 + 2 + 1, 6 * 4 + 1 + 1, 0, 0 },
                Copper = 1000,
                LordV2Migrated = 0,
            };
            Meta.Normalize(s);
            Assert.AreEqual(1, s.LordV2Migrated);
            Assert.AreEqual(0, s.Talent, "旧天赋应迁出清零防止双算");
            Assert.GreaterOrEqual(s.PageLv, 20, "旧 60 格天赋应折算进剑诀左轨");
            Assert.Greater(s.Copper, 1000, "旧天赋差额铜钱应退还玩家");
            Assert.Greater(s.CloakExp, 5000, "旧披风+旧战旗投入应折算进披风洗炼经验");
            Assert.GreaterOrEqual(Meta.CloakTier(s), 5);
            Assert.GreaterOrEqual(s.CloakSkillLv, 5, "旧战旗等级应转为罡风护主技等级");
            Assert.AreEqual(5, s.MechLv[Meta.MechFlag], "旧战旗等级应自动解锁并继承至城防杏黄大旗");
            Assert.AreEqual(Meta.MechFlag + 1, s.MechSlot[0]);

            // 二次调用 Normalize 必须幂等
            int copperOnce = s.Copper, expOnce = s.CloakExp;
            Meta.Normalize(s);
            Assert.AreEqual(copperOnce, s.Copper);
            Assert.AreEqual(expOnce, s.CloakExp);
        }

        [Test]
        public void LordV3_LordSkinsCollectAndAvatarSkillsWorkInBattle()
        {
            var s = Meta.ExpectedSave(71);
            float atk0 = Meta.BuildLoadout(s).Atk;
            float wall0 = Meta.BuildLoadout(s).WallMul;
            Assert.IsTrue(Meta.HasAnyLordSkinRedDot(s), "通关 70 关应有免费可领华服红点");
            Assert.IsTrue(Meta.UnlockLordSkin(s, 1)); // 霜雪梁山
            Assert.IsTrue(Meta.UnlockLordSkin(s, 2)); // 赤焰聚义
            Assert.IsTrue(Meta.UnlockLordSkin(s, 3)); // 天罡星君
            var loAll = Meta.BuildLoadout(s);
            Assert.AreEqual(atk0 + 18 + 30 + 48, loAll.Atk, 0.01f, "华服收集攻击应永久累加");
            Assert.AreEqual(wall0 + 0.08f + 0.12f + 0.16f, loAll.WallMul, 0.001f, "华服收集寨墙生命应永久累加");
            Assert.AreEqual("lord_star", Meta.LordPortrait(s));
            Assert.AreEqual("lord_star", Meta.LordBattleArt(loAll.LordSkin));

            // 1) 霜雪梁山 + 玄冰寒霜联动：第 2 次挥剑触发风雪封山，冻结 1.8s + 全军终伤叠层
            Assert.IsTrue(Meta.UnlockWeaponSkin(s, 1));
            Assert.IsTrue(Meta.EquipWeaponSkin(s, 1));
            Assert.IsTrue(Meta.EquipLordSkin(s, 1));
            var lo1 = Meta.BuildLoadout(s);
            var b1 = new Battle(51, lo1.Lineup, Defs.Level(20), lo1);
            var e1 = new Enemy { Id = 931, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e8f, MaxHp = 1e8f, Pos = new V2(0, Layout.StopY + 1.5f) };
            b1.Enemies.Add(e1);
            float dmgBefore = b1.HeroDmgMul(lo1.Lineup[0]);
            bool gotAvatar1 = false;
            for (int cast = 0; cast < 2; cast++)
            {
                b1.LordT = 0.01f;
                for (int i = 0; i < 40; i++)
                {
                    b1.Update(1f / 30f);
                    foreach (var ev in b1.Events) if (ev.Type == Ev.LordAvatar && ev.Slot == 1) gotAvatar1 = true;
                    b1.Events.Clear();
                }
            }
            Assert.IsTrue(gotAvatar1, "霜雪梁山第 2 次挥剑应触发风雪封山");
            Assert.AreEqual(1, b1.AvatarStacks);
            Assert.Greater(b1.HeroDmgMul(lo1.Lineup[0]), dmgBefore * 1.01f, "风雪封山应永久叠加本局全军终伤");

            // 2) 赤焰聚义：第 2 次挥剑触发焚营天火（全屏灼烧 + 攻速叠层）
            Assert.IsTrue(Meta.EquipLordSkin(s, 2));
            var lo2 = Meta.BuildLoadout(s);
            var b2 = new Battle(52, lo2.Lineup, Defs.Level(20), lo2);
            var e2 = new Enemy { Id = 932, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e8f, MaxHp = 1e8f, Pos = new V2(0, Layout.StopY + 2f) };
            b2.Enemies.Add(e2);
            float spdBefore = b2.HeroSpeedMul(lo2.Lineup[0]);
            for (int cast = 0; cast < 2; cast++)
            {
                b2.LordT = 0.01f;
                for (int i = 0; i < 40; i++) { b2.Update(1f / 30f); b2.Events.Clear(); }
            }
            Assert.AreEqual(1, b2.AvatarStacks);
            Assert.Greater(e2.BurnT, 0f, "焚营天火应引燃敌军");
            Assert.Greater(b2.HeroSpeedMul(lo2.Lineup[0]), spdBefore * 1.02f, "焚营天火应叠加全军攻速");

            // 3) 天罡星君 + 紫电惊雷联动：击退 + 易伤 + 终伤叠层
            Assert.IsTrue(Meta.UnlockWeaponSkin(s, 3));
            Assert.IsTrue(Meta.EquipWeaponSkin(s, 3));
            Assert.IsTrue(Meta.EquipLordSkin(s, 3));
            var lo3 = Meta.BuildLoadout(s);
            var b3 = new Battle(53, lo3.Lineup, Defs.Level(20), lo3);
            var e3 = new Enemy { Id = 933, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 1e8f, MaxHp = 1e8f, Pos = new V2(0, Layout.StopY + 1.5f) };
            b3.Enemies.Add(e3);
            b3.LordT = 0.01f;
            for (int i = 0; i < 10; i++) { b3.Update(1f / 30f); b3.Events.Clear(); }
            float yBeforeKnock = e3.Pos.Y;
            b3.LordT = 0.01f;
            b3.Update(1f / 30f);
            Assert.AreEqual(1, b3.AvatarStacks);
            Assert.Greater(e3.VulnT, 0f, "金龙破阵应附加破甲易伤");
            Assert.Greater(e3.Pos.Y, yBeforeKnock + 1.0f, "金龙破阵触发瞬间应将敌军显著击退");
        }

        [Test]
        public void Guide_FullCoreLoop_And_FirstPullHuaRong()
        {
            var s = Meta.NewSave(10000);
            Assert.IsTrue(Meta.ShouldAutoStartFirstBattle(s), "纯新号应首登直入第1关导演战斗");
            Assert.IsFalse(Meta.GuideShowFortTab(s), "0关应隐藏山寨页签");
            Assert.IsFalse(Meta.GuideShowSideDocks(s), "核心新手闭环前应隐藏左右9枚活动圆章");

            // 模拟通第 1 关，发放首通奖励
            var st1 = Defs.Level(1);
            var rw = Meta.BattleRewards(s, st1, true, st1.Waves, 1f, 0, new Rng(2026));
            Meta.Give(s, rw);
            Meta.FinishMain(s, st1, true, rw, 0);
            s.GuideStage = Meta.GuideBattleDone;
            s.TutorialDone = 1;
            int pwAfterLv1 = Meta.TeamPower(s);

            // 1) 首抽必出史诗花荣，并附赠 4 枚碎片
            Assert.IsTrue(Meta.Spend(s, Cur.Token, 1));
            var pulls = Meta.Recruit(s, 1, new Rng(77));
            Assert.AreEqual(1, pulls.Count);
            Assert.AreEqual(Meta.GuideFirstHero, pulls[0].Hero, "账号第1抽应100%保底史诗花荣");
            Assert.IsTrue(pulls[0].New);
            Assert.GreaterOrEqual(s.Shards[(int)Meta.GuideFirstHero], 4, "首抽应附赠足够立刻升2级的碎片");
            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideRecruitDone, s.GuideStage);

            // 2) 花荣上阵替换初始射手位
            Meta.SetLineup(s, 1, Meta.GuideFirstHero);
            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideLineupDone, s.GuideStage);

            // 3) 升级花荣 1→2 级后直接跃迁至 GuideTotemDone（精简为 4 步核心闭环，强化与图腾拆为通第 2 关后非阻挡软引导）
            Assert.IsTrue(Meta.CanLevel(s, Meta.GuideFirstHero), "首抽后应能直接升级花荣不缺料");
            Assert.IsTrue(Meta.LevelUp(s, Meta.GuideFirstHero));
            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideTotemDone, s.GuideStage, "花荣升 2 级后应直接进入回出征打第 2 关阶段");

            int pwAfterCore = Meta.TeamPower(s);
            Assert.Greater(pwAfterCore, pwAfterLv1 * 1.10f, $"精简4步核心变强后战力应明显跃升（前={pwAfterLv1} 后={pwAfterCore}）");

            // 4) 兼容旧版停留在 GuideHeroUpDone / GuideForgeDone 的在途存档自动跃迁到 GuideTotemDone
            var legacy = Meta.NewSave(10000);
            legacy.Cleared = 1;
            legacy.GuideStage = Meta.GuideHeroUpDone;
            Meta.SyncGuideProgress(legacy);
            Assert.AreEqual(Meta.GuideTotemDone, legacy.GuideStage, "旧版在途强引导存档应自动平滑跃迁，不卡死");

            // 5) 通第 2 关仅推日常/七日软引导（杜绝 L2→L3 软引导海啸）；通第 3 关再错峰推送非阻挡 GF_ForgeTotem 软引导
            var st2 = Defs.Level(2);
            var rw2 = Meta.BattleRewards(s, st2, true, st2.Waves, 1f, 0, new Rng(2027));
            Meta.Give(s, rw2);
            Meta.FinishMain(s, st2, true, rw2, 0);
            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideLoopDone, s.GuideStage);
            Assert.AreEqual(Meta.GF_DailyUnlock, Meta.PendingSoftGuide(s), "通第 2 关先只推日常/七日软引导");
            Meta.SetGuideFlag(s, Meta.GF_DailyUnlock);
            Assert.AreEqual(0, Meta.PendingSoftGuide(s), "通第 2 关领完日常后不得连环轰炸神兵/图腾软引导");

            s.Cleared = 3;
            Assert.AreEqual(Meta.GF_ForgeTotem, Meta.PendingSoftGuide(s), "通第 3 关后错峰弹出非阻挡神兵/图腾软引导");

            Assert.IsTrue(Meta.CanForge(s, 0), "前两关精铁应足够直接强化龙泉剑");
            Assert.IsTrue(Meta.Forge(s, 0));
            Assert.IsFalse(Meta.NeedsGuideForge(s), "强化一次后即不再重复催促强化");
            int bestTotem = Meta.FindGuideTotemId(s);
            Assert.Greater(bestTotem, 0, "开局应有可镶嵌的兽魂图腾");
            Assert.IsTrue(Meta.ToggleInlayTotem(s, bestTotem));
            Assert.IsFalse(Meta.NeedsGuideTotem(s), "镶嵌图腾后软引导条件自然满足并收口");
            Assert.AreNotEqual(Meta.GF_ForgeTotem, Meta.PendingSoftGuide(s));

            int pwAfterLoop = Meta.TeamPower(s);
            Assert.Greater(pwAfterLoop, pwAfterLv1 * 1.15f, $"完成强化与图腾后战力应明显跃升（前={pwAfterLv1} 后={pwAfterLoop}）");
        }

        [Test]
        public void Guide_OldSaveMigration_And_ProgressiveDisclosure()
        {
            // 老存档（仅带 TutorialDone=1，GuideStage=0）应无损迁为已完成
            var old = Meta.NewSave(10000);
            old.TutorialDone = 1;
            old.GuideStage = 0;
            Meta.Normalize(old);
            Assert.AreEqual(Meta.GuideLoopDone, old.GuideStage, "老存档必须自动跳过核心强引导");

            // 渐进解锁里程碑验证
            var s = Meta.NewSave(10000);
            s.GuideStage = Meta.GuideLoopDone;
            s.Cleared = 2;
            Assert.IsTrue(Meta.GuideShowSideDocks(s), "通第2关应开放日常与补给圆章");
            Assert.IsTrue(Meta.GuideShowPatrol(s), "通第2关应开放巡山扫荡");
            Assert.AreEqual(Meta.GF_DailyUnlock, Meta.PendingSoftGuide(s));
            Meta.SetGuideFlag(s, Meta.GF_DailyUnlock);

            // 通第2关领完日常后不再同帧连环推神兵/图腾，错峰到第3关
            Assert.AreEqual(0, Meta.PendingSoftGuide(s));

            s.Cleared = 3;
            Assert.IsTrue(Meta.GuideShowFortTab(s), "通第3关应开放底部山寨页签");
            Assert.AreEqual(Meta.GF_ForgeTotem, Meta.PendingSoftGuide(s));
            Meta.SetGuideFlag(s, Meta.GF_ForgeTotem);

            s.Cleared = 4;
            Assert.AreEqual(Meta.GF_FortUnlock, Meta.PendingSoftGuide(s));
            Meta.SetGuideFlag(s, Meta.GF_FortUnlock);

            s.Cleared = 5;
            s.GearBoxes = 1;
            Assert.AreEqual(Meta.GF_GearBox, Meta.PendingSoftGuide(s));
            Meta.SetGuideFlag(s, Meta.GF_GearBox);

            s.Cleared = 6;
            Assert.AreEqual(Meta.GF_EscortUnlock, Meta.PendingSoftGuide(s));
            Meta.SetGuideFlag(s, Meta.GF_EscortUnlock);

            s.Cleared = 10;
            Assert.AreEqual(Meta.GF_DefenseUnlock, Meta.PendingSoftGuide(s));
        }

        [Test]
        public void Guide_ScriptedTutorialBattle_GuaranteedMergeAndRecommendPerk()
        {
            var s = Meta.NewSave(10000);
            var lo = Meta.BuildLoadout(s);
            var b = new Battle(999, lo.Lineup, Defs.Level(1), lo);
            b.ScriptedTutorial = true;
            b.Coins = 1000;

            var s1 = b.Summon();
            var s2 = b.Summon();
            Assert.IsNotNull(s1);
            Assert.IsNotNull(s2);
            Assert.AreEqual(s1.Unit.Hero, s2.Unit.Hero, "导演模式前2次召唤必须100%出同名好汉，确保零等待合成教学");
            Assert.IsTrue(b.CanMerge(s1.Index, s2.Index), "前2位好汉必须可直接拖拽合成");

            b.Drop(s1.Index, s2.Index);
            var s3 = b.Summon();
            Assert.IsNotNull(s3);
            Assert.IsTrue(b.Enhance(), "满3次召唤后应可打开书案三选一");
            Assert.IsNotNull(b.Choices);
            Assert.GreaterOrEqual(b.Choices.Length, 1);
            Assert.AreEqual(s2.Unit.Hero, b.Choices[0].Hero, "首次书案强化推荐卡应匹配场上最高星主力");
        }

        [Test]
        public void Guide_DefeatDiagnosis_PrioritizesRealUpgrades()
        {
            var s = Meta.NewSave(10000);
            s.Cleared = 4;
            s.GuideStage = Meta.GuideLoopDone;
            // 设置首位上阵好汉正好 4 级（差 1 级开大招）且碎片充足
            var h0 = Meta.Lineup(s)[0];
            s.HeroLv[(int)h0] = Meta.UltLv - 1;
            s.Shards[(int)h0] = 50;
            s.Copper = 50000;
            s.GearBoxes = 2;
            s.Tokens = 5;

            var hints = Meta.DiagnoseUpgrades(s, 3);
            Assert.AreEqual(3, hints.Count);
            Assert.AreEqual("hero_up", hints[0].Id, "差1级到5级解锁大招的好汉应获得最高诊断优先级");
            Assert.IsTrue(hints[0].Sub.Contains("5级"), "副标题应明确点出升5级解锁大招/奥义");
            Assert.AreEqual("equip_gear", hints[1].Id, "持有神兵装备箱应排在第2位");
        }

        [Test]
        public void Guide_LevelChestStageMismatch_AndScriptedMergeProtected()
        {
            var s = Meta.NewSave(10000);
            var st1 = Defs.Level(1);
            var r1 = Meta.BattleRewards(s, st1, true, 5, 1.0f, 0, new Rng(1));
            Meta.Give(s, r1);
            Meta.FinishMain(s, st1, true, r1);

            Assert.AreEqual(1, s.Cleared);
            Assert.AreEqual(2, s.Selected, "首通第1关后默认选中第2关");
            Assert.AreEqual(-1, Meta.FirstClaimableChest(s, 2), "第2关未通，绝对不可对第2关锁箱做领取引导");
            Assert.AreEqual(0, Meta.FirstClaimableChest(s, 1), "第1关应有可领取的0号星级宝箱");
            Assert.IsTrue(Meta.HasClaimableChestInRange(s, 1, s.Selected - 1), "左箭头方向应检测到第1关有未领宝箱");

            for (int k = 0; k < 3; k++) Meta.OpenLevelChest(s, 1, k, new Rng(10 + k));
            Assert.AreEqual(-1, Meta.FirstClaimableChest(s, 1));
            Assert.IsFalse(Meta.HasClaimableChestInRange(s, 1, s.Selected - 1));

            // 即使高配图腾提供 100% 直出2星概率，导演教学前2抽仍保留双1星以稳定触发合成指引
            var lo = Meta.BuildLoadout(s);
            lo.Summon2StarChance = 1f;
            var b = new Battle(77, lo.Lineup, Defs.Level(1), lo);
            b.ScriptedTutorial = true;
            b.Coins = 1000;
            var s1 = b.Summon();
            var s2 = b.Summon();
            Assert.AreEqual(1, s1.Unit.Star);
            Assert.AreEqual(1, s2.Unit.Star);
            Assert.IsTrue(b.CanMerge(s1.Index, s2.Index));
        }

        [Test]
        public void Guide_GearBox_And_BetterEquip_SoftGuideTrigger()
        {
            var s = Meta.NewSave(10000);
            s.GuideStage = Meta.GuideLoopDone;
            s.Cleared = 5;
            Meta.SetGuideFlag(s, Meta.GF_DailyUnlock);
            Meta.SetGuideFlag(s, Meta.GF_ForgeTotem);
            Meta.SetGuideFlag(s, Meta.GF_FortUnlock);
            s.GearBoxes = 0;

            // 既无箱也无更强装备时不误触发实体神兵引导
            Assert.IsFalse(Meta.HasAnyBetterEquip(s));
            Assert.AreEqual(0, Meta.PendingSoftGuide(s));

            // 掉落更强紫装进背包后应触发 GF_GearBox 引导玩家换装
            var drop = new EquipData { Id = s.NextEquipId++, Slot = 0, Tier = 2, Quality = 3 };
            s.EquipBag.Add(drop);
            Assert.IsTrue(Meta.HasAnyBetterEquip(s));
            Assert.AreEqual(Meta.GF_GearBox, Meta.PendingSoftGuide(s));

            // 穿戴完更强装后不再满足触发条件，由 GuideCtrl 收口引导回出征开局
            Assert.IsTrue(Meta.EquipItem(s, drop.Id));
            Assert.IsFalse(Meta.HasAnyBetterEquip(s));
            Assert.AreEqual(0, Meta.PendingSoftGuide(s));
        }

        [Test]
        public void Guide_Day1SevenGoals_And_Stage10CastleDefense_AreImmediatelyActionable()
        {
            // 1) 通第 1~2 关（含 GM 跳过）时，七日目标第1天必须立刻有可领目标（绝不能让玩家进空窗）
            var s = Meta.NewSave(10000);
            Meta.RollDay(s, 100);
            var st1 = Defs.Level(1);
            var r1 = Meta.BattleRewards(s, st1, true, st1.Waves, 1f, 0, new Rng(101));
            Meta.Give(s, r1);
            Meta.FinishMain(s, st1, true, r1);
            Assert.Greater(Meta.SevenBadge(s, 100), 0, "通第1关后七日目标第1天应立即可领");

            // 2) 连跳到第 10 关时，第 10 关首通必须投放足够玄铁（>=2）以立即打造并装配首个城防机关
            for (int lv = 2; lv <= 10; lv++)
            {
                var st = Defs.Level(lv);
                var r = Meta.BattleRewards(s, st, true, st.Waves, 1f, 0, new Rng(lv * 97 + 11));
                Meta.Give(s, r);
                Meta.FinishMain(s, st, true, r);
            }
            Assert.GreaterOrEqual(s.Meteor, Meta.MechMeteorCost(0), "第10关首通后应直接够玄铁打造首个城防机关");
            Assert.IsTrue(Meta.CanUpgradeMech(s, 0), "解锁梁山城防时应可立即打造第1个机关");
        }

        [Test]
        public void BattleSpeed_PureIaa_Stage1Trial_Timed15Min_And_2ndAdFullDayReset()
        {
            var s = Meta.NewSave(10000);
            int day1 = 340;
            long t0 = 1700000000L;
            Meta.RollDay(s, day1);

            // 1) 纯新号第 1 关享受免费 1.5x 试玩；第 2 关起非免费且默认无倍速特权（回到 1.0x）
            Assert.IsTrue(Meta.IsStage1FreeSpeedTrial(s, Defs.Level(1)), "首局第 1 关应免费试玩 1.5x");
            Assert.IsFalse(Meta.IsStage1FreeSpeedTrial(s, Defs.Level(2)), "第 2 关起不得免费，须看广告解锁");
            Assert.IsFalse(Meta.HasSpeedBoost(s, day1, t0), "未看广告前无极速特权，开局回到 1.0x");

            // 通第 1 关后，即使复刷第 1 关也不再属于首关试玩
            s.Cleared = 1;
            Assert.IsFalse(Meta.IsStage1FreeSpeedTrial(s, Defs.Level(1)));

            // 2) 第 1 次看倍速激励广告 → 授予 15 分钟（900s）极速特权，尚未封顶全天
            bool full1 = Meta.GrantSpeedBoostAd(s, day1, t0);
            Assert.IsFalse(full1, "第 1 次观看应给 15 分钟限时，尚未升级全天");
            Assert.AreEqual(1, s.AdSpeedDayCount);
            Assert.IsTrue(Meta.HasSpeedBoost(s, day1, t0 + 10));
            Assert.AreEqual(Meta.SpeedAdWindowSec - 10, Meta.SpeedBoostRemainSec(s, day1, t0 + 10));
            Assert.IsFalse(Meta.IsSpeedFullDay(s, day1));

            // 15 分钟到期后自动回落为未激活（1.0x）
            Assert.IsFalse(Meta.HasSpeedBoost(s, day1, t0 + Meta.SpeedAdWindowSec + 1), "15 分钟到期应回落 1.0x");

            // 3) 当日第 2 次看倍速广告 → 封顶直接升级今日全天 2.0x 极速
            bool full2 = Meta.GrantSpeedBoostAd(s, day1, t0 + Meta.SpeedAdWindowSec + 60);
            Assert.IsTrue(full2, "当日看满 2 次应升级今日全天 2.0x");
            Assert.IsTrue(Meta.IsSpeedFullDay(s, day1));
            Assert.AreEqual(int.MaxValue, Meta.SpeedBoostRemainSec(s, day1, t0 + 50000));

            // 4) 次日 0 点跨天重置回 1.0x，重新产出黄金首曝
            int day2 = day1 + 1;
            Meta.RollDay(s, day2);
            Assert.AreEqual(0, s.AdSpeedDayCount);
            Assert.IsFalse(Meta.IsSpeedFullDay(s, day2));
            Assert.IsFalse(Meta.HasSpeedBoost(s, day2, t0 + 90000), "次日应重置回 1.0x");
        }

        static int SkillRowLevel(Meta.TalentSkill kind)
        {
            switch (kind)
            {
                case Meta.TalentSkill.Attack:
                case Meta.TalentSkill.Trait: return 1;
                case Meta.TalentSkill.Ult:
                case Meta.TalentSkill.Finisher:
                case Meta.TalentSkill.Surge: return Meta.SurgeLv;
                case Meta.TalentSkill.Passive: return Meta.PassiveLv;
                case Meta.TalentSkill.Opt15:
                case Meta.TalentSkill.SurgePlus: return Meta.SurgePlusLv;
                case Meta.TalentSkill.Top:
                case Meta.TalentSkill.Rewrite: return Meta.TopLv;
                default: return -1;
            }
        }
    }
}
