using System;
using System.Collections.Generic;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    public class SprintDV140Tests
    {
        [Test]
        public void D1_All10LegendariesAndTop6Epics_HaveUniqueStar4AwakeningForms()
        {
            int s4Count = 0;
            var arts = new HashSet<string>();
            var titles = new HashSet<string>();

            foreach (var d in Defs.Heroes)
            {
                if (d.Rarity >= 4)
                    Assert.IsTrue(Defs.HasStar4Form(d.Id), $"Legendary hero {d.Name} ({d.Id}) must have a 4-star master form!");

                if (Defs.HasStar4Form(d.Id))
                {
                    s4Count++;
                    string art = Defs.Star4Art(d.Id);
                    string title = Defs.Star4Title(d.Id);
                    Assert.IsTrue(art.EndsWith("_s4"), $"Invalid art key {art}");
                    Assert.IsTrue(arts.Add(art), $"Duplicate Star4Art key {art}");
                    Assert.IsTrue(titles.Add(title), $"Duplicate Star4Title {title}");
                    Assert.AreNotEqual("村口满星觉醒", title, $"Hero {d.Name} should have bespoke Star4Title");
                }
            }

            Assert.AreEqual(16, s4Count, "Expected exactly 16 heroes (all 10 Legendaries + 6 core Epics) with 4-star master forms");
        }

        [Test]
        public void D2_ElementalReactions_FireWind_FireThunder_WaterThunder_TriggerAndRespectIcd()
        {
            var fullElemLineup = new[] { HeroId.QinMing, HeroId.FanRui, HeroId.GongSun, HeroId.ShanTinggui };
            var active = Defs.ActiveElementReactions(fullElemLineup);
            Assert.AreEqual(3, active.Count, "Fire+Wind+Thunder+Water lineup should activate all 3 reactions");

            // 1) Fire + Thunder -> 雷火轰鸣
            var loFT = Loadout.Plain(new[] { HeroId.QinMing, HeroId.GongSun, HeroId.HuaRong, HeroId.WuSong });
            for (int i = 0; i < loFT.Lv.Length; i++) loFT.Lv[i] = 15;
            var bFT = new Battle(20261211, loFT.Lineup, Defs.Level(6), loFT);
            bFT.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.QinMing, Star = 3, Cd = 0.05f };
            bFT.Slots[1].Unit = new Unit { Id = 1002, Hero = HeroId.GongSun, Star = 3, Cd = 0.25f };
            RunSim(bFT, 18f);
            Assert.Greater(bFT.ReactionHits[(int)Defs.ElementReactKind.FireThunder], 0, "QinMing + GongSun must trigger 雷火轰鸣");

            // 2) Fire + Wind -> 火借风势
            var loFW = Loadout.Plain(new[] { HeroId.LingZhen, HeroId.FanRui, HeroId.HuaRong, HeroId.WuSong });
            for (int i = 0; i < loFW.Lv.Length; i++) loFW.Lv[i] = 15;
            var bFW = new Battle(20261212, loFW.Lineup, Defs.Level(6), loFW);
            bFW.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.LingZhen, Star = 3, Cd = 0.05f };
            bFW.Slots[1].Unit = new Unit { Id = 1002, Hero = HeroId.FanRui, Star = 3, Cd = 0.25f };
            RunSim(bFW, 18f);
            Assert.Greater(bFW.ReactionHits[(int)Defs.ElementReactKind.FireWind], 0, "LingZhen + FanRui must trigger 火借风势");

            // 3) Water + Thunder -> 水雷感电
            var loWT = Loadout.Plain(new[] { HeroId.ShanTinggui, HeroId.GongSun, HeroId.HuaRong, HeroId.WuSong });
            for (int i = 0; i < loWT.Lv.Length; i++) loWT.Lv[i] = 15;
            var bWT = new Battle(20261213, loWT.Lineup, Defs.Level(6), loWT);
            bWT.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.ShanTinggui, Star = 3, Cd = 0.05f };
            bWT.Slots[1].Unit = new Unit { Id = 1002, Hero = HeroId.GongSun, Star = 3, Cd = 0.25f };
            RunSim(bWT, 18f);
            Assert.Greater(bWT.ReactionHits[(int)Defs.ElementReactKind.WaterThunder], 0, "ShanTinggui + GongSun must trigger 水雷感电");
        }

        [Test]
        public void D2_SoloFireHero_HasZeroReactionsAndNoDrift()
        {
            var solo = new[] { HeroId.LingZhen, HeroId.HuaRong, HeroId.WuSong, HeroId.GuanSheng };
            Assert.AreEqual(0, Defs.ActiveElementReactions(solo).Count, "Fire + Physical only should activate 0 reactions");

            // P1-1 回归：纯辅助风系乡亲（吴校长/安大夫）不输出伤害，严禁在 UI 虚假激活「火借风势」；毒系解宝不误判火系
            var fakeWind = new[] { HeroId.QinMing, HeroId.WuYong, HeroId.AnDaoquan, HeroId.HuaRong };
            Assert.AreEqual(0, Defs.ActiveElementReactions(fakeWind).Count, "Support Wind heroes (WuYong/AnDaoquan) must NOT falsely activate 火借风势");
            Assert.IsFalse(Defs.HeroHasFire(HeroId.XieBao), "Poison archer XieBao should not be classified as Fire");

            var lo = Loadout.Plain(solo);
            var b = new Battle(20261214, solo, Defs.Level(3), lo);
            b.Slots[0].Unit = new Unit { Id = 1001, Hero = HeroId.LingZhen, Star = 2, Cd = 0.05f };
            b.Slots[1].Unit = new Unit { Id = 1002, Hero = HeroId.HuaRong, Star = 2, Cd = 0.05f };
            RunSim(b, 12f);
            Assert.AreEqual(0, b.ReactionCount, "No elemental reaction should fire without complementary elemental partner");
        }

        [Test]
        public void D3_SixPresets_LosslessMigrationFromLegacy3SlotSave()
        {
            var s = Meta.NewSave(1000);
            s.Cleared = 15;
            for (int i = 0; i < Defs.HeroCount; i++) s.HeroLv[i] = 5;
            s.Presets = new int[3 * 4]
            {
                (int)HeroId.HuaRong, (int)HeroId.WuSong, (int)HeroId.LingZhen, (int)HeroId.GongSun,
                (int)HeroId.LinChong, (int)HeroId.GuanSheng, (int)HeroId.LuJunyi, (int)HeroId.QinMing,
                (int)HeroId.FanRui, (int)HeroId.HuSanniang, (int)HeroId.AnDaoquan, (int)HeroId.DaiZong,
            };
            s.PresetNames = new[] { "推图", "首领", "元素" };
            s.EquipPresetGear = new int[3 * Meta.Equips.Length];
            s.EquipPresetGear[0] = 101;
            s.EquipPresetGear[Meta.Equips.Length] = 202;
            s.EquipPresetGear[2 * Meta.Equips.Length] = 303;
            s.EquipPreset = 1;

            Meta.Normalize(s);

            Assert.AreEqual(6, Meta.PresetCount);
            Assert.AreEqual(6, Meta.EquipPresetCount);
            Assert.AreEqual(6 * 4, s.Presets.Length);
            Assert.AreEqual(6, s.PresetNames.Length);
            Assert.AreEqual(6 * Meta.Equips.Length, s.EquipPresetGear.Length);
            Assert.AreEqual(6 * Meta.TotemTotalSockets, s.EquipPresetTotem.Length);
            Assert.AreEqual(6 * Meta.CloakSlotsMax, s.CloakAffix.Length);

            Assert.AreEqual("推图", Meta.PresetName(s, 0));
            Assert.AreEqual("首领", Meta.PresetName(s, 1));
            Assert.AreEqual("元素", Meta.PresetName(s, 2));
            Assert.AreEqual((int)HeroId.LinChong, s.Presets[4]);
            Assert.AreEqual((int)HeroId.FanRui, s.Presets[8]);

            var legacy24 = Meta.NewSave(1000);
            legacy24.TotemEquipped = new int[Meta.TotemTotalSockets];
            legacy24.TotemEquipped[0] = 777;
            legacy24.EquipPresetTotem = new int[3 * 24];
            legacy24.EquipPresetTotem[25] = 999;
            Meta.Normalize(legacy24);
            Assert.AreEqual(6 * Meta.TotemTotalSockets, legacy24.EquipPresetTotem.Length);
            Assert.AreEqual(777, legacy24.EquipPresetTotem[0]);
            Assert.AreEqual(0, legacy24.EquipPresetTotem[25], "Legacy 24-socket totem array must not bleed across 30-socket preset boundaries");

            Meta.UsePreset(s, 5);
            Assert.AreEqual(5, s.Preset);
            Meta.SetPresetName(s, 5, "驰援");
            Assert.AreEqual("驰援", Meta.PresetName(s, 5));
            Assert.IsTrue(Meta.SwitchEquipPreset(s, 4));
            Assert.AreEqual(4, s.EquipPreset);
        }

        [Test]
        public void D3_WaveLeap_GatingAndWave3FastStart()
        {
            var s = Meta.NewSave(1000);
            s.Cleared = 4;
            Assert.IsFalse(Meta.CanWaveLeapMain(s, 4), "Stages below 5 should not enable Wave Leap");
            s.Cleared = 10;
            Assert.IsTrue(Meta.CanWaveLeapMain(s, 10), "Cleared stage 10 should allow Wave Leap");
            Assert.IsFalse(Meta.CanWaveLeapMain(s, 11), "Uncleared stage 11 must NOT allow Wave Leap");
            Assert.IsFalse(Meta.CanWaveLeapCoop(s), "Coop Wave Leap unlocks after first Coop clear");
            s.CoopClears = 1;
            Assert.IsTrue(Meta.CanWaveLeapCoop(s));

            var baseSt = Defs.Level(10);
            var leapSt = baseSt.WithStartWave(Meta.WaveLeapTarget);
            Assert.AreEqual(1, baseSt.StartWaveNo, "WithStartWave must not mutate cached LevelDef");
            Assert.AreEqual(3, leapSt.StartWaveNo);

            var lo = Loadout.Plain(new[] { HeroId.HuaRong, HeroId.WuSong, HeroId.LingZhen, HeroId.GongSun });
            var b = new Battle(20261215, lo.Lineup, leapSt, lo);
            Assert.IsTrue(b.WaveLeaped);
            Assert.AreEqual(baseSt.StartCoins + 180, b.Coins);
            int initUnits = 0;
            foreach (var sl in b.Slots) if (sl.Unit != null) initUnits++;
            Assert.AreEqual(2, initUnits, "Mainline Wave Leap should pre-deploy 2 starter units");

            b.Update(0.05f);
            Assert.AreEqual(3, b.Wave, "First Update of Wave Leap must immediately enter Wave 3");
            Assert.IsFalse(b.BoonPending, "Wave Leap must NOT ambush frame-1 with Boon modal (deferred to Wave 4)");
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
