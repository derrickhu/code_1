using System;
using System.Collections.Generic;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.1.0 Sprint A「水浒有声 · 爽感跃迁版」全功能与数值红线回归门禁：
    /// 1) L4 六大职业通用阵营词条（12张）池规则、每轮最多1张上限与跨好汉生效；
    /// 2) 百人斩实时连击（10/30/60/100 跨档事件 + 暴击+6%/10%/15% 狂热 + 断连衰减）；
    /// 3) 第 3 波「智多星锦囊」局内随机天胡三选一（草船借箭12s 8折+30%攻速 / 梁山聚义2低星+1星 / 火烧连营20s暴击24%灼烧溅射）；
    /// 4) 城墙角楼「滚木天火」主动救场（L3+解锁、首次免费清屏、次次广告+35%墙血、18s冷却）；
    /// 5) 图腾洗炼防坑二选一（RollRefineCandidate 不覆盖原词条 + ApplyRefineCandidate + 15次吉运自选保底）；
    /// 6) 存档向后兼容（旧档 VoiceMuted=0 默认开启武将语音，LowPerf=0 默认标准画质）；
    /// 7) P-8 敌怪数值红线守卫（全体官军物抗 <= 50%，杜绝免疫数值墙）。
    /// </summary>
    public sealed class SprintAV110Tests
    {
        [Test]
        public void L4_RoleGenericCampPerks_Count12_AppliesToAllMatchingRoleHeroes_AndMaxOnePerOffer()
        {
            var genericPerks = Defs.RoleGenericPerks;
            Assert.AreEqual(12, genericPerks.Length, "应存在 6 大职业 × 2 = 12 张 L4 职业通用阵营词条");

            // 全部 12 张阵营卡严格遵守单行排版宽 <= 9.8 防折行门禁
            foreach (var p in genericPerks)
            {
                Assert.IsTrue(p.RoleGeneric);
                Assert.AreSame(p, Defs.Perk(p.Id), $"Defs.Perk 应能查到阵营卡 {p.Id}");
                foreach (var line in p.Desc.Split('\n'))
                {
                    float units = 0f;
                    foreach (char ch in line.Trim())
                        units += ch == ' ' ? 0.30f : ch < 128 ? 0.55f : 1.0f;
                    Assert.LessOrEqual(units, 9.8f, $"阵营卡「{p.Name}」单行过长({units:F1}>9.8)：「{line}」");
                }
            }

            var lineup = new[] { HeroId.HuaRong, HeroId.ZhangQing, HeroId.WuSong, HeroId.WuYong };
            var b = new Battle(1101, lineup, Defs.Level(5));
            float huaBase = b.Stat(HeroId.HuaRong, Eff.Speed);
            float zhangBase = b.Stat(HeroId.ZhangQing, Eff.Speed);
            float wuBase = b.Stat(HeroId.WuSong, Eff.Speed);

            // 手动装入神射营「连珠箭阵」：两位射手同时获得 +22% 攻速，战士不受影响
            var archerPerk = Defs.Perk("gen_archer_1");
            Assert.IsNotNull(archerPerk);
            Assert.IsTrue(archerPerk.RoleGeneric && archerPerk.GenericRole == Role.Archer);
            b.Perks[archerPerk.Id] = 1;
            b.RebuildStats();

            Assert.Greater(b.Stat(HeroId.HuaRong, Eff.Speed), huaBase + 0.20f, "花荣应享有神射营攻速加成");
            Assert.Greater(b.Stat(HeroId.ZhangQing, Eff.Speed), zhangBase + 0.20f, "张清应同步享有神射营攻速加成");
            Assert.AreEqual(wuBase, b.Stat(HeroId.WuSong, Eff.Speed), 1e-4f, "战士武松不应错误吃射手营加成");

            // 场上先部署好汉并完成首次强化后，连续抽 40 轮强化三选一：每轮最多出现 1 张阵营通用卡，且只出阵容已拥有职业
            var b2 = new Battle(1102, lineup, Defs.Level(5));
            b2.Coins = 99999;
            b2.Slots[0].Unit = new Unit { Id = 1, Hero = HeroId.HuaRong, Star = 2 };
            b2.Slots[1].Unit = new Unit { Id = 2, Hero = HeroId.WuSong, Star = 2 };
            b2.Slots[2].Unit = new Unit { Id = 3, Hero = HeroId.WuYong, Star = 1 };
            b2.Enhances = 2;
            int genericSeen = 0;
            for (int r = 0; r < 40; r++)
            {
                b2.Phase = Phase.Running;
                b2.Enhance();
                int genInOffer = 0;
                foreach (var c in b2.Choices)
                {
                    if (!c.RoleGeneric) continue;
                    genInOffer++;
                    genericSeen++;
                    Assert.IsTrue(c.GenericRole == Role.Archer || c.GenericRole == Role.Fighter || c.GenericRole == Role.Support,
                        $"抽出的通用卡职业 {c.GenericRole} 必须在当前上阵阵容中");
                }
                Assert.LessOrEqual(genInOffer, 1, "单次三选一最多只应出现 1 张 L4 阵营通用卡，避免稀释本命流派");
                b2.Phase = Phase.Running;
            }
            Assert.Greater(genericSeen, 0, "40 轮强化中应能稳定抽到 L4 职业阵营通用卡");
        }

        [Test]
        public void ComboSystem_Milestones10_30_60_100_CritFrenzy_AndWindowDecay()
        {
            var b = new Battle(1103, new[] { HeroId.HuaRong, HeroId.WuSong, HeroId.LingZhen, HeroId.WuYong }, Defs.Level(3));
            var sold = Defs.Enemy(EnemyKind.Soldier);
            int milestoneEvents = 0;
            int lastTier = 0;

            for (int i = 0; i < 32; i++)
            {
                var en = new Enemy { Id = 5000 + i, Def = sold, Hp = 1f, MaxHp = 10f, Pos = new V2(0, 1f) };
                b.Enemies.Add(en);
                b.Events.Clear();
                b.Update(0.01f);
                // 模拟快速连杀（借助城墙救援/高伤直斩）
                en.Hp = 0f;
                // 通过直接触发 WallRescue 或 Deal：使用 TriggerWallRescue 批量击杀验证事件链
            }
            // 使用真实批量击杀路径（TriggerWallRescue 对场上 35 名残血敌军一击清屏，必跨 10 斩 & 30 斩两档）
            var b2 = new Battle(1104, new[] { HeroId.HuaRong, HeroId.WuSong, HeroId.LingZhen, HeroId.WuYong }, Defs.Level(3));
            b2.Wave = 3;
            for (int i = 0; i < 35; i++)
                b2.Enemies.Add(new Enemy { Id = 6000 + i, Def = sold, Hp = 1f, MaxHp = 10f, Pos = new V2(-2f + (i % 5), 1f + (i / 5) * 0.4f) });
            b2.Events.Clear();
            Assert.IsTrue(b2.TriggerWallRescue(false));
            foreach (var ev in b2.Events)
            {
                if (ev.Type == Ev.ComboMilestone)
                {
                    milestoneEvents++;
                    lastTier = ev.Slot;
                }
            }
            Assert.GreaterOrEqual(b2.Combo, 35, "连杀 35 名敌军应累积 >= 35 连斩");
            Assert.AreEqual(2, b2.ComboTier, "35 连斩应进入第 2 档（30斩·势如破竹）");
            Assert.GreaterOrEqual(milestoneEvents, 2, "跨越 10 斩与 30 斩应依次触发 2 次 ComboMilestone 事件");
            Assert.AreEqual(2, lastTier);
            Assert.Greater(b2.ComboFrenzyT, 0f, "跨档后应激活 5 秒暴击狂热（+12%暴击）");

            // 超过 ComboWindowSec 未击杀后连击清零
            for (int t = 0; t < 40; t++) b2.Update(0.1f);
            Assert.AreEqual(0, b2.Combo, "超过连击窗口未击杀应归零");
            Assert.AreEqual(0, b2.ComboTier);
        }

        [Test]
        public void ZhiduoxingBoon_CheapHaste_FreeStarUp_CritBurn_AllWorkDeterministically()
        {
            var lineup = new[] { HeroId.HuaRong, HeroId.WuSong, HeroId.LingZhen, HeroId.WuYong };

            // 1) 草船借箭：12s 攻速 +30% + 召唤 8 折
            var b1 = new Battle(1105, lineup, Defs.Level(3));
            int costBefore = b1.SummonCost;
            float spdBefore = b1.HeroSpeedMul(HeroId.HuaRong);
            Assert.IsTrue(b1.PickBoon(BoonKind.CheapHaste));
            Assert.Greater(b1.BoonHasteT, 11f);
            Assert.Less(b1.SummonCost, costBefore, "草船借箭应令召唤费用享 8 折特惠");
            Assert.Greater(b1.HeroSpeedMul(HeroId.HuaRong), spdBefore * 1.25f, "草船借箭应提供显著攻速提升");

            // 2) 梁山聚义：场上最低星 2 位好汉免费 +1 星
            var b2 = new Battle(1106, lineup, Defs.Level(3));
            b2.Slots[0].Unit = new Unit { Id = 1, Hero = HeroId.HuaRong, Star = 1 };
            b2.Slots[1].Unit = new Unit { Id = 2, Hero = HeroId.WuSong, Star = 3 };
            b2.Slots[2].Unit = new Unit { Id = 3, Hero = HeroId.LingZhen, Star = 1 };
            Assert.IsTrue(b2.PickBoon(BoonKind.FreeStarUp));
            Assert.AreEqual(2, b2.Slots[0].Unit.Star, "最低星花荣应免费升为 2 星");
            Assert.AreEqual(2, b2.Slots[2].Unit.Star, "最低星凌振应免费升为 2 星");
            Assert.AreEqual(3, b2.Slots[1].Unit.Star, "高星武松不应抢占低星名额");

            // 3) 火烧连营：20s 暴击触发 24% 烈焰溅射（上限 3 目标）
            var b3 = new Battle(1107, lineup, Defs.Level(3));
            Assert.IsTrue(b3.PickBoon(BoonKind.CritBurn));
            Assert.IsTrue(b3.BoonCritBurn);
            Assert.AreEqual(BoonKind.CritBurn, b3.ActiveBoon);
        }

        [Test]
        public void WallRescue_LockedOnL1L2_FreeFirstUse_AndAdSecondUseHeals35Pct()
        {
            var lineup = new[] { HeroId.HuaRong, HeroId.WuSong, HeroId.LingZhen, HeroId.WuYong };

            // L1/L2 未解锁，避免新手早期信息过载
            var b1 = new Battle(1108, lineup, Defs.Level(1));
            Assert.IsFalse(b1.WallRescueUnlocked, "第 1 关不显示主动救场钮");
            var b2 = new Battle(1109, lineup, Defs.Level(2));
            Assert.IsFalse(b2.WallRescueUnlocked, "第 2 关不显示主动救场钮");

            // L3 第 3 波解锁：首次免费，冷却后第 2 次广告版回复 35% 墙血
            var b3 = new Battle(1110, lineup, Defs.Level(3));
            Assert.IsTrue(b3.WallRescueUnlocked, "第 3 关起解锁角楼滚木天火");
            b3.Wave = 3;
            Assert.IsTrue(b3.CanFreeWallRescue, "第 3 波应可免费释放首次天火");
            Assert.IsFalse(b3.CanAdWallRescue);
            Assert.IsTrue(b3.TriggerWallRescue(false));
            Assert.AreEqual(1, b3.WallRescueUsed);
            Assert.Greater(b3.WallRescueCd, 17f);
            Assert.IsFalse(b3.CanAdWallRescue, "冷却期间不可立即释放第二次");

            // 冷却结束且寨墙掉血至 40% 后释放广告救场，应回复 35% 最大血量
            b3.WallRescueCd = 0f;
            b3.Wall = b3.WallMax * 0.40f;
            Assert.IsTrue(b3.CanAdWallRescue);
            Assert.IsTrue(b3.TriggerWallRescue(true));
            Assert.AreEqual(2, b3.WallRescueUsed);
            Assert.GreaterOrEqual(b3.Wall, b3.WallMax * 0.74f, "广告版滚木天火应回复 35% 寨墙血量");
            Assert.IsFalse(b3.CanAdWallRescue, "每局最多 2 次（1免+1广）");
        }

        [Test]
        public void TotemRefineAntiTrap_TwoChoiceAnd15LuckFreePicker()
        {
            var s = Meta.NewSave(10000);
            s.RefineStones = 30;
            var rng = new Rng(1111);
            var t = Meta.RollTotem(s, 3, rng, 0);
            int origKind = t.Kind;

            // 1) RollRefineCandidate 只生成候选并累积吉运，绝不强行覆盖原词条！
            int cand = Meta.RollRefineCandidate(s, t.Id, rng);
            Assert.GreaterOrEqual(cand, 0);
            Assert.AreNotEqual(origKind, cand, "候选新词条应与原词条不同");
            Assert.AreEqual(origKind, t.Kind, "未确认替换前，原词条必须保持完好无损！");
            Assert.AreEqual(1, s.TotemRefineLuck, "洗炼一次应累积 1 点吉运");

            // 2) 玩家手动确认替换后生效
            Assert.IsTrue(Meta.ApplyRefineCandidate(s, t.Id, cand));
            Assert.AreEqual(cand, t.Kind);

            // 3) 累计 15 次吉运满格后可免费任选词条并清零吉运
            s.TotemRefineLuck = Meta.TotemRefineLuckMax;
            Assert.IsTrue(Meta.CanClaimRefineLuckPick(s, t));
            int stonesBefore = s.RefineStones;
            Assert.IsTrue(Meta.ApplyRefineLuckPick(s, t.Id, Meta.TotemKindLordCast));
            Assert.AreEqual(Meta.TotemKindLordCast, t.Kind, "吉运自选应精准写入目标稀有词条");
            Assert.AreEqual(0, s.TotemRefineLuck, "自选后吉运归零重计");
            Assert.AreEqual(stonesBefore, s.RefineStones, "吉运自选完全免费，不扣洗炼石");
        }

        [Test]
        public void SaveData_BackwardCompatibleDefaults_VoiceOnAndStandardPerf()
        {
            var s = Meta.NewSave(10000);
            Assert.AreEqual(0, s.VoiceMuted, "旧存档升级与新档均应默认开启武将中文配音（VoiceMuted=0）");
            Assert.AreEqual(0, s.LowPerf, "默认标准画质（LowPerf=0），流畅省电由玩家按需切换");
        }

        [Test]
        public void P8_EnemyStatRedline_NoPhysicsImmunityBrickWalls()
        {
            foreach (var e in Defs.Enemies)
            {
                Assert.LessOrEqual(e.PhysResist, 0.50f,
                    $"P-8 红线违例：敌怪「{e.Name}」物抗 {e.PhysResist:P0} 超过 50% 红线，会制造纯物理免疫数值墙！");
                Assert.Greater(e.Hp, 0f, $"敌怪「{e.Name}」血量必须为正");
                Assert.Greater(e.Speed, 0f, $"敌怪「{e.Name}」移速必须为正");
            }
        }
    }
}
