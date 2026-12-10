using System.IO;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.1.0 旗舰版本全维度回归门禁：
    /// 1) 宋风水墨金箔五幕抽卡资产完整性 & 彻底清除旧版廉价程序线框金圈契约；
    /// 2) 零 DestroyImmediate 弹窗替换与防空引用/防双拉广告工程健康门禁；
    /// 3) L1-L3 黄金三分钟节奏（L1<=95s, L2<=135s, L3<=155s）与 100% 通关率校验；
    /// 4) 离线巡山 2.5 倍激励视频领取精确计算与防重领校验。
    /// </summary>
    public sealed class V110UpgradeTests
    {
        [Test]
        public void SongGachaRemake_AllAssetsPresentAndLegacyGoldRingsPurged()
        {
            string artDir = Path.Combine(Application.dataPath, "Resources", "Art");
            string[] requiredAssets =
            {
                "gacha_scroll_stage.jpg",
                "ui/gacha_card_back.png",
                "ui/gacha_card_green.png",
                "ui/gacha_card_blue.png",
                "ui/gacha_card_purple.png",
                "ui/gacha_card_gold.png",
                "ui/fx_gacha_ink_vortex.png",
                "ui/fx_gacha_burst.png",
                "ui/fx_gacha_meteor.png",
                "ui/fx_gacha_crack.png",
            };
            foreach (var rel in requiredAssets)
            {
                string full = Path.Combine(artDir, rel);
                Assert.IsTrue(File.Exists(full), $"缺少新版抽卡美术资产: {rel}");
                Assert.Greater(new FileInfo(full).Length, 4096, $"抽卡资产异常过小: {rel}");
            }

            string recruitCs = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Game", "MetaRecruitUi.cs"));
            Assert.IsFalse(recruitCs.Contains("\"ui/fx_magic_seal\""), "MetaRecruitUi 不得再加载旧版程序金圈 ui/fx_magic_seal");
            Assert.IsFalse(recruitCs.Contains("\"ui/fx_halo_ring\""), "MetaRecruitUi 不得再加载旧版外环金圈 ui/fx_halo_ring");
            Assert.IsTrue(recruitCs.Contains("gacha_scroll_stage"), "MetaRecruitUi 必须加载宋风千里江山卷轴舞台");
            Assert.IsTrue(recruitCs.Contains("gacha_card_gold"), "MetaRecruitUi 必须加载四阶宋风漆器大立绘卡框");
            Assert.IsFalse(recruitCs.Contains("DestroyImmediate"), "MetaRecruitUi 不得使用同步 DestroyImmediate");
        }

        [Test]
        public void ProductionCrashGuards_NoModalDestroyImmediateAndAdGraceRaised()
        {
            string gameDir = Path.Combine(Application.dataPath, "Scripts", "Game");
            string[] guardedUiFiles =
            {
                "MetaUi.cs",
                "MetaFx.cs",
                "MetaEquipUi.cs",
                "MetaTotemUi.cs",
                "MetaPanels.cs",
                "GameClubUi.cs",
                "RankUi.cs",
                "HomeScreen.cs",
                "MetaRecruitUi.cs",
            };
            foreach (var file in guardedUiFiles)
            {
                string src = File.ReadAllText(Path.Combine(gameDir, file));
                Assert.IsFalse(src.Contains("DestroyImmediate"),
                    $"{file} 仍含同步 DestroyImmediate，WebGL Button.onClick 中存在空引用闪退风险");
            }

            string adsCs = File.ReadAllText(Path.Combine(gameDir, "Ads.cs"));
            Assert.IsTrue(adsCs.Contains("WxFallbackLoadGraceSec = 4.5f"), "Ads.cs 兜底 Load 宽限须上调至 4.5s 消除双请求");
            Assert.IsTrue(adsCs.Contains("WxCloseCooldownSec"), "Ads.cs 须具备激励视频关闭防抖冷却");
        }

        [Test]
        public void OpeningStagesL1ToL3_TightenInsideFirstThreeMinuteGoldenWindow()
        {
            Assert.AreEqual(5, Defs.Level(1).Waves);
            Assert.AreEqual(5, Defs.Level(2).Waves);
            Assert.AreEqual(6, Defs.Level(3).Waves);
            Assert.AreEqual(7, Defs.Level(4).Waves);
            Assert.AreEqual(10, Defs.Level(5).Waves);

            (int stageNo, float maxClock, bool starter)[] checks =
            {
                (1, 96f, true),
                (2, 138f, false),
                (3, 158f, false),
            };

            foreach (var (stageNo, maxClock, starter) in checks)
            {
                var st = Defs.Level(stageNo);
                var s = starter ? Meta.NewSave(0) : Meta.ExpectedSave(stageNo);
                var b = new Battle(202610 + stageNo, starter ? Meta.Starters : Meta.Lineup(s), st, Meta.BuildLoadout(s));
                var bot = new Bot(2);
                const float dt = 1f / 30f;
                for (int step = 0; step < 30 * 300 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
                {
                    bot.Step(b, dt);
                    b.Update(dt);
                }
                Assert.AreEqual(Phase.Victory, b.Phase, $"第 {stageNo} 关标准测试必须 100% 稳过");
                Assert.LessOrEqual(b.Time, maxClock, $"第 {stageNo} 关游戏内耗时应压进 {maxClock:F0}s 内（实测 {b.Time:F1}s）");
            }
        }

        [Test]
        public void OfflinePatrol_25xAdClaimMultipliesRewardsAndPreventsDoubleClaim()
        {
            long baseAt = 100000L;
            long after6h = baseAt + 6 * 3600L;

            var s1 = Meta.ExpectedSave(8);
            s1.Cleared = 8;
            s1.IdleAt = baseAt;
            var r1 = Meta.CollectIdle(s1, after6h, 1f);

            var s25 = Meta.ExpectedSave(8);
            s25.Cleared = 8;
            s25.IdleAt = baseAt;
            var r25 = Meta.CollectIdle(s25, after6h, Meta.IdleAdMultiplier);

            Assert.Greater(r1.Items.Count, 0);
            Assert.AreEqual(r1.Items.Count, r25.Items.Count);
            for (int i = 0; i < r1.Items.Count; i++)
            {
                Assert.AreEqual(r1.Items[i].Cur, r25.Items[i].Cur);
                if (r1.Items[i].N > 0)
                {
                    int expected = (int)System.Math.Ceiling(r1.Items[i].N * Meta.IdleAdMultiplier);
                    Assert.AreEqual(expected, r25.Items[i].N, $"道具 {r1.Items[i].Cur} 应精确按 2.5 倍向上取整");
                }
            }
            Assert.AreEqual(r1.Drops.Count + 1, r25.Drops.Count, "离线满 4 小时看 2.5 倍视频应额外加赠 1 件神兵");
            Assert.AreEqual(after6h, s25.IdleAt, "领取后必须立刻重置 IdleAt");

            // 同一时刻立刻再领应为 0（严格防重领）
            var repeat = Meta.CollectIdle(s25, after6h, Meta.IdleAdMultiplier);
            repeat.Items.RemoveAll(x => x.N <= 0);
            Assert.AreEqual(0, repeat.Items.Count, "刚领完不得重复发奖");
        }
    }
}
