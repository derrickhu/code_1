using System;
using System.Collections.Generic;
using Gp.PublishSdk;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// 经分上报薄门面（委托工作室唯一统一包 com.gp.publish-sdk v0.4.0）：
    /// - gameKey 固定为 cunkou；编辑器与自检截图（Profile.Volatile）静默不打点；
    /// - 自动采集微信启动归因触点（gdt_vid/click_id/scene/inviter_id）、真实网络与机型档位、
    ///   AppVersionInfo 真实版本号、env 隔离标识、session_end 真实时长 duration_ms 与异常钩子；
    /// - 严守 InitOnly() → 云登录拿 OpenID → BindUser(userId) 发 login + session_start 时序，
    ///   避免过早匿名上报导致 OpenID 覆盖率偏低；
    /// - 主线走 level_*，校场和劫纲走 mode_*，新手引导统一走标准 tutorial_step（同会话去重）。
    /// </summary>
    public static class Analytics
    {
        const string GameKey = CloudConfig.GameKey;
        /// <summary>单次连续前台会话上限（1 小时），彻底消除微信切后台跨夜挂机造成的 39.5 小时异常会话时长污染。</summary>
        public const float MaxForegroundSessionSec = 3600f;

        static bool _ready;
        static bool _sessionStarted;
        static bool _bootTracked;
        static bool _attributionTracked;
        static float _bootRealtime = -1f;
        static float _fgStartAt = -1f;
        static float _pausedAt = -1f;
        static float _lastShowAt = -10f;
        static string _userId = "";
        static int _levelId;
        static string _levelName = "";
        static string _mode = "main";
        static bool _mainLevel;
        static float _levelAt;
        static bool _levelOpen;
        static float _lastEndAt = -10f;
        static Pump _pump;

        static bool Silent => Application.isEditor || Profile.Volatile;

        /// <summary>记录启动时间基准；不提前在拿到 OpenID 前裸发空 user_id 事件，彻底杜绝大盘 2× 身份分裂。</summary>
        public static void InitOnly()
        {
            if (Silent) return;
            if (_bootRealtime < 0f) _bootRealtime = Time.realtimeSinceStartup;
        }

        public static void Begin() => BindUser("");

        /// <summary>云登录结束后调用。先 SetUserId 绑定真实 OpenID，再统一发归因触点、boot_start 与 session_start。</summary>
        public static void BindUser(string userId)
        {
            if (Silent) return;
            Ensure();
            if (!string.IsNullOrEmpty(userId) && string.IsNullOrEmpty(_userId))
            {
                _userId = userId;
                PublishSdk.Analytics.SetUserId(_userId, trackLogin: true, flushImmediately: false);
            }
            if (!_attributionTracked)
            {
                _attributionTracked = true;
                // PublishBridge.Init() 已在微信运行时通过 PublishSdk.Init 自动采集首触归因，此处避免重复上报
                if (!PublishBridge.Initialized || !WxPlatformBridge.IsWeChatRuntime)
                    PublishSdk.Analytics.CaptureLaunchAttribution(null, false);
            }
            if (!_bootTracked)
            {
                _bootTracked = true;
                PublishSdk.Analytics.TrackBootMilestone("boot_start", 0L);
            }
            if (_sessionStarted)
            {
                Flush();
                return;
            }
            _sessionStarted = true;
            _fgStartAt = Time.realtimeSinceStartup;
            _pausedAt = -1f;
            PublishSdk.Analytics.TrackSessionStart("main_boot", string.IsNullOrEmpty(_userId) ? "anon" : "ok");
            Flush();
        }

        public static void BootMilestone(string stage, long elapsedMs = -1L)
        {
            if (Silent) return;
            if (!_ready) return;
            if (elapsedMs < 0L && _bootRealtime >= 0f)
                elapsedMs = Mathf.Max(0, Mathf.RoundToInt((Time.realtimeSinceStartup - _bootRealtime) * 1000f));
            PublishSdk.Analytics.TrackBootMilestone(stage, elapsedMs);
        }

        public static void LevelStart(int levelId, string name, string mode)
        {
            if (Silent || !_sessionStarted) return;
            if (_levelOpen) LevelFail("quit", 0, 0);
            _mainLevel = mode == "main";
            _mode = string.IsNullOrEmpty(mode) ? "main" : mode;
            _levelOpen = true;
            _levelId = levelId;
            _levelName = name ?? "";
            _levelAt = Time.realtimeSinceStartup;
            PublishSdk.Analytics.Track(_mainLevel ? "level_start" : "mode_start", LevelParams(null, 0, 0));
        }

        public static void LevelClear(int wave, int kills)
        {
            if (Silent || !_sessionStarted || !_levelOpen) return;
            _levelOpen = false;
            PublishSdk.Analytics.Track(_mainLevel ? "level_clear" : "mode_clear", LevelParams(null, wave, kills));
        }

        public static void LevelFail(string reason, int wave, int kills)
        {
            if (Silent || !_sessionStarted || !_levelOpen) return;
            _levelOpen = false;
            PublishSdk.Analytics.Track(
                _mainLevel ? "level_fail" : "mode_fail",
                LevelParams(string.IsNullOrEmpty(reason) ? "lose" : reason, wave, kills));
        }

        public static void AdEntryShow(string scene, string adType = "reward")
        {
            if (Silent || !_sessionStarted) return;
            PublishSdk.Analytics.TrackAdEntryShow(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                string.IsNullOrEmpty(adType) ? "reward" : adType);
        }

        public static void AdRequest(string scene, string unitId = null, string adType = "reward")
        {
            if (Silent || !_sessionStarted) return;
            string type = string.IsNullOrEmpty(adType) ? "reward" : adType;
            string unit = string.IsNullOrEmpty(unitId) ? type : unitId;
            PublishSdk.Analytics.TrackAdRequest(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                type,
                unit,
                LevelContextExtra());
        }

        public static void AdShow(string scene, string unitId = null, string adType = "reward")
        {
            if (Silent || !_sessionStarted) return;
            string type = string.IsNullOrEmpty(adType) ? "reward" : adType;
            string unit = string.IsNullOrEmpty(unitId) ? type : unitId;
            PublishSdk.Analytics.TrackAdShow(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                type,
                unit,
                LevelContextExtra());
        }

        public static void AdClose(string scene, bool ended, string unitId = null, string adType = "reward")
        {
            if (Silent || !_sessionStarted) return;
            string type = string.IsNullOrEmpty(adType) ? "reward" : adType;
            string unit = string.IsNullOrEmpty(unitId) ? type : unitId;
            var extra = LevelContextExtra() ?? new Dictionary<string, object>();
            extra["is_ended"] = ended;
            PublishSdk.Analytics.TrackAdClose(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                ended,
                type,
                unit,
                extra);
        }

        public static void AdError(string scene, string err, string unitId = null, string adType = "reward")
        {
            if (Silent || !_sessionStarted) return;
            string type = string.IsNullOrEmpty(adType) ? "reward" : adType;
            string unit = string.IsNullOrEmpty(unitId) ? type : unitId;
            PublishSdk.Analytics.TrackAdError(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                -1,
                string.IsNullOrEmpty(err) ? "unknown" : err,
                type,
                unit,
                LevelContextExtra());
        }

        /// <summary>新手指引漏斗打点：统一走标准 tutorial_step（同会话去重），接入全游通用引导事实表。</summary>
        public static void GuideStep(string step, int stage)
        {
            if (Silent || !_sessionStarted || string.IsNullOrEmpty(step)) return;
            PublishSdk.Analytics.TrackTutorialStep(
                step,
                new Dictionary<string, object>
                {
                    ["stage"] = stage,
                    ["cleared"] = Profile.S.Cleared,
                },
                dedupeOnce: true);
        }

        public static void CurrencyChange(string currency, long delta, long balanceAfter, string reason)
        {
            if (Silent || !_sessionStarted) return;
            PublishSdk.Analytics.TrackCurrencyChange(currency, delta, balanceAfter, reason);
        }

        public static void Share(string scene = "default", Dictionary<string, object> extra = null)
        {
            if (Silent || !_sessionStarted) return;
            PublishSdk.Analytics.TrackShare(string.IsNullOrEmpty(scene) ? "default" : scene, extra);
        }

        public static void SubscribeMessage(string scene, bool ok, string detail = "")
        {
            if (Silent || !_sessionStarted) return;
            var p = new Dictionary<string, object>
            {
                ["scene"] = string.IsNullOrEmpty(scene) ? "all" : scene,
                ["ok"] = ok ? 1 : 0,
            };
            if (!string.IsNullOrEmpty(detail)) p["detail"] = detail;
            PublishSdk.Analytics.Track("subscribe_message", p);
        }

        /// <summary>口令码反向染色打点（轨 D）：上报 redeem_attribution 并立即刷新，驱动 GameOS 7 天窗口自动归因。</summary>
        public static void RedeemAttributionCode(string code, string rewardSummary = "", string channelHint = "")
        {
            if (Silent || string.IsNullOrEmpty(code)) return;
            Ensure();
            var extra = string.IsNullOrEmpty(channelHint)
                ? null
                : new Dictionary<string, object> { ["channel_hint"] = channelHint };
            PublishSdk.Analytics.TrackAttributionCodeRedeem(code, rewardSummary ?? "", extra);
            Flush();
        }

        /// <summary>上报被防呆守卫捕获的异常并附带可读模块上下文，彻底告别 WASM 匿名函数栈盲猜。</summary>
        public static void ReportCaughtException(string context, Exception e)
        {
            if (e == null) return;
            string tag = string.IsNullOrEmpty(context) ? "guard" : context;
            string msg = $"[{tag}] {e.GetType().Name}: {e.Message}";
            Debug.LogWarning("[Analytics] " + msg);
            if (Silent || !_ready) return;
            PublishSdk.Analytics.TrackAppError(msg, "caught_guard", e.StackTrace ?? "");
        }

        /// <summary>计算单次前台活跃会话毫秒数并钳制在 [0, MaxForegroundSessionSec]，彻底杜绝后台睡眠跨夜计时污染。</summary>
        public static long ComputeSafeSessionMs(float elapsedSec) => Liangshan.Sim.Meta.ClampForegroundSessionMs(elapsedSec);

        public static void OnHide(string reason)
        {
            if (Silent || !_ready || !_sessionStarted) return;
            float now = Time.realtimeSinceStartup;
            if (now - _lastEndAt < 1f)
            {
                Flush();
                return;
            }
            _lastEndAt = now;
            if (_pausedAt < 0f) _pausedAt = now;
            long fgMs = ComputeSafeSessionMs(_fgStartAt >= 0f ? now - _fgStartAt : 0f);
            PublishSdk.Analytics.TrackSessionEnd(string.IsNullOrEmpty(reason) ? "app-hide" : reason, fgMs);
        }

        /// <summary>从微信后台/锁屏切回前台时必须重置前台计时起点并上报 app_show，防止下次 hide 累算整段后台挂机时长。</summary>
        public static void OnShow()
        {
            if (Silent || !_ready || !_sessionStarted) return;
            float now = Time.realtimeSinceStartup;
            if (now - _lastShowAt < 0.8f) return;
            _lastShowAt = now;
            long bgMs = _pausedAt >= 0f ? (long)Mathf.Max(0f, Mathf.Round((now - _pausedAt) * 1000f)) : 0L;
            _pausedAt = -1f;
            _fgStartAt = now;
            PublishSdk.Analytics.TrackAppShow(bgMs);
        }

        public static void Flush()
        {
            if (Silent || !_ready) return;
            if (Application.isPlaying)
                _ = PublishSdk.Analytics.FlushAsync("manual");
        }

        static void Ensure()
        {
            if (_ready) return;
            PublishBridge.Init();
            PublishSdk.Analytics.Init(new PublishAnalyticsOptions
            {
                GameKey = GameKey,
                AppVersion = AppVersionInfo.RawVersion,
                HttpClient = PublishSdk.Http,
                PlatformNameProvider = PlatformName,
                AutoCaptureAttribution = false,
                AutoRefreshNetwork = true,
                AutoInstallErrorHook = true,
            });
            if (!Silent)
                PublishSdk.Analytics.InstallUnityErrorHook();
            var go = new GameObject("Analytics");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _pump = go.AddComponent<Pump>();
            DouyinBridge.AppShown -= HandleDyAppShown;
            DouyinBridge.AppShown += HandleDyAppShown;
            DouyinBridge.AppHidden -= HandleDyAppHidden;
            DouyinBridge.AppHidden += HandleDyAppHidden;
            _ready = true;
        }

        static void HandleDyAppShown() => OnShow();
        static void HandleDyAppHidden() => OnHide("app-hide");

        static Dictionary<string, object> LevelContextExtra()
        {
            if (!_levelOpen) return null;
            return new Dictionary<string, object>
            {
                ["level_id"] = _levelId,
                ["mode"] = _mode,
            };
        }

        static Dictionary<string, object> LevelParams(string reason, int wave, int kills)
        {
            int duration = Mathf.Max(0, Mathf.RoundToInt((Time.realtimeSinceStartup - _levelAt) * 1000f));
            var p = new Dictionary<string, object>
            {
                ["level_id"] = _levelId,
                ["level_name"] = _levelName,
                ["mode"] = _mode,
            };
            if (reason != null)
            {
                p["duration_ms"] = duration;
                p["reason"] = reason;
                p["wave"] = wave;
                p["kills"] = kills;
            }
            else if (!_levelOpen)
            {
                p["duration_ms"] = duration;
                p["wave"] = wave;
                p["kills"] = kills;
            }
            return p;
        }

        static string PlatformName()
        {
            if (DouyinBridge.IsDouyin) return "douyin";
            if (DouyinBridge.IsWeChat) return "wechat";
#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !DOUYIN_MINIGAME
            return "wechat";
#elif MINIGAME_SUBPLATFORM_DOUYIN || DOUYIN_MINIGAME
            return "douyin";
#else
            return "h5";
#endif
        }

        sealed class Pump : MonoBehaviour
        {
            float _next;

            void Update()
            {
                if (Time.realtimeSinceStartup < _next) return;
                _next = Time.realtimeSinceStartup + 15f;
                Flush();
            }

            void OnApplicationPause(bool paused)
            {
                if (paused) OnHide("app-hide");
                else OnShow();
            }

            void OnApplicationQuit()
            {
                OnHide("quit");
            }
        }
    }
}
