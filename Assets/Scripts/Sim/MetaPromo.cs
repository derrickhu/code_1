using System;
using System.Collections.Generic;
using System.Text;

namespace Liangshan.Sim
{
    public sealed class GiftCodeSpec
    {
        public string Code;
        public string Title;
        public string ChannelHint;
        public Item[] Items;
    }

    public sealed class GiftRedeemResult
    {
        public bool Ok;
        public string Code;
        public string Title;
        public string ChannelHint;
        public string Message;
        public string Summary;
        public Rewards Rewards;
    }

    /// <summary>
    /// Phase-1 零预算自然发行纯逻辑模块（口令码反向染色核销 + 合规每日社交分享轻奖励 + 标准 Track-B 分享参数构建）。
    /// 与 GameOS gift_code_attribution_map（biehuang）1:1 对齐，零引擎依赖，全量 EditMode 单测覆盖。
    /// </summary>
    public static partial class Meta
    {
        public const int MaxPromoCodesPerAccount = 3;
        public const int ShareBragIngots = 50;
        public const int ShareReviveStamina = 10;
        public const string ShareCampaignId = "ck_p1_viral";
        public const string ShareBragCreativeId = "ck_share_brag_01";
        public const string ShareReviveCreativeId = "ck_share_revive_01";

        static readonly Item[] BundleStandard =
        {
            new Item(Cur.Token, 2),
            new Item(Cur.Ingot, 150),
            new Item(Cur.Copper, 2000),
        };

        static readonly Item[] BundleDesk =
        {
            new Item(Cur.Token, 2),
            new Item(Cur.Stamina, 20),
            new Item(Cur.Ingot, 120),
        };

        static readonly Item[] BundleDevlog =
        {
            new Item(Cur.Token, 2),
            new Item(Cur.Ingot, 200),
            new Item(Cur.Iron, 150),
        };

        static readonly Item[] BundleMatrix =
        {
            new Item(Cur.Token, 2),
            new Item(Cur.Ingot, 180),
            new Item(Cur.Copper, 2000),
        };

        public static readonly GiftCodeSpec[] PromoGiftCodes =
        {
            // 微信视频号（WXC01..WXC05）
            new GiftCodeSpec { Code = "WXC01", Title = "视频号开局补给", ChannelHint = "wx_channels_video", Items = BundleStandard },
            new GiftCodeSpec { Code = "WXC02", Title = "视频号割草补给", ChannelHint = "wx_channels_video", Items = BundleStandard },
            new GiftCodeSpec { Code = "WXC03", Title = "视频号通勤体能礼", ChannelHint = "wx_channels_video", Items = BundleDesk },
            new GiftCodeSpec { Code = "WXC04", Title = "开发者答谢豪礼", ChannelHint = "wx_channels_video", Items = BundleDevlog },
            new GiftCodeSpec { Code = "WXC05", Title = "视频号专属礼包", ChannelHint = "wx_channels_live", Items = BundleStandard },

            // 小红书（XHS01..XHS05）
            new GiftCodeSpec { Code = "XHS01", Title = "小红书村口初见礼", ChannelHint = "xhs_note", Items = BundleStandard },
            new GiftCodeSpec { Code = "XHS02", Title = "小红书守村补给礼", ChannelHint = "xhs_note", Items = BundleStandard },
            new GiftCodeSpec { Code = "XHS03", Title = "小红书摸鱼体能礼", ChannelHint = "xhs_note", Items = BundleDesk },
            new GiftCodeSpec { Code = "XHS04", Title = "独立开发答谢礼", ChannelHint = "xhs_note", Items = BundleDevlog },
            new GiftCodeSpec { Code = "XHS05", Title = "小红书乡亲专属礼", ChannelHint = "xhs_koc", Items = BundleStandard },

            // B 站（BILI01..BILI05）
            new GiftCodeSpec { Code = "BILI01", Title = "B站乡亲集结礼", ChannelHint = "bili_video", Items = BundleStandard },
            new GiftCodeSpec { Code = "BILI02", Title = "B站守村补给礼", ChannelHint = "bili_video", Items = BundleStandard },
            new GiftCodeSpec { Code = "BILI03", Title = "B站通勤补给礼", ChannelHint = "bili_video", Items = BundleDesk },
            new GiftCodeSpec { Code = "BILI04", Title = "B站乡亲答谢礼", ChannelHint = "bili_video", Items = BundleDevlog },
            new GiftCodeSpec { Code = "BILI05", Title = "UP主专属乡亲礼", ChannelHint = "bili_up", Items = BundleStandard },

            // 微信游戏圈 & 跨游矩阵 & 通用欢迎码
            new GiftCodeSpec { Code = "QUAN01", Title = "游戏圈守村礼", ChannelHint = "wx_game_circle", Items = BundleStandard },
            new GiftCodeSpec { Code = "MAT01", Title = "老友重逢大礼", ChannelHint = "matrix_cross_promo", Items = BundleMatrix },
            new GiftCodeSpec { Code = "CUNKOU666", Title = "村口开村补给", ChannelHint = "official_welcome", Items = BundleStandard },
        };

