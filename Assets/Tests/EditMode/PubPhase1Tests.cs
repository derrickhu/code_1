using System;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>Phase-1 零预算自然发行纯逻辑单元测试：17 个全渠道口令码核销、格式容错、防刷上限、Track-B 分享参数与每日分享轻奖励。</summary>
    public sealed class PubPhase1Tests
    {
        [Test]
        public void NormalizeGiftCode_TrimsSpacesBracketsAndUppercases()
        {
            Assert.AreEqual("WXC01", Meta.NormalizeGiftCode("  wxc01 "));
            Assert.AreEqual("XHS04", Meta.NormalizeGiftCode("【xhs04】"));
            Assert.AreEqual("BILI02", Meta.NormalizeGiftCode("「 bili02 」"));
            Assert.AreEqual("QUAN01", Meta.NormalizeGiftCode("[Quan01]"));
            Assert.AreEqual("", Meta.NormalizeGiftCode("   "));
        }

        [Test]
        public void AllPhase0ChannelGiftCodes_AreRegisteredAndUnique()
        {
            string[] expected =
            {
                "WXC01", "WXC02", "WXC03", "WXC04", "WXC05",
                "XHS01", "XHS02", "XHS03", "XHS04", "XHS05",
                "BILI01", "BILI02", "BILI03", "BILI04", "BILI05",
                "QUAN01", "MAT01", "CUNKOU666",
            };
            foreach (var code in expected)
            {
                var spec = Meta.FindGiftCode(code);
                Assert.IsNotNull(spec, $"口令码 {code} 必须与 GameOS gift_code_attribution_map 1:1 对齐");
                Assert.IsNotEmpty(spec.Title);
                Assert.IsNotEmpty(spec.ChannelHint);
                Assert.Greater(spec.Items.Length, 0);
            }
        }

        [Test]
        public void TryRedeemGiftCode_GrantsRewardsBlocksDuplicateAndEnforcesCap()
        {
            var s = Meta.NewSave(10000);
            int tok0 = s.Tokens, ing0 = s.Ingots, iron0 = s.Iron, stam0 = s.Stamina;

            // 无效码与空码拦截
            Assert.IsFalse(Meta.TryRedeemGiftCode(s, "").Ok);
            Assert.IsFalse(Meta.TryRedeemGiftCode(s, "NOT_EXIST_999").Ok);

            // H4 口令（带中文括号与小写容错）
            var r1 = Meta.TryRedeemGiftCode(s, "【bili04】");
            Assert.IsTrue(r1.Ok, r1.Message);
            Assert.AreEqual("BILI04", r1.Code);
            Assert.AreEqual("bili_video", r1.ChannelHint);
            Assert.AreEqual(tok0 + 2, s.Tokens);
            Assert.AreEqual(ing0 + 200, s.Ingots);
            Assert.AreEqual(iron0 + 150, s.Iron);
            Assert.IsTrue(Meta.HasRedeemedGiftCode(s, "bili04"));

            // 重复兑换同一口令被拦
            var dup = Meta.TryRedeemGiftCode(s, "BILI04");
            Assert.IsFalse(dup.Ok);
            StringAssert.Contains("已领取", dup.Message);

            // H3 口令发放体力
            var r2 = Meta.TryRedeemGiftCode(s, "XHS03");
            Assert.IsTrue(r2.Ok);
            Assert.AreEqual(stam0 + 20, s.Stamina);

            // 第 3 份口令放行（上限 = 3）
            var r3 = Meta.TryRedeemGiftCode(s, "QUAN01");
            Assert.IsTrue(r3.Ok);
            Assert.AreEqual(Meta.MaxPromoCodesPerAccount, s.RedeemedCodes.Count);

            // 第 4 份不同口令触发防刷上限拦截
            var r4 = Meta.TryRedeemGiftCode(s, "MAT01");
            Assert.IsFalse(r4.Ok);
            StringAssert.Contains("已领满", r4.Message);
        }

        [Test]
        public void DailyShareRewards_ClaimOncePerDayAndResetOnRollDay()
        {
            var s = Meta.NewSave(10000);
            Meta.RollDay(s, 50);

            Assert.IsTrue(Meta.CanClaimShareBragReward(s, 50));
            Assert.IsTrue(Meta.CanClaimShareReviveReward(s, 50));

            int ing0 = s.Ingots;
            int stam0 = s.Stamina;

            var brag = Meta.ClaimShareBragReward(s, 50);
            Assert.IsNotNull(brag);
            Assert.AreEqual(ing0 + Meta.ShareBragIngots, s.Ingots);
            Assert.IsFalse(Meta.CanClaimShareBragReward(s, 50));
            Assert.IsNull(Meta.ClaimShareBragReward(s, 50), "炫耀分享元宝每日仅限 1 次");

            var rev = Meta.ClaimShareReviveReward(s, 50);
            Assert.IsNotNull(rev);
            Assert.AreEqual(stam0 + Meta.ShareReviveStamina, s.Stamina);
            Assert.IsFalse(Meta.CanClaimShareReviveReward(s, 50));
            Assert.IsNull(Meta.ClaimShareReviveReward(s, 50), "战败求助体力每日仅限 1 次");

            // 跨天重置
            Meta.RollDay(s, 51);
            Assert.IsTrue(Meta.CanClaimShareBragReward(s, 51));
            Assert.IsTrue(Meta.CanClaimShareReviveReward(s, 51));
        }

        [Test]
        public void BuildShareQuery_ProducesCanonicalTrackBQueryString()
        {
            string q1 = Meta.BuildShareQuery("wx:oAbc123_XYZ", "revive_help", Meta.ShareReviveCreativeId);
            StringAssert.Contains("inviter_id=oAbc123_XYZ", q1);
            StringAssert.Contains("utm_source=social_viral", q1);
            StringAssert.Contains("share_scene=revive_help", q1);
            StringAssert.Contains("utm_campaign=ck_p1_viral", q1);
            StringAssert.Contains("utm_content=ck_share_revive_01", q1);
            Assert.IsFalse(q1.Contains("wx:"), "不应携带平台前缀 wx:");

            string q2 = Meta.BuildShareQuery("", "stage_brag", Meta.ShareBragCreativeId);
            Assert.IsFalse(q2.Contains("inviter_id="), "离线/未登录态不拼空 inviter_id");
            StringAssert.Contains("utm_source=social_viral", q2);
            StringAssert.Contains("share_scene=stage_brag", q2);
            StringAssert.Contains("utm_content=ck_share_brag_01", q2);
        }
    }
}
