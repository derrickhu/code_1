using System;
using System.Text;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>200 关扩容、养成上限扩展、后期仇恨分级修复与全段 Bot 难度校准测试。</summary>
    public sealed class Stage200BalanceTests
    {
        static int RunBotWins(int stage, SaveData save, int botSkill = 2, int runs = 8)
        {
            var lo = Meta.BuildLoadout(save);
            int wins = 0;
            for (int i = 0; i < runs; i++)
            {
                var b = new Battle(20260 + stage * 31 + i, lo.Lineup, Defs.Level(stage), lo);
                var bot = new Bot(botSkill);
                while (b.Phase != Phase.Victory && b.Phase != Phase.Defeat && b.Time < 600)
                {
                    bot.Step(b, 1f / 30f);
                    b.Update(1f / 30f);
                    b.Events.Clear();
                }
                if (b.Phase == Phase.Victory) wins++;
            }
            return wins;
        }

        /// <summary>贴近线上真实活跃玩家的养成存档（包含对应关数免费武器/法相幻化、天书、城防战鼓及常规装备/披风词条，非极限神装）。</summary>
        static SaveData RealisticActiveSave(int stage)
        {
            var s = Meta.ExpectedSave(stage);
            int cleared = Math.Max(0, stage - 1);

            // 免费解锁的武器幻化与华服法相
            for (int i = 1; i < Meta.WeaponSkinCount; i++)
                if (cleared >= Meta.WeaponSkins[i].FreeStage) { s.WeaponSkinMask |= 1 << i; s.WeaponSkin = i; }
            for (int i = 1; i < Meta.LordSkinCount; i++)
                if (cleared >= Meta.LordSkins[i].FreeStage) { s.LordSkinMask |= 1 << i; s.LordSkin = i; }

            // 随章节首领箱获得的天书绝学节点
            s.TomeNodes = Math.Min(Meta.TomeNodes.Length, cleared / 12);

            // 免费解锁的城防机关（聚义战鼓随进度升级）
            if (cleared >= 10)
            {
                int mlv = Math.Min(Meta.MechMaxLv, 1 + cleared / 18);
                s.MechLv[Meta.MechDrum] = mlv;
                s.MechSlot[0] = Meta.MechDrum + 1;
            }

            // 常规洗炼披风词条（按阶段给史诗/传说档主线增伤与终伤）
            int cTier = Meta.CloakTier(s);
            int cSlots = Meta.CloakSlots(cTier);
            int cRar = stage >= 120 ? 3 : stage >= 50 ? 2 : 1;
            int[] cKinds = { 0, 2, 3, 1, 8 };
            for (int i = 0; i < cSlots && i < cKinds.Length; i++)
                s.CloakAffix[i] = cKinds[i] * Meta.CloakRarityCount + cRar + 1;

            // 常规装备词条（按品质槽位给 1~3 条常规词条，不赌极端神词条）
            int rank = stage >= 120 ? 2 : stage >= 50 ? 1 : 0;
            for (int slot = 0; slot < Meta.Equips.Length; slot++)
            {
                var eq = Meta.GetEquipped(s, slot);
                if (eq == null) continue;
                int cnt = Meta.EquipAffixSlots(eq.Quality);
                eq.AffixKind = new int[cnt];
                eq.AffixRank = new int[cnt];
                for (int k = 0; k < cnt; k++)
                {
                    eq.AffixKind[k] = k == 0 ? Meta.AffixAtkPct : k == 1 ? Meta.AffixBossDmg : Meta.AffixMainDmg;
                    eq.AffixRank[k] = rank;
                }
            }
            return s;
        }

        [Test]
        public void All200Stages_ChaptersElitesTroopsAndPerformanceCapsValid()
        {
            Assert.AreEqual(20, Defs.Chapters.Length, "应有 20 章");
            Assert.AreEqual(200, Defs.LevelCount, "主线应铺满 200 关");
            Assert.AreEqual(50, Meta.MaxHeroLv);
            Assert.AreEqual(20, Meta.EquipMaxTier);
            Assert.AreEqual(200, Meta.PageMax);
            Assert.AreEqual(15, Meta.CloakTierMax);

            var s200 = Meta.ExpectedSave(200);
            Assert.AreEqual(200, s200.Stars.Length);
            Assert.AreEqual(200, s200.LevelChest.Length);
            Assert.AreEqual(20, s200.ChestClaimed.Length);
            s200.Cleared = 200;
            Assert.AreEqual(120, Meta.EquipMax(s200), "通关200关装备强化上限应平滑解锁至120级");

            int tp200 = Meta.TeamPower(s200);
            Assert.Greater(tp200, 500000, "200关基准战力应突破 500K");
            Assert.Less(tp200, int.MaxValue / 4, "200关战力必须远离 int32 溢出红线");

            for (int n = 1; n <= 200; n++)
            {
                var st = Defs.Level(n);
                Assert.AreEqual(n, st.No);
                Assert.IsFalse(string.IsNullOrEmpty(st.Name), $"第{n}关缺关名");
                Assert.IsFalse(string.IsNullOrEmpty(st.Bg), $"第{n}关缺背景");
                Assert.IsNotNull(st.Troops);
                Assert.Greater(st.Troops.Length, 0, $"第{n}关缺小怪配置");
                Assert.IsNotNull(st.EliteKinds);
                Assert.Greater(st.EliteKinds.Length, 0, $"第{n}关缺精英配置");
                Assert.LessOrEqual(st.CountMul, 1.53f, $"第{n}关同屏怪物倍率不得超移动端 WebGL 性能红线");
                if (n > 1)
                {
                    var prev = Defs.Level(n - 1);
                    Assert.Greater(st.HpMul, prev.HpMul, $"第{n}关血量倍率必须严格递增");
                    if (n > 100 && !st.IsChapterBoss && !prev.IsChapterBoss)
                        Assert.AreNotEqual(st.EliteKinds[0], prev.EliteKinds[0], $"第{n}关与前一关主精英不应连续重复");
                }
            }
        }

        [Test]
        public void ExpectedPower_MatchesExpectedSaveLoadout_UpToStage200()
        {
            foreach (int n in new[] { 1, 10, 40, 80, 100, 120, 150, 180, 200 })
            {
                var s = Meta.ExpectedSave(n);
                var lo = Meta.BuildLoadout(s);
                float actual = Meta.PowerOf(lo, lo.Lineup[0]) * Meta.UnlockFactor(lo.Lv[(int)lo.Lineup[0]]);
                float expect = Meta.ExpectedPower(n);
                Assert.AreEqual(expect, actual, expect * 0.05f, $"第{n}关 ExpectedPower 与 BuildLoadout 偏差超 5%");
            }
        }

        [Test]
        public void RankAndPowerMilestones_ReachStage200_WithDualIntBitmaskSafe()
        {
            Assert.AreEqual(200, Meta.RankMilestones[Meta.RankMilestones.Length - 1].Stage);
            Assert.GreaterOrEqual(Meta.PowerMilestones[Meta.PowerMilestones.Length - 1].Power, 10000000);

            var s = Meta.NewSave(0);
            s.Cleared = 200;
            int totalRank = Meta.RankMilestones.Length;
            Assert.AreEqual(totalRank, Meta.RankRewardBadge(s));
            var claimed = Meta.ClaimAllRankMilestones(s);
            Assert.IsNotEmpty(claimed);
            Assert.AreEqual(0, Meta.RankRewardBadge(s));
            for (int i = 0; i < totalRank; i++)
                Assert.IsTrue(Meta.RankMilestoneGot(s, i), $"里程碑 {i} (L{Meta.RankMilestones[i].Stage}) 应已标记领取");

            Assert.AreEqual(("银河村委统帅", 1), Meta.HonorTitle(10, 185, 800000));
            Assert.AreEqual(("星际劝退大师", 1), Meta.HonorTitle(10, 145, 500000));
            Assert.AreEqual(("威震银河村口", 1), Meta.HonorTitle(10, 115, 300000));
        }

        [Test]
        public void StrongestTarget_PrioritizesBossAndElite_EvenAtBillionHp()
        {
            var st = Defs.Level(200);
            var lo = Meta.BuildLoadout(RealisticActiveSave(200));
            var b = new Battle(777, lo.Lineup, st, lo);
            b.Enemies.Clear();

            var minion = new Enemy { Id = 1, Def = Defs.Enemy(EnemyKind.Soldier), Pos = new V2(0f, 1.0f), Hp = 5e8f, MaxHp = 5e8f };
            var elite = new Enemy { Id = 2, Def = Defs.Enemy(EnemyKind.IronPagoda), Pos = new V2(0.5f, 1.5f), Hp = 8e7f, MaxHp = 8e7f };
            var boss = new Enemy { Id = 3, Def = Defs.Enemy(EnemyKind.GaoQiu), Pos = new V2(-0.5f, 2.0f), Hp = 2e7f, MaxHp = 2e7f };
            b.Enemies.Add(minion);
            b.Enemies.Add(elite);
            b.Enemies.Add(boss);

            // 通过反射验证 Strongest() 严守 首领 > 精英 > 血最多（绝不被 5e8 小兵血量淹没）
            var m = typeof(Battle).GetMethod("Strongest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(m);
            Assert.AreSame(boss, m.Invoke(b, null), "即使小兵血量 5亿 远超 Boss 残血 2000万，仍应优先锁定 Boss");

            boss.Dead = true;
            Assert.AreSame(elite, m.Invoke(b, null), "无 Boss 时，即使小兵血量高于精英，仍应优先锁定精英");

            elite.Dead = true;
            Assert.AreSame(minion, m.Invoke(b, null));
        }

        [Test]
        public void Stage200_RealisticPlayerAndLaggingBotCalibration()
        {
            var sb = new StringBuilder();
            var fails = new StringBuilder();
            sb.AppendLine("=== STAGE 200 BALANCE TELEMETRY ===");
            int[] checks = { 1, 5, 10, 20, 40, 60, 80, 100, 125, 150, 175, 200 };
            foreach (int n in checks)
            {
                var exp = Meta.ExpectedSave(n);
                var real = RealisticActiveSave(n);
                int wExp = RunBotWins(n, exp, 2, 8);
                int wReal = RunBotWins(n, real, 2, 8);
                int wLag = n >= 20 ? RunBotWins(n, RealisticActiveSave(Math.Max(1, n - 15)), 2, 8) : -1;
                int wNoPerk = n >= 20 ? RunBotWins(n, real, 1, 8) : -1;
                sb.AppendLine($"Stg {n,3} | HpMul={Defs.Level(n).HpMul,10:F1} | RealTP={Meta.TeamPower(real),9} | Exp={wExp}/8 | Real={wReal}/8 | Lag15={wLag}/8 | NoPerk={wNoPerk}/8");

                if (wReal < 5)
                    fails.AppendLine($"第{n}关真实活跃玩家应可稳定通关 (wins={wReal}/8)");
                if (n >= 120 && wLag > 5)
                    fails.AppendLine($"第{n}关落后15关养成不应轻松平推 (wins={wLag}/8)");
            }
            Debug.Log(sb.ToString());
            if (fails.Length > 0) Assert.Fail(fails.ToString());
        }
    }
}
