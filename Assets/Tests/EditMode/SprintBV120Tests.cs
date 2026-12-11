using System.IO;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    public sealed class SprintBV120Tests
    {
        static SaveData Fresh(int cleared = 8)
        {
            var s = Meta.NewSave(0);
            s.Cleared = cleared;
            s.Selected = cleared + 1;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            return s;
        }

        [Test]
        public void B0_LuxuryPillKitAssets_AllSevenExistInResourcesArtUi()
        {
            string uiDir = Path.Combine(Application.dataPath, "Resources", "Art", "ui");
            string[] pills =
            {
                "pill_obsidian.png",
                "pill_gold.png",
                "pill_crimson.png",
                "pill_jade.png",
                "pill_azure.png",
                "pill_ivory.png",
                "pill_neutral.png",
            };
            foreach (var p in pills)
            {
                string full = Path.Combine(uiDir, p);
                Assert.IsTrue(File.Exists(full), $"Missing luxury 9-slice pill asset: {full}");
                Assert.Greater(new FileInfo(full).Length, 4096, $"Pill asset looks corrupt/empty: {full}");
            }
        }

        [Test]
        public void B2_Star4MasterForms_AllEightHeroesMappedAndFilesExist()
        {
            HeroId[] carries =
            {
                HeroId.HuaRong, HeroId.WuSong, HeroId.LinChong, HeroId.GuanSheng,
                HeroId.LingZhen, HeroId.GongSun, HeroId.LuZhiShen, HeroId.YanQing,
            };
            string artDir = Path.Combine(Application.dataPath, "Resources", "Art");
            foreach (var h in carries)
            {
                Assert.IsTrue(Defs.HasStar4Form(h), $"Expected Star4 form for {h}");
                string art = Defs.Star4Art(h);
                Assert.IsFalse(string.IsNullOrEmpty(art));
                string title = Defs.Star4Title(h);
                Assert.IsTrue(title.Contains("满星觉醒"), $"Expected 满星觉醒 title for {h}, got {title}");
                string full = Path.Combine(artDir, art + ".png");
                Assert.IsTrue(File.Exists(full), $"Missing 4-star hero sprite: {full}");
                Assert.Greater(new FileInfo(full).Length, 20000, $"4-star sprite looks corrupt/empty: {full}");
            }
            // Non-awakened heroes gracefully return false/null without throwing (WuYong upgraded to 4★ in v1.4.0 Sprint D)
            Assert.IsFalse(Defs.HasStar4Form(HeroId.KongLiang));
            Assert.IsNull(Defs.Star4Art(HeroId.KongLiang));
        }

        [Test]
        public void B1_CoopAlliesAndPreDeployedAllyAceUnitsWork()
        {
            var s = Fresh(10);
            Assert.IsTrue(Meta.CoopUnlocked(s));
            var allies = Meta.CoopAllies(s, 20261209);
            Assert.AreEqual(5, allies.Count);
            var pick = allies[0];
            Assert.Greater(pick.Power, 1000);
            Assert.AreEqual(2, pick.AceStar);

            var st = Defs.CoopStage(s.Cleared, pick.Name);
            Assert.AreEqual(StageMode.Coop, st.Mode);
            Assert.AreEqual(6, st.Waves);

            var lo = Meta.BuildLoadout(s);
            lo.CoopAllyHeroes = new[] { pick.Ace1, pick.Ace2 };
            lo.CoopAllyName = pick.Name;

            var b = new Battle(12026, lo.Lineup, st, lo);
            int allyCount = 0;
            foreach (var sl in b.Slots)
            {
                if (sl.Unit != null && sl.Unit.IsAlly)
                {
                    allyCount++;
                    Assert.AreEqual(2, sl.Unit.Star);
                }
            }
            Assert.AreEqual(2, allyCount, "Coop battle must pre-deploy 2 2-star ally ace heroes");

            // Coop victory rewards include GearBox, RefineStone and Hammer
            var winRw = Meta.BattleRewards(s, st, true, 6, 0.9f, 0, new Rng(77));
            Assert.GreaterOrEqual(winRw.Get(Cur.GearBox), 1);
            Assert.GreaterOrEqual(winRw.Get(Cur.Refine), 2);
            Assert.GreaterOrEqual(winRw.Get(Cur.Hammer), 1);
        }

        [Test]
        public void B1_ChivalryDividendIsDailyIdempotentAndUnlocksAtStage5()
        {
            var s = Fresh(3);
            Assert.IsFalse(Meta.CoopUnlocked(s));
            Assert.IsFalse(Meta.CanClaimChivalryDividend(s, 100));
            Assert.IsNull(Meta.ClaimChivalryDividend(s, 100));

            s.Cleared = 5;
            Assert.IsTrue(Meta.CoopUnlocked(s));
            Assert.IsTrue(Meta.CanClaimChivalryDividend(s, 100));
            int tokensBefore = s.Tokens;
            int ingotsBefore = s.Ingots;
            int stonesBefore = s.RefineStones;

            var got = Meta.ClaimChivalryDividend(s, 100);
            Assert.IsNotNull(got);
            Assert.AreEqual(tokensBefore + 1, s.Tokens);
            Assert.Greater(s.Ingots, ingotsBefore);
            Assert.AreEqual(stonesBefore + 1, s.RefineStones);

            // Second claim on same day blocked
            Assert.IsFalse(Meta.CanClaimChivalryDividend(s, 100));
            Assert.IsNull(Meta.ClaimChivalryDividend(s, 100));

            // Next day opens again
            Assert.IsTrue(Meta.CanClaimChivalryDividend(s, 101));
        }

        [Test]
        public void B3_AutoEquipOptimalEquipsBestGearAndBestTotemsInOneTap()
        {
            var s = Fresh(12);
            var rng = new Rng(20261209);
            // Put weak rarity-1 and strong rarity-4 totems into slot 0, and strong equip into bag
            var weak = Meta.RollTotem(s, 1, rng, 0);
            var strong1 = Meta.RollTotem(s, 3, rng, 0);
            var strong2 = Meta.RollTotem(s, 4, rng, 0);
            Meta.ToggleInlayTotem(s, weak.Id); // only weak equipped initially

            var betterGear = Meta.CreateEquip(s, 0, 5, 4, rng, true);
            Assert.IsNotNull(betterGear);
            Assert.IsTrue(Meta.HasAnyBetterEquip(s));
            Assert.IsTrue(Meta.HasAnyBetterTotem(s));

            var res = Meta.AutoEquipOptimal(s);
            Assert.IsTrue(res.Changed);
            Assert.GreaterOrEqual(res.EquipChanges, 1);
            Assert.GreaterOrEqual(res.TotemChanges, 1);
            Assert.Greater(res.PowerAfter, res.PowerBefore);
            Assert.AreEqual(betterGear.Id, Meta.GetEquipped(s, 0).Id);
            Assert.IsTrue(Meta.IsTotemEquipped(s, strong2.Id));
            Assert.IsTrue(Meta.IsTotemEquipped(s, strong1.Id));

            // Running a second time is idempotent
            var res2 = Meta.AutoEquipOptimal(s);
            Assert.IsFalse(res2.Changed);
        }

        [Test]
        public void B3_AutoEquipOptimal_ClearsStaleSocketsAndPreventsDuplicateTotemExploit()
        {
            var s = Fresh(12);
            var rng = new Rng(20261210);
            s.Totems.Clear();
            s.TotemEquipped = new int[Meta.TotemTotalSockets];
            var single = Meta.RollTotem(s, 3, rng, 0);
            // Put the single totem into socket 1 while socket 0 is empty ([0, single])
            s.TotemEquipped[1] = single.Id;

            var res = Meta.AutoEquipOptimal(s);
            Assert.IsFalse(res.Changed, "Exact same valid totem set should not cause phantom swaps or duplicates");

            // Verify no duplicate totem IDs exist anywhere in TotemEquipped
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (var id in s.TotemEquipped)
            {
                if (id <= 0) continue;
                Assert.IsTrue(seen.Add(id), $"Duplicate totem id {id} detected in TotemEquipped!");
            }

            // Force a stale duplicate [single, single] and confirm AutoEquipOptimal heals it cleanly to [single, 0]
            s.TotemEquipped[0] = single.Id;
            s.TotemEquipped[1] = single.Id;
            var healed = Meta.AutoEquipOptimal(s);
            Assert.IsTrue(healed.Changed);
            Assert.AreEqual(single.Id, s.TotemEquipped[0]);
            Assert.AreEqual(0, s.TotemEquipped[1]);

            // Non-sorted optimal pair [weak, strong] must NOT trigger phantom swap/toast
            var weak = Meta.RollTotem(s, 1, rng, 0);
            s.TotemEquipped[0] = weak.Id;
            s.TotemEquipped[1] = single.Id;
            var res3 = Meta.AutoEquipOptimal(s);
            Assert.IsFalse(res3.Changed, "Already-optimal totem set in different socket order must not phantom-swap");
        }

        [Test]
        public void B1_CoopAllyLoadoutFloor_ScalesUnownedAllyHeroToLineupAvgLevel()
        {
            var s = Fresh(12);
            s.HeroLv[(int)HeroId.HuaRong] = 12;
            s.HeroLv[(int)HeroId.WuSong] = 12;
            s.HeroLv[(int)HeroId.LinChong] = 12;
            s.HeroLv[(int)HeroId.LingZhen] = 12;
            s.Lineup = new[] { (int)HeroId.WuSong, (int)HeroId.HuaRong, (int)HeroId.LinChong, (int)HeroId.LingZhen };
            s.HeroLv[(int)HeroId.GuanSheng] = 0; // Unowned

            var lo = Meta.BuildLoadout(s);
            var ally = new CoopAllySnapshot { Id = "test", Name = "兄台", Ace1 = HeroId.GuanSheng, Ace2 = HeroId.WuSong, AceStar = 2 };
            Meta.ApplyCoopAllyLoadout(lo, s, ally);
            Assert.GreaterOrEqual(lo.Lv[(int)HeroId.GuanSheng], 12);
            Assert.Greater(lo.HeroDmg[(int)HeroId.GuanSheng], Meta.HeroDmg(1));
        }

        [Test]
        public void B3_MeritQuoteGeneratesWittyNonEmptyDigestForMainAndCoop()
        {
            var mainSt = Defs.Level(8);
            string q1 = Meta.BuildMeritQuote(HeroId.WuSong, 0.74f, mainSt);
            Assert.IsTrue(q1.Contains("武教练") && q1.Contains("74%"), q1);

            var coopSt = Defs.CoopStage(10, "村东头·硬核武教练");
            string q2 = Meta.BuildMeritQuote(HeroId.HuaRong, 0.52f, coopSt, "村东头·硬核武教练");
            Assert.IsTrue(q2.Contains("邻村驰援") && q2.Contains("华木匠") && q2.Contains("52%"), q2);
        }
    }
}
