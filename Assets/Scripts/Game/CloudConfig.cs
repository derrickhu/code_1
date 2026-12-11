using System;
using System.Collections.Generic;
using Gp.PublishSdk;

namespace Liangshan
{
    /// <summary>
    /// 云上的游戏标识。gameKey 用 cunkou，沿用《村口大战外星人》工程配置，CDN 目录、云函数和存档集合都按这个键隔离。
    /// </summary>
    public static class CloudConfig
    {
        public const string GameKey = "cunkou";
        public const string GameName = "村口大战外星人";
        public const string AppId = "wx4afec790790030e8";
        /// <summary>微信默认激励视频广告位 ID（体力+挂机巡村，未单独命中的场景回退此 ID）。</summary>
        public const string RewardedAdUnitId = "adunit-3e808f8ac0bd9209";
        /// <summary>微信插屏广告位 ID（开通后填入即可启用战后低频插屏）。</summary>
        public const string WeChatInterstitialAdUnitId = "";
        /// <summary>微信主界面悬浮原生模板广告位 ID（可选，留空不展示）。</summary>
        public const string WeChatCustomFloatAdUnitId = "";

        /// <summary>抖音小游戏 AppID。</summary>
        public const string DouyinAppId = "tt5b402dfdc53db6ff07";
        /// <summary>抖音默认激励视频广告位 ID（体力，未单独命中的场景回退此 ID）。</summary>
        public const string DouyinDefaultAdUnitId = "mcs8desnlr2a80go8v";
        /// <summary>抖音插屏广告位 ID（后续开通插屏广告位后填入即可启用）。</summary>
        public const string DouyinInterstitialAdUnitId = "";

        public const string DouyinSubscribePatrolTmplId = "";
        public const string DouyinSubscribeSignTmplId = "";
        public const string DouyinSubscribeUpdateTmplId = "";

        public static string GetDouyinSubscribeTmplCsv(string scene)
        {
            if (scene == "update") return DouyinSubscribeUpdateTmplId ?? "";
            if (scene == "patrol") return DouyinSubscribePatrolTmplId ?? "";
            if (scene == "sign") return DouyinSubscribeSignTmplId ?? "";
            var list = new List<string>(2);
            if (!string.IsNullOrEmpty(DouyinSubscribePatrolTmplId)) list.Add(DouyinSubscribePatrolTmplId);
            if (!string.IsNullOrEmpty(DouyinSubscribeSignTmplId) && !list.Contains(DouyinSubscribeSignTmplId))
                list.Add(DouyinSubscribeSignTmplId);
            return list.Count > 0 ? string.Join(",", list) : "";
        }

