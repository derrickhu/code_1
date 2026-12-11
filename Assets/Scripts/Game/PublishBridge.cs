#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
#define LIANGSHAN_WX
#endif
using System;
using System.Collections;
using System.Threading.Tasks;
using Gp.PublishSdk;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// 统一基础能力底座（com.gp.publish-sdk）极薄业务接入桥：
    /// - 微信端显式强引用并注册 Gp.PublishSdk.WeChat.WxRuntimeDriver，彻底避免 WeChat IL2CPP 构建被 UnityLinker 裁剪；
    /// - 抖音构建通过 !DOUYIN_MINIGAME 严格零依赖 Wx.dll，并在运行时动态上报 platform="douyin"；
    /// - 一次初始化 PublishSdk（PublishAuthClient / CloudBaseHttpClient / PublishAnalyticsClient / GameManageClient）；
    /// - 保持 cunkou-api 独立云存档与游戏圈 session_key 100% 兼容，登录后回写统一身份源并输出标准 [Identity] 日志。
    /// </summary>
    public static class PublishBridge
    {
        static bool _inited;

        public static bool Initialized => _inited;

        public static void Init()
        {
            if (_inited) return;
            _inited = true;

#if LIANGSHAN_WX
            // 建立显式强引用，确保 UnityLinker 保留 Gp.PublishSdk.WeChat 程序集并在首帧前注册真机驱动
            if (!DouyinBridge.IsDouyin)
                Gp.PublishSdk.WeChat.WxRuntimeDriver.EnsureRegistered();
#endif

            PublishSdk.Init(new PublishSdkInitOptions
            {
                GameKey = CloudConfig.GameKey,
                AppVersion = AppVersionInfo.RawVersion,
                PrimaryOrigin = PublishSdkConfig.DefaultCloudBaseOrigin,
                FallbackOrigin = PublishSdkConfig.FallbackCloudBaseOrigin,
                ManageIdentityCacheKey = CloudConfig.ManageIdentityKey,
                IsDevtoolsProvider = () => Gm.IsDevEnv,
                IsWeChatProvider = () => Backend.IsWechatRuntime,
                PlatformNameProvider = DetectPlatformName,
                UserIdProvider = () => Backend.UserId,
                OpenIdProvider = () => StripPrefix(Backend.UserId),
                UnionIdProvider = () => Backend.UnionId,
                EnsureIdentityAsync = EnsureIdentityForManageAsync,
            });

            if (!Application.isEditor && !Application.isBatchMode && !Profile.Volatile)
            {
                PublishSdk.Analytics.InstallUnityErrorHook();
            }
        }

        /// <summary>将 cunkou-api 换取的会话同步回统一包单一身份源，并触发标准 [Identity] 日志与旁路 GameManage 同步。</summary>
        public static void SyncIdentity(
            string userId,
            string platform,
            string unionId,
            string token,
            long expiresAt,
            string source)
        {
            Init();
            if (string.IsNullOrEmpty(userId)) return;

            string normPlatform = platform == "wx" ? "wechat"
                : (platform == "dy" ? "douyin" : (string.IsNullOrEmpty(platform) ? DetectPlatformName() : platform));

            var session = new PublishSession
            {
                gameKey = CloudConfig.GameKey,
                platform = normPlatform,
                userId = userId,
                openId = StripPrefix(userId),
                unionId = unionId ?? "",
                unionReady = !string.IsNullOrEmpty(unionId),
                token = token ?? "",
                expiresAt = expiresAt,
            };

            PublishAuthClient.SyncSession(session, persist: true);
            PublishAuthClient.LogIdentity(string.IsNullOrEmpty(source) ? "login" : source, session);

            if (!Profile.Volatile && !Application.isBatchMode)
            {
                PublishSdk.Manage.OnAccountResolved(userId);
            }
        }

        public static void ClearIdentity()
        {
            if (!_inited) return;
            PublishSdk.Manage.OnAccountResolved("");
        }

        static Task EnsureIdentityForManageAsync(bool forceRefresh)
        {
            var tcs = new TaskCompletionSource<bool>();
            if (!Application.isPlaying)
            {
                tcs.TrySetResult(false);
                return tcs.Task;
            }
            PublishCoroutineRunner.Run(EnsureIdentityRoutine(forceRefresh, tcs));
            return tcs.Task;
        }

        static IEnumerator EnsureIdentityRoutine(bool forceRefresh, TaskCompletionSource<bool> tcs)
        {
            string err = null;
            if (forceRefresh && Backend.IsWechatRuntime && !string.IsNullOrEmpty(Backend.UserId))
                yield return Backend.ForceRelogin(e => err = e);
            else
                yield return Backend.EnsureToken(e => err = e);
            tcs.TrySetResult(err == null && !string.IsNullOrEmpty(Backend.UserId));
        }

        static string DetectPlatformName()
        {
            if (DouyinBridge.IsDouyin) return "douyin";
#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !DOUYIN_MINIGAME
            return "wechat";
#elif MINIGAME_SUBPLATFORM_DOUYIN || DOUYIN_MINIGAME
            return "douyin";
#else
            return "h5";
#endif
        }

        static string StripPrefix(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return "";
            int cut = userId.IndexOf(':');
            return cut >= 0 && cut < userId.Length - 1 ? userId.Substring(cut + 1) : userId;
        }
    }
}
