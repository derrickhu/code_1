using System;

namespace Liangshan.Sim
{
    /// <summary>
    /// v1.3.0 Sprint C1 & C2：
    /// 1) 「吴校长智囊自动合成托管」纯 IAA 摸鱼特权（L5 开放，首次 10 分钟免费试用，看 1 次给 15 分钟、看满 2 次升今日全天）；
    /// 2) 「守村畅玩特权（微信畅玩卡适配）」每日观影 3 / 6 / 10 次深度特权梯队（100% 纯 IAA 合规，零违规内购）。
    /// </summary>
    public static partial class Meta
    {
        // ---------------- C1：吴校长托管 ----------------

        public const int HostUnlockCleared = 5;
        public const int HostTrialSec = 10 * 60;
        public const int HostAdWindowSec = 15 * 60;
        public const int HostAdDailyCap = 2;

        public static bool IsAutoHostUnlocked(SaveData s, LevelDef stage = null) =>
            s != null && (s.Cleared >= HostUnlockCleared || (stage != null && stage.Mode != StageMode.Main));

        public static bool CanClaimFreeHostTrial(SaveData s, LevelDef stage = null) =>
            s != null && IsAutoHostUnlocked(s, stage) && s.HostTrialUsed == 0;

        public static bool IsAutoHostFullDay(SaveData s, int today) =>
            s != null && ((today > 0 && s.HostFullDay == today) || s.AdHostDayCount >= HostAdDailyCap || PlayPassTier(s) >= 2);

        public static int AutoHostRemainSec(SaveData s, int today, long nowSec)
        {
            if (s == null) return 0;
            if (IsAutoHostFullDay(s, today)) return int.MaxValue;
            long rem = s.HostBoostUntil - nowSec;
            return rem > 0 ? (int)Math.Min(int.MaxValue - 1, rem) : 0;
        }

        public static bool HasAutoHost(SaveData s, int today, long nowSec) =>
            AutoHostRemainSec(s, today, nowSec) > 0;

        /// <summary>首次免费试用 10 分钟吴校长托管（每账号限 1 次，零广告阻力建立摸鱼心智锚）。</summary>
        public static bool ClaimFreeHostTrial(SaveData s, long nowSec, LevelDef stage = null)
        {
            if (!CanClaimFreeHostTrial(s, stage)) return false;
            s.HostTrialUsed = 1;
            long baseAt = s.HostBoostUntil > nowSec ? s.HostBoostUntil : nowSec;
            s.HostBoostUntil = baseAt + HostTrialSec;
            return true;
        }

        /// <summary>观看一次托管激励视频：第 1 次赠 15 分钟，当日满 2 次封顶升级今日全天畅享托管。</summary>
        public static bool GrantAutoHostAd(SaveData s, int today, long nowSec)
        {
            if (s == null) return false;
            RollDay(s, today);
            s.AdHostDayCount++;
            if (s.AdHostDayCount >= HostAdDailyCap)
            {
                s.HostFullDay = Math.Max(1, today);
                s.HostBoostUntil = 0;
                return true;
            }
            long baseAt = s.HostBoostUntil > nowSec ? s.HostBoostUntil : nowSec;
            s.HostBoostUntil = baseAt + HostAdWindowSec;
            return false;
        }

        // ---------------- C2：守村畅玩特权（每日观影 3 / 6 / 10 深度权益 & 微信畅玩卡适配） ----------------

        public static readonly int[] PlayPassNeeds = { 3, 6, 10 };
        public static readonly string[] PlayPassTierNames = { "青铜畅玩", "白银畅玩", "黄金畅玩" };
        public static readonly string[] PlayPassBenefits =
        {
            "今日全天 2× 极速",
            "今日全天吴校长托管",
            "免插屏 · 扫荡+2次",
        };

        /// <summary>根据今日观影次数（含微信畅玩卡直领跳过计次）返回当前畅玩特权档位：0 未达 / 1 青铜(3次) / 2 白银(6次) / 3 黄金(10次)。</summary>
        public static int PlayPassTier(SaveData s)
        {
            int n = AdWatchToday(s);
            if (n >= 10) return 3;
            if (n >= 6) return 2;
            if (n >= 3) return 1;
            return 0;
        }

        /// <summary>黄金畅玩（今日满 10 次观影/畅玩卡直领）自动激活今日免插屏保护。</summary>
        public static bool HasNoInterstitialPrivilege(SaveData s) => PlayPassTier(s) >= 3;

        /// <summary>黄金畅玩额外赠送今日巡村免费扫荡 +2 次。</summary>
        public static int PlayPassBonusSweeps(SaveData s) => PlayPassTier(s) >= 3 ? 2 : 0;

        /// <summary>微信官方畅玩卡免广告直领瞬时回调判定窗（秒）。</summary>
        public const float PlayPassSkipMaxSec = 1.5f;

        /// <summary>判断激励视频展示至关闭耗时是否属于微信畅玩卡免广告直领窗口（排除负数及常规播完/切后台兜底）。</summary>
        public static bool IsPlayPassSkipWindow(float elapsedSec) => elapsedSec >= 0f && elapsedSec < PlayPassSkipMaxSec;

        /// <summary>记录微信官方畅玩卡免广告直领事件（不发额外货币，仅记统计并用于温和喜报）。</summary>
        public static void RecordPlayPassSkip(SaveData s)
        {
            if (s != null) s.PlayPassSkipCount++;
        }
    }
}