        /// <summary>规范化玩家粘贴或输入的口令码：自动去除空格、全角/半角括号与常见引号，并统一大写。</summary>
        public static string NormalizeGiftCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char ch = raw[i];
                if (char.IsWhiteSpace(ch)) continue;
                if (ch == '【' || ch == '】' || ch == '[' || ch == ']' || ch == '「' || ch == '」'
                    || ch == '(' || ch == ')' || ch == '（' || ch == '）' || ch == '"' || ch == '\'' || ch == '：' || ch == ':')
                    continue;
                if (ch >= 'a' && ch <= 'z') ch = (char)(ch - 32);
                sb.Append(ch);
            }
            return sb.ToString();
        }

        public static GiftCodeSpec FindGiftCode(string normalizedCode)
        {
            if (string.IsNullOrEmpty(normalizedCode)) return null;
            for (int i = 0; i < PromoGiftCodes.Length; i++)
                if (string.Equals(PromoGiftCodes[i].Code, normalizedCode, StringComparison.Ordinal))
                    return PromoGiftCodes[i];
            return null;
        }

        public static bool HasRedeemedGiftCode(SaveData s, string rawCode)
        {
            if (s == null || s.RedeemedCodes == null) return false;
            string norm = NormalizeGiftCode(rawCode);
            if (norm.Length == 0) return false;
            for (int i = 0; i < s.RedeemedCodes.Count; i++)
                if (string.Equals(s.RedeemedCodes[i], norm, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        /// <summary>尝试核销活动/渠道口令码并发放奖励；成功写入存档 RedeemedCodes 供客户端上报 redeem_attribution。</summary>
        public static GiftRedeemResult TryRedeemGiftCode(SaveData s, string rawCode)
        {
            if (s == null) return new GiftRedeemResult { Ok = false, Message = "存档尚未就绪，请稍后再试" };
            if (s.RedeemedCodes == null) s.RedeemedCodes = new List<string>();

            string code = NormalizeGiftCode(rawCode);
            if (code.Length == 0)
                return new GiftRedeemResult { Ok = false, Message = "请输入口令码" };

            var spec = FindGiftCode(code);
            if (spec == null)
                return new GiftRedeemResult { Ok = false, Code = code, Message = "口令码无效，请核对字母与数字" };

            if (HasRedeemedGiftCode(s, code))
                return new GiftRedeemResult { Ok = false, Code = code, Title = spec.Title, Message = "该口令码已领取过" };

            if (s.RedeemedCodes.Count >= MaxPromoCodesPerAccount)
                return new GiftRedeemResult { Ok = false, Code = code, Title = spec.Title, Message = $"本账号已领满 {MaxPromoCodesPerAccount} 份推广口令礼" };

            var rw = new Rewards();
            for (int i = 0; i < spec.Items.Length; i++)
                rw.Add(spec.Items[i].Cur, spec.Items[i].N, spec.Items[i].Hero);

            Give(s, rw);
            s.RedeemedCodes.Add(spec.Code);

            return new GiftRedeemResult
            {
                Ok = true,
                Code = spec.Code,
                Title = spec.Title,
                ChannelHint = spec.ChannelHint,
                Message = $"已领取「{spec.Title}」",
                Summary = FormatRewardSummary(rw),
                Rewards = rw,
            };
        }

        static string FormatRewardSummary(Rewards rw)
        {
            if (rw == null || rw.Items.Count == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < rw.Items.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var it = rw.Items[i];
                sb.Append(it.Cur.ToString().ToLowerInvariant()).Append('x').Append(it.N);
            }
            return sb.ToString();
        }

        // ---------------- 合规每日社交分享轻奖励 ----------------

        static void EnsureShareDay(SaveData s, int today)
        {
            if (s == null) return;
            if (s.ShareRewardDay != today)
            {
                s.ShareRewardDay = today;
                s.ShareBragRewarded = 0;
                s.ShareReviveRewarded = 0;
            }
        }

        public static bool CanClaimShareBragReward(SaveData s, int today)
        {
            if (s == null) return false;
            return s.ShareRewardDay != today || s.ShareBragRewarded == 0;
        }

        public static bool CanClaimShareReviveReward(SaveData s, int today)
        {
            if (s == null) return false;
            return s.ShareRewardDay != today || s.ShareReviveRewarded == 0;
        }

        /// <summary>每日首次通关炫耀或设置页邀请好友返还 50 星钻。</summary>
        public static Rewards ClaimShareBragReward(SaveData s, int today)
        {
            if (s == null) return null;
            EnsureShareDay(s, today);
            if (s.ShareBragRewarded != 0) return null;
            s.ShareBragRewarded = 1;
            var rw = new Rewards();
            rw.Add(Cur.Ingot, ShareBragIngots);
            Give(s, rw);
            return rw;
        }

        /// <summary>每日首次战败求助分享返还 10 体力（可突破自然回复上限方便立即再战）。</summary>
        public static Rewards ClaimShareReviveReward(SaveData s, int today)
        {
            if (s == null) return null;
            EnsureShareDay(s, today);
            if (s.ShareReviveRewarded != 0) return null;
            s.ShareReviveRewarded = 1;
            var rw = new Rewards();
            rw.Add(Cur.Stamina, ShareReviveStamina);
            Give(s, rw);
            return rw;
        }

        /// <summary>
        /// 构造标准 Track-B 社交裂变分享 query（与 GameOS / validate_attribution_pack.py 严格对齐）：
        /// inviter_id=&lt;uid&gt;&amp;utm_source=social_viral&amp;share_scene=&lt;scene&gt;&amp;utm_campaign=bh_p1_viral&amp;utm_content=&lt;creative&gt;
        /// </summary>
        public static string BuildShareQuery(string inviterId, string shareScene, string creativeId, string campaignId = ShareCampaignId)
        {
            string scene = CleanQueryToken(shareScene, "menu_share");
            string creative = CleanQueryToken(creativeId, ShareBragCreativeId);
            string campaign = CleanQueryToken(campaignId, ShareCampaignId);
            string uid = CleanQueryToken(inviterId, "");
            var sb = new StringBuilder(160);
            if (uid.Length > 0)
                sb.Append("inviter_id=").Append(Uri.EscapeDataString(uid)).Append('&');
            sb.Append("utm_source=social_viral")
              .Append("&share_scene=").Append(Uri.EscapeDataString(scene))
              .Append("&utm_campaign=").Append(Uri.EscapeDataString(campaign))
              .Append("&utm_content=").Append(Uri.EscapeDataString(creative));
            return sb.ToString();
        }

        static string CleanQueryToken(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string trimmed = raw.Trim();
            if (trimmed.StartsWith("wx:", StringComparison.OrdinalIgnoreCase))
                trimmed = trimmed.Substring(3);
            return trimmed.Length > 64 ? trimmed.Substring(0, 64) : trimmed;
        }
    }
}
