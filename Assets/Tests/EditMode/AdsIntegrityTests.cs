using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// 全游激励视频防漏配 / 真机零演示片铁律回归测试（v1.4.2）：
    /// 1) 自动扫描 Assets/Scripts/Game 下所有 Ads.Show / FakeAd 调用点，强制每个场景名都注册于
    ///    AdUnits.AllRewardedScenes、AdUnits.RewardedOf（返回真实 adunit-*）与 AdUnits.GroupKeyOf（非 reward_default）；
    /// 2) 校验 AdUnits.DefaultRewarded 严禁留空，未知场景也能兜底走真实微信广告位；
    /// 3) 静态契约校验 Ads.cs 在 #if LIANGSHAN_WX_AD 分支内对非开发者工具真机严禁穿透到 ShowFallback；
    /// 4) 校验局内战斗（BattleView）在 Ads.IsBusy 期间冻结时间，防止「拖拉机火攻+35%」拉广告时防线被拆毁。
    /// </summary>
    public sealed class AdsIntegrityTests
    {
        static readonly Regex AdCallRegex = new Regex(
            @"\b(?:Ads\.Show|FakeAd)\s*\(([^,\n\)]+)",
            RegexOptions.Compiled);

        static readonly Regex StringLiteralRegex = new Regex(
            "\"([a-zA-Z0-9_]+)\"",
            RegexOptions.Compiled);

        static Type FindGameType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        static string GameScriptsDir => Path.Combine(Application.dataPath, "Scripts", "Game");

        [Test]
        public void EveryAdCallSiteInCodebase_MapsToRealWeChatAdUnitAndGroup()
        {
            Type adUnits = FindGameType("Liangshan.AdUnits");
            Assert.IsNotNull(adUnits, "未找到 Liangshan.AdUnits");

            var rewardedOf = adUnits.GetMethod("RewardedOf", BindingFlags.Public | BindingFlags.Static);
            var groupKeyOf = adUnits.GetMethod("GroupKeyOf", BindingFlags.Public | BindingFlags.Static);
            var allField = adUnits.GetField("AllRewardedScenes", BindingFlags.Public | BindingFlags.Static);
            var defaultField = adUnits.GetField("DefaultRewarded", BindingFlags.Public | BindingFlags.Static);

            Assert.IsNotNull(rewardedOf, "缺少 AdUnits.RewardedOf");
            Assert.IsNotNull(groupKeyOf, "缺少 AdUnits.GroupKeyOf");
            Assert.IsNotNull(allField, "缺少 AdUnits.AllRewardedScenes");
            Assert.IsNotNull(defaultField, "缺少 AdUnits.DefaultRewarded");

            string defaultUnit = defaultField.GetValue(null) as string;
            Assert.IsFalse(string.IsNullOrEmpty(defaultUnit), "AdUnits.DefaultRewarded 严禁留空！");
            StringAssert.StartsWith("adunit-", defaultUnit, "AdUnits.DefaultRewarded 必须是真实微信 adunit-*");

            var registered = new HashSet<string>((string[])allField.GetValue(null));
            Assert.GreaterOrEqual(registered.Count, 28, "AllRewardedScenes 应包含全游至少 28 个激励场景");

            var discovered = new HashSet<string>();
            foreach (string file in Directory.GetFiles(GameScriptsDir, "*.cs", SearchOption.AllDirectories))
            {
                string src = File.ReadAllText(file);
                foreach (Match m in AdCallRegex.Matches(src))
                {
                    string firstArg = m.Groups[1].Value;
                    foreach (Match lit in StringLiteralRegex.Matches(firstArg))
                        discovered.Add(lit.Groups[1].Value);
                }
            }

            Assert.IsTrue(discovered.Contains("wall_rescue"), "必须扫描到局内拖拉机火攻场景 wall_rescue");
            Assert.IsTrue(discovered.Contains("coop_extra_try"), "必须扫描到邻村驰援加次场景 coop_extra_try");
            Assert.IsTrue(discovered.Contains("endless_extra"), "必须扫描到无尽守卫加次场景 endless_extra");

            var errors = new List<string>();
            foreach (string scene in discovered.OrderBy(s => s))
            {
                if (!registered.Contains(scene))
                    errors.Add($"场景 '{scene}' 未登记在 AdUnits.AllRewardedScenes");

                string unit = rewardedOf.Invoke(null, new object[] { scene }) as string;
                if (string.IsNullOrEmpty(unit) || !unit.StartsWith("adunit-", StringComparison.Ordinal))
                    errors.Add($"场景 '{scene}' 解析到的 adUnitId 非法: '{unit}'");

                string group = groupKeyOf.Invoke(null, new object[] { scene }) as string;
                if (string.IsNullOrEmpty(group) || group == "reward_default")
                    errors.Add($"场景 '{scene}' 未在 AdUnits.GroupKeyOf 中归类（落入 '{group}'）");
            }

            Assert.IsEmpty(errors, "发现未对齐或会退化为演示片的广告场景:\n" + string.Join("\n", errors));

            foreach (string scene in registered)
            {
                string unit = rewardedOf.Invoke(null, new object[] { scene }) as string;
                StringAssert.StartsWith("adunit-", unit, $"AllRewardedScenes['{scene}'] 必须解析到真实 adunit-*");
                string group = groupKeyOf.Invoke(null, new object[] { scene }) as string;
                Assert.AreNotEqual("reward_default", group, $"AllRewardedScenes['{scene}'] 不得落入 reward_default");
            }
        }

        [Test]
        public void WeChatRealDevicePath_NeverFallsThroughToDemoFallback_AndFreezesBattle()
        {
            string adsSrc = File.ReadAllText(Path.Combine(GameScriptsDir, "Ads.cs"));
            string battleViewSrc = File.ReadAllText(Path.Combine(GameScriptsDir, "BattleView.cs"));

            int showIdx = adsSrc.IndexOf("public static void Show(", StringComparison.Ordinal);
            Assert.Greater(showIdx, 0, "未找到 Ads.Show");
            int nextMethodIdx = adsSrc.IndexOf("public static bool TryInterstitial(", showIdx, StringComparison.Ordinal);
            Assert.Greater(nextMethodIdx, showIdx, "未定位到 Ads.Show 结尾");

            string showBody = adsSrc.Substring(showIdx, nextMethodIdx - showIdx);
            Assert.IsTrue(showBody.Contains("#if LIANGSHAN_WX_AD"), "Ads.Show 必须包含 #if LIANGSHAN_WX_AD");
            Assert.IsTrue(showBody.Contains("#else"), "Ads.Show 必须用 #else 隔离非微信兜底演示片，防止真机穿透！");
            Assert.IsTrue(showBody.Contains("empty_ad_unit"), "Ads.Show 真机分支须拦截空广告位并返回失败而非演示片");
            Assert.IsTrue(showBody.Contains("create_ex:"), "Ads.Show 微信真机 catch 分支须走 FailWx 而非穿透到演示片");

            int wxStart = showBody.IndexOf("#if LIANGSHAN_WX_AD", StringComparison.Ordinal);
            int elseIdx = showBody.IndexOf("#else", wxStart, StringComparison.Ordinal);
            string wxBranch = showBody.Substring(wxStart, elseIdx - wxStart);
            int fallbackHits = Regex.Matches(wxBranch, @"\bShowFallback\s*\(").Count;
            Assert.AreEqual(1, fallbackHits, "微信编译分支仅允许在 if (Gm.IsDevEnv) 开发者工具分支内出现 1 次 ShowFallback");

            Type adsType = FindGameType("Liangshan.Ads");
            Assert.IsNotNull(adsType, "未找到 Liangshan.Ads");
            Assert.IsNotNull(adsType.GetProperty("IsBusy", BindingFlags.Public | BindingFlags.Static), "缺少 Ads.IsBusy 属性");
            Assert.IsTrue(battleViewSrc.Contains("Ads.IsBusy"), "BattleView 必须在 Ads.IsBusy 时冻结战斗，防止救场拉广告期间防线被拆毁");
        }
    }
}
