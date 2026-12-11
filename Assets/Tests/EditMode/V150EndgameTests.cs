using System;
using System.Collections.Generic;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.5.0「星际反攻篇 · 百关破界」全量确定性单测：
    /// 1) 第 11~20 章（101~200 关）10 个独立天时环境词条定义与局内生效（元素反应增伤、敌速/物抗、雷暴震击脉冲、破百大捷卷轴一次性触发）；
    /// 2) 100 关后 3 个终局质变：乡亲 Lv.35/45 突破、120 关「星际大村长」/150 关「星核太阿杖」破百免费幻化与双联法相、T11+ 装备「星核神铸」2/4/6 件共鸣与 4★ 合体回墙；
    /// 3) 每周重置「村口无尽守卫周榜」：30 关开放、全服统一无限波次、周一 00:00 CST 翻周清空、5/10/15/20/30 波犒赏领取、每日 2 免费 + 2 广告次。
    /// </summary>
    public class V150EndgameTests
    {
        [Test]
        public void P1_Chapters11To20_Have10UniqueAffixesAndAttachToLevels101To200()
        {
            Assert.AreEqual(10, Defs.Post100Affixes.Length, "Chapters 11-20 must have exactly 10 bespoke affixes");

            for (int n = 1; n <= 100; n++)
                Assert.IsNull(Defs.Level(n).Affix, $"Stage {n} should not have a Post-100 affix");

            var names = new HashSet<string>();
            for (int ch = 11; ch <= 20; ch++)
            {
                var af = Defs.ChapterAffixOf(ch);
                Assert.IsNotNull(af, $"Chapter {ch} missing affix");
                Assert.IsTrue(names.Add(af.Name), $"Duplicate affix name {af.Name}");
                Assert.IsFalse(string.IsNullOrEmpty(af.ShortTag), $"Chapter {ch} affix missing ShortTag");
                Assert.IsFalse(string.IsNullOrEmpty(af.Desc), $"Chapter {ch} affix missing Desc");
                Assert.IsFalse(string.IsNullOrEmpty(af.Hint), $"Chapter {ch} affix missing Hint");

                int firstStage = (ch - 1) * 10 + 1;
                int lastStage = ch * 10;
                Assert.AreEqual(af.Name, Defs.Level(firstStage).Affix.Name);
                Assert.AreEqual(af.Name, Defs.Level(lastStage).Affix.Name);
            }

            var lo = Loadout.Plain(new[] { HeroId.QinMing, HeroId.GongSun, HeroId.LuJunyi, HeroId.WuYong });
            lo.Atk = 1500f;
            var b = new Battle(2026, lo.Lineup, Defs.Level(171), lo);
            b.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.LuJunyi, Star = 3, Cd = 0.05f };
            RunSim(b, 20f);
            bool sawShockOrDamage = b.Kills > 0;
            foreach (var e in b.Enemies)
                if (e.ShockT > 0f || e.Hp < e.MaxHp) { sawShockOrDamage = true; break; }
            Assert.IsTrue(sawShockOrDamage, "Chapter 18 storm affix battle should run cleanly and deal damage/shock");
        }

        [Test]
        public void P1_CenturionBanner_TriggersOnceAtStage100AndPersists()
        {
            var s = Meta.NewSave(1000);
            s.Cleared = 99;
            Assert.IsFalse(Meta.ShouldShowCenturionBanner(s), "Should not show Centurion banner before Stage 100");

            s.Cleared = 100;
            Assert.IsTrue(Meta.ShouldShowCenturionBanner(s), "Should trigger Centurion banner once Stage 100 is cleared");

            Meta.MarkCenturionBannerShown(s);
            Assert.IsFalse(Meta.ShouldShowCenturionBanner(s), "Centurion banner must be strictly one-time");
            Assert.AreNotEqual(0, s.GuideFlags & Meta.GF_CenturionBanner);
        }

        [Test]
        public void P2_HeroLv35AndLv45Breakthroughs_BoostEndgameWithoutAlteringLv30()
        {
            Assert.AreEqual(9, Meta.UnlockLv.Length);
            Assert.AreEqual(35, Meta.UnlockLv[7]);
            Assert.AreEqual(45, Meta.UnlockLv[8]);
            Assert.IsTrue(Meta.Talent(HeroId.LuJunyi, 7).Contains("星核破境"));
            Assert.IsTrue(Meta.Talent(HeroId.LuJunyi, 8).Contains("星穹终焉"));

            var s30 = Meta.ExpectedSave(100);
            s30.Lineup = new[] { (int)HeroId.LuJunyi, (int)HeroId.WuYong, (int)HeroId.QinMing, (int)HeroId.GongSun };
            s30.HeroLv[(int)HeroId.LuJunyi] = 30;
            var lo30 = Meta.BuildLoadout(s30);
            Assert.IsFalse(lo30.HeroBreak35[(int)HeroId.LuJunyi]);
            Assert.IsFalse(lo30.HeroBreak45[(int)HeroId.LuJunyi]);

            s30.HeroLv[(int)HeroId.LuJunyi] = 35;
            var lo35 = Meta.BuildLoadout(s30);
            Assert.IsTrue(lo35.HeroBreak35[(int)HeroId.LuJunyi]);
            Assert.IsFalse(lo35.HeroBreak45[(int)HeroId.LuJunyi]);

            s30.HeroLv[(int)HeroId.LuJunyi] = 45;
            var lo45 = Meta.BuildLoadout(s30);
            Assert.IsTrue(lo45.HeroBreak35[(int)HeroId.LuJunyi]);
            Assert.IsTrue(lo45.HeroBreak45[(int)HeroId.LuJunyi]);

            var b30 = new Battle(101, lo30.Lineup, Defs.Level(101), lo30);
            var b45 = new Battle(101, lo45.Lineup, Defs.Level(101), lo45);
            b30.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.LuJunyi, Star = 4, Cd = 0.05f };
            b45.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.LuJunyi, Star = 4, Cd = 0.05f };
            float dmg30 = RunSimTotalDmg(b30, 18f);
            float dmg45 = RunSimTotalDmg(b45, 18f);
            Assert.Greater(dmg45, dmg30 * 1.15f,
                $"Lv.45 hero (dmg={dmg45:0}) must significantly out-damage Lv.30 (dmg={dmg30:0})");
        }

        [Test]
        public void P2_Post100Cosmetics_Marshal120AndTaiE150_UnlockEquipSynergyAndCombat()
        {
            Assert.AreEqual(5, Meta.LordSkinCount);
            Assert.AreEqual(5, Meta.WeaponSkinCount);
            Assert.AreEqual("星际大村长", Meta.LordSkins[4].Name);
            Assert.AreEqual(120, Meta.LordSkins[4].FreeStage);
            Assert.AreEqual(4, Meta.LordSkins[4].SynergyWeaponId);
            Assert.AreEqual("星核太阿杖", Meta.WeaponSkins[4].Name);
            Assert.AreEqual(150, Meta.WeaponSkins[4].FreeStage);

            var s = Meta.ExpectedSave(119);
            s.Cleared = 119;
            s.Ingots = 0;
            Assert.IsFalse(Meta.CanFreeUnlockLordSkin(s, 4));
            Assert.IsFalse(Meta.CanFreeUnlockWeaponSkin(s, 4));

            s.Cleared = 120;
            Assert.IsTrue(Meta.CanFreeUnlockLordSkin(s, 4));
            Assert.IsTrue(Meta.UnlockLordSkin(s, 4));
            Assert.IsTrue(Meta.EquipLordSkin(s, 4));

            s.Cleared = 150;
            Assert.IsTrue(Meta.CanFreeUnlockWeaponSkin(s, 4));
            Assert.IsTrue(Meta.UnlockWeaponSkin(s, 4));
            Assert.IsTrue(Meta.EquipWeaponSkin(s, 4));

            var lo = Meta.BuildLoadout(s);
            Assert.AreEqual(4, lo.LordSkin);
            Assert.AreEqual(4, lo.WeaponSkin);

            var b = new Battle(777, lo.Lineup, Defs.Level(121), lo);
            b.Wall = b.WallMax = 1e9f;
            b.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.LuJunyi, Star = 3, Cd = 0.05f };
            b.Enemies.Add(new Enemy { Id = 9999, Def = Defs.Enemy(EnemyKind.Boss), Pos = new V2(0f, -1.5f), Hp = 1e9f, MaxHp = 1e9f });
            int lordAvatarCasts = 0;
            for (int i = 0; i < 1200 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; i++)
            {
                if (b.Phase == Phase.Choosing && b.Choices != null && b.Choices.Length > 0) b.Pick(0);
                else if (b.Phase == Phase.Reels) b.ApplyReels(b.SpinReels());
                b.Update(0.05f);
                foreach (var ev in b.Events)
                    if (ev.Type == Ev.LordAvatar && ev.Slot == 4) lordAvatarCasts++;
            }
            Assert.GreaterOrEqual(lordAvatarCasts, 1, $"Marshal LordSkin (Id=4) avatar ultimate should trigger (LordCasts={b.LordCasts}, LordCd={lo.LordCd:0.0}s)");
        }

        [Test]
        public void P2_GodForgeT11Plus_2_4_6PieceResonance_AppliesCleanly()
        {
            var s = Meta.ExpectedSave(105);
            for (int slot = 0; slot < Meta.Equips.Length; slot++)
            {
                var eq = Meta.GetEquipped(s, slot);
                Assert.IsNotNull(eq);
                eq.Tier = 10;
            }
            Assert.AreEqual(0, Meta.GodForgeEquippedCount(s));
            Assert.AreEqual(0, Meta.GodForgeResonanceTier(s));
            var lo0 = Meta.BuildLoadout(s);
            Assert.AreEqual(1f, lo0.ReactionDmgMul, 0.001f);
            Assert.AreEqual(0f, lo0.Star4WallHealPct, 0.001f);

            Meta.GetEquipped(s, 0).Tier = 11;
            Meta.GetEquipped(s, 1).Tier = 12;
            Assert.AreEqual(2, Meta.GodForgeEquippedCount(s));
            Assert.AreEqual(1, Meta.GodForgeResonanceTier(s));
            var lo2 = Meta.BuildLoadout(s);
            Assert.GreaterOrEqual(lo2.ReactionDmgMul, 1.19f);

            Meta.GetEquipped(s, 2).Tier = 11;
            Meta.GetEquipped(s, 3).Tier = 13;
            Assert.AreEqual(2, Meta.GodForgeResonanceTier(s));
            var lo4 = Meta.BuildLoadout(s);
            Assert.Greater(lo4.Atk, lo2.Atk * 1.10f);
            Assert.AreEqual(lo2.StartCoins + 40, lo4.StartCoins);

            Meta.GetEquipped(s, 4).Tier = 14;
            Meta.GetEquipped(s, 5).Tier = 15;
            Assert.AreEqual(3, Meta.GodForgeResonanceTier(s));
            var lo6 = Meta.BuildLoadout(s);
            Assert.GreaterOrEqual(lo6.DmgMul, lo4.DmgMul + 0.17f);
            Assert.GreaterOrEqual(lo6.Star4WallHealPct, 0.049f);
            Assert.IsTrue(Meta.GodForgeResonanceSummary(6).Contains("6/6 圆满"));
        }

        [Test]
        public void P3_EndlessMode_WeeklyRollover_Milestones_AndInfiniteWaves()
        {
            // Verify real calendar-date Monday CST week rollover parity with cunkou-api/lib/rank.js!
            Assert.AreEqual(2922, Meta.EndlessWeekOf(0));
            Assert.AreEqual(2923, Meta.EndlessWeekOf(4));
            Assert.AreEqual(2923, Meta.EndlessWeekOf(10));
            Assert.AreEqual(2924, Meta.EndlessWeekOf(11));
            Assert.AreEqual("W2971", Meta.EndlessWeekKey(344), "2026-12-11 CST must match rank.js currentWeekKey -> W2971");
            Assert.AreEqual("W2971", Meta.EndlessWeekKey(346), "Sunday 2026-12-13 CST stays in W2971");
            Assert.AreEqual(1, Meta.EndlessDaysLeftInWeek(346));
            Assert.AreEqual("W2972", Meta.EndlessWeekKey(347), "Monday 2026-12-14 CST rolls over to W2972");
            Assert.AreEqual(7, Meta.EndlessDaysLeftInWeek(347));

            var s = Meta.ExpectedSave(45);
            s.Cleared = 45;
            Assert.IsTrue(Meta.EndlessUnlocked(s));
            Meta.EnsureEndlessWeek(s, 346);
            Assert.AreEqual(Meta.EndlessFreeTriesMax, Meta.EndlessTriesLeft(s));

            int prevBattles = s.Battles;
            var r = Meta.FinishEndless(s, 346, 16, 210, new Rng(12345), out bool isNew);
            Assert.IsTrue(isNew);
            Assert.AreEqual(prevBattles + 1, s.Battles);
            Assert.AreEqual(16, s.EndlessBestWave);
            Assert.AreEqual(16, s.EndlessAllTimeWave);
            Assert.Greater(r.Get(Cur.Copper), 0);
            Assert.GreaterOrEqual(r.Drops.Count, 2, "15+ waves should drop 2 high-tier equips");
            Assert.AreEqual(3, Meta.EndlessBadge(s, 346), "Waves 5, 10, 15 should be claimable");

            var rew0 = Meta.ClaimEndlessMilestone(s, 0);
            Assert.Greater(rew0.Count, 0);
            Assert.AreEqual(2, Meta.EndlessBadge(s, 346));
            Assert.AreEqual(0, Meta.ClaimEndlessMilestone(s, 0).Count, "Cannot double-claim milestone");

            Meta.RollDay(s, 347);
            Assert.AreEqual(2972, s.EndlessWeek);
            Assert.AreEqual(0, s.EndlessBestWave);
            Assert.AreEqual(0, s.EndlessClaimed);
            Assert.AreEqual(16, s.EndlessAllTimeWave, "All-time personal record must survive weekly reset");

            s.EndlessTries = Meta.EndlessFreeTriesMax;
            Assert.IsTrue(Meta.CanAdEndlessTry(s));
            Assert.IsTrue(Meta.AddAdEndlessTry(s));
            Assert.AreEqual(1, Meta.EndlessTriesLeft(s));
            s.EndlessTries++;
            Assert.IsTrue(Meta.AddAdEndlessTry(s));
            s.EndlessTries++;
            Assert.IsFalse(Meta.CanAdEndlessTry(s), "Should cap at EndlessAdTriesMax=2");

            var st = Defs.EndlessStage(2);
            Assert.AreEqual(StageMode.Endless, st.Mode);
            Assert.IsNotNull(st.Affix);
            var lo = Meta.BuildLoadout(s);
            var b = new Battle(99, lo.Lineup, st, lo);
            var bot = new Bot(99);
            for (int i = 0; i < 600 && b.Phase != Phase.Defeat && b.Phase != Phase.Victory; i++)
            {
                bot.Step(b, 0.05f);
                b.Update(0.05f);
            }
            Assert.GreaterOrEqual(b.Kills, 1, "Endless battle should spawn enemies and record kills cleanly");
            Assert.GreaterOrEqual(b.EndlessClearedWaves, 1, "Stage-45 squad should clear at least Wave 1 of uniform Endless");
        }

        static float RunSimTotalDmg(Battle b, float seconds)
        {
            float sum = 0f;
            int steps = (int)(seconds / 0.05f);
            for (int i = 0; i < steps && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; i++)
            {
                if (b.Phase == Phase.Choosing && b.Choices != null && b.Choices.Length > 0)
                    b.Pick(0);
                else if (b.Phase == Phase.Reels)
                    b.ApplyReels(b.SpinReels());
                b.Update(0.05f);
                foreach (var ev in b.Events)
                    if (ev.Type == Ev.Damage) sum += ev.Value;
            }
            return sum;
        }

        static void RunSim(Battle b, float seconds)
        {
            int steps = (int)(seconds / 0.05f);
            for (int i = 0; i < steps && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; i++)
            {
                if (b.Phase == Phase.Choosing && b.Choices != null && b.Choices.Length > 0)
                    b.Pick(0);
                else if (b.Phase == Phase.Reels)
                    b.ApplyReels(b.SpinReels());
                b.Update(0.05f);
            }
        }
    }
}