        /// <summary>微信分场景激励视频广告位映射表（5 个已开通分组广告位覆盖全部 29 个激励视频细分入口）。</summary>
        static readonly Dictionary<string, string> WeChatSceneAdUnits = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "start_2star",      "adunit-6233ca9f96b05e36" },
            { "double",           "adunit-6233ca9f96b05e36" },
            { "lose_double",      "adunit-6233ca9f96b05e36" },
            { "shop_ingot",       "adunit-39a3bb98a95fc55c" },
            { "recruit",          "adunit-39a3bb98a95fc55c" },
            { "totem_pull",       "adunit-39a3bb98a95fc55c" },
            { "gear_box",         "adunit-39a3bb98a95fc55c" },
            { "gear_temper",      "adunit-39a3bb98a95fc55c" },
            { "gear_melt2",       "adunit-39a3bb98a95fc55c" },
            { "gear_smith_wash",  "adunit-39a3bb98a95fc55c" },
            { "gear_smith_craft", "adunit-39a3bb98a95fc55c" },
            { "gear_trial",       "adunit-39a3bb98a95fc55c" },
            { "shop_stamina",     "adunit-3e808f8ac0bd9209" },
            { "stamina",          "adunit-3e808f8ac0bd9209" },
            { "welfare_double",   "adunit-3e808f8ac0bd9209" },
            { "idle",             "adunit-3e808f8ac0bd9209" },
            { "main_sweep",       "adunit-3e808f8ac0bd9209" },
            { "daily_extra",      "adunit-3e808f8ac0bd9209" },
            { "escort_extra",     "adunit-3e808f8ac0bd9209" },
            { "coop_extra_try",   "adunit-3e808f8ac0bd9209" },
            { "endless_extra",    "adunit-3e808f8ac0bd9209" },
            { "speed2",           "adunit-c5587bc19363af50" },
            { "auto_host",        "adunit-c5587bc19363af50" },
            { "swap_unit",        "adunit-c5587bc19363af50" },
            { "wall_rescue",      "adunit-c5587bc19363af50" },
            { "reroll",           "adunit-c5587bc19363af50" },
            { "take_all",         "adunit-c5587bc19363af50" },
            { "reel_jackpot",     "adunit-c5587bc19363af50" },
            { "revive",           "adunit-fe7a8a11e1ea7ee9" },
        };

        public static bool HasExplicitWeChatScene(string scene) =>
            !string.IsNullOrEmpty(scene) && WeChatSceneAdUnits.ContainsKey(scene);

        public static string GetWeChatAdUnitId(string scene)
        {
            if (!string.IsNullOrEmpty(scene) && WeChatSceneAdUnits.TryGetValue(scene, out string id) && !string.IsNullOrEmpty(id))
                return id;
            return RewardedAdUnitId;
        }

        /// <summary>抖音分场景激励视频广告位映射表（5 个分组广告位覆盖全部 29 个激励视频细分入口）。</summary>
        static readonly Dictionary<string, string> DouyinSceneAdUnits = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "start_2star",      "1nbibg488beg3t4ahs" },
            { "double",           "1nbibg488beg3t4ahs" },
            { "lose_double",      "1nbibg488beg3t4ahs" },
            { "shop_ingot",       "al008pk72n23x56kq9" },
            { "recruit",          "al008pk72n23x56kq9" },
            { "totem_pull",       "al008pk72n23x56kq9" },
            { "gear_box",         "al008pk72n23x56kq9" },
            { "gear_temper",      "al008pk72n23x56kq9" },
            { "gear_melt2",       "al008pk72n23x56kq9" },
            { "gear_smith_wash",  "al008pk72n23x56kq9" },
            { "gear_smith_craft", "al008pk72n23x56kq9" },
            { "gear_trial",       "al008pk72n23x56kq9" },
            { "shop_stamina",     "mcs8desnlr2a80go8v" },
            { "stamina",          "mcs8desnlr2a80go8v" },
            { "welfare_double",   "mcs8desnlr2a80go8v" },
            { "idle",             "mcs8desnlr2a80go8v" },
            { "main_sweep",       "mcs8desnlr2a80go8v" },
            { "daily_extra",      "mcs8desnlr2a80go8v" },
            { "escort_extra",     "mcs8desnlr2a80go8v" },
            { "coop_extra_try",   "mcs8desnlr2a80go8v" },
            { "endless_extra",    "mcs8desnlr2a80go8v" },
            { "speed2",           "1alnffp680mg2gdah1" },
            { "auto_host",        "1alnffp680mg2gdah1" },
            { "swap_unit",        "1alnffp680mg2gdah1" },
            { "wall_rescue",      "1alnffp680mg2gdah1" },
            { "reroll",           "1alnffp680mg2gdah1" },
            { "take_all",         "1alnffp680mg2gdah1" },
            { "reel_jackpot",     "1alnffp680mg2gdah1" },
            { "revive",           "3oengr4154u8nn45gn" },
        };

        public static string GetDouyinAdUnitId(string scene)
        {
            if (!string.IsNullOrEmpty(scene) && DouyinSceneAdUnits.TryGetValue(scene, out string id) && !string.IsNullOrEmpty(id))
                return id;
            return DouyinDefaultAdUnitId;
        }

        public const string AssetCdn = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/" + GameKey;

        public const string BaseUrl = PublishSdkConfig.DefaultCloudBaseOrigin;
        public const string AltUrl = PublishSdkConfig.FallbackCloudBaseOrigin;
        const string Prefix = "/" + GameKey + "-api";

        public const string LoginPath = Prefix + "/login";
        public const string PullPath = Prefix + "/save/pull";
        public const string PushPath = Prefix + "/save/push";
        public const string RankSubmitPath = Prefix + "/rank/submit";
        public const string RankListPath = Prefix + "/rank/list";
        public const string RankLikePath = Prefix + "/rank/like";
        public const string AvatarPath = Prefix + "/avatar";
        public const string GameClubSyncPath = Prefix + "/gameclub/sync";

        /// <summary>经分「通用游戏管理」纯旁路客户端接口路径（统一由 com.gp.publish-sdk 的 PublishSdkConfig 维护单一真相源）。</summary>
        public const string ManageConfigPath = PublishSdkConfig.ManageConfigPath;
        public const string ManageConfigUrl = BaseUrl + ManageConfigPath;
        public const string ManageClaimCodePath = PublishSdkConfig.ManageClaimCodePath;
        public const string ManageClaimCodeUrl = BaseUrl + ManageClaimCodePath;
        public const int ManageTimeoutSec = 6;

        public const int RequestTimeoutSec = 10;
        public const int SchemaVersion = 1;

        public const string TokenKey = GameKey + "_token";
        public const string AnonKey = GameKey + "_anon_id";
        public const string SyncMetaKey = GameKey + "_cloud_meta";
        public const string ManageIdentityKey = GameKey + "_manage_identity";

        public const float StartupTimeout = 6f;
        public const float Debounce = 1.5f;
        public const float BaseDelay = 1.5f;
        public const float MaxBackoff = 30f;
        public const int MaxFail = 5;
        public const float RetryInterval = 60f;
    }
}
